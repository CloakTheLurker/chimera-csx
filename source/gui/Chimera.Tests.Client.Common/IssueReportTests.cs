using System.Collections.Generic;
using System.IO;
using System.Linq;

using Chimera.Client.Common;
using Chimera.Emulation.Common.Waterbox;

namespace Chimera.Tests.Client.Common
{
	/// <summary>
	/// Help &gt; Report an Issue (issue #243): the first lines of the bug report
	/// form, filled in from the session, and the files worth attaching.
	/// </summary>
	[TestClass]
	public class IssueReportTests
	{
		private const string Build = "Commit 1ab07c06c (2026-10-06 19:05 CEST)";

		[TestMethod]
		public void TheLinkIsTheProjectsOwnIssueForm()
			=> Assert.AreEqual("https://github.com/CloakTheLurker/chimera-csx/issues/new/choose", IssueReport.FormUrl);

		[TestMethod]
		public void ASessionWithAProjectFillsEveryLine()
		{
			var text = IssueReport.Text(new()
			{
				Build = Build,
				CoreName = "PCSX2",
				CoreVersion = "2026-10-10 (18cd581)",
				Os = "Microsoft Windows 10.0.19045 (X64)",
				Gpu = "4.6.0 NVIDIA 536.23 on GeForce GTX 1060/PCIe/SSE2",
				Cpu = "Intel(R) Core(TM) i7-8700K CPU @ 3.70GHz",
				Threads = 12,
				MemoryBytes = 34_281_996_288,
				Files = [ new("disc", "Game (USA).iso"), new("savedata", "memcard1.ps2") ],
				System = "Sony PlayStation 2 (PS2)",
				Renderer = new("Renderer", "opengl-hw", "software", "renderer"),
				Settings = [ new("Renderer", "opengl-hw", "software", "renderer"), new("Internal Resolution", "2", "1", "scale") ],
			});
			Assert.AreEqual(
				"**Chimera build:** " + Build + "\n\n"
				+ "**Core and version:** PCSX2 2026-10-10 (18cd581)\n\n"
				+ "**System:** Sony PlayStation 2 (PS2)\n\n"
				+ "**OS and GPU:** Microsoft Windows 10.0.19045 (X64), graphics driver 4.6.0 NVIDIA 536.23 on GeForce GTX 1060/PCIe/SSE2\n\n"
				+ "**CPU and memory:** Intel(R) Core(TM) i7-8700K CPU @ 3.70GHz (12 threads), 31.9 GB of memory\n\n"
				+ "**Game:**\n- disc: Game (USA).iso\n- savedata: memcard1.ps2\n\n"
				+ "**Renderer and non-default settings:**\n- Renderer: opengl-hw (default: software)\n- Internal Resolution: 2 (default: 1)",
				text);
		}

		[TestMethod]
		public void WhatIsNotKnownIsLeftAsANoteTheFinishedReportDoesNotShow()
		{
			var text = IssueReport.Text(new() { Build = Build, Os = "Linux 6.8 (X64)" });
			Assert.AreEqual(
				"**Chimera build:** " + Build + "\n\n"
				+ "**Core and version:** <!-- no core was running -->\n\n"
				+ "**System:** <!-- no core was running -->\n\n"
				+ "**OS and GPU:** Linux 6.8 (X64), <!-- type your graphics card here -->\n\n"
				+ "**CPU and memory:** <!-- type your processor here -->, <!-- type how much memory your computer has here -->\n\n"
				+ "**Game:** <!-- no project was open -->\n\n"
				+ "**Renderer and non-default settings:** <!-- no core was running -->",
				text);
		}

		/// <summary>
		/// GitHub reads a line that follows a list as part of the list's last item,
		/// so "**Renderer and non-default settings:**" came out inside the Game list
		/// (issue #304). A blank line parts every field, as in the form. And one file
		/// is written on the Game line itself; its slot is said when it is not the game's.
		/// </summary>
		[TestMethod]
		public void AFieldAfterAListIsItsOwnParagraphAndOneFileSitsOnTheLine()
		{
			var several = IssueReport.Text(new()
			{
				Build = Build, CoreName = "FreeJ2ME-Plus", Os = "x",
				Files = [ new("game", "Edge EX.jar"), new("savedata", "rms.zip") ],
				Settings = [ new("Screen Size", "360x640", "240x320") ],
			});
			StringAssert.Contains(several, "- savedata: rms.zip\n\n**Renderer and non-default settings:**\n- Renderer: none (the core has no renderer setting)\n- Screen Size: 360x640 (default: 240x320)");

			var one = IssueReport.Text(new() { Build = Build, CoreName = "FreeJ2ME-Plus", Os = "x", Files = [ new("game", "Edge EX.jar") ], Settings = [ ] });
			StringAssert.Contains(one, "\n\n**Game:** Edge EX.jar\n\n");

			var notTheGame = IssueReport.Text(new() { Build = Build, CoreName = "SDLPoP", Os = "x", Files = [ new("firmware", "PRINCE.DAT") ], Settings = [ ] });
			StringAssert.Contains(notTheGame, "**Game:** firmware: PRINCE.DAT\n\n");
		}

