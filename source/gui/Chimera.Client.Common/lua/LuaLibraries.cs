using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;

using NLua;
using NLua.Native;

using Chimera.Common;
using Chimera.Common.StringExtensions;
using Chimera.Emulation.Common;

namespace Chimera.Client.Common
{
	public class LuaLibraries : ILuaLibraries
	{
		public static readonly bool IsAvailable = LuaNativeMethodLoader.EnsureNativeMethodsLoaded();

		private void EnumerateLuaFunctions(string name, Type type, LuaLibraryBase instance)
		{
			var libraryDesc = type.GetCustomAttributes(typeof(DescriptionAttribute), false).Cast<DescriptionAttribute>()
				.Select(static descAttr => descAttr.Description)
				.FirstOrDefault() ?? string.Empty;
			if (instance != null) _lua.NewTable(name);
			foreach (var method in type.GetMethods())
			{
				var foundAttrs = method.GetCustomAttributes(typeof(LuaMethodAttribute), false);
				if (foundAttrs.Length == 0) continue;
				if (instance != null) _lua.RegisterFunction($"{name}.{((LuaMethodAttribute)foundAttrs[0]).Name}", instance, method);
				LibraryFunction libFunc = new(
					library: name,
					libraryDescription: libraryDesc,
					method,
					suggestInREPL: instance != null
				);
				Docs.Add(libFunc);
			}
		}

		public LuaLibraries(
			List<LuaFile> scriptList,
			IEmulatorServiceProvider serviceProvider,
			IMainFormForApi mainForm,
			Config config,
			Action<string> printCallback,
			IDialogParent dialogParent,
			ApiContainer apiContainer)
		{
			if (!IsAvailable)
			{
				throw new InvalidOperationException("The Lua dynamic library was not able to be loaded");
			}

			_th = new NLuaTableHelper(_lua, printCallback);
			_mainForm = mainForm;
			_defaultExceptionCallback = printCallback;
			_logToLuaConsoleCallback = (o) =>
			{
				foreach (object obj in o)
					printCallback(obj.ToString());
			};
			Action<string> logOutputCallback = s => Print(s);
			LuaWait = new AutoResetEvent(false);
			PathEntries = config.PathEntries;
			ScriptList = scriptList;
			Docs.Clear();
			_apiContainer = apiContainer;

			// Register lua libraries
			foreach (var lib in typeof(LuaLibraries).Assembly.GetTypesWithoutLoadErrors()
				.Where(static t => typeof(LuaLibraryBase).IsAssignableFrom(t) && t.IsSealed))
			{
				{
					if (!ServiceInjector.IsAvailable(serviceProvider, lib))
					{
						Util.DebugWriteLine($"couldn't instantiate {lib.Name}, adding to docs only");
						EnumerateLuaFunctions(
							lib.Name.RemoveSuffix("LuaLibrary").ToLowerInvariant(), // why tf aren't we doing this for all of them? or grabbing it from an attribute?
							lib,
							instance: null);
						continue;
					}

					var instance = (LuaLibraryBase) Activator.CreateInstance(lib, this, _apiContainer, logOutputCallback);
					if (!ServiceInjector.UpdateServices(serviceProvider, instance, mayCache: true)) throw new Exception("Lua lib has required service(s) that can't be fulfilled");

					if (instance is ClientLuaLibrary clientLib)
					{
						clientLib.MainForm = _mainForm;
						clientLib.AllAPINames = new(() => string.Join("\n", Docs.Select(static lf => lf.Name)) + "\n"); // Docs may not be fully populated now, depending on the order the types are met in, but definitely will be when this is read
					}
					else if (instance is EventsLuaLibrary eventsLib)
					{
						eventsLib.RemoveNamedFunctionMatching = RemoveNamedFunctionMatching;
					}

					AddLibrary(instance);
				}
			}

			_lua.RegisterFunction("print", this, typeof(LuaLibraries).GetMethod(nameof(Print)));
			_lua.RegisterFunction("__chimera_stop_wanted", this, typeof(LuaLibraries).GetMethod(nameof(StopWanted)));

			// the closure the count hook runs (armed around a resume, below): it asks
			// the host, on the running script's own thread, whether a stop was asked
			// for, and raises the stop error when one was
			_debugGetHook = _lua.GetFunction("debug.gethook");
			_debugSetHook = _lua.GetFunction("debug.sethook");
			using var stopHook = _lua.LoadString("return function() if __chimera_stop_wanted() then error([==[" + StopMessage + "]==], 0) end end", "stop hook");
			_stopHook = stopHook.Call()[0] as LuaFunction;

			// run_lua's script scope (upstream cf945cf2, issue 876): the env proxy's two host questions -
			// the target script's thread and its registered callbacks - asked while the agent's snippet runs
			_lua.RegisterFunction("__chimera_script_thread", this, typeof(LuaLibraries).GetMethod(nameof(ScriptThreadForAgent)));
			_lua.RegisterFunction("__chimera_script_callbacks", this, typeof(LuaLibraries).GetMethod(nameof(ScriptCallbacksForAgent)));
			_lua.DoString(ScriptEnvGlue);

			RegisterCoreFunctions();

			var packageTable = (LuaTable) _lua["package"];
			var luaPath = PathEntries.LuaAbsolutePath();
			if (OSTailoredCode.IsUnixHost)
			{
				// add %exe%/Lua to library resolution pathset (LUA_PATH)
				// this is done already on windows, but not on linux it seems?
				packageTable["path"] = $"{luaPath}/?.lua;{luaPath}?/init.lua;{packageTable["path"]}";
				// we need to modifiy the cpath so it looks at our lua dir too, and remove the relative pathing
				// we do this on Windows too, but keep in mind Linux uses .so and Windows use .dll
				// TODO: Does the relative pathing issue Windows has also affect Linux? I'd assume so...
				packageTable["cpath"] = $"{luaPath}/?.so;{luaPath}/loadall.so;{packageTable["cpath"]}";
				packageTable["cpath"] = ((string)packageTable["cpath"]).Replace(";./?.so", "");
			}
			else
			{
				packageTable["cpath"] = $"{luaPath}\\?.dll;{luaPath}\\loadall.dll;{packageTable["cpath"]}";
				packageTable["cpath"] = ((string)packageTable["cpath"]).Replace(";.\\?.dll", "");
			}

			EmulationLuaLibrary.FrameAdvanceCallback = FrameAdvance;
			EmulationLuaLibrary.YieldCallback = EmuYield;
			BranchLoadEvents.Loaded += CallLoadStateEvent;
			ScriptUserData.Set(this, CaptureUserData, RestoreUserData);
		}

