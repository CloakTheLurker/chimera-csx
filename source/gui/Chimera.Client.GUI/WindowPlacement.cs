using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Chimera.Client.GUI
{
	/// <summary>
	/// Where a tool window is kept when it is brought back (upstream eb6db6d3): whole on the screen most of it is
	/// on, or else on the one nearest its middle, made no larger than that screen. A window left on a monitor that
	/// is gone, or grown past the edge of one, then comes back where it can be seen.
	/// </summary>
	public static class WindowPlacement
	{
		/// <param name="frame">the window's bounds</param>
		/// <param name="screens">the screens' working areas, in any order</param>
		public static Rectangle KeptOnScreen(Rectangle frame, IEnumerable<Rectangle> screens)
		{
			var all = screens as IList<Rectangle> ?? screens.ToList();
			if (all.Count is 0) return frame;

			static long Overlap(Rectangle f, Rectangle s)
			{
				var w = Math.Min(f.Right, s.Right) - Math.Max(f.Left, s.Left);
				var h = Math.Min(f.Bottom, s.Bottom) - Math.Max(f.Top, s.Top);
				return w > 0 && h > 0 ? (long) w * h : 0;
			}

			static long Distance(Rectangle f, Rectangle s)
			{
				var cx = f.Left + (f.Width / 2);
				var cy = f.Top + (f.Height / 2);
				var dx = cx < s.Left ? s.Left - cx : cx > s.Right ? cx - s.Right : 0;
				var dy = cy < s.Top ? s.Top - cy : cy > s.Bottom ? cy - s.Bottom : 0;
				return ((long) dx * dx) + ((long) dy * dy);
			}

			var best = all[0];
			foreach (var screen in all)
			{
				var overlap = Overlap(frame, screen);
				var bestOverlap = Overlap(frame, best);
				if (overlap > bestOverlap || (overlap == bestOverlap && overlap is 0 && Distance(frame, screen) < Distance(frame, best)))
				{
					best = screen;
				}
			}

			var width = Math.Min(frame.Width, best.Width);
			var height = Math.Min(frame.Height, best.Height);
			static int Kept(int at, int least, int most) => Math.Max(least, Math.Min(at, most));
			var x = Kept(frame.X, best.X, best.Right - width);
			var y = Kept(frame.Y, best.Y, best.Bottom - height);
			return new(x, y, width, height);
		}
	}
}
