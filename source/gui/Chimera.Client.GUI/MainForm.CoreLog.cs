#nullable enable

using System;
using System.IO;

using Chimera.Client.Common;
using Chimera.Emulation.Common;
using Chimera.Emulation.Common.Engine;

namespace Chimera.Client.GUI
{
	public partial class MainForm
	{
		/// <summary>
		/// Tools &gt; Export Core Log...: what the core says, kept in a file for an issue
		/// report. Chimera keeps no core log unless somebody asks here, and nothing
		/// remembers that they did - every run starts with it off. The engine and miniBox
		/// do the keeping (ce_core_log); this only asks where, and reboots so the log
		/// covers the core from its start (RPCS3 keeps its full log only from boot).
		/// </summary>
		private void ExportCoreLogMenuItem_Click(object sender, EventArgs e)
		{
			var current = ChimeraEngine.CoreLogPath;
			if (current.Length is not 0)
			{
				StopCoreLogAsked(current);
				return;
			}

			var core = Emulator.IsNull() ? "" : Emulator.Attributes().CoreName;
			var madeForDialog = new System.Collections.Generic.List<string>();
			var dir = CoreLogDialogFolder(Config.PathEntries, core, madeForDialog);
			var path = this.ShowFileSaveDialog(
				initDir: dir,
				fileExt: "txt",
				filter: new FilesystemFilterSet(FilesystemFilter.TextFiles),
				initFileName: $"{(core.Length is 0 ? "Chimera" : core)} core log {DateTime.Now:yyyy-MM-dd HH.mm.ss}.txt");
			// a folder made for this dialog goes again when nothing is saved there (upstream 5ecc48ab)
			PathEntryExtensions.RemoveDialogFolders(madeForDialog, path);
			if (path is null) return;

			if (!ChimeraEngine.StartCoreLog(path, out var error))
			{
				ShowMessageBox(owner: null, $"The core log could not be started: {error}", "Export Core Log", EMsgBoxIcon.Error);
				return;
			}

			if (Emulator.IsNull())
			{
				ShowMessageBox(owner: null,
					"The core log is on. Load the game and do what shows the problem, then come back to Tools > Export Core Log... to turn it off.",
					"Export Core Log");
				return;
			}

			if (this.ModalMessageBox2(
				caption: "Export Core Log",
				icon: EMsgBoxIcon.Question,
				text: "The core log is on. Reboot the core now, so the log covers it from the start?"
					+ " Some cores keep their full log only from boot."
					+ "\n\nThen do what shows the problem, and come back to Tools > Export Core Log... to turn it off."))
			{
				// a restart with changes not saved asks about them first (upstream 9ccec5a8)
				if (Tools.AskSave("Reboot Core")) RebootCore();
			}
		}

		/// <summary>
		/// Where Tools &gt; Export Core Log... offers its file (upstream 8997b002, issue 722): the
		/// core's own folder of Output, made as the dialog opens, and Output itself with no core
		/// open - a log started then notes every core opened after it, so no one core's folder
		/// fits it. Another folder can still be picked in the dialog.
		/// </summary>
		internal static string CoreLogDialogDir(PathEntryCollection paths, string coreName)
			=> CoreLogDialogFolder(paths, coreName, new System.Collections.Generic.List<string>());

		/// <summary>
		/// The same, remembering the folders it made in <paramref name="made"/> so
		/// the caller can take them away again when the dialog closes with nothing
		/// saved there (upstream 5ecc48ab).
		/// </summary>
		internal static string CoreLogDialogFolder(PathEntryCollection paths, string coreName, System.Collections.Generic.List<string> made)
			=> paths.MakeOutputFolderForDialog(coreName, made);

		private void StopCoreLogAsked(string current)
		{
			var size = File.Exists(current) ? new FileInfo(current).Length : 0;
			if (!this.ModalMessageBox2(
				caption: "Export Core Log",
				icon: EMsgBoxIcon.Question,
				text: $"The core log is on, and is being written to\n\n{current}\n\n({size / 1024:N0} KB so far). Turn it off?"))
			{
				return;
			}
			ChimeraEngine.StopCoreLog();
			ShowMessageBox(owner: null,
				$"The core log is off. It is in\n\n{current}\n\nAttach that file to your issue.",
				"Export Core Log");
		}
	}
}
