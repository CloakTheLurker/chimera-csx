#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using Chimera.Client.Common;
using Chimera.TestPackages;
using Chimera.Emulation.Common.Waterbox;

using Newtonsoft.Json.Linq;

namespace Chimera.Tests.Client.Common.CorePackages
{
	/// <summary>
	/// The frontend against real, published core packages.
	///
	/// Chimera used to build every core it shipped, so a change that broke the
	/// generic waterbox adapter could not get past its own build. Now the cores are
	/// published separately (docs/core-manager.md) and nothing in Chimera's CI
	/// compiles one - which would leave a frontend change free to break every core
	/// at once, unseen until somebody downloaded it.
	///
	/// So CI fills build/Cores with what each core last published
	/// (<c>tools/fetch-cores.sh</c>) and these run against it. They need no rom, no
	/// firmware and no emulation: what they check is the CONTRACT - that a package
	/// this frontend will be asked to open can be read, understood, and turned into
	/// a working factory. Whether the emulation is still right is each core
	/// repository's own gate, which runs against Chimera's main.
	/// </summary>
	[TestClass]
	public class InstalledCorePackagesTests
	{
		private static IReadOnlyList<string> Packages()
		{
			var files = InstalledPackages.Files;
			if (files.Count is 0)
			{
				Assert.Inconclusive($"no core packages in {InstalledPackages.Directory} (see tools/fetch-cores.sh)");
			}
			return files;
		}

		[TestMethod]
		public void EveryPackageIsReadable()
		{
			var wrong = PackageContract.Readable(Packages());
			Assert.AreEqual(0, wrong.Count, string.Join("; ", wrong));
		}

		[TestMethod]
		public void EveryPackageIsBuiltForAnAbiThisFrontendRuns()
		{
			var wrong = PackageContract.Abi(Packages());
			Assert.AreEqual(0, wrong.Count, string.Join("; ", wrong));
		}

		/// <summary>
		/// The declaration turned into the thing that runs it. The factory's
		/// constructor is where a package's machines, settings and controller are
		/// validated against each other, so this is the real test of whether the
		/// frontend still understands what the cores are saying.
		/// </summary>
		[TestMethod]
		public void EveryPackageBecomesAFactory()
		{
			var wrong = PackageContract.Factory(Packages());
			Assert.AreEqual(0, wrong.Count, string.Join("; ", wrong));
		}

		/// <summary>
		/// A package declares the bindings its controller ships with, and the
		/// frontend has none of its own. A binding for a control the controller does
		/// not declare is a binding nothing can ever use. Judged on each core's
		/// newest package: an older version kept for old projects is what it was.
		/// </summary>
		[TestMethod]
		public void KeybindsOnlyNameControlsTheControllerHas()
		{
			var wrong = PackageContract.KeybindsControls(Packages());
			Assert.AreEqual(0, wrong.Count, string.Join("; ", wrong));
		}

		/// <summary>
		/// The names a game controller's inputs arrive by (SDL2Gamepad: the buttons, and the axes of GetAxes, which
		/// SDL2InputAdapter sends as "X1 LeftThumbX Axis"). A joystick that is not a game controller ("J1 ...") has
		/// the ones in <see cref="JoystickButton"/> and <see cref="JoystickAxis"/>.
		/// </summary>

		private static readonly HashSet<string> ControllerAxes = new(StringComparer.Ordinal)
		{
			"LeftThumbX", "LeftThumbY", "RightThumbX", "RightThumbY", "LeftTrigger", "RightTrigger", "TouchpadX", "TouchpadY",
		};

		private static readonly Regex JoystickButton = new(@"^([XYZWVSQPN][+-]|Axis\d+[+-]|B\d+|POV\d+[UDLR])$");

		private static readonly Regex JoystickAxis = new(@"^([XYZWVSQPN]|Axis\d+) Axis$");

		/// <summary>
		/// A default binding to a gamepad names an input Chimera sends. The ares package bound its sticks to
		/// "X1 LStickX", which nothing sends ("X1 LeftThumbX Axis" is the stick), so a Nintendo 64's stick did nothing
		/// until bound by hand (chimera#314); RPCS3's did the same, and three cores bound L3 and R3 to "LeftStick" and
		/// "RightStick" (the stick buttons are LeftThumb and RightThumb). The key-name checks looked only at the keyboard.
		/// </summary>
		[TestMethod]
		public void KeybindsNameGamepadInputsChimeraSends()
		{
			var wrong = PackageContract.KeybindsGamepad(Packages());
			Assert.AreEqual(0, wrong.Count, "gamepad inputs Chimera does not send: " + string.Join("; ", wrong));
		}

