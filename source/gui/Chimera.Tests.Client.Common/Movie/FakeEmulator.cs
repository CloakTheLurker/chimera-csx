using System;
using System.IO;
using System.Linq;

using Chimera.Common;
using Chimera.Emulation.Common;

namespace Chimera.Tests.Client.Common.Movie
{
	[Core("Fake", "Author", false, false)]
	internal class FakeEmulator : IEmulator, IStatable, IStateHistory, IInputPollable, IGpuRendered
	{
		/// <summary>Empty for a machine nobody's GPU drew, which is the default.</summary>
		public string GpuRenderer { get; set; } = "";

		/// <summary>False, as for a renderer that does not rebuild after a context change.</summary>
		public bool GpuStatesSurviveTheContext { get; set; }

		/// <summary>False, as for a core with no evidence that its greenzone reloads.</summary>
		public bool GreenzoneSurvivesReload { get; set; }

		private BasicServiceProvider _serviceProvider;
		public IEmulatorServiceProvider ServiceProvider => _serviceProvider;

		private static readonly ControllerDefinition _cd = new ControllerDefinition("fake controller")
		{
			BoolButtons = { "A", "B" },
		}
			.AddAxis("Stick", (-100).RangeTo(100), 0)
			.MakeImmutable();

		static FakeEmulator()
		{
			_cd.BuildMnemonicsCache();
		}

		public ControllerDefinition ControllerDefinition => _cd;

		public int Frame { get; set; }

		public string SystemId => "fake";

		public bool DeterministicEmulation => true;

		public bool AvoidRewind => false;

		// ---- IStateHistory ----
		//
		// The real one is the engine's and keeps deltas and bands;
		// this keeps a set of frame numbers, which is all the movie machinery
		// above it can observe. It exists because a movie without a history is
		// not a case production has - every Chimera core is a waterbox core - and
		// a TasMovie that quietly worked without one would be hiding that.

		private readonly System.Collections.Generic.SortedSet<int> _states = new();
		private readonly System.Collections.Generic.HashSet<int> _pins = new();
		public long BudgetBytes { get; private set; }

		/// <summary>The near-band cap the movie last asked for; 0 until it asks.</summary>
		public int NearStrideCap { get; private set; }

		public void MaxNearStride(int stride) => NearStrideCap = stride;

		/// <summary>The picture settle the movie last asked for; -1 until it asks.</summary>
		public int PictureSettleFrames { get; private set; } = -1;

		public void PictureSettle(int frames) => PictureSettleFrames = frames;

		/// <summary>How often the movie has the history store a frame; 0 is off.</summary>
		public int CapturePeriod { get; private set; } = 1;

		private bool _storeNext;

		public void SetCapturePeriod(int period)
		{
			bool resuming = CapturePeriod == 0 && period > 0;
			CapturePeriod = period;
			if (!resuming) return;
			_storeNext = true;
			Capture(Frame);   /* the engine stores the frame it resumes on at once */
		}

		public void Enable(long budgetBytes)
		{
			BudgetBytes = budgetBytes;
			_states.Clear();
			if (budgetBytes is not 0) _states.Add(Frame);
		}

		public long Count => _states.Count;

		public long HeldBytes => 0;

		public int Nearest(int frame)
		{
			var best = -1;
			foreach (var f in _states)
			{
				if (f > frame) break;
				best = f;
			}
			if (CapturePeriod == 0)
			{
				var fromFiles = _external.Keys.Where(f => f <= frame).DefaultIfEmpty(-1).Max();
				if (fromFiles > best) best = fromFiles;
			}
			return best;
		}

		public bool Has(int frame) => _states.Contains(frame);

		public void BeforeAdvance() { }

		public void Capture(int frame)
		{
			/* the engine stores nothing while off but a pinned frame, and only
			 * multiples of a sparse period (upstream 660) */
			if (CapturePeriod == 0 && !_pins.Contains(frame)) return;
			if (CapturePeriod > 1 && !_storeNext && frame % CapturePeriod != 0) return;
			_storeNext = false;
			_states.Add(frame);
		}

		public bool RestoreTo(int frame)
		{
			if (_states.Contains(frame))
			{
				Frame = frame;
				ClearEditsRun(frame);
				return true;
			}
			/* while off, a state kept in a file is a place to restore from too */
			if (CapturePeriod == 0 && _external.ContainsKey(frame))
			{
				Frame = frame;
				ClearEditsRun(frame);
				return true;
			}
			return false;
		}

		public void InvalidateAfter(int afterFrame)
		{
			_states.RemoveWhere(f => f > afterFrame);
			foreach (var f in _external.Keys.Where(f => f > afterFrame).ToList()) _external.Remove(f);
			/* a machine already past the row is not the movie's until it plays it
			 * from before it (upstream baf4b474) */
			if (Frame > afterFrame) _editedFrom = _editedFrom < 0 ? afterFrame : Math.Min(_editedFrom, afterFrame);
		}

		/// <summary>The first row whose input an edit replaced, or -1; what the engine's ce_session_edits_waiting answers.</summary>
		private int _editedFrom = -1;

