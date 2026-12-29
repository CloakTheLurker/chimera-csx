#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Chimera.Client.Common
{
	/// <summary>
	/// What the MCP server's tools need of the window that holds the movie (TAStudio): the
	/// things that are not the movie's own, because a person must see them happen - the
	/// playback position moving, a branch appearing in the Branches box.
	/// </summary>
	public interface IMcpWindow
	{
		/// <summary>The frame the machine is on.</summary>
		int Frame { get; }

		/// <summary>Starts moving the playback position to a frame; it arrives some passes of the main loop later.</summary>
		void SeekTo(int frame);

		/// <summary>As <see cref="SeekTo(int)"/>, for a seek extend reached by adding frames: the movie's length before them, said in the answer (issue 571).</summary>
		void SeekTo(int frame, int lengthBefore);

		/// <summary>Saves a branch as the Branches box does and gives it a note. Its number, counted from 1.</summary>
		int SaveBranch(string note);

		/// <summary>Loads the branch of that number, counted from 1, as the Branches box does.</summary>
		void LoadBranch(int number);

		/// <summary>
		/// advance_until: has the engine take the condition from the tool's arguments. False with the
		/// reason when it is not understood or the value cannot be read.
		/// </summary>
		bool SetCondition(string argumentsJson, out string why);

		/// <summary>Whether that condition is met on the frame the machine is on.</summary>
		bool ConditionMet { get; }

		/// <summary>Starts playing forward to a frame, to stop earlier when the condition is met.</summary>
		void PlayUntil(int frame);

		/// <summary>
		/// run_lua with frames: lets the machine play up to this many frames from where it is - never past the
		/// movie's end - and stops it. Unlike <see cref="PlayUntil"/>, this is a playback, not a seek: the Lua
		/// Console and the other tools run on every frame, so a script waiting for a frame is resumed on each.
		/// The call is answered once it stops.
		/// </summary>
		void PlayFrames(int frames);

		/// <summary>
		/// lua_input with frames (issue 876): the same playback as <see cref="PlayFrames"/>, answered as its
		/// own call when it stops (the tapped input is released first).
		/// </summary>
		void PlayFramesForLuaInput(int frames);

		/// <summary>
		/// capture_series: plays the movie to each of these frames in turn, and on each has the engine take its
		/// picture. The call is answered after the last (<see cref="McpHostTools.PicturesAnswer"/>).
		/// </summary>
		void TakePictures(IReadOnlyList<int> frames);
	}

	/// <summary>
	/// What the MCP server's tools need of Chimera's main window, with or without a project open:
	/// pausing and running the machine, saving and closing the project, and where things are kept.
	/// </summary>
	public interface IMcpChimera
	{
		/// <summary>The frame the machine is on, or -1 when no machine is open.</summary>
		int Frame { get; }

		bool Paused { get; }

		void Pause();

		void Resume();

		/// <summary>What server_info answers: this build and the folders it uses.</summary>
		JObject ServerInfo();

		/// <summary>The folder a project saved by a relative path goes in: the Movies folder.</summary>
		string ProjectsFolder { get; }

		/// <summary>Saves the open project to that file, as File &gt; Save Project As does once a file is chosen. Null when saved, else why not.</summary>
		string? SaveProject(string path);

		/// <summary>Closes the open project and its machine without asking anything. Null when closed, else why not.</summary>
		string? CloseProject();

		/// <summary>create_project: a project made as the New Project wizard makes it, from these answers, and opened.</summary>
		McpProjectMade CreateProject(McpProjectRequest request);

		/// <summary>Every Lua function, as the Lua Console documents them; null when Lua cannot run here.</summary>
		IReadOnlyList<LibraryFunction>? LuaFunctions();

		/// <summary>
		/// run_lua: code run as a line typed into the Lua Console is; what it returned, the error it raised, and what
		/// the console printed. Code still running after <paramref name="seconds"/> is stopped.
		/// </summary>
		(object[] Results, string? Error, string Output) RunLua(string code, double seconds);

		/// <summary>lua_script: a script file started in the Lua Console, or stopped; whether it runs now, the error it failed to start on, and what the console printed.</summary>
		(bool Running, string? Error, string Output) LuaScript(string path, bool stop);

		/// <summary>lua_console: what the Lua Console printed from a numbered line on, whoever wrote it.</summary>
		McpLuaConsolePage LuaConsole(long since, int limit);

		/// <summary>lua_scripts: the scripts in the Lua Console's list with their state and the error each last stopped on.</summary>
		IReadOnlyList<McpLuaScript> LuaScripts();

		/// <summary>
		/// run_lua with frames: the code started as a script that may wait for frames, where the person sees it.
		/// Whether it still waits, what it returned if it ended at once, the error it stopped on, and what the
		/// console printed.
		/// </summary>
		(bool Waiting, object[] Results, string? Error, string Output) StartLuaFrames(string code, double seconds);

		/// <summary>
		/// run_lua with frames, once they are played: whether the code ended by itself, what it returned, the error
		/// it stopped on, and what the console printed. Code still waiting for a frame is stopped.
		/// </summary>
		(bool Ended, object[] Results, string? Error, string Output) FinishLuaFrames();

		/// <summary>
		/// run_lua inside a script (issue 876): the code run with that script's locals and upvalues as its
		/// environment; what it returned, the error it raised (the script itself untouched), and printed.
		/// </summary>
		(object[] Results, string? Error, string Output) RunLuaInScript(string script, string code, double seconds);

		/// <summary>
		/// run_lua inside a script, across frames (issue 876): the code started as a script that may wait
		/// for frames, with the target script's locals as its environment. Whether it still waits, what it
		/// returned if it ended, the error it stopped on, and what the console printed.
		/// </summary>
		(bool Waiting, object[] Results, string? Error, string Output) StartLuaFramesInScript(string script, string code, double seconds);

		/// <summary>lua_input (issue 876): the virtual host input an agent holds for Lua scripts, merged over
		/// the real host state by the input API and cleared when the server stops or its client disconnects.</summary>
		AgentHostInput AgentInput { get; }

		/// <summary>lua_input's effective pointer in game pixels: the agent overlay's while it is active,
		/// else the window's real mouse as input.getmouse() reports it (the seed a first mouse call starts from).</summary>
		(long X, long Y, long Buttons, long Wheel, bool AgentActive) AgentMouseState();

		/// <summary>The host keys held now, real and agent's together, as input.get() names them.</summary>
		IReadOnlyList<string> HeldHostKeys();

		/// <summary>lua_input while paused: one emu.yield() pass of the paused scripts.</summary>
		void YieldTurnForAgent();

		/// <summary>What the Lua Console printed since the agent last asked.</summary>
		string TakeLuaOutput();
	}

	/// <summary>One script in the Lua Console's list, as lua_scripts says it (issue 571).</summary>
	public sealed class McpLuaScript
	{
		public string Name { get; init; } = "";

		public string Path { get; init; } = "";

		/// <summary>running, paused or stopped.</summary>
		public string State { get; init; } = "stopped";

		/// <summary>The error it last stopped on, with its line, or null for none.</summary>
		public string? LastError { get; init; }
	}

	/// <summary>What the Lua Console printed over a range of its numbered lines, as lua_console says it (issue 571).</summary>
	public sealed class McpLuaConsolePage
	{
		/// <summary>The number of the first line in <see cref="Lines"/>.</summary>
		public long First { get; init; }

		public IReadOnlyList<string> Lines { get; init; } = [ ];

		/// <summary>The line to ask from next.</summary>
		public long Next { get; init; }

		/// <summary>How many lines were ever written.</summary>
		public long Total { get; init; }

		/// <summary>How many lines the console no longer keeps, before <see cref="First"/>.</summary>
		public long Dropped { get; init; }
	}

	/// <summary>What an agent's create_project asks for (docs/mcp-server.md).</summary>
	public sealed class McpProjectRequest
	{
		public string Core { get; init; } = "";

		public string? System { get; init; }

		/// <summary>Files by slot.</summary>
		public IReadOnlyList<(string Slot, string Path)> Files { get; init; } = [ ];

		/// <summary>Files with no slot named: each goes where its kind of file goes.</summary>
		public IReadOnlyList<string> Games { get; init; } = [ ];

		public IReadOnlyDictionary<string, object> Settings { get; init; } = new Dictionary<string, object>();

		/// <summary>Firmware files by id.</summary>
		public IReadOnlyList<(string Id, string Path)> Firmware { get; init; } = [ ];

		/// <summary>A folder to look for firmware in, beside where Chimera looks.</summary>
		public string? FirmwareFolder { get; init; }

		/// <summary>The open project may lose changes that are not saved.</summary>
		public bool DiscardUnsaved { get; init; }
	}

	/// <summary>What create_project made: the project opened, or why not.</summary>
	public sealed class McpProjectMade
	{
		/// <summary>What the agent is told of the project opened; null when none was.</summary>
		public JObject? Opened { get; init; }

		public string? Refusal { get; init; }

		/// <summary>When firmware was missing: each file, with the files that would do; and where it was looked for.</summary>
		public JArray? Missing { get; init; }

		public JArray? Searched { get; init; }
	}

	/// <summary>
	/// The MCP server's tools that the frontend runs (docs/mcp-server.md). The engine runs
	/// every tool that needs only the machine; the ones here need what the frontend holds -
	/// the open movie with its branches, markers and undo history - and are handed over by
	/// the engine (EngineMcp.Service). Every change goes through the calls TAStudio itself
	/// uses, so it shows in the piano roll and is a step in the undo history.
	/// What an edit MEANS is not decided here: the engine checks set_input, set_buttons,
	/// insert_frames and delete_frames against the movie and the machine's controls and hands
	/// over a plain step - these lines from this frame, this many frames inserted or deleted -
	/// with the name the step has in the undo history. This only applies it.
	/// Each tool returns the text for the agent, JSON by convention.
	/// </summary>
	public static class McpHostTools
	{
		public const string NoMovie = "No project is open in Chimera.";

		private const string NoChimera = "Chimera's main window cannot be asked.";

		/// <summary>What a project file is called.</summary>
		private const string ProjectExtension = ".chimeraProject";

		/// <summary>The most frames one call may write, which keeps a slip of the agent's small.</summary>
		private const int MostFrames = 100000;

		/// <summary>
		/// Runs one tool. <paramref name="isError"/> is true when the text is a refusal. Null is
		/// returned for the two tools whose answer comes later, once the window has stopped moving:
		/// seek (answered with <see cref="SeekAnswer"/>) and advance_until (<see cref="UntilAnswer"/>).
		/// </summary>
		/// <param name="movie">the open project's movie, or null when none is open</param>
		/// <param name="window">the window that holds it, or null when there is none</param>
		/// <param name="chimera">Chimera's main window, for the tools that do not need a project; null in a test that has none</param>
		public static string? Run(ITasMovie? movie, IMcpWindow? window, string tool, string argumentsJson, out bool isError, IMcpChimera? chimera = null)
		{
			isError = false;
			if (tool is "keep_work") return KeepWork(movie, window, out isError);
			JObject arguments;
			try
			{
				arguments = JObject.Parse(argumentsJson);
			}
			catch (JsonException)
			{
				return Refuse("The arguments are not a JSON object.", out isError);
			}
			// the tools of the main window: they need no project, or only the project as a file
			switch (tool)
			{
				case "server_info":
					return chimera is null ? Refuse(NoChimera, out isError) : chimera.ServerInfo().ToString(Formatting.None);
				case "pause":
					return PauseOrResume(chimera, pause: true, out isError);
				case "resume":
					return PauseOrResume(chimera, pause: false, out isError);
				case "save_project":
					return SaveProject(movie, chimera, arguments, out isError);
				case "close_tastudio":
					return CloseProject(movie, chimera, arguments, out isError);
				case "create_project":
					return CreateProject(movie, chimera, arguments, out isError);
				case "lua_functions":
					return LuaFunctions(chimera, arguments, out isError);
				case "run_lua":
					return RunLua(chimera, movie, window, arguments, out isError);
				case "lua_input":
					return LuaInput(chimera, movie, window, arguments, out isError);
				case "lua_script":
					return LuaScript(chimera, arguments, out isError);
				case "lua_console":
					return LuaConsole(chimera, arguments, out isError);
				case "lua_scripts":
					return LuaScripts(chimera, out isError);
			}
			if (movie is null) return Refuse(NoMovie, out isError);
			try
			{
				switch (tool)
				{
					case "list_markers":
						return ListMarkers(movie);
					case "list_branches":
						return ListBranches(movie);
					case "set_input":
						return SetLines(movie, arguments, out isError);
					case "insert_frames":
						return InsertFrames(movie, arguments, out isError);
					case "delete_frames":
						return DeleteFrames(movie, arguments, out isError);
					case "undo":
						return Undo(movie, out isError);
					case "add_marker":
						return AddMarker(movie, arguments, out isError);
					case "seek":
						return Seek(movie, window, arguments, out isError);
					case "advance_until":
						return AdvanceUntil(movie, window, arguments, argumentsJson, out isError);
					case "capture_series":
						return CaptureSeries(movie, window, arguments, out isError);
					case "save_branch":
						return SaveBranch(window, arguments, out isError);
					case "load_branch":
						return LoadBranch(movie, window, arguments, out isError);
					default:
						return Refuse($"Chimera does not run the tool '{tool}' yet.", out isError);
				}
			}
			finally
			{
				// whatever happened, the next edit made by hand is a step of its own
				movie.ChangeLog.EndBatch();
			}
		}

		private static string PauseOrResume(IMcpChimera? chimera, bool pause, out bool isError)
		{
			isError = false;
			if (chimera is null) return Refuse(NoChimera, out isError);
			if (chimera.Frame < 0) return Refuse(NoMovie, out isError);
			if (pause) chimera.Pause();
			else chimera.Resume();
			return new JObject { ["paused"] = chimera.Paused, ["frame"] = chimera.Frame }.ToString(Formatting.None);
		}

		/// <summary>
		/// save_project: where it was saved or opened, or the path given - which is not a file already there
		/// unless 'overwrite' says so, since nothing asks. A relative path is in the Movies folder, and a
		/// path without the project extension gets it.
		/// </summary>
		private static string SaveProject(ITasMovie? movie, IMcpChimera? chimera, JObject arguments, out bool isError)
		{
			isError = false;
			if (chimera is null) return Refuse(NoChimera, out isError);
			if (movie is null) return Refuse(NoMovie, out isError);
			var own = string.IsNullOrEmpty(movie.Filename) ? null : Path.GetFullPath(movie.Filename);
			string path;
			if (arguments["path"] is { Type: JTokenType.String } given && ((string) given!).Trim() is { Length: not 0 } asked)
			{
				if (!asked.EndsWith(ProjectExtension, StringComparison.OrdinalIgnoreCase)) asked += ProjectExtension;
				try
				{
					path = Path.GetFullPath(Path.IsPathRooted(asked) ? asked : Path.Combine(chimera.ProjectsFolder, asked));
				}
				catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
				{
					return Refuse($"'{asked}' is not a path a file can have: {ex.Message}", out isError);
				}
			}
			else if (own is not null && File.Exists(own))
			{
				path = own;
			}
			else
			{
				return Refuse("This project has not been saved yet: give 'path'.", out isError);
			}
			var overwrite = arguments["overwrite"] is { Type: JTokenType.Boolean } flag && (bool) flag!;
			if (!overwrite && !string.Equals(path, own, StringComparison.OrdinalIgnoreCase) && File.Exists(path))
			{
				return Refuse($"A file is already at '{path}', so the project was not saved. Give overwrite: true to replace it.", out isError);
			}
			if (Path.GetDirectoryName(path) is { } folder && !Directory.Exists(folder))
			{
				return Refuse($"The folder '{folder}' does not exist, so the project was not saved.", out isError);
			}
			if (chimera.SaveProject(path) is { } failed) return Refuse($"The project was not saved: {failed}", out isError);
			return new JObject
			{
				["saved"] = path,
				["movie_length"] = movie.InputLogLength,
				["unsaved_changes"] = movie.Changes,
			}.ToString(Formatting.None);
		}

		/// <summary>close_tastudio: a project with unsaved changes is closed only when the agent says they may be lost.</summary>
		private static string CloseProject(ITasMovie? movie, IMcpChimera? chimera, JObject arguments, out bool isError)
		{
			isError = false;
			if (chimera is null) return Refuse(NoChimera, out isError);
			if (movie is null) return Refuse(NoMovie, out isError);
			var discard = arguments["discard_unsaved"] is { Type: JTokenType.Boolean } flag && (bool) flag!;
			var lost = movie.Changes;
			if (lost && !discard)
			{
				return Refuse("The project has changes that are not saved, so it was not closed. Save it with save_project, "
					+ "or give discard_unsaved: true to close it without them.", out isError);
			}
			// what is thrown away is thrown away here, so closing asks nothing
			if (lost) movie.ClearChanges();
			if (chimera.CloseProject() is { } failed) return Refuse($"The project was not closed: {failed}", out isError);
			JObject closed = new() { ["closed"] = true, ["machine_open"] = chimera.Frame >= 0 };
			if (lost) closed["note"] = "The changes that were not saved are lost.";
			return closed.ToString(Formatting.None);
		}

		/// <summary>
		/// create_project: the agent's answers read and handed to the window, which makes the project as its
		/// New Project wizard does. A project open with changes that are not saved stays, unless the agent said
		/// they may be lost. Missing firmware is an answer of its own: what is missing, and where it was looked for.
		/// </summary>
		private static string CreateProject(ITasMovie? movie, IMcpChimera? chimera, JObject arguments, out bool isError)
		{
			isError = false;
			if (chimera is null) return Refuse(NoChimera, out isError);
			if (arguments["core"] is not { Type: JTokenType.String } core || ((string) core!).Trim().Length is 0)
			{
				return Refuse("Give 'core': a core's name or file, as list_cores gives them.", out isError);
			}
			var discard = arguments["discard_unsaved"] is { Type: JTokenType.Boolean } flag && (bool) flag!;
			if (movie is { Changes: true } && !discard)
			{
				return Refuse("The project open now has changes that are not saved, so no other was made. Save it with "
					+ "save_project, or give discard_unsaved: true to let them go.", out isError);
			}
			List<(string, string)> files = new();
			if (arguments["files"] is { } slots)
			{
				if (slots is not JObject bySlot || bySlot.Properties().Any(static p => p.Value is not JArray list || list.Any(static f => f.Type is not JTokenType.String)))
				{
					return Refuse("'files' is an object from slots to lists of paths, such as {\"rom\": [\"game.nes\"]}.", out isError);
				}
				foreach (var slot in bySlot.Properties()) files.AddRange(((JArray) slot.Value).Select(f => (slot.Name, (string) f!)));
			}
			List<string> games = new();
			switch (arguments["game"])
			{
				case null:
					break;
				case { Type: JTokenType.String } one:
					games.Add((string) one!);
					break;
				case JArray list when list.All(static g => g.Type is JTokenType.String):
					games.AddRange(list.Select(static g => (string) g!));
					break;
				default:
					return Refuse("'game' is a path, or a list of paths.", out isError);
			}
			Dictionary<string, object> settings = new();
			if (arguments["settings"] is { } given)
			{
				if (given is not JObject values || values.Properties().Any(static p => p.Value is not JValue { Value: not null }))
				{
					return Refuse("'settings' is an object from settings' names to their values.", out isError);
				}
				foreach (var pair in values.Properties()) settings[pair.Name] = ((JValue) pair.Value).Value!;
			}
			List<(string, string)> firmware = new();
			if (arguments["firmware"] is { } byId)
			{
				if (byId is not JObject ids || ids.Properties().Any(static p => p.Value.Type is not JTokenType.String))
				{
					return Refuse("'firmware' is an object from firmware ids to paths.", out isError);
				}
				firmware.AddRange(ids.Properties().Select(static p => (p.Name, (string) p.Value!)));
			}
			var folder = arguments["firmware_folder"] is { Type: JTokenType.String } dir ? (string) dir! : null;
			if (folder is not null && !Directory.Exists(folder)) return Refuse($"There is no folder at '{folder}'.", out isError);

			var made = chimera.CreateProject(new()
			{
				Core = ((string) core!).Trim(),
				System = arguments["system"] is { Type: JTokenType.String } system ? (string) system! : null,
				Files = files,
				Games = games,
				Settings = settings,
				Firmware = firmware,
				FirmwareFolder = folder,
				DiscardUnsaved = discard,
			});
			if (made.Missing is { } missing)
			{
				isError = true;
				return new JObject
				{
					["error"] = "missing_firmware",
					["message"] = made.Refusal,
					["missing"] = missing,
					["searched"] = made.Searched ?? new JArray(),
				}.ToString(Formatting.None);
			}
			if (made.Opened is null) return Refuse(made.Refusal ?? "No project was made.", out isError);
			return made.Opened.ToString(Formatting.None);
		}

		private const string NoLua = "Lua cannot run in this Chimera: its library could not be loaded.";

		/// <summary>
		/// lua_functions: the functions Chimera's Lua offers, as the Lua Console documents them, by library or by
		/// words in their names and descriptions (issue 355: every Lua function is offered through the server).
		/// </summary>
		private static string LuaFunctions(IMcpChimera? chimera, JObject arguments, out bool isError)
		{
			isError = false;
			if (chimera is null) return Refuse(NoChimera, out isError);
			if (chimera.LuaFunctions() is not { } functions) return Refuse(NoLua, out isError);
			var library = arguments["library"] is { Type: JTokenType.String } given ? (string) given! : null;
			var search = arguments["search"] is { Type: JTokenType.String } words ? (string) words! : null;
			if (!Number(arguments, "limit", 1, 1000, 200, out var limit)) return Refuse("'limit' must be between 1 and 1000.", out isError);
			var matching = functions
				.Where(f => library is null || string.Equals(f.Library, library, StringComparison.OrdinalIgnoreCase))
				.Where(f => search is null || $"{f.Library}.{f.Name} {f.Description}".IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
				.OrderBy(static f => f.Library, StringComparer.Ordinal).ThenBy(static f => f.Name, StringComparer.Ordinal)
				.ToList();
			JArray listed = new();
			foreach (var function in matching.Take(limit))
			{
				JObject item = new()
				{
					["name"] = $"{function.Library}.{function.Name}",
					["parameters"] = function.ParameterList,
					["returns"] = function.ReturnType,
					["description"] = function.Description,
				};
				if (function.Example is { Length: not 0 } example) item["example"] = example;
				if (function.IsUnavailable) item["unavailable"] = "it raises an error in every core";
				if (function.IsDeprecated) item["deprecated"] = true;
				listed.Add(item);
			}
			return new JObject
			{
				["total"] = matching.Count,
				["libraries"] = new JArray(functions.Select(static f => f.Library).Distinct().OrderBy(static l => l, StringComparer.Ordinal)),
				["functions"] = listed,
			}.ToString(Formatting.None);
		}

		/// <summary>
		/// run_lua: the code run as the Lua Console's input line runs it, which a person sees there. What it
		/// returned comes back as JSON; a table as an object, or as a list when its keys are 1 to n. Code still
		/// running after 'seconds' is stopped. With 'frames' the code runs as a script that may wait for frames,
		/// which the window plays for it; the answer comes after them (issue 571).
		/// </summary>
		private static string? RunLua(IMcpChimera? chimera, ITasMovie? movie, IMcpWindow? window, JObject arguments, out bool isError)
		{
			isError = false;
			if (chimera is null) return Refuse(NoChimera, out isError);
			if (arguments["code"] is not { Type: JTokenType.String } given || ((string) given!).Trim().Length is 0)
			{
				return Refuse("Give 'code': the Lua to run, such as \"return emu.framecount()\".", out isError);
			}
			if (chimera.LuaFunctions() is null) return Refuse(NoLua, out isError);
			var code = (string) given!;
			var seconds = 10.0;
			if (arguments["seconds"] is { } limit)
			{
				if (limit.Type is not JTokenType.Integer and not JTokenType.Float || (double) limit is < 1 or > 300)
				{
					return Refuse("'seconds' must be a number from 1 to 300.", out isError);
				}
				seconds = (double) limit;
			}
			string? scriptName = null;
			if (arguments["script"] is { Type: not JTokenType.Null } scriptToken)
			{
				if (scriptToken.Type is not JTokenType.String)
				{
					return Refuse("'script' must be a string.", out isError);
				}
				var trimmed = ((string) scriptToken).Trim();
				if (trimmed.Length > 0) scriptName = trimmed;
			}
			if (arguments["frames"] is { } asked)
			{
				if (asked.Type is not JTokenType.Integer || (long) asked is < 1 or > 600)
				{
					return Refuse("'frames' must be a whole number from 1 to 600.", out isError);
				}
				if (window is null || movie is null)
				{
					return Refuse("run_lua with 'frames' needs TAStudio open: the playback position moves.", out isError);
				}
				var frames = (int) (long) asked;
				// with frames a second a frame more, unless the agent said how long
				var allowed = arguments["seconds"] is null ? Math.Min(300, seconds + frames) : seconds;
				var (waiting, results, error, output) = scriptName is null
					? chimera.StartLuaFrames(code, allowed)
					: chimera.StartLuaFramesInScript(scriptName, code, allowed);
				if (error is not null)
				{
					isError = true;
					return new JObject { ["error"] = error, ["output"] = output }.ToString(Formatting.None);
				}
				if (!waiting) return LuaFramesAnswer(window, 0, true, results, null, output);
				var target = Math.Min(movie.InputLogLength, window.Frame + frames);
				if (target <= window.Frame)
				{
					var (ended, left, why, tail) = chimera.FinishLuaFrames();
					return LuaFramesAnswer(window, 0, ended, ended ? left : Array.Empty<object>(), why, tail);
				}
				// a playback, not a seek: the script must be resumed on every frame
				window.PlayFrames(frames);
				// answered when the frames are played: McpHostTools.LuaFramesAnswer
				return null;
			}
			var (ran, raised, printed) = scriptName is null
				? chimera.RunLua(code, seconds)
				: chimera.RunLuaInScript(scriptName, code, seconds);
			if (raised is not null)
			{
				isError = true;
				return new JObject { ["error"] = raised, ["output"] = printed }.ToString(Formatting.None);
			}
			return new JObject
			{
				["results"] = new JArray(ran.Select(static r => LuaValue(r, 0))),
				["output"] = printed,
			}.ToString(Formatting.None);
		}

		/// <summary>
		/// lua_input (upstream cf945cf2, issue 876): host keyboard and pointer input held for running Lua
		/// scripts, merged over the window's real host input where input.get(), input.getmouse() and
		/// input.get_pressed_axes() read it; game controllers are never touched. Sustained holds stay until
		/// released or cleared; a press (or mouse.click) is held across the frames played or the yield passes
		/// run, then released, so edge-triggered hotkeys see both down and up. With 'frames' the answer comes
		/// when the playback stops (<see cref="LuaInputFramesAnswer"/>).
		/// </summary>
		private static string? LuaInput(IMcpChimera? chimera, ITasMovie? movie, IMcpWindow? window, JObject arguments, out bool isError)
		{
			isError = false;
			if (chimera is null) return Refuse(NoChimera, out isError);
			if (chimera.LuaFunctions() is null) return Refuse(NoLua, out isError);

			bool ReadKeys(string field, List<string> into)
			{
				var token = arguments[field];
				if (token is null || token.Type is JTokenType.Null) return true;
				if (token.Type is not JTokenType.Array) return false;
				foreach (var item in (JArray) token)
				{
					if (item.Type is not JTokenType.String || string.IsNullOrWhiteSpace((string) item!)) return false;
					into.Add((string) item);
				}
				return true;
			}

			static long ButtonBit(string name) => name switch
			{
				"left" => AgentHostInput.MouseLeft,
				"middle" => AgentHostInput.MouseMiddle,
				"right" => AgentHostInput.MouseRight,
				"x1" => AgentHostInput.MouseX1,
				"x2" => AgentHostInput.MouseX2,
				_ => 0,
			};

			var clearToken = arguments["clear"];
			if (clearToken is not null && clearToken.Type is not (JTokenType.Null or JTokenType.Boolean))
			{
				return Refuse("'clear' must be true or false.", out isError);
			}
			var doClear = clearToken is { Type: JTokenType.Boolean } flag && (bool) flag;
			var keysDown = new List<string>();
			var keysUp = new List<string>();
			var press = new List<string>();
			if (!ReadKeys("keys_down", keysDown)) return Refuse("'keys_down' must be a list of non-empty key names.", out isError);
			if (!ReadKeys("keys_up", keysUp)) return Refuse("'keys_up' must be a list of non-empty key names.", out isError);
			if (!ReadKeys("press", press)) return Refuse("'press' must be a list of non-empty key names.", out isError);

			var hasMouse = false;
			long? mouseX = null, mouseY = null, wheel = null, wheelDelta = null;
			long buttonsSet = 0, buttonsClear = 0, clickBit = 0;
			if (arguments["mouse"] is { } mouseToken && mouseToken.Type is not JTokenType.Null)
			{
				if (mouseToken.Type is not JTokenType.Object) return Refuse("'mouse' must be an object.", out isError);
				var mouse = (JObject) mouseToken;
				hasMouse = true;
				var parsed = 0;
				if (mouse["x"] is not null)
				{
					if (!Number(mouse, "x", int.MinValue, int.MaxValue, null, out parsed)) return Refuse("'mouse.x' must be a whole number.", out isError);
					mouseX = parsed;
				}
				if (mouse["y"] is not null)
				{
					if (!Number(mouse, "y", int.MinValue, int.MaxValue, null, out parsed)) return Refuse("'mouse.y' must be a whole number.", out isError);
					mouseY = parsed;
				}
				if (mouse["wheel"] is not null)
				{
					if (!Number(mouse, "wheel", int.MinValue, int.MaxValue, null, out parsed)) return Refuse("'mouse.wheel' must be a whole number.", out isError);
					wheel = parsed;
				}
				if (mouse["wheel_delta"] is not null)
				{
					if (!Number(mouse, "wheel_delta", int.MinValue, int.MaxValue, null, out parsed)) return Refuse("'mouse.wheel_delta' must be a whole number.", out isError);
					wheelDelta = parsed;
				}
				if (mouse["buttons"] is { } buttonsToken && buttonsToken.Type is not JTokenType.Null)
				{
					if (buttonsToken.Type is not JTokenType.Object) return Refuse("'mouse.buttons' must be an object of button names to booleans.", out isError);
					foreach (var (buttonName, buttonValue) in (JObject) buttonsToken)
					{
						var bit = ButtonBit(buttonName);
						if (bit is 0 || buttonValue.Type is not JTokenType.Boolean)
						{
							return Refuse("'mouse.buttons' takes left, middle, right, x1, x2 with true or false.", out isError);
						}
						if ((bool) buttonValue) buttonsSet |= bit;
						else buttonsClear |= bit;
					}
				}
				if (mouse["click"] is { } clickToken && clickToken.Type is not JTokenType.Null)
				{
					if (clickToken.Type is not JTokenType.String || (clickBit = ButtonBit((string) clickToken)) is 0)
					{
						return Refuse("'mouse.click' must be one of left, middle, right, x1, x2.", out isError);
					}
				}
			}

			var hasFrames = arguments["frames"] is { Type: not JTokenType.Null };
			var frames = 0;
			if (hasFrames && !Number(arguments, "frames", 1, 600, null, out frames))
			{
				return Refuse("'frames' must be between 1 and 600.", out isError);
			}
			else if (hasFrames && (window is null || movie is null))
			{
				return Refuse(NoMovie, out isError);
			}
			if (!Number(arguments, "yields", 0, 60, hasFrames ? 0 : 1, out var yields))
			{
				return Refuse("'yields' must be between 0 and 60.", out isError);
			}

			var agent = chimera.AgentInput;
			if (doClear) agent.Clear();
			foreach (var key in keysUp) agent.SetKey(key, down: false);
			foreach (var key in keysDown) agent.SetKey(key, down: true);
			var tapKeys = new List<string>();
			foreach (var key in press)
			{
				if (!agent.HasKey(key)) tapKeys.Add(key);
				agent.SetKey(key, down: true);
			}
			long tapButton = 0;
			if (hasMouse)
			{
				if (clickBit != 0 && (buttonsSet & clickBit) is 0) tapButton = clickBit;
				var seed = chimera.AgentMouseState();
				agent.SetMouse((seed.X, seed.Y, seed.Buttons, seed.Wheel), mouseX, mouseY, buttonsSet | clickBit, buttonsClear, wheel, wheelDelta);
			}

			// the synchronous path only: releasing here must not touch the pending-frames
			// tap statics (ReleaseLuaInputTap owns those) - a sync call must not let go of
			// a press another call is still holding across its playback
			void ReleaseTap()
			{
				foreach (var key in tapKeys) agent.SetKey(key, down: false);
				if (tapButton != 0) agent.ReleaseButton(tapButton);
			}

			if (hasFrames)
			{
				// held across the playback, then released: stashed for the answer that comes when it stops
				_luaInputTapKeys = tapKeys;
				_luaInputTapButton = tapButton;
				window!.PlayFramesForLuaInput(frames);
				// answered when the frames are played: McpHostTools.LuaInputFramesAnswer
				return null;
			}

			var yieldsRun = 0;
			for (var i = 0; i < yields; i++)
			{
				chimera.YieldTurnForAgent();
				yieldsRun++;
			}
			if (tapKeys.Count > 0 || tapButton != 0)
			{
				ReleaseTap();
				if (yields > 0)
				{
					chimera.YieldTurnForAgent();
					yieldsRun++;
				}
			}
			return LuaInputAnswer(chimera, window, movie is not null, hasFrames: false, framesPlayed: 0, yieldsRun).ToString(Formatting.None);
		}

		/// <summary>The keys and pointer a lua_input answer reports: the effective host state, as scripts see it.</summary>
		private static JObject LuaInputAnswer(IMcpChimera chimera, IMcpWindow? window, bool withFrame, bool hasFrames, int framesPlayed, int yieldsRun)
		{
			var mouse = chimera.AgentMouseState();
			var answer = new JObject
			{
				["keys"] = new JArray(chimera.HeldHostKeys()),
				["mouse"] = new JObject
				{
					["x"] = mouse.X,
					["y"] = mouse.Y,
					["left"] = (mouse.Buttons & AgentHostInput.MouseLeft) != 0,
					["middle"] = (mouse.Buttons & AgentHostInput.MouseMiddle) != 0,
					["right"] = (mouse.Buttons & AgentHostInput.MouseRight) != 0,
					["x1"] = (mouse.Buttons & AgentHostInput.MouseX1) != 0,
					["x2"] = (mouse.Buttons & AgentHostInput.MouseX2) != 0,
					["wheel"] = mouse.Wheel,
					["agent_active"] = mouse.AgentActive,
				},
				["output"] = chimera.TakeLuaOutput(),
			};
			if (withFrame && window is not null) answer["frame"] = window.Frame;
			if (hasFrames) answer["frames_played"] = Math.Max(framesPlayed, 0);
			if (yieldsRun > 0) answer["yields_run"] = yieldsRun;
			return answer;
		}

		/// <summary>The tap a lua_input with frames is holding across its playback, released when it stops.</summary>
		private static List<string>? _luaInputTapKeys;

		private static long _luaInputTapButton;

		/// <summary>Releases a lua_input press still held across played frames (its answer, a cancellation, or the project going away).</summary>
		public static void ReleaseLuaInputTap(IMcpChimera chimera)
		{
			if (_luaInputTapKeys is { } keys)
			{
				foreach (var key in keys) chimera.AgentInput.SetKey(key, down: false);
			}
			if (_luaInputTapButton != 0) chimera.AgentInput.ReleaseButton(_luaInputTapButton);
			_luaInputTapKeys = null;
			_luaInputTapButton = 0;
		}

		/// <summary>The answer to lua_input with frames, once they are played: the tap is released first.</summary>
		public static string LuaInputFramesAnswer(IMcpWindow window, IMcpChimera chimera, int played)
		{
			ReleaseLuaInputTap(chimera);
			return LuaInputAnswer(chimera, window, withFrame: true, hasFrames: true, framesPlayed: played, yieldsRun: 0).ToString(Formatting.None);
		}

		/// <summary>
		/// The answer to run_lua with frames, once they are played (or at once when none could be): how many, whether
		/// the code ended, what it returned, the error it stopped on, where the machine is, and what it printed.
		/// </summary>
		public static string LuaFramesAnswer(IMcpWindow window, int played, bool ended, object[] results, string? error, string output)
		{
			JObject answer = new()
			{
				["frames_played"] = Math.Max(played, 0),
				["ended"] = ended,
				["frame"] = window.Frame,
				["output"] = output,
			};
			if (error is not null) answer["error"] = error;
			else if (ended) answer["results"] = new JArray(results.Select(static r => LuaValue(r, 0)));
			return answer.ToString(Formatting.None);
		}

		/// <summary>lua_script: a script file started in the Lua Console, which then runs frame after frame, or stopped; the error it failed to start on.</summary>
		private static string LuaScript(IMcpChimera? chimera, JObject arguments, out bool isError)
		{
			isError = false;
			if (chimera is null) return Refuse(NoChimera, out isError);
			if (arguments["path"] is not { Type: JTokenType.String } given || ((string) given!).Trim().Length is 0)
			{
				return Refuse("Give 'path': the .lua file to run.", out isError);
			}
			var path = (string) given!;
			var stop = arguments["stop"] is { Type: JTokenType.Boolean } flag && (bool) flag!;
			if (!stop && !File.Exists(path)) return Refuse($"There is no file at '{path}'.", out isError);
			if (chimera.LuaFunctions() is null) return Refuse(NoLua, out isError);
			var (running, error, output) = chimera.LuaScript(path, stop);
			JObject answer = new() { ["script"] = path, ["running"] = running, ["output"] = output };
			if (!running && !stop && error is not null) answer["error"] = error;
			return answer.ToString(Formatting.None);
		}

		/// <summary>lua_console: what the Lua Console printed from a numbered line on, whoever wrote it (issue 571).</summary>
		private static string LuaConsole(IMcpChimera? chimera, JObject arguments, out bool isError)
		{
			isError = false;
			if (chimera is null) return Refuse(NoChimera, out isError);
			if (chimera.LuaFunctions() is null) return Refuse(NoLua, out isError);
			if (!Number(arguments, "limit", 1, 1000, 200, out var limit)) return Refuse("'limit' must be between 1 and 1000.", out isError);
			long since = 0;
			if (arguments["since"] is { } asked)
			{
				if (asked.Type is not JTokenType.Integer || (long) asked < 0) return Refuse("'since' must be a line number, 0 or more.", out isError);
				since = (long) asked;
			}
			var page = chimera.LuaConsole(since, limit);
			JObject answer = new()
			{
				["first"] = page.First,
				["lines"] = new JArray(page.Lines),
				["next"] = page.Next,
				["total"] = page.Total,
			};
			if (page.Dropped is not 0) answer["dropped"] = page.Dropped;
			return answer.ToString(Formatting.None);
		}

		/// <summary>lua_scripts: the scripts in the Lua Console's list, with their states and last errors (issue 571).</summary>
		private static string LuaScripts(IMcpChimera? chimera, out bool isError)
		{
			isError = false;
			if (chimera is null) return Refuse(NoChimera, out isError);
			if (chimera.LuaFunctions() is null) return Refuse(NoLua, out isError);
			JArray scripts = new();
			foreach (var script in chimera.LuaScripts())
			{
				JObject row = new() { ["name"] = script.Name, ["path"] = script.Path, ["state"] = script.State };
				if (script.LastError is { Length: not 0 } error) row["last_error"] = error;
				scripts.Add(row);
			}
			return new JObject { ["scripts"] = scripts }.ToString(Formatting.None);
		}

		/// <summary>The most tables within tables a Lua value is followed into.</summary>
		private const int LuaDepth = 8;

		/// <summary>A value Lua returned, as JSON.</summary>
		public static JToken LuaValue(object? value, int depth)
		{
			switch (value)
			{
				case null:
					return JValue.CreateNull();
				case bool or string or long or int:
					return new JValue(value);
				case double number:
					// Lua's numbers are doubles; a whole one is said as one
					return number == Math.Floor(number) && Math.Abs(number) < 9e15 ? new JValue((long) number) : new JValue(number);
				case NLua.LuaTable table:
				{
					if (depth >= LuaDepth) return "(a table, too deep to show)";
					var keys = table.Keys.Cast<object>().ToList();
					var whole = keys.Select(static k => k is long l ? l : k is double d && d == Math.Floor(d) ? (long) d : 0L).ToList();
					if (keys.Count is not 0 && whole.OrderBy(static k => k).SequenceEqual(Enumerable.Range(1, keys.Count).Select(static k => (long) k)))
					{
						return new JArray(whole.OrderBy(static k => k).Select(k => LuaValue(table[keys[whole.IndexOf(k)]], depth + 1)));
					}
					// by name: Lua keeps a table's keys in no order, and an answer should read the same each time
					JObject fields = new();
					foreach (var key in keys.OrderBy(static k => Convert.ToString(k, CultureInfo.InvariantCulture), StringComparer.Ordinal))
					{
						fields[Convert.ToString(key, CultureInfo.InvariantCulture) ?? ""] = LuaValue(table[key], depth + 1);
					}
					return fields;
				}
				case NLua.LuaFunction:
					return "(a function)";
				default:
					return Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
			}
		}

		/// <summary>
		/// search_steps (issue 571): each step's frame and the rest of the step as one
		/// search_filter's arguments. False with why, naming the step that cannot be done.
		/// The window seeks to each frame in turn and the engine filters there
		/// (EngineMcp.SearchStep); the answer comes when the last step is done.
		/// </summary>
		public static bool SearchStepsPlan(ITasMovie movie, IMcpWindow? window, string argumentsJson,
			out List<(int Frame, string FilterJson)> steps, out string why)
		{
			steps = [];
			why = "";
			if (window is null)
			{
				why = "TAStudio is not open, so the playback position cannot be moved.";
				return false;
			}
			JObject arguments;
			try
			{
				arguments = JObject.Parse(argumentsJson);
			}
			catch (JsonException)
			{
				why = "The arguments are not a JSON object.";
				return false;
			}
			if (arguments["steps"] is not JArray { Count: >= 1 and <= 50 } list)
			{
				why = "'steps' must hold between 1 and 50 steps.";
				return false;
			}
			var length = movie.InputLogLength;
			for (var i = 0; i < list.Count; i++)
			{
				if (list[i] is not JObject step || !Number(step, "frame", 0, length, null, out var frame))
				{
					why = $"Step {i + 1}: 'frame' must be between 0 and the movie's length, {length}.";
					return false;
				}
				var filter = (JObject) step.DeepClone();
				filter.Remove("frame");
				steps.Add((frame, filter.ToString(Formatting.None)));
			}
			return true;
		}

		/// <summary>
		/// diff_memory (issue 571): frame_a and frame_b, each between 0 and the movie's
		/// length. False with why. The window seeks to frame_a, the engine keeps the
		/// range (EngineMcp.DiffMemory phase 0), then to frame_b where it answers.
		/// </summary>
		public static bool DiffMemoryFrames(ITasMovie movie, string argumentsJson, out int frameA, out int frameB, out string why)
		{
			frameA = frameB = 0;
			why = "";
			JObject arguments;
			try
			{
				arguments = JObject.Parse(argumentsJson);
			}
			catch (JsonException)
			{
				why = "The arguments are not a JSON object.";
				return false;
			}
			var length = movie.InputLogLength;
			if (!Number(arguments, "frame_a", 0, length, null, out frameA) || !Number(arguments, "frame_b", 0, length, null, out frameB))
			{
				why = $"'frame_a' and 'frame_b' must be between 0 and the movie's length, {length}.";
				return false;
			}
			return true;
		}

		/// <summary>The answer to a seek, once the window has stopped moving: where the machine is now, and the movie's length.</summary>
		public static string SeekAnswer(IMcpWindow window, ITasMovie movie, int asked, out bool isError)
			=> SeekAnswer(window, movie, asked, -1, out isError);

		/// <summary>As <see cref="SeekAnswer(IMcpWindow, ITasMovie, int, out bool)"/>, with the length before a seek with extend added frames (issue 571).</summary>
		public static string SeekAnswer(IMcpWindow window, ITasMovie movie, int asked, int lengthBefore, out bool isError)
		{
			isError = window.Frame != asked;
			if (isError) return $"The playback position stopped on frame {window.Frame}, not on frame {asked}: the seek was interrupted.";
			var facts = new JObject { ["frame"] = window.Frame };
			if (lengthBefore >= 0)
			{
				facts["movie_length_before"] = lengthBefore;
				facts["unsaved_changes"] = true;
			}
			facts["movie_length"] = movie.InputLogLength;
			return facts.ToString(Formatting.None);
		}

		/// <summary>
		/// The answer to advance_until, once the window has stopped: where the machine is, whether the
		/// condition is met there, and what stopped the playing.
		/// </summary>
		/// <param name="start">the frame the playing began on</param>
		/// <param name="target">the frame it was to stop on at the latest</param>
		public static string UntilAnswer(IMcpWindow window, ITasMovie movie, int start, int target)
		{
			var met = window.ConditionMet;
			return new JObject
			{
				["frame"] = window.Frame,
				["met"] = met,
				["frames_played"] = window.Frame - start,
				["stopped_at"] = met ? "condition"
					: window.Frame >= movie.InputLogLength ? "movie_end"
					: window.Frame >= target ? "max_frames"
					: "interrupted",
			}.ToString(Formatting.None);
		}

		private static string Refuse(string why, out bool isError)
		{
			isError = true;
			return why;
		}

		/// <summary>A whole number argument in [low, high]; <paramref name="fallback"/> when it is left out and one is given.</summary>
		private static bool Number(JObject arguments, string name, int low, int high, int? fallback, out int value)
		{
			value = fallback ?? 0;
			var token = arguments[name];
			if (token is null || token.Type is JTokenType.Null) return fallback is not null;
			if (token.Type is not JTokenType.Integer) return false;
			var asked = (long) token;
			if (asked < low || asked > high) return false;
			value = (int) asked;
			return true;
		}

		/// <summary>Before the agent's first change: a branch of the movie as it is now.</summary>
		private static string KeepWork(ITasMovie? movie, IMcpWindow? window, out bool isError)
		{
			isError = false;
			if (movie is null) return "no project is open, so there is no work to keep";
			if (window is null) return Refuse("TAStudio is not open, so a branch could not be saved", out isError);
			var number = window.SaveBranch($"Before the agent's changes, {DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}");
			return $"branch {number}";
		}

		private static string ListMarkers(ITasMovie movie)
		{
			JArray markers = new();
			foreach (var marker in movie.Markers)
			{
				markers.Add(new JObject
				{
					["frame"] = marker.Frame,
					["text"] = marker.Message ?? "",
					// every movie has three of its own (the run's start, its last input, its end)
					["placed_by_user"] = !marker.IsPermanent,
				});
			}
			return new JObject { ["markers"] = markers }.ToString(Formatting.None);
		}

		private static string ListBranches(ITasMovie movie)
		{
			JArray branches = new();
			for (var i = 0; i < movie.Branches.Count; i++)
			{
				var branch = movie.Branches[i];
				branches.Add(new JObject
				{
					// numbered as the Branches box numbers them, from 1
					["number"] = i + 1,
					["frame"] = branch.Frame,
					["taken"] = branch.TimeStamp.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
					["note"] = branch.UserText ?? "",
					["current"] = movie.Branches.Current == i,
				});
			}
			return new JObject { ["branches"] = branches }.ToString(Formatting.None);
		}

		private static string Done(ITasMovie movie, JObject facts, int? before = null)
		{
			// a step that changed the movie's length says so, and that the project is unsaved now (issue 571)
			if (before is int was && was != movie.InputLogLength) facts["movie_length_before"] = was;
			if (before is not null) facts["unsaved_changes"] = true;
			facts["movie_length"] = movie.InputLogLength;
			return facts.ToString(Formatting.None);
		}

		/// <summary>The name the engine gave the step, for the undo history.</summary>
		private static string Label(JObject step) => step["label"] is { Type: JTokenType.String } label ? (string) label! : "Agent";

		/// <summary>Lines of input written from a frame on, past the movie's end too. The engine has checked every line.</summary>
		private static string SetLines(ITasMovie movie, JObject step, out bool isError)
		{
			isError = false;
			if (!Number(step, "frame", 0, int.MaxValue - MostFrames, null, out var frame)
				|| step["entries"] is not JArray { Count: > 0 } entries || entries.Any(static e => e.Type is not JTokenType.String))
			{
				return Refuse("The step to apply is not one the engine makes.", out isError);
			}
			var before = movie.InputLogLength;
			movie.ChangeLog.BeginNewBatch(Label(step));
			// one invalidation for the whole step, not one for each of up to
			// ten thousand lines (each a pass over the lag log, the history and
			// TAStudio's visible rows)
			movie.SingleInvalidation(() =>
			{
				for (var i = 0; i < entries.Count; i++) movie.PokeFrame(frame + i, (string) entries[i]!);
			});
			return Done(movie, new JObject { ["frame"] = frame, ["count"] = entries.Count }, before);
		}

		private static string InsertFrames(ITasMovie movie, JObject step, out bool isError)
		{
			isError = false;
			if (!Number(step, "frame", 0, movie.InputLogLength, null, out var frame) || !Number(step, "count", 1, MostFrames, null, out var count))
			{
				return Refuse("The step to apply is not one the engine makes.", out isError);
			}
			var before = movie.InputLogLength;
			movie.ChangeLog.BeginNewBatch(Label(step));
			movie.InsertEmptyFrame(frame, count);
			return Done(movie, new JObject { ["frame"] = frame, ["inserted"] = count }, before);
		}

		private static string DeleteFrames(ITasMovie movie, JObject step, out bool isError)
		{
			isError = false;
			if (!Number(step, "frame", 0, Math.Max(0, movie.InputLogLength - 1), null, out var frame)
				|| !Number(step, "count", 1, Math.Max(1, movie.InputLogLength - frame), null, out var count))
			{
				return Refuse("The step to apply is not one the engine makes.", out isError);
			}
			var before = movie.InputLogLength;
			movie.ChangeLog.BeginNewBatch(Label(step));
			movie.RemoveFrames(frame, frame + count);
			return Done(movie, new JObject { ["frame"] = frame, ["deleted"] = count }, before);
		}

		private static string Undo(ITasMovie movie, out bool isError)
		{
			isError = false;
			if (!movie.ChangeLog.CanUndo) return Refuse("There is nothing to undo.", out isError);
			var before = movie.InputLogLength;
			movie.ChangeLog.Undo();
			return Done(movie, new JObject { ["undone"] = true }, before);
		}

		private static string AddMarker(ITasMovie movie, JObject arguments, out bool isError)
		{
			isError = false;
			if (!Number(arguments, "frame", 0, int.MaxValue - 1, null, out var frame)) return Refuse("'frame' must be a frame number, 0 or more.", out isError);
			var text = arguments["text"] is { Type: JTokenType.String } given ? (string) given! : "";
			movie.Markers.Add(frame, text);
			return new JObject { ["frame"] = frame, ["text"] = text }.ToString(Formatting.None);
		}

		private static string? Seek(ITasMovie movie, IMcpWindow? window, JObject arguments, out bool isError)
		{
			isError = false;
			if (window is null) return Refuse("TAStudio is not open, so the playback position cannot be moved.", out isError);
			var extend = arguments["extend"] is { Type: JTokenType.Boolean } flag && (bool) flag!;
			if (!Number(arguments, "frame", 0, int.MaxValue - MostFrames, null, out var frame))
			{
				return Refuse($"'frame' must be a frame number, 0 or more, within {MostFrames} of where the movie ends.", out isError);
			}
			var before = movie.InputLogLength;
			if (frame > before)
			{
				if (!extend)
				{
					return Refuse($"'frame' must be between 0 and the movie's length, {before}. Give extend: true to add empty frames up to it.", out isError);
				}
				if (frame > before + MostFrames)
				{
					return Refuse($"The movie ends on frame {before}; seek adds at most {MostFrames} frames past its end.", out isError);
				}
				movie.ChangeLog.BeginNewBatch("add frames for seek");
				movie.InsertEmptyFrame(before, frame - before);
			}
			if (window.Frame == frame)
			{
				return new JObject
				{
					["frame"] = frame,
					["movie_length_before"] = before,
					["movie_length"] = movie.InputLogLength,
					["unsaved_changes"] = true,
				}.ToString(Formatting.None);
			}
			window.SeekTo(frame, frame > before ? before : -1);
			// answered when the window has arrived: McpHostTools.SeekAnswer
			return null;
		}

		private static string? AdvanceUntil(ITasMovie movie, IMcpWindow? window, JObject arguments, string argumentsJson, out bool isError)
		{
			isError = false;
			if (window is null) return Refuse("TAStudio is not open, so the movie cannot be played.", out isError);
			if (!Number(arguments, "max_frames", 1, MostFrames, 600, out var most)) return Refuse($"'max_frames' must be between 1 and {MostFrames}.", out isError);
			// what the condition means is the engine's: it reads the arguments itself
			if (!window.SetCondition(argumentsJson, out var why)) return Refuse(why, out isError);
			var start = window.Frame;
			if (window.ConditionMet) return UntilAnswer(window, movie, start, start);
			if (start >= movie.InputLogLength)
			{
				return Refuse($"The playback position is at the movie's end, frame {movie.InputLogLength}, so there is nothing left to play.", out isError);
			}
			window.PlayUntil(Math.Min(movie.InputLogLength, start + most));
			// answered when the window has stopped: McpHostTools.UntilAnswer
			return null;
		}

		/// <summary>
		/// capture_series, as the engine planned it: the frames to take pictures of. Frames past the movie's end
		/// are added first, empty and in one step of the undo history, so that playing reaches every one.
		/// </summary>
		private static string? CaptureSeries(ITasMovie movie, IMcpWindow? window, JObject step, out bool isError)
		{
			isError = false;
			if (window is null) return Refuse("TAStudio is not open, so the movie cannot be played.", out isError);
			if (step["frames"] is not JArray { Count: > 0 } list || list.Any(static f => f.Type is not JTokenType.Integer))
			{
				return Refuse("The step to apply is not one the engine makes.", out isError);
			}
			var frames = list.Select(static f => (int) f).ToList();
			var last = frames.Max();
			if (last > movie.InputLogLength)
			{
				movie.ChangeLog.BeginNewBatch(Label(step));
				movie.InsertEmptyFrame(movie.InputLogLength, last - movie.InputLogLength);
			}
			window.TakePictures(frames);
			// answered after the last picture: McpHostTools.PicturesAnswer
			return null;
		}

		/// <summary>The answer to capture_series once the last picture is taken; the engine adds the pictures.</summary>
		public static string PicturesAnswer(IMcpWindow window, ITasMovie movie)
			=> new JObject { ["frame"] = window.Frame, ["movie_length"] = movie.InputLogLength }.ToString(Formatting.None);

		private static string SaveBranch(IMcpWindow? window, JObject arguments, out bool isError)
		{
			isError = false;
			if (window is null) return Refuse("TAStudio is not open, so a branch cannot be saved.", out isError);
			var note = arguments["note"] is { Type: JTokenType.String } given ? (string) given! : "";
			return new JObject { ["number"] = window.SaveBranch(note) }.ToString(Formatting.None);
		}

		private static string LoadBranch(ITasMovie movie, IMcpWindow? window, JObject arguments, out bool isError)
		{
			isError = false;
			if (window is null) return Refuse("TAStudio is not open, so a branch cannot be loaded.", out isError);
			if (!Number(arguments, "number", 1, movie.Branches.Count, null, out var number))
			{
				return Refuse(movie.Branches.Count is 0
					? "The project has no branches."
					: $"'number' must be between 1 and {movie.Branches.Count}, the branches list_branches gives.", out isError);
			}
			var before = movie.InputLogLength;
			window.LoadBranch(number);
			return Done(movie, new JObject { ["number"] = number, ["frame"] = window.Frame }, before);
		}
	}
}
