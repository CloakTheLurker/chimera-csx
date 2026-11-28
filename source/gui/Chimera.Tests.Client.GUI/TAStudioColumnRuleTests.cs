using System.Collections.Generic;
using System.Linq;

using Chimera.Client.GUI;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// The columns a new piano roll hides. A core whose whole keypad is "Key 0" to
	/// "Key F" matched the rule for a computer's keys, and a project with no
	/// columns of its own showed only Frame# (upstream 654).
	/// </summary>
	[TestClass]
	public class TAStudioColumnRuleTests
	{
		private static RollColumn C(string name) => new(name, 20, name);

		[TestMethod]
		public void AKeypadOfKeysIsNotHiddenWhole()
		{
			List<RollColumn> all = [ C("CursorColumn"), C("FrameColumn") ];
			for (var key = 0; key < 16; key++) all.Add(C($"Key {key:X}"));
			Assert.AreEqual(0, TAStudio.DefaultHiddenColumns(all).Count(),
				"a machine always shows at least one control");
		}

		[TestMethod]
		public void OtherControlsAreHiddenAsBefore()
		{
			List<RollColumn> all = [ C("CursorColumn"), C("FrameColumn"), C("P1 A"), C("Reset"), C("Key 0") ];
			CollectionAssert.AreEquivalent(
				new[] { "Reset", "Key 0" },
				TAStudio.DefaultHiddenColumns(all).Select(static c => c.Name).ToList(),
				"the keys and the reset are hidden; a bindable button is not");
		}

		[TestMethod]
		public void AMachineWithOneControlShowsIt()
		{
			List<RollColumn> all = [ C("CursorColumn"), C("FrameColumn"), C("Reset") ];
			Assert.AreEqual(0, TAStudio.DefaultHiddenColumns(all).Count(),
				"a machine whose only control is hidable shows it rather than nothing");
		}
	}
}