		/// <summary>
		/// A package that ships a picture of its controller (issue 338) ships it: the picture an
		/// input declaration names is a PNG inside the package, and the package's licence list names
		/// it, so where it came from and on what terms travels with it.
		/// </summary>
		[TestMethod]
		public void APictureOfTheControllerIsAPngThePackageLicenses()
		{
			var wrong = PackageContract.Picture(Packages());
			Assert.AreEqual(0, wrong.Count, string.Join("; ", wrong));
		}

		/// <summary>
		/// A default binding to a joystick's hat names its first hat. Chimera numbers a joystick's hats from 0
		/// (SDL2Gamepad: "POV0U"), so "POV1U" is a second hat, which a stick with one does not have. 33 cores bound
		/// their directions to POV1 and none to POV0, so a joystick that is not a game controller moved nothing
		/// until bound by hand (found with chimera#336). A package that binds a later hat binds the first too.
		/// </summary>
		[TestMethod]
		public void KeybindsNameAJoysticksFirstHat()
		{
			var wrong = PackageContract.FirstHat(Packages());
			Assert.AreEqual(0, wrong.Count, "joystick hats past the first, with the first unbound: " + string.Join("; ", wrong));
		}

		/// <summary>
		/// The names the keyboard and the mouse arrive by: each key as Input hands it to the bindings
		/// (<see cref="DistinctKeyNameOverrides.GetName"/>), Shift, Ctrl and Alt for either key of each (the
		/// default, Config.MergeLAndRModifierKeys), and the mouse's buttons.
		/// </summary>
		
		/// <summary>The mouse's axes: its place in the window and its movement.</summary>
		private static readonly HashSet<string> MouseAxes = new(StringComparer.Ordinal) { "WMouse X", "WMouse Y", "RMouse X", "RMouse Y" };

		/// <summary>On a default setup a left or right modifier key arrives under the merged name only.</summary>
		private static readonly Dictionary<string, string> MergedModifiers = new(StringComparer.Ordinal)
		{
			["LeftShift"] = "Shift", ["RightShift"] = "Shift", ["LeftCtrl"] = "Ctrl", ["RightCtrl"] = "Ctrl", ["LeftAlt"] = "Alt", ["RightAlt"] = "Alt",
		};

		/// <summary>
		/// A default binding to a key or the mouse names one Chimera sends, and an axis is bound to an axis. Sixteen
		/// cores once shipped keys by names nothing sends ("D1", "Return", "Multiply"), found by a script in four core
		/// repositories; this holds every package to it (chimera#317). A panel that binds LeftShift must bind Shift
		/// too, as a default setup sends only Shift.
		/// </summary>
		[TestMethod]
		public void KeybindsNameKeysAndMouseInputsChimeraSends()
		{
			var wrong = PackageContract.KeysMouse(Packages());
			Assert.AreEqual(0, wrong.Count, "keys and mouse inputs Chimera does not send: " + string.Join("; ", wrong));
		}

		/// <summary>
		/// What the manager will call each package in the store, checked against what
		/// the package says it is. A published package with no version cannot be
		/// filed, cited by a movie, or told apart from the next one.
		/// </summary>
		[TestMethod]
		public void EveryPackageStampsAVersion()
		{
			var wrong = PackageContract.VersionStamp(Packages());
			Assert.AreEqual(0, wrong.Count, string.Join("; ", wrong));
		}

		/// <summary>
		/// A firmware entry may take any file of its size and name its known dumps
		/// (user-decided 2026-12-04, issue 725). What such an entry declares has to
		/// be legible: an item of "sha1s" is a hash or {"sha1", "label"}; every hash
		/// it names is 40 hex digits and named once; an entry that says "acceptAny"
		/// says true or false, and declares its size and at least one known dump,
		/// since a file of another size is refused and the known ones are how its
		/// files are found.
		/// </summary>
		[TestMethod]
		public void EveryPackagesFirmwareDumpsAreLegible()
		{
			var wrong = PackageContract.FirmwareLegible(Packages());
			Assert.AreEqual(0, wrong.Count, string.Join("; ", wrong));
		}

