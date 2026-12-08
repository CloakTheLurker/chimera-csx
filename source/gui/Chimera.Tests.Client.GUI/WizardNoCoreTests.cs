using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

using Chimera.Client.Common;
using Chimera.Client.GUI;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// Issue 736: New Project on a machine with no core installed says where
	/// cores come from, links to the list and can open the cores folder - and a
	/// core put in that folder while the wizard is open is found when the person
	/// comes back to the window.
	/// </summary>
	[TestClass]
	public class WizardNoCoreTests
	{
		private static string UnmadeFolder()
			=> Path.Combine(Path.GetTempPath(), $"chimera-wizard-nocore-{Guid.NewGuid():N}");

		private static NewProjectWizard MakeForm(
			string folder,
			Action<string>? opened = null,
			Func<IReadOnlyList<DiscoveredCorePackage>>? scan = null)
		{
			NewProjectWizard form = new([ ], static _ => [ ],
				coresFolder: () => folder, openCoresFolder: opened, scanForCores: scan ?? (static () => [ ]));
			form.Show();
			return form;
		}

		[TestMethod]
		public void WithNoCorePageOneSaysWhereCoresComeFrom()
		{
			using var form = MakeForm(UnmadeFolder());

			Assert.IsTrue(form.NoCoreNoteVisible);
			Assert.IsTrue(form.Controls.Find("NoCoreNote", true).Single().Visible, "the note is on page one");
			Assert.AreEqual(0, form.CoreChoiceLines.Count, "there is no core to choose");
			Assert.IsNull(form.ChosenCoreName);
		}

		[TestMethod]
		public void TheNoteOpensTheCoresFolder()
		{
			var folder = UnmadeFolder();
			string? opened = null;
			using var form = MakeForm(folder, f => opened = f);
			try
			{
				Assert.IsFalse(Directory.Exists(folder));

				((Button)form.Controls.Find("OpenCoresFolder", true).Single()).PerformClick();

				Assert.IsTrue(Directory.Exists(folder), "the folder is made, as the Core Manager's button does");
				Assert.AreEqual(folder, opened);
			}
			finally
			{
				if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
			}
		}

		[TestMethod]
		public void ACorePutInTheFolderWhileTheWizardIsOpenIsFound()
		{
			var folder = UnmadeFolder();
			IReadOnlyList<DiscoveredCorePackage> found = [ ];
			using var form = MakeForm(folder, scan: () => found);
			Assert.IsTrue(form.NoCoreNoteVisible);

			// the person downloaded the package and put it in the folder, then came back
			found = [ new DiscoveredCorePackage { Name = "acme", Path = Path.Combine(folder, "acme.chimeraCore") } ];
			form.LookForCoresAgain();

			Assert.IsFalse(form.NoCoreNoteVisible, "the note has done its work");
			Assert.AreEqual(1, form.CoreChoiceLines.Count);
			Assert.AreEqual("acme", form.ChosenCoreName);
		}
	}
}
