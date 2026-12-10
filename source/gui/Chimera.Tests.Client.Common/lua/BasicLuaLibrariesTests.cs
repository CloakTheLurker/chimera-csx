using Chimera.Client.Common;

namespace Chimera.Tests.Client.Common.lua
{
	[DoNotParallelize]
	[TestClass]
	public class BasicLuaTests
	{
		[TestMethod]
		public void CanPrint()
		{
			// arrange
			LuaTestContext context = new();
			context.AddScript("say_foo.lua", true);

			// act
			context.RunYielding();

			// assert
			context.AssertLogMatches("foo");
		}

		[TestMethod]
		public void ScriptCanStart()
		{
			// arrange
			LuaTestContext context = new();

			// act
			context.AddScript("say_foo.lua", true);

			// assert
			Assert.AreEqual(LuaFile.RunState.Running, context.GetScriptState(0));
		}

		/// <summary>
		/// client.speedmode is the script's speed, not the person's (issue 775): in effect
		/// while the script runs, never kept in the config, and gone when it stops.
		/// </summary>
		[TestMethod]
		public void AScriptsSpeedIsNotKeptAsThePersons()
		{
			LuaTestContext context = new();
			context.AddScript("speedmode.lua", true);
			context.RunYielding();

			Assert.AreEqual(400, context.MainApi.ScriptSpeedPercent);
			Assert.AreEqual(100, context.Config.SpeedPercent, "the person's own speed is kept, not the script's");

			context.StopScript(0);

			Assert.IsNull(context.MainApi.ScriptSpeedPercent, "the person's own speed is back when the script stops");
		}

		[TestMethod]
		public void ScriptCanStop()
		{
			// arrange
			LuaTestContext context = new();
			context.AddScript("say_foo.lua", true);

			// act
			context.RunYielding();

			// assert
			Assert.AreEqual(LuaFile.RunState.Disabled, context.GetScriptState(0));
		}
	}
}