		private ApiContainer _apiContainer;

		/// <summary>
		/// The open core's own Lua functions (upstream issue 711): the core table, built in Lua from the names this asks
		/// the engine for, and its calls. A name the open core does not declare is nil, so a script can ask whether it has
		/// one; Chimera puts nothing of its own in core.
		/// </summary>
		private const string CoreGlue = @"
do
	local namesText, names = nil, {}
	local function declared()
		local text = __chimera_core_names()
		if text ~= namesText then
			namesText, names = text, {}
			for n in string.gmatch(text, ""[%w_]+"") do names[n] = true end
		end
		return names
	end
	local function unpacked(hex)
		local packed = hex:gsub(""%x%x"", function(h) return string.char(tonumber(h, 16)) end)
		local n, at = string.unpack(""<B"", packed)
		local out = {}
		for i = 1, n do
			local t
			t, at = string.unpack(""<B"", packed, at)
			if t == 1 then out[i], at = string.unpack(""<i8"", packed, at)
			elseif t == 2 then out[i], at = string.unpack(""<d"", packed, at)
			elseif t == 3 then
				local b
				b, at = string.unpack(""<B"", packed, at)
				out[i] = b ~= 0
			elseif t == 4 or t == 5 then out[i], at = string.unpack(""<s4"", packed, at)
			else out[i] = nil end
		end
		return table.unpack(out, 1, n)
	end
	local callers = {}
	local function caller(name)
		local f = callers[name]
		if f == nil then
			f = function(...)
				-- a refusal comes back as a text that starts with an exclamation mark, raised here in
				-- Lua rather than thrown from the bridge: a managed exception on its way back through a
				-- callback of the core's crashes the bundled Mono once the window's libraries are loaded
				-- (a SIGSEGV in the JIT; any throwing call did it, not only a core function)
				local ok, packed = pcall(__chimera_core_call, name, ...)
				if not ok then error(packed, 2) end
				if packed:sub(1, 1) == ""!"" then error(packed:sub(2), 2) end
				return unpacked(packed)
			end
			callers[name] = f
		end
		return f
	end
	core = setmetatable({}, {
		__index = function(_, k)
			if type(k) == ""string"" and declared()[k] then return caller(k) end
			return nil
		end,
		__newindex = function(_, k) error(""core."" .. tostring(k) .. "": the core's functions are its own, and a script cannot set them"", 2) end,
		__pairs = function()
			local list = {}
			for n in pairs(declared()) do list[#list + 1] = n end
			table.sort(list)
			local i = 0
			return function()
				i = i + 1
				if list[i] ~= nil then return list[i], caller(list[i]) end
			end, nil, nil
		end,
	})
end
";

		private void RegisterCoreFunctions()
		{
			if (!Libraries.TryGetValue(typeof(CoreLuaLibrary), out var found) || found is not CoreLuaLibrary core) return;
			_lua.RegisterFunction("__chimera_core_names", core, typeof(CoreLuaLibrary).GetMethod(nameof(CoreLuaLibrary.Names)));
			_lua.RegisterFunction("__chimera_core_call", core, typeof(CoreLuaLibrary).GetMethod(nameof(CoreLuaLibrary.Call)));
			_lua.DoString(CoreGlue);
			RefreshCoreDocs(core);
		}

		/// <summary>
		/// The Lua Functions window and the MCP server's lua_functions list the open core's functions under the library
		/// core, in the package's words, as it declares them.
		/// </summary>
		private void RefreshCoreDocs(CoreLuaLibrary core)
		{
			Docs.RemoveAll(static f => f.Library == "core");
			string json;
			try { json = core.FunctionsJson(); }
			catch (Exception) { return; }
			if (json is null or "[]") return;
			foreach (var entry in Newtonsoft.Json.Linq.JArray.Parse(json))
			{
				var name = (string?) entry["name"] ?? "";
				if (name.Length is 0) continue;
				var help = (string?) entry["help"] ?? "";
				var args = entry["args"] is Newtonsoft.Json.Linq.JArray list
					? string.Join(", ", list.Select(static a => $"{(a.Value<bool?>("optional") == true ? "[" : "")}{(string?) a["type"]} {(string?) a["name"]}{(a.Value<bool?>("optional") == true ? "]" : "")}"))
					: "";
				var returns = entry["returns"] is Newtonsoft.Json.Linq.JArray given && given.Count > 0
					? string.Join(", ", given.Select(static r => (string?) r["type"] ?? "nil"))
					: "nil";
				var example = "";
				if (entry["example"] is Newtonsoft.Json.Linq.JArray values)
				{
					example = $"core.{name}({string.Join(", ", values.Select(static v => v.Type == Newtonsoft.Json.Linq.JTokenType.String ? $"\"{v}\"" : v.ToString(Newtonsoft.Json.Formatting.None)))})";
				}
				Docs.Add(new LibraryFunction("core", "The open core's own Lua functions, as its package declares them", name, help, $"({args})", returns, example));
			}
		}

		private GuiApi GuiAPI => (GuiApi)_apiContainer.Gui;

		private readonly IMainFormForApi _mainForm;

		private Lua _lua = new();

		private Thread _currentHostThread;
		private readonly Lock ThreadMutex = new();

		private Stack<LuaFile> _runningFiles = new();

		public LuaFile/*?*/ CurrentFile
			=> _runningFiles.Count is 0 ? null : _runningFiles.Peek();

		private readonly NLuaTableHelper _th;

		private readonly Action<string> _defaultExceptionCallback;

		private static Action<object[]> _logToLuaConsoleCallback;

		private List<IDisposable> _disposables = new();

		public LuaDocumentation Docs { get; } = new LuaDocumentation();

		private EmulationLuaLibrary EmulationLuaLibrary => (EmulationLuaLibrary)Libraries[typeof(EmulationLuaLibrary)];

		public bool IsRebootingCore { get; set; }

		public bool IsUpdateSupressed { get; set; }

		private readonly IDictionary<Type, LuaLibraryBase> Libraries = new Dictionary<Type, LuaLibraryBase>();

		private EventWaitHandle LuaWait;

		public PathEntryCollection PathEntries { get; private set; }

		public ApiGroup ProhibitedApis { get; private set; } = ApiGroup.NONE;

		public List<LuaFile> ScriptList { get; }

		public NLuaTableHelper GetTableHelper() => _th;

		public void Restart(
			IEmulatorServiceProvider newServiceProvider,
			Config config,
			ApiContainer apiContainer)
		{
			_apiContainer = apiContainer;
			PathEntries = config.PathEntries;
			foreach (var lib in Libraries.Values)
			{
				lib.APIs = _apiContainer;
				if (!ServiceInjector.UpdateServices(newServiceProvider, lib, mayCache: true))
				{
					throw new Exception("Lua lib has required service(s) that can't be fulfilled");
				}

				lib.Restarted();
			}
			if (Libraries.TryGetValue(typeof(CoreLuaLibrary), out var coreLib) && coreLib is CoreLuaLibrary coreNow)
			{
				_lua.DoString(CoreGlue);
				RefreshCoreDocs(coreNow);
			}
		}

		public void AddLibrary(LuaLibraryBase lib)
		{
			if (lib is IRegisterFunctions rfLib)
			{
				rfLib.CreateAndRegisterNamedFunction = CreateAndRegisterNamedFunction;
			}

			if (lib is IDisposable disposable)
			{
				_disposables.Add(disposable);
			}

			EnumerateLuaFunctions(lib.Name, lib.GetType(), lib);
			Libraries.Add(lib.GetType(), lib);

			if (lib is IPrintingLibrary printLib)
				_logToLuaConsoleCallback = printLib.Log;
		}

		public void AddTypeToDocs(Type type)
		{
			EnumerateLuaFunctions(type.Name, type, null);
		}

		public bool FrameAdvanceRequested { get; private set; }

		public void CallFrameBeforeEvent()
		{
			if (IsUpdateSupressed) return;

			foreach (LuaFile file in ScriptList)
			{
				foreach (var func in file.Functions.Where(static l => l.Event == NamedLuaFunction.EVENT_TYPE_PREFRAME).ToList())
				{
					func.Call();
				}
			}
		}

		public void CallFrameAfterEvent()
		{
			if (IsUpdateSupressed) return;

			foreach (LuaFile file in ScriptList)
			{
				foreach (var func in file.Functions.Where(static l => l.Event == NamedLuaFunction.EVENT_TYPE_POSTFRAME).ToList())
				{
					func.Call();
				}
			}
		}

		/// <summary>
		/// A branch was loaded and the machine is on its frame: each script's
		/// event.onloadstate function is called with the branch's name, once per
		/// registration; the functions may read memory but may not wait for a
		/// frame (they are registered with <see cref="ApiGroup.PROHIBITED_MID_FRAME"/>).
		/// </summary>
		public void CallLoadStateEvent(string branchName)
		{
			if (IsUpdateSupressed) return;

			foreach (LuaFile file in ScriptList)
			{
				foreach (var func in file.Functions.Where(static l => l.Event == NamedLuaFunction.EVENT_TYPE_LOADSTATE).ToList())
				{
					func.Call(branchName);
				}
			}
		}

		/// <summary>The scripts' userdata, as the text a branch keeps (issue 534).</summary>
		private string CaptureUserData()
		{
			var api = _apiContainer.UserData;
			List<KeyValuePair<string, object?>> bag = new();
			foreach (var key in api.Keys)
			{
				bag.Add(new(key, api.Get(key)));
			}
			return UserDataText.Serialize(bag);
		}

		/// <summary>A branch's bag put back, before its event.onloadstate functions run.</summary>
		private void RestoreUserData(string text)
		{
			var api = _apiContainer.UserData;
			api.Clear();
			foreach (var pair in UserDataText.Parse(text))
			{
				api.Set(pair.Key, pair.Value);
			}
		}

		public void Close()
		{
			BranchLoadEvents.Loaded -= CallLoadStateEvent;
			ScriptUserData.Clear(this);
			foreach (LuaFile file in ScriptList)
			{
				foreach (var closeCallback in file.Functions
					.Where(static l => l.Event == NamedLuaFunction.EVENT_TYPE_CONSOLECLOSE)
					.ToList())
				{
					closeCallback.Call();
				}

				file.Functions.Clear();
			}

			ScriptList.Clear();
			foreach (IDisposable disposable in _disposables)
			{
				disposable.Dispose();
			}
			_disposables.Clear();
			_lua.Dispose();
			_lua = null;
		}

		private INamedLuaFunction CreateAndRegisterNamedFunction(
			LuaFunction function,
			string theEvent,
			ApiGroup prohibitedApis,
			string name = null)
		{
			var nlf = new NamedLuaFunction(function, theEvent, _defaultExceptionCallback, CurrentFile, this, prohibitedApis, name);
			CurrentFile.Functions.Add(nlf);
			return nlf;
		}

		private bool RemoveNamedFunctionMatching(Func<INamedLuaFunction, bool> predicate)
		{
			if (CurrentFile.Functions.FirstOrDefault(predicate) is not NamedLuaFunction nlf) return false;
			CurrentFile.Functions.Remove(nlf);
			return true;
		}

		public void Sandbox(LuaFile luaFile, Action callback, Action<string> exceptionCallback = null, ApiGroup prohibitedApis = ApiGroup.NONE)
		{
			ApiGroup previousApiGroup = ProhibitedApis;
			ProhibitedApis |= prohibitedApis;

			bool setThread = SetCurrentThread(luaFile);
			_runningFiles.Push(luaFile);
			LuaSandbox.GetSandbox(luaFile.Thread).Sandbox(callback, exceptionCallback ?? _defaultExceptionCallback);
			_runningFiles.Pop();
			if (setThread) ClearCurrentThread();

			ProhibitedApis = previousApiGroup;
		}

		public LuaThread SpawnCoroutineAndSandbox(string file)
			=> SpawnCoroutineAndSandbox(File.ReadAllText(file), "main", Path.GetDirectoryName(file));

		/// <summary>A coroutine running this Lua text, as a script's runs its file.</summary>
		private LuaThread SpawnCoroutineAndSandbox(string text, string chunkName, string directory)
		{
			var main = _lua.LoadString(text, chunkName);
			var thread = _lua.NewThread(main);
			LuaSandbox.CreateSandbox(thread, directory);
			return thread;
		}

		/// <summary>The global the values <see cref="RunText"/>'s code returned are left in for a moment.</summary>
		private const string RunTextResults = "__chimera_run_text_results";

		/// <summary>
		/// run_lua's script scope (upstream cf945cf2, issue 876): __chimera_script_env() is a live _ENV proxy
		/// over the target script's active coroutine locals and upvalues, then the upvalues of the callbacks
		/// it registered, falling back to globals. Written in Lua over the debug library, as the core glue
		/// above is: reads walk the target thread innermost frame first (last matching local wins, for block
		/// shadowing), writes go to the first place the name is found.
		/// </summary>
		private const string ScriptEnvGlue = @"
