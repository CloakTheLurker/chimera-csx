using System.Drawing;

using Chimera.Client.GUI;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// A tool window brought back is kept whole on a screen (upstream eb6db6d3): the screen most of it is on, or
	/// else the one nearest its middle, and no larger than that screen. A window left on a monitor that is gone
	/// then comes back where it can be seen.
	/// </summary>
	[TestClass]
	public class WindowPlacementTests
	{
		private static readonly Rectangle Left = new(0, 0, 1280, 1024);
		private static readonly Rectangle Right = new(1280, 0, 1920, 1080);

		/// <summary>A window wholly on a screen is left alone.</summary>
		[TestMethod]
		public void AWindowOnAScreenStaysWhereItIs()
		{
			var frame = new Rectangle(100, 100, 800, 600);
			Assert.AreEqual(frame, WindowPlacement.KeptOnScreen(frame, [Left, Right]));
			Assert.AreEqual(frame, WindowPlacement.KeptOnScreen(frame, []), "with no screen to ask about, nothing moves");
		}

		/// <summary>One hanging off the edge comes whole onto the screen, against the edge it went past.</summary>
		[TestMethod]
		public void AWindowHangingOffAnEdgeComesWhole()
		{
			var kept = WindowPlacement.KeptOnScreen(new Rectangle(1000, 900, 800, 600), [Left]);
			Assert.AreEqual(new Rectangle(480, 424, 800, 600), kept, "whole, against the bottom right of the screen");
			Assert.IsTrue(Left.Contains(kept), "every corner is on the screen");
		}

		/// <summary>
		/// A window left on a monitor that is gone goes to the one nearest its middle, and one larger than that
		/// screen is made no larger than it.
		/// </summary>
		[TestMethod]
		public void AWindowOnAMonitorThatIsGoneComesToTheNearestOne()
		{
			var kept = WindowPlacement.KeptOnScreen(new Rectangle(4000, 200, 800, 600), [Left, Right]);
			Assert.AreEqual(new Rectangle(2400, 200, 800, 600), kept, "on the right screen, against its far edge");

			var big = WindowPlacement.KeptOnScreen(new Rectangle(4000, 200, 3000, 2000), [Left]);
			Assert.AreEqual(Left, big, "made the screen's size, and its place");
		}

		/// <summary>The screen most of it is on wins, even when another is nearer its middle.</summary>
		[TestMethod]
		public void TheScreenMostOfItIsOnWins()
		{
			// a wide window: 300 wide on the left screen, 500 on the right, its middle on the left
			var frame = new Rectangle(980, 100, 800, 200);
			Assert.AreEqual(new Rectangle(1280, 100, 800, 200), WindowPlacement.KeptOnScreen(frame, [Left, Right]),
				"on the right screen, which holds more of it");
		}
	}
}
