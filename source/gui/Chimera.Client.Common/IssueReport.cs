#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

using Chimera.Common;
using Chimera.Emulation.Common.Waterbox;

namespace Chimera.Client.Common
{
	/// <summary>
	/// What Help &gt; Report an Issue shows (issue #243): the address of the form a
	/// report is written on, the facts that form asks for first, and the files it
	/// asks to have attached. They are gathered here so that they are pasted and
	/// not typed from memory. Nothing is sent anywhere: the text goes to the
	/// clipboard, and the person files the report in their own browser.
	/// </summary>
	public static class IssueReport
	{
		/// <summary>The page that offers the report forms (bug, core request, feature).</summary>
		public static readonly string FormUrl = VersionInfo.HomePage + "/issues/new/choose";

		/// <summary>A file of the open project: its name and the kind of file it was given as.</summary>
		public sealed record ProjectFile(string Slot, string Name);

		/// <summary>A setting whose value is not the core's default.</summary>
		/// <param name="Key">the package's name for it, which the report uses to tell the renderer from the rest</param>
		public sealed record ChangedSetting(string Name, string Value, string Default, string Key = "");

		/// <summary>The name a package gives its renderer setting, the one New Project offers as the renderer.</summary>
		public const string RendererSettingName = "renderer";

		/// <summary>
		/// A slot of a project's save data (upstream issue 719): its id starts with "save", as cores name
		/// them ("savedata" as docs/save-data.md has it, "savedata2", "save", "savedgame", "savestate").
		/// A game's slots never do, so a report never takes a game.
		/// </summary>
		public static bool IsSaveSlot(string? slot)
			=> slot is not null && slot.StartsWith("save", StringComparison.Ordinal);

		/// <summary>What is known when the window opens. Everything may be missing.</summary>
		public sealed class Facts
		{
			/// <summary>This build, as <c>VersionInfo.GetBuildName</c> names it.</summary>
			public string Build { get; init; } = "";

			/// <summary>The running core, or null when none is.</summary>
			public string? CoreName { get; init; }

			/// <summary>Its version as the Core Manager lists it.</summary>
			public string? CoreVersion { get; init; }

			/// <summary>The operating system, in its own words.</summary>
			public string Os { get; init; } = "";

			/// <summary>What the graphics driver calls itself, or empty when no core drew on a graphics card.</summary>
			public string Gpu { get; init; } = "";

			/// <summary>The processor's name as it gives it, or empty when it will not say.</summary>
			public string Cpu { get; init; } = "";

			/// <summary>How many threads the processor runs at once, or 0 when not known.</summary>
			public int Threads { get; init; }

			/// <summary>The memory installed, in bytes, or 0 when not known.</summary>
			public ulong MemoryBytes { get; init; }

			/// <summary>The open project's files, or null when no project is open.</summary>
			public IReadOnlyList<ProjectFile>? Files { get; init; }

			/// <summary>The running core's settings that are not at their default, or null when no core runs.</summary>
			public IReadOnlyList<ChangedSetting>? Settings { get; init; }

			/// <summary>The system the core runs, as the package names it and with its id when they differ, or empty.</summary>
			public string System { get; init; } = "";

			/// <summary>The setting the package names "renderer", at its default or not; null when it declares none.</summary>
			public ChangedSetting? Renderer { get; init; }
		}

