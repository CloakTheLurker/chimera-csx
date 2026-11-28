using System;
using System.Drawing;
using System.Windows.Forms;

using Chimera.Client.GUI;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// A scroll under a still pointer changes the row under it as surely as a move
	/// does, and TAStudio ends a press that was drawing when the roll moved itself
	/// (upstream 659): otherwise a seek that sends the roll far up under a held
	/// button paints every row between the one pressed and the one now under the
	/// pointer. A scroll the person asked for does not end it.
	/// </summary>
	[TestClass]
	public class RollSelfScrollTests
	{
		/// <summary>The roll with the handlers the toolkit calls made reachable.</summary>
		private sealed class Roll : InputRoll
		{
			public void PointerIn() => OnMouseEnter(EventArgs.Empty);

			public void PointerTo(Point p) => OnMouseMove(new MouseEventArgs(MouseButtons.None, 0, p.X, p.Y, 0));
		}

		private sealed class Stage : IDisposable
		{
			public readonly Form Host;
			public readonly Roll Roll;

			public Stage()
			{
				Host = new()
				{
					ClientSize = new(320, 240),
					StartPosition = FormStartPosition.Manual,
					Location = new(0, 0),
					Text = "Roll",
				};
				Roll = new() { Dock = DockStyle.Fill };
				Roll.AllColumns.AddRange(
				[
					new RollColumn("Cursor", 18, ""),
					new RollColumn("Frame", 68, "Frame"),
					new RollColumn("P1 A", 24, "A"),
				]);
				Roll.RowCount = 200;
				Roll.QueryItemText += static (InputRoll sender, int index, RollColumn column, out string text, ref int x, ref int y)
					=> text = index.ToString();
				Host.Controls.Add(Roll);
				Host.Show();
				Application.DoEvents();
			}

			/// <summary>A point the roll itself says is on the given row, in its second column.</summary>
			public Point PointOnRow(int row)
			{
				Roll.PointerIn();
				int x = Roll.AllColumns[1].Left + 4;
				for (int y = 0; y < Roll.ClientSize.Height; y += 2)
				{
					Point p = new(x, y);
					Roll.PointerTo(p);
					if (Roll.CurrentCell is { RowIndex: int r, Column: not null } && r == row) return p;
				}
				throw new InvalidOperationException($"row {row} is not on screen");
			}

			public void Dispose() => Host.Dispose();
		}

		[TestMethod]
		public void AScrollUnderAStillPointerIsNotAMove()
		{
			using Stage stage = new();
			var point = stage.PointOnRow(2);
			Assert.IsFalse(stage.Roll.PointedCellMovedByScroll, "a pointer move is the pointer's");
			Assert.IsFalse(stage.Roll.ThatScrollWasAsked);

			stage.Roll.FirstVisibleRow = 20;

			Assert.IsTrue(stage.Roll.PointedCellMovedByScroll, "the row under the pointer changed by the scroll alone");
			Assert.IsFalse(stage.Roll.ThatScrollWasAsked, "the roll moved itself; the person did not ask");

			stage.Roll.PointerTo(point + new Size(1, 0));
			Assert.IsFalse(stage.Roll.PointedCellMovedByScroll, "the next move is a move again");
			Assert.IsFalse(stage.Roll.ThatScrollWasAsked);
		}

		[TestMethod]
		public void AHeldPressEndsOnlyWhenTheRollMovedItself()
		{
			Assert.IsTrue(TAStudio.SelfScrollEndsDrawing(pointerHeld: true, movedByScroll: true, scrollWasAsked: false));
			Assert.IsFalse(TAStudio.SelfScrollEndsDrawing(pointerHeld: true, movedByScroll: true, scrollWasAsked: true),
				"the person asked for the scroll");
			Assert.IsFalse(TAStudio.SelfScrollEndsDrawing(pointerHeld: true, movedByScroll: false, scrollWasAsked: false),
				"a pointer move is not a scroll");
			Assert.IsFalse(TAStudio.SelfScrollEndsDrawing(pointerHeld: false, movedByScroll: true, scrollWasAsked: false),
				"nothing is held");
		}
	}
}
