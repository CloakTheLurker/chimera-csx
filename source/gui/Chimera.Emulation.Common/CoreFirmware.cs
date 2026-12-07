#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

using Newtonsoft.Json;

namespace Chimera.Emulation.Common
{
	/// <summary>
	/// One file a core needs but cannot ship: a boot rom, a disk-system BIOS, a
	/// character set. The core package declares what it expects; the user supplies
	/// the file once and the frontend remembers where it is.
	///
	/// The declaration lives with the core and nowhere else. The frontend has no
	/// table of known firmware for consoles it has never heard of - it cannot have
	/// one, since it does not know what cores exist. All it does is ask for what a
	/// loaded package says it wants, check the file matches, and hand it over.
	/// </summary>
	public sealed class CoreFirmwareDecl
	{
		/// <summary>
		/// Identifies the file to both sides: the frontend keys the user's choice by
		/// it, and the core reads the file under this name.
		/// </summary>
		public string Id { get; set; } = "";

		/// <summary>What to call it in the firmware window. Falls back to <see cref="Id"/>.</summary>
		public string? Display { get; set; }

		/// <summary>The sentence under the row - what the file is, and what breaks without it.</summary>
		public string? Description { get; set; }

		/// <summary>Exact expected size in bytes, or 0 to accept any size.</summary>
		public int Size { get; set; }

		/// <summary>
		/// SHA1 of the dump the core was verified with (uppercase hex, no separators).
		/// A file that matches none of the known hashes is still usable - it is
		/// reported as unrecognised rather than rejected, because a good dump this
		/// list has never seen is more likely than a frontend that should refuse to run.
		/// </summary>
		public string? Sha1 { get; set; }

		/// <summary>
		/// OTHER dumps of the same file, beyond <see cref="Sha1"/>, that the core
		/// knows to be right. One ROM is often dumped several ways - a Game Boy
		/// Color boot ROM has a 256-byte gap in the middle that some dumpers fill
		/// and others leave out - and a person holding a good copy should not be
		/// told it is not one. An item is a hash, or a hash with the name the
		/// package gives that dump (<see cref="FirmwareDump"/>). A package written
		/// before this key existed still reads, and a frontend that predates it
		/// ignores a key it does not know, so a package may add it without cutting
		/// off older frontends.
		/// </summary>
		public List<FirmwareDump>? Sha1s { get; set; }

		/// <summary>
		/// True when this entry takes any file of its <see cref="Size"/> as the
		/// person's own (user-decided, 2026-12-04, issue 725). Its hashes are then
		/// the dumps the core knows to be good: found by hash, named, and used as
		/// the core's own. Anything else of the right size is a file of the
		/// person's own; a file of another size is refused. For a BIOS that exists
		/// in many versions and dumps, no list of hashes can be complete.
		/// </summary>
		public bool AcceptAny { get; set; }

		/// <summary>Every hash this declaration accepts, <see cref="Sha1"/> first, uppercase, no blanks or repeats.</summary>
		[JsonIgnore]
		public IReadOnlyList<string> KnownSha1s
		{
			get
			{
				List<string> hashes = new();
				void Add(string? hash)
				{
					var one = hash?.Trim().ToUpperInvariant();
					if (!string.IsNullOrEmpty(one) && !hashes.Contains(one)) hashes.Add(one);
				}
				Add(Sha1);
				foreach (var dump in Sha1s ?? [ ]) Add(dump?.Sha1);
				return hashes;
			}
		}

		/// <summary>
		/// The name the package gives one of its known dumps, or empty when this
		/// hash is not named: a labelled item of <see cref="Sha1s"/>, or
		/// <see cref="Sha1"/> with the entry's own <see cref="Label"/> when the
		/// entry says <see cref="AcceptAny"/>. The label of an entry without that
		/// key names the release the entry stands for, and is never a dump's name.
		/// </summary>
		public string KnownDumpName(string? sha1) => FirmwareRule.KnownDumpName(this, sha1);

		/// <summary>the file name this dump usually goes by - a hint, never a requirement</summary>
		public string? Name { get; set; }

		/// <summary>
		/// For an entry that pins no hash: pieces of a file name that mark this file,
		/// whatever else the name holds ("7i" for NDS_Bios7i.bin, "nand" for
		/// DSi_Nand_USA.bin). A file of the declared <see cref="Size"/> (any size when
		/// it is 0) whose name holds one of them, compared without case, answers the
		/// entry when it is the only such file; with several, nothing is guessed and
		/// the person chooses (issue 349).
		/// </summary>
		public List<string>? NameHints { get; set; }

		/// <summary>which release this is ("US v1.10", "6.61 official") - shown beside the name</summary>
		public string? Label { get; set; }

		/// <summary>
		/// False for a file the core can start without (an optional expansion rom, say).
		/// A required file that is missing fails the load with a message naming it.
		/// </summary>
		public bool Required { get; set; } = true;

		public string DisplayName => string.IsNullOrWhiteSpace(Display) ? Id : Display!;
	}

