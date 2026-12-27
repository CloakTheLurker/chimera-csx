#nullable enable

using System;

namespace Chimera.Emulation.Common.Engine
{
	/// <summary>
	/// The MCP server (docs/mcp-server.md): the way an AI agent's program uses the
	/// machine Chimera has open. All of it is the engine's (engine.h, ce_mcp_*);
	/// this only gives the calls C# names. The frontend's part is small: start and
	/// stop it when a person asks, and once per pass of the main loop let the
	/// engine run the calls that wait (<see cref="Pending"/>, <see cref="Service"/>).
	/// </summary>
	public static class EngineMcp
	{
		public enum ServerState
		{
			Stopped = 0,
			/// <summary>started; no agent's program is connected</summary>
			Waiting = 1,
			Connected = 2,
		}

		[System.Runtime.InteropServices.UnmanagedFunctionPointer(System.Runtime.InteropServices.CallingConvention.Cdecl)]
		private delegate void McpCallCame(IntPtr context);

		// the delegate must outlive the call it was handed to: the engine calls it from its own thread
		private static readonly McpCallCame WakeCallback = _ => WakePending = true;

		/// <summary>A call came in since the loop last looked (issue 731). Set on the server's thread; read and cleared on the loop's.</summary>
		public static volatile bool WakePending;

		/// <summary>Starts the server. False with the engine's reason when it cannot be started.</summary>
		public static bool Start(out string error)
		{
			var reason = IntPtr.Zero;
			var ok = ChimeraEngine.Instance.ce_mcp_start(ref reason) is not 0;
			error = ok ? "" : ChimeraEngine.PtrToStringUtf8(reason) ?? "the server could not be started";
			if (ok)
			{
				// a call coming in wakes this window (issue 731): in upstream's window that ends the loop's
				// wait at once; here the loop already looks every pass, so the flag is the record of the wake
				WakePending = false;
				ChimeraEngine.Instance.ce_mcp_on_call(System.Runtime.InteropServices.Marshal.GetFunctionPointerForDelegate(WakeCallback), IntPtr.Zero);
			}
			return ok;
		}

		public static void Stop()
		{
			ChimeraEngine.Instance.ce_mcp_on_call(IntPtr.Zero, IntPtr.Zero);
			ChimeraEngine.Instance.ce_mcp_stop();
			WakePending = false;
		}

		/// <summary>A name for this program's pipe (ce_mcp_name); null for none. Takes effect at the next start.</summary>
		public static void SetName(string? name) => ChimeraEngine.Instance.ce_mcp_name(name);

		public static ServerState State => (ServerState) ChimeraEngine.Instance.ce_mcp_state();

		/// <summary>The name and version the agent's program gave; "" when none is connected.</summary>
		public static string Client => ChimeraEngine.PtrToStringUtf8(ChimeraEngine.Instance.ce_mcp_client()) ?? "";

		/// <summary>
		/// The build of the chimera-mcp the agent started: "" when none is connected, "older" for one
		/// from before 2026-11-12, which does not say (issue 571).
		/// </summary>
		public static string ClientBuild => ChimeraEngine.PtrToStringUtf8(ChimeraEngine.Instance.ce_mcp_client_build()) ?? "";

		/// <summary>Where the connected chimera-mcp says it is; "" when it did not say.</summary>
		public static string ClientProgram => ChimeraEngine.PtrToStringUtf8(ChimeraEngine.Instance.ce_mcp_client_program()) ?? "";

		/// <summary>Whether the connected chimera-mcp is this Chimera's build.</summary>
		public static bool SameBuild => ChimeraEngine.Instance.ce_mcp_client_same_build() is not 0;

		/// <summary>
		/// Where this Chimera's own chimera-mcp is (Tools &gt; MCP Server... shows the same path): named
		/// to an agent whose chimera-mcp is from another build (issue 571).
		/// </summary>
		public static void SetProgram(string? path) => ChimeraEngine.Instance.ce_mcp_program(path);

		/// <summary>The path last set with <see cref="SetProgram"/>; "" when none was set.</summary>
		public static string ProgramPath => ChimeraEngine.PtrToStringUtf8(ChimeraEngine.Instance.ce_mcp_program_path()) ?? "";

