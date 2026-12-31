#nullable enable

using System;
using System.Drawing;
using System.IO;
using System.Linq;

using Chimera.Client.Common;
using Chimera.Common;
using Chimera.Emulation.Common;

namespace Chimera.Client.GUI
{
	/// <summary>
	/// Encoding a video, start to finish, as one act.
	///
	/// The old way was three unrelated commands a person had to assemble in the
	/// right order - start the writer, play the movie, stop the writer - and
	/// getting the order wrong produced a file that was empty, short or never
	/// finished. Here the whole thing is one job: it winds the run to the first
	/// frame asked for, reproduces it as fast as the machine will go, writes each
	/// frame out, closes the file, and puts the emulator back exactly where the
	/// person left it.
	///
	/// The run loop drives it. <see cref="StepRunLoop_Core"/> already knows how to
	/// emulate a frame, dump it and keep the sound fed; a job only makes that
	/// happen every iteration, unthrottled, and decides when to stop. Nothing here
	/// emulates anything itself, which is what keeps the encoded frames identical
	/// to the played ones.
	/// </summary>
	public partial class MainForm
	{
		private VideoEncodeJob? _encode;

		/// <summary>True while a video is being written, from Start Encode to the closed file.</summary>
		public bool IsEncodingVideo => _encode?.IsRunning is true;

		/// <summary>
		/// The run loop asks this whether it should keep emulating regardless of
		/// pause, input and every other ordinary reason to sit still.
		/// </summary>
		private bool EncodeWantsFrame => _encode?.IsRunning is true;

		private EncodeVideoForm? _encodeDialog;

		/// <summary>
		/// Opens Encode Video.
		///
		/// Modeless on purpose. A modal window runs its own message loop, and the
		/// loop that would be running is the one that emulates frames - a modal
		/// Encode Video would sit there unable to encode anything.
		/// </summary>
		public void EncodeVideoDialog()
		{
			if (MovieSession.Movie is not ITasMovie movie || movie.NotActive())
			{
				ShowMessageBox(owner: null, "Open a project first: a video is an encode of a run.");
				return;
			}

			// The dialog is modeless and stays open: when it is already open for another project -
			// or this one saved under a new name - its file box still names the old one, so ask it
			// to suggest again. A file the person chose by hand is kept while the project is the
			// same (issue 816).
			var suggested = SuggestedVideoPath(movie);
			if (_encodeDialog is { IsDisposed: false })
			{
				_encodeDialog.SuggestForProject(suggested, movie.Filename);
				_encodeDialog.Focus();
				return;
			}

			var markers = movie.Markers.ToList();

			_encodeDialog = new EncodeVideoForm(
				markers,
				CurrentCaptureSize(),
				Config,
				suggested,
				BeginVideoEncode,
				CancelVideoEncode,
				() => EncodeProgress,
				current => this.ShowFileSaveDialog(
					// an encode is a video: this used to offer the SCREENSHOT
					// filters (png, bmp), which name nothing this dialog can write
					filter: FilesystemFilterSet.Videos,
					initDir: Path.GetDirectoryName(current) ?? Config.PathEntries.AvAbsolutePath(),
					initFileName: Path.GetFileName(current)),
				confirmOverwrite: path => this.ModalMessageBox2(
					caption: "Replace the video?",
					icon: EMsgBoxIcon.Warning,
					text: $"{Path.GetFileName(path)} already exists. Replace it with this encode?"));
			_encodeDialog.SuggestForProject(suggested, movie.Filename);
			_encodeDialog.Show(this);
		}

		/// <summary>The output file Encode Video suggests for a project: in the A/V dumps folder, named for it.</summary>
		private string SuggestedVideoPath(ITasMovie movie)
		{
			var extension = EncodeVideoForm.ExtensionOf(Config.FFmpegCustomCommand) ?? "mp4";
			var name = Path.GetFileNameWithoutExtension(movie.Filename);
			if (string.IsNullOrEmpty(name)) name = Game.FilesystemSafeName();
			return Path.Combine(Config.PathEntries.AvAbsolutePath(), $"{name}.{extension}");
		}

