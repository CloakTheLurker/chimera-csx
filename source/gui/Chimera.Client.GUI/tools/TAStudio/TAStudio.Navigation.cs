using System.Windows.Forms;

using Chimera.Client.Common;

namespace Chimera.Client.GUI
{
	public partial class TAStudio
	{
		/// <summary>
		/// Seek to the given frame, past or future, and load a state first if doing so gets us there faster.
		/// Does nothing if we are already on the given frame.
		/// </summary>
		public void GoToFrame(int frame, bool OnLeftMouseDown = false, bool skipLoadState = false, bool agentInitiated = false)
		{
			_lastRecordAction = -1;
			// a new target is not the branch the last replay was aiming at
			_branchAwaitingState = null;
			// nor does what waited for the machine to catch up go on: this seek is
			// the person's own (upstream baf4b474)
			_whenCaughtUp = null;
			var seekIsRewind = _seekIsRewind;
			_seekIsRewind = false;
			if (frame == Emulator.Frame)
			{
				StopSeeking();
				return;
			}

			// where this seek set off from, before any state it may load: where Cancel goes back to (issue 802)
			_seekFromFrame = Emulator.Frame;

			// Unpausing after a seek may seem like we aren't really seeking at all:
			// what is the significance of a seek to frame if we don't pause?
			// Answer: We use this in order to temporarily disable recording mode when the user navigates to a frame. (to avoid recording between whatever is the most recent state and the user-specified frame)
			// Other answer: turbo seek, navigating while unpaused
			_pauseAfterSeeking = MainForm.EmulatorPaused || (SeekingTo != -1 && _pauseAfterSeeking);
			// a rewind pauses when it lands unless "Keep playing after rewinding" is on (upstream 97588401, issue 868)
			if (seekIsRewind && !Settings.KeepPlayingAfterRewinding) _pauseAfterSeeking = true;
			WasRecording = CurrentTasMovie.IsRecording() || WasRecording;
			TastudioPlayMode();
			SeekingTo = frame; // must be before LoadState, since it calls UpdateAfter (potentially doing end-of-seek logic if prior seek was to before this frame) instead of SavestateLoaded for ??? reason.

			// Asking where the history would land is free and does not move the
			// machine, so the decision to load happens before anything is loaded.
			var closestState = PriorStateForFramebuffer(frame);
			if (closestState < 0 && frame < Emulator.Frame)
			{
				// Backwards, with nothing stored at or before the target. The
				// seek below would unpause and play FORWARD, at a frame already
				// past the one asked for, and arrive nowhere - which reads as the
				// piano roll refusing to rewind and never saying why. The history
				// keeps the beginning of the run precisely so this cannot happen
				// (docs/state-manager.md), so if it ever does, say so and stay put
				// rather than start a seek that cannot end.
				StopSeeking();
				MessageStatusLabel.Text = $"Cannot go back to frame {frame}: the state history has nothing at or before it.";
				MainForm.AddOnScreenMessage($"Nothing stored at or before frame {frame}");
				return;
			}
			/* A seek that would replay for a long time asks first, with the frames
			 * and the time the last seek's speed makes of them (upstream issue
			 * 595). Before anything is loaded, so a declined seek has moved
			 * nothing. A handful of frames is not a long seek, however slowly the
			 * last one ran: one frame at a cold seek's fraction of a frame a
			 * second read as fifteen seconds and asked (user-decided,
			 * 2026-11-26). An agent's seek never asks: the question is a modal
			 * dialog on this thread, so it blocks the MCP call that started the
			 * seek until a person answers it, and the agent has already been
			 * allowed by the tick box that gates its changes. */
			var replayFrom = closestState >= 0 ? closestState : Emulator.Frame;
			var replayFrames = frame - replayFrom;
			if (SeekAsksFirst(replayFrames, _seekFramesPerSecond, HeadlessMode.Enabled, agentInitiated))
			{
				var answer = MessageBox.Show(this, LongSeekQuestion(frame, replayFrames, _seekFramesPerSecond, Config.TurboSeek),
					"Long seek", MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
				if (answer != System.Windows.Forms.DialogResult.OK)
				{
					StopSeeking();
					return;
				}
			}
			if (closestState >= 0 && (frame < Emulator.Frame || (closestState > Emulator.Frame && !skipLoadState)))
			{
				LoadStateAt(closestState);
			}

			if (Emulator.Frame != frame)
			{
				_seekStartFrame = Emulator.Frame;
				_seekingByEdit = false;
				_seekFramesWatched = 0;
				_seekClock.Restart();

				MainForm.UnpauseEmulator();

				if (SeekingTo - _seekStartFrame > 1)
				{
					MessageStatusLabel.Text = "Seeking...";
					ProgressBar.Visible = true;
				}
			}
			else
			{
				StopSeeking();
			}

			if (!OnLeftMouseDown)
			{
				MaybeFollowCursor();
			}
		}

		/// <summary>
		/// The question a long seek asks: the frames, and the time the last seek's speed makes of
		/// them - and, when Turbo seek is off, that turning it on is faster (upstream 039e9f0d,
		/// issue 739). No time is given for Turbo seek itself: nothing measures a replay's speed
		/// before one has run in this fork.
		/// </summary>
		public static string LongSeekQuestion(int frame, long replayFrames, double framesPerSecond, bool turboSeek)
		{
			var text = $"Seek to frame {frame}?\r\n\r\nThat replays {replayFrames:n0} frames, about {Duration(replayFrames / framesPerSecond)} "
				+ $"at the speed the last seek ran ({framesPerSecond:F0} frames a second).";
			if (!turboSeek)
			{
				text += "\r\n\r\nTurbo seek is off. With Turbo seek on (in TAStudio's Playback box), a seek like this is much faster,"
					+ " as no frame is drawn on the way.";
			}
			return text;
		}

		public void GoToPreviousMarker()
		{
			if (Emulator.Frame > 0)
			{
				var prevMarker = CurrentTasMovie.Markers.Previous(Emulator.Frame);
				var prev = prevMarker?.Frame ?? 0;
				GoToFrame(prev);
			}
		}

		public void GoToNextMarker()
		{
			var nextMarker = CurrentTasMovie.Markers.Next(Emulator.Frame);
			var next = nextMarker?.Frame ?? CurrentTasMovie.InputLogLength - 1;
			GoToFrame(next);
		}

		public void RestorePosition(bool byEdit = false)
		{
			if (RestorePositionFrame != -1)
			{
				// restore makes no sense without pausing
				// Pausing here ensures any seek done by GoToFrame pauses after completing.
				MainForm.PauseEmulator();
				GoToFrame(RestorePositionFrame, skipLoadState: !Config.TurboSeek && !byEdit);
			}
		}

		/// <summary>
		/// Whether the movie was edited at a row before this frame and the machine
		/// has not run the edit since (upstream baf4b474): standing there, it is not
		/// what the movie makes.
		/// </summary>
		public bool EditsWaiting(int frame) => CurrentTasMovie.States.EditsWaiting(frame);

		/// <summary>
		/// Catches the machine up with an edit it has not run, before something takes
		/// the machine as it stands - a branch (upstream baf4b474). The history's
		/// nearest state at or before the edit is restored, and the movie is played
		/// to the frame the machine is on now; <paramref name="then"/> runs when the
		/// replay reaches it. True when that replay was started; false when there is
		/// nothing to do, or nothing to replay from - the branch then keeps its input
		/// alone and a load replays to its frame.
		/// </summary>
		public bool CatchUpBeforeBranch(Action then)
		{
			var frame = Emulator.Frame;
			if (SeekingTo != -1 || !EditsWaiting(frame)) return false;
			var baseFrame = CurrentTasMovie.States.Nearest(frame);
			if (baseFrame < 0 || baseFrame >= frame) return false;
			LoadStateAt(baseFrame);
			GoToFrame(frame);
			if (SeekingTo == -1) return false;   // refused, or the question was answered no
			_whenCaughtUp = then;
			return true;
		}

		/// <summary>
		/// Makes the given frame visible. If no frame is given, makes the current frame visible.
		/// </summary>
		public void SetVisibleFrame(int? frame = null)
		{
			if (_leftButtonHeld)
			{
				return;
			}

			int scrollTo = frame ?? Emulator.Frame;
			if (Settings.ScrollSync)
			{
				_inputRolls.ForEach(r => r.ScrollToIndex(scrollTo));
			}
			else
			{
				_activeInputRoll.ScrollToIndex(scrollTo);
			}
		}

		private void MaybeFollowCursor()
		{
			if (TasPlaybackBox.FollowCursor)
			{
				SetVisibleFrame();
			}
		}

		public int GetSeekFrame()
		{
			return SeekingTo == -1 ? Emulator.Frame : SeekingTo;
		}

		/// <summary>
		/// A replay shorter than this never asks about the seek, however slowly the
		/// last one ran: a handful of frames is not a long seek, and a session's
		/// first seek (a cold core, a state over a gigabyte) measures a fraction of
		/// a frame a second - one frame then read as fifteen seconds and asked
		/// (user-decided, 2026-11-26).
		/// </summary>
		internal const int FramesTooFewToAskAbout = 30;

		/// <summary>
		/// Whether a seek asks before it runs: its replay is more than ten seconds
		/// at the speed the last seek ran (upstream issue 595) and at least
		/// <see cref="FramesTooFewToAskAbout"/> frames. Headless asks nothing, and
		/// a session with no measurement yet has nothing to estimate from. An
		/// agent's seek asks nothing either: it is already allowed, and a modal
		/// question would only hold its call hostage on this thread.
		/// </summary>
		internal static bool SeekAsksFirst(int replayFrames, double framesPerSecond, bool headless, bool agentInitiated = false)
			=> !agentInitiated
				&& replayFrames >= FramesTooFewToAskAbout
				&& framesPerSecond > 0
				&& !headless
				&& replayFrames / framesPerSecond > 10;
	}
}