		[TestMethod]
		public void AProjectWithNoFilesAndDefaultSettingsSaysSo()
		{
			var text = IssueReport.Text(new() { Build = Build, CoreName = "SDLPoP", Os = "x", Files = [ ], Settings = [ ] });
			StringAssert.Contains(text, "**Game:** the project has no files of its own\n");
			StringAssert.EndsWith(text, "**Renderer and non-default settings:**\n- Renderer: none (the core has no renderer setting)\n"
				+ "- every other setting is at its default");
		}

		[TestMethod]
		public void OnlySettingsThatDifferFromTheCoresDefaultAreListed()
		{
			WaterboxCoreSettings settings = new()
			{
				Declarations =
				[
					new() { Name = "renderer", Display = "Renderer", Type = "enum", Options = [ "software", "opengl-hw" ], Default = "software" },
					new() { Name = "scale", Display = "Internal Resolution", Type = "int", Default = 1L, Min = 1, Max = 8 },
					new() { Name = "fast_boot", Type = "bool", Default = false },
					new() { Name = "speed", Display = "Speed", Type = "float", Default = 1.0 },
					new() { Name = "untouched", Type = "int", Default = 5L },
				],
				Values = new Dictionary<string, object>
				{
					["renderer"] = "opengl-hw",
					// a value a settings file brought back as another number type is still the default
					["scale"] = 1,
					["fast_boot"] = true,
					["speed"] = 1.5,
					["not declared"] = "ignored",
				},
			};
			var changed = IssueReport.ChangedSettings(settings);
			CollectionAssert.AreEqual(
				new IssueReport.ChangedSetting[]
				{
					new("Renderer", "opengl-hw", "software", "renderer"),
					new("fast_boot", "true", "false", "fast_boot"),
					new("Speed", "1.5", "1", "speed"),
				},
				(System.Collections.ICollection) changed);
		}

		[TestMethod]
		public void SettingsWithNoDeclarationsListNothing()
		{
			Assert.AreEqual(0, IssueReport.ChangedSettings(null).Count);
			Assert.AreEqual(0, IssueReport.ChangedSettings(new WaterboxCoreSettings { Values = new() { ["a"] = 1 } }).Count);
		}

		[TestMethod]
		public void TheRendererIsFoundByNameAtItsDefaultToo()
		{
			WaterboxCoreSettings settings = new()
			{
				Declarations =
				[
					new() { Name = "renderer", Display = "Renderer", Type = "enum", Options = [ "software", "opengl-hw" ], Default = "software" },
					new() { Name = "scale", Type = "int", Default = 1L },
				],
				Values = new Dictionary<string, object> { ["renderer"] = "software", ["scale"] = 2 },
			};
			var renderer = IssueReport.NamedSetting(settings, IssueReport.RendererSettingName);
			Assert.IsNotNull(renderer);
			Assert.AreEqual(new IssueReport.ChangedSetting("Renderer", "software", "software", "renderer"), renderer);
			Assert.IsNull(IssueReport.NamedSetting(settings, "nothing"));
			Assert.IsNull(IssueReport.NamedSetting(null, IssueReport.RendererSettingName));

			settings.Values["renderer"] = "opengl-hw";
			Assert.AreEqual("opengl-hw (default: software)", IssueReport.RendererText(IssueReport.NamedSetting(settings, "renderer")));
			Assert.AreEqual("none (the core has no renderer setting)", IssueReport.RendererText(null));
		}

