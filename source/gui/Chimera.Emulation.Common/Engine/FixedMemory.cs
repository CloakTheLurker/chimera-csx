#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Chimera.Emulation.Common.Engine
{
	/// <summary>
	/// A core whose memory must be at a fixed address (docs/fixed-addresses.md,
	/// user-decided 2026-12-08): the ranges Chimera keeps for it, the refusal
	/// that says what holds one, and starting Chimera again with the range
	/// kept from the new process's first moment. The engine's fixed_memory.cpp
	/// does the work; this side only carries the values.
	/// </summary>
	public static class FixedMemory
	{
		/// <summary>
		/// Takes the values of <c>--keep-range</c> out of a command line, keeps
		/// them (and the ranges of <c>CHIMERA_KEEP_RANGE</c>), and answers the
		/// arguments that remain. Called first thing in the program's main: this
		/// fork's window calls it before anything of its own runs, so a range a
		/// person named is kept before a driver or the window can take it.
		/// </summary>
		public static string[] TakeKeepRanges(string[] args)
		{
			var ranges = new List<string>();
			var kept = new List<string>(args.Length);
			for (var i = 0; i < args.Length; i++)
			{
				var arg = args[i];
				if (arg == "--keep-range" && i + 1 < args.Length)
				{
					ranges.Add(args[++i]);
				}
				else if (arg.StartsWith("--keep-range=", StringComparison.Ordinal))
				{
					ranges.Add(arg["--keep-range=".Length..]);
				}
				else
				{
					kept.Add(arg);
				}
			}
			Call(ranges, list => ChimeraEngine.Instance.ce_process_start_args(list, ranges.Count));
			return kept.ToArray();
		}

		/// <summary>How many ranges Chimera kept at its start.</summary>
		public static int KeptAtStart => ChimeraEngine.Instance.ce_kept_at_start();

		/// <summary>
		/// Whether this Chimera was started again to keep a core's memory: it is
		/// not offered that again, so nothing loops.
		/// </summary>
		public static bool StartedKeepingMemory => ChimeraEngine.Instance.ce_started_keeping_memory() != 0;

		/// <summary>Whether starting again could help here (not on macOS).</summary>
		public static bool CanRestartKeepingMemory => ChimeraEngine.Instance.ce_can_restart_keeping_memory() != 0;

		/// <summary>
		/// Whether the last session open on this thread failed because the memory
		/// its core must have is held by something else in this process, and the
		/// range; its error said what holds it.
		/// </summary>
		public static bool OpenFailedForMemory(out ulong start, out ulong size)
		{
			start = 0;
			size = 0;
			return ChimeraEngine.Instance.ce_open_failed_for_memory(ref start, ref size) != 0;
		}

		/// <summary>
		/// Starts this program again with the range kept in it from its first
		/// moment, the arguments given, and does not wait. False with the reason
		/// in <paramref name="why"/> when it did not start.
		/// </summary>
		public static bool RestartKeepingMemory(ulong start, ulong size, IReadOnlyList<string> args, out string why)
		{
			var answer = Marshal.AllocHGlobal(1024);
			try
			{
				Marshal.WriteByte(answer, 0);
				var started = false;
				Call(args, list =>
				{
					var exitCode = 0;
					started = ChimeraEngine.Instance.ce_restart_keeping_memory(start, size, list, args.Count, 0, ref exitCode,
						answer, 1024) != 0;
				});
				why = ChimeraEngine.PtrToStringUtf8(answer) ?? "";
				return started;
			}
			finally
			{
				Marshal.FreeHGlobal(answer);
			}
		}

		/// <summary>Keeps one range now ("start-end", as on the command line).</summary>
		public static bool KeepRange(string range, out string why)
		{
			var dash = range.IndexOf('-');
			if (dash <= 0 || !ulong.TryParse(range[..dash], System.Globalization.NumberStyles.HexNumber, null, out var start)
				|| !ulong.TryParse(range[(dash + 1)..], System.Globalization.NumberStyles.HexNumber, null, out var end)
				|| end <= start)
			{
				why = $"{range} is not a range; a range is <start>-<end>, as 0x3f0000-0x7ffe0000";
				return false;
			}
			var answer = Marshal.AllocHGlobal(1024);
			try
			{
				Marshal.WriteByte(answer, 0);
				var kept = ChimeraEngine.Instance.ce_keep_address_range(start, end - start, answer, 1024) != 0;
				why = kept ? "" : ChimeraEngine.PtrToStringUtf8(answer) ?? "";
				return kept;
			}
			finally
			{
				Marshal.FreeHGlobal(answer);
			}
		}

		private static void Call(IReadOnlyList<string> values, Action<IntPtr[]> call)
		{
			var pointers = new IntPtr[values.Count];
			try
			{
				for (var i = 0; i < values.Count; i++)
				{
					var bytes = Encoding.UTF8.GetBytes(values[i]);
					var p = Marshal.AllocHGlobal(bytes.Length + 1);
					pointers[i] = p;
					Marshal.Copy(bytes, 0, p, bytes.Length);
					Marshal.WriteByte(p, bytes.Length, 0);
				}
				call(pointers);
			}
			finally
			{
				foreach (var p in pointers)
				{
					if (p != IntPtr.Zero) Marshal.FreeHGlobal(p);
				}
			}
		}
	}
}