		/// <summary>
		/// The size a frame would be captured at right now, which is what the dialog
		/// offers as the output size. Worked out the way the A/V writer chooser has
		/// always worked it out.
		/// </summary>
		private Size CurrentCaptureSize()
		{
			if (Config.AviCaptureOsd)
			{
				using var captured = CaptureOSD();
				return new(captured.Width, captured.Height);
			}

			return Emulator.HasVideoProvider()
				? new(Emulator.AsVideoProvider().BufferWidth, Emulator.AsVideoProvider().BufferHeight)
				: new(640, 480);
		}

		/// <summary>
		/// Starts an encode. Returns null when it began, or a sentence saying why
		/// it could not - the dialog shows that and stays open.
		/// </summary>
		public string? BeginVideoEncode(VideoEncodeRequest request)
		{
			if (_encode is not null) return "An encode is already running.";
			if (Game.IsNullInstance()) return "No game is loaded.";
			if (MovieSession.Movie is not ITasMovie movie || movie.NotActive())
				return "No movie is loaded. A video is an encode of a run.";
			if (!Emulator.HasSavestates())
				return "This core cannot save states, so a run cannot be wound to a starting frame.";
			if (request.StartFrame < 0 || request.EndFrame < request.StartFrame)
				return "The end marker is before the start marker.";
			if (request.EndFrame >= movie.InputLogLength)
				return $"The movie ends at frame {movie.InputLogLength - 1}.";
			if (string.IsNullOrWhiteSpace(request.OutputPath))
				return "Choose a file to write the video to.";
			if (string.IsNullOrWhiteSpace(request.FFmpegCommand))
				return "The ffmpeg command is empty.";
			if (!FFmpegService.QueryServiceAvailable()) return FFmpegService.MissingMessage;

			var directory = Path.GetDirectoryName(request.OutputPath);
			if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
				return $"There is no folder {directory}.";

			// The capture settings are the ones the A/V writer has always read out
			// of the config, so the dialog writes the person's choices there rather
			// than inventing a second set that would disagree with the first.
			(Config.AVWriterResizeWidth, Config.AVWriterResizeHeight) = request.Width > 0 && request.Height > 0
				? (request.Width, request.Height)
				: (-1, -1);
			Config.AVWriterPad = request.Pad;
			Config.AVWriterOneFile = request.OneFile;
			Config.VideoWriterAudioSyncEffective = Config.VideoWriterAudioSync = request.AudioSync;
			Config.AviCaptureOsd = request.CaptureOsd;
			Config.AviCaptureLua = request.CaptureLua || request.CaptureOsd;

			// Lossless 16x (upstream 443b6262, issue 890) encodes the machine's picture itself, block by
			// block: the on-screen messages are the window's picture, far larger than the machine's, and
			// a picture H.264 levels will not take cannot be written at 16x at all
			if (VideoEncodeRequest.IsLossless16x(request.FFmpegCommand))
			{
				if (request.CaptureOsd) return "Lossless 16x encodes the machine's picture itself, so Capture OSD has to be off.";

				try
				{
					(var output, var disposeOutput) = GetCaptureProvider();
					var (w, h) = (output.BufferWidth, output.BufferHeight);
					disposeOutput?.Invoke();
					if (H264Blocks.Level(w, h, Emulator.VsyncNumerator(), Emulator.VsyncDenominator()) == 0)
					{
						return $"Lossless 16x takes pictures up to {H264Blocks.MaxWidth}x{H264Blocks.MaxHeight} at up to 120 frames a second; this picture is {w}x{h}, so resize it or choose another preset.";
					}
				}
				catch (Exception)
				{
					// measuring only: opening the file surfaces any real failure itself
				}
			}

			// Where the user is, kept as a state file the engine writes: a machine's state
			// can be bigger than a byte array holds (a PlayStation 3's is gigabytes, and the
			// encode refused to start with an overflow, chimera issue 282).
			var restore = movie.NewScratchStatePath("encode-restore");
			try
			{
				Emulator.AsStatable().SaveStateToFile(restore);
			}
			catch (Exception e)
			{
				TryDeleteFile(restore);
				return $"The encode cannot start: the emulator's state could not be kept to come back to ({e.Message}).";
			}

			// Frame 0 is the machine POWERED ON, not the state stored for it: a
			// core whose saved states keep no picture (RPCS3's "Pictures in
			// States") would record the screen from before the encode for its
			// first frames. Powering on means closing the machine, which takes
			// its greenzone with it, so the greenzone is kept in a file of its
			// own and put back when the encode is over (upstream 639).
			//
			// Not while a script is running: its call is on the stack, and
			// closing the machine under it crashes the Lua host (seen here).
			// Frame 0 then loads its state as every other frame does, which is
			// what upstream does while a core's own window holds a frame (610).
			var scriptHeld = Tools.Has<LuaConsole>() && Tools.LuaConsole.AnyScriptRunning;
			var fresh = request.StartFrame == 0 && !scriptHeld;
			string? restoreHistory = null;
			if (fresh)
			{
				restoreHistory = Path.ChangeExtension(movie.NewScratchStatePath("encode-history"), ".history");
				if (movie.States.HeldBytes > 0 && !movie.SaveGreenzoneTo(restoreHistory))
				{
					TryDeleteFile(restoreHistory);
					TryDeleteFile(restore);
					return "The encode cannot start: the green zone could not be kept to come back to.";
				}

				// The machine is opened again from the project in memory, as Restart
				// does but with the window told nothing it does not need: the same
				// movie, markers, branches and settings, from frame 0. It is done
				// before there is a job, so nothing that asks the window what it is
				// doing during the boot sees a half-started encode. A machine that
				// will not open is tried once more; if it will not open then either,
				// the work is saved and the project closed rather than left on a
				// machine that is gone.
				if (!RebootProject(movie) && !RebootProject(movie))
				{
					var detail = SaveWorkAndClose(movie);
					TryDeleteFile(restoreHistory);
					TryDeleteFile(restore);
					return "The encode stopped: the machine could not be powered on again." + detail;
				}
			}

			// Whether it was RECORDING is taken here, before the switch below turns
			// it off: it is one of the things the encode borrows and has to give
			// back.
			_encode = new(request, restore, restoreHistory, MovieSession.ReadOnly, EmulatorPaused, movie.IsRecording());

			// A reproduction, not an authoring session: the movie plays, nothing is
			// recorded over it, and no state is kept from the frames that go by.
			// A reboot opens the project as a fresh one, so these are set after it.
			MovieSession.ReadOnly = true;
			MovieSession.SuppressStateCapture = true;
			if (movie.IsRecording()) movie.SwitchToPlay();

			if (!fresh)
			{
				// Wind to the first frame. Frame zero is the one case that must not
				// load a state (above); every other frame loads the nearest state
				// and plays on, which is exact enough by the core's own setting.
				try
				{
					var landed = movie.States.Nearest(request.StartFrame);
					if (landed < 0 || !movie.States.RestoreTo(landed))
					{
						throw new InvalidOperationException("the state history has no frame at or before it");
					}
					if (landed is 0 && movie.StartsFromSavestate) Emulator.ResetCounters();
				}
				catch (Exception e)
				{
					// the reason is kept here: FinishVideoEncode ends the job, and _encode with it, so reading the message
					// back from it always gave the generic one
					var reason = $"Could not wind the run to frame {request.StartFrame}: {e.Message}";
					FinishVideoEncode(VideoEncodePhase.Failed, reason);
					return reason;
				}
			}

			UnpauseEmulator();

			// one turn of the scripts that wait for a frame, now the machine is
			// unpaused and before the first frame is written: a script waiting in
			// `while client.ispaused() do emu.yield() end` wakes here (upstream
			// 2dbcc1bc #843) and draws onto every encoded frame from the first.
			// Not while a script is running: its call is on the stack (above).
			if (!scriptHeld && Tools.Has<LuaConsole>()) Tools.LuaConsole.ResumeScripts(true);

			AddOnScreenMessage("Encoding video");

			// Already there: nothing to seek, so the video starts now and the very
			// next frame the loop runs is the first one in it. One file at the
			// largest size measures the range first and only then opens the file.
			if (Emulator.Frame >= request.StartFrame)
			{
				var error = _encode.OneFile ? StartMeasuringPass() : OpenEncodeFile();
				if (error is not null) return error;
			}

			return null;
		}