		/// <summary>
		/// When the connected chimera-mcp is from another build (issue 876), the JSON object naming both builds,
		/// the matching and connected paths, and the exact missing/extra tools; "" when none is connected or
		/// the builds match.
		/// </summary>
		public static string ClientMismatchJson => ChimeraEngine.PtrToStringUtf8(ChimeraEngine.Instance.ce_mcp_client_mismatch()) ?? "";

		/// <summary>The pipe's name (Windows) or folder (Linux).</summary>
		public static string Endpoint => ChimeraEngine.PtrToStringUtf8(ChimeraEngine.Instance.ce_mcp_endpoint()) ?? "";

		/// <summary>Whether the agent may change the movie or the machine. Off at every start.</summary>
		public static bool ChangesAllowed
		{
			get => ChimeraEngine.Instance.ce_mcp_changes_allowed() is not 0;
			set => ChimeraEngine.Instance.ce_mcp_allow_changes(value ? 1 : 0);
		}

		/// <summary>One tool as Tools &gt; MCP Server... &gt; Choose Tools... shows it (issue 732).</summary>
		public sealed record Tool(string Name, string Group, bool Changes, bool On);

		/// <summary>
		/// Every tool a window runs, in the order the window groups them, each with the area of Chimera
		/// it belongs to, whether it changes anything, and whether the agent may use it.
		/// </summary>
		public static System.Collections.Generic.IReadOnlyList<Tool> Tools()
		{
			var json = ChimeraEngine.PtrToStringUtf8(ChimeraEngine.Instance.ce_mcp_tools()) ?? "[]";
			System.Collections.Generic.List<Tool> tools = [];
			foreach (var item in Newtonsoft.Json.Linq.JArray.Parse(json))
			{
				tools.Add(new Tool(
					(string?) item["name"] ?? "",
					(string?) item["group"] ?? "other",
					(bool?) item["changes"] ?? false,
					(bool?) item["on"] ?? true));
			}
			return tools;
		}

		/// <summary>
		/// The tools the agent may not use, by name. One that is off is not listed to the agent's program,
		/// and a call of it is refused with where to turn it on. An agent connected now is told that the
		/// list changed, and asks for it again (issue 732).
		/// </summary>
		public static void SetToolsOff(System.Collections.Generic.IEnumerable<string> names)
			=> ChimeraEngine.Instance.ce_mcp_tools_off(string.Join(",", names));

		/// <summary>True when a call waits to be run. Cheap enough to ask on every pass of the loop.</summary>
		public static bool Pending => ChimeraEngine.Instance.ce_mcp_pending() is not 0;

		/// <summary>
		/// Has the engine run the calls that wait, on the thread that runs the machine. Returns false
		/// when nothing waits any more, or true with a call only the frontend can run: answer it with
		/// <see cref="Answer"/> and call this again.
		/// </summary>
		/// <param name="session">the open machine's handle, or zero</param>
		/// <param name="log">the movie's input log handle, or zero</param>
		/// <param name="hostStatusJson">a JSON object of what only the frontend knows, for the status tool</param>
		public static bool Service(IntPtr session, IntPtr log, string? hostStatusJson,
			out ulong id, out string tool, out string arguments)
		{
			id = 0;
			IntPtr toolPtr = IntPtr.Zero, argumentsPtr = IntPtr.Zero;
			var handed = ChimeraEngine.Instance.ce_mcp_service(session, log, hostStatusJson, ref id, ref toolPtr, ref argumentsPtr) is not 0;
			tool = handed ? ChimeraEngine.PtrToStringUtf8(toolPtr) ?? "" : "";
			arguments = handed ? ChimeraEngine.PtrToStringUtf8(argumentsPtr) ?? "{}" : "{}";
			return handed;
		}

		/// <summary>
		/// Answers a call <see cref="Service"/> handed over. <paramref name="session"/> is the open machine as it
		/// is now, or zero: the engine reads the values the agent asked to watch from it.
		/// </summary>
		public static void Answer(IntPtr session, ulong id, string text, bool isError)
			=> ChimeraEngine.Instance.ce_mcp_answer(session, id, text, isError ? 1 : 0);

