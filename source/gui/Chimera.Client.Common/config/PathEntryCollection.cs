using System.Collections.Generic;
using System.IO;
using System.Linq;

using Chimera.Common.CollectionExtensions;
using Chimera.Common.PathExtensions;
using Chimera.Emulation.Common;

using Newtonsoft.Json;

namespace Chimera.Client.Common
{
	public class PathEntryCollection
	{
		public static readonly string GLOBAL = string.Join("_", "Global", NullEmulator.NullSystemId);

		private static PathEntry BaseEntryFor(string sysID, string path)
			=> new(sysID, "Base", path);

		private static PathEntry ROMEntryFor(string sysID, string path = ".")
			=> new(sysID, "ROM", path);

		public static string GetDisplayNameFor(string sysID)
			=> sysID == GLOBAL ? "Global" : sysID; // no per-system display-name table in Chimera

		public static bool InGroup(string sysID, string group)
			=> sysID == group || group.Split('_').Contains(sysID);

		/// <summary>
		/// The folder a core's own files go in, inside Output: its name in lower
		/// case, spaces as dashes, the characters a file name cannot hold removed
		/// ("Genesis Plus GX" is genesis-plus-gx; upstream 655). Empty when the name
		/// gives nothing, and Output itself is used then.
		/// </summary>
		public static string CoreIdFor(string coreName)
		{
			var id = (coreName ?? "").Trim().ToLowerInvariant().Replace(' ', '-');
			id = id.RemoveInvalidFileSystemChars().Trim('-', '.');
			return id is "" or "." or ".." ? "" : id;
		}

		/// <summary>The same, for the core running now; "" with none.</summary>
		public static string CoreIdFor(IEmulator emulator)
			=> emulator is null or NullEmulator ? "" : CoreIdFor(emulator.Attributes().CoreName);

		public List<PathEntry> Paths { get; }

		[JsonConstructor]
		public PathEntryCollection(List<PathEntry> paths)
		{
			Paths = paths;
		}

		public PathEntryCollection() : this(Defaults.Value.Select(static p => new PathEntry(p.System, p.Type, p.Path)).ToList()) {}

		public bool UseRecentForRoms { get; set; }
		public string LastRomPath { get; set; } = ".";

		/// <summary>
		/// An entry by type. There are no per-system paths any more (upstream 655):
		/// the paths are the GLOBAL ones, whatever system is named here, and a
		/// config file's old per-system rows are left as they are and never read.
		/// </summary>
		public PathEntry this[string system, string type]
			=> Paths.Find(p => p.System == GLOBAL && p.Type == type);

		public void ResolveWithDefaults()
		{
			// Add missing GLOBAL entries, each a copy: a config that edits its paths
			// must not edit the defaults the next config is made from
			foreach (var defaultPath in Defaults.Value)
			{
				if (!Paths.Exists(p => p.System == defaultPath.System && p.Type == defaultPath.Type))
				{
					Paths.Add(new PathEntry(defaultPath.System, defaultPath.Type, defaultPath.Path));
				}
			}

			// Remove GLOBAL-scope entries that no longer exist in defaults.
			Paths.RemoveAll(pathEntry =>
				pathEntry.System == GLOBAL
				&& !Defaults.Value.Any(p => p.System == pathEntry.System && p.Type == pathEntry.Type));
		}

		[JsonIgnore]
		internal string TempFilesFragment => this[GLOBAL, "Temp Files"].Path;

		public static readonly Lazy<IReadOnlyList<PathEntry>> Defaults = new(() => new[]
		{
			new[] {
				BaseEntryFor(GLOBAL, "."),
				ROMEntryFor(GLOBAL),
				new(GLOBAL, "Output", Path.Combine(".", "output")),
				new(GLOBAL, "Firmware", Path.Combine(".", "Firmware")),
				new(GLOBAL, "Movies", Path.Combine(".", "Movies")),
				new(GLOBAL, "Movie backups", Path.Combine(".", "Movies", "backup")),
				new(GLOBAL, "A/V Dumps", "."),
				new(GLOBAL, "Tools", Path.Combine(".", "Tools")),
				new(GLOBAL, "Lua", Path.Combine(".", "Lua")),
				new(GLOBAL, "Themes", Path.Combine(".", "Themes")),
				new(GLOBAL, "Watch (.wch)", Path.Combine(".", ".")),
				new(GLOBAL, "Debug Logs", Path.Combine(".", "")),
				// where Report an Issue's Save as Zip opens (issue 340, user-decided 2026-10-21)
				new(GLOBAL, "Bug reports", Path.Combine(".", "Reports")),
				new(GLOBAL, "Macros", Path.Combine(".", "Movies", "Macros")),
				new(GLOBAL, "Temp Files", ""),
			},
		}.SelectMany(a => a).ToArray());
	}
}
