using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

using Chimera.Emulation.Common;
using Chimera.Emulation.Common.Engine;
using Chimera.Emulation.Common.Waterbox;

namespace Chimera.Client.Common
{
	/// <summary>
	/// The open core's own Lua functions, as its package declares them (upstream issue 711): scripts call them as
	/// core.&lt;name&gt;(...). Chimera knows none of them; the engine checks every call and every answer against the
	/// declaration. The table itself is built in Lua (see <see cref="LuaLibraries"/>), which asks this for the names and
	/// makes the calls; this holds the two functions that bridge to the engine, and the list the Lua Functions window and
	/// the MCP server read.
	/// </summary>
	[Description("The open core's own Lua functions, as its package declares them")]
	public sealed class CoreLuaLibrary : LuaLibraryBase
	{
		[OptionalService]
		private IEmulator? Emulator { get; set; }

		public CoreLuaLibrary(ILuaLibraries luaLibsImpl, ApiContainer apiContainer, Action<string> logOutputCallback)
			: base(luaLibsImpl, apiContainer, logOutputCallback) { }

		public override string Name => "core";

		private IntPtr Session => Emulator is WaterboxCore core ? core.SessionHandle : IntPtr.Zero;

		/// <summary>The declarations as JSON, [] for a machine that is not there or a core with none.</summary>
		public string FunctionsJson()
		{
			var session = Session;
			if (session == IntPtr.Zero) return "[]";
			return ChimeraEngine.PtrToStringUtf8(ChimeraEngine.Instance.ce_session_functions(session)) ?? "[]";
		}

		/// <summary>The names of the functions offered, a line each.</summary>
		public string Names()
		{
			var session = Session;
			if (session == IntPtr.Zero) return "";
			var text = new StringBuilder();
			var count = ChimeraEngine.Instance.ce_session_function_count(session);
			for (var i = 0; i < count; i++)
			{
				var name = ChimeraEngine.PtrToStringUtf8(ChimeraEngine.Instance.ce_session_function_name(session, i));
				if (name is not null) text.Append(name).Append('\n');
			}
			return text.ToString();
		}

		/// <summary>
		/// Calls one, between frames. The answers come back packed as hexadecimal, one byte a character, so that no byte is
		/// lost on the way to Lua: a count, then each value as a type byte - 0 nil, 1 int, 2 number, 3 bool, 4 text, 5 bytes
		/// - and its bytes, little-endian (8 for int and number, 1 for bool, a 4-byte length and the bytes for text and
		/// bytes). A refusal is answered as a text that starts with "!", the error after it, which the Lua table raises:
		/// raising it there rather than here keeps a managed exception off the way back through a callback of the core's.
		/// </summary>
		public string Call(string name, params object[] args)
		{
			var session = Session;
			if (session == IntPtr.Zero) return "!no machine is running";
			var values = new LibChimera.CePropertyValue[args.Length];
			var pinned = new List<GCHandle>();
			try
			{
				for (var i = 0; i < args.Length; i++)
				{
					var value = default(LibChimera.CePropertyValue);
					switch (args[i])
					{
					case null:
						value.Kind = 6;   /* CE_PROPERTY_NIL */
						break;
					case bool b:
						value.Kind = 3;   /* CE_PROPERTY_BOOL */
						value.I = b ? 1 : 0;
						break;
					case string text:
					{
						var bytes = Encoding.UTF8.GetBytes(text);
						var pin = GCHandle.Alloc(bytes, GCHandleType.Pinned);
						pinned.Add(pin);
						value.Kind = 5;   /* CE_PROPERTY_BYTES: the engine reads it as text or bytes, as declared */
						value.Data = pin.AddrOfPinnedObject();
						value.Len = bytes.Length;
						break;
					}
					case byte[] raw:
					{
						var pin = GCHandle.Alloc(raw, GCHandleType.Pinned);
						pinned.Add(pin);
						value.Kind = 5;
						value.Data = pin.AddrOfPinnedObject();
						value.Len = raw.Length;
						break;
					}
					case float f:
						value.Kind = 2;
						value.F = f;
						break;
					case double d:
						value.Kind = 2;
						value.F = d;
						break;
					case int n:
						value.Kind = 0;
						value.I = n;
						break;
					case long n:
						value.Kind = 0;
						value.I = n;
						break;
					default:
						return $"!core.{name}: a value of type {args[i].GetType().Name} cannot be given to a core";
					}
					values[i] = value;
				}
				var results = new LibChimera.CePropertyValue[16];
				int count = 0, changed = 0;
				if (ChimeraEngine.Instance.ce_session_call_function(session, name, values, values.Length, results, results.Length,
					ref count, ref changed) is not 0)
				{
					var error = ChimeraEngine.PtrToStringUtf8(ChimeraEngine.Instance.ce_session_last_error(session));
					return "!" + (string.IsNullOrEmpty(error) ? $"core.{name} failed" : error);
				}
				return Pack(results, count);
			}
			finally
			{
				foreach (var pin in pinned) pin.Free();
			}
		}

		private static string Pack(LibChimera.CePropertyValue[] values, int count)
		{
			var bytes = new List<byte>(64);
			bytes.Add((byte)count);
			for (var i = 0; i < count; i++)
			{
				var value = values[i];
				switch (value.Kind)
				{
				case 0:   /* int */
					bytes.Add(1);
					Put64(bytes, unchecked((ulong)value.I));
					break;
				case 2:   /* number */
					bytes.Add(2);
					Put64(bytes, unchecked((ulong)BitConverter.DoubleToInt64Bits(value.F)));
					break;
				case 3:   /* bool */
					bytes.Add(3);
					bytes.Add((byte)(value.I != 0 ? 1 : 0));
					break;
				case 4:   /* text */
				case 5:   /* bytes */
					bytes.Add((byte)value.Kind);
					var len = checked((int)value.Len);
					Put32(bytes, (uint)len);
					if (len > 0)
					{
						var data = new byte[len];
						Marshal.Copy(value.Data, data, 0, len);
						bytes.AddRange(data);
					}
					break;
				default:
					bytes.Add(0);
					break;
				}
			}
			var text = new StringBuilder(bytes.Count * 2);
			foreach (var b in bytes) text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
			return text.ToString();
		}

		private static void Put32(List<byte> bytes, uint value)
		{
			for (var i = 0; i < 4; i++) bytes.Add((byte)(value >> (8 * i)));
		}

		private static void Put64(List<byte> bytes, ulong value)
		{
			for (var i = 0; i < 8; i++) bytes.Add((byte)(value >> (8 * i)));
		}
	}
}