		/// <summary>
		/// Whether the agent's program cancelled a call the window is running (issue 693). Such a call
		/// stops where it is: what moves the machine asks between frames, then answers as usual, and the
		/// engine words the answer and keeps it in the log.
		/// </summary>
		public static bool Cancelled(ulong id) => ChimeraEngine.Instance.ce_mcp_cancelled(id) is not 0;

		/// <summary>
		/// Answers a screenshot with layers "with_lua": the window's picture as a PNG, with the facts that go
		/// beside it (its size and the padding on each side). A null picture refuses, saying no window is shown.
		/// </summary>
		public static void AnswerPicture(ulong id, byte[]? png, string factsJson)
		{
			if (png is null || png.Length is 0)
			{
				ChimeraEngine.Instance.ce_mcp_answer_picture(id, IntPtr.Zero, 0, factsJson);
				return;
			}
			var held = System.Runtime.InteropServices.GCHandle.Alloc(png, System.Runtime.InteropServices.GCHandleType.Pinned);
			try
			{
				ChimeraEngine.Instance.ce_mcp_answer_picture(id, held.AddrOfPinnedObject(), (ulong) png.Length, factsJson);
			}
			finally
			{
				held.Free();
			}
		}

		/// <summary>Where Chimera finds core packages, for list_cores and describe_core.</summary>
		public static void SetCoresFolders(System.Collections.Generic.IEnumerable<string> folders)
			=> ChimeraEngine.Instance.ce_mcp_cores_folders(Newtonsoft.Json.JsonConvert.SerializeObject(folders));

		/// <summary>
		/// capture_series: the machine is on a frame of the call's plan, and the engine takes its picture, which
		/// goes with the call's answer. False with the engine's reason when it could not.
		/// </summary>
		public static bool Capture(IntPtr session, ulong id, long frame, out string error)
		{
			var reason = IntPtr.Zero;
			var ok = ChimeraEngine.Instance.ce_mcp_capture(session, id, frame, ref reason) is not 0;
			error = ok ? "" : ChimeraEngine.PtrToStringUtf8(reason) ?? "the picture could not be taken";
			return ok;
		}

		/// <summary>
		/// advance_until: gives the engine the tool's arguments, which say what to read and what to compare it
		/// with. False with the engine's reason when it cannot be understood or read.
		/// </summary>
		public static bool SetCondition(IntPtr session, string argumentsJson, out string error)
		{
			var reason = IntPtr.Zero;
			var ok = ChimeraEngine.Instance.ce_mcp_condition_set(session, argumentsJson, ref reason) is not 0;
			error = ok ? "" : ChimeraEngine.PtrToStringUtf8(reason) ?? "the condition was not understood";
			return ok;
		}

		/// <summary>Whether the condition is met on the frame the machine is on now. Asked after each frame played.</summary>
		public static bool ConditionMet(IntPtr session) => ChimeraEngine.Instance.ce_mcp_condition_met(session) is 1;

		/// <summary>
		/// search_steps (issue 571): one search_filter on the agent's search with the step's
		/// arguments, on the frame the machine is on now. True with that step's answer (a JSON
		/// object with its frame); false with why, naming the step and the frame.
		/// </summary>
		public static bool SearchStep(IntPtr session, int step, string argumentsJson, out string answer)
		{
			var ok = ChimeraEngine.Instance.ce_mcp_search_step(session, step, argumentsJson, out var said) is 1;
			answer = ChimeraEngine.PtrToStringUtf8(said) ?? "";
			return ok;
		}

		/// <summary>
		/// diff_memory (issue 571): phase 0 on frame_a keeps the range the arguments name,
		/// phase 1 on frame_b answers the bytes that changed. True with the answer's text;
		/// false with why.
		/// </summary>
		public static bool DiffMemory(IntPtr session, int phase, string argumentsJson, out string answer)
		{
			var ok = ChimeraEngine.Instance.ce_mcp_diff_memory(session, phase, argumentsJson, out var said) is 1;
			answer = ChimeraEngine.PtrToStringUtf8(said) ?? "";
			return ok;
		}

