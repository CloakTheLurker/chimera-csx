using System;
using System.IO;
using System.Linq;

using Chimera.Client.GUI;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// Upstream 9ccec5a8: a restart of the machine with changes not saved asks
	/// about them first, as closing does (user-decided there 2026-12-02). The
	/// window's four restart paths - System > Reboot Core, its hotkey, the core
	/// log's reboot and Project Settings - ask; a script's reboot does not. The
	/// box is titled by what restarts the machine rather than by a close, and a
	/// save that wrote nothing - a Save As whose picker was closed - stops it.
	///
	/// The window's paths are read from the source, as MenuContractTests reads
	/// the Designer files: MainForm cannot be built without a frontend around it,
	/// and the mistake being guarded against IS a path that reboots without
	/// asking. The two answers the box can get wrong are tested directly.
	/// </summary>
	[TestClass]
	public class RestartAsksTests
	{
		private static string? SourceRoot()
		{
			var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
			while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "official-cores.json")))
			{
				dir = dir.Parent;
			}
			return dir is null ? null : Path.Combine(dir.FullName, "source", "gui", "Chimera.Client.GUI");
		}

		/// <summary>The text of one method, from its opening brace to its own closing one.</summary>
		private static string? BodyOf(string text, string signature)
		{
			var at = text.IndexOf(signature, StringComparison.Ordinal);
			if (at < 0) return null;
			var open = text.IndexOf('{', at);
			if (open < 0) return null;
			var depth = 0;
			for (var i = open; i < text.Length; i++)
			{
				if (text[i] == '{') depth++;
				else if (text[i] == '}' && --depth == 0) return text.Substring(open, i - open + 1);
			}
			return null;
		}

		[TestMethod]
		public void TheBoxIsTitledByWhatRestartsTheMachine()
		{
			Assert.AreEqual("Closing with Unsaved Changes", SaveQuestion.Caption(null), "a close, as before");
			Assert.AreEqual("Closing with Unsaved Changes", SaveQuestion.Caption(""), "nothing named still means a close");
			Assert.AreEqual("Reboot Core", SaveQuestion.Caption("Reboot Core"));
			Assert.AreEqual("Project Settings", SaveQuestion.Caption("Project Settings"));
		}

		[TestMethod]
		public void ASaveThatWroteNothingStopsTheRestart()
		{
			Assert.IsFalse(SaveQuestion.WroteTheFile(saveAsWasClosed: true),
				"a Save As whose picker was closed wrote nothing, so the restart does not go on");
			Assert.IsTrue(SaveQuestion.WroteTheFile(saveAsWasClosed: false), "the file was written");
		}

		[TestMethod]
		public void TheWindowAsksBeforeEveryRestartItStarts()
		{
			var root = SourceRoot();
			if (root is null || !Directory.Exists(root))
			{
				Assert.Inconclusive("the source tree is not beside this assembly, so the window's source cannot be read");
				return;
			}

			// the menu: one line, so the line itself must ask first
			var menu = File.ReadAllLines(Path.Combine(root, "MainForm.Events.cs"))
				.Where(static line => line.Contains("RebootCore();")).ToList();
			Assert.AreEqual(1, menu.Count, "MainForm.Events.cs should restart from the menu in one place");
			StringAssert.Contains(menu[0], "Tools.AskSave(",
				"System > Reboot Core restarts without asking about changes not saved");
			Assert.IsTrue(menu[0].IndexOf("Tools.AskSave(", StringComparison.Ordinal)
				< menu[0].IndexOf("RebootCore()", StringComparison.Ordinal), "it asks after it has restarted");

			// the hotkey: its case must ask before the restart
			var hotkeyText = File.ReadAllText(Path.Combine(root, "MainForm.Hotkey.cs"));
			var hotkeyAt = hotkeyText.IndexOf("case \"Reboot Core\":", StringComparison.Ordinal);
			Assert.IsTrue(hotkeyAt >= 0, "the Reboot Core hotkey's case was not found");
			var hotkey = hotkeyText.Substring(hotkeyAt,
				hotkeyText.IndexOf("break;", hotkeyAt, StringComparison.Ordinal) - hotkeyAt);
			Assert.IsTrue(hotkey.Contains("Tools.AskSave("), "the Reboot Core hotkey restarts without asking");
			Assert.IsTrue(hotkey.IndexOf("Tools.AskSave(", StringComparison.Ordinal)
				< hotkey.IndexOf("RebootCore()", StringComparison.Ordinal), "the hotkey asks after it has restarted");

			// the core log's reboot: every restart line in that file asks on the same line
			foreach (var line in File.ReadAllLines(Path.Combine(root, "MainForm.CoreLog.cs"))
				.Where(static line => line.Contains("RebootCore();")))
			{
				StringAssert.Contains(line, "Tools.AskSave(", "the core log's reboot restarts without asking");
			}

			// Project Settings: the restart it gives the machine is asked about first
			var settings = BodyOf(File.ReadAllText(Path.Combine(root, "MainForm.Project.cs")), "private void ProjectSettingsDialog()");
			Assert.IsNotNull(settings, "ProjectSettingsDialog was not found");
			Assert.IsTrue(settings!.Contains("Tools.AskSave(\"Project Settings\")"),
				"Project Settings restarts the machine without asking about changes not saved");
			Assert.IsTrue(settings.Contains("replayed from"),
				"the restart question does not say branches are replayed from their inputs under the new settings");
			Assert.IsTrue(settings.IndexOf("Tools.AskSave(\"Project Settings\")", StringComparison.Ordinal)
				< settings.IndexOf("ApplyProjectSettings(", StringComparison.Ordinal),
				"Project Settings asks after it has already restarted");
		}

		/// <summary>
		/// Quitting (upstream 2bf9272d, ff00c527): the close button and File > Exit ask the
		/// same ordered questions once - the project's, then the tools' - a failed or
		/// cancelled save stops the quit, Macro Input's failed save stops it too, and
		/// the restart keeping a fixed address free asks before the new Chimera starts.
		/// </summary>
		[TestMethod]
		public void QuittingAsksOnceInOrderAndAStopStopsIt()
		{
			var root = SourceRoot();
			if (root is null || !Directory.Exists(root))
			{
				Assert.Inconclusive("the source tree is not beside this assembly, so the window's source cannot be read");
				return;
			}

			var mainForm = File.ReadAllText(Path.Combine(root, "MainForm.cs"));
			var closing = BodyOf(mainForm, "protected override void OnFormClosing(FormClosingEventArgs e)");
			Assert.IsNotNull(closing, "OnFormClosing was not found");
			Assert.IsTrue(closing!.Contains("AskQuitQuestions()"), "closing the window does not ask the quit questions");
			Assert.IsTrue(closing.IndexOf("AskQuitQuestions()", StringComparison.Ordinal)
				< closing.IndexOf("base.OnFormClosing(e)", StringComparison.Ordinal), "it asks after it has already closed");

			var questions = BodyOf(mainForm, "private bool AskQuitQuestions()");
			Assert.IsNotNull(questions, "AskQuitQuestions was not found");
			Assert.IsTrue(questions!.IndexOf("TAStudio.AskSaveChanges()", StringComparison.Ordinal)
				< questions.IndexOf("Tools.AskSave()", StringComparison.Ordinal),
				"the tools are asked before the project");

			var exit = BodyOf(File.ReadAllText(Path.Combine(root, "MainForm.Events.cs")), "private void ExitMenuItem_Click(object sender, EventArgs e)");
			Assert.IsNotNull(exit);
			Assert.IsFalse(exit!.Contains("Tools.AskSave("), "File > Exit asks twice: once itself and once at the close");

			var restart = BodyOf(mainForm, "private void ShowLoadError(object sender, RomLoader.RomErrorArgs e)");
			Assert.IsNotNull(restart);
			Assert.IsTrue(restart!.IndexOf("AskQuitQuestions()", StringComparison.Ordinal)
				< restart.IndexOf("FixedMemory.RestartKeepingMemory(", StringComparison.Ordinal),
				"the restart keeping a fixed address free starts the new Chimera before asking");

			var macro = BodyOf(File.ReadAllText(Path.Combine(root, "tools", "Macros", "MacroInput.cs")), "public override bool AskSaveChanges(string because = null)");
			Assert.IsNotNull(macro);
			Assert.IsTrue(macro!.Contains("if (!SaveMacroAs"), "a macro save that did not happen does not stop the quit");
		}

		/// <summary>
		/// Starting an encode wakes the scripts that wait for a frame, once, before
		/// the first frame is written (upstream 2dbcc1bc, issue 843): a script in
		/// `while client.ispaused() do emu.yield() end` then draws onto every
		/// encoded frame from frame 0 - and never while a script's own call is on
		/// the stack starting the encode.
		/// </summary>
		[TestMethod]
		public void StartingAnEncodeWakesFrameWaitingScriptsFirst()
		{
			var root = SourceRoot();
			if (root is null || !Directory.Exists(root))
			{
				Assert.Inconclusive("the source tree is not beside this assembly, so the window's source cannot be read");
				return;
			}

			var body = BodyOf(File.ReadAllText(Path.Combine(root, "MainForm.Encode.cs")),
				"public string? BeginVideoEncode(VideoEncodeRequest request)");
			Assert.IsNotNull(body, "BeginVideoEncode was not found");
			Assert.IsTrue(body!.Contains("Tools.LuaConsole.ResumeScripts(true)"),
				"starting an encode does not wake the frame-waiting scripts");
			Assert.IsTrue(body.IndexOf("UnpauseEmulator()", StringComparison.Ordinal)
				< body.IndexOf("Tools.LuaConsole.ResumeScripts(true)", StringComparison.Ordinal),
				"the scripts are woken while the machine is still paused");
			Assert.IsTrue(body.Contains("!scriptHeld && Tools.Has<LuaConsole>()"),
				"the wake is not guarded against a script that is itself starting the encode");
		}

		[TestMethod]
		public void AScriptsRebootIsNotAsked()
		{
			var root = SourceRoot();
			if (root is null || !Directory.Exists(root))
			{
				Assert.Inconclusive("the source tree is not beside this assembly, so the window's source cannot be read");
				return;
			}

			// the API - a script's client.reboot_core, the MCP server - reaches
			// RebootCore itself, which must not ask: nobody there can answer
			var reboot = BodyOf(File.ReadAllText(Path.Combine(root, "MainForm.cs")), "public bool RebootCore()");
			Assert.IsNotNull(reboot, "RebootCore was not found");
			Assert.IsFalse(reboot!.Contains("AskSave"),
				"RebootCore asks, so a script or an agent restarting the machine would wait on a box nobody answers");
		}
	}
}
