using Chimera.Client.Common;
using Chimera.Client.GUI;
using Chimera.Emulation.Common;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// ToolManager.Load(Type, bool) - the entry every Emulator-menu tool
	/// click goes through (MainForm's menu items call it with the tool's
	/// Type). It reaches the generic Load&lt;T&gt; by reflection; the lookup
	/// named a (bool, string) overload that does not exist, so GetMethod
	/// came back null and every menu click died with a
	/// NullReferenceException inside Load, before any tool was asked
	/// whether it was available.
	///
	/// The fake tool is no known tool type, so the generic Load answers
	/// null ("not available") without constructing anything - which is
	/// exactly the path that has to survive for the reflection to be
	/// exercised with no window built.
	/// </summary>
	[TestClass]
	public class ToolManagerLoadTests
	{
		private sealed class FakeTool : IToolForm
		{
			public void UpdateValues(ToolFormUpdateType type) { }
			public void Restart() { }
			public bool AskSaveChanges(string because = null) => true;
			public bool IsActive => false;
			public bool IsLoaded => false;
			public bool Focus() => false;
			public bool ContainsFocus => false;
			public void Show() { }
			public void Close() { }
		}

		private static ToolManager ManagerWithNullEmulator()
			=> new(
				owner: null,
				config: null,
				displayManager: null,
				inputManager: null,
				emulator: new NullEmulator(),
				movieSession: null,
				game: null);

		[TestMethod]
		public void LoadByTypeAnswersNullForAnUnavailableTool()
			=> Assert.IsNull(ManagerWithNullEmulator().Load(typeof(FakeTool)));

		[TestMethod]
		public void LoadByTypeRefusesANonToolType()
		{
			var manager = ManagerWithNullEmulator();
			Assert.ThrowsExactly<ArgumentException>(() => manager.Load(typeof(string)));
		}
	}
}