		/// <summary>
		/// The same encode, asked for in one line, for a script or a test. The
		/// picture is whatever the config says it is - a script that wanted a
		/// particular size would have set it - so only the answers a caller cannot
		/// guess are parameters.
		/// </summary>
		public string? BeginVideoEncode(string path, int fromFrame, int toFrame, string ffmpegCommand)
			=> BeginVideoEncode(path, fromFrame, toFrame, ffmpegCommand, null, null);

		/// <summary>
		/// The same encode with the one-file and pad choices made by the caller: a
		/// script asking for one file at the largest size passes true (issue 815).
		/// Null means the window's choice, as the line above reads it.
		/// </summary>
		public string? BeginVideoEncode(string path, int fromFrame, int toFrame, string ffmpegCommand, bool? oneFile, bool? pad)
			=> BeginVideoEncode(new VideoEncodeRequest
			{
				OutputPath = path,
				FFmpegCommand = ffmpegCommand,
				StartFrame = fromFrame,
				EndFrame = toFrame,
				Width = Math.Max(0, Config.AVWriterResizeWidth),
				Height = Math.Max(0, Config.AVWriterResizeHeight),
				Pad = pad ?? Config.AVWriterPad,
				OneFile = oneFile ?? Config.AVWriterOneFile,
				AudioSync = Config.VideoWriterAudioSyncEffective,
				CaptureOsd = Config.AviCaptureOsd,
				CaptureLua = Config.AviCaptureLua,
			});