		/// <summary>
		/// The first six fields of the bug report form, filled in. The labels are the
		/// form's own (.github/ISSUE_TEMPLATE/bug_report.md), so the text is pasted
		/// over those lines. What Chimera cannot know is left as a note in the form's
		/// own style, which the finished report does not show. A blank line parts the
		/// fields, as in the form: without it GitHub reads a field that follows a list
		/// as part of the list's last item (issue #304).
		/// </summary>
		public static string Text(Facts facts)
		{
			List<string> fields = new();
			fields.AddRange(VersionReport.Text(facts.Build, facts.CoreName, facts.CoreVersion).Split('\n'));
			if (string.IsNullOrWhiteSpace(facts.CoreName)) fields.Add("**Core and version:** <!-- no core was running -->");
			// which system, for a core that runs several (issue 698)
			fields.Add("**System:** " + (string.IsNullOrWhiteSpace(facts.CoreName)
				? "<!-- no core was running -->"
				: string.IsNullOrWhiteSpace(facts.System) ? "<!-- the core did not say -->" : facts.System));

			var os = string.IsNullOrWhiteSpace(facts.Os) ? "<!-- type your operating system here -->" : facts.Os.Trim();
			var gpu = string.IsNullOrWhiteSpace(facts.Gpu)
				? "<!-- type your graphics card here -->"
				: "graphics driver " + facts.Gpu.Trim();
			fields.Add($"**OS and GPU:** {os}, {gpu}");

			// what slowness is first measured against (issue 277)
			var cpu = string.IsNullOrWhiteSpace(facts.Cpu) ? "<!-- type your processor here -->" : facts.Cpu.Trim();
			if (facts.Threads > 0) cpu += $" ({facts.Threads} threads)";
			var memory = facts.MemoryBytes is 0
				? "<!-- type how much memory your computer has here -->"
				: (facts.MemoryBytes / (double)(1UL << 30)).ToString("0.0", CultureInfo.InvariantCulture) + " GB of memory";
			fields.Add($"**CPU and memory:** {cpu}, {memory}");

			StringBuilder game = new("**Game:**");
			if (facts.Files is null) game.Append(" <!-- no project was open -->");
			else if (facts.Files.Count is 0) game.Append(" the project has no files of its own");
			// one file is the game, on the line itself; its slot is said when it is not the game's
			else if (facts.Files.Count is 1) game.Append(' ').Append(Named(facts.Files[0], alone: true));
			else foreach (var file in facts.Files) game.Append("\n- ").Append(Named(file, alone: false));
			fields.Add(game.ToString());

			StringBuilder settings = new("**Renderer and non-default settings:**");
			if (facts.Settings is null) settings.Append(" <!-- no core was running -->");
			else
			{
				// the renderer always has a line, at its default too (issue 698); the rest when changed
				settings.Append("\n- Renderer: ").Append(RendererText(facts.Renderer));
				var changed = facts.Settings.Where(static s => s.Key != RendererSettingName).ToList();
				if (changed.Count is 0) settings.Append("\n- every other setting is at its default");
				else foreach (var setting in changed)
				{
					settings.Append("\n- ").Append(setting.Name).Append(": ").Append(setting.Value)
						.Append(" (default: ").Append(setting.Default).Append(')');
				}
			}
			fields.Add(settings.ToString());

			return string.Join("\n\n", fields.Where(f => f.Length > 0));
		}

		/// <summary>A file as the Game field lists it: its slot, and its name.</summary>
		private static string Named(ProjectFile file, bool alone)
			=> alone && string.Equals(file.Slot, "game", StringComparison.OrdinalIgnoreCase) ? file.Name : $"{file.Slot}: {file.Name}";

		/// <summary>The system as a report names it: the package's name and its id, when they differ.</summary>
		public static string SystemText(string? name, string? id)
		{
			name = name?.Trim() ?? "";
			id = id?.Trim() ?? "";
			if (name.Length is 0) return id;
			return id.Length is 0 || string.Equals(id, name, StringComparison.Ordinal) ? name : $"{name} ({id})";
		}

		/// <summary>A renderer's line: its value and its default, or that the core declares none.</summary>
		public static string RendererText(ChangedSetting? renderer)
			=> renderer is null
				? "none (the core has no renderer setting)"
				: string.Equals(renderer.Value, renderer.Default, StringComparison.Ordinal)
					? $"{renderer.Value} (the default)"
					: $"{renderer.Value} (default: {renderer.Default})";

		/// <summary>
		/// The settings whose value differs from what the core declares as the
		/// default, in the order the core declares them and under the names its
		/// settings page shows.
		/// </summary>
		public static IReadOnlyList<ChangedSetting> ChangedSettings(WaterboxSettingsBase? settings)
		{
			List<ChangedSetting> changed = new();
			if (settings?.Declarations is not { } declarations) return changed;
			foreach (var declaration in declarations)
			{
				if (string.IsNullOrWhiteSpace(declaration.Name)) continue;
				if (settings.Values is null || !settings.Values.TryGetValue(declaration.Key, out var raw)) continue;
				var value = Shown(declaration.Edited(declaration.Coerce(raw)));
				var standard = Shown(declaration.Edited(declaration.DefaultValue));
				if (string.Equals(value, standard, StringComparison.Ordinal)) continue;
				changed.Add(new(declaration.DisplayName ?? declaration.Key, value, standard, declaration.Name!));
			}
			return changed;
		}

