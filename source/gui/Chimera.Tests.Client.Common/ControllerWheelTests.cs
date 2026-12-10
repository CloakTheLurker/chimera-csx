using Chimera.Client.Common;
using Chimera.Common;
using Chimera.Emulation.Common;

namespace Chimera.Tests.Client.Common
{
	/// <summary>
	/// The mouse wheel bound as a one-frame press (issue 757): a notch presses what
	/// WMouse WheelUp or WheelDown is bound to for one frame, with a frame let go
	/// between two notches; a trackpad's steps add up to notches; at most 35 wait.
	/// </summary>
	[TestClass]
	public class ControllerWheelTests
	{
		private static ControllerDefinition Definition()
		{
			var definition = new ControllerDefinition("test") { BoolButtons = { "Next" } };
			definition.AddAxis("Speed", (-128).RangeTo(127), 0);
			return definition.MakeImmutable();
		}

		[TestMethod]
		public void ANotchPressesForOneFrameWithALetGoBetween()
		{
			var definition = Definition();
			var controller = new Controller(definition);
			controller.BindMulti("Next", "WMouse WheelDown");
			var host = new Controller(definition);

			controller.QueueWheel(-240); // two notches down
			controller.LatchFromPhysical(host);
			Assert.IsTrue(controller.IsPressed("Next"), "the first notch presses on the first frame");
			controller.LatchFromPhysical(host);
			Assert.IsFalse(controller.IsPressed("Next"), "the next frame lets go");
			controller.LatchFromPhysical(host);
			Assert.IsTrue(controller.IsPressed("Next"), "the second notch presses");
			controller.LatchFromPhysical(host);
			Assert.IsFalse(controller.IsPressed("Next"));
			controller.LatchFromPhysical(host);
			Assert.IsFalse(controller.IsPressed("Next"), "and no more are waiting");
		}

		[TestMethod]
		public void StepsAddUpToNotches()
		{
			var definition = Definition();
			var controller = new Controller(definition);
			controller.BindMulti("Next", "WMouse WheelDown");
			var host = new Controller(definition);

			controller.QueueWheel(-60);
			controller.LatchFromPhysical(host);
			Assert.IsFalse(controller.IsPressed("Next"), "half a notch presses nothing yet");
			controller.QueueWheel(-60);
			controller.LatchFromPhysical(host);
			Assert.IsTrue(controller.IsPressed("Next"), "the second half makes the notch");
		}

		[TestMethod]
		public void AtMostThirtyFiveNotchesWait()
		{
			var definition = Definition();
			var controller = new Controller(definition);
			controller.BindMulti("Next", "WMouse WheelDown");
			var host = new Controller(definition);

			controller.QueueWheel(-120 * 100);
			var presses = 0;
			for (var i = 0; i < 80; i++)
			{
				controller.LatchFromPhysical(host);
				if (controller.IsPressed("Next")) presses++;
			}
			Assert.AreEqual(35, presses);
		}

		[TestMethod]
		public void AnAnalogKeyOnTheWheelPushesTheAxisForThatFrame()
		{
			var definition = Definition();
			var controller = new Controller(definition);
			controller.BindAxis("Speed", new AnalogBind("X1 LeftThumbY Axis", 1.0f, 0.1f, "WMouse WheelUp", ""));
			var host = new Controller(definition);

			controller.QueueWheel(120);
			controller.LatchFromPhysical(host);
			Assert.AreEqual(127, controller.AxisValue("Speed"), "the notch pushes the axis full that frame");
			controller.LatchFromPhysical(host);
			Assert.AreEqual(0, controller.AxisValue("Speed"), "and it is back at rest on the let-go frame");
		}
	}
}
