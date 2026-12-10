using System.Collections.Generic;

using Chimera.Client.Common;
using Chimera.Common;
using Chimera.Emulation.Common;

namespace Chimera.Tests.Client.Common
{
	/// <summary>
	/// Recording with hidden columns not editable (issue 762): a shown column is recorded
	/// as before, a hidden column a held key or pad presses is recorded only pressed,
	/// and every other hidden column keeps what the frame had.
	/// </summary>
	[TestClass]
	public class MultitrackAdapterTests
	{
		private sealed class StubController(ControllerDefinition definition) : IController
		{
			public ControllerDefinition Definition { get; } = definition;
			public readonly Dictionary<string, bool> Buttons = new();
			public readonly Dictionary<string, int> Axes = new();
			public bool IsPressed(string button) => Buttons.GetValueOrDefault(button);
			public int AxisValue(string name) => Axes.GetValueOrDefault(name);
			public IReadOnlyCollection<(string Name, int Strength)> GetHapticsSnapshot() => [];
			public void SetHapticChannelStrength(string name, int strength) => throw new NotImplementedException();
		}

		private static ControllerDefinition Definition(bool withHiddenAxis)
		{
			var definition = new ControllerDefinition("test") { BoolButtons = { "Shown", "HiddenBound", "HiddenFree" } };
			definition.AddAxis("ShownAxis", (-100).RangeTo(100), 0);
			definition.AddAxis("HiddenAxis", (-100).RangeTo(100), 5);
			return definition.MakeImmutable();
		}

		private static MultitrackAdapter Adapter(StubController live, StubController backing)
		{
			var visible = new ControllerDefinition("visible") { BoolButtons = { "Shown" } };
			visible.AddAxis("ShownAxis", (-100).RangeTo(100), 0);
			return new(live, backing, visible.MakeImmutable(),
				button => button == "HiddenBound",
				axis => axis == "HiddenAxis");
		}

		private static (StubController Live, StubController Backing, MultitrackAdapter Adapter) Stage()
		{
			var definition = Definition(true);
			var live = new StubController(definition);
			var backing = new StubController(definition);
			live.Axes["ShownAxis"] = 0;   // at rest
			live.Axes["HiddenAxis"] = 5;  // at rest (its neutral)
			return (live, backing, Adapter(live, backing));
		}

		[TestMethod]
		public void AShownColumnIsRecordedAsBefore()
		{
			var (live, backing, adapter) = Stage();
			backing.Buttons["Shown"] = true;
			Assert.IsFalse(adapter.IsPressed("Shown"), "shown follows the live input, pressed in the movie or not");
			live.Buttons["Shown"] = true;
			Assert.IsTrue(adapter.IsPressed("Shown"));
			live.Axes["ShownAxis"] = 42;
			backing.Axes["ShownAxis"] = -7;
			Assert.AreEqual(42, adapter.AxisValue("ShownAxis"));
		}

		[TestMethod]
		public void AHiddenBoundButtonIsRecordedOnlyPressed()
		{
			var (live, backing, adapter) = Stage();
			Assert.IsFalse(adapter.IsPressed("HiddenBound"));
			live.Buttons["HiddenBound"] = true;
			Assert.IsTrue(adapter.IsPressed("HiddenBound"), "held is recorded");
			live.Buttons["HiddenBound"] = false;
			backing.Buttons["HiddenBound"] = true;
			Assert.IsTrue(adapter.IsPressed("HiddenBound"), "already pressed in the movie stays pressed");
		}

		[TestMethod]
		public void AHiddenFreeButtonKeepsWhatTheFrameHad()
		{
			var (live, backing, adapter) = Stage();
			live.Buttons["HiddenFree"] = true;
			Assert.IsFalse(adapter.IsPressed("HiddenFree"), "held on a column with no binding is not recorded");
			backing.Buttons["HiddenFree"] = true;
			Assert.IsTrue(adapter.IsPressed("HiddenFree"));
		}

		[TestMethod]
		public void AHiddenBoundAxisIsRecordedOnlyMoved()
		{
			var (live, backing, adapter) = Stage();
			backing.Axes["HiddenAxis"] = 77;
			Assert.AreEqual(77, adapter.AxisValue("HiddenAxis"), "at rest it keeps what the frame had");
			live.Axes["HiddenAxis"] = -3;
			Assert.AreEqual(-3, adapter.AxisValue("HiddenAxis"), "moved is recorded");
		}

		[TestMethod]
		public void WithoutPressableInputsTheOldRuleStands()
		{
			var definition = Definition(true);
			var live = new StubController(definition);
			var backing = new StubController(definition);
			var visible = new ControllerDefinition("visible") { BoolButtons = { "Shown" } };
			var adapter = new MultitrackAdapter(live, backing, visible.MakeImmutable());
			live.Buttons["HiddenBound"] = true;
			Assert.IsFalse(adapter.IsPressed("HiddenBound"));
		}
	}
}