		/// <summary>
		/// One setting by the package's own name, whether or not it is at its
		/// default, under the name its settings page shows; null when the core
		/// declares none of that name (issue 698).
		/// </summary>
		public static ChangedSetting? NamedSetting(WaterboxSettingsBase? settings, string name)
		{
			if (settings?.Declarations is not { } declarations) return null;
			foreach (var declaration in declarations)
			{
				if (!string.Equals(declaration.Name, name, StringComparison.Ordinal)) continue;
				var standard = Shown(declaration.Edited(declaration.DefaultValue));
				var value = settings.Values is not null && settings.Values.TryGetValue(declaration.Key, out var raw)
					? Shown(declaration.Edited(declaration.Coerce(raw)))
					: standard;
				return new(declaration.DisplayName ?? declaration.Key, value, standard, declaration.Name!);
			}
			return null;
		}

		/// <summary>A value as a settings file writes it: no thousands separators, a dot for decimals.</summary>
		private static string Shown(object? value) => value switch
		{
			null => "",
			bool b => b ? "true" : "false",
			string s => s.Length is 0 ? "(empty)" : s,
			DateTime date => date.ToString(WaterboxConfig.SettingDecl.DateTimeFormat, CultureInfo.InvariantCulture),
			IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
			_ => value.ToString() ?? "",
		};