		/// <summary>Stops an encode early. What was written stays written, and plays.</summary>
		public void CancelVideoEncode()
		{
			if (_encode is null) return;
			if (_encode.IsMeasuring)
			{
				FinishVideoEncode(VideoEncodePhase.Stopped, "Stopped before writing anything.");
			return;
			}
			FinishVideoEncode(VideoEncodePhase.Stopped,
				$"Stopped after {_encode.FramesDone} of {_encode.Request.FrameCount} frames.");
		}

		/// <summary>
		/// Where the encode has got to, for the dialog to draw. A finished job keeps
		/// answering after the run loop has let go of it, so the dialog can say how
		/// it went rather than falling silent the moment it ends.
		/// </summary>
		public VideoEncodeProgress EncodeProgress
			=> (_encode ?? _lastEncode)?.Snapshot(Emulator.Frame)
				?? new(VideoEncodePhase.Idle, 0, 0, 0, 0, null, null);

		/// <summary>
		/// Called by the run loop once a frame has been emulated and dumped. The
		/// dumping already happened in <see cref="AvFrameAdvance"/>; this only
		/// counts it and decides whether the run has reached the end.
		/// </summary>
		private void EncodeAfterFrame()
		{
			if (_encode is null || !_encode.IsRunning) return;

			if (_encode.Phase is VideoEncodePhase.Seeking)
			{
				// still winding: nothing is being written, so nothing to count
				if (Emulator.Frame >= _encode.Request.StartFrame)
					if (_encode.OneFile) StartMeasuringPass(); else OpenEncodeFile();
				return;
			}

			if (_encode.IsMeasuring)
			{
				// first pass: learn each picture's size; nothing is written yet
				NoteMeasureFrame();
				_encode.CountFrame();
				if (Emulator.Frame > _encode.Request.EndFrame) EndMeasuringPass();
				return;
			}

			_encode.CountFrame();
			if (Emulator.Frame > _encode.Request.EndFrame)
			{
				FinishVideoEncode(VideoEncodePhase.Done,
					$"Wrote {_encode.FramesDone} frames to {Path.GetFileName(_encode.Request.OutputPath)}.");
			}
		}

