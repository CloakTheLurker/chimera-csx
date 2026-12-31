#nullable enable

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;

using Chimera.Client.Common;
using Chimera.Common;
using Chimera.Display;
using Chimera.Emulation.Common;
using Chimera.Emulation.Common.Engine;
using Chimera.Emulation.Common.Waterbox;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Chimera.Client.GUI
{
	public partial class MainForm
	{
		private McpServerForm? _mcpForm;

		/// <summary>
		/// A seek or an advance_until an agent asked for that is still on its way: the call to answer when
		/// the playback position stops, where it began, where it is to stop at the latest, whether it
		/// also stops when the engine's condition is met, and the movie's length before a seek with
		/// extend added frames (-1 when none were, issue 571).
		/// </summary>
		private (ulong Id, int Start, int Frame, bool Until, int LengthBefore)? _mcpSeek;

		/// <summary>What the window was last asked to move to, by <see cref="McpWindow"/>.</summary>
		private (int Start, int Frame, bool Until, int LengthBefore) _mcpAsked;

		/// <summary>
		/// run_lua with frames (issue 571): the Lua Console the agent's code runs in, and the frame it started on,
		/// while the frames it waits for are played. The call is answered when they stop.
		/// </summary>
		private (LuaConsole Console, int Start)? _mcpLuaFrames;

		/// <summary>
		/// run_lua with frames: the call, the frame it began on and the frame it is to stop on, while the machine
		/// plays. A playback, not a seek: every frame runs the tools, so the agent's script is resumed on each.
		/// </summary>
		/// <summary>With LuaInput it is a lua_input call (issue 876) instead: no script is finished at the
		/// stop, the tap it holds is released and its own answer goes back.</summary>
		private (ulong Id, int Start, int Target, bool LuaInput)? _mcpPlay;

		/// <summary>
		/// The frames a capture_series still has to take pictures of, the next first; null when none is
		/// running. Each is reached by a seek of its own (<see cref="_mcpSeek"/>), and the picture is taken
		/// when the seek has stopped there, with the frame drawn.
		/// </summary>
		private Queue<int>? _mcpPictures;

		/// <summary>
		/// search_steps (issue 571): the steps left to filter on (frame, filter arguments), the
		/// answers of the steps done and how many there were, while the playback position moves
		/// from step to step (<see cref="_mcpSeek"/>). Null when none is running.
		/// </summary>
		private (Queue<(int Frame, string FilterJson)> Steps, List<string> Answers, int Done)? _mcpSearchSteps;

		/// <summary>
		/// diff_memory (issue 571): the call, frame_b and its arguments, and whether frame_a
		/// is done, while the playback position moves between them (<see cref="_mcpSeek"/>).
		/// Null when none is running.
		/// </summary>
		private (ulong Id, int FrameB, string Arguments, bool First)? _mcpDiff;

		/// <summary>
		/// snapshot's states, by id, with the frame and counters each was taken on (issue 571),
		/// and whose session they belong to: another machine starts the list again.
		/// </summary>
		private readonly Dictionary<string, (byte[] Bytes, int Frame, int LagCount, bool IsLag)> _mcpSnapshots = [];
		private int _mcpSnapshotCount;
		private IntPtr _mcpSnapshotSession;

		/// <summary>
		/// draw (issue 731): what an agent has drawn over the picture, as prepared shapes. The kept ones stay
		/// until cleared; the frame ones go when the machine is on another frame, as a script's drawing does.
		/// Display only: nothing drawn is part of the machine, the movie or the game's picture.
		/// </summary>
		// a font for draw's text: a fresh one each time, because the renderer disposes the fonts
		// it is handed when it clears its draw list (ImGui2DRenderer.ClearGCHandles), as GuiApi assumes
		private static Font AgentFont(int size) => new(FontFamily.GenericMonospace, Math.Max(size, 1), FontStyle.Regular, GraphicsUnit.Pixel);
		// the format draw's text is drawn with: a null format is refused by the drawing library (<see cref="IGuiApi"/> pixel text passes its own)
		private static readonly StringFormat McpAgentTextFormat = new(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.MeasureTrailingSpaces };
		private readonly List<JObject> _mcpAgentKept = [];
		private readonly List<JObject> _mcpAgentFrame = [];
		/// <summary>Whether the MCP server had a client at the last render: an agent's held input (issue 876)
		/// is cleared once, when the server stops or its client goes away.</summary>
		private bool _agentInputWasConnected;
		private long _mcpAgentFrameAt = -1;
		private IntPtr _mcpAgentSession;

		/// <summary>
		/// The engine's freeze count (ce_session_freeze_changes) as this window last read or wrote
		/// it, and the session it belongs to (issue 571). While freezes are being read back or
		/// written from the Cheats list, the list's own Changed events must not echo back.
		/// </summary>
		private ulong _mcpFreezeChanges;
		private IntPtr _mcpFreezeSession;
		private bool _mcpFreezesSyncing;

		private IntPtr McpSession => Emulator is WaterboxCore core ? core.SessionHandle : IntPtr.Zero;

		/// <summary>TAStudio as the MCP server's tools see it (<see cref="IMcpWindow"/>).</summary>
		private sealed class McpWindow : IMcpWindow
		{
			private readonly MainForm _main;

			public McpWindow(MainForm main) => _main = main;

			public int Frame => _main.Emulator.Frame;

			public void SeekTo(int frame)
			{
				_main._mcpAsked = (Frame, frame, false, -1);
				// an agent's seek asks no long-seek question: the modal would block this call
				_main.Tools.TAStudio.GoToFrame(frame, agentInitiated: true);
			}

			public void SeekTo(int frame, int lengthBefore)
			{
				_main._mcpAsked = (Frame, frame, false, lengthBefore);
				_main.Tools.TAStudio.GoToFrame(frame, agentInitiated: true);
			}

			public bool SetCondition(string argumentsJson, out string why) => EngineMcp.SetCondition(_main.McpSession, argumentsJson, out why);

			public bool ConditionMet => EngineMcp.ConditionMet(_main.McpSession);

			public void PlayUntil(int frame)
			{
				// The frames are played, not sought: a seek may load a saved state and
				// skip the frames between, while advance_until promises to stop on the
				// first frame to meet its condition. A frame that plays is also one whose
				// read of the input the engine notes, which is what get_input's "polled"
				// reports (issue 691).
				_main._mcpAsked = (Frame, frame, true, -1);
				_main.Tools.TAStudio.GoToFrame(frame, skipLoadState: true, agentInitiated: true);
			}

			public void PlayFrames(int frames) => _main.McpPlayFrames(frames);

			public void PlayFramesForLuaInput(int frames) => _main.McpPlayFrames(frames, luaInput: true);

			public void TakePictures(IReadOnlyList<int> frames)
			{
				_main._mcpPictures = new(frames);
				SeekTo(frames[0]);
			}

			public int SaveBranch(string note) => _main.Tools.TAStudio.AddBranchWithNote(note);

			public void LoadBranch(int number) => _main.Tools.TAStudio.LoadBranchByIndex(number - 1);
		}

		/// <summary>Chimera's main window as the MCP server's tools see it (<see cref="IMcpChimera"/>).</summary>
		private sealed class McpChimera : IMcpChimera
		{
			private readonly MainForm _main;

			public McpChimera(MainForm main) => _main = main;

			public int Frame => _main.Emulator.IsNull() ? -1 : _main.Emulator.Frame;

			public bool Paused => _main.EmulatorPaused;

			public void Pause() => _main.PauseEmulator();

			public void Resume() => _main.UnpauseEmulator();

			public JObject ServerInfo() => _main.McpServerInfo();

			public string ProjectsFolder => _main.Config.PathEntries.MovieAbsolutePath();

			public string? SaveProject(string path)
			{
				if (!_main.Tools.Has<TAStudio>()) return "TAStudio is not open";
				var saved = _main.Tools.TAStudio.SaveProjectAs(path);
				return saved.IsError ? $"{saved.UserFriendlyErrorMessage()} {saved.Exception?.Message}".Trim() : null;
			}

			public string? CloseProject()
			{
				_main.CloseProject();
				return _main.Emulator.IsNull() ? null : "something asked to keep it open";
			}

			public McpProjectMade CreateProject(McpProjectRequest request) => _main.McpCreateProject(request);

			public IReadOnlyList<LibraryFunction>? LuaFunctions() => _main.McpLuaConsole()?.Documentation;

			public (object[] Results, string? Error, string Output) RunLua(string code, double seconds)
			{
				var console = _main.McpLuaConsole()!;
				var (results, error) = console.RunForAgent(code, seconds);
				return (results, error, console.TakeOutputForAgent());
			}

			public (bool Running, string? Error, string Output) LuaScript(string path, bool stop)
			{
				var console = _main.McpLuaConsole()!;
				string? error = null;
				if (stop) console.RemoveLuaFile(path);
				else error = console.StartScriptForAgent(path);
				var running = console.ScriptRunning(path);
				return (running, running || stop ? null : (error ?? console.LastErrorFor(path)), console.TakeOutputForAgent());
			}

			public McpLuaConsolePage LuaConsole(long since, int limit)
				=> _main.McpLuaConsole()!.ConsoleForAgent(since, limit);

			public IReadOnlyList<McpLuaScript> LuaScripts() => _main.McpLuaConsole()!.ScriptsForAgent();

			public (bool Waiting, object[] Results, string? Error, string Output) StartLuaFrames(string code, double seconds)
			{
				var console = _main.McpLuaConsole()!;
				var (waiting, results, error) = console.StartScriptForAgentAcrossFrames(code, seconds);
				_main._mcpLuaFrames = waiting ? (console, _main.Emulator.Frame) : null;
				return (waiting, results, error, console.TakeOutputForAgent());
			}

			public (bool Ended, object[] Results, string? Error, string Output) FinishLuaFrames()
			{
				if (_main._mcpLuaFrames is not { } frames) return (false, [ ], null, "");
				_main._mcpLuaFrames = null;
				var (ended, results, error) = frames.Console.FinishScriptForAgentAcrossFrames();
				return (ended, results, error, frames.Console.TakeOutputForAgent());
			}

			public (object[] Results, string? Error, string Output) RunLuaInScript(string script, string code, double seconds)
			{
				var console = _main.McpLuaConsole()!;
				var (results, error) = console.RunInScriptForAgent(script, code, seconds);
				return (results, error, console.TakeOutputForAgent());
			}

			public (bool Waiting, object[] Results, string? Error, string Output) StartLuaFramesInScript(string script, string code, double seconds)
			{
				var console = _main.McpLuaConsole()!;
				var (waiting, results, error) = console.StartInScriptForAgentAcrossFrames(script, code, seconds);
				_main._mcpLuaFrames = waiting ? (console, _main.Emulator.Frame) : null;
				return (waiting, results, error, console.TakeOutputForAgent());
			}

			public AgentHostInput AgentInput => _main.InputManager.AgentInput;

			public (long X, long Y, long Buttons, long Wheel, bool AgentActive) AgentMouseState()
			{
				if (_main.InputManager.AgentInput.MouseActive)
				{
					var mouse = _main.InputManager.AgentInput.MouseState;
					return (mouse.X, mouse.Y, mouse.Buttons, mouse.Wheel, true);
				}
				if (_main.InputManager.GetMainFormMouseInfo is not { } mouseInfo) return (0, 0, 0, 0, false);
				var (pos, scroll, lmb, mmb, rmb, x1mb, x2mb) = mouseInfo();
				var p = _main.DisplayManager.UntransformPoint(pos);
				long buttons = (lmb ? AgentHostInput.MouseLeft : 0) | (mmb ? AgentHostInput.MouseMiddle : 0)
					| (rmb ? AgentHostInput.MouseRight : 0) | (x1mb ? AgentHostInput.MouseX1 : 0) | (x2mb ? AgentHostInput.MouseX2 : 0);
				return (p.X, p.Y, buttons, scroll, false);
			}

			public IReadOnlyList<string> HeldHostKeys()
				=> _main.InputManager.AgentInput.EffectiveKeys(
					_main.InputManager.HostInputCoalescer.BoolButtons().Where(static kvp => kvp.Value).Select(static kvp => kvp.Key));

			public void YieldTurnForAgent() => _main.McpLuaConsole()?.ResumeScripts(false);

			public string TakeLuaOutput() => _main.McpLuaConsole()?.TakeOutputForAgent() ?? "";
		}

		/// <summary>
		/// The Lua Console, opened as a person opens it when it is not open: the agent's Lua runs there, where the
		/// person sees it (issue 355). Null when Lua cannot run in this Chimera.
		/// </summary>
		private LuaConsole? McpLuaConsole()
			=> LuaLibraries.IsAvailable ? Tools.Load<LuaConsole>(focus: false) : null;

		/// <summary>
		/// create_project: the New Project wizard, never shown, given the agent's answers
		/// (<see cref="NewProjectWizard.CompleteForAgent"/>), and the project it makes opened as one made by
		/// hand is. The firmware it found is remembered as the wizard's always is.
		/// </summary>
		private McpProjectMade McpCreateProject(McpProjectRequest request)
		{
			ScanForCorePackages();
			List<string> folders = [ Config.PathEntries.FirmwareAbsolutePath() ];
			if (request.FirmwareFolder is { } extra) folders.Add(extra);
			using var wizard = MakeNewProjectWizard(folders);
			var outcome = wizard.CompleteForAgent(request.Core,
				Config.DefaultCoreBuilds.TryGetValue(request.Core, out var preferred) ? preferred : null,
				request.System, request.Files, request.Games, request.Settings, request.Firmware);
			if (!outcome.Made || wizard.CreatedProject is not { } project)
			{
				return new()
				{
					Refusal = outcome.Refusal,
					Missing = outcome.Missing.Count is 0 ? null : new JArray(outcome.Missing.Select(static m => new JObject
					{
						["id"] = m.Id,
						["name"] = m.Name,
						["accepted"] = new JArray(m.Accepted.Select(static d => new JObject
						{
							["file"] = d.Name,
							["size"] = d.Size,
							["sha1"] = d.Sha1,
						})),
					})),
					Searched = outcome.Missing.Count is 0 ? null : new JArray(outcome.Searched),
				};
			}
			// the project open now gives way, and what it had not saved the agent said may go
			if (request.DiscardUnsaved && MovieSession.Movie is ITasMovie open) open.ClearChanges();
			RememberWizardFirmware(wizard);
			if (!LoadNewProject(project) || Emulator.IsNull())
			{
				return new() { Refusal = "The project was made, but its machine did not start." };
			}
			var opened = JObject.Parse(McpHostStatus());
			opened["core"] = Emulator.Attributes().CoreName;
			opened["system"] = Emulator.SystemId;
			opened["frame"] = Emulator.Frame;
			opened["movie_length"] = MovieSession.Movie.FrameCount;
			return new() { Opened = opened };
		}

		/// <summary>server_info: this build, and the folders it reads and writes.</summary>
		private JObject McpServerInfo()
		{
			JObject engine;
			try
			{
				engine = JObject.Parse(ChimeraEngine.BuildInfo);
			}
			catch (JsonException)
			{
				engine = new() { ["text"] = ChimeraEngine.BuildInfo };
			}
			// the connected chimera-mcp's build beside this one's: "older" is one from before
			// 2026-11-12, which does not say (issue 571)
			var commit = engine["commit"]?.Value<string>() ?? "";
			var mcpBuild = EngineMcp.ClientBuild;
			var info = new JObject
			{
				["chimera"] = VersionInfo.GetBuildName(),
				["commit"] = VersionInfo.GIT_HASH,
				["engine"] = engine,
				["window"] = true,
				["program_folder"] = AppContext.BaseDirectory,
				["config_file"] = _getConfigPath(),
				["folders"] = new JObject
				{
					["projects"] = Config.PathEntries.MovieAbsolutePath(),
					["cores"] = new JArray(CorePackageDiscovery.SearchPaths(Config)),
					["firmware"] = Config.PathEntries.FirmwareAbsolutePath(),
					["lua"] = Config.PathEntries.LuaAbsolutePath(),
				},
				["mcp_name"] = EngineMcp.Endpoint,
				["chimera_mcp_build"] = mcpBuild,
				["chimera_mcp_up_to_date"] = commit.Length > 0 && mcpBuild == commit,
			};
			// the matching chimera-mcp's path, and - when the connected one is another build - the exact
			// mismatch the engine reports (issue 876): its paths and the tools each side lacks
			if (EngineMcp.ProgramPath is { Length: > 0 } programPath) info["chimera_mcp_path"] = programPath;
			if (EngineMcp.ClientMismatchJson is { Length: > 0 } mismatchJson)
			{
				try
				{
					var mismatch = JObject.Parse(mismatchJson);
					info["chimera_mcp_mismatch"] = mismatch;
					if (mismatch["connected_chimera_mcp"] is { } connected) info["chimera_mcp_connected_path"] = connected.DeepClone();
					if (mismatch["missing_tools"] is { } missing) info["chimera_mcp_missing_tools"] = missing.DeepClone();
					if (mismatch["extra_tools"] is { } extra) info["chimera_mcp_extra_tools"] = extra.DeepClone();
				}
				catch (JsonException)
				{
					// the engine's own JSON did not parse: say the mismatch without its details
					info["chimera_mcp_mismatch"] = mismatchJson;
				}
			}
			return info;
		}

		/// <summary>
		/// Tools &gt; MCP Server... (docs/mcp-server.md): the window where the server that lets an
		/// AI agent work on the open project is started, watched and stopped. Chimera never
		/// starts it otherwise, except when it is launched with --mcp-server, and nothing
		/// remembers that it was started: every run begins with it stopped.
		/// </summary>
		private void McpServerMenuItem_Click(object sender, EventArgs e)
		{
			if (_mcpForm is null or { IsDisposed: true })
			{
				_mcpForm = new McpServerForm(Config);
				_mcpForm.ServerToggled += UpdateWindowTitle;
				_mcpForm.Show(this);
			}
			else
			{
				_mcpForm.Activate();
			}
		}

		/// <summary>
		/// Names this Chimera's own chimera-mcp, the path in the set-up line of Tools &gt; MCP Server...,
		/// to an agent whose chimera-mcp is from another build (issue 571).
		/// </summary>
		private static void NameMcpProgram() => EngineMcp.SetProgram(McpServerForm.ProgramPath);

		/// <summary>--mcp-server: the same as pressing Start in Tools &gt; MCP Server..., for a run nobody clicks in.</summary>
		private void StartMcpServerFromCommandLine()
		{
			if (EngineMcp.Start(out var error))
			{
				// the tick box as it was left, or --mcp-allow-changes, which ticks it for a run nobody clicks in
				EngineMcp.ChangesAllowed = Config.McpAllowChanges || _argParser.mcpAllowChanges;
				// and the tools as they were left in Choose Tools... (issue 732)
				EngineMcp.SetToolsOff(Config.McpToolsOff);
				Console.WriteLine($"[mcp] the server is started at {EngineMcp.Endpoint}");
				UpdateWindowTitle();
			}
			else
			{
				Console.Error.WriteLine($"[mcp] --mcp-server: the server could not be started: {error}");
			}
		}

		/// <summary>
		/// Once per pass of the main loop: when an agent's call waits, the engine runs it here, on the
		/// thread that runs the machine and between two frames. The engine answers what needs only the
		/// machine; a call that needs the movie as this window holds it is handed back and answered
		/// by <see cref="McpHostTools"/>.
		/// </summary>
		private void ServiceMcp()
		{
			var tastudio = !Emulator.IsNull() && Tools.Has<TAStudio>();
			IMcpWindow? window = tastudio ? new McpWindow(this) : null;
			var session = McpSession;
			var movie = MovieSession.Movie;
			var active = movie.IsActive();
			if (_mcpPlay is { Id: not 0 } play)
			{
				// run_lua with frames: the machine is playing, and its tools run on every frame. It is stopped
				// on the frame it was told to, or at the movie's end, and the script's answer goes back then.
				if (window is null || !active || movie is not ITasMovie playMovie)
				{
					if (play.LuaInput) McpHostTools.ReleaseLuaInputTap(new McpChimera(this));
					EngineMcp.Answer(session, play.Id, "The project was closed while the frames were playing.", isError: true);
					_mcpPlay = null;
				}
				else if (EngineMcp.Cancelled(play.Id))
				{
					// The agent's program gave up on the call: the machine stops where it is, the
					// script's run ends, and the engine words the answer and keeps it in the log (issue 693).
					PauseEmulator();
					McpChimera luaChimera = new(this);
					if (play.LuaInput) McpHostTools.ReleaseLuaInputTap(luaChimera);
					else luaChimera.FinishLuaFrames();
					EngineMcp.Answer(session, play.Id, "", isError: true);
					_mcpPlay = null;
				}
				else if (!EmulatorPaused && Emulator.Frame < play.Target && Emulator.Frame < playMovie.InputLogLength - 1)
				{
					return;
				}
				else
				{
					PauseEmulator();
					try
					{
						McpChimera luaChimera = new(this);
						var played = Math.Max(0, Emulator.Frame - play.Start);
						if (play.LuaInput)
						{
							// lua_input with frames (issue 876): the tap is released, then its answer goes back
							EngineMcp.Answer(session, play.Id,
								McpHostTools.LuaInputFramesAnswer(window, luaChimera, played),
								isError: false);
						}
						else
						{
							var (ended, results, error, output) = luaChimera.FinishLuaFrames();
							EngineMcp.Answer(session, play.Id,
								McpHostTools.LuaFramesAnswer(window, played, ended, ended ? results : Array.Empty<object>(), error, output),
								isError: error is not null);
						}
					}
					catch (Exception ex)
					{
						// the console was closed while the code ran: the agent is told, not left waiting
						EngineMcp.Answer(session, play.Id, $"The Lua Console was closed while the code ran: {ex.Message}", isError: true);
					}
					_mcpPlay = null;
				}
			}
			if (_mcpSeek is { } seek)
			{
				// A seek runs over many passes of this loop, one frame a pass. Its call is answered when
				// the playback position has stopped, and nothing else of the agent's is run before that.
				// advance_until stops it early: the engine is asked after every frame whether the
				// condition is met.
				if (tastudio && Tools.TAStudio.SeekInProgress)
				{
					if (EngineMcp.Cancelled(seek.Id))
					{
						// The agent's program gave up on the call: the machine stops where it is, on
						// its way or on a frame of a capture_series, and the engine words the answer
						// and keeps it in the log (issue 693).
						Tools.TAStudio.StopSeeking();
						PauseEmulator();
						EngineMcp.Answer(session, seek.Id, "", isError: true);
						_mcpSeek = null;
						_mcpPictures = null;
						_mcpSearchSteps = null;
						_mcpDiff = null;
						return;
					}
					if (!seek.Until || !EngineMcp.ConditionMet(session)) return;
					Tools.TAStudio.StopSeeking();
					PauseEmulator();
				}
				if (window is null || !active || movie is not ITasMovie tasMovie)
				{
					EngineMcp.Answer(session, seek.Id, "The project was closed while the playback position was moving.", isError: true);
				}
				else if (_mcpDiff is { } diffState)
				{
					// frame_a: the range kept; frame_b: what changed in it (issue 571)
					if (window.Frame != seek.Frame)
					{
						var interrupted = McpHostTools.SeekAnswer(window, tasMovie, seek.Frame, out _);
						EngineMcp.Answer(session, seek.Id, interrupted, isError: true);
					}
					else if (!EngineMcp.DiffMemory(session, diffState.First ? 0 : 1, diffState.Arguments, out var said))
					{
						EngineMcp.Answer(session, seek.Id, said, isError: true);
					}
					else if (diffState.First)
					{
						_mcpDiff = (diffState.Id, diffState.FrameB, diffState.Arguments, false);
						window.SeekTo(diffState.FrameB);
						_mcpSeek = (seek.Id, _mcpAsked.Start, _mcpAsked.Frame, false, _mcpAsked.LengthBefore);
						return;
					}
					else
					{
						EngineMcp.Answer(session, seek.Id, said, isError: false);
					}
				}
				else if (_mcpSearchSteps is { } stepsState)
				{
					// on a step's frame: its filter there, then on to the next step (issue 571)
					if (window.Frame != seek.Frame)
					{
						var interrupted = McpHostTools.SeekAnswer(window, tasMovie, seek.Frame, out _);
						EngineMcp.Answer(session, seek.Id, $"Step {stepsState.Done + 1}: {interrupted}", isError: true);
					}
					else if (!EngineMcp.SearchStep(session, stepsState.Done + 1, stepsState.Steps.Peek().FilterJson, out var said))
					{
						EngineMcp.Answer(session, seek.Id, said, isError: true);
					}
					else
					{
						stepsState.Answers.Add(said);
						stepsState.Steps.Dequeue();
						stepsState.Done++;
						_mcpSearchSteps = stepsState;
						if (stepsState.Steps.Count > 0)
						{
							window.SeekTo(stepsState.Steps.Peek().Frame);
							_mcpSeek = (seek.Id, _mcpAsked.Start, _mcpAsked.Frame, false, _mcpAsked.LengthBefore);
							return;
						}
						EngineMcp.Answer(session, seek.Id, "{\"steps\":[" + string.Join(",", stepsState.Answers) + "]}", isError: false);
					}
				}
				else if (_mcpPictures is { } pictures)
				{
					// on a frame of a capture_series: its picture, then on to the next
					string? failed = null;
					if (window.Frame != pictures.Peek())
					{
						failed = $"The playback position stopped on frame {window.Frame}, not on frame {pictures.Peek()}: the pictures were interrupted.";
					}
					else if (!EngineMcp.Capture(session, seek.Id, window.Frame, out var why))
					{
						failed = $"The picture of frame {window.Frame} was not taken: {why}";
					}
					else
					{
						pictures.Dequeue();
						if (pictures.Count is not 0)
						{
							window.SeekTo(pictures.Peek());
							_mcpSeek = (seek.Id, _mcpAsked.Start, _mcpAsked.Frame, false, _mcpAsked.LengthBefore);
							return;
						}
					}
					EngineMcp.Answer(session, seek.Id, failed ?? McpHostTools.PicturesAnswer(window, tasMovie), isError: failed is not null);
				}
				else if (seek.Until)
				{
					EngineMcp.Answer(session, seek.Id, McpHostTools.UntilAnswer(window, tasMovie, seek.Start, seek.Frame), isError: false);
				}
				else
				{
					var arrived = McpHostTools.SeekAnswer(window, tasMovie, seek.Frame, seek.LengthBefore, out var interrupted);
					EngineMcp.Answer(session, seek.Id, arrived, interrupted);
				}
				_mcpSeek = null;
				_mcpPictures = null;
				_mcpSearchSteps = null;
				_mcpDiff = null;
			}
			if (!EngineMcp.Pending) return;
			McpChimera chimera = new(this);
			for (;;)
			{
				// asked again for every call: one that closed the project leaves no machine for the next
				tastudio = !Emulator.IsNull() && Tools.Has<TAStudio>();
				window = tastudio ? new McpWindow(this) : null;
				session = McpSession;
				movie = MovieSession.Movie;
				active = movie.IsActive();
				var log = active && movie.GetLogEntries() is EngineStringLog entries ? entries.Engine.Handle : IntPtr.Zero;
				EngineMcp.SetCoresFolders(CorePackageDiscovery.SearchPaths(Config));
				// the agent's freeze and unfreeze change the engine's list: the Cheats window's
				// is read back from it, so the person sees them and a restart keeps them (issue 571)
				var frozeBefore = session != IntPtr.Zero ? EngineMcp.FreezeChanges(session) : 0;
				var served = EngineMcp.Service(session, log, McpHostStatus(), out var id, out var tool, out var arguments);
				if (session != IntPtr.Zero && McpSession == session && EngineMcp.FreezeChanges(session) != frozeBefore)
				{
					ReadFreezesFromEngine(session);
				}
				if (!served) break;
				string? text;
				bool isError;
				try
				{
					// screenshot with layers "with_lua" is this window's own picture, answered as an image
					if (tool == "screenshot" && arguments.Contains("\"with_lua\""))
					{
						McpAnswerShownPicture(session, id);
						continue;
					}
					// snapshot and restore: the machine kept by an id, put back without the movie (issue 571)
					if (tool == "snapshot")
					{
						McpDoSnapshot(id, window);
						continue;
					}
					if (tool == "restore")
					{
						McpDoRestore(id, window, arguments);
						continue;
					}
					// diff_memory: to frame_a, keep the range, to frame_b, answer what changed (issue 571)
					if (tool == "diff_memory")
					{
						if (McpBeginDiffMemory(id, window, arguments)) return;
						continue;
					}
					// search_steps: seek, filter, seek, filter... answered when the last step is done (issue 571)
					if (tool == "search_steps")
					{
						if (McpBeginSearchSteps(id, window, arguments)) return;
						continue;
					}
					// draw: shapes over the picture, display only (issue 731)
					if (tool == "draw")
					{
						McpDoDraw(id, arguments);
						continue;
					}
					// the Trace Logger window, scriptable: open it, start and stop the core's tracing, log to a file
					if (tool is "trace_open" or "trace_start" or "trace_stop" or "trace_logtofile" or "trace_clear")
					{
						McpDoTrace(id, tool, arguments);
						continue;
					}
					text = McpHostTools.Run(active ? movie as ITasMovie : null, window, tool, arguments, out isError, chimera);
				}
				catch (Exception ex)
				{
					// the agent is told, and the session goes on
					text = $"Chimera could not run '{tool}': {ex.Message}";
					isError = true;
				}
				if (text is null)
				{
					if (_mcpPlay is { } playing)
					{
						// run_lua with frames has begun playing: answered above, where it stops
						_mcpPlay = (id, playing.Start, playing.Target, playing.LuaInput);
					}
					else
					{
						// a seek or an advance_until has begun: answered above, on the pass where it stops
						_mcpSeek = (id, _mcpAsked.Start, _mcpAsked.Frame, _mcpAsked.Until, _mcpAsked.LengthBefore);
					}
					return;
				}
				// the machine as it is now: a closed project's session is gone
				EngineMcp.Answer(McpSession, id, text, isError);
				// what the agent changed is shown at once, as a change made by hand is
				if (!Emulator.IsNull() && Tools.Has<TAStudio>() && !isError && !tool.StartsWith("list_", StringComparison.Ordinal)) Tools.TAStudio.RefreshDialog();
			}
		}

		/// <summary>
		/// The Cheats list changed: the engine's list is made the same, so an agent's list_freezes
		/// shows the person's freezes and a freeze the person switches off stops in the engine too
		/// (issue 571). The engine applies its list before every frame; this window's Pulse applies
		/// its own, so a freeze is written twice with the same value while both lists hold it.
		/// </summary>
		private void SyncFreezesAfterCheatChange(object sender, CheatCollection.CheatListEventArgs e) => SyncFreezesToEngine();

		/// <summary>Writes the Cheats list into the engine's freezes on the running session (issue 571).</summary>
		private void SyncFreezesToEngine()
		{
			if (_mcpFreezesSyncing) return;
			var session = McpSession;
			if (session == IntPtr.Zero || Emulator.IsNull()) return;
			_mcpFreezesSyncing = true;
			try
			{
				EngineMcp.UnfreezeAll(session);
				foreach (var cheat in CheatList)
				{
					if (cheat.IsSeparator) continue;
					int at;
					if (cheat.IsPropertyFreeze)
					{
						var property = EngineMcp.PropertyFind(session, cheat.PropertyElementName, out var element);
						if (property < 0) continue;
						at = EngineMcp.FreezeProperty(session, property, element, cheat.ValueStr ?? "");
					}
					else
					{
						if (cheat.Domain is null || cheat.Address is null) continue;
						var size = (int) cheat.Size;
						if (size is < 1 or > 4) continue;
						var domain = -1;
						for (var d = 0; d < EngineMcp.DomainCount(session) && domain < 0; d++)
						{
							if (EngineMcp.DomainName(session, d) == cheat.Domain.Name) domain = d;
						}
						if (domain < 0) continue;
						var (kind, compare) = FreezeCompareOf(cheat);
						at = EngineMcp.Freeze(session, domain, cheat.Address.Value, size, cheat.BigEndian ?? false,
							(ulong) (uint) (cheat.Value ?? 0), kind, compare);
					}
					if (at >= 0 && !cheat.Enabled) EngineMcp.FreezeEnable(session, at, false);
				}
				_mcpFreezeChanges = EngineMcp.FreezeChanges(session);
				_mcpFreezeSession = session;
			}
			finally
			{
				_mcpFreezesSyncing = false;
			}
		}

		/// <summary>
		/// The engine's freezes, read back into the Cheats list (issue 571): an agent's freeze and
		/// unfreeze changed them, and the person sees them in the Cheats window; a restart puts
		/// this list back on the machine. A separator the person made is not in the engine's list,
		/// so it goes; an 8-byte freeze has no watch here to hold it, so it stays the engine's alone.
		/// </summary>
		private void ReadFreezesFromEngine(IntPtr session)
		{
			if (_mcpFreezesSyncing || Emulator.IsNull()) return;
			var domains = Emulator.AsMemoryDomains();
			if (domains is null) return;
			var properties = Emulator.ServiceProvider.GetService<IGameProperties>();
			JArray? table = null;
			try
			{
				table = JObject.Parse(EngineMcp.PropertyTable(session))["properties"] as JArray;
			}
			catch (JsonException)
			{
			}
			var list = new List<Cheat>();
			for (var i = 0; i < EngineMcp.FreezeCount(session); i++)
			{
				var info = EngineMcp.FreezeAt(session, i);
				if (info is null) continue;
				var enabled = EngineMcp.FreezeEnabled(session, i);
				if (info.Property >= 0)
				{
					var name = table is not null && info.Property < table.Count ? table[info.Property]["name"]?.Value<string>() : null;
					if (name is null) continue;
					if (info.Element > 0) name += $"[{info.Element}]";
					var watch = PropertyWatch.Find(properties, domains, name);
					if (watch is null) continue;
					list.Add(new Cheat(watch, info.Text, enabled));
				}
				else
				{
					if (info.Size is < 1 or > 4) continue;
					var domain = domains[EngineMcp.DomainName(session, info.Domain)];
					if (domain is null) continue;
					var watch = Watch.GenerateWatch(domain, info.Address, (WatchSize) info.Size, WatchDisplayType.Unsigned, info.BigEndian);
					int? compare = info.CompareKind is not 0 ? unchecked((int) info.Compare) : null;
					list.Add(new Cheat(watch, unchecked((int) info.Value), compare, enabled, FreezeCompareType(info.CompareKind)));
				}
			}
			_mcpFreezesSyncing = true;
			try
			{
				CheatList.ReplaceWith(list);
			}
			finally
			{
				_mcpFreezesSyncing = false;
			}
			_mcpFreezeChanges = EngineMcp.FreezeChanges(session);
			_mcpFreezeSession = session;
		}

		/// <summary>The engine's comparison kind for a Cheats freeze: "compare OP now" (engine.h, issue 571).</summary>
		private static (int Kind, ulong Compare) FreezeCompareOf(Cheat cheat)
		{
			if (cheat.Compare is not { } compare) return (0, 0);
			var kind = cheat.ComparisonType switch
			{
				Cheat.CompareType.Equal => 1,
				Cheat.CompareType.NotEqual => 2,
				Cheat.CompareType.GreaterThan => 3,
				Cheat.CompareType.GreaterThanOrEqual => 4,
				Cheat.CompareType.LessThan => 5,
				Cheat.CompareType.LessThanOrEqual => 6,
				_ => 1,
			};
			return (kind, (ulong) (uint) compare);
		}

		/// <summary>The Cheats comparison for an engine kind: "compare OP now" (engine.h, issue 571).</summary>
		private static Cheat.CompareType FreezeCompareType(int kind)
			=> kind switch
			{
				1 => Cheat.CompareType.Equal,
				2 => Cheat.CompareType.NotEqual,
				3 => Cheat.CompareType.GreaterThan,
				4 => Cheat.CompareType.GreaterThanOrEqual,
				5 => Cheat.CompareType.LessThan,
				6 => Cheat.CompareType.LessThanOrEqual,
				_ => Cheat.CompareType.None,
			};

		/// <summary>Another machine than the snapshots were taken on starts their list again (issue 571).</summary>
		private void McpSnapshotsForSession()
		{
			if (_mcpSnapshotSession != McpSession)
			{
				_mcpSnapshots.Clear();
				_mcpSnapshotCount = 0;
				_mcpSnapshotSession = McpSession;
			}
		}

		/// <summary>
		/// draw (issue 731): the shapes the engine checked (a prepared step: shapes, keep, clear, frame),
		/// kept until cleared or for the frame they were drawn on. The most kept at once is 10000 in each
		/// list; a program that keeps a shape every frame loses its oldest.
		/// </summary>
		private void McpDoDraw(ulong id, string argumentsJson)
		{
			const int mostKept = 10000;
			JObject step;
			try
			{
				step = JObject.Parse(argumentsJson);
			}
			catch (JsonException)
			{
				EngineMcp.Answer(McpSession, id, "The arguments are not a JSON object.", isError: true);
				return;
			}
			if (McpSession != _mcpAgentSession)
			{
				_mcpAgentSession = McpSession;
				_mcpAgentKept.Clear();
				_mcpAgentFrame.Clear();
				_mcpAgentFrameAt = -1;
			}
			if (step["clear"] is { Type: JTokenType.Boolean } clearFlag && (bool) clearFlag!)
			{
				_mcpAgentKept.Clear();
				_mcpAgentFrame.Clear();
				// shapes already queued on the surface would still be drawn once: clear it (scripts redraw next pass)
				DisplayManager.ClearApiSurfaces();
			}
			var frame = step["frame"] is { Type: JTokenType.Integer } at ? (long) at! : -1;
			// shapes of a frame the machine has left are gone
			if (frame != _mcpAgentFrameAt) _mcpAgentFrame.Clear();
			_mcpAgentFrameAt = frame;
			var keep = step["keep"] is { Type: JTokenType.Boolean } keepFlag && (bool) keepFlag!;
			var drawn = 0;
			if (step["shapes"] is JArray shapes)
			{
				foreach (var shape in shapes.OfType<JObject>())
				{
					(keep ? _mcpAgentKept : _mcpAgentFrame).Add(shape);
					drawn++;
				}
			}
			var dropped = 0;
			foreach (var part in new[] { _mcpAgentKept, _mcpAgentFrame })
			{
				if (part.Count <= mostKept) continue;
				dropped += part.Count - mostKept;
				part.RemoveRange(0, part.Count - mostKept);
			}
			ApplyMcpAgentShapes();
			var answer = new JObject
			{
				["drawn"] = drawn,
				["kept"] = _mcpAgentKept.Count,
				["this_frame"] = _mcpAgentFrame.Count,
				["frame"] = frame,
			};
			if (dropped > 0) answer["dropped_oldest"] = dropped;
			EngineMcp.Answer(McpSession, id, answer.ToString(Formatting.None), isError: false);
		}

		/// <summary>
		/// Puts what an agent drew on the picture (issue 731), over what Lua scripts draw, on the core's
		/// surface: called at each render, and when shapes are added, so a paused machine shows them at once.
		/// Shapes for a frame the machine has left are dropped first, as a script's are.
		/// </summary>
		private void ApplyMcpAgentShapes()
		{
			// what an agent held goes with the server, and with its client (issue 876): cleared once,
			// when the connected state is left, as what was drawn is below
			if (EngineMcp.State is EngineMcp.ServerState.Connected) _agentInputWasConnected = true;
			else if (_agentInputWasConnected)
			{
				_agentInputWasConnected = false;
				InputManager.AgentInput.Clear();
			}
			if (_mcpAgentKept.Count is 0 && _mcpAgentFrame.Count is 0) return;
			// what was drawn goes with the server (issue 731)
			if (EngineMcp.State is EngineMcp.ServerState.Stopped)
			{
				_mcpAgentKept.Clear();
				_mcpAgentFrame.Clear();
				DisplayManager.ClearApiSurfaces();
				return;
			}
			if (Emulator.IsNull()) return;
			// another machine: what was drawn on the last one's picture goes
			if (McpSession != _mcpAgentSession)
			{
				_mcpAgentSession = McpSession;
				_mcpAgentKept.Clear();
				_mcpAgentFrame.Clear();
				_mcpAgentFrameAt = -1;
				return;
			}
			var now = (long) Emulator.Frame;
			if (_mcpAgentFrame.Count > 0 && now != _mcpAgentFrameAt) _mcpAgentFrame.Clear();
			if (_mcpAgentKept.Count is 0 && _mcpAgentFrame.Count is 0) return;
			I2DRenderer renderer;
			try
			{
				renderer = DisplayManager.GetApi2DRenderer(DisplaySurfaceID.EmuCore);
			}
			catch (Exception)
			{
				return;
			}
			foreach (var shape in _mcpAgentKept) DrawAgentShape(renderer, shape);
			foreach (var shape in _mcpAgentFrame) DrawAgentShape(renderer, shape);
		}

		private static int AgentInt(JObject shape, string name)
			=> shape[name] is { Type: JTokenType.Float or JTokenType.Integer } v ? (int) Math.Round((double) v!) : 0;

		private static Color? AgentColor(JObject shape, string name)
		{
			if (shape[name] is not { Type: JTokenType.String } s || (string) s! is not { Length: 9 } text) return null;
			try
			{
				var value = Convert.ToUInt32(text.Substring(1), 16);
				return Color.FromArgb((int) (value >> 24), (int) (value >> 16) & 0xFF, (int) (value >> 8) & 0xFF, (int) value & 0xFF);
			}
			catch (Exception)
			{
				return null;
			}
		}

		private void DrawAgentShape(I2DRenderer renderer, JObject shape)
		{
			try
			{
				var x = AgentInt(shape, "x");
				var y = AgentInt(shape, "y");
				switch ((string?) shape["k"])
				{
					case "line":
						if (AgentColor(shape, "line") is { } lineColor)
							renderer.DrawLine(lineColor, x, y, AgentInt(shape, "x2"), AgentInt(shape, "y2"));
						break;
					case "rect":
					{
						var w = Math.Max(AgentInt(shape, "w"), 0);
						var h = Math.Max(AgentInt(shape, "h"), 0);
						// filled whole, then the outline over it: an inset fill (GuiApi's) fills nothing of a 1x1 pixel
						if (AgentColor(shape, "fill") is { } fill) renderer.FillRectangle(fill, x, y, w, h);
						if (AgentColor(shape, "line") is { } stroke) renderer.DrawRectangle(stroke, x, y, w + 1, h + 1);
						break;
					}
					case "ellipse":
					{
						var w = Math.Max(AgentInt(shape, "w"), 0);
						var h = Math.Max(AgentInt(shape, "h"), 0);
						if (AgentColor(shape, "fill") is { } fill) renderer.FillEllipse(fill, x, y, w, h);
						if (AgentColor(shape, "line") is { } stroke) renderer.DrawEllipse(stroke, x, y, w + 1, h + 1);
						break;
					}
					case "text":
					{
						var text = (string?) shape["text"] ?? "";
						var size = shape["size"] is { Type: JTokenType.Integer } s ? (int) (long) s! : 12;
						var fore = AgentColor(shape, "color") ?? Color.White;
						var back = AgentColor(shape, "back");
						if (back is { } backColor)
						{
							using var bmp = new Bitmap(1, 1);
							using var g = Graphics.FromImage(bmp);
							using var measure = AgentFont(size);
							var measured = g.MeasureString(text, measure).ToSize();
							renderer.FillRectangle(backColor, x, y, measured.Width + 2, measured.Height);
						}
						if (shape["outline"] is { Type: JTokenType.Boolean } outline && (bool) outline!)
						{
							var edge = back ?? Color.Black;
							for (var dx = -1; dx <= 1; dx++)
								for (var dy = -1; dy <= 1; dy++)
								{
									if (dx is 0 && dy is 0) continue;
									renderer.DrawString(text, AgentFont(size), edge, x + dx, y + dy, McpAgentTextFormat, TextRenderingHint.SingleBitPerPixelGridFit);
								}
						}
						renderer.DrawString(text, AgentFont(size), fore, x, y, McpAgentTextFormat, TextRenderingHint.SingleBitPerPixelGridFit);
						break;
					}
				}
			}
			catch (Exception)
			{
				// one shape that cannot be drawn does not stop the rest
			}
		}

		/// <summary>
		/// The Trace Logger window, scriptable (for a core fork's own scripts and tests): open it, start and stop
		/// the core's tracing into it, write the traced lines to a file, clear what it buffered. The window exists
		/// only where the core offers tracing; opening one where it does not (or none is open) is refused, as is
		/// working on one that is not open.
		/// </summary>
		private void McpDoTrace(ulong id, string tool, string argumentsJson)
		{
			JObject arguments;
			try
			{
				arguments = JObject.Parse(argumentsJson);
			}
			catch (JsonException)
			{
				EngineMcp.Answer(McpSession, id, "The arguments are not a JSON object.", isError: true);
				return;
			}
			var path = arguments["path"] is { Type: JTokenType.String } given ? (string) given! : null;
			var opens = tool is "trace_open" or "trace_start" || tool is "trace_logtofile" && path is { Length: not 0 };
			var logger = opens
				? Tools.Load<TraceLogger>(focus: false)
				: Tools.Has<TraceLogger>() ? Tools.Get<TraceLogger>() as TraceLogger : null;
			if (logger is null)
			{
				EngineMcp.Answer(McpSession, id, opens
					? "This core does not offer a trace logger, or no core is open: the Trace Logger window cannot be opened."
					: "The Trace Logger is not open. Open it with trace_open first.", isError: true);
				return;
			}
			try
			{
				switch (tool)
				{
					case "trace_open":
						EngineMcp.Answer(McpSession, id, new JObject { ["open"] = true, ["logging"] = logger.IsLogging }.ToString(Formatting.None), isError: false);
						break;
					case "trace_start":
						logger.SetLoggingEnabled(true);
						EngineMcp.Answer(McpSession, id, new JObject { ["logging"] = logger.IsLogging }.ToString(Formatting.None), isError: false);
						break;
					case "trace_stop":
						logger.SetLoggingEnabled(false);
						EngineMcp.Answer(McpSession, id, new JObject { ["logging"] = false }.ToString(Formatting.None), isError: false);
						break;
					case "trace_logtofile" when path is { Length: not 0 }:
						logger.StartFileLog(path);
						EngineMcp.Answer(McpSession, id, new JObject { ["logging_to_file"] = true, ["path"] = path }.ToString(Formatting.None), isError: false);
						break;
					case "trace_logtofile":
						logger.StopFileLog();
						EngineMcp.Answer(McpSession, id, new JObject { ["logging_to_file"] = false }.ToString(Formatting.None), isError: false);
						break;
					case "trace_clear":
						logger.ClearLines();
						EngineMcp.Answer(McpSession, id, new JObject { ["cleared"] = true, ["open"] = true }.ToString(Formatting.None), isError: false);
						break;
				}
			}
			catch (Exception ex)
			{
				EngineMcp.Answer(McpSession, id, $"Chimera could not run '{tool}': {ex.Message}", isError: true);
			}
		}

		/// <summary>snapshot (issue 571): the machine as it is now, in memory, by an id.</summary>
		private void McpDoSnapshot(ulong id, IMcpWindow? window)
		{
			var movie = MovieSession.Movie;
			if (window is null || !movie.IsActive() || movie is not ITasMovie)
			{
				EngineMcp.Answer(McpSession, id, window is null
					? "TAStudio is not open, so no snapshot can be kept."
					: McpHostTools.NoMovie, isError: true);
				return;
			}
			if (Emulator is not WaterboxCore core)
			{
				EngineMcp.Answer(McpSession, id, McpHostTools.NoMovie, isError: true);
				return;
			}
			McpSnapshotsForSession();
			byte[] bytes;
			try
			{
				bytes = core.SaveSnapshot(out var frame, out var lagCount, out var isLag);
				var snapId = "s" + (++_mcpSnapshotCount);
				_mcpSnapshots[snapId] = (bytes, frame, lagCount, isLag);
				EngineMcp.Answer(McpSession, id, new JObject { ["id"] = snapId, ["frame"] = frame }.ToString(Formatting.None), isError: false);
			}
			catch (InvalidOperationException ex)
			{
				EngineMcp.Answer(McpSession, id, $"The machine could not be kept: {ex.Message}", isError: true);
			}
		}

		/// <summary>restore (issue 571): the machine back as a snapshot kept it, on its frame, without changing the movie.</summary>
		private void McpDoRestore(ulong id, IMcpWindow? window, string arguments)
		{
			var movie = MovieSession.Movie;
			if (window is null || !movie.IsActive() || movie is not ITasMovie tasMovie)
			{
				EngineMcp.Answer(McpSession, id, window is null
					? "TAStudio is not open, so no snapshot can be put back."
					: McpHostTools.NoMovie, isError: true);
				return;
			}
			if (Emulator is not WaterboxCore core)
			{
				EngineMcp.Answer(McpSession, id, McpHostTools.NoMovie, isError: true);
				return;
			}
			McpSnapshotsForSession();
			string? snapId = null;
			try
			{
				snapId = JObject.Parse(arguments)["id"]?.Value<string>();
			}
			catch (JsonException)
			{
			}
			if (snapId is null || !_mcpSnapshots.TryGetValue(snapId, out var snap))
			{
				EngineMcp.Answer(McpSession, id, "There is no snapshot with that id.", isError: true);
				return;
			}
			if (snap.Frame > tasMovie.InputLogLength)
			{
				EngineMcp.Answer(McpSession, id, "The movie is shorter than the snapshot's frame now.", isError: true);
				return;
			}
			if (!EmulatorPaused) PauseEmulator();
			try
			{
				core.LoadSnapshot(snap.Bytes, snap.Frame, snap.LagCount, snap.IsLag);
			}
			catch (InvalidOperationException ex)
			{
				EngineMcp.Answer(McpSession, id, $"The snapshot could not be loaded: {ex.Message}", isError: true);
				return;
			}
			// the counters say the snapshot's frame already, so this only stops any seek going on
			Tools.TAStudio.GoToFrame(snap.Frame, skipLoadState: true, agentInitiated: true);
			EngineMcp.Answer(McpSession, id, new JObject { ["frame"] = snap.Frame }.ToString(Formatting.None), isError: false);
		}

		/// <summary>
		/// diff_memory (issue 571): the playback position starts to frame_a; the call is
		/// answered in <see cref="ServiceMcp"/> once frame_b's comparison is done. True when
		/// begun; false when refused (already answered).
		/// </summary>
		private bool McpBeginDiffMemory(ulong id, IMcpWindow? window, string arguments)
		{
			var movie = MovieSession.Movie;
			if (window is null || !movie.IsActive() || movie is not ITasMovie tasMovie)
			{
				EngineMcp.Answer(McpSession, id, window is null
					? "TAStudio is not open, so the playback position cannot be moved."
					: McpHostTools.NoMovie, isError: true);
				return false;
			}
			if (!McpHostTools.DiffMemoryFrames(tasMovie, arguments, out var frameA, out var frameB, out var why))
			{
				EngineMcp.Answer(McpSession, id, why, isError: true);
				return false;
			}
			_mcpDiff = (id, frameB, arguments, true);
			window.SeekTo(frameA);
			_mcpSeek = (id, _mcpAsked.Start, _mcpAsked.Frame, false, _mcpAsked.LengthBefore);
			return true;
		}

		/// <summary>
		/// search_steps (issue 571): the plan is read, the playback position starts to the first
		/// step's frame, and the call is answered in <see cref="ServiceMcp"/> when the last step's
		/// filter has run. True when begun; false when refused (already answered).
		/// </summary>
		private bool McpBeginSearchSteps(ulong id, IMcpWindow? window, string arguments)
		{
			var movie = MovieSession.Movie;
			if (window is null || !movie.IsActive() || movie is not ITasMovie tasMovie)
			{
				EngineMcp.Answer(McpSession, id, window is null
					? "TAStudio is not open, so the playback position cannot be moved."
					: McpHostTools.NoMovie, isError: true);
				return false;
			}
			if (!McpHostTools.SearchStepsPlan(tasMovie, window, arguments, out var steps, out var why))
			{
				EngineMcp.Answer(McpSession, id, why, isError: true);
				return false;
			}
			_mcpSearchSteps = (new Queue<(int, string)>(steps), [], 0);
			window.SeekTo(steps[0].Frame);
			_mcpSeek = (id, _mcpAsked.Start, _mcpAsked.Frame, false, _mcpAsked.LengthBefore);
			return true;
		}

		/// <summary>
		/// run_lua with frames (issue 571): lets the machine play, rather than seek, up to the frame asked for -
		/// never past the movie's end - so the Lua Console's scripts run on every frame. The call is answered in
		/// <see cref="ServiceMcp"/> once it stops.
		/// </summary>
		private void McpPlayFrames(int frames, bool luaInput = false)
		{
			var start = Emulator.Frame;
			var length = MovieSession.Movie is ITasMovie movie ? movie.InputLogLength : start;
			_mcpPlay = (0, start, Math.Min(length, start + frames), luaInput);
			UnpauseEmulator();
		}

		/// <summary>
		/// screenshot with layers "with_lua" (issue 571): the window's picture as the person sees it, with the
		/// padding a script asked for and everything Lua draws, at the game's own pixels; the padding on each side
		/// is said so a pixel can be turned back into the game's. A run with no window shown refuses.
		/// </summary>
		private void McpAnswerShownPicture(IntPtr session, ulong id)
		{
			// a call nobody waits for any more is let go of at once, not rendered for (issue 808):
			// the engine words the answer itself ("no longer waited for")
			if (EngineMcp.Cancelled(id))
			{
				EngineMcp.Answer(session, id, "", isError: true);
				return;
			}
			// a minimized window shows nothing to capture (issue 808): refuse at once rather than
			// hold the server on a picture nobody can see
			if (WindowState == System.Windows.Forms.FormWindowState.Minimized)
			{
				EngineMcp.Answer(session, id, "Chimera is minimized, so it shows no picture to capture. Restore the window and call again.", isError: true);
				return;
			}
			// no HeadlessMode check: a --headless run here still shows its window (it only suppresses
			// dialogs), so its picture can be captured; without a window there is no MainForm to ask
			if (Emulator.IsNull() || _presentationPanel.Control.IsDisposed)
			{
				EngineMcp.AnswerPicture(id, null, "{}");
				return;
			}
			byte[] png;
			int width, height;
			using (var buffer = CaptureLua())
			using (var picture = buffer.ToSysdrawingBitmap())
			using (var stream = new MemoryStream())
			{
				picture.Save(stream, ImageFormat.Png);
				png = stream.ToArray();
				width = picture.Width;
				height = picture.Height;
			}
			var padding = DisplayManager.GameExtraPadding;
			var facts = new JObject
			{
				["layers"] = "with_lua",
				["width"] = width,
				["height"] = height,
				["padding"] = new JObject
				{
					["left"] = padding.Left,
					["top"] = padding.Top,
					["right"] = padding.Right,
					["bottom"] = padding.Bottom,
				},
			}.ToString(Formatting.None);
			EngineMcp.AnswerPicture(id, png, facts);
		}

		/// <summary>What only this window knows, for the status tool: the engine adds the machine's facts.</summary>
		private string McpHostStatus()
		{
			JObject status = new();
			if (!Emulator.IsNull())
			{
				status["project"] = Game.Name;
				var movie = MovieSession.Movie;
				if (movie.IsActive())
				{
					status["project_file"] = movie.Filename ?? "";
					status["unsaved_changes"] = movie.Changes;
				}
				status["paused"] = EmulatorPaused;
				// how fast it is running, measured, beside the machine's own rate the engine adds
				status["measured_frames_per_second"] = Math.Round(_lastFps, 2);
				status["speed_percent"] = Config.SpeedPercent;
				if (_openProject is { } project)
				{
					JArray files = new();
					for (var i = 0; i < project.FileCount; i++)
					{
						files.Add(new JObject { ["slot"] = project.FileSlot(i), ["name"] = project.FileName(i), ["path"] = project.FileSourcePath(i) });
					}
					status["files"] = files;
				}
				// the firmware files the machine was started with: where each was found shows a file from an
				// old folder, or one chosen long ago, for what it is
				if (Emulator is WaterboxCore)
				{
					JArray firmware = new();
					foreach (var entry in CoreFirmwareStore.InUse(Config, CoreRegistry.Instance, Emulator.Attributes().CoreName, CoreRegistry.Instance.PackageSha1Of(Emulator)))
					{
						if (entry.Path is null) continue;
						firmware.Add(new JObject
						{
							["id"] = entry.Decl.Id,
							["name"] = entry.Decl.DisplayName,
							["file"] = entry.Path,
							["sha1"] = entry.Sha1,
							["source"] = entry.SourceText,
							["state"] = entry.StatusText,
						});
					}
					status["firmware"] = firmware;
				}
			}
			return status.ToString(Formatting.None);
		}
	}
}
