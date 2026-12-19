using System.Collections.Generic;
using System.IO;
using Chimera.Common;
using Chimera.Common.PathExtensions;
using Chimera.Common.StringExtensions;
using Chimera.Emulation.Common;

namespace Chimera.Client.Common
{
	public static class PathEntryExtensions
	{
		public static string GlobalBaseAbsolutePath(this PathEntryCollection collection)
		{
			var globalBase = collection[PathEntryCollection.GLOBAL, "Base"].Path;

			// if %exe% prefixed then substitute exe path and repeat
			if (globalBase.StartsWithIgnoreCase("%exe%"))
			{
				globalBase = PathUtils.ExeDirectoryPath + globalBase.Substring(5);
			}

			// absolute paths get returned without change
			// (this is done after keyword substitution to avoid problems though)
			if (globalBase.IsAbsolute())
			{
				return globalBase;
			}

			// non-absolute things are relative to exe path
			globalBase = Path.Combine(PathUtils.ExeDirectoryPath, globalBase);
			return globalBase;
		}

		/// <summary>
		/// The one folder a core's own files go in (upstream 655): "output" under
		/// the base, unless Config &gt; Paths names another. Nothing makes it until a
		/// file is written there.
		/// </summary>
		public static string OutputAbsolutePath(this PathEntryCollection collection)
		{
			var entry = collection[PathEntryCollection.GLOBAL, "Output"];
			return collection.AbsolutePathFor(entry?.Path ?? Path.Combine(".", "output"));
		}

		/// <summary>
		/// A core's folder inside Output: output/&lt;core id&gt;, the id being the core's
		/// name in lower case with dashes for spaces (upstream 655). With no core, or
		/// a name that gives no id, Output itself.
		/// </summary>
		public static string OutputForCore(this PathEntryCollection collection, string coreName)
		{
			var output = collection.OutputAbsolutePath();
			var id = PathEntryCollection.CoreIdFor(coreName);
			return id.Length is 0 ? output : Path.Combine(output, id);
		}

		/// <summary>
		/// Makes a core's Output folder for a save dialog and remembers, in
		/// <paramref name="made"/> (deepest first), the folders it made that were
		/// not there before: the core's folder, and Output itself when it was not
		/// there either (upstream 5ecc48ab). RemoveDialogFolders takes them away
		/// again when the dialog closes and nothing was saved there, so a
		/// cancelled dialog leaves no empty folders behind.
		/// </summary>
		public static string MakeOutputFolderForDialog(this PathEntryCollection collection, string coreName, List<string> made)
		{
			var dir = collection.OutputForCore(coreName);
			var output = collection.OutputAbsolutePath();
			if (!Directory.Exists(dir)) made.Add(dir);
			if (!string.Equals(dir, output, StringComparison.Ordinal) && !Directory.Exists(output)) made.Add(output);
			Directory.CreateDirectory(dir);
			return dir;
		}

		/// <summary>
		/// Takes away the folders MakeOutputFolderForDialog made, deepest first,
		/// while each is still empty and does not hold the file the dialog chose;
		/// a folder holding anything is kept. Forgotten either way.
		/// </summary>
		public static void RemoveDialogFolders(List<string> made, string? chosenFile)
		{
			foreach (var dir in made)
			{
				if (chosenFile is not null && IsInsideDialogFolder(chosenFile, dir)) continue;
				try
				{
					Directory.Delete(dir);
				}
				catch
				{
					// not empty (something was saved or was always there), or gone already: kept
				}
			}
			made.Clear();
		}