	/// <summary>
	/// One of the other dumps a firmware declaration knows, with the name the
	/// package gives it. In a package's <c>sha1s</c> it is written as the hash
	/// itself (how every package wrote them before names existed) or as
	/// <c>{"sha1": "...", "label": "..."}</c>; the label is a key of the
	/// package's language tables, as the entry's own label is.
	/// </summary>
	[JsonConverter(typeof(FirmwareDumpConverter))]
	public sealed class FirmwareDump
	{
		public string? Sha1 { get; set; }

		public string? Label { get; set; }
	}

	/// <summary>Reads a <c>sha1s</c> item that may be a hash or a named dump.</summary>
	public sealed class FirmwareDumpConverter : JsonConverter
	{
		public override bool CanConvert(Type objectType) => objectType == typeof(FirmwareDump);

		public override object ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
		{
			if (reader.TokenType == JsonToken.String) return new FirmwareDump { Sha1 = reader.Value as string };
			if (reader.TokenType == JsonToken.StartObject)
			{
				FirmwareDump dump = new();
				serializer.Populate(reader, dump);
				return dump;
			}
			throw new JsonSerializationException($"a dump of \"sha1s\" is a hash or {{\"sha1\", \"label\"}}, not {reader.TokenType}");
		}

		public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
		{
			if (value is not FirmwareDump dump)
			{
				writer.WriteNull();
				return;
			}
			if (string.IsNullOrEmpty(dump.Label))
			{
				writer.WriteValue(dump.Sha1);
				return;
			}
			writer.WriteStartObject();
			writer.WritePropertyName("sha1");
			writer.WriteValue(dump.Sha1);
			writer.WritePropertyName("label");
			writer.WriteValue(dump.Label);
			writer.WriteEndObject();
		}
	}

	/// <summary>What a file is to one declared firmware entry, by its hash and its size.</summary>
	public enum FirmwareTake
	{
		/// <summary>One of the dumps the entry names.</summary>
		Known,

		/// <summary>The entry pins no hash, so any file is the one.</summary>
		Unpinned,

		/// <summary>
		/// Another file, taken as the person's own and pinned by its hash: a game
		/// core's, or one of the size of an entry that says <c>acceptAny</c>.
		/// </summary>
		Own,

		/// <summary>Another file, for an entry that says <c>acceptAny</c>, that is not its size.</summary>
		WrongSize,

		/// <summary>Another file, for an entry that names exact files only.</summary>
		Refused,
	}

	/// <summary>
	/// The rules one declared firmware entry is judged by, in every place a person
	/// gives a file: New Project, a file remembered for the core, and the firmware
	/// window's Set File (issue 725).
	/// </summary>
	public static class FirmwareRule
	{
		/// <summary>The name the package gives one of its known dumps; empty when it names none there.</summary>
		public static string KnownDumpName(CoreFirmwareDecl decl, string? sha1)
		{
			if (string.IsNullOrEmpty(sha1) || decl is null) return "";
			if (decl.AcceptAny && string.Equals(decl.Sha1, sha1, StringComparison.OrdinalIgnoreCase)) return decl.Label ?? "";
			foreach (var dump in decl.Sha1s ?? [ ])
			{
				if (dump?.Sha1 is not { Length: > 0 } hash) continue;
				if (hash.Equals(sha1, StringComparison.OrdinalIgnoreCase)) return dump.Label ?? "";
			}
			return "";
		}

		/// <summary>
		/// What a file of this hash and size is to the entry. <paramref name="size"/>
		/// is the file's length, or -1 when it could not be measured.
		/// </summary>
		public static FirmwareTake Take(CoreFirmwareDecl decl, string? sha1, long size, bool gameCore)
		{
			if (decl is null || decl.KnownSha1s.Count is 0) return FirmwareTake.Unpinned;
			if (!string.IsNullOrEmpty(sha1) && decl.KnownSha1s.Any(h => h.Equals(sha1, StringComparison.OrdinalIgnoreCase)))
				return FirmwareTake.Known;
			// a game core's firmware is the game's own data: any file (2026-09-29)
			if (gameCore) return FirmwareTake.Own;
			if (!decl.AcceptAny) return FirmwareTake.Refused;
			return decl.Size <= 0 || size == decl.Size ? FirmwareTake.Own : FirmwareTake.WrongSize;
		}
	}

	/// <summary>
	/// Implemented by a core factory whose core expects firmware, so the frontend can
	/// ask what a package wants before it has loaded a rom - which is what the
	/// firmware window lists, and how it knows to gray itself out.
	/// </summary>
	public interface ICoreFirmwareUser
	{
		IReadOnlyList<CoreFirmwareDecl> Firmware { get; }

		/// <summary>
		/// The declarations the last load actually used, which is not the same as
		/// the ones it declares: a package may declare a hundred BIOS dumps and use
		/// exactly the one the project chose. Empty before anything has loaded.
		///
		/// It matters because the difference is visible. Judging a file against a
		/// declaration it was never meant to satisfy calls a perfectly good BIOS
		/// unrecognised ninety-nine times, and a movie that recorded every
		/// declaration would claim a machine that was never built.
		/// </summary>
		IReadOnlyList<CoreFirmwareDecl> FirmwareInUse { get; }
	}
}
