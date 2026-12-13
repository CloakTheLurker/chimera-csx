#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Chimera.Emulation.Common.Waterbox;

namespace Chimera.TestPackages
{
	/// <summary>
	/// The contract between Chimera and the core packages it is given, checked against real packages:
	/// a folder of `.chimeraCore` files, no game, no firmware, no emulation.
	///
	///   test-packages [&lt;folder&gt;]    the folder, else CHIMERA_CORES_DIR, else build/Cores of this checkout
	///   test-packages --self          the rules alone, on declarations made up here
	///
	/// Prints PASS or FAIL for each check and what failed; exits 1 when one failed, and 77 (a skip, to a
	/// test runner) when the folder holds no package: a check that passes with nothing to check is worse
	/// than none. A core's own CI runs this on its package (docs/new-core.md).
	/// </summary>
	public static class Program
	{
		private static readonly (string Label, Func<IReadOnlyList<string>, List<string>> Run)[] Checks =
		[
			("every package is readable", PackageContract.Readable),
			("every package is built for a guest ABI this Chimera runs", PackageContract.Abi),
			("every package becomes a factory", PackageContract.Factory),
			("keybinds only name controls the controller has", PackageContract.KeybindsControls),
			("keybinds name gamepad inputs Chimera sends", PackageContract.KeybindsGamepad),
			("a picture of the controller is a PNG the package licenses", PackageContract.Picture),
			("keybinds name a joystick's first hat", PackageContract.FirstHat),
			("keybinds name keys and mouse inputs Chimera sends", PackageContract.KeysMouse),
			("every package stamps a version", PackageContract.VersionStamp),
			("every package's firmware dumps are legible", PackageContract.FirmwareLegible),
			("a setting has one declaration on every machine", PackageContract.SettingsDeclared),
			("every sound rate a package states is a real one", PackageContract.SoundRates),
			("every option label names a value of its setting", PackageContract.OptionLabels),
			("every setting type is one Chimera knows", PackageContract.SettingTypes),
			("a core that declares letters declares them all", PackageContract.MnemonicsDeclareAll),
			("every declared letter can be written", PackageContract.MnemonicsLettersWritable),
			("no declaration names a control that is not there", PackageContract.MnemonicsNoStray),
			("axis headers are declared and short", PackageContract.AxisHeaders),
			("no two controls of one player share a mnemonic", PackageContract.MnemonicsUnique),
			("a declared header is usable and heads one column", PackageContract.HeadersUsable),
		];

		public static int Main(string[] args)
		{
			if (args.Contains("--self")) return Self();
			var dir = Folder(args);
			var files = PackageContract.FilesIn(dir);
			if (files.Count is 0)
			{
				Console.WriteLine($"no core packages in {dir} (see tools/fetch-cores.sh)");
				return 77;
			}
			var failed = 0;
			foreach (var (label, run) in Checks)
			{
				List<string> wrong;
				try
				{
					wrong = run(files);
				}
				catch (Exception ex)
				{
					wrong = [ex.Message];
				}
				if (wrong.Count is 0)
				{
					Console.WriteLine($"PASS  {label}");
				}
				else
				{
					failed++;
					Console.WriteLine($"FAIL  {label} ({wrong.Count})");
					foreach (var line in wrong.Take(40)) Console.WriteLine($"        {line}");
				}
			}
			return failed is 0 ? 0 : 1;
		}

