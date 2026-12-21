using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

using Chimera.Client.Common;
using Chimera.Client.GUI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// The idle screen is the first thing anyone sees, and it is pure drawing: no
	/// core, no window, just a buffer. So it is checked the way a buffer can be -
	/// that it is faint, colourless, and that the eye actually moves. Set
	/// CHIMERA_UI_SHOTS to also write a strip of frames to look at.
	/// </summary>
	[TestClass]
	public class IdleEyeTests
	{
		private static string? ShotDir => Environment.GetEnvironmentVariable("CHIMERA_UI_SHOTS");

		private static int[] Frames(IdleEyeVideo eye, int count)
		{
			// a caller asking for no frames at all would be asking for nothing,
			// and every caller here asks for at least one
			Assert.IsTrue(count > 0, "there is no last frame of none");
			var last = System.Array.Empty<int>();
			for (var i = 0; i < count; i++) last = (int[]) eye.GetVideoBuffer().Clone();
			return last;
		}

		[TestMethod]
		public void TheIdleScreenIsFaintAndColourless()
		{
			IdleEyeVideo eye = new() { FallingSnowWhen = EFallingSnowWhen.Never };
			var frame = Frames(eye, 1);
			var lit = 0;
			var brightest = 0;
			foreach (var pixel in frame)
			{
				var r = (pixel >> 16) & 0xFF;
				var g = (pixel >> 8) & 0xFF;
				var b = pixel & 0xFF;
				Assert.AreEqual(r, g, "the idle eye must have no colour");
				Assert.AreEqual(g, b, "the idle eye must have no colour");
				if (r is not 0) lit++;
				if (r > brightest) brightest = r;
			}
			Assert.IsTrue(lit > 1000, $"the mark should be drawn, but only {lit} pixels are lit");
			Assert.IsTrue(brightest is > 4 and < 48, $"the mark should be barely there, but its brightest pixel is {brightest}");
		}

		/// <summary>
		/// Over a few thousand frames it must blink on its own, and its pupil must
		/// follow where it is told to look - the pointer, in the real window. The
		/// gaze is driven here the way the mouse drives it: told a side, left to
		/// ease there itself. Without this the screen is a static logo, which is
		/// the thing it is not supposed to be.
		/// </summary>
		[TestMethod]
		public void TheEyeBlinksAndFollowsThePointer()
		{
			IdleEyeVideo eye = new() { FallingSnowWhen = EFallingSnowWhen.Never };
			var open = 0;
			var narrowest = int.MaxValue;
			var leftmost = int.MaxValue;
			var rightmost = 0;
			var frameLeft = new HashSet<int>();
			var frameRight = new HashSet<int>();
			for (var i = 0; i < 4000; i++)
			{
				// a pointer crossing the window: left half of the run on one side,
				// right half on the other
				eye.LookAt(i < 2000 ? -1f : 1f);
				var frame = eye.GetVideoBuffer();
				var (rows, centre) = Measure(frame);
				if (rows is 0) continue;
				if (rows > open) open = rows;
				if (rows < narrowest) narrowest = rows;
				if (centre >= 0)
				{
					if (centre < leftmost) leftmost = centre;
					if (centre > rightmost) rightmost = centre;
				}
				var (edgeL, edgeR) = Edges(frame);
				frameLeft.Add(edgeL);
				frameRight.Add(edgeR);
			}
			Assert.IsTrue(narrowest < open / 2, $"the eye never blinked (it was {narrowest}..{open} rows tall)");
			Assert.IsTrue(rightmost - leftmost > 8, $"the eye never followed the pointer (its eye stayed within {rightmost - leftmost}px)");

			// the WHOLE oval moves, not just the pupil inside it: the mark's outer
			// slabs must not have shifted with it
			Assert.AreEqual(1, frameLeft.Count, $"the mark's left edge moved with the eye ({string.Join(",", frameLeft)})");
			Assert.AreEqual(1, frameRight.Count, $"the mark's right edge moved with the eye ({string.Join(",", frameRight)})");
		}

		/// <summary>
		/// The idle screen can be asked for the plain eye, and then it must be one
		/// picture: no glance after the pointer, no blinking, no breathing. It is
		/// drawn once and handed back, whatever the pointer does.
		/// </summary>
		[TestMethod]
		public void TheStillEyeNeverMoves()
		{
			IdleEyeVideo eye = new(animated: false);
			var first = (int[]) eye.GetVideoBuffer().Clone();
			for (var i = 0; i < 400; i++)
			{
				eye.LookAt(i < 200 ? -1f : 1f);
				eye.GetVideoBuffer();
			}
			CollectionAssert.AreEqual(first, eye.GetVideoBuffer(), "the eye held still changed its picture");
		}

		/// <summary>
		/// Snow over the animated eye (upstream ef64d66): it falls by default only
		/// in the week of Christmas, December 20th to 26th, and it piles up on the
		/// eye unless told not to. A picture is made every frame while it falls -
		/// snow does not hold still - and the eye is faint again once it stops.
		/// </summary>
		[TestMethod]
		public void TheFallingSnowFollowsTheDayRuleAndPilesByDefault()
		{
			IdleEyeVideo eye = new();
			Assert.AreEqual(EFallingSnowWhen.WeekOfChristmas, eye.FallingSnowWhen, "the default is the week of Christmas");
			Assert.IsTrue(eye.FallingSnowPiles, "piling is on at first");

			var day = 100;
			eye.DayOfYear = () => day;
			Assert.IsFalse(eye.FallingSnowing(), "day 100 is no snow");
			foreach (var snowing in new[] { 354, 355, 360 })
			{
				Assert.IsTrue(SnowingAt(eye, snowing), $"day {snowing} should snow");
			}
			Assert.IsFalse(SnowingAt(eye, 353), "day 353 should not snow");
			Assert.IsFalse(SnowingAt(eye, 361), "day 361 should not snow");

			eye.FallingSnowWhen = EFallingSnowWhen.Always;
			Assert.IsTrue(eye.FallingSnowing(), "always snows, whatever the day");
			eye.FallingSnowWhen = EFallingSnowWhen.Never;
			Assert.IsFalse(eye.FallingSnowing(), "never snows, not even at Christmas");
		}

		[TestMethod]
		public void WhileItSnowsAPictureIsMadeEveryFrame()
		{
			IdleEyeVideo eye = new() { FallingSnowWhen = EFallingSnowWhen.Always };
			var previous = (int[]) eye.GetVideoBuffer().Clone();
			for (var i = 0; i < 60; i++)
			{
				var frame = (int[]) eye.GetVideoBuffer().Clone();
				CollectionAssert.AreNotEqual(previous, frame, $"frame {i} was held, but snow moves every frame");
				previous = frame;
			}
		}

		[TestMethod]
		public void SnowPilesOnTheEyeOnlyWhenAsked()
		{
			// where the eye's top is, from an eye with no snow at all, wide open
			var surface = SurfaceOf(new IdleEyeVideo { FallingSnowWhen = EFallingSnowWhen.Never });

			var (bareInside, bareAbove) = SnowRun(piles: false, turns: 1500, surface);
			var (piledInside, piledAbove) = SnowRun(piles: true, turns: 3600, surface);
			Assert.IsTrue(bareInside > 200, $"the near flakes should show over the eye at full brightness (they reached {bareInside})");
			Assert.IsTrue(piledAbove >= 40 && bareAbove < 25,
				$"snow should pile up on the eye only when asked to (bright pixels above it: without piles {bareAbove}, with {piledAbove})");
		}

		[TestMethod]
		public void WhenTheSnowStopsTheEyeIsFaintAgain()
		{
			IdleEyeVideo eye = new() { FallingSnowWhen = EFallingSnowWhen.Always };
			for (var i = 0; i < 60; i++)
			{
				eye.GetVideoBuffer();
			}
			eye.FallingSnowWhen = EFallingSnowWhen.Never;
			var frame = Frames(eye, 3);
			var brightest = 0;
			foreach (var pixel in frame)
			{
				var r = pixel & 0xFF;
				if (r > brightest)
				{
					brightest = r;
				}
			}
			Assert.IsTrue(brightest is > 0 and <= 48, $"after the snow the eye should be faint again, but its brightest pixel is {brightest}");
		}

		/// <summary>Snow falling or not on a given day of the year, the week-of-Christmas rule read through the seam.</summary>
		private static bool SnowingAt(IdleEyeVideo eye, int day)
		{
			var was = eye.DayOfYear;
			eye.DayOfYear = () => day;
			try
			{
				return eye.FallingSnowing();
			}
			finally
			{
				eye.DayOfYear = was;
			}
		}

		/// <summary>The eye's topmost lit row in each column, from a wide-open frame with no snow.</summary>
		private static int[] SurfaceOf(IdleEyeVideo eye)
		{
			const int W = 480;
			var best = Array.Empty<int>();
			var bestRows = -1;
			for (var i = 0; i < 400; i++)
			{
				var frame = eye.GetVideoBuffer();
				var (rows, _) = Measure(frame);
				if (rows > bestRows)
				{
					bestRows = rows;
					best = (int[]) frame.Clone();
				}
			}
			Assert.IsTrue(bestRows > 0, "the eye never opened");
			var surface = new int[W];
			for (var x = 0; x < W; x++)
			{
				surface[x] = -1;
				for (var y = 0; y < best.Length / W; y++)
				{
					if ((best[(y * W) + x] & 0xFF) > 8)
					{
						surface[x] = y;
						break;
					}
				}
			}
			return surface;
		}

		/// <summary>Seconds of falling snow: the brightest pixel seen inside the eye's top band, and the
		/// mean number of bright pixels standing just above the mark over the last ten seconds. With
		/// snow lit everywhere the rows of a frame say nothing about the lid, so the band is averaged
		/// over frames (blinks included) instead of taken from one wide-open frame.</summary>
		private static (int Inside, double Above) SnowRun(bool piles, int turns, int[] surface)
		{
			const int W = 480;
			IdleEyeVideo eye = new()
			{
				FallingSnowWhen = EFallingSnowWhen.Always,
				FallingSnowPiles = piles,
				DayOfYear = static () => 100,
			};
			var inside = 0;
			var aboveSum = 0;
			var aboveFrames = 0;
			for (var i = 0; i < turns; i++)
			{
				var frame = eye.GetVideoBuffer();
				foreach (var x in Enumerable.Range(140, 201))
				{
					var top = surface[x];
					if (top < 0)
					{
						continue;
					}
					for (var y = top; y < Math.Min(top + 20, frame.Length / W); y++)
					{
						var v = frame[(y * W) + x] & 0xFF;
						if (v > inside)
						{
							inside = v;
						}
					}
				}
				if (i < turns - 600)
				{
					continue;
				}
				var above = 0;
				foreach (var x in Enumerable.Range(140, 201))
				{
					var top = surface[x];
					if (top < 0)
					{
						continue;
					}
					for (var y = Math.Max(0, top - 14); y < top; y++)
					{
						if ((frame[(y * W) + x] & 0xFF) > 150)
						{
							above++;
						}
					}
				}
				aboveSum += above;
				aboveFrames++;
			}
			return (inside, (double) aboveSum / aboveFrames);
		}

		/// <summary>
		/// The idle screen can be television static. It must be grey, it must move,
		/// and it must not be the bright white an untuned set is on a real
		/// television: nothing on the idle screen lights a room.
		/// </summary>
		[TestMethod]
		public void TheTelevisionStaticMovesAndStaysDim()
		{
			IdleStaticVideo tv = new();
			var first = (int[]) tv.GetVideoBuffer().Clone();
			var brightest = 0;
			var changed = false;
			for (var i = 0; i < 40; i++)
			{
				var frame = tv.GetVideoBuffer();
				for (var p = 0; p < frame.Length; p += 101)
				{
					var r = (frame[p] >> 16) & 0xFF;
					Assert.AreEqual(r, (frame[p] >> 8) & 0xFF, "the static must have no colour");
					Assert.AreEqual(r, frame[p] & 0xFF, "the static must have no colour");
					if (r > brightest) brightest = r;
				}
				for (var p = 0; p < frame.Length; p += 4096)
				{
					if (frame[p] == first[p]) continue;
					changed = true;
					break;
				}
			}
			Assert.IsTrue(changed, "the static never changed");
			Assert.IsTrue(brightest is > 8 and < 120, $"the static should be dim, but its brightest pixel is {brightest}");
		}

		/// <summary>The picture changes twelve times a second and is held in
		/// between: two calls in a row are the same picture.</summary>
		[TestMethod]
		public void TheTelevisionStaticHoldsItsPictureBetweenChanges()
		{
			IdleStaticVideo tv = new();
			var first = (int[]) tv.GetVideoBuffer().Clone();
			CollectionAssert.AreEqual(first, tv.GetVideoBuffer(), "the static was redrawn between two frames");
		}

		/// <summary>the outermost lit columns of the mark: its frame, which never moves</summary>
		private static (int Left, int Right) Edges(int[] frame)
		{
			const int W = 480;
			var left = -1;
			var right = -1;
			for (var x = 0; x < W; x++)
			{
				for (var y = 0; y < frame.Length / W; y++)
				{
					if ((frame[(y * W) + x] & 0xFF) is 0) continue;
					if (left < 0) left = x;
					right = x;
					break;
				}
			}
			return (left, right);
		}

		/// <summary>rows of the mark that are lit, and the x of the brightest run on the middle row</summary>
		private static (int Rows, int Centre) Measure(int[] frame)
		{
			const int W = 480;
			var height = frame.Length / W;
			var rows = 0;
			var first = -1;
			var last = -1;
			for (var y = 0; y < height; y++)
			{
				var any = false;
				for (var x = 0; x < W; x++)
				{
					if ((frame[(y * W) + x] & 0xFF) is not 0) { any = true; break; }
				}
				if (!any) continue;
				rows++;
				if (first < 0) first = y;
				last = y;
			}
			if (rows is 0) return (0, -1);

			// the pupil is the brightest thing on the mark's middle row
			var mid = (first + last) / 2;
			var best = 0;
			var bestX = -1;
			for (var x = 0; x < W; x++)
			{
				var v = frame[(mid * W) + x] & 0xFF;
				if (v > best) { best = v; bestX = x; }
			}
			return (rows, bestX);
		}

		[TestMethod]
		public void WriteFrameStrip()
		{
			if (ShotDir is null) { Assert.Inconclusive("set CHIMERA_UI_SHOTS to write screenshots"); return; }

			IdleEyeVideo eye = new() { FallingSnowWhen = EFallingSnowWhen.Never };
			Directory.CreateDirectory(ShotDir);
			var wanted = new HashSet<int>();
			var shot = 0;
			var lastRows = -1;
			for (var i = 0; i < 4000 && shot < 12; i++)
			{
				var frame = eye.GetVideoBuffer();
				var (rows, _) = Measure(frame);
				if (rows != lastRows || wanted.Add(i / 137))
				{
					lastRows = rows;
					Save(frame, Path.Combine(ShotDir, $"idle-eye-{shot++:D2}.png"));
				}
			}
		}

		private static void Save(int[] frame, string path)
		{
			const int W = 480;
			var h = frame.Length / W;
			using Bitmap bmp = new(W, h, PixelFormat.Format32bppArgb);
			var data = bmp.LockBits(new Rectangle(0, 0, W, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
			System.Runtime.InteropServices.Marshal.Copy(frame, 0, data.Scan0, frame.Length);
			bmp.UnlockBits(data);
			bmp.Save(path, ImageFormat.Png);
		}
	}
}
