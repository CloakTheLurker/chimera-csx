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

		/// <summary>
		/// A script that waited for a frame and then loops without waiting is ended
		/// by a stop asked for from another thread (upstream 887968f3): the count
		/// hook on its thread raises the stop error, and the script ends on it.
		/// </summary>
		[TestMethod]
		public void AStopAskedWhileCodeNeverWaitsEndsIt()
		{
			LuaTestContext context = new();
			context.AddScript("yield_then_loop.lua", true);
			context.RunYielding();
			Assert.AreEqual(LuaFile.RunState.Running, context.GetScriptState(0));

			var resumed = context.ResumeFrameWaitingAsync();
			System.Threading.Thread.Sleep(300);
			context.RequestStopScript(0);

			Assert.IsTrue(resumed.Wait(5000), "the looping code was not ended by the stop");
			Assert.AreEqual(LuaFile.RunState.Disabled, context.GetScriptState(0));
			StringAssert.Contains(context.ScriptLastError(0), "asked to stop");
		}

		/// <summary>
		/// client.closerom and client.openproject say, once and before anything is
		/// closed or opened, that the close is unattended (upstream d1afa023): the
		/// fake window records the call even though its own close then refuses.
		/// </summary>
		[TestMethod]
		public void CloseRomAndOpenProjectBeginUnattendedCloseFirst()
		{
			LuaTestContext context = new();
			var (_, closeError) = context.RunAgentText("client.closerom()", 0);
			Assert.AreEqual(1, context.MainApi.UnattendedCloses, "closerom did not begin the unattended close: " + closeError);

			LuaTestContext context2 = new();
			var (_, openError) = context2.RunAgentText("client.openproject('/nonexistent/x.chimeraProject')", 0);
			Assert.AreEqual(1, context2.MainApi.UnattendedCloses, "openproject did not begin the unattended close before opening: " + openError);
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

		/// <summary>
		/// A resume pump arriving while a script is already on the active stack must not run it
		/// again (upstream fb93ca61: the re-entrant turn resumed the running coroutine, it failed
		/// with "cannot resume non-suspended coroutine", and the script stopped). Simulated here
		/// by resuming from inside a host call with the script on the stack.
		/// </summary>
		[TestMethod]
		public void AReEntrantResumeDoesNotRunAnActiveScriptAgain()
		{
			LuaTestContext context = new();
			context.AddScript("reenter_resume.lua", true);
			context.RunYielding();
			context.AssertLogMatches("one");

			context.ResumeWhileActive(0);
			context.AssertLogMatches("one");

			context.RunYielding();
			context.RunYielding();
			context.AssertLogMatches("one", "two", "three");
			Assert.AreEqual(LuaFile.RunState.Disabled, context.GetScriptState(0));
		}
	}
}