		[TestMethod]
		public void TheSystemIsNamedWithItsIdOnlyWhenTheyDiffer()
		{
			Assert.AreEqual("Game Boy Advance (GBA)", IssueReport.SystemText("Game Boy Advance", "GBA"));
			Assert.AreEqual("GB", IssueReport.SystemText("GB", "GB"));
			Assert.AreEqual("GB", IssueReport.SystemText("", "GB"));
			Assert.AreEqual("Game Boy", IssueReport.SystemText("Game Boy", ""));
		}

		[TestMethod]
		public void TheFilesToAttachAreTheOnesThatExist()
		{
			var root = Path.Combine(Path.GetTempPath(), "chimera-issue-report-" + Path.GetRandomFileName());
			var crashes = Path.Combine(root, "Crashes");
			var program = Path.Combine(root, "program");
			Directory.CreateDirectory(crashes);
			Directory.CreateDirectory(program);
			try
			{
				var project = Path.Combine(root, "run.chimeraProject");
				File.WriteAllText(project, "{}");
				var older = Path.Combine(crashes, "2026-10-01 12-00-00 pid1.txt");
				var newer = Path.Combine(crashes, "2026-10-09 12-00-00 pid2.txt");
				WriteNote(older, new System.DateTime(2026, 10, 1, 12, 0, 0), project);
				WriteNote(newer, new System.DateTime(2026, 10, 9, 12, 0, 0), project);
				File.WriteAllText(Path.ChangeExtension(older, ".dmp"), "old dump");
				File.WriteAllText(Path.ChangeExtension(newer, ".dmp"), "new dump");
				var log = Path.Combine(program, "minibox-diag.log");
				File.WriteAllText(log, "log");

				CollectionAssert.AreEqual(
					new[] { project, newer, Path.ChangeExtension(newer, ".dmp"), log },
					(System.Collections.ICollection) IssueReport.FilesToAttach(project, crashes, [ Path.Combine(root, "nowhere"), program, program ]));

				// other files are listed when they exist, once each
				var coreLog = Path.Combine(root, "core log.txt");
				File.WriteAllText(coreLog, "core");
				CollectionAssert.AreEqual(
					new[] { project, newer, Path.ChangeExtension(newer, ".dmp"), log, coreLog },
					(System.Collections.ICollection) IssueReport.FilesToAttach(project, crashes, [ program ], [ coreLog, null, "", Path.Combine(root, "gone.txt"), log ]));

				// a project that was never saved, no crash and no log: nothing to list
				Assert.AreEqual(0, IssueReport.FilesToAttach(Path.Combine(root, "unsaved.chimeraProject"), Path.Combine(root, "none"), [ root ]).Count);
				Assert.AreEqual(0, IssueReport.FilesToAttach(null, Path.Combine(root, "none"), [ ]).Count);
			}
			finally
			{
				Directory.Delete(root, recursive: true);
			}
		}

		/// <summary>
		/// A project's save data is what its slots calling themselves "save..." name, and a game's or a board's
		/// memory never is: a report may attach the saves, and must never take a game (upstream issue 719).
		/// </summary>
		[TestMethod]
		public void SaveSlotsAreTheOnesNamedSaveAndNothingElse()
		{
			foreach (var slot in new[] { "save", "savedata", "savedata2", "savedgame", "savestate" })
				Assert.IsTrue(IssueReport.IsSaveSlot(slot), slot);
			foreach (var slot in new[] { "game", "boardmemory", "support", "firmware", "Sav ed", "" })
				Assert.IsFalse(IssueReport.IsSaveSlot(slot), slot);
			Assert.IsFalse(IssueReport.IsSaveSlot(null));
		}

		/// <summary>
		/// A project's save data goes in the report's zip beside the project, where the project finds it:
		/// without it the project opened from the zip asks for files the zip does not hold (upstream 719).
		/// </summary>
		[TestMethod]
		public void TheSaveDataOfTheProjectGoesInTheReport()
		{
			var root = Path.Combine(Path.GetTempPath(), "chimera-issue-saves-" + Path.GetRandomFileName());
			Directory.CreateDirectory(root);
			try
			{
				var project = Path.Combine(root, "run.chimeraProject");
				var save = Path.Combine(root, "savedata.bin");
				var second = Path.Combine(root, "save2.bin");
				File.WriteAllText(project, "{}");
				File.WriteAllText(save, "save");
				File.WriteAllText(second, "more");
				CollectionAssert.AreEqual(
					new[] { project, save, second },
					(System.Collections.ICollection) IssueReport.FilesToAttach(project, Path.Combine(root, "none"), [ ], [ save, null, second, save ]),
					"each save once, in the order the project lists them");
			}
			finally
			{
				Directory.Delete(root, recursive: true);
			}
		}

