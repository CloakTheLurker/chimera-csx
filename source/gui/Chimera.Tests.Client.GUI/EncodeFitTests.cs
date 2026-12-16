using System.Collections.Generic;

using Chimera.Client.GUI;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// The fit arithmetic behind one file at the largest size (issue 815): what
	/// every seen picture is written at. Pure functions, so pinned directly.
	/// A pixel shape is (width shown per pixel wide, height shown per pixel
	/// tall), reduced; (1, 1) is square.
	/// </summary>
	[TestClass]
	public class EncodeFitTests
	{
		[TestMethod]
		public void SquarePixelsHaveNoShape()
		{
			Assert.AreEqual((1L, 1L), EncodeFit.ShapeOf(320, 240, 320, 240));
			Assert.AreEqual((1L, 1L), EncodeFit.ShapeOf(0, 240, 320, 240), "nothing measurable means square");
		}

		[TestMethod]
		public void WidePixelsShowTheirShape()
		{
			// a 256-wide buffer shown 320 wide: each pixel is 5 wide for 4 tall
			Assert.AreEqual((5L, 4L), EncodeFit.ShapeOf(256, 240, 320, 240));
		}

		[TestMethod]
		public void TheFilesOwnShapeNeedsNoStretch()
		{
			Assert.AreEqual((100, 100), EncodeFit.FitSize(100, 100, 2, 1, 2, 1));
		}

		[TestMethod]
		public void AForeignShapeStretchesAlongOneSide()
		{
			Assert.AreEqual((200, 100), EncodeFit.FitSize(100, 100, 2, 1, 1, 1),
				"wide pixels shown square take twice the width");
			Assert.AreEqual((100, 200), EncodeFit.FitSize(100, 100, 1, 2, 1, 1),
				"tall pixels shown square take twice the height");
		}

		[TestMethod]
		public void NothingSeenMeansNoFit()
		{
			var (fitted, fitW, fitH, shapeNum, shapeDen) = EncodeFit.Settle(new List<(int, int, long, long)>());
			Assert.IsFalse(fitted);
			Assert.AreEqual(0, fitW);
			Assert.AreEqual(0, fitH);
			Assert.AreEqual((1L, 1L), (shapeNum, shapeDen));
		}

		[TestMethod]
		public void OneShapeKeepsItAndTakesTheLargest()
		{
			var seen = new List<(int, int, long, long)> { (320, 240, 1, 1), (160, 120, 1, 1) };
			var (fitted, fitW, fitH, shapeNum, shapeDen) = EncodeFit.Settle(seen);
			Assert.IsTrue(fitted);
			Assert.AreEqual((320, 240), (fitW, fitH));
			Assert.AreEqual((1L, 1L), (shapeNum, shapeDen));
		}

		[TestMethod]
		public void MixedShapesAreWrittenSquare()
		{
			var seen = new List<(int, int, long, long)> { (100, 100, 2, 1), (100, 100, 1, 1) };
			var (fitted, fitW, fitH, shapeNum, shapeDen) = EncodeFit.Settle(seen);
			Assert.IsTrue(fitted);
			Assert.AreEqual((1L, 1L), (shapeNum, shapeDen));
			Assert.AreEqual((200, 100), (fitW, fitH), "the wide picture stretched square decides the size");
		}
	}
}
