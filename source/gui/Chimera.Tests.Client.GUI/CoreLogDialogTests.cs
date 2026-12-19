using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Chimera.Client.Common;
using Chimera.Client.GUI;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// Tools > Export Core Log... offers its file in the core's own folder of Output, made as
	/// the dialog opens, and in Output itself with no core open (upstream 8997b002, issue 722).
	/// A log started with no core notes every core opened after it, so no one core's folder
	/// fits that case. The dialog itself is the system's and is not shown here.
	/// </summary>
	[TestClass]
	public class CoreLogDialogTests
	{
		/// <summary>
		/// A folder made for the dialog goes again when the dialog closes with
		/// nothing saved there (upstream 5ecc48ab): the core's folder and Output
		/// itself when both were made for the dialog; a folder holding the chosen
		/// file, or one that held anything already, is kept.
		/// </summary>
		/// <summary>
		/// The piano roll's right-click menu lists the editing actions first
		/// (upstream 19764afb, issue 836): copy through clone # of times, then
		/// markers, deselect, the greenzone and cancel seek, truncate, branch.
		/// Read from the Designer, as MenuContractTests reads menu contracts.
		/// </summary>
		[TestMethod]
		public void TheRollMenuListsEditingActionsFirst()
		{
			var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
			while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "official-cores.json")))
			{
				dir = dir.Parent;
			}
			if (dir is null)
			{
				Assert.Inconclusive("the source tree is not beside this assembly, so the designer's source cannot be read");
				return;
			}

			var designer = File.ReadAllText(Path.Combine(dir.FullName, "source", "gui", "Chimera.Client.GUI", "tools", "TAStudio", "TAStudio.Designer.cs"));
			var at = designer.IndexOf("this.RightClickMenu.Items.AddRange", StringComparison.Ordinal);
			Assert.IsTrue(at >= 0, "RightClickMenu's items were not found");
			var end = designer.IndexOf("});", at, StringComparison.Ordinal);
			var block = designer.Substring(at, end - at);
			var items = System.Text.RegularExpressions.Regex.Matches(block, @"this\.(\w+)")
				.Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).ToList();
			int At(string item) => items.IndexOf(item);

			Assert.IsTrue(At("copyToolStripMenuItem") >= 0 && At("copyToolStripMenuItem") < At("SetMarkersContextMenuItem"),
				"copy is not above the marker actions");
			Assert.IsTrue(At("CloneXTimesContextMenuItem") >= 0 && At("CloneXTimesContextMenuItem") < At("SetMarkersContextMenuItem"),
				"clone # of times is not above the marker actions");
			Assert.IsTrue(At("SetMarkersContextMenuItem") < At("DeselectContextMenuItem")
				&& At("DeselectContextMenuItem") < At("UngreenzoneContextMenuItem")
				&& At("UngreenzoneContextMenuItem") < At("TruncateContextMenuItem")
				&& At("TruncateContextMenuItem") < At("BranchContextMenuItem"),
				"markers, deselect, greenzone, truncate, branch are not in their order after the editing actions");
		}

		[TestMethod]
		public void CancelledDialogFoldersGoAgain()
		{
			var root = Path.Combine(Path.GetTempPath(), "chimera-corelog-" + Path.GetRandomFileName());
			var output = Path.Combine(root, "output");
			try
			{
				PathEntryCollection paths = new();
				paths[PathEntryCollection.GLOBAL, "Output"].Path = output;

				var made = new System.Collections.Generic.List<string>();
				var dir = MainForm.CoreLogDialogFolder(paths, "Synth Core", made);
				PathEntryExtensions.RemoveDialogFolders(made, null);
				Assert.IsFalse(Directory.Exists(dir), "cancelled: the core's folder made for the dialog is gone");
				Assert.IsFalse(Directory.Exists(output), "and Output itself, made only for this dialog, with it");

				MainForm.CoreLogDialogFolder(paths, "Synth Core", made);
				var chosen = Path.Combine(dir, "core log.txt");
				PathEntryExtensions.RemoveDialogFolders(made, chosen);
				Assert.IsTrue(Directory.Exists(dir), "a folder holding the chosen file is kept");

				// a folder that was there before is not remembered, so never removed
				MainForm.CoreLogDialogFolder(paths, "Synth Core", made);
				Assert.AreEqual(0, made.Count, "nothing was made for this dialog: both folders were already there");
				PathEntryExtensions.RemoveDialogFolders(made, null);
				Assert.IsTrue(Directory.Exists(dir));
			}
			finally
			{
				if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
			}
		}

		[TestMethod]
		public void ItOpensInTheCoresOwnFolderOfOutput()
		{
			var root = Path.Combine(Path.GetTempPath(), "chimera-corelog-" + Path.GetRandomFileName());
			var output = Path.Combine(root, "output");
			try
			{
				PathEntryCollection paths = new();
				paths[PathEntryCollection.GLOBAL, "Output"].Path = output;

				Assert.AreEqual(Path.Combine(output, "synth-core"), MainForm.CoreLogDialogDir(paths, "Synth Core"),
					"the core's folder is its name in lower case, spaces as dashes");
				Assert.IsTrue(Directory.Exists(Path.Combine(output, "synth-core")), "made as the dialog opens");

				Assert.AreEqual(output, MainForm.CoreLogDialogDir(paths, ""),
					"no core open: Output itself, a log then covering every core opened after it");
				Assert.IsTrue(Directory.Exists(output));
			}
			finally
			{
				if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
			}
		}
	}
}