		[TestMethod]
		public void AFirmwareDeclarationThatBreaksTheRulesIsFound()
		{
			Assert.AreEqual(0, PackageContract.FirmwareProblems("""
				{"firmware": [{"id": "bios", "size": 16, "sha1": "1293D68BF9643BC4F36954C1E80E38F39864528D",
				  "label": "Rev 1", "acceptAny": true, "sha1s": ["DF5A0D2D49DE38FBD31CC2AAB8E62C8550E655C0",
				  {"sha1": "CE31CFD83A86A850B5B110A3AC05B634F186C1F1", "label": "Rev 2"}]},
				  {"id": "plain", "sha1": "not a hash at all, as older packages may have"}, {"id": "hinted", "size": 8, "nameHints": ["7i"]}]}
				""").Count,
				"an entry that takes any file with its size and named dumps passes, and entries without the keys are read as before");

			CollectionAssert.AreEqual(new[]
			{
				"'a': acceptAny is neither true nor false",
				"'b' takes any file but declares no size",
				"'b' takes any file but names no known dump",
				"'c': sha1s[0] is neither a hash nor {\"sha1\", \"label\"}",
				"'c': sha1s[1] is neither a hash nor {\"sha1\", \"label\"}",
				"'c' names 1293d68bf9643bc4f36954c1e80e38f39864528d twice",
				"'c': '12AB' is not a SHA-1 (40 hex digits)",
				"'d': sha1s is not a list",
			}, PackageContract.FirmwareProblems("""
				{"firmware": [{"id": "a", "acceptAny": "yes", "sha1": "1293D68BF9643BC4F36954C1E80E38F39864528D"},
				  {"id": "b", "acceptAny": true}, {"id": "c", "size": 4, "sha1": "1293D68BF9643BC4F36954C1E80E38F39864528D",
				  "sha1s": [{"sha1": "DF5A0D2D49DE38FBD31CC2AAB8E62C8550E655C0"}, 7, "1293d68bf9643bc4f36954c1e80e38f39864528d", "12AB"]},
				  {"id": "d", "sha1s": {"sha1": "DF5A0D2D49DE38FBD31CC2AAB8E62C8550E655C0"}}]}
				""").ToArray(),
				"acceptAny that is no boolean, with no size or no known dump, a sha1s item with no label, a hash twice or short, and sha1s that is no list are found");
		}

		/// <summary>
		/// A package of several machines may declare one setting twice, once for
		/// each kind of machine (a console's boot ROM and an arcade board's). A
		/// machine's defaults come from the declarations that machine has, and of
		/// two with the same name the later one wins. So every machine must be
		/// left with ONE declaration of a name, which means the two say which
		/// machines they belong to in their "when" lists. "exposedWhen" does not
		/// do that: it decides what a person is shown, not what applies.
		/// The PCSX2 package told its two boot ROM settings apart by "exposedWhen"
		/// only (2026-09-20 to 2026-10-10): a PlayStation 2 project that did not
		/// name its boot ROM got the arcade board's default, was asked for no
		/// bios, and could not start.
		/// </summary>
		[TestMethod]
		public void ASettingHasOneDeclarationOnEveryMachine()
		{
			var wrong = PackageContract.SettingsDeclared(Packages());
			Assert.AreEqual(0, wrong.Count, string.Join("; ", wrong));
		}

		/// <summary>
		/// A sound rate a package or one of its machines states is a rate a sound
		/// chip can have. The adapter builds a resampler from it; a typing slip
		/// (4800, 480000) would otherwise be played as it stands (issue #226 is
		/// where a machine came to state its own).
		/// </summary>
		[TestMethod]
		public void EverySoundRateAPackageStatesIsARealOne()
		{
			var wrong = PackageContract.SoundRates(Packages());
			Assert.AreEqual(0, wrong.Count, string.Join("; ", wrong));
		}

		/// <summary>The rates a declaration states that no sound chip has: below 8 kHz or above 192 kHz.</summary>
		