		/// <summary>Where to look: the argument, else CHIMERA_CORES_DIR, else build/Cores of the checkout this assembly was built in.</summary>
		private static string Folder(string[] args)
		{
			var given = args.FirstOrDefault(static a => !a.StartsWith("--", StringComparison.Ordinal));
			if (!string.IsNullOrWhiteSpace(given)) return given;
			var env = Environment.GetEnvironmentVariable("CHIMERA_CORES_DIR");
			if (!string.IsNullOrWhiteSpace(env)) return env;
			var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
			while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "official-cores.json")))
			{
				dir = dir.Parent;
			}
			return dir is null ? "build/Cores" : Path.Combine(dir.FullName, "build", "Cores");
		}

		/// <summary>The rules alone, on declarations made up here: each is found wrong exactly where the test suite pins it.</summary>
		private static int Self()
		{
			var failed = 0;
			void Expect(string label, bool ok)
			{
				Console.WriteLine(ok ? $"PASS  self: {label}" : $"FAIL  self: {label}");
				if (!ok) failed++;
			}

			var firmwareGood = PackageContract.FirmwareProblems("""
				{"firmware": [{"id": "bios", "size": 16, "sha1": "1293D68BF9643BC4F36954C1E80E38F39864528D",
				  "label": "Rev 1", "acceptAny": true, "sha1s": ["DF5A0D2D49DE38FBD31CC2AAB8E62C8550E655C0",
				  {"sha1": "CE31CFD83A86A850B5B110A3AC05B634F186C1F1", "label": "Rev 2"}]},
				  {"id": "plain", "sha1": "not a hash at all, as older packages may have"}, {"id": "hinted", "size": 8, "nameHints": ["7i"]}]}
				""");
			Expect("a firmware entry that takes any file with its size and named dumps passes", firmwareGood.Count is 0);
			var firmwareBad = PackageContract.FirmwareProblems("""
				{"firmware": [{"id": "a", "acceptAny": "yes", "sha1": "1293D68BF9643BC4F36954C1E80E38F39864528D"},
				  {"id": "b", "acceptAny": true}, {"id": "c", "size": 4, "sha1": "1293D68BF9643BC4F36954C1E80E38F39864528D",
				  "sha1s": [{"sha1": "DF5A0D2D49DE38FBD31CC2AAB8E62C8550E655C0"}, 7, "1293d68bf9643bc4f36954c1e80e38f39864528d", "12AB"]},
				  {"id": "d", "sha1s": {"sha1": "DF5A0D2D49DE38FBD31CC2AAB8E62C8550E655C0"}}]}
				""");
			Expect("a firmware declaration that breaks the rules is found (8 problems)", firmwareBad.Count is 8);

			var rates = WaterboxConfig.FromJson("""
				{
				  "coreName": "rates", "systemId": "SYS",
				  "video": { "width": 320, "height": 240 },
				  "audio": { "samplesPerFrame": 2048, "rate": 48000 },
				  "input": { "buttons": [] },
				  "machines": [
				    { "id": "A", "when": [ "a" ], "audioRate": 64000 },
				    { "id": "B", "when": [ "b" ], "audioRate": 6400 },
				    { "id": "C", "when": [ "c" ] }
				  ]
				}
				""");
			Expect("a sound rate no chip has is found", rates is not null && PackageContract.SoundRatesOutOfRange(rates).SequenceEqual(["machine B: audioRate is 6400"]));

			var labels = WaterboxConfig.FromJson("""
				{ "settings": [
				    { "name": "bios", "type": "enum", "options": [ "a-rom", "b-rom" ], "default": "a-rom",
				      "optionLabels": { "a-rom": "USA", "c-rom": "Japan" } } ] }
				""")!;
			Expect("a label of no value is found", PackageContract.LabelsOfNoValue(labels).SequenceEqual(["'bios' labels 'c-rom', which is not one of its values"]));

			var types = WaterboxConfig.FromJson("""
				{ "settings": [
				    { "name": "seed", "type": "unit", "default": 1 },
				    { "name": "clock", "type": "datetime", "default": 946684800 },
				    { "name": "wide", "type": "ULong", "default": 1 },
				    { "name": "guessed", "default": 3 } ] }
				""")!;
			Expect("a setting type Chimera does not know is found", PackageContract.UnknownSettingTypes(types).SequenceEqual(["'seed' is of type 'unit', which Chimera does not know"]));

			const string head = """
				{ "machineSetting": "machine",
				  "machines": [ { "id": "HOME", "when": [ "home" ] }, { "id": "ARCADE", "when": [ "arcade" ] } ],
				  "settings": [
				    { "name": "machine", "type": "enum", "options": [ "home", "arcade" ], "default": "home" },
				""";
			var shownOnly = WaterboxConfig.FromJson(head + """
				    { "name": "bios", "type": "enum", "options": [ "home-rom" ], "default": "home-rom",
				      "exposedWhen": { "setting": "machine", "is": "home" } },
				    { "name": "bios", "type": "enum", "options": [ "arcade-rom" ], "default": "arcade-rom",
				      "exposedWhen": { "setting": "machine", "is": "arcade" } } ] }
				""")!;
			Expect("two declarations of one setting told apart only by what is shown are found", PackageContract.SettingsDeclaredTwice(shownOnly).Count() is 2);

			return failed is 0 ? 0 : 1;
		}
	}
}
