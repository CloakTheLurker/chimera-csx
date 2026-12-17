using System.Collections.Generic;
using System.Linq;

using NLua;

namespace Chimera.Client.Common
{
	/// <summary>
	/// If a <see cref="LuaFile"/> owns an instance of this interface, it will not stop until all such instances are removed.
	/// This is similar to how a script with registered callbacks does not stop until all callbacks are removed.
	/// </summary>
	public interface IKeepFileRunning : IDisposable { }

	public class LuaFile
	{
		public LuaFile(string path, Action onFunctionListChange)
		{
			Path = path;
			State = RunState.Disabled;
			Functions = new(onFunctionListChange);
		}

		private LuaFile(bool isSeparator) : this("", () => { })
		{
			IsSeparator = isSeparator;
		}

		public static LuaFile SeparatorInstance => new(true);

		public string Path { get; }
		public bool Enabled => State != RunState.Disabled;
		public bool Paused => State == RunState.Paused;
		public bool IsSeparator { get; }
		public LuaThread Thread { get; private set; }
		public bool FrameWaiting { get; set; }
		public bool RunningEventsOnly { get; set; } = false;

		/// <summary>
		/// The error this script last stopped on, with its line, or null for none (issue 571: lua_scripts says it,
		/// and lua_script gives it when a script fails to start or stops on an error).
		/// </summary>
		public string LastError { get; set; }

		public LuaFunctionList Functions { get; }

		private List<IDisposable> _disposables = new();

		public enum RunState
		{
			Disabled,
			Running,
			Paused,
			AwaitingStart,
		}

		public RunState State { get; private set; }

		public void AddDisposable(IDisposable disposable) => _disposables.Add(disposable);

		public void RemoveDisposable(IDisposable disposable) => _disposables.Remove(disposable);

		public bool ShouldKeepRunning()
		{
			return _disposables.Exists((d) => d is IKeepFileRunning)
				|| Functions.Any(f => f.Event != NamedLuaFunction.EVENT_TYPE_ENGINESTOP);
		}

		private volatile bool _stopRequested;

		/// <summary>Whether a stop was asked for, from any thread, including while this script's code runs.</summary>
		public bool StopRequested => _stopRequested;

		/// <summary>
		/// Asks for this script to stop, without touching its Lua thread: the host's
		/// count hook ends code that never waits when it next runs (upstream
		/// 887968f3). Stop() is the full cleanup, on the host thread, once its code
		/// has ended. Safe to call from another thread while the script runs.
		/// </summary>
		public void RequestStop() => _stopRequested = true;

		public void Stop()
		{
			_stopRequested = true;

			if (Thread is null)
			{
				return;
			}

			State = RunState.Disabled;

			foreach (NamedLuaFunction func in Functions
				.Where(l => l.Event == NamedLuaFunction.EVENT_TYPE_ENGINESTOP)
				.ToList())
			{
				func.Call();
			}
			Functions.Clear();

			foreach (IDisposable disposable in _disposables.ToList())
				disposable.Dispose();
			_disposables.Clear();

			Thread.Dispose();
			Thread = null;
		}

		public void Start(LuaThread thread)
		{
			if (Thread is not null) throw new InvalidOperationException("Cannot start an already started Lua file.");

			Thread = thread;
			_stopRequested = false;
			State = RunState.Running;
			FrameWaiting = false;
			RunningEventsOnly = false;
			LastError = null;

			// Execution will not actually begin until the client calls LuaConsole.ResumeScripts
		}

		public void ScheduleStart()
		{
			if (State != RunState.Disabled) throw new InvalidOperationException("A Lua file that wasn't stopped was scheduled to start.");

			State = RunState.AwaitingStart;
		}

		public void TogglePause()
		{
			if (State == RunState.Paused)
			{
				State = RunState.Running;
			}
			else if (State == RunState.Running)
			{
				State = RunState.Paused;
			}
		}
	}
}
