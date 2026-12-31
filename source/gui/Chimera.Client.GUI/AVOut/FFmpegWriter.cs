using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Diagnostics;

using Chimera.Client.Common;
using Chimera.Common;
using Chimera.Common.PathExtensions;
using Chimera.Emulation.Common;

namespace Chimera.Client.GUI
{
	/// <summary>
	/// uses pipes to launch an external ffmpeg process and encode
	/// </summary>
	[VideoWriter("ffmpeg", "FFmpeg writer", "Uses an external FFMPEG process to encode video and audio.  Various formats supported.  Splits on resolution change.")]
	public class FFmpegWriter : IVideoWriter
	{
		private readonly IDialogParent _dialogParent;

		/// <summary>
		/// handle to external ffmpeg process
		/// </summary>
		private Process _ffmpeg;

		/// <summary>
		/// the commandline actually sent to ffmpeg; for informative purposes
		/// </summary>
		private string _commandline;

		/// <summary>
		/// current file segment (for multires)
		/// </summary>
		private int _segment;

		/// <summary>
		/// base filename before segment number is attached
		/// </summary>
		private string _baseName;

		/// <summary>
		/// recent lines in ffmpeg's stderr, for informative purposes
		/// </summary>
		private Queue<string> _stderr;

		/// <summary>
		/// number of lines of stderr to buffer
		/// </summary>
		private const int Consolebuffer = 5;

		/// <summary>
		/// muxer handle for the current segment
		/// </summary>
		private NutMuxer _muxer;

		/// <summary>
		/// Sound that arrived before the first frame did, waiting for the file to
		/// be opened. See <see cref="AddFrame"/>.
		/// </summary>
		private List<short[]> _samplesBeforeFirstFrame;

		/// <summary>a second of stereo 44.1kHz, which is far more than the wait can be</summary>
		private const int MaxSamplesBeforeFirstFrame = 44100 * 2;

		private int _samplesBuffered;

		/// <summary>
		/// codec token in use
		/// </summary>
		private FFmpegWriterForm.FormatPreset _token;

		/// <summary>
		/// file extension actually used
		/// </summary>
		private string _ext;

		/// <summary>The lossless 16x preset (issue 890): the picture is made H.264 here, block by block,
		/// and ffmpeg only copies it into the file.</summary>
		private bool _lossless16x;

		private H264Blocks? _blocks;

		public FFmpegWriter(IDialogParent dialogParent) => _dialogParent = dialogParent;

		public void SetFrame(int frame)
		{
		}

		/// <summary>
		/// Names the file. It is not created until the first frame arrives - see
		/// <see cref="AddFrame"/> for why.
		/// </summary>
		public void OpenFile(string baseName)
		{
			var (dir, fileNoExt, ext) = baseName.SplitPathToDirFileAndExt();
			_baseName = Path.Combine(dir!, fileNoExt);
			_ext = ext;
			_segment = 0;
		}

		/// <summary>
		/// starts an ffmpeg process and sets up associated sockets
		/// </summary>
		private void OpenFileSegment()
		{
			try
			{
				// the 16x preset names a codec only this window has: ffmpeg copies the H.264 it is handed
				var commandline = _lossless16x
					? string.Join(" ", _token.Commandline.Split(' ').Select(w => w.Trim('"') == "chimera_16x" ? "copy" : w))
					: _token.Commandline;
				_ffmpeg = OSTailoredCode.ConstructSubshell(
					FFmpegService.FFmpegPath,
					$"-y -f nut -i - {commandline} \"{_baseName}{(_segment == 0 ? string.Empty : $"_{_segment}")}{_ext}\"",
					checkStdout: false,
					checkStderr: true // ffmpeg sends informative display to stderr, and nothing to stdout
				);

				_commandline = $"ffmpeg {_ffmpeg.StartInfo.Arguments}";

				_ffmpeg.ErrorDataReceived += StderrHandler;

				_stderr = new Queue<string>(Consolebuffer);

				_ffmpeg.Start();
			}
			catch
			{
				_ffmpeg.Dispose();
				_ffmpeg = null;
				throw;
			}

			_ffmpeg.BeginErrorReadLine();

			_blocks = _lossless16x ? new H264Blocks(_width, _height, _fpsnum, _fpsden) : null;
			_muxer = new NutMuxer(
				_lossless16x ? _width * H264Blocks.Side : _width,
				_lossless16x ? _height * H264Blocks.Side : _height,
				_fpsnum, _fpsden, _sampleRate, _channels, _ffmpeg.StandardInput.BaseStream,
				_blocks?.Headers);
		}