local function visible(name, want)
	return name and name ~= '' and name:sub(1, 1) ~= '(' and name ~= '_ENV' and name == want
end
local function stackValue(co, want, write, value)
	local level = 0
	while true do
		local info = debug.getinfo(co, level, 'Sf')
		if not info or not info.func then return nil end
		if info.what ~= 'C' then
			local found = nil
			local i = 1
			while true do
				local lname = debug.getlocal(co, level, i)
				if not lname then break end
				if visible(lname, want) then found = i end
				i = i + 1
			end
			if found then
				if write then debug.setlocal(co, level, found, value); return true end
				local _, v = debug.getlocal(co, level, found)
				return true, v
			end
			local u = 1
			while true do
				local uname, uval = debug.getupvalue(info.func, u)
				if not uname then break end
				if visible(uname, want) then
					if write then debug.setupvalue(info.func, u, value); return true end
					return true, uval
				end
				u = u + 1
			end
		end
		level = level + 1
	end
end
local function callbackValue(want, write, value)
	local fns = __chimera_script_callbacks()
	if not fns then return nil end
	for i = 1, #fns do
		local fn = fns[i]
		if type(fn) == 'function' then
			local u = 1
			while true do
				local uname, uval = debug.getupvalue(fn, u)
				if not uname then break end
				if visible(uname, want) then
					if write then debug.setupvalue(fn, u, value); return true end
					return true, uval
				end
				u = u + 1
			end
		end
	end
