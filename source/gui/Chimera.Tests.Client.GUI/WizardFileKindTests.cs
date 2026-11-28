using System.Linq;

using Chimera.Client.Common;
using Chimera.Client.GUI;
using Chimera.Emulation.Common.Waterbox;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// New Project takes a file only in a slot that takes its kind, and says where
	/// a refused file belongs; a slot closed by the chosen machine that still holds
	/// files says where they go (upstream 664).
	/// </summary>
	[TestClass]
	public class WizardFileKindTests
	{
		private const string Declaration = """
			{
			  "slots": [
			    { "id": "disc", "title": "Disc", "min": 0, "max": 1, "formats": ["cue", "iso"] },
			    { "id": "disk", "title": "Disk", "min": 0, "max": 1, "formats": ["adf", "ipf"] }
			  ]
			}
			""";

		/// <summary>The same shape gpgx declares: the chosen machine decides which slot is on.</summary>
		private const string Machines = """
			{
			  "slots": [
			    { "id": "md", "title": "Cartridge", "min": 0, "max": 1, "formats": ["md", "bin"],
			      "exposedWhen": { "setting": "systemHardware", "is": "genesis" } },
			    { "id": "cd", "title": "Sega CD discs", "min": 0, "max": 1, "formats": ["cue", "bin"],
			      "exposedWhen": { "setting": "systemHardware", "is": "segacd" } }
			  ]
			}
			""";

		private static NewProjectWizard MakeForm()
		{
			NewProjectWizard form = new([ ], static _ => [ ]);
			form.Show();
			form.UseDeclaration(TestPackages.Slots(Declaration));
			return form;
		}

		private static NewProjectWizard MakeMachinesForm(string machine)
		{
			NewProjectWizard form = new([ ], static _ => [ ]);
			form.Show();
			form.UseSettingsDecls(
			[
				new WaterboxConfig.SettingDecl
				{
					Name = "systemHardware",
					Type = "enum",
					Options = [ "genesis", "segacd" ],
					Default = "genesis",
				},
			]);
			form.SetSettingValue("systemHardware", machine);
			form.UseDeclaration(TestPackages.Slots(Machines));
			return form;
		}

		[TestMethod]
		public void AWrongKindIsRefusedAndTheSlotThatTakesItIsNamed()
		{
			using var form = MakeForm();
			form.AddFileToSlot("disc", "/games/leisure.ipf");
			Assert.AreEqual(0, form.FilesInSlot("disc").Count, "the disc slot took a disk");
			StringAssert.Contains(form.StatusText, "leisure.ipf does not go in Disc: Disk takes it. Add it to Disk.");
		}

		[TestMethod]
		public void AFileNoSlotTakesIsRefusedAndThisSlotSaysWhatItTakes()
		{
			using var form = MakeForm();
			form.AddFileToSlot("disc", "/games/notes.txt");
			Assert.AreEqual(0, form.FilesInSlot("disc").Count);
			StringAssert.Contains(form.StatusText, "notes.txt does not go in Disc: this core takes no such file");
			StringAssert.Contains(form.StatusText, "cue");
		}

		[TestMethod]
		public void AFileOfTheRightKindIsStillTaken()
		{
			using var form = MakeForm();
			form.AddFileToSlot("disc", "/games/leisure.cue");
			CollectionAssert.AreEqual(new[] { "/games/leisure.cue" }, form.FilesInSlot("disc").ToArray());
			Assert.AreEqual("", form.StatusText);
		}

		[TestMethod]
		public void AClosedSlotWithFilesSaysWhereTheyGo()
		{
			using var form = MakeMachinesForm("segacd");
			form.AddFileToSlot("cd", "/games/disc.bin");
			Assert.IsTrue(form.SlotAvailable("cd"), "the Sega CD is the machine that takes discs");

			form.SetSettingValue("systemHardware", "genesis");
			Assert.IsFalse(form.SlotAvailable("cd"), "the Mega Drive has no CD drive");
			StringAssert.Contains(form.SlotCaption("cd"), "disc.bin goes in Cartridge");
		}

		[TestMethod]
		public void AClosedSlotWhoseFilesNoSlotTakesSaysSo()
		{
			using var form = MakeMachinesForm("segacd");
			form.AddFileToSlot("cd", "/games/disc.cue");
			form.SetSettingValue("systemHardware", "genesis");
			StringAssert.Contains(form.SlotCaption("cd"), "no slot of this machine takes its files");
		}
	}
}