		/// <summary>
		/// The files the report form asks for that exist on this computer: the
		/// saved project, the newest crash note with the memory dump beside it,
		/// and the sandbox's log. A file that is not there is left out.
		/// </summary>
		/// <param name="projectPath">the open project's file, or null when it was never saved</param>
		/// <param name="crashFolder">the data directory's Crashes folder</param>
		/// <param name="logFolders">where the sandbox's log (minibox-diag.log) may be</param>
		/// <param name="otherFiles">files to list when they exist, such as the core's log while it is being written</param>
		public static IReadOnlyList<string> FilesToAttach(string? projectPath, string crashFolder, IEnumerable<string> logFolders, IEnumerable<string?>? otherFiles = null, DateTime? reportedSince = null)
		{
			List<string> files = new();
			try
			{
				if (!string.IsNullOrWhiteSpace(projectPath) && File.Exists(projectPath)) files.Add(projectPath!);
				if (PickCrashNote(crashFolder, projectPath, reportedSince) is { } note)
				{
					files.Add(note.Path);
					if (note.DumpPath is { } dump) files.Add(dump);
				}
				foreach (var folder in logFolders)
				{
					if (string.IsNullOrWhiteSpace(folder)) continue;
					var log = Path.Combine(folder, "minibox-diag.log");
					if (!File.Exists(log) || files.Contains(log)) continue;
					files.Add(log);
					break;
				}
				foreach (var other in otherFiles ?? [ ])
				{
					if (!string.IsNullOrWhiteSpace(other) && File.Exists(other) && !files.Contains(other!)) files.Add(other!);
				}
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
			{
				// a folder that cannot be read has nothing to offer; the list is a help, not a requirement
			}
			return files;
		}

		/// <summary>
		/// The newest crash note worth attaching: one written after a report was last
		/// saved, and, while a project is open, one from that project (upstream 659).
		/// A note that was already sent, or belongs to a project the person is not
		/// working on now, was being re-sent with every report; none is listed when
		/// nothing fits, rather than the newest thing that happens to be there.
		/// </summary>
		internal static CrashCapture.Note? PickCrashNote(string folder, string? projectPath, DateTime? reportedSince)
		{
			// newest first, by the time its file name begins with
			foreach (var note in CrashCapture.NotesIn(folder))
			{
				var time = note.Time ?? LastWrite(note.Path);
				if (reportedSince is { } since && time is { } written && written <= since) continue;
				
				if (!string.IsNullOrWhiteSpace(projectPath) && !NoteIsOfProject(note, projectPath!)) continue;
				return note;
			}
			return null;
		}

		private static DateTime? LastWrite(string path)
		{
			try
			{
				return File.GetLastWriteTime(path);
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException)
			{
				return null;
			}
		}

		/// <summary>Whether a note's session names this project; a note with none never matches one.</summary>
		private static bool NoteIsOfProject(CrashCapture.Note note, string projectPath)
		{
			var recorded = note.Session.Replace("\r\n", "\n").Split('\n')
				.FirstOrDefault(static line => line.StartsWith("project=", StringComparison.Ordinal));
			if (recorded is null) return false;
			var path = recorded["project=".Length..].Trim();
			if (path.Length is 0) return false;
			try
			{
				return string.Equals(
					Path.GetFullPath(path), Path.GetFullPath(projectPath),
					OSTailoredCode.IsUnixHost ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
			}
			catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
			{
				return false;
			}
		}

		/// <summary>The largest file GitHub takes as an attachment to an issue.</summary>
		public const long AttachmentLimit = 25L * 1024 * 1024;

		/// <summary>The name the report's text has inside the zip.</summary>
		public const string ReportEntry = "report.md";

		/// <summary>The name the picture of the game has inside the zip.</summary>
		public const string PictureEntry = "game.png";

		/// <summary>What <see cref="WriteZip"/> wrote: the zip's size, and the files it could not read.</summary>
		public sealed record ZipResult(long Bytes, IReadOnlyList<string> NotRead);

		/// <summary>
		/// Writes one zip to attach to a report: the report's text, the picture of
		/// the game when there is one, and the files given, each under its own
		/// name. A file that cannot be read is left out and named in the result;
		/// the others are still written. Nothing is sent anywhere.
		/// </summary>
		/// <exception cref="IOException">the zip itself could not be written; no partial file is left</exception>
		public static ZipResult WriteZip(string zipPath, string reportText, byte[]? gamePicturePng, IEnumerable<string> files)
		{
			List<string> notRead = new();
			try
			{
				using (var stream = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None))
				using (ZipArchive zip = new(stream, ZipArchiveMode.Create))
				{
					using (var text = new StreamWriter(zip.CreateEntry(ReportEntry, CompressionLevel.Optimal).Open(), new UTF8Encoding(false)))
					{
						text.Write(reportText.Replace("\r\n", "\n"));
						text.Write('\n');
					}
					if (gamePicturePng is { Length: > 0 })
					{
						using var picture = zip.CreateEntry(PictureEntry, CompressionLevel.NoCompression).Open();
						picture.Write(gamePicturePng, 0, gamePicturePng.Length);
					}
					HashSet<string> taken = new(StringComparer.OrdinalIgnoreCase) { ReportEntry, PictureEntry };
					foreach (var file in files)
					{
						byte[] bytes;
						try
						{
							// a log may still be open for writing by this very program
							using var source = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
							using MemoryStream copy = new();
							source.CopyTo(copy);
							bytes = copy.ToArray();
						}
						catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
						{
							notRead.Add(file);
							continue;
						}
						var name = Path.GetFileName(file);
						for (var n = 2; !taken.Add(name); n++) name = $"{Path.GetFileNameWithoutExtension(file)} ({n}){Path.GetExtension(file)}";
						using var entry = zip.CreateEntry(name, CompressionLevel.Optimal).Open();
						entry.Write(bytes, 0, bytes.Length);
					}
				}
				return new(new FileInfo(zipPath).Length, notRead);
			}
			catch (Exception e) when (e is UnauthorizedAccessException or ArgumentException or NotSupportedException)
			{
				TryDelete(zipPath);
				throw new IOException(e.Message, e);
			}
			catch (IOException)
			{
				TryDelete(zipPath);
				throw;
			}
		}

		private static void TryDelete(string path)
		{
			try
			{
				if (File.Exists(path)) File.Delete(path);
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
			{
				// nothing more can be done about a file that cannot be written or removed
			}
		}
	}
}
