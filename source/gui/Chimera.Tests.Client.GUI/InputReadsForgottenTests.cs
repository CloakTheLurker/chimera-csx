using Chimera.Client.GUI;
using Chimera.Emulation.Common;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// Issue 691: the MCP server says whether the game read its input on each frame
	/// of the movie. The engine notes what the core answers after every frame it
	/// runs and forgets it from an edited frame on; in this window the person edits
	/// the movie, so TAStudio tells the core where its notes stop being true.
	/// </summary>
	[TestClass]
	public class InputReadsForgottenTests
	{
		private sealed class Machine : IEmulator, IInputPollable
		{
			public Machine()
			{
				ServiceProvider = new BasicServiceProvider(this);
			}

			/// <summary>The earliest frame TAStudio said had changed, or -1 for none.</summary>
			public int ForgottenFrom { get; private set; } = -1;

			public void ForgetInputReadsFrom(int frame) => ForgottenFrom = frame;

			public IEmulatorServiceProvider ServiceProvider { get; }

			public ControllerDefinition ControllerDefinition { get; } = new ControllerDefinition("pad") { BoolButtons = { "P1 A" } }.MakeImmutable();

			public bool FrameAdvance(IController controller, bool render, bool renderSound = true) => true;

			public int Frame => 0;

			public string SystemId => "TEST";

			public bool DeterministicEmulation => true;

			public int LagCount { get; set; }

			public bool IsLagFrame { get; set; }

			IInputCallbackSystem IInputPollable.InputCallbacks => throw new System.NotImplementedException();

			public void ResetCounters() {}

			public void Dispose() {}
		}

		/// <summary>A core of the kind that cannot say whether it read its input.</summary>
		private sealed class SilentMachine : IEmulator
		{
			public SilentMachine()
			{
				ServiceProvider = new BasicServiceProvider(this);
			}

			public IEmulatorServiceProvider ServiceProvider { get; }

			public ControllerDefinition ControllerDefinition { get; } = new ControllerDefinition("pad") { BoolButtons = { "P1 A" } }.MakeImmutable();

			public bool FrameAdvance(IController controller, bool render, bool renderSound = true) => true;

			public int Frame => 0;

			public string SystemId => "TEST";

			public bool DeterministicEmulation => true;

			public void ResetCounters() {}

			public void Dispose() {}
		}

		[TestMethod]
		public void AnEditTellsTheCoreWhereItsNotesStopBeingTrue()
		{
			var machine = new Machine();
			TAStudio.ForgetInputReadsFrom(machine, 37);
			Assert.AreEqual(37, machine.ForgottenFrom, "the frame the edit started on");
		}

		[TestMethod]
		public void ACoreThatCannotSayAndNoCoreAreBothLeftAlone()
		{
			TAStudio.ForgetInputReadsFrom(new SilentMachine(), 5);
			TAStudio.ForgetInputReadsFrom(null, 5);
		}
	}
}