		/// <summary>A crash note as the crash module writes one: its time, and the project its session names.</summary>
		private static void WriteNote(string path, System.DateTime localTime, string? project)
		{
			var text = "Chimera crash note\n"
				+ "time=" + localTime.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + "\n"
				+ "process=42\n\nsession:\n"
				+ (project is null ? "" : $"  project={project}\n  system=NES\n");
			File.WriteAllText(path, text);
			File.SetLastWriteTimeUtc(path, localTime.ToUniversalTime());
		}

		/// <summary>
		/// A report offers only a note written after a report was last saved: a
		/// crash is reported once, right after it happens, and the same memory dump
		/// went with every later report before (upstream 659).
		/// </summary>
		[TestMethod]
		public void AReportOffersOnlyACrashNoteNotReportedYet()
		{
			var root = Path.Combine(Path.GetTempPath(), "chimera-issue-unreported-" + Path.GetRandomFileName());
			var crashes = Path.Combine(root, "Crashes");
			Directory.CreateDirectory(crashes);
			try
			{
				var project = Path.Combine(root, "run.chimeraProject");
				File.WriteAllText(project, "{}");
				var older = Path.Combine(crashes, "2026-10-01 12-00-00 pid1.txt");
				var newer = Path.Combine(crashes, "2026-10-09 12-00-00 pid2.txt");
				WriteNote(older, new System.DateTime(2026, 10, 1, 12, 0, 0), project);
				WriteNote(newer, new System.DateTime(2026, 10, 9, 12, 0, 0), project);

				// nothing reported yet: the newest note
				CollectionAssert.Contains((System.Collections.ICollection) IssueReport.FilesToAttach(project, crashes, [ ]), newer);

				// a report saved between the two: the newer one, not the older
				var between = IssueReport.FilesToAttach(project, crashes, [ ], reportedSince: new System.DateTime(2026, 10, 5)).ToList();
				CollectionAssert.Contains(between, newer);
				CollectionAssert.DoesNotContain(between, older);

				// a report saved after both: neither note is offered again
				var after = IssueReport.FilesToAttach(project, crashes, [ ], reportedSince: new System.DateTime(2026, 10, 10)).ToList();
				Assert.IsFalse(after.Contains(older) || after.Contains(newer), "both were already sent");
			}
			finally
			{
				Directory.Delete(root, recursive: true);
			}
		}

		/// <summary>
		/// While a project is open only a note from that project is offered: a note
		/// of another project, or one with no project at all, belongs to somebody
		/// else's crash (upstream 659).
		/// </summary>
		[TestMethod]
		public void WhileAProjectIsOpenOnlyItsOwnCrashNoteIsOffered()
		{
			var root = Path.Combine(Path.GetTempPath(), "chimera-issue-project-" + Path.GetRandomFileName());
			var crashes = Path.Combine(root, "Crashes");
			Directory.CreateDirectory(crashes);
			try
			{
				var projectA = Path.Combine(root, "a.chimeraProject");
				var projectB = Path.Combine(root, "b.chimeraProject");
				var projectC = Path.Combine(root, "c.chimeraProject");
				foreach (var path in new[] { projectA, projectB, projectC }) File.WriteAllText(path, "{}");
				var noteA = Path.Combine(crashes, "2026-10-09 10-00-00 pid1.txt");
				var noteB = Path.Combine(crashes, "2026-10-09 11-00-00 pid2.txt");
				var noteNone = Path.Combine(crashes, "2026-10-09 12-00-00 pid3.txt");
				WriteNote(noteA, new System.DateTime(2026, 10, 9, 10, 0, 0), projectA);
				WriteNote(noteB, new System.DateTime(2026, 10, 9, 11, 0, 0), projectB);
				WriteNote(noteNone, new System.DateTime(2026, 10, 9, 12, 0, 0), project: null);

				var a = IssueReport.FilesToAttach(projectA, crashes, [ ]).ToList();
				CollectionAssert.Contains(a, noteA);
				Assert.IsFalse(a.Contains(noteB) || a.Contains(noteNone), "another project's note, and one with no project");

				var c = IssueReport.FilesToAttach(projectC, crashes, [ ]).ToList();
				Assert.IsFalse(c.Contains(noteA) || c.Contains(noteB) || c.Contains(noteNone), "no note names this project");

				// nothing open: the newest note is the one to offer
				CollectionAssert.Contains((System.Collections.ICollection) IssueReport.FilesToAttach(null, crashes, [ ]), noteNone);
			}
			finally
			{
				Directory.Delete(root, recursive: true);
			}
		}

