using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

using Chimera.Client.GUI;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// Lossless H.264 at 16 times the size (H264Blocks, upstream 443b6262): the level
	/// reckoning and the headers and key cadence are checked directly; when an ffmpeg
	/// is to hand (CHIMERA_FFMPEG, else PATH), pictures written as Encode Video writes
	/// them (H264Blocks into NUT, ffmpeg copying into MP4) are decoded back and every
	/// block centre compared with the colour BT.709 worked out from the source pixel.
	/// One wrong bit tears the rest of a frame, so a frame that compares equal was
	/// written right - and a stream broken on purpose must be seen as broken.
	/// </summary>
	[TestClass]
	public class H264BlocksTests
	{
		[TestMethod]
		public void LevelsMatchTheDecoderLimits()
		{
			Assert.AreEqual(60, H264Blocks.Level(16, 16, 60, 1));
			Assert.AreEqual(61, H264Blocks.Level(256, 544, 60, 1));
			Assert.AreEqual(62, H264Blocks.Level(256, 544, 120, 1));
			Assert.AreEqual(0, H264Blocks.Level(257, 16, 60, 1), "wider than the largest level takes");
			Assert.AreEqual(0, H264Blocks.Level(256, 545, 60, 1), "taller than the largest level takes");
			Assert.AreEqual(0, H264Blocks.Level(256, 544, 121, 1), "faster than the largest level keeps up with");
			Assert.AreEqual(0, H264Blocks.Level(16, 16, 0, 1));
			Assert.AreEqual(0, H264Blocks.Level(16, 16, 60, 0));
		}

		[TestMethod]
		public void HeadersAndKeyCadence()
		{
			var blocks = new H264Blocks(8, 4, 60, 1);
			var headers = blocks.Headers;
			CollectionAssert.AreEqual(new byte[] { 0, 0, 0, 1, 0x67 }, headers.Take(5).ToArray(), "the sequence header stands alone");
			Assert.IsTrue(Contains(headers, new byte[] { 0, 0, 0, 1, 0x68 }), "the picture header follows it");
			// the SPS level byte follows profile and constraint bytes: 66 (Baseline), 0xC0, level
			Assert.AreEqual(H264Blocks.Level(8, 4, 60, 1), headers[7]);

			var solid = new uint[8 * 4];
			for (var i = 0; i < solid.Length; i++) solid[i] = 0xFF000000u | ((uint) (i * 37 % 256) << 16) | ((uint) (i * 91 % 256) << 8) | (uint) (i * 53 % 256);
			var first = blocks.Encode(solid);
			Assert.IsTrue(first.Key, "the first frame stands alone");
			CollectionAssert.AreEqual(new byte[] { 0, 0, 0, 1, 0x65 }, first.Bytes.Take(5).ToArray());
			var firstLength = first.Bytes.Length;

			var again = blocks.Encode(solid);
			Assert.IsFalse(again.Key);
			Assert.IsTrue(again.Bytes.Length < firstLength / 4,
				$"an unchanged frame is one skip run ({again.Bytes.Length} bytes against the key frame's {firstLength})");

			for (var i = 2; i < H264Blocks.KeyEvery; i++) Assert.IsFalse(blocks.Encode(solid).Key, $"frame {i} is no key frame");
			Assert.IsTrue(blocks.Encode(solid).Key, $"frame {H264Blocks.KeyEvery} stands alone again");
		}

		[TestMethod]
		public void ThePresetIsLossless16x()
		{
			var preset = EncodeVideoForm.Presets.FirstOrDefault(p => p.Name == "Lossless 16x for pixel games");
			Assert.IsNotNull(preset, "Encode Video offers the preset");
			Assert.IsTrue(VideoEncodeRequest.IsLossless16x(preset!.Command));
			Assert.IsFalse(VideoEncodeRequest.IsLossless16x("-c:v libx264 -f mp4"));
		}

		[TestMethod]
		public void DecodedBlocksComeBackAsWritten()
		{
			var ffmpeg = FindFfmpeg();
			if (ffmpeg is null) Assert.Inconclusive("no ffmpeg to hand (CHIMERA_FFMPEG or PATH)");

			var frames = Clip();
			var dir = Path.Combine(Path.GetTempPath(), $"chimera-16x-{Guid.NewGuid():N}");
			Directory.CreateDirectory(dir);
			try
			{
				var nut = Path.Combine(dir, "clip.nut");
				var packets = WriteNut(nut, frames, breakFrame: -1);
				var mp4 = Path.Combine(dir, "clip.mp4");
				Assert.IsTrue(RunFfmpeg(ffmpeg!, $"-y -f nut -i \"{nut}\" -c:v copy -f mp4 \"{mp4}\""));
				var raw = Path.Combine(dir, "clip.raw");
				Assert.IsTrue(RunFfmpeg(ffmpeg!, $"-y -i \"{mp4}\" -f rawvideo -pix_fmt rgb24 \"{raw}\""));
				Verify(raw, frames, 16, 8, "the written clip");

				// broken on purpose: one bit turned over in the third frame's packet, as upstream's test does
				var brokenNut = Path.Combine(dir, "broken.nut");
				WriteNut(brokenNut, frames, breakFrame: 2);
				var brokenMp4 = Path.Combine(dir, "broken.mp4");
				var brokenRaw = Path.Combine(dir, "broken.raw");
				var copied = RunFfmpeg(ffmpeg!, $"-y -f nut -i \"{brokenNut}\" -c:v copy -f mp4 \"{brokenMp4}\"");
				var decoded = copied && RunFfmpeg(ffmpeg!, $"-y -i \"{brokenMp4}\" -f rawvideo -pix_fmt rgb24 \"{brokenRaw}\"");
				Assert.IsFalse(decoded && Matches(brokenRaw, frames, 16, 8),
					"a stream with a bit turned over must not come back as the clip");
			}
			finally
			{
				try { Directory.Delete(dir, recursive: true); } catch (IOException) { }
			}
		}

		private static List<uint[]> Clip()
		{
			const int w = 16, h = 8;
			var rng = new Random(89016);
			var first = new uint[w * h];
			for (var i = 0; i < first.Length; i++)
				first[i] = 0xFF000000u | ((uint) rng.Next(256) << 16) | ((uint) rng.Next(256) << 8) | (uint) rng.Next(256);
			var second = new uint[w * h];
			for (var y = 0; y < h; y++)
			{
				for (var x = 0; x < w - 1; x++) second[(y * w) + x] = first[(y * w) + x + 1];
				second[(y * w) + w - 1] = 0xFF102030u;
			}
			var third = new uint[w * h];
			for (var i = 0; i < third.Length; i++) third[i] = 0xFF336699u;
			third[(3 * w) + 5] = 0xFF00FF80u;
			return [first, second, third];
		}

		/// <summary>Writes the clip through H264Blocks and NutMuxer exactly as the encode does; returns the packets.</summary>
		private static List<byte[]> WriteNut(string nutPath, List<uint[]> frames, int breakFrame)
		{
			var blocks = new H264Blocks(16, 8, 60, 1);
			var packets = new List<byte[]>();
			using var file = File.Create(nutPath);
			var muxer = new NutMuxer(16 * H264Blocks.Side, 8 * H264Blocks.Side, 60, 1, 44100, 2, file, blocks.Headers);
			for (var i = 0; i < frames.Count; i++)
			{
				var coded = blocks.Encode(frames[i]);
				var packet = coded.Bytes.ToArray();
				if (i == breakFrame && packet.Length > 16) packet[packet.Length / 2] ^= 0x40;
				packets.Add(packet);
				muxer.WriteH264Frame(packet, coded.Key);
				muxer.WriteAudioFrame(new short[4410 * 2]);
			}
			muxer.Finish();
			return packets;
		}

		private static void Verify(string rawPath, List<uint[]> frames, int w, int h, string what)
		{
			Assert.IsTrue(Matches(rawPath, frames, w, h), $"{what}: every block centre should be the colour BT.709 makes of its pixel ({_mismatch})");
		}

		private static string _mismatch = "no detail";

		/// <summary>Whether the decoded raw frames are the clip: each block's centre pixel within rounding of the expected colour.</summary>
		private static bool Matches(string rawPath, List<uint[]> frames, int w, int h)
		{
			if (!File.Exists(rawPath)) return false;
			var raw = File.ReadAllBytes(rawPath);
			var frameBytes = (w * H264Blocks.Side) * (h * H264Blocks.Side) * 3;
			if (raw.Length < frameBytes * frames.Count) return false;
			for (var f = 0; f < frames.Count; f++)
			{
				for (var y = 0; y < h; y++)
				{
					for (var x = 0; x < w; x++)
					{
						var at = (f * frameBytes)
							+ (((y * H264Blocks.Side) + 8) * (w * H264Blocks.Side) + (x * H264Blocks.Side) + 8) * 3;
						var (er, eg, eb) = ExpectedRgb(frames[f][(y * w) + x]);
						// within rounding: the decoder's DC reconstruction and swscale each round
						// their own way (a torn frame is out by hundreds, not by this much)
						if (Math.Abs(raw[at] - er) > 4 || Math.Abs(raw[at + 1] - eg) > 4 || Math.Abs(raw[at + 2] - eb) > 4)
						{
							_mismatch = $"frame {f} block ({x},{y}): decoded ({raw[at]},{raw[at + 1]},{raw[at + 2]}), expected ({er},{eg},{eb}), source 0x{frames[f][(y * w) + x]:X8}";
							return false;
						}
					}
				}
			}
			return true;
		}

		/// <summary>The colour a decoder settles on: BT.709 limited range there and back, as the encoder's own conversion defines it.</summary>
		private static (int R, int G, int B) ExpectedRgb(uint p)
		{
			var r = (int) (p >> 16 & 255);
			var g = (int) (p >> 8 & 255);
			var b = (int) (p & 255);
			var light = 2126 * r + 7152 * g + 722 * b;
			const int forY = 255 * 10000, forU = 255 * 18556, forV = 255 * 15748;
			var y = 16 + (219 * light + forY / 2) / forY;
			var u = (128 * forU + 224 * (10000 * b - light) + forU / 2) / forU;
			var v = (128 * forV + 224 * (10000 * r - light) + forV / 2) / forV;
			double Clamp(double x) => Math.Max(0, Math.Min(255, Math.Round(x)));
			var yy = (y - 16) * 255.0 / 219;
			var cb = (u - 128) * 255.0 / 224;
			var cr = (v - 128) * 255.0 / 224;
			return ((int) Clamp(yy + 1.5748 * cr), (int) Clamp(yy - 0.1873 * cb - 0.4681 * cr), (int) Clamp(yy + 1.8556 * cb));
		}

		private static bool Contains(byte[] haystack, byte[] needle)
		{
			for (var i = 0; i + needle.Length <= haystack.Length; i++)
			{
				var found = true;
				for (var j = 0; j < needle.Length; j++)
				{
					if (haystack[i + j] != needle[j]) { found = false; break; }
				}
				if (found) return true;
			}
			return false;
		}

		private static string? FindFfmpeg()
		{
			var fromEnv = Environment.GetEnvironmentVariable("CHIMERA_FFMPEG");
			if (!string.IsNullOrEmpty(fromEnv) && File.Exists(fromEnv)) return fromEnv;
			try
			{
				using var probe = Process.Start(new ProcessStartInfo("ffmpeg", "-version")
				{
					UseShellExecute = false,
					RedirectStandardOutput = true,
					RedirectStandardError = true,
				});
				probe!.WaitForExit(5000);
				return "ffmpeg";
			}
			catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
			{
				return null;
			}
		}

		private static bool RunFfmpeg(string ffmpeg, string arguments)
		{
			try
			{
				using var process = Process.Start(new ProcessStartInfo(ffmpeg, arguments)
				{
					UseShellExecute = false,
					RedirectStandardOutput = true,
					RedirectStandardError = true,
				});
				process!.StandardError.ReadToEndAsync();
				process.StandardOutput.ReadToEndAsync();
				return process.WaitForExit(120000) && process.ExitCode == 0;
			}
			catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
			{
				return false;
			}
		}
	}
}