end
function __chimera_script_env()
	local env = {}
	setmetatable(env, {
		__index = function(_, key)
			if type(key) ~= 'string' then return nil end
			local co = __chimera_script_thread()
			if co then
				local found, v = stackValue(co, key, false)
				if found then return v end
			end
			local found, v = callbackValue(key, false)
			if found then return v end
			return _G[key]
		end,
		__newindex = function(_, key, value)
			if type(key) == 'string' then
				local co = __chimera_script_thread()
				if co and stackValue(co, key, true, value) then return end
				if callbackValue(key, true, value) then return end
			end
			_G[key] = value
		end,
	})
	return env
end
";

		/// <summary>run_lua script scope: the script whose thread and callbacks the running snippet sees,
		/// by the agent file running it. Set while the snippet starts, dropped when it stops.</summary>
		private readonly Dictionary<LuaFile, LuaFile> _scriptEnvTargets = [];

		/// <summary>The target script's coroutine, for the env proxy; null when no snippet is running in one.</summary>
		public LuaThread? ScriptThreadForAgent()
		{
			if (_runningFiles.Count is 0) return null;
			return _scriptEnvTargets.TryGetValue(_runningFiles.Peek(), out var target) ? target.Thread : null;
		}

		/// <summary>The target script's registered callbacks, for the env proxy's upvalue walk.</summary>
		public LuaTable ScriptCallbacksForAgent()
		{
			var table = _lua.NewTable();
			if (_runningFiles.Count > 0 && _scriptEnvTargets.TryGetValue(_runningFiles.Peek(), out var target))
			{
				long i = 1;
				foreach (var function in target.Functions) table[i++] = function.Function;
			}
			return table;
		}

		/// <summary>Drops a finished snippet's script-scope target (the console's finish path calls this).</summary>
		public void ForgetScriptEnvTarget(LuaFile file) => _scriptEnvTargets.Remove(file);

		/// <summary>
		/// Lua text run to its end in a coroutine of its own, started in <paramref name="file"/>, as a script runs
		/// (the MCP server's run_lua, issue 355). An expression gives its value, as on the Lua Console's input
		/// line; statements give what they return. The functions that wait for a frame are refused, since nothing
		/// is waiting to resume it.
		/// </summary>
		/// <remarks>
		/// Whether the text is an expression is asked of Lua's own <c>load</c>, inside the coroutine, which
		/// answers a failure rather than raising one. Asked through NLua's LoadString first, as ExecuteString
		/// does, a text that did not compile was followed by a crash of Mono on the next call, every time, with
		/// the bundled Lua library; why was not found, and nothing of the agent's is compiled through NLua now.
		/// </remarks>
		/// <param name="seconds">how long the code may run, 0 for no limit (issue 571: a loop that never ends is stopped)</param>
		/// <returns>what it returned; empty when it raised an error, which <paramref name="onError"/> is told</returns>
		public object[] RunText(LuaFile file, string code, Action<string> onError, double seconds = 0)
		{
			var chunk = AgentChunk(code, seconds);
			file.Start(SpawnCoroutineAndSandbox(chunk, "run_lua", Path.GetDirectoryName(file.Path)));
			LuaStatus? status = null;
			var failed = false;
			Sandbox(file, () => status = file.Thread.Resume(), message =>
			{
				failed = true;
				onError(message);
			}, ApiGroup.YIELDING);
			if (failed) return [ ];
			if (status != LuaStatus.OK)
			{
				onError($"The code did not run to its end ({status}).");
				return [ ];
			}
			return TakeAgentResults();
		}

		/// <summary>
		/// run_lua with frames (issue 571): the agent's code started as a script that may wait for frames, as a file
		/// started in the console does. Whether it now waits for one; what it returned if it ended. The window's
		/// main loop resumes it each frame (<see cref="ResumeScripts"/>), and <see cref="TakeAgentResults"/> reads
		/// what it returned when it ends.
		/// </summary>
		public (bool Waiting, object[] Results) RunTextAcrossFrames(LuaFile file, string code, double seconds, Action<string> onError)
		{
			var chunk = AgentChunk(code, seconds);
			file.Start(SpawnCoroutineAndSandbox(chunk, "run_lua", Path.GetDirectoryName(file.Path)));
			var (_, terminated) = ResumeScript(file, onError);
			return terminated ? (false, TakeAgentResults()) : (true, [ ]);
		}

		/// <summary>
		/// run_lua inside a running script (upstream cf945cf2, issue 876): the code runs in a coroutine of
		/// its own with <paramref name="target"/>'s locals and upvalues as its environment (see
		/// <see cref="ScriptEnvGlue"/>), so it can call the script's local functions and read and write its
		/// locals; globals are the fallback. An error in the snippet comes back through
		/// <paramref name="onError"/> and leaves the target script undisturbed, suspended where it was.
		/// </summary>
		public object[] RunTextInScript(LuaFile file, LuaFile target, string code, Action<string> onError, double seconds = 0)
		{
			_scriptEnvTargets[file] = target;
			try
			{
				var chunk = AgentChunk(code, seconds, inScript: true);
				file.Start(SpawnCoroutineAndSandbox(chunk, "run_lua", Path.GetDirectoryName(file.Path)));
				LuaStatus? status = null;
				var failed = false;
				Sandbox(file, () => status = file.Thread.Resume(), message =>
				{
					failed = true;
					onError(message);
				}, ApiGroup.YIELDING);
				if (failed) return [ ];
				if (status != LuaStatus.OK)
				{
					onError($"The code did not run to its end ({status}).");
					return [ ];
				}
				return TakeAgentResults();
			}
			finally
			{
				_scriptEnvTargets.Remove(file);
			}
		}

		/// <summary>
		/// run_lua inside a running script, across frames (issue 876): as <see cref="RunTextInScript"/>, but
		/// the snippet runs as a script that may wait for frames, resumed by the main loop each frame.
		/// </summary>
		public (bool Waiting, object[] Results) RunTextInScriptAcrossFrames(LuaFile file, LuaFile target, string code, double seconds, Action<string> onError)
		{
			_scriptEnvTargets[file] = target;
			var chunk = AgentChunk(code, seconds, inScript: true);
			file.Start(SpawnCoroutineAndSandbox(chunk, "run_lua", Path.GetDirectoryName(file.Path)));
			var (_, terminated) = ResumeScript(file, onError);
			if (terminated)
			{
				_scriptEnvTargets.Remove(file);
				return (false, TakeAgentResults());
			}
			return (true, [ ]);
		}

		/// <summary>What the agent's code returned, as <see cref="RunText"/> left it, and the global is cleared.</summary>
		public object[] TakeAgentResults()
		{
			using var packed = _lua[RunTextResults] as LuaTable;
			_lua[RunTextResults] = null;
			if (packed is null) return [ ];
			var count = packed["n"] is double n ? (int) n : packed["n"] is long l ? (int) l : 0;
			var results = new object[count];
			for (var i = 0; i < count; i++) results[i] = packed[(long) (i + 1)];
			return results;
		}

		/// <summary>
		/// The agent's code as the chunk a coroutine runs: an expression gives its value, as on the console's input
		/// line, and statements give what they return. With <paramref name="seconds"/> more than 0, a debug hook
		/// stops it with an error once that much of the machine's time has passed (issue 571).
		/// </summary>
		private static string AgentChunk(string code, double seconds, bool inScript = false)
		{
			// the code as a Lua long string, whose brackets it does not contain
			var level = new string('=', Enumerable.Range(0, 64).First(n => !code.Contains("]" + new string('=', n) + "]")));
			var text = $"[{level}[\n{code}]{level}]";
			var guard = "";
			if (seconds > 0)
			{
				var limit = seconds.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
				guard = "local __chimera_agent_deadline = os.clock() + " + limit + "\n"
					+ "debug.sethook(function()\n"
					+ "  if os.clock() >= __chimera_agent_deadline then\n"
					+ $"    error([==[The code was still running after {limit} seconds, so it was stopped.]==], 0)\n"
					+ "  end\n"
					+ "end, \"\", 10000)\n";
			}
			if (inScript)
			{
				// run_lua's script scope (issue 876): the snippet's _ENV is the proxy over the target
				// script, so its locals read and write live and everything else falls back to globals
				return guard
					+ $"local code = {text}\n"
					+ "local env = __chimera_script_env()\n"
					+ "local run, failed = load('return ' .. code, '=input', 't', env)\n"
					+ "if not run then run, failed = load(code, '=input', 't', env) end\n"
					+ "if not run then error(failed, 0) end\n"
					+ $"{RunTextResults} = table.pack(run())\n";
			}
			return guard
				+ $"local code = {text}\n"
				+ "local run, failed = load('return ' .. code, '=input')\n"
				+ "if not run then run, failed = load(code, '=input') end\n"
				+ "if not run then error(failed, 0) end\n"
				+ $"{RunTextResults} = table.pack(run())\n";
		}

		public LuaThread SpawnBlankCoroutineAndSandbox(string directory)
		{
			var main = _lua.LoadString("", "main");
			var thread = _lua.NewThread(main);
			LuaSandbox.CreateSandbox(thread, Path.GetDirectoryName(directory));
			return thread;
		}

		/// <summary>
		/// resumes suspended scripts
		/// </summary>
		/// <param name="includeFrameWaiters">should frame waiters be waken up? only use this immediately before a frame of emulation</param>
		/// <returns>true if any script stopped</returns>
		public bool ResumeScripts(bool includeFrameWaiters)
		{
			if (ScriptList.Count == 0 || IsUpdateSupressed)
			{
				return false;
			}

			bool anyStopped = false;
			// taken first, as upstream's pump does: code that starts or stops another script
			// mid-turn does not change the list under this loop
			foreach (var lf in ScriptList.Where(static lf => lf.State is LuaFile.RunState.Running).ToList())
			{
				// already mid-turn on the active stack (a re-entrant pump arrived while this
				// script runs): resuming it again fails in Lua and would stop it (upstream fb93ca61)
				if (_runningFiles.Contains(lf)) continue;
				var prohibit = lf.FrameWaiting && !includeFrameWaiters;
				if (!prohibit)
				{
					bool shouldStop = true;
					bool waitForFrame = false;
					bool hadException = false;
					string? failure = null;
					if (!lf.RunningEventsOnly)
					{
						(waitForFrame, shouldStop) = ResumeScript(lf, (s) =>
						{
							_defaultExceptionCallback(s);
							failure = s;
							hadException = true;
						});
					}
					// lua_scripts and lua_script say the error it last stopped on (issue 571)
					if (failure is not null) lf.LastError = failure;
					// An exception in a main loop should stop everything. The code meant to run each frame cannot be run anymore.
					if (hadException)
						shouldStop = true;
					else
						shouldStop = shouldStop && !lf.ShouldKeepRunning();

					if (shouldStop)
					{
						anyStopped = true;
						lf.Stop();
						_scriptEnvTargets.Remove(lf);
					}

					lf.FrameWaiting = waitForFrame;
				}
			}

			return anyStopped;
		}

		public object[] ExecuteString(string command)
		{
			const string ChunkName = "input"; // shows up in error messages

			// Use LoadString to separate parsing and execution, to tell syntax errors and runtime errors apart
			LuaFunction func;
			try
			{
				// Adding a return is necessary to get out return values of functions and turn expressions ("1+1" etc.) into valid statements
				func = _lua.LoadString($"return {command}", ChunkName);
			}
			catch (Exception)
			{
				// command may be a valid statement without the added "return"
				// if previous attempt couldn't be parsed, run the raw command
				return _lua.DoString(command, ChunkName);
			}

			using (func)
			{
				return func.Call();
			}
		}

		private void ClearCurrentThread()
		{
			lock (ThreadMutex)
			{
				_currentHostThread = null;
			}
		}

		/// <exception cref="InvalidOperationException">attempted to have Lua running in two host threads at once</exception>
		private bool SetCurrentThread(LuaFile luaFile)
		{
			lock (ThreadMutex)
			{
				bool wasNull = _currentHostThread is null;
				if (!wasNull && _currentHostThread != Thread.CurrentThread)
				{
					throw new InvalidOperationException("Can't run lua from two host threads at the same time!");
				}
				_currentHostThread = Thread.CurrentThread;
				return wasNull;
			}
		}

		public (bool WaitForFrame, bool Terminated) ResumeScript(LuaFile lf, Action<string> exceptionCallback)
		{
			// mid-turn already, on this stack: a resume again would fail in Lua ("cannot resume
			// non-suspended coroutine") and stop the script (upstream fb93ca61)
			if (_runningFiles.Contains(lf)) return (lf.FrameWaiting, false);

			var result = (WaitForFrame: false, Terminated: true);
			LuaStatus? execResult = null;
			// upstream 887968f3: code that never waits is still endable - the count
			// hook above raises the stop error as soon as a stop asked for (by any
			// thread, through LuaFile.RequestStop) is seen. This window resumes
			// scripts on the window's thread, so a click cannot arrive mid-loop;
			// the hook is what another thread's request, and Stop() itself, act on.
			var armed = ArmStopHook(lf);
			try
			{
				Sandbox(lf, () => execResult = lf.Thread.Resume(), exceptionCallback);
			}
			finally
			{
				if (armed) DisarmStopHook(lf);
			}
			if (execResult == null) return result;

			if (execResult == LuaStatus.Yield)
				result = (WaitForFrame: FrameAdvanceRequested, Terminated: false);
			else if (execResult != LuaStatus.OK)
				exceptionCallback($"{nameof(lf.Thread.Resume)}() returned {execResult}?");

			FrameAdvanceRequested = false;
			lf.RunningEventsOnly = result.Terminated;
			return result;
		}

		/// <summary>The error a script stopped by Stop, Toggle or Stop All while its code never waited ends on.</summary>
		public const string StopMessage = "it was asked to stop while its code was still running";

		private LuaFunction _stopHook;
		private LuaFunction _debugGetHook;
		private LuaFunction _debugSetHook;

		/// <summary>True while the script whose code runs on this thread was asked to stop (the count hook's question).</summary>
		public bool StopWanted() => _runningFiles.Count is not 0 && _runningFiles.Peek().StopRequested;

		/// <summary>
		/// Puts the stop check on the script's Lua thread as a count hook, unless the
		/// thread already has a hook of its own (an agent chunk's deadline, issue
		/// 571, which stays). Returns whether ours was put, so the resume can take it
		/// off again. Best effort: a hook that cannot be put never breaks the script.
		/// </summary>
		private bool ArmStopHook(LuaFile luaFile)
		{
			try
			{
				var existing = _debugGetHook.Call(luaFile.Thread);
				if (existing.Length is not 0 && existing[0] is not null) return false;
				_debugSetHook.Call(luaFile.Thread, _stopHook, "", 100000);
				return true;
			}
			catch
			{
				return false;
			}
		}

		private void DisarmStopHook(LuaFile luaFile)
		{
			try
			{
				_debugSetHook.Call(luaFile.Thread);
			}
			catch
			{
				// best effort, as arming: a hook left on a yielded thread is taken off at its next resume's end
			}
		}

		public static void Print(params object[] outputs)
		{
			_logToLuaConsoleCallback(outputs);
		}

		private void FrameAdvance()
		{
			if (ProhibitedApis.HasFlag(ApiGroup.YIELDING))
			{
				throw new InvalidOperationException("emu.frameadvance() is not allowed during any callbacks");
			}

			FrameAdvanceRequested = true;
			CurrentFile.Thread.Yield();
		}

		private void EmuYield()
		{
			if (ProhibitedApis.HasFlag(ApiGroup.YIELDING))
			{
				throw new InvalidOperationException("emu.yield() is not allowed during any callbacks");
			}

			CurrentFile.Thread.Yield();
		}
	}
}
