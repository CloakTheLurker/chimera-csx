using System;
using System.IO;

using Chimera.Client.Common;

using NLua;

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
		/// The Lua SQL library against the vendored e_sqlite3 (extern/sqlite3): a script creates a
		/// database, writes a row and reads it back through SQLitePCLRaw's provider.
		/// </summary>
		[TestMethod]
		public void AScriptCanUseTheSqliteLibrary()
		{
			var db = Path.Combine(Path.GetTempPath(), $"chimera-sqlite-{Guid.NewGuid():N}.db").Replace('\\', '/');
			try
			{
				LuaTestContext context = new();
				var (results, error) = context.RunAgentText($"""
					local made = SQL.createdatabase("{db}")
					local opened = SQL.opendatabase("{db}")
					local wrote = SQL.writecommand("CREATE TABLE t (id integer PRIMARY KEY, name text NOT NULL); INSERT INTO t VALUES (1, 'saw');")
					return made, opened, wrote, SQL.readcommand("SELECT name FROM t WHERE id = 1")
					""", 10);
				Assert.IsNull(error, error);
				Assert.AreEqual("Database Created Successfully", (string) results[0]!);
				Assert.AreEqual("Database Opened Successfully", (string) results[1]!);
				Assert.AreEqual("Command ran successfully", (string) results[2]!);
				var rows = (LuaTable) results[3]!;
				Assert.AreEqual("saw", rows["name 0"]?.ToString());

				// a database opened through the API has foreign keys on, vendored or system's alike
				var (fkResults, fkError) = context.RunAgentText($"SQL.opendatabase(\"{db}\"); return SQL.readcommand(\"PRAGMA foreign_keys\")", 10);
				Assert.IsNull(fkError, fkError);
				var fk = (LuaTable) fkResults[0]!;
				Assert.AreEqual("1", fk["foreign_keys 0"]?.ToString());
			}
			finally
			{
				foreach (var suffix in new[] { "", "-wal", "-shm" })
				{
					try { File.Delete(db + suffix); } catch (IOException) { }
				}
			}
		}

		/// <summary>
		/// run_lua inside a script (upstream cf945cf2, issue 876): the snippet reads and writes the
		/// target's locals and calls its local functions live, while the script is suspended at its
		/// yield; an error in the snippet comes back and leaves the script undisturbed.
		/// </summary>
		[TestMethod]
		public void CodeRunInsideAScriptSeesAndWritesItsLocals()
		{
			LuaTestContext context = new();
			context.AddScript("locals.lua", true);
			context.RunFrameWaiting();
			context.AssertLogMatches("ready");

			var (results, error) = context.RunInScript(0, "return bump(5)");
			Assert.IsNull(error, error);
			Assert.AreEqual(5.0, Convert.ToDouble(results[0]));

			var (read, readError) = context.RunInScript(0, "return counter");
			Assert.IsNull(readError, readError);
			Assert.AreEqual(5.0, Convert.ToDouble(read[0]), "the write through the snippet is the script's own local now");

			var (_, brokenError) = context.RunInScript(0, "error('boom')");
			StringAssert.Contains(brokenError, "boom");
			Assert.AreEqual(LuaFile.RunState.Running, context.GetScriptState(0), "the script was not disturbed");

			context.RunFrameWaiting();
			context.AssertLogMatches("ready", "counter=5");
		}

		/// <summary>
		/// run_lua inside a script, across frames (issue 876): a snippet that waits on emu.yield() inside
		/// another script resumes on the next pass and returns what its target's locals now say.
		/// </summary>
		[TestMethod]
		public void CodeRunInsideAScriptAcrossFramesWaitsAndReturns()
		{
			LuaTestContext context = new();
			context.AddScript("locals.lua", true);
			context.RunFrameWaiting();

			var (waiting, _, startError) = context.StartInScriptAcrossFrames(0, "emu.yield(); return bump(2)");
			Assert.IsTrue(waiting);
			Assert.IsNull(startError, startError);

			context.RunYielding();
			var (ended, results, error) = context.FinishAgentTextAcrossFrames();
			Assert.IsTrue(ended);
			Assert.IsNull(error, error);
			Assert.AreEqual(2.0, Convert.ToDouble(results[0]));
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