		/// <summary>
		/// saves stderr lines from ffmpeg in a short queue
		/// </summary>
		private void StderrHandler(object p, DataReceivedEventArgs line)
		{
			if (!string.IsNullOrEmpty(line.Data))
			{
				if (_stderr.Count == Consolebuffer)
				{
					_stderr.Dequeue();
				}

				_stderr.Enqueue($"{line.Data}\n");
			}
		}

		/// <summary>
		/// finishes an ffmpeg process
		/// </summary>
		private void CloseFileSegment()
		{
			_muxer.Finish();
			//ffmpeg.StandardInput.Close();

			// how long should we wait here?
			if (_ffmpeg.WaitForExit(20000))
			{
				// Known MS bug: WaitForExit(time) waits for the process to exit but doesn't wait for event handling to finish.
				//               If WaitForExit(time) returns true, this call waits for message pump to clear out events.
				_ffmpeg.WaitForExit();
			}
			_ffmpeg.Dispose();
			_ffmpeg = null;
			_stderr = null;
			_commandline = null;
			_muxer = null;
			_blocks = null;
		}


		public void CloseFile()
		{
			/* A recording that was asked for and stopped before the machine drew
			 * anything never opened a file, and there is nothing to close. */
			if (_ffmpeg != null) CloseFileSegment();
			_samplesBeforeFirstFrame = null;
			_samplesBuffered = 0;
			_baseName = null;
		}

		/// <summary>
		/// Writes out whatever sound arrived while the file was still waiting for
		/// its first frame.
		/// </summary>
		private void FlushSamplesBeforeFirstFrame()
		{
			if (_samplesBeforeFirstFrame == null) return;
			var pending = _samplesBeforeFirstFrame;
			_samplesBeforeFirstFrame = null;
			_samplesBuffered = 0;
			foreach (var s in pending) AddSamples(s);
		}

		/// <summary>
		/// returns a string containing the commandline sent to ffmpeg and recent console (stderr) output
		/// </summary>
		private string FfmpegGetError()
		{
			if (_ffmpeg.StartInfo.RedirectStandardError)
			{
				_ffmpeg.CancelErrorRead();
			}

			var s = new StringBuilder();
			s.Append(_commandline);
			s.Append('\n');
			while (_stderr.Count > 0)
			{
				var foo = _stderr.Dequeue();
				s.Append(foo);
			}

			return s.ToString();
		}

		/// <exception cref="Exception">FFmpeg call failed</exception>
		public void AddFrame(IVideoProvider source)
		{
			if (_ffmpeg == null)
			{
				/* The first frame is the first moment anybody knows how big the
				 * picture is.
				 *
				 * A core that has not run a frame yet reports the CAPACITY of its
				 * video buffer, because that is all it has to report - the ares
				 * core declares 1280x576 so that a Nintendo 64 fits, and a Game
				 * Boy in it draws 160x144. Opening the file when recording starts
				 * therefore wrote a header for a picture no machine was going to
				 * draw, and the first real frame then had to start a second
				 * segment: every recording came out as an empty foo.avi plus the
				 * actual foo_1.avi, and the name the person asked for was the
				 * useless one. */
				_width = source.BufferWidth;
				_height = source.BufferHeight;
				OpenFileSegment();
				FlushSamplesBeforeFirstFrame();
			}
			else if (source.BufferWidth != _width || source.BufferHeight != _height)
			{
				SetVideoParameters(source.BufferWidth, source.BufferHeight);
			}

			if (_ffmpeg.HasExited)
			{
				throw new Exception($"unexpected ffmpeg death:\n{FfmpegGetError()}");
			}

			var video = source.GetVideoBuffer();
			try
			{
				if (_blocks is { } blocks)
				{
					var coded = blocks.Encode(MemoryMarshal.Cast<int, uint>(video.AsSpan(0, _width * _height)));
					_muxer.WriteH264Frame(coded.Bytes, coded.Key);
				}
				else
				{
					_muxer.WriteVideoFrame(video.AsSpan(0, _width * _height));
				}
			}
			catch
			{
				_dialogParent.DialogController.ShowMessageBox($"Exception! ffmpeg history:\n{FfmpegGetError()}");
				throw;
			}

			// have to do binary write!
			//ffmpeg.StandardInput.BaseStream.Write(b, 0, b.Length);
		}