		/// <summary>The check above, shown to find what it looks for. Needs no package.</summary>
		[TestMethod]
		public void ASoundRateNoChipHasIsFound()
		{
			var config = WaterboxConfig.FromJson("""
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
			Assert.IsNotNull(config);
			CollectionAssert.AreEqual(new[] { "machine B: audioRate is 6400" }, PackageContract.SoundRatesOutOfRange(config));
		}

		/// <summary>
		/// The check above, shown to find what it looks for. Needs no package.
		/// The first declaration set is the PCSX2 package's mistake in small; the
		/// second is the same with each declaration naming its machines.
		/// </summary>
		[TestMethod]
		public void TwoDeclarationsOfOneSettingAreToldApartByTheirMachines()
		{
			const string Head = """
				{ "machineSetting": "machine",
				  "machines": [ { "id": "HOME", "when": [ "home" ] }, { "id": "ARCADE", "when": [ "arcade" ] } ],
				  "settings": [
				    { "name": "machine", "type": "enum", "options": [ "home", "arcade" ], "default": "home" },
				""";
			var shownOnly = WaterboxConfig.FromJson(Head + """
				    { "name": "bios", "type": "enum", "options": [ "home-rom" ], "default": "home-rom",
				      "exposedWhen": { "setting": "machine", "is": "home" } },
				    { "name": "bios", "type": "enum", "options": [ "arcade-rom" ], "default": "arcade-rom",
				      "exposedWhen": { "setting": "machine", "is": "arcade" } } ] }
				""")!;
			var found = PackageContract.SettingsDeclaredTwice(shownOnly).ToList();
			Assert.AreEqual(2, found.Count, string.Join("; ", found));
			StringAssert.Contains(found[0], "'bios'");
			// and this is what it costs: the home machine starts on the arcade rom
			Assert.AreEqual("arcade-rom", WaterboxCore.EffectiveSettingsFor(shownOnly, null)["bios"]);

			var byMachine = WaterboxConfig.FromJson(Head + """
				    { "name": "bios", "type": "enum", "options": [ "home-rom" ], "default": "home-rom",
				      "when": [ "home" ], "exposedWhen": { "setting": "machine", "is": "home" } },
				    { "name": "bios", "type": "enum", "options": [ "arcade-rom" ], "default": "arcade-rom",
				      "when": [ "arcade" ], "exposedWhen": { "setting": "machine", "is": "arcade" } } ] }
				""")!;
			Assert.AreEqual(0, PackageContract.SettingsDeclaredTwice(byMachine).Count());
			Assert.AreEqual("home-rom", WaterboxCore.EffectiveSettingsFor(byMachine, null)["bios"]);
		}

		/// <summary>
		/// A label names a value the setting has (issue #293). One that names no value is never shown,
		/// which is how a value renamed in "options" and not in "optionLabels" would lose its words
		/// without anyone being told.
		/// </summary>
		[TestMethod]
		public void EveryOptionLabelNamesAValueOfItsSetting()
		{
			var wrong = PackageContract.OptionLabels(Packages());
			Assert.AreEqual(0, wrong.Count, string.Join("; ", wrong));
		}

		[TestMethod]
		public void ALabelOfNoValueIsFound()
		{
			var config = WaterboxConfig.FromJson("""
				{ "settings": [
				    { "name": "bios", "type": "enum", "options": [ "a-rom", "b-rom" ], "default": "a-rom",
				      "optionLabels": { "a-rom": "USA", "c-rom": "Japan" } } ] }
				""")!;
			CollectionAssert.AreEqual(new[] { "'bios' labels 'c-rom', which is not one of its values" }, PackageContract.LabelsOfNoValue(config).ToArray());
			Assert.AreEqual("USA", config.Settings![0].LabelFor("a-rom"));
			Assert.AreEqual("b-rom", config.Settings![0].LabelFor("b-rom"), "a value with no label is shown as it is");
		}

		/// <summary>
		/// A setting's type is one Chimera knows (issue 358). Any other word was taken for text, so a
		/// misspelt "unit" or "date" turned a number into a string the core then could not read.
		/// </summary>
		[TestMethod]
		public void EverySettingTypeIsOneChimeraKnows()
		{
			var wrong = PackageContract.SettingTypes(Packages());
			Assert.AreEqual(0, wrong.Count, string.Join("; ", wrong));
		}

		[TestMethod]
		public void ASettingTypeChimeraDoesNotKnowIsFound()
		{
			var config = WaterboxConfig.FromJson("""
				{ "settings": [
				    { "name": "seed", "type": "unit", "default": 1 },
				    { "name": "clock", "type": "datetime", "default": 946684800 },
				    { "name": "wide", "type": "ULong", "default": 1 },
				    { "name": "guessed", "default": 3 } ] }
				""")!;
			CollectionAssert.AreEqual(new[] { "'seed' is of type 'unit', which Chimera does not know" }, PackageContract.UnknownSettingTypes(config).ToArray());
		}

		/// <summary>Each declaration, in the package and in its machines, whose type Chimera does not know.</summary>
		
		/// <summary>Each label, in every declaration, that names no value of its setting.</summary>
		
		/// <summary>Each setting a machine of this package is left with more than one declaration of.</summary>
		
		
		
		/// <summary>
		/// Each problem a package's firmware declarations have (issue 725), from
		/// the config as written: the typed reader skips what it cannot take, and
		/// the point of the rule is to catch what a person wrote wrong.
		/// </summary>
		
		/// <summary>Unpacks a package to a temp directory, or null if it cannot be read.</summary>
		
			}
}