		public bool EditsWaiting(int frame) => _editedFrom >= 0 && _editedFrom < frame;

		/// <summary>The first frame the machine was changed outside its movie, or -1; settable, so a test can say one was.</summary>
		public int ChangedAt { get; set; } = -1;

		/// <summary>Put on a frame at or before the edit: what it plays from here is the movie as it now stands.</summary>
		private void ClearEditsRun(int frame)
		{
			if (_editedFrom >= 0 && frame <= _editedFrom) _editedFrom = -1;
		}

		/// <summary>
		/// A file, so the wiring above can be tested: that a movie writes its
		/// history where it says it does, reads it back when the emulator
		/// arrives, and refuses one of another machine. What is IN it is the
		/// engine's business and is proved in engine_state_history.
		/// </summary>
		public bool Save(string path, string machineId, IntPtr movie = default)
		{
			SavesInLine++;
			LastSavePath = path;
			LastSaveMachineId = machineId;
			LastSaveMovie = movie;
			File.WriteAllLines(path, new[] { machineId }
				.Concat(_states.Select(static f => f.ToString())).ToArray());
			return true;
		}

		/// <summary>
		/// Which save a caller asked for, and with what. The engine's writer is
		/// not here, so a queued save happens at once - what is worth pinning is
		/// that a project save asks for the QUEUED one, because waiting for the
		/// history is the freeze that backgrounding it removes.
		/// </summary>
		public int SavesInLine { get; private set; }

		public int SavesQueued { get; private set; }

		/// <summary>null until something has actually been saved.</summary>
		public string? LastSavePath { get; private set; }

		/// <summary>null until something has actually been saved.</summary>
		public string? LastSaveMachineId { get; private set; }

		/// <summary>The log the last save said these states are of; zero when it named none.</summary>
		public IntPtr LastSaveMovie { get; private set; }

		/// <summary>The log the last load checked these states against; zero when it named none.</summary>
		public IntPtr LastLoadMovie { get; private set; }

		public bool SaveLater(string path, string machineId, IntPtr movie = default)
		{
			SavesQueued++;
			return Save(path, machineId, movie);
		}

		public bool SavePending => false;

		public bool SaveWait() => true;

		public bool Load(string path, string machineId, IntPtr movie = default)
		{
			LastLoadMovie = movie;
			_states.Clear();
			try
			{
				var lines = File.ReadAllLines(path);
				// a history of another machine is dropped, not refused: losing it
				// costs replaying and never work
				if (lines.Length > 0 && lines[0] == machineId)
				{
					foreach (var line in lines.Skip(1)) _states.Add(int.Parse(line));
				}
			}
			catch (IOException)
			{
				// no history yet is a cold greenzone, which is not a failure
			}
			if (_states.Count is 0) _states.Add(Frame);
			return true;
		}

		public void Pin(int frame, bool pinned)
		{
			if (pinned) _pins.Add(frame);
			else _pins.Remove(frame);
			/* off, a pinned frame the machine stands on is stored at once */
			if (pinned && CapturePeriod == 0 && Frame == frame) _states.Add(frame);
		}

		public void UnpinAll() => _pins.Clear();

		private readonly System.Collections.Generic.SortedDictionary<int, string> _external = new();

		public void ExternalAdd(int frame, string path) => _external[frame] = path;

		public void ExternalClear() => _external.Clear();

		/// <summary>The states in files the movie offered, for a test that wants to look.</summary>
		public System.Collections.Generic.IReadOnlyDictionary<int, string> External => _external;

		/// <summary>What the movie asked be kept, for a test that wants to look.</summary>
		public System.Collections.Generic.IReadOnlyCollection<int> Pinned => _pins;

		public int LagCount { get; set; }
		public bool IsLagFrame { get; set; }

		/// <summary>This core says nothing about which frames read the input, so there is nothing to forget.</summary>
		public void ForgetInputReadsFrom(int frame) { }

		private InputCallbackSystem _inputCallbacks = new();
		public IInputCallbackSystem InputCallbacks => _inputCallbacks;

		public FakeEmulator()
		{
			_serviceProvider = new(this);
		}

		public bool PollInputOnFrameAdvance = true;

		public void Dispose() { }
		public bool FrameAdvance(IController controller, bool render, bool renderSound = true)
		{
			var played = Frame;
			Frame++;
			ClearEditsRun(played);
			if (PollInputOnFrameAdvance) InputCallbacks.Call();
			return true;
		}

		public void LoadStateBinary(BinaryReader reader)
		{
			Frame = reader.ReadInt32();
			LagCount = reader.ReadInt32();
			IsLagFrame = reader.ReadBoolean();
		}

		public void ResetCounters()
		{
			Frame = 0;
			LagCount = 0;
			IsLagFrame = false;
		}

		public void SaveStateBinary(BinaryWriter writer)
		{
			writer.Write(Frame);
			writer.Write(LagCount);
			writer.Write(IsLagFrame);
		}
	}
}
