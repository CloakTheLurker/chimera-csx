using System.Collections.Generic;
using System.IO;
using System.Linq;

using Chimera.Client.Common;
using Chimera.Client.GUI;
using Chimera.Emulation.Common;
using Chimera.Emulation.Common.Engine;
using Chimera.Emulation.Common.Waterbox;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// A firmware entry that says "acceptAny" takes any file of its size as the
	/// person's own, and names its known dumps (user-decided 2026-12-04, issue
	/// 725). A known dump is found by its hash and named; a file of another size
	/// is refused; a file of its size is taken as the person's own, said in one
	/// line, and the project pins its hash. An entry without the key still takes
	/// only its exact file.
	/// </summary>
	[TestClass]
	public class WizardAnyFirmwareTests
	{
		private static string _dir = "";

		[ClassInitialize]
		public static void MakePlayground(TestContext _)
		{
			_dir = Path.Combine(Path.GetTempPath(), $"chimera-wizard-any-fw-{System.Diagnostics.Process.GetCurrentProcess().Id}");
			Directory.CreateDirectory(_dir);
		}

		[ClassCleanup(ClassCleanupBehavior.EndOfClass)]
		public static void RemovePlayground() => Directory.Delete(_dir, recursive: true);

		private sealed record Fixture(WaterboxConfig Cfg, string Known, string Mine, string Short, string KnownSha1, string MineSha1);

		private static Fixture MakeFixture(string dir, bool acceptAny = true)
		{
			var known = Path.Combine(dir, "known.bin");
			File.WriteAllText(known, "the revised logo!");                       // 17 bytes
			var mine = Path.Combine(dir, "mine.bin");
			File.WriteAllText(mine, "a logo of my own!");                        // 17 bytes
			var small = Path.Combine(dir, "short.bin");
			File.WriteAllText(small, "a logo of my own");                        // 16 bytes
			var knownSha1 = ChimeraEngine.Sha1Hex(File.ReadAllBytes(known));
			var mineSha1 = ChimeraEngine.Sha1Hex(File.ReadAllBytes(mine));
			WaterboxConfig cfg = new()
			{
				Firmware =
				[
					new()
					{
						Id = "logo",
						Display = "The logo",
						Label = "The logo",
						Size = 17,
						AcceptAny = acceptAny,
						Sha1 = new string('1', 40),
						Sha1s = [ new FirmwareDump { Sha1 = knownSha1, Label = "Revised logo" } ],
					},
				],
			};
			return new Fixture(cfg, known, mine, small, knownSha1, mineSha1);
		}

		private static NewProjectWizard MakeForm()
		{
			NewProjectWizard form = new([ ], static _ => [ ]);
			form.Show();
			return form;
		}

		private static string NewDir()
		{
			var dir = Path.Combine(_dir, Path.GetRandomFileName());
			Directory.CreateDirectory(dir);
			return dir;
		}

		[TestMethod]
		public void AKnownDumpIsFoundAndNamed()
		{
			var dir = NewDir();
			using var form = MakeForm();
			var fixture = MakeFixture(dir);
			form.UseFirmwareNeeds(fixture.Cfg, [ ("logo", 0) ], FirmwareLocator.BuildIndex([ dir ]));

			Assert.IsTrue(form.FirmwareSatisfied("logo"), "a known dump is found by its hash under any name");
			Assert.AreEqual(fixture.Known, form.ChosenFirmwarePath("logo"));
			Assert.IsFalse(form.FirmwareIsCustom("logo"), "a dump the package names is its own, not the person's");
			Assert.AreEqual("Revised logo", form.FirmwareKnownDump("logo"), "the package's name for the dump it found");
			Assert.AreEqual("found: known.bin (Revised logo)", form.FirmwareRowStatus("logo"));
			Assert.AreEqual("", form.StatusText);
		}

		[TestMethod]
		public void AFileOfAnotherSizeIsRefused()
		{
			var dir = NewDir();
			using var form = MakeForm();
			var fixture = MakeFixture(dir);
			form.UseFirmwareNeeds(fixture.Cfg, [ ("logo", 0) ], FirmwareLocator.BuildIndex([ dir ]));

			form.ProvideFirmware("logo", fixture.Short);
			Assert.AreEqual("short.bin is 16 bytes, and this firmware is 17 bytes", form.StatusText);
			Assert.IsTrue(form.FirmwareSatisfied("logo"), "what was found stays: a refused file is not a choice");
			Assert.AreEqual(fixture.Known, form.ChosenFirmwarePath("logo"));
		}

		[TestMethod]
		public void AFileOfItsSizeIsThePersonsOwn()
		{
			var dir = NewDir();
			using var form = MakeForm();
			var fixture = MakeFixture(dir);
			form.UseFirmwareNeeds(fixture.Cfg, [ ("logo", 0) ], FirmwareLocator.BuildIndex([ dir ]));

			form.ProvideFirmware("logo", fixture.Mine);
			Assert.IsTrue(form.FirmwareSatisfied("logo"));
			Assert.IsTrue(form.FirmwareIsCustom("logo"), "a dump the core does not know is the person's own");
			Assert.AreEqual("", form.FirmwareKnownDump("logo"), "and is named by nothing");
			Assert.AreEqual(
				$"mine.bin is not a dump this core knows. It is used as your own: the project pins its hash ({fixture.MineSha1}),"
					+ " and a movie made with it plays back only with this file",
				form.StatusText);
			Assert.AreEqual("your own: mine.bin", form.FirmwareRowStatus("logo"));

			var remembered = form.ProvidedFirmwareDumps.Single(d => d.Decl.Id == "logo");
			Assert.AreEqual(fixture.Mine, remembered.Path);
			Assert.AreEqual(fixture.MineSha1, remembered.Sha1, "the project pins the file's own hash");
		}

		[TestMethod]
		public void AnEntryWithoutTheKeyRefusesTheSameFile()
		{
			var dir = NewDir();
			using var form = MakeForm();
			var fixture = MakeFixture(dir, acceptAny: false);
			form.UseFirmwareNeeds(fixture.Cfg, [ ("logo", 0) ], [ ]);

			form.ProvideFirmware("logo", fixture.Mine);
			Assert.IsFalse(form.FirmwareSatisfied("logo"), "an entry without the key takes exact files only");
			Assert.AreEqual(
				$"mine.bin is not this file: its hash is {fixture.MineSha1}, the requirement is {fixture.Cfg.Firmware![0].Sha1}",
				form.StatusText);
		}

		[TestMethod]
		public void ADumpListedAfterTheFirstIsStillKnown()
		{
			// the entry's own sha1 is a placeholder; the dump chosen is the one
			// its sha1s list names - known, not the person's own (it was judged
			// against the first hash alone before issue 725)
			var dir = NewDir();
			using var form = MakeForm();
			var fixture = MakeFixture(dir);
			form.UseFirmwareNeeds(fixture.Cfg, [ ("logo", 0) ], [ ]);
			form.ProvideFirmware("logo", fixture.Known);
			Assert.IsFalse(form.FirmwareIsCustom("logo"), "a named dump is the core's own, whichever item of sha1s names it");
			Assert.AreEqual("Revised logo", form.FirmwareKnownDump("logo"));
			Assert.AreEqual("", form.StatusText, "nothing to warn about: the core knows this file");
		}
	}
}