		public IDisposable AcquireVideoCodecToken(Config config)
		{
			if (!FFmpegService.QueryServiceAvailable())
			{
				_dialogParent.DialogController.ShowMessageBox(FFmpegService.MissingMessage);
				return null;
			}
			return FFmpegWriterForm.DoFFmpegWriterDlg(_dialogParent.AsWinFormsHandle(), config);
		}

		/// <exception cref="ArgumentException"><paramref name="token"/> does not inherit <see cref="FFmpegWriterForm.FormatPreset"/></exception>
		public void SetVideoCodecToken(IDisposable token)
		{
			if (token is FFmpegWriterForm.FormatPreset preset)
			{
				_token = preset;
				_lossless16x = VideoEncodeRequest.IsLossless16x(preset.Commandline);
			}
			else
			{
				throw new ArgumentException(message: $"{nameof(FFmpegWriter)} can only take its own codec tokens!", paramName: nameof(token));
			}
		}

		/// <summary>
		/// video params
		/// </summary>
		private int _fpsnum, _fpsden, _width, _height, _sampleRate, _channels;

		public void SetMovieParameters(int fpsNum, int fpsDen)
		{
			_fpsnum = fpsNum;
			_fpsden = fpsDen;
		}

		public void SetVideoParameters(int width, int height)
		{
			_width = width;
			_height = height;

			/* ffmpeg theoretically supports variable resolution videos, but in practice that's not handled very well.
			 * so we start a new segment.
			 */
			if (_ffmpeg != null)
			{
				CloseFileSegment();
				_segment++;
				OpenFileSegment();
			}
		}


		public void SetMetaData(string gameName, string authors, ulong lengthMS, ulong rerecords)
		{
			// can be implemented with ffmpeg "-metadata" parameter???
			// nyi
		}

		public void Dispose()
		{
			if (_ffmpeg != null)
			{
				CloseFile();
			}
		}

		/// <exception cref="Exception">FFmpeg call failed</exception>
		public void AddSamples(short[] samples)
		{
			if (_ffmpeg == null)
			{
				/* Sound before the first frame: the writer's A/V sync drops a
				 * video frame when too little sound came with it, and a machine
				 * whose audio starts slowly (the Nintendo 64 runs at half rate
				 * until the game programs its DAC) can drop several before the
				 * first one is kept. That sound is still part of the recording,
				 * so it waits here rather than being thrown away.
				 *
				 * The caller owns its array and reuses it, so this keeps a copy. */
				if (_baseName == null || samples.Length == 0) return;
				if (_samplesBuffered + samples.Length > MaxSamplesBeforeFirstFrame) return;
				_samplesBeforeFirstFrame ??= new List<short[]>();
				_samplesBeforeFirstFrame.Add((short[]) samples.Clone());
				_samplesBuffered += samples.Length;
				return;
			}

			if (_ffmpeg.HasExited)
			{
				throw new Exception($"unexpected ffmpeg death:\n{FfmpegGetError()}");
			}

			if (samples.Length == 0)
			{
				// has special meaning for the muxer, so don't pass on
				return;
			}

			try
			{
				_muxer.WriteAudioFrame(samples);
			}
			catch
			{
				_dialogParent.DialogController.ShowMessageBox($"Exception! ffmpeg history:\n{FfmpegGetError()}");
				throw;
			}
		}

		/// <exception cref="ArgumentOutOfRangeException"><paramref name="bits"/> is not <c>16</c></exception>
		public void SetAudioParameters(int sampleRate, int channels, int bits)
		{
			if (bits != 16)
			{
				throw new ArgumentOutOfRangeException(nameof(bits), "Sampling depth must be 16 bits!");
			}

			this._sampleRate = sampleRate;
			this._channels = channels;
		}

		public string DesiredExtension()
		{
			// this needs to interface with the codec token
			return _token.Extension;
		}

		public void SetDefaultVideoCodecToken(Config config)
		{
			_token = FFmpegWriterForm.FormatPreset.GetDefaultPreset(config);
		}

		public bool UsesAudio => true;

		public bool UsesVideo => true;
	}
}
