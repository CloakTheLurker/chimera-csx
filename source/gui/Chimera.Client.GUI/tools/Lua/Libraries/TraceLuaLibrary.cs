using System;

using Chimera.Client.Common;

namespace Chimera.Client.GUI
{
	/// <summary>
	/// The Trace Logger window, for scripts: open it, start and stop the core's tracing, and write
	/// the traced lines to a file - without anyone clicking. The window exists only where the running
	/// core offers tracing (<see cref="Chimera.Emulation.Common.ITraceable"/>); where it does not,
	/// every function here answers false (or opens nothing) rather than failing the script.
	/// </summary>
	public sealed class TraceLuaLibrary : LuaLibraryBase
	{
		public ToolManager Tools { get; set; }

		public TraceLuaLibrary(ILuaLibraries luaLibsImpl, ApiContainer apiContainer, Action<string> logOutputCallback)
			: base(luaLibsImpl, apiContainer, logOutputCallback) {}

		public override string Name => "trace";

		/// <summary>The Trace Logger window, if it is open; null when it is not (nothing here opens it as a side effect except <see cref="Open"/>).</summary>
		private TraceLogger Loaded => Tools.Has<TraceLogger>() ? Tools.Get<TraceLogger>() as TraceLogger : null;

		[LuaMethodExample("if ( trace.open( ) ) then\r\n\tconsole.log( \"the Trace Logger is open\" );\r\nend;")]
		[LuaMethod("open", "opens the Trace Logger window if the running core offers tracing; true if it is open afterwards, false if the core offers none")]
		public bool Open() => Tools.Load<TraceLogger>(focus: false) is not null;

		[LuaMethodExample("trace.close( );")]
		[LuaMethod("close", "closes the Trace Logger window if it is open (stopping any logging and file log it was doing); true if it was open")]
		public bool Close()
		{
			if (Loaded is not { } logger) return false;
			logger.Close();
			return true;
		}

		[LuaMethodExample("if ( trace.isopen( ) ) then\r\n\tconsole.log( \"the Trace Logger is open\" );\r\nend;")]
		[LuaMethod("isopen", "whether the Trace Logger window is open")]
		public bool IsOpen() => Loaded is not null;

		[LuaMethodExample("trace.start( );")]
		[LuaMethod("start", "opens the Trace Logger if needed and starts tracing into it; true if tracing now, false if the core offers no tracing")]
		public bool Start()
		{
			if (Tools.Load<TraceLogger>(focus: false) is not { } logger) return false;
			logger.SetLoggingEnabled(true);
			return logger.IsLogging;
		}

		[LuaMethodExample("trace.stop( );")]
		[LuaMethod("stop", "stops tracing into the Trace Logger (the window stays open); true if it was open")]
		public bool Stop()
		{
			if (Loaded is not { } logger) return false;
			logger.SetLoggingEnabled(false);
			return true;
		}

		[LuaMethodExample("if ( trace.islogging( ) ) then\r\n\tconsole.log( \"tracing\" );\r\nend;")]
		[LuaMethod("islogging", "whether the core is tracing into the Trace Logger right now")]
		public bool IsLogging() => Loaded?.IsLogging ?? false;

		[LuaMethodExample("trace.logtofile( \"C:\\\\trace.log\" );")]
		[LuaMethod("logtofile", "opens the Trace Logger if needed and writes every traced line to the file at the given path (created or replaced), without a dialog; true if the file is open. Use stopfile to stop, or stop to also stop tracing")]
		public bool LogToFile(string path)
		{
			if (Tools.Load<TraceLogger>(focus: false) is not { } logger) return false;
			return logger.StartFileLog(path);
		}

		[LuaMethodExample("trace.stopfile( );")]
		[LuaMethod("stopfile", "stops writing traced lines to a file (tracing itself continues if it was on); true if it was writing to one")]
		public bool StopFile()
		{
			if (Loaded is not { } logger || !logger.IsLoggingToFile) return false;
			logger.StopFileLog();
			return true;
		}

		[LuaMethodExample("trace.clear( );")]
		[LuaMethod("clear", "throws away the lines buffered in the Trace Logger window; true if it is open")]
		public bool Clear()
		{
			if (Loaded is not { } logger) return false;
			logger.ClearLines();
			return true;
		}
	}
}