		/// <summary>
		/// Opens the output file and starts the writer. Returns null on success, or
		/// the reason - which also ends the job, because an encode that cannot write
		/// anywhere is over.
		/// </summary>
		private string? OpenEncodeFile()
		{
			if (_encode is null) return null;
			var request = _encode.Request;
			IVideoWriter? writer = null;
			try
			{
				var preset = FFmpegWriterForm.FormatPreset.CustomPreset(request.FFmpegCommand);
				writer = new FFmpegWriter(this);
				writer = Config.VideoWriterAudioSyncEffective ? new VideoStretcher(writer) : new AudioStretcher(writer);
				writer.SetMovieParameters(Emulator.VsyncNumerator(), Emulator.VsyncDenominator());
				(IVideoProvider output, Action? dispose) = GetCaptureProvider();
				writer.SetVideoParameters(output.BufferWidth, output.BufferHeight);
				dispose?.Invoke();
				writer.SetAudioParameters(44100, 2, 16);
				writer.SetVideoCodecToken(preset);
				writer.OpenFile(request.OutputPath);
				_currAviWriter = writer;
			}
			catch (Exception e)
			{
				// as RecordAv does: a writer that got as far as starting ffmpeg would otherwise leave it running
				try { writer?.Dispose(); } catch { /* already failing; the reason below is the one to give */ }
				var reason = $"Could not start writing {Path.GetFileName(request.OutputPath)}: {e.Message}";
				FinishVideoEncode(VideoEncodePhase.Failed, reason);
				return reason;
			}

			ConfigureAvSound();
			_encode.StartEncoding();
			return null;
		}

		/// <summary>
		/// The first pass of one file at the largest size: the run's start is kept
		/// in a scratch state file (as the encode's own start is), so the second
		/// pass can play the same range again to write it. Returns null on success,
		/// or the reason - which also ends the job.
		/// </summary>
		private string? StartMeasuringPass()
		{
			if (_encode is null) return null;
			var movie = MovieSession.Movie as ITasMovie;
			if (movie is null)
			{
				const string reason = "The movie is gone.";
				FinishVideoEncode(VideoEncodePhase.Failed, reason);
				return reason;
			}
			var path = movie.NewScratchStatePath("encode-measure");
			try
			{
				Emulator.AsStatable().SaveStateToFile(path);
			}
			catch (Exception e)
			{
				TryDeleteFile(path);
				var reason = $"The encode cannot measure the picture sizes: {e.Message}.";
				FinishVideoEncode(VideoEncodePhase.Failed, reason);
				return reason;
			}
			_encode.MeasureRestorePath = path;
			_encode.StartMeasuring();
			return null;
		}

		/// <summary>
		/// Notes the picture just played for the measuring pass: its buffer size
		/// and the shape it shows at. A core that draws nothing measurable is
		/// skipped rather than ending the encode.
		/// </summary>
		private void NoteMeasureFrame()
		{
			if (_encode is null) return;
			try
			{
				var video = Emulator.AsVideoProvider();
				if (video.BufferWidth <= 0 || video.BufferHeight <= 0) return;
				var (num, den) = EncodeFit.ShapeOf(video.BufferWidth, video.BufferHeight, video.VirtualWidth, video.VirtualHeight);
				_encode.NotePictureSize(video.BufferWidth, video.BufferHeight, num, den);
			}
			catch { /* a frame with no picture to learn from */ }
		}

		/// <summary>
		/// Between the two passes: what the file holds is settled, the run is wound
		/// back to its start, and the file is opened for the second pass.
		/// </summary>
		private void EndMeasuringPass()
		{
			if (_encode is null) return;
			_encode.SettleFit();
			var path = _encode.MeasureRestorePath;
			_encode.MeasureRestorePath = null;
			try
			{
				if (path is null) throw new InvalidOperationException("the run's start was not kept");
				Emulator.AsStatable().LoadMovieStateFromFile(path);
			}
			catch (Exception e)
			{
				if (path is not null) TryDeleteFile(path);
				FinishVideoEncode(VideoEncodePhase.Failed, $"The encode cannot play the range again: {e.Message}.");
				return;
			}
			if (path is not null) TryDeleteFile(path);
			OpenEncodeFile();
		}

