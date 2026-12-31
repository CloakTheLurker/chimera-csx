#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Chimera.Client.GUI
{
	/// <summary>
	/// What a person asked for when they pressed Start Encode: an output file, the
	/// ffmpeg command that fills it, the stretch of the run to reproduce, and the
	/// shape of the picture to hand ffmpeg.
	/// </summary>
	public sealed class VideoEncodeRequest
	{
		public string OutputPath = "";

		/// <summary>the middle of the ffmpeg command line - codecs, format, options</summary>
		public string FFmpegCommand = "";

		/// <summary>first movie frame to appear in the video, inclusive</summary>
		public int StartFrame;

		/// <summary>last movie frame to appear in the video, inclusive</summary>
		public int EndFrame;

		/// <summary>0 for "the size the core draws"</summary>
		public int Width;

		public int Height;

		/// <summary>letterbox rather than scale, when a size is given</summary>
		public bool Pad;

		/// <summary>
		/// One file at the largest picture size seen (issue 815): with no output size set, the run
		/// is played once to find the largest picture, then written once at that size.
		/// </summary>
		public bool OneFile;

		/// <summary>
		/// Stretch the video to fit the audio rather than the other way round. The
		/// same choice the A/V writer chooser has always offered.
		/// </summary>
		public bool AudioSync;

		public bool CaptureOsd;

		public bool CaptureLua;

		public int FrameCount => EndFrame - StartFrame + 1;

		/// <summary>Whether a command names the lossless 16x preset (upstream 443b6262, issue 890): the word
		/// chimera_16x, which this window replaces with copy when it starts ffmpeg, the H.264 being made here.</summary>
		public static bool IsLossless16x(string command)
		{
			foreach (var word in command.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
			{
				if (word.Trim('"') == "chimera_16x") return true;
			}
			return false;
		}
	}

	/// <summary>How far along an encode is, as the dialog wants to say it.</summary>
	public readonly struct VideoEncodeProgress
	{
		public readonly VideoEncodePhase Phase;
		public readonly int FramesDone;
		public readonly int FramesTotal;
		public readonly int CurrentFrame;
		public readonly double FramesPerSecond;
		/// <summary>The average rate over this pass so far, beside the recent one (upstream 084dbd7e, issue 864).</summary>
		public readonly double AverageFramesPerSecond;
		public readonly TimeSpan? Remaining;
		public readonly string? Message;
		/// <summary>Which step a two-step encode is on ("Step 1 of 2"), or null for one step.</summary>
		public readonly string? Step;

		/// <summary>
		/// The loudest sample in each channel of the frame just written, as a
		/// fraction of full scale. The speakers are muted during an encode, so
		/// these are the only sign that sound is going into the file.
		/// </summary>
		public readonly double PeakLeft;

		public readonly double PeakRight;

		public VideoEncodeProgress(
			VideoEncodePhase phase,
			int framesDone,
			int framesTotal,
			int currentFrame,
			double framesPerSecond,
			TimeSpan? remaining,
			string? message,
			double peakLeft = 0,
			double peakRight = 0,
			string? step = null,
			double averageFramesPerSecond = 0)
		{
			Phase = phase;
			FramesDone = framesDone;
			FramesTotal = framesTotal;
			CurrentFrame = currentFrame;
			FramesPerSecond = framesPerSecond;
			AverageFramesPerSecond = averageFramesPerSecond;
			Remaining = remaining;
			Message = message;
			Step = step;
			PeakLeft = peakLeft;
			PeakRight = peakRight;
		}
	}

	/// <summary>
	/// The fit arithmetic for one file at the largest picture size (issue 815): pure functions,
	/// so the witness and the window tests can pin them without opening the dialog.
	/// A pixel shape is (width shown per pixel wide, height shown per pixel tall), reduced;
	/// (1, 1) is square.
	/// </summary>
	public static class EncodeFit
	{
		/// <summary>The shape a w-by-h picture shows at when its shown size is vw-by-vh; (1, 1) when degenerate.</summary>
		public static (long Num, long Den) ShapeOf(int w, int h, int vw, int vh)
		{
			if (w <= 0 || h <= 0 || vw <= 0 || vh <= 0) return (1, 1);
			var num = (long)vw * h;
			var den = (long)vh * w;
			var g = Gcd(num, den);
			return (num / g, den / g);
		}

		/// <summary>A w-by-h picture of the given shape, made the file's shape: stretched along the side that keeps every pixel.</summary>
		public static (int W, int H) FitSize(int w, int h, long num, long den, long fitNum, long fitDen)
		{
			var n = num * fitDen;
			var d = den * fitNum;
			if (n == d || n <= 0 || d <= 0) return (w, h);
			if (n > d) return ((int)((long)w * n + d / 2) / (int)d, h);
			return (w, (int)((long)h * d + n / 2) / (int)n);
		}

		/// <summary>
		/// What every seen picture is written at: the largest fitted size. Pictures of one pixel shape
		/// keep it; pictures of different shapes are written in square pixels. Nothing seen means no fit.
		/// </summary>
		public static (bool Fitted, int FitW, int FitH, long ShapeNum, long ShapeDen) Settle(IEnumerable<(int W, int H, long Num, long Den)> seen)
		{
			var list = seen.ToList();
			if (list.Count == 0) return (false, 0, 0, 1, 1);
			(long Num, long Den) shape = (list[0].Num, list[0].Den);
			if (list.Any(t => t.Num != shape.Num || t.Den != shape.Den)) shape = (1, 1);
			var fitW = 0;
			var fitH = 0;
			foreach (var (w, h, num, den) in list)
			{
				var (fw, fh) = FitSize(w, h, num, den, shape.Num, shape.Den);
				fitW = Math.Max(fitW, fw);
				fitH = Math.Max(fitH, fh);
			}
			return (true, fitW, fitH, shape.Num, shape.Den);
		}

		private static long Gcd(long a, long b)
		{
			a = Math.Abs(a);
			b = Math.Abs(b);
			while (b != 0) { var t = a % b; a = b; b = t; }
			return a == 0 ? 1 : a;
		}
	}

	public enum VideoEncodePhase
	{
		/// <summary>nothing is running</summary>
		Idle,

		/// <summary>winding the run to the first frame, with nothing written out</summary>
		Seeking,

		/// <summary>playing the range once to learn each picture's size (one file at the largest size)</summary>
		Measuring,

		/// <summary>reproducing the run into the file</summary>
		Encoding,

		/// <summary>the file is finished and closed</summary>
		Done,

		/// <summary>stopped early; the file holds what got as far as being written</summary>
		Stopped,

		/// <summary>something went wrong, and <see cref="VideoEncodeProgress.Message"/> says what</summary>
		Failed,
	}

	/// <summary>
	/// One encode, from the moment Start Encode is pressed to the moment the file
	/// is closed. It holds no emulator and drives nothing - the main form's run
	/// loop advances it a frame at a time and this only decides what that means:
	/// which phase we are in, how far along, and how much longer.
	/// </summary>
	internal sealed class VideoEncodeJob
	{
		internal VideoEncodeJob(
			VideoEncodeRequest request,
			string restoreStatePath,
			string? restoreHistoryPath,
			bool wasReadOnly,
			bool wasPaused,
			bool wasRecording)
		{
			Request = request;
			RestoreStatePath = restoreStatePath;
			RestoreHistoryPath = restoreHistoryPath;
			WasReadOnly = wasReadOnly;
			WasPaused = wasPaused;
			WasRecording = wasRecording;
			Phase = VideoEncodePhase.Seeking;
			_startedAt = DateTime.UtcNow;
		}

		internal VideoEncodeRequest Request { get; }

		/// <summary>
		/// where the user was before the encode borrowed the emulator: a state file, because a
		/// state can be bigger than a byte array (a PlayStation 3's is gigabytes, chimera issue 282)
		/// </summary>
		internal string RestoreStatePath { get; }

		/// <summary>
		/// The greenzone kept while the machine was powered on again for an encode
		/// from frame 0 (upstream 639), or null when the machine was not closed.
		/// </summary>
		internal string? RestoreHistoryPath { get; }

		internal bool WasReadOnly { get; }

		internal bool WasPaused { get; }

		/// <summary>
		/// Whether the movie was being RECORDED when the encode borrowed it. An
		/// encode reproduces a run rather than authoring one, so it switches
		/// recording off - and that has to be switched back on afterwards, because
		/// a movie left in Play takes no input from the piano roll at all.
		/// </summary>
		internal bool WasRecording { get; }

		internal VideoEncodePhase Phase { get; private set; }

		internal int FramesDone { get; private set; }

		internal string? Message { get; private set; }

		/// <summary>true once the file is open and frames are going into it</summary>
		internal bool IsEncoding => Phase is VideoEncodePhase.Encoding;

		/// <summary>true while the range is played once to learn each picture's size (issue 815)</summary>
		internal bool IsMeasuring => Phase is VideoEncodePhase.Measuring;

		internal bool IsRunning => Phase is VideoEncodePhase.Seeking or VideoEncodePhase.Measuring or VideoEncodePhase.Encoding;

		/// <summary>
		/// One file at the largest size: with no output size asked for, the range is played once
		/// first to find its largest picture, and every frame is then written at that size (issue 815).
		/// </summary>
		internal bool OneFile => Request.OneFile && Request.Width <= 0 && Request.Height <= 0;

		/// <summary>Each distinct picture seen while measuring: its size and pixel shape.</summary>
		internal List<(int W, int H, long Num, long Den)> SeenSizes { get; } = new();

		/// <summary>Whether the measuring pass settled on a picture to write, and which.</summary>
		internal bool Fitted { get; private set; }
		internal int FitW { get; private set; }
		internal int FitH { get; private set; }
		internal long FitShapeNum { get; private set; } = 1;
		internal long FitShapeDen { get; private set; } = 1;

		/// <summary>A scratch state file holding the run's start for the second pass (issue 815).</summary>
		internal string? MeasureRestorePath { get; set; }

		/// <summary>Notes one measured picture's size and pixel shape.</summary>
		internal void NotePictureSize(int w, int h, long shapeNum, long shapeDen)
		{
			var seen = (w, h, shapeNum, shapeDen);
			if (!SeenSizes.Contains(seen)) SeenSizes.Add(seen);
		}

		/// <summary>
		/// Between the two passes: what every frame is written at. Pictures of one pixel shape
		/// keep it; pictures of different shapes are written in square pixels. Nothing measured
		/// means no fit, and the encode writes as it would without the option.
		/// </summary>
		internal void SettleFit()
		{
			var (fitted, fitW, fitH, shapeNum, shapeDen) = EncodeFit.Settle(SeenSizes);
			Fitted = fitted;
			FitW = fitW;
			FitH = fitH;
			FitShapeNum = shapeNum;
			FitShapeDen = shapeDen;
		}

		/// <summary>
		/// A frame's picture, first made the file's pixel shape so it is shown as the machine
		/// shows it (issue 815).
		/// </summary>
		internal (int W, int H) FitPicture(int w, int h, long shapeNum, long shapeDen)
			=> EncodeFit.FitSize(w, h, shapeNum, shapeDen, FitShapeNum, FitShapeDen);

		private DateTime _startedAt;

		// A short trailing window rather than the whole run: an encode's speed
		// changes with what is on screen, and the useful question is how fast it is
		// going NOW, which is also what makes the estimate follow the truth.
		private const int WindowFrames = 120;
		private DateTime _windowStart;
		private int _windowFrames;
		private double _fps;

		/// <summary>The run reached the first frame; frames from here go in the file.</summary>
		internal void StartEncoding()
		{
			Phase = VideoEncodePhase.Encoding;
			ResetCount();
		}

		/// <summary>The run reached the first frame to measure it; nothing is written yet.</summary>
		internal void StartMeasuring()
		{
			Phase = VideoEncodePhase.Measuring;
			ResetCount();
		}

		/// <summary>The second pass starts over: the count and the speed are the pass's own.</summary>
		internal void ResetCount()
		{
			_startedAt = _windowStart = DateTime.UtcNow;
			_windowFrames = 0;
			FramesDone = 0;
			_fps = 0;
		}

		/// <summary>
		/// The samples that just went into the file, so the dialog can show that
		/// there is sound in it. Interleaved stereo, 16 bit, as the writer takes
		/// them; an odd tail is ignored rather than read past.
		/// </summary>
		internal void NoteAudio(short[] samples, int sampleCount)
		{
			int left = 0, right = 0;
			var pairs = Math.Min(sampleCount, samples.Length / 2);
			for (var i = 0; i < pairs; i++)
			{
				var l = Math.Abs((int)samples[i * 2]);
				var r = Math.Abs((int)samples[(i * 2) + 1]);
				if (l > left) left = l;
				if (r > right) right = r;
			}

			// short.MinValue has no positive counterpart, so the scale is 32768
			_peakLeft = left / 32768.0;
			_peakRight = right / 32768.0;
		}

		private double _peakLeft, _peakRight;

		/// <summary>One more frame is in the file.</summary>
		internal void CountFrame()
		{
			FramesDone++;
			_windowFrames++;
			var elapsed = (DateTime.UtcNow - _windowStart).TotalSeconds;
			if (_windowFrames < WindowFrames && elapsed < 1.0) return;
			if (elapsed > 0) _fps = _windowFrames / elapsed;
			_windowStart = DateTime.UtcNow;
			_windowFrames = 0;
		}

		internal void Finish(VideoEncodePhase phase, string? message = null)
		{
			Phase = phase;
			Message = message;
		}

		internal VideoEncodeProgress Snapshot(int currentFrame)
		{
			var total = Request.FrameCount;
			double fps = _fps;
			if (fps <= 0 && FramesDone > 0)
			{
				// before the first window closes, anything is better than nothing
				var elapsed = (DateTime.UtcNow - _startedAt).TotalSeconds;
				if (elapsed > 0) fps = FramesDone / elapsed;
			}

			TimeSpan? remaining = null;
			if (Phase is VideoEncodePhase.Encoding && fps > 0)
			{
				remaining = TimeSpan.FromSeconds(Math.Max(0, total - FramesDone) / fps);
			}

			string? step = null;
			if (OneFile && IsMeasuring) step = "Step 1 of 2";
			else if (OneFile && Fitted) step = $"Step 2 of 2 ({FitW}x{FitH})";
			var averageElapsed = (DateTime.UtcNow - _startedAt).TotalSeconds;
			var average = averageElapsed > 0 ? FramesDone / averageElapsed : 0;
			return new(Phase, FramesDone, total, currentFrame, fps, remaining, Message, _peakLeft, _peakRight, step, average);
		}
	}
}
