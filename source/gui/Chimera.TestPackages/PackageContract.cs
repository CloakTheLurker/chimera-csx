#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;

using Chimera.Client.Common;
using Chimera.Emulation.Common.Waterbox;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Chimera.TestPackages
{
	/// <summary>
	/// The contract between Chimera and the core packages it is given, checked against real packages:
	/// one method per check, each answering the list of what is wrong (empty when it passes), so the
	/// same checks run here as a standalone program and from the test suite
	/// (<c>InstalledCorePackagesTests</c>, <c>MnemonicUniquenessTests</c>), which delegate to these.
	/// Chimera ships no cores, so a change here could break every published core at once unseen; a
	/// core's own CI runs this program on its package (see docs/new-core.md).
	/// </summary>
	public static class PackageContract
	{
		/// <summary>Every package file in a folder, path-sorted.</summary>
		public static IReadOnlyList<string> FilesIn(string dir)
			=> Directory.Exists(dir)
				? Directory.EnumerateFiles(dir, "*.chimeraCore").OrderBy(static p => p, StringComparer.OrdinalIgnoreCase).ToList()
				: new List<string>();

		/// <summary>How a package is named in a failure message: its file name without the extension.</summary>
		public static string NameOf(string packagePath) => Path.GetFileNameWithoutExtension(packagePath);

		/// <summary>The text of one entry of a package, or null if it has none.</summary>
		public static string? EntryText(string packagePath, string entry)
		{
			try
			{
				using var zip = ZipFile.OpenRead(packagePath);
				var found = zip.GetEntry(entry);
				if (found is null) return null;
				using var reader = new StreamReader(found.Open());
				return reader.ReadToEnd();
			}
			catch (Exception)
			{
				return null;
			}
		}

		/// <summary>A package's waterbox.config, or null.</summary>
		public static string? ConfigOf(string packagePath) => EntryText(packagePath, "waterbox.config");

		private static readonly Regex VersionSuffix = new("-[0-9a-f]{7,40}$", RegexOptions.IgnoreCase);

		/// <summary>One package a core: its newest (latest versionDate, then file time), as the tests judge packages.</summary>
		public static IReadOnlyList<string> NewestOf(IReadOnlyList<string> files)
			=> files
				.GroupBy(static p => VersionSuffix.Replace(NameOf(p), ""), StringComparer.OrdinalIgnoreCase)
				.Select(static g => g
					.OrderByDescending(static p => VersionDate(p))
					.ThenByDescending(static p => File.GetLastWriteTimeUtc(p))
					.First())
				.OrderBy(static p => p, StringComparer.OrdinalIgnoreCase)
				.ToList();

		private static string VersionDate(string packagePath)
		{
			var config = ConfigOf(packagePath);
			if (config is null) return "";
			var m = Regex.Match(config, "\"versionDate\"\\s*:\\s*\"([^\"]*)\"");
			return m.Success ? m.Groups[1].Value : "";
		}

		/// <summary>every package is readable.</summary>
		public static List<string> Readable(IReadOnlyList<string> files)
		{
			List<string> broken = new();
			foreach (var path in files)
			{
				var peeked = CorePackageDiscovery.Peek(path);
				if (peeked is null) broken.Add($"{NameOf(path)}: not recognised as a package at all");
				else if (peeked.Error is not null) broken.Add($"{NameOf(path)}: {peeked.Error}");
			}
			return broken;
		}

		/// <summary>every package is built for a guest ABI this Chimera runs.</summary>
		public static List<string> Abi(IReadOnlyList<string> files)
		{
			// the check that exists because cores and frontend are versioned apart:
			// if this fails, either GuestAbi.Current moved without the cores being
			// rebuilt, or MinimumSupported was raised and retired them
			var refused = files
				.Select(CorePackageDiscovery.Peek)
				.Where(static p => p?.IsAbiIncompatible is true)
				.Select(static p => $"{p!.Name}: {p.Error}")
				.ToList();
			return refused;
		}

		/// <summary>every package becomes a factory.</summary>
		public static List<string> Factory(IReadOnlyList<string> files)
		{
			List<string> failed = new();
			foreach (var path in files)
			{
				var dir = Extracted(path);
				if (dir is null) { failed.Add($"{NameOf(path)}: could not be opened"); continue; }
				try
				{
					if (!WaterboxCoreFactory.IsWaterboxPackage(dir))
					{
						failed.Add($"{NameOf(path)}: no core.wbx and waterbox.config");
						continue;
					}
					var factory = new WaterboxCoreFactory(dir);
					if (string.IsNullOrWhiteSpace(factory.CoreName)) failed.Add($"{NameOf(path)}: names no core");
					if (factory.SystemIds.Count is 0) failed.Add($"{NameOf(path)}: claims no machine");
				}
				catch (Exception ex)
				{
					failed.Add($"{NameOf(path)}: {ex.Message}");
				}
				finally
				{
					TryDelete(dir);
				}
			}
			return failed;
		}

		/// <summary>keybinds only name controls the controller has.</summary>
		public static List<string> KeybindsControls(IReadOnlyList<string> files)
		{
			List<string> stray = new();
			foreach (var path in NewestOf(files))
			{
				var dir = Extracted(path);
				if (dir is null) continue;
				try
				{
					var keybinds = PackageKeybinds.Read(dir);
					if (keybinds is null) continue;
					var config = WaterboxConfig.FromJson(File.ReadAllText(Path.Combine(dir, WaterboxCoreFactory.ConfigFileName)));
					// Compared by the exact name, as InputManager binds them: a control
					// declared "P1 A" is bound only by a binding called "P1 A". This
					// test used to drop the player prefix on both sides, on the belief
					// that the frontend adds it - it does not - and so passed a Dolphin
					// package none of whose 75 bindings ever applied (chimera#284).
					HashSet<string> buttons = new(AllButtons(config), StringComparer.Ordinal);
					HashSet<string> axes = new(AllAxes(config), StringComparer.Ordinal);
					if (buttons.Count is 0 && axes.Count is 0) continue;
					foreach (var (controller, bindings) in keybinds.AllTrollers)
					{
						foreach (var button in bindings.Keys)
						{
							if (!buttons.Contains(button))
							{
								stray.Add($"{NameOf(path)}/{controller}: {button}");
							}
						}
					}
					foreach (var (controller, bindings) in keybinds.AllTrollersAnalog ?? new())
					{
						foreach (var axis in bindings.Keys)
						{
							if (!axes.Contains(axis))
							{
								stray.Add($"{NameOf(path)}/{controller}: {axis} (an axis)");
							}
						}
					}
				}
				catch (Exception ex)
				{
					stray.Add($"{NameOf(path)}: {ex.Message}");
				}
				finally
				{
					TryDelete(dir);
				}
			}
			return stray;
		}

		/// <summary>keybinds name gamepad inputs Chimera sends.</summary>
		public static List<string> KeybindsGamepad(IReadOnlyList<string> files)
		{
			List<string> unknown = new();
			foreach (var path in NewestOf(files))
			{
				var dir = Extracted(path);
				if (dir is null) continue;
				try
				{
					var keybinds = PackageKeybinds.Read(dir);
					if (keybinds is null) continue;
					var name = NameOf(path);
					foreach (var (controller, bindings) in keybinds.AllTrollers)
					{
						foreach (var (button, value) in bindings)
						{
							foreach (var part in (value ?? "").Split(',', '+').Select(static p => p.Trim()))
							{
								var m = Regex.Match(part, @"^([XJ])\d+ (.+)$");
								if (m.Success && !(m.Groups[1].Value is "X" ? ControllerButtons.Contains(m.Groups[2].Value) : JoystickButton.IsMatch(m.Groups[2].Value)))
								{
									unknown.Add($"{name}/{controller}/{button}: {part}");
								}
							}
						}
					}
					foreach (var (controller, bindings) in keybinds.AllTrollersAnalog ?? new())
					{
						foreach (var (axis, bind) in bindings)
						{
							foreach (var part in (bind.Value ?? "").Split(',').Select(static p => p.Trim()))
							{
								var m = Regex.Match(part, @"^([XJ])\d+ (.+)$");
								if (!m.Success) continue;
								var known = m.Groups[1].Value is "X"
									? m.Groups[2].Value.EndsWith(" Axis", StringComparison.Ordinal)
										&& ControllerAxes.Contains(m.Groups[2].Value.Substring(0, m.Groups[2].Value.Length - " Axis".Length))
									: JoystickAxis.IsMatch(m.Groups[2].Value);
								if (!known)
								{
									unknown.Add($"{name}/{controller}/{axis}: {part} (an axis)");
								}
							}
						}
					}
				}
				catch (Exception ex)
				{
					unknown.Add($"{NameOf(path)}: {ex.Message}");
				}
				finally
				{
					TryDelete(dir);
				}
			}
			return unknown;
		}

		/// <summary>a picture of the controller is a PNG the package licenses.</summary>
		public static List<string> Picture(IReadOnlyList<string> files)
		{
			List<string> wrong = new();
			foreach (var path in NewestOf(files))
			{
				var dir = Extracted(path);
				if (dir is null) continue;
				try
				{
					var configPath = Path.Combine(dir, "waterbox.config");
					if (!File.Exists(configPath) || WaterboxConfig.FromJson(File.ReadAllText(configPath)) is not { } cfg) continue;
					var inputs = new[] { cfg.Input }.Concat((cfg.Machines ?? new()).Select(static m => m.Input)).Where(static i => i?.Picture is { Length: > 0 });
					var licences = Path.Combine(dir, "licenses", "licenses.json");
					var licenceText = File.Exists(licences) ? File.ReadAllText(licences) : "";
					foreach (var input in inputs)
					{
						var picture = input!.Picture!;
						var name = NameOf(path);
						var file = WaterboxCore.PictureIn(dir, picture);
						if (file is null)
						{
							wrong.Add($"{name}: {picture} is not in the package");
							continue;
						}
						var head = File.ReadAllBytes(file).Take(8).ToArray();
						if (!head.SequenceEqual(new byte[] { 0x89, (byte) 'P', (byte) 'N', (byte) 'G', 0x0D, 0x0A, 0x1A, 0x0A }))
						{
							wrong.Add($"{name}: {picture} is not a PNG");
						}
						if (!licenceText.Contains(Path.GetFileName(picture)))
						{
							wrong.Add($"{name}: licenses/licenses.json does not name {Path.GetFileName(picture)}");
						}
					}
				}
				catch (Exception ex)
				{
					wrong.Add($"{NameOf(path)}: {ex.Message}");
				}
				finally
				{
					TryDelete(dir);
				}
			}
			return wrong;
		}

		/// <summary>keybinds name a joystick's first hat.</summary>
		public static List<string> FirstHat(IReadOnlyList<string> files)
		{
			List<string> wrong = new();
			foreach (var path in NewestOf(files))
			{
				var dir = Extracted(path);
				if (dir is null) continue;
				try
				{
					var keybinds = PackageKeybinds.Read(dir);
					if (keybinds is null) continue;
					var hats = keybinds.AllTrollers
						.SelectMany(static c => c.Value.Values)
						.SelectMany(static v => (v ?? "").Split(',', '+').Select(static p => p.Trim()))
						.Select(static p => Regex.Match(p, @"^J\d+ POV(\d+)[UDLR]$"))
						.Where(static m => m.Success)
						.Select(static m => int.Parse(m.Groups[1].Value))
						.ToHashSet();
					if (hats.Count is not 0 && !hats.Contains(0))
					{
						wrong.Add($"{NameOf(path)} binds POV{string.Join("/POV", hats.OrderBy(static h => h))} and not POV0");
					}
				}
				catch (Exception ex)
				{
					wrong.Add($"{NameOf(path)}: {ex.Message}");
				}
				finally
				{
					TryDelete(dir);
				}
			}
			return wrong;
		}

		/// <summary>keybinds name keys and mouse inputs Chimera sends.</summary>
		public static List<string> KeysMouse(IReadOnlyList<string> files)
		{
			var keys = KeyAndMouseButtons();
			List<string> unknown = new();
			foreach (var path in NewestOf(files))
			{
				var dir = Extracted(path);
				if (dir is null) continue;
				try
				{
					var keybinds = PackageKeybinds.Read(dir);
					if (keybinds is null) continue;
					var name = NameOf(path);
					foreach (var (controller, bindings) in keybinds.AllTrollers)
					{
						HashSet<string> bound = new(StringComparer.Ordinal);
						foreach (var (button, value) in bindings)
						{
							foreach (var part in (value ?? "").Split(',', '+').Select(static p => p.Trim()).Where(static p => p.Length is not 0))
							{
								bound.Add(part);
								if (Regex.IsMatch(part, @"^[XJ]\d+ ")) continue; // a gamepad's: KeybindsNameGamepadInputsChimeraSends
								if (!keys.Contains(part)) unknown.Add($"{name}/{controller}/{button}: {part}");
							}
						}
						foreach (var (side, merged) in MergedModifiers)
						{
							if (bound.Contains(side) && !bound.Contains(merged)) unknown.Add($"{name}/{controller}: {side} is bound but not {merged}, the only one a default setup sends");
						}
					}
					foreach (var (controller, bindings) in keybinds.AllTrollersAnalog ?? new())
					{
						foreach (var (axis, bind) in bindings)
						{
							foreach (var part in (bind.Value ?? "").Split(',').Select(static p => p.Trim()).Where(static p => p.Length is not 0))
							{
								if (Regex.IsMatch(part, @"^[XJ]\d+ ")) continue;
								if (!MouseAxes.Contains(part)) unknown.Add($"{name}/{controller}/{axis}: {part} (an axis bound to what is not one)");
							}
						}
					}
				}
				catch (Exception ex)
				{
					unknown.Add($"{NameOf(path)}: {ex.Message}");
				}
				finally
				{
					TryDelete(dir);
				}
			}
			return unknown;
		}

		/// <summary>every package stamps a version.</summary>
		public static List<string> VersionStamp(IReadOnlyList<string> files)
		{
			var unversioned = files
				.Select(CorePackageDiscovery.Peek)
				.Where(static p => p is { Error: null } && p.Version.Length is 0)
				.Select(static p => p!.Name)
				.ToList();
			return unversioned;
		}

		/// <summary>every package's firmware dumps are legible.</summary>
		public static List<string> FirmwareLegible(IReadOnlyList<string> files)
		{
			List<string> wrong = new();
			foreach (var path in files)
			{
				var dir = Extracted(path);
				if (dir is null) continue; // EveryPackageIsReadable already said why
				try
				{
					var config = Path.Combine(dir, WaterboxCoreFactory.ConfigFileName);
					if (!File.Exists(config)) continue;
					foreach (var problem in FirmwareProblems(File.ReadAllText(config)))
						wrong.Add($"{NameOf(path)}: {problem}");
				}
				finally
				{
					TryDelete(dir);
				}
			}
			return wrong;
		}

		/// <summary>a setting has one declaration on every machine.</summary>
		public static List<string> SettingsDeclared(IReadOnlyList<string> files)
		{
			List<string> twice = new();
			foreach (var path in files)
			{
				var dir = Extracted(path);
				if (dir is null) continue;
				try
				{
					var config = WaterboxConfig.FromJson(File.ReadAllText(Path.Combine(dir, WaterboxCoreFactory.ConfigFileName)));
					if (config is null) continue;
					twice.AddRange(SettingsDeclaredTwice(config).Select(found => $"{NameOf(path)}: {found}"));
				}
				catch (Exception ex)
				{
					twice.Add($"{NameOf(path)}: {ex.Message}");
				}
				finally
				{
					TryDelete(dir);
				}
			}
			return twice;
		}

		/// <summary>every sound rate a package states is a real one.</summary>
		public static List<string> SoundRates(IReadOnlyList<string> files)
		{
			List<string> wrong = new();
			foreach (var path in files)
			{
				var dir = Extracted(path);
				if (dir is null) continue;
				try
				{
					var config = WaterboxConfig.FromJson(File.ReadAllText(Path.Combine(dir, WaterboxCoreFactory.ConfigFileName)));
					if (config is null) continue;
					wrong.AddRange(SoundRatesOutOfRange(config).Select(found => $"{NameOf(path)}: {found}"));
				}
				catch (Exception ex)
				{
					wrong.Add($"{NameOf(path)}: {ex.Message}");
				}
				finally
				{
					TryDelete(dir);
				}
			}
			return wrong;
		}

		/// <summary>every option label names a value of its setting.</summary>
		public static List<string> OptionLabels(IReadOnlyList<string> files)
		{
			List<string> stray = new();
			foreach (var path in files)
			{
				var dir = Extracted(path);
				if (dir is null) continue;
				try
				{
					var config = WaterboxConfig.FromJson(File.ReadAllText(Path.Combine(dir, WaterboxCoreFactory.ConfigFileName)));
					if (config is null) continue;
					stray.AddRange(LabelsOfNoValue(config).Select(found => $"{NameOf(path)}: {found}"));
				}
				catch (Exception ex)
				{
					stray.Add($"{NameOf(path)}: {ex.Message}");
				}
				finally
				{
					TryDelete(dir);
				}
			}
			return stray;
		}

		/// <summary>every setting type is one Chimera knows.</summary>
		public static List<string> SettingTypes(IReadOnlyList<string> files)
		{
			List<string> unknown = new();
			foreach (var path in files)
			{
				var dir = Extracted(path);
				if (dir is null) continue;
				try
				{
					var config = WaterboxConfig.FromJson(File.ReadAllText(Path.Combine(dir, WaterboxCoreFactory.ConfigFileName)));
					if (config is null) continue;
					unknown.AddRange(UnknownSettingTypes(config).Select(found => $"{NameOf(path)}: {found}"));
				}
				catch (Exception ex)
				{
					unknown.Add($"{NameOf(path)}: {ex.Message}");
				}
				finally
				{
					TryDelete(dir);
				}
			}
			return unknown;
		}

public static readonly HashSet<string> ControllerButtons = new(StringComparer.Ordinal)
		{
			"A", "B", "X", "Y", "Back", "Guide", "Start", "LeftThumb", "RightThumb", "LeftShoulder", "RightShoulder",
			"DpadUp", "DpadDown", "DpadLeft", "DpadRight", "Misc", "Paddle1", "Paddle2", "Paddle3", "Paddle4", "Touchpad",
			"LStickUp", "LStickDown", "LStickLeft", "LStickRight", "RStickUp", "RStickDown", "RStickLeft", "RStickRight",
			"LeftTrigger", "RightTrigger",
		};

		private static readonly HashSet<string> ControllerAxes = new(StringComparer.Ordinal)
		{
			"LeftThumbX", "LeftThumbY", "RightThumbX", "RightThumbY", "LeftTrigger", "RightTrigger", "TouchpadX", "TouchpadY",
		};

		private static readonly Regex JoystickButton = new(@"^([XYZWVSQPN][+-]|Axis\d+[+-]|B\d+|POV\d+[UDLR])$");

		private static readonly Regex JoystickAxis = new(@"^([XYZWVSQPN]|Axis\d+) Axis$");

		
public static HashSet<string> KeyAndMouseButtons()
		{
			HashSet<string> names = new(StringComparer.Ordinal) { "Shift", "Ctrl", "Alt", "WMouse L", "WMouse M", "WMouse R", "WMouse 1", "WMouse 2", "WMouse WheelUp", "WMouse WheelDown" };
			foreach (Chimera.Input.DistinctKey k in Enum.GetValues(typeof(Chimera.Input.DistinctKey))) names.Add(DistinctKeyNameOverrides.GetName(k));
			return names;
		}

		/// <summary>The mouse's axes: its place in the window and its movement.</summary>
		private static readonly HashSet<string> MouseAxes = new(StringComparer.Ordinal) { "WMouse X", "WMouse Y", "RMouse X", "RMouse Y" };

		/// <summary>On a default setup a left or right modifier key arrives under the merged name only.</summary>
		private static readonly Dictionary<string, string> MergedModifiers = new(StringComparer.Ordinal)
		{
			["LeftShift"] = "Shift", ["RightShift"] = "Shift", ["LeftCtrl"] = "Ctrl", ["RightCtrl"] = "Ctrl", ["LeftAlt"] = "Alt", ["RightAlt"] = "Alt",
		};

		
public static List<string> SoundRatesOutOfRange(WaterboxConfig config)
		{
			static bool Real(int rate) => rate is >= 8000 and <= 192000;
			List<string> wrong = new();
			if (config.Audio is { } audio && !Real(audio.Rate)) wrong.Add($"audio.rate is {audio.Rate}");
			foreach (var machine in config.Machines ?? new())
			{
				if (machine.AudioRate is { } rate && !Real(rate)) wrong.Add($"machine {machine.Id}: audioRate is {rate}");
			}
			return wrong;
		}
public static IEnumerable<string> UnknownSettingTypes(WaterboxConfig config)
		{
			var machines = config.Machines is { Count: > 0 } several
				? several.Cast<WaterboxConfig.MachineConfig?>()
				: new WaterboxConfig.MachineConfig?[] { null };
			return machines.SelectMany(config.SettingsFor).Concat(config.Settings ?? [ ])
				.Where(static d => !WaterboxConfig.SettingDecl.KnownTypes.Contains(d.EffectiveType))
				.Select(static d => $"'{d.Name}' is of type '{d.Type}', which Chimera does not know")
				.Distinct();
		}
public static IEnumerable<string> LabelsOfNoValue(WaterboxConfig config)
		{
			foreach (var decl in config.Settings ?? [ ])
			{
				foreach (var value in (decl.OptionLabels?.Keys ?? Enumerable.Empty<string>()).Where(v => decl.Options?.Contains(v) is not true))
				{
					yield return $"'{decl.Name}' labels '{value}', which is not one of its values";
				}
			}
		}
public static IEnumerable<string> SettingsDeclaredTwice(WaterboxConfig config)
		{
			// a package with no machines is one machine, and narrows nothing
			var machines = config.Machines is { Count: > 0 } several
				? several.Cast<WaterboxConfig.MachineConfig?>()
				: new WaterboxConfig.MachineConfig?[] { null };
			foreach (var machine in machines)
			{
				foreach (var group in config.SettingsFor(machine).GroupBy(static d => d.Key).Where(static g => g.Count() > 1))
				{
					yield return $"'{group.Key}' has {group.Count()} declarations on {machine?.Id ?? "its one machine"}";
				}
			}
		}
public static List<string> FirmwareProblems(string configJson)
		{
			List<string> wrong = new();
			JObject root;
			try
			{
				root = JObject.Parse(configJson);
			}
			catch (Newtonsoft.Json.JsonException)
			{
				return wrong; // EveryPackageIsReadable says a file that will not parse
			}
			if (root["firmware"] is not JArray list) return wrong;
			var sha1 = new Regex(@"^[0-9A-Fa-f]{40}$");
			foreach (var entry in list.OfType<JObject>())
			{
				var id = $"'{(string?) entry["id"] ?? ""}'";
				List<string> hashes = new();
				var checkHashes = false;
				var any = entry["acceptAny"];
				if (any is not null)
				{
					if (any.Type is not JTokenType.Boolean) wrong.Add($"{id}: acceptAny is neither true nor false");
					else if (any.Value<bool>())
					{
						checkHashes = true;
						if (entry["size"] is not { Type: JTokenType.Integer } size || size.Value<long>() <= 0)
							wrong.Add($"{id} takes any file but declares no size");
					}
				}
				if (entry["sha1"] is { Type: JTokenType.String } first && !string.IsNullOrEmpty(first.Value<string>()))
					hashes.Add(first.Value<string>()!);
				if (entry["sha1s"] is { } others)
				{
					checkHashes |= others is JArray { Count: > 0 };
					if (others is not JArray items)
					{
						wrong.Add($"{id}: sha1s is not a list");
					}
					else
					{
						for (var i = 0; i < items.Count; i++)
						{
							var item = items[i];
							var hash = item is JObject dump ? dump["sha1"]?.Value<string>() : null;
							var label = item is JObject named ? named["label"]?.Value<string>() : null;
							if (item.Type is JTokenType.String) hashes.Add(item.Value<string>()!);
							else if (!string.IsNullOrEmpty(hash) && !string.IsNullOrEmpty(label)) hashes.Add(hash!);
							else wrong.Add($"{id}: sha1s[{i}] is neither a hash nor {{\"sha1\", \"label\"}}");
						}
					}
				}
				if (any is { Type: JTokenType.Boolean } takes && takes.Value<bool>() && hashes.Count is 0)
					wrong.Add($"{id} takes any file but names no known dump");
				// the hashes of an entry that takes any file or lists other dumps;
				// an entry with neither is read as it always was
				if (!checkHashes) continue;
				HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
				foreach (var hash in hashes)
				{
					if (!sha1.IsMatch(hash)) wrong.Add($"{id}: '{hash}' is not a SHA-1 (40 hex digits)");
					if (!seen.Add(hash)) wrong.Add($"{id} names {hash} twice");
				}
			}
			return wrong;
		}
private static IEnumerable<string> AllButtons(WaterboxConfig? config)
		{
			if (config?.Input?.Buttons is { } buttons) foreach (var b in buttons) yield return b;
			foreach (var machine in config?.Machines ?? new List<WaterboxConfig.MachineConfig>())
			{
				foreach (var b in machine.Input?.Buttons ?? new List<string>()) yield return b;
			}
		}
private static IEnumerable<string> AllAxes(WaterboxConfig? config)
		{
			if (config?.Input?.Axes is { } axes) foreach (var a in axes) yield return a.Name ?? "";
			foreach (var machine in config?.Machines ?? new List<WaterboxConfig.MachineConfig>())
			{
				foreach (var a in machine.Input?.Axes ?? new List<WaterboxConfig.AxisConfig>()) yield return a.Name ?? "";
			}
		}
private static string? Extracted(string packagePath)
		{
			var dir = Path.Combine(Path.GetTempPath(), $"chimera-pkg-{Guid.NewGuid():N}");
			try
			{
				System.IO.Compression.ZipFile.ExtractToDirectory(packagePath, dir);
				return dir;
			}
			catch (Exception)
			{
				TryDelete(dir);
				return null;
			}
		}
private static void TryDelete(string dir)
		{
			try
			{
				if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, recursive: true);
			}
			catch (Exception)
			{
				// a leftover temp dir is not a test failure
			}
		}
		public sealed class Controller
		{
			public string Core = "";
			public string Where = "";
			public List<string> Buttons = new();
			public List<(string Name, string? Header)> Axes = new();
			public Dictionary<string, string>? Declared;
			public Dictionary<string, string> Headers = new();

			/// <summary>What heads the button's column: its header, or its letter.</summary>
			public string? HeaderOf(string button)
			{
				if (Headers.TryGetValue(button, out var whole)) return whole;
				return Headers.TryGetValue(Bare(button), out var bare) ? bare : LetterOf(button);
			}

			/// <summary>The declared letter: by the whole name, then without the player.</summary>
			public string? LetterOf(string button)
			{
				if (Declared is null) return null;
				if (Declared.TryGetValue(button, out var whole)) return whole;
				return Declared.TryGetValue(Bare(button), out var bare) ? bare : null;
			}
		}
private static string Bare(string button)
		{
			var space = button.IndexOf(' ');
			return space > 1 && button[0] is 'P' && button.Substring(1, space - 1).All(char.IsDigit) && space + 1 < button.Length
				? button.Substring(space + 1)
				: button;
		}
private static Controller? Read(string core, string where, JObject? input)
		{
			if (input is null) return null;
			Controller c = new() { Core = core, Where = where };
			foreach (var b in input["buttons"] as JArray ?? new JArray()) c.Buttons.Add(b.Value<string>()!);
			foreach (var a in input["axes"] as JArray ?? new JArray())
				c.Axes.Add((a["name"]?.Value<string>() ?? "", a["header"]?.Value<string>()));
			if (input["mnemonics"] is JObject declared)
				c.Declared = declared.Properties().ToDictionary(static p => p.Name, static p => p.Value.ToString());
			if (input["headers"] is JObject headers)
				c.Headers = headers.Properties().ToDictionary(static p => p.Name, static p => p.Value.ToString());
			return c;
		}
private static bool IsUsableHeader(string header)
		{
			if (header.Length is 0) return false;
			var characters = 0;
			for (var at = 0; at < header.Length; )
			{
				if (char.IsSurrogate(header[at]) && !char.IsSurrogatePair(header, at)) return false;
				var cp = char.ConvertToUtf32(header, at);
				var width = char.IsSurrogatePair(header, at) ? 2 : 1;
				var inner = cp == ' ' && at > 0 && at + width < header.Length;
				if (!inner && !IsPrintableCodePoint(cp)) return false;
				if (++characters > 8) return false;
				at += width;
			}
			return true;
		}
private static bool IsPrintableCodePoint(int cp)
		{
			if (cp <= ' ' || cp == 0x7F) return false;
			if (cp >= 0x80 && cp < 0xA0) return false;
			if (cp == 0xA0 || cp == 0xAD || cp == 0x1680) return false;
			if (cp >= 0x2000 && cp <= 0x200F) return false;
			if (cp >= 0x2028 && cp <= 0x202F) return false;
			if (cp >= 0x205F && cp <= 0x206F) return false;
			if (cp == 0x3000 || cp == 0xFEFF) return false;
			if (cp >= 0xFDD0 && cp <= 0xFDEF) return false;
			if ((cp & 0xFFFE) == 0xFFFE) return false;
			if (cp >= 0xE000 && cp <= 0xF8FF) return false;
			return true;
		}
private static string PlayerOf(string button)
			=> Bare(button) == button ? "console" : button.Substring(0, button.IndexOf(' '));

		/// <summary>Every controller the given packages declare: each package's own, and each machine's.</summary>
		public static IReadOnlyList<Controller> ControllersOf(IReadOnlyList<string> files)
		{
			var found = new List<Controller>();
			foreach (var package in files)
			{
				var text = ConfigOf(package);
				if (text is null) continue;

				JObject root;
				try { root = JObject.Parse(text); }
				catch { continue; }   // a core mid-edit is not this checker's business

				var name = NameOf(package);
				if (Read(name, "the package", root["input"] as JObject) is { } own) found.Add(own);
				foreach (var machine in root["machines"] as JArray ?? new JArray())
				{
					if (Read(name, machine["label"]?.Value<string>() ?? machine["id"]?.Value<string>() ?? "a machine", machine["input"] as JObject) is { } theirs)
						found.Add(theirs);
				}
			}
			return found;
		}

		/// <summary>The controllers whose cores declare their letters.</summary>
		public static IReadOnlyList<Controller> DeclaringOf(IReadOnlyList<string> files)
			=> ControllersOf(files).Where(static c => c.Declared is not null || c.Axes.Any(static a => a.Header is not null)).ToList();

		/// <summary>a core that declares letters declares them all.</summary>
		public static List<string> MnemonicsDeclareAll(IReadOnlyList<string> files)
		{
			var missing = DeclaringOf(files)
				.Where(static c => c.Buttons.Count is not 0)
				.SelectMany(c => c.Buttons.Where(b => c.LetterOf(b) is null).Select(b => $"{c.Core} ({c.Where}): {b}"))
				.ToList();
			return missing;
		}

		/// <summary>every declared letter can be written.</summary>
		public static List<string> MnemonicsLettersWritable(IReadOnlyList<string> files)
		{
			var bad = DeclaringOf(files)
				.Where(static c => c.Declared is not null)
				.SelectMany(c => c.Declared!.Where(static pair => pair.Value.Length is not 1 || pair.Value[0] <= ' ' || pair.Value[0] >= 0x7F || pair.Value[0] is '.' or '|')
					.Select(pair => $"{c.Core} ({c.Where}): {pair.Key} = \"{pair.Value}\""))
				.ToList();
			return bad;
		}

		/// <summary>no declaration names a control that is not there.</summary>
		public static List<string> MnemonicsNoStray(IReadOnlyList<string> files)
		{
			var stray = DeclaringOf(files)
				.Where(static c => c.Declared is not null)
				.SelectMany(c =>
				{
					var names = new HashSet<string>(c.Buttons.Concat(c.Buttons.Select(Bare)));
					return c.Declared!.Keys.Where(k => !names.Contains(k)).Select(k => $"{c.Core} ({c.Where}): {k}");
				})
				.ToList();
			return stray;
		}

		/// <summary>axis headers are declared and short.</summary>
		public static List<string> AxisHeaders(IReadOnlyList<string> files)
		{
			const int LIMIT = 5;
			var wrong = DeclaringOf(files)
				.SelectMany(c => c.Axes.Select(a => (c.Core, c.Where, a.Name, a.Header)))
				.Where(static x => x.Header is null || x.Header.Length is 0 || x.Header.Length > LIMIT)
				.Select(static x => $"{x.Core} ({x.Where}): {x.Name} -> {(x.Header is null ? "no header" : $"\"{x.Header}\"")}")
				.ToList();
			return wrong;
		}

		/// <summary>no two controls of one player share a mnemonic.</summary>
		public static List<string> MnemonicsUnique(IReadOnlyList<string> files)
		{
			const int GAMEPAD_SIZED = 40;
			var complaints = new List<string>();
			foreach (var c in DeclaringOf(files).Where(static c => c.Declared is not null))
			{
				foreach (var group in c.Buttons.GroupBy(PlayerOf))
				{
					if (group.Count() > GAMEPAD_SIZED) continue;

					var byChar = new Dictionary<string, string>();
					foreach (var button in group)
					{
						// (an undeclared button is the other test's complaint)
						if (c.LetterOf(button) is not { } ch) continue;
						if (byChar.TryGetValue(ch, out var first))
							complaints.Add($"{c.Core} ({c.Where}) {group.Key}: '{ch}' is both {first} and {button}");
						else
							byChar[ch] = button;
					}
				}
			}
			return complaints;
		}

		/// <summary>a declared header is usable and heads one column.</summary>
		public static List<string> HeadersUsable(IReadOnlyList<string> files)
		{
			var complaints = new List<string>();
			foreach (var c in ControllersOf(files).Where(static c => c.Headers.Count is not 0))
			{
				var names = new HashSet<string>(c.Buttons.Concat(c.Buttons.Select(Bare)));
				foreach (var pair in c.Headers)
				{
					var h = pair.Value;
					if (!IsUsableHeader(h))
						complaints.Add($"{c.Core} ({c.Where}): {pair.Key} = \"{h}\" is not a header");
					if (!names.Contains(pair.Key))
						complaints.Add($"{c.Core} ({c.Where}): a header for {pair.Key}, which is not a button");
				}

				foreach (var group in c.Buttons.GroupBy(PlayerOf))
				{
					var headed = group.Where(b => c.Headers.ContainsKey(b) || c.Headers.ContainsKey(Bare(b))).ToList();
					foreach (var button in headed)
					{
						var twin = group.FirstOrDefault(other => other != button && c.HeaderOf(other) == c.HeaderOf(button));
						if (twin is not null)
							complaints.Add($"{c.Core} ({c.Where}) {group.Key}: \"{c.HeaderOf(button)}\" heads both {button} and {twin}");
					}
				}
			}
			return complaints;
		}
	}
}
