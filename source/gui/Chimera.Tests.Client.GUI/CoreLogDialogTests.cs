using System.IO;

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
