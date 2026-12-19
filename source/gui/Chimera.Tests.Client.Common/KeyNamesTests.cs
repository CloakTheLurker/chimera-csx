using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using Chimera.Client.Common;
using Chimera.Input;

namespace Chimera.Tests.Client.Common
{
	/// <summary>
	/// A key has the same stored name on every system (upstream 9d2d03aa): the
	/// name a binding holds means the same physical key wherever it was made.
	/// The Mac's backspace key (labelled delete) is "Backspace" and its forward
	/// delete "Delete"; the ANSI backslash is "Backslash" everywhere; and the
	/// extra key beside the left Shift on a European keyboard is "OEM102"
	/// everywhere - on Linux by its XKB name LSGT and by its less/greater
	/// keysyms, on the Mac by the ISO section key. Windows' table already said
	/// so and is pinned here as the yardstick. The tables are private to their
	/// adapters (granting this assembly internals access to Chimera.Input would
	/// also expose its polyfills beside Chimera.Common's), so they are read by
	/// reflection, by key name.
	/// </summary>
	[TestClass]
	public class KeyNamesTests
	{
		private static Dictionary<string, DistinctKey> MapOf(string typeName, string fieldName)
		{
			var type = typeof(DistinctKey).Assembly.GetType(typeName, throwOnError: true)!;
			var field = type.GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Static);
			Assert.IsNotNull(field, $"{typeName}.{fieldName} was not found");
			var map = new Dictionary<string, DistinctKey>(StringComparer.Ordinal);
			foreach (DictionaryEntry entry in (IDictionary) field!.GetValue(null)!)
			{
				map[entry.Key.ToString()!] = (DistinctKey) entry.Value!;
			}
			return map;
		}

		private static string Name(DistinctKey key) => DistinctKeyNameOverrides.GetName(key);

		[TestMethod]
		public void TheMacNamesItsBackspaceBackslashAndSectionKeyAsAPcDoes()
		{
			var map = MapOf("Chimera.Input.QuartzKeyMouseInput", "KeyEnumMap");
			Assert.AreEqual(DistinctKey.Back, map["kVK_Delete"],
				"the key labelled delete on a Mac keyboard is Backspace");
			Assert.AreEqual(DistinctKey.Delete, map["kVK_ForwardDelete"]);
			Assert.AreEqual(DistinctKey.OemPipe, map["kVK_ANSI_Backslash"]);
			Assert.AreEqual(DistinctKey.Oem102, map["kVK_ISO_Section"],
				"the ISO section key is the beside-Shift key a PC names OEM102");

			Assert.AreEqual("Backspace", Name(map["kVK_Delete"]));
			Assert.AreEqual("Delete", Name(map["kVK_ForwardDelete"]));
			Assert.AreEqual("Backslash", Name(map["kVK_ANSI_Backslash"]));
			Assert.AreEqual("OEM102", Name(map["kVK_ISO_Section"]));
		}

		[TestMethod]
		public void LinuxNamesTheBesideShiftKeyOem102AndBackslashBackslash()
		{
			var keysyms = MapOf("Chimera.Input.X11KeyMouseInput", "KeysymEnumMap");
			Assert.AreEqual(DistinctKey.OemPipe, keysyms["backslash"]);
			Assert.AreEqual(DistinctKey.OemPipe, keysyms["bar"],
				"bar is backslash shifted, the same physical key");
			Assert.AreEqual(DistinctKey.Oem102, keysyms["less"]);
			Assert.AreEqual(DistinctKey.Oem102, keysyms["greater"],
				"greater is less shifted, the same physical key");

			var xkb = MapOf("Chimera.Input.X11KeyMouseInput", "XkbStrMap");
			Assert.AreEqual(DistinctKey.OemPipe, xkb["BKSL"]);
			Assert.AreEqual(DistinctKey.Oem102, xkb["LSGT"]);

			Assert.AreEqual("Backslash", Name(xkb["BKSL"]));
			Assert.AreEqual("OEM102", Name(xkb["LSGT"]));
		}

		[TestMethod]
		public void WindowsIsTheYardstickTheOthersMatch()
		{
			var map = MapOf("Chimera.Input.RawKeyMouseInput", "KeyEnumMap");
			Assert.AreEqual(DistinctKey.Back, map["BACKSPACE"]);
			Assert.AreEqual(DistinctKey.Delete, map["DELETE"]);
			Assert.AreEqual(DistinctKey.OemPipe, map["BACKSLASH"]);
			Assert.AreEqual(DistinctKey.Oem102, map["EUROPE2"]);

			Assert.AreEqual("Backspace", Name(map["BACKSPACE"]));
			Assert.AreEqual("Delete", Name(map["DELETE"]));
			Assert.AreEqual("Backslash", Name(map["BACKSLASH"]));
			Assert.AreEqual("OEM102", Name(map["EUROPE2"]));
		}
	}
}