		private static bool IsInsideDialogFolder(string chosenFile, string dir)
		{
			var file = Path.GetFullPath(chosenFile);
			var folder = Path.GetFullPath(dir);
			return file.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
				|| file.StartsWith(folder + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Returns an absolute path for the given relative path. Wildcards are
		/// supported. Anything that cannot be resolved falls back to the global base.
		/// </summary>
		public static string AbsolutePathFor(this PathEntryCollection collection, string path)
		{
			// warning: supposedly Path.GetFullPath accesses directories (and needs permissions)
			return Path.GetFullPath(collection.AbsolutePathForInner(path));
		}

		private static string AbsolutePathForInner(this PathEntryCollection collection, string path)
		{
			if (path.Length < 1)
			{
				return collection.GlobalBaseAbsolutePath();
			}

			if (path == "%recent%") return PathUtils.SpecialRecentsDir;

			if (path.StartsWithOrdinal("%exe%"))
			{
				return PathUtils.ExeDirectoryPath + path.Substring(5);
			}

			if (path.StartsWithOrdinal("%rom%"))
			{
				return collection.LastRomPath + path.Substring(5);
			}

			if (path[0] == '.')
			{
				if (path.Length == 1)
				{
					return collection.GlobalBaseAbsolutePath();
				}

				if (path[0] == '.')
				{
					path = path.Remove(0, 1);
					path = path.Insert(0, collection.GlobalBaseAbsolutePath());
				}

				return path;
			}

			bool isAbsolute;
			try
			{
				isAbsolute = path.IsAbsolute();
			}
			catch
			{
				isAbsolute = false;
			}

			// all bad paths default to EXE
			return isAbsolute ? path : PathUtils.ExeDirectoryPath;
		}

		/// <summary>
		/// The folder inspected for firmware matches before the user is ever
		/// asked (docs/project.md): drop dumps here once, satisfy wizards forever.
		/// </summary>
		public static string FirmwareAbsolutePath(this PathEntryCollection collection)
		{
			var entry = collection[PathEntryCollection.GLOBAL, "Firmware"];
			var path = entry?.Path ?? Path.Combine(".", "Firmware");
			return collection.AbsolutePathFor(path);
		}

		/// <summary>
		/// A folder a person scanned and found firmware in becomes the Firmware folder of
		/// Config &gt; Paths, but only while the folder named there does not exist - which is
		/// how a new install starts, since nothing creates it. Then Scan Folder opens there
		/// next time and Paths says where the files really are (issue #293). A folder the
		/// person named and made is never replaced. Returns whether the entry changed.
		/// </summary>
		public static bool AdoptFirmwareFolder(this PathEntryCollection collection, string scannedFolder)
		{
			if (string.IsNullOrWhiteSpace(scannedFolder) || !Directory.Exists(scannedFolder)) return false;
			if (Directory.Exists(collection.FirmwareAbsolutePath())) return false;
			var entry = collection[PathEntryCollection.GLOBAL, "Firmware"];
			if (entry is null) return false;
			entry.Path = Path.GetFullPath(scannedFolder);
			return true;
		}

		public static string MovieAbsolutePath(this PathEntryCollection collection)
		{
			var path = collection[PathEntryCollection.GLOBAL, "Movies"].Path;
			return collection.AbsolutePathFor(path);
		}

		public static string MovieBackupsAbsolutePath(this PathEntryCollection collection)
		{
			var path = collection[PathEntryCollection.GLOBAL, "Movie backups"].Path;
			return collection.AbsolutePathFor(path);
		}

		public static string AvAbsolutePath(this PathEntryCollection collection)
		{
			var path = collection[PathEntryCollection.GLOBAL, "A/V Dumps"].Path;
			return collection.AbsolutePathFor(path);
		}

		public static string LuaAbsolutePath(this PathEntryCollection collection)
		{
			var path = collection[PathEntryCollection.GLOBAL, "Lua"].Path;
			return collection.AbsolutePathFor(path);
		}

		/// <summary>Where the themes are: the folder the bundle ships them in, unless somebody chose another (docs/theming.md).</summary>
		public static string ThemesAbsolutePath(this PathEntryCollection collection)
		{
			var path = collection[PathEntryCollection.GLOBAL, "Themes"].Path;
			return collection.AbsolutePathFor(path);
		}

		public static string LogAbsolutePath(this PathEntryCollection collection)
		{
			var path = collection.ResolveToolsPath(collection[PathEntryCollection.GLOBAL, "Debug Logs"].Path);
			return collection.AbsolutePathFor(path);
		}

		public static string WatchAbsolutePath(this PathEntryCollection collection)
		{
			var path = collection.ResolveToolsPath(collection[PathEntryCollection.GLOBAL, "Watch (.wch)"].Path);
			return collection.AbsolutePathFor(path);
		}

		/// <summary>Where Report an Issue's Save as Zip opens: Config > Paths, Bug reports (issue 340).</summary>
		public static string BugReportsAbsolutePath(this PathEntryCollection collection)
		{
			var path = collection[PathEntryCollection.GLOBAL, "Bug reports"].Path;
			return collection.AbsolutePathFor(path);
		}

		public static string ToolsAbsolutePath(this PathEntryCollection collection)
		{
			var path = collection[PathEntryCollection.GLOBAL, "Tools"].Path;
			return collection.AbsolutePathFor(path);
		}

		/// <summary>
		/// Where a file or folder dialog should open: the first of <paramref name="candidates"/>
		/// that is a folder that exists, or "" - which leaves the dialog to its own default.
		/// A folder from Config > Paths is an answer the person has already given, so a
		/// dialog starts there; but a folder that is not there is no starting point, and
		/// MainForm's dialog helper refuses one outright in a DEBUG build. Null, empty and
		/// blank candidates are passed over.
		/// </summary>
		public static string FirstExistingDir(params string[] candidates)
		{
			foreach (var candidate in candidates)
			{
				if (!string.IsNullOrWhiteSpace(candidate) && Directory.Exists(candidate)) return candidate;
			}
			return string.Empty;
		}

		/// <summary>
		/// Where a dialog about a game's files opens (Open ROM, Export Save Data): the
		/// ROM folder when it exists - by default a folder nobody has made - else the
		/// folder the last ROM was opened from, else "" for the dialog's own default.
		/// <see cref="PathEntryCollection.LastRomPath"/> starts as "." and means nothing
		/// until a ROM has been opened.
		/// </summary>
		public static string RomDialogDir(this PathEntryCollection collection)
			=> FirstExistingDir(
				collection.RomAbsolutePath(),
				collection.LastRomPath is "." ? string.Empty : collection.LastRomPath);

		/// <summary>
		/// Where a dialog that picks a game's files opens, the Reproducible Media Maker's being
		/// the one that asks (upstream e4af7c2e, issue 702): the ROM folder when one was set in
		/// Config &gt; Paths - or the nearest folder above it that is there - else "" so that the
		/// dialog opens where it was last used, or in its own default. The default "." is not a
		/// choice and is passed over.
		/// </summary>
		public static string BrowseFolder(this PathEntryCollection collection)
		{
			if (collection.UseRecentForRoms) return string.Empty;
			var path = collection[PathEntryCollection.GLOBAL, "ROM"]?.Path;
			if (string.IsNullOrWhiteSpace(path) || path is ".") return string.Empty;
			var at = collection.AbsolutePathFor(path);
			while (!string.IsNullOrWhiteSpace(at) && !Directory.Exists(at))
			{
				at = Path.GetDirectoryName(at);
			}
			return at ?? string.Empty;
		}

		public static string RomAbsolutePath(this PathEntryCollection collection)
		{
			if (collection.UseRecentForRoms)
			{
				return string.Empty; // instructs `OpenFileDialog` to use the dir of the most-recently-opened file
			}

			var path = collection[PathEntryCollection.GLOBAL, "ROM"];

			return collection.AbsolutePathFor(path.Path);
		}

		/// <summary>
		/// Takes an absolute path and attempts to convert it to a relative one under the
		/// global base; a path that is not a subfolder of the base is returned unaltered.
		/// </summary>
		public static string TryMakeRelative(this PathEntryCollection collection, string absolutePath)
			=> absolutePath.MakeRelativeTo(collection.GlobalBaseAbsolutePath());

		/// <summary>
		/// Puts the currently configured temp path into the environment for use as actual temp directory
		/// </summary>
		public static void RefreshTempPath(this PathEntryCollection collection)
		{
			if (string.IsNullOrWhiteSpace(collection.TempFilesFragment))
				return;
			var path = collection.AbsolutePathFor(collection.TempFilesFragment);
			TempFileManager.HelperSetTempPath(path);
		}

		private static string ResolveToolsPath(this PathEntryCollection collection, string subPath)
		{
			if (subPath.IsAbsolute() || subPath.StartsWith('%')) return subPath;

			var toolsPath = collection[PathEntryCollection.GLOBAL, "Tools"].Path;

			// Hack for backwards compatibility, prior to 1.11.5, .wch files were in .\Tools, we don't want that to turn into .Tools\Tools
			if (subPath == "Tools")
			{
				return toolsPath;
			}

			return Path.Combine(toolsPath, subPath);
		}
	}
}