		/// <summary>
		/// Closes the file and gives the emulator back: the frame the person was on,
		/// the movie mode they had, their pause, their sound.
		/// </summary>
		private void FinishVideoEncode(VideoEncodePhase phase, string? message)
		{
			if (_encode is null) return;
			var job = _encode;

			// cleared first: closing the writer and reloading the state both step
			// through code that asks whether an encode is running
			_encode = null;

			// the measuring pass keeps the run's start of its own: whatever ends
			// the job, that scratch state is not the run and is deleted
			if (job.MeasureRestorePath is not null)
			{
				TryDeleteFile(job.MeasureRestorePath);
				job.MeasureRestorePath = null;
			}

			if (_currAviWriter is not null) StopAv();

			MovieSession.SuppressStateCapture = false;
			MovieSession.ReadOnly = job.WasReadOnly;

			// The greenzone belongs to the machine that was closed for an encode
			// from frame 0, and goes back before the state does: the state load
			// would otherwise leave the project with the reboot's empty history
			// (upstream 639).
			if (job.RestoreHistoryPath is not null)
			{
				if (MovieSession.Movie is ITasMovie withHistory && !withHistory.LoadGreenzoneFrom(job.RestoreHistoryPath))
				{
					message = $"{message} The green zone could not be put back.";
				}
				TryDeleteFile(job.RestoreHistoryPath);
			}

			try
			{
				// the state the encode kept is the movie's own machine, put back
				// (upstream e040f65d)
				Emulator.AsStatable().LoadMovieStateFromFile(job.RestoreStatePath);
			}
			catch (Exception e)
			{
				message = $"{message} The emulator could not be put back where it was ({e.Message}); load a state.";
			}
			finally
			{
				TryDeleteFile(job.RestoreStatePath);
			}

			// The movie mode, which the summary above has always promised to give
			// back and nothing actually did (issue #49). BeginVideoEncode switches a
			// recording movie to Play so the encode reproduces the run instead of
			// recording over it, and the state load above cannot undo that: a mode
			// is only restored for a state that arrives through
			// MovieSession.HandleLoadState, and this one goes straight to the core.
			// Left in Play the piano roll takes no input at all, which is why
			// loading a branch or a savestate - both of which DO go through
			// HandleLoadState - appeared to repair it.
			if (job.WasRecording && MovieSession.Movie.IsActive() && !MovieSession.Movie.IsRecording())
			{
				MovieSession.Movie.SwitchToRecord();
			}

			if (job.WasPaused) PauseEmulator();
			Tools.UpdateToolsBefore();
			UpdateToolsAfter();

			job.Finish(phase, message);
			_lastEncode = job;
			AddOnScreenMessage(phase switch
			{
				VideoEncodePhase.Done => "Video encoded",
				VideoEncodePhase.Stopped => "Encoding stopped",
				_ => "Encoding failed",
			});
		}

		/// <summary>
		/// The finished job, so <see cref="EncodeProgress"/> can still say how it
		/// went after the run loop has let go of it.
		/// </summary>
		private VideoEncodeJob? _lastEncode;

		/// <summary>
		/// The machine could not be powered on again, twice: the work goes to a
		/// project file of its own, and the project is closed rather than left on a
		/// machine that is gone (upstream 639). The sentence returned says where it
		/// went, or why it did not go anywhere.
		/// </summary>
		private string SaveWorkAndClose(ITasMovie movie)
		{
			string path;
			try
			{
				if (_openProject is null) return " The project is still open.";
				var folder = ProjectCache.DirectoryFor(_openProject.Id);
				Directory.CreateDirectory(folder);
				path = Path.Combine(folder, "inputs-after-failed-encode.chimeraProject");
			}
			catch (Exception e)
			{
				return $" The inputs could not be saved ({e.Message}).";
			}

			FileWriteResult saved;
			try
			{
				saved = movie.SaveWorkTo(path);
			}
			catch (Exception e)
			{
				return $" The inputs could not be saved ({e.Message}).";
			}

			if (saved.IsError)
				return $" The inputs could not be saved ({saved.UserFriendlyErrorMessage()}); the project is still open.";

			movie.ClearChanges();
			CloseProject();
			return $" The inputs were saved to {path} and the project was closed.";
		}

		/// <summary>Removes a file the encode made for itself; one that cannot go is left.</summary>
		private static void TryDeleteFile(string path)
		{
			try
			{
				if (File.Exists(path)) File.Delete(path);
			}
			catch (IOException) { }
			catch (UnauthorizedAccessException) { }
		}
	}
}