		/// <summary>One of the engine's freezes (issue 571): a memory freeze's domain index, or a property freeze's (-1 for a memory freeze).</summary>
		public sealed record FreezeInfo(int Domain, long Address, int Size, bool BigEndian, ulong Value, int CompareKind, ulong Compare, int Property, uint Element, string Text);

		/// <summary>How many freezes the engine holds on this session (issue 571).</summary>
		public static int FreezeCount(IntPtr session) => ChimeraEngine.Instance.ce_session_freeze_count(session);

		/// <summary>Whether freeze <paramref name="index"/> is on.</summary>
		public static bool FreezeEnabled(IntPtr session, int index) => ChimeraEngine.Instance.ce_session_freeze_enabled(session, index) is 1;

		/// <summary>Moves on with every change to the freezes, whoever made it (issue 571).</summary>
		public static ulong FreezeChanges(IntPtr session) => ChimeraEngine.Instance.ce_session_freeze_changes(session);

		/// <summary>What freeze <paramref name="index"/> holds, or null when there is none (issue 571).</summary>
		public static FreezeInfo? FreezeAt(IntPtr session, int index)
		{
			if (ChimeraEngine.Instance.ce_session_freeze_info(session, index, out var domain, out var address, out var size, out var bigEndian, out var value, out var compareKind, out var compare, out var property, out var element, out var text) is 0)
			{
				return null;
			}
			return new(domain, address, size, bigEndian is not 0, value, compareKind, compare, property, element, ChimeraEngine.PtrToStringUtf8(text) ?? "");
		}

		/// <summary>Holds a memory value on the engine's list (issue 571); its index, or -1 when refused.</summary>
		public static int Freeze(IntPtr session, int domain, long address, int size, bool bigEndian, ulong value, int compareKind, ulong compare)
			=> ChimeraEngine.Instance.ce_session_freeze(session, domain, address, size, bigEndian ? 1 : 0, value, compareKind, compare);

		/// <summary>Holds a property's text on the engine's list (issue 571); its index, or -1 when refused.</summary>
		public static int FreezeProperty(IntPtr session, int property, uint element, string text)
			=> ChimeraEngine.Instance.ce_session_freeze_property(session, property, element, text);

		/// <summary>Lets go of every freeze on the engine's list (issue 571).</summary>
		public static void UnfreezeAll(IntPtr session) => ChimeraEngine.Instance.ce_session_unfreeze_all(session);

		/// <summary>Switches a freeze on the engine's list on or off (issue 571).</summary>
		public static void FreezeEnable(IntPtr session, int index, bool on) => ChimeraEngine.Instance.ce_session_freeze_enable(session, index, on ? 1 : 0);

		/// <summary>A memory domain's name on this session; "" for no such domain (issue 571).</summary>
		public static string DomainName(IntPtr session, int domain)
			=> ChimeraEngine.PtrToStringUtf8(ChimeraEngine.Instance.ce_session_domain_name(session, domain)) ?? "";

		/// <summary>How many memory domains this session has (issue 571).</summary>
		public static int DomainCount(IntPtr session) => ChimeraEngine.Instance.ce_session_domain_count(session);

		/// <summary>The session's game property table as JSON (issue 571).</summary>
		public static string PropertyTable(IntPtr session)
			=> ChimeraEngine.PtrToStringUtf8(ChimeraEngine.Instance.ce_session_property_table(session)) ?? "";

		/// <summary>"Name" or "Name[3]": the property's index and the element, or -1 (issue 571).</summary>
		public static int PropertyFind(IntPtr session, string name, out uint element)
			=> ChimeraEngine.Instance.ce_session_property_find(session, name, out element);

		/// <summary>How many log lines were ever written; the engine keeps the last 5000.</summary>
		public static ulong LogTotal => ChimeraEngine.Instance.ce_mcp_log_total();

		/// <summary>Log line <paramref name="index"/> (0 is the first ever written); "" for one no longer kept.</summary>
		public static string LogLine(ulong index) => ChimeraEngine.PtrToStringUtf8(ChimeraEngine.Instance.ce_mcp_log_line(index)) ?? "";
	}
}