		private static Dictionary<string, string> Entries(string zipPath)		{
			Dictionary<string, string> entries = new();
			using var zip = System.IO.Compression.ZipFile.OpenRead(zipPath);
			foreach (var entry in zip.Entries)
			{
				using StreamReader reader = new(entry.Open());
				entries[entry.FullName] = reader.ReadToEnd();
			}
			return entries;
		}

		[TestMethod]
		public void TheZipHoldsTheTextThePictureAndTheFilesUnderTheirOwnNames()
		{
			var root = Path.Combine(Path.GetTempPath(), "chimera-issue-zip-" + Path.GetRandomFileName());
			Directory.CreateDirectory(Path.Combine(root, "a"));
			Directory.CreateDirectory(Path.Combine(root, "b"));
			try
			{
				var project = Path.Combine(root, "a", "run.chimeraProject");
				var log = Path.Combine(root, "a", "minibox-diag.log");
				var sameName = Path.Combine(root, "b", "minibox-diag.log");
				File.WriteAllText(project, "{project}");
				File.WriteAllText(log, "first log");
				File.WriteAllText(sameName, "second log");
				var zipPath = Path.Combine(root, "report.zip");
				IssueReport.ZipResult result;
				// a log this program still has open for writing is read all the same
				using (var open = new FileStream(log, FileMode.Open, FileAccess.Write, FileShare.Read))
				{
					result = IssueReport.WriteZip(zipPath, "**Chimera build:** x\r\n**Game:** y", [ 1, 2, 3 ], [ project, log, sameName, Path.Combine(root, "gone.dmp") ]);
				}

				CollectionAssert.AreEqual(new[] { Path.Combine(root, "gone.dmp") }, (System.Collections.ICollection) result.NotRead);
				Assert.AreEqual(new FileInfo(zipPath).Length, result.Bytes);
				var entries = Entries(zipPath);
				CollectionAssert.AreEquivalent(
					new[] { "report.md", "game.png", "run.chimeraProject", "minibox-diag.log", "minibox-diag (2).log" },
					entries.Keys);
				Assert.AreEqual("**Chimera build:** x\n**Game:** y\n", entries["report.md"]);
				Assert.AreEqual("\u0001\u0002\u0003", entries["game.png"]);
				Assert.AreEqual("{project}", entries["run.chimeraProject"]);
				Assert.AreEqual("first log", entries["minibox-diag.log"]);
				Assert.AreEqual("second log", entries["minibox-diag (2).log"]);

				// with nothing but the text, the zip holds the text
				var textOnly = Path.Combine(root, "text.zip");
				IssueReport.WriteZip(textOnly, "t", null, [ ]);
				CollectionAssert.AreEquivalent(new[] { "report.md" }, Entries(textOnly).Keys);
			}
			finally
			{
				Directory.Delete(root, recursive: true);
			}
		}

		/// <summary>Whether the call failed the one way callers are told about: an IOException, or a kind of one.</summary>
		private static bool Refused(System.Action write)
		{
			try
			{
				write();
				return false;
			}
			catch (IOException)
			{
				return true;
			}
		}

		[TestMethod]
		public void AZipThatCannotBeWrittenLeavesNoFileBehind()
		{
			var root = Path.Combine(Path.GetTempPath(), "chimera-issue-zip-" + Path.GetRandomFileName());
			Directory.CreateDirectory(root);
			try
			{
				// a folder is where the zip should go: it cannot be created
				var blocked = Path.Combine(root, "is-a-folder.zip");
				Directory.CreateDirectory(blocked);
				Assert.IsTrue(Refused(() => IssueReport.WriteZip(blocked, "t", null, [ ])), "writing over a folder should fail");
				Assert.IsTrue(Directory.Exists(blocked), "the folder in the way was not touched");
				var nowhere = Path.Combine(root, "no-such-folder", "x.zip");
				Assert.IsTrue(Refused(() => IssueReport.WriteZip(nowhere, "t", null, [ ])), "writing into a folder that is not there should fail");
				Assert.IsFalse(File.Exists(nowhere));
			}
			finally
			{
				Directory.Delete(root, recursive: true);
			}
		}
	}
}
