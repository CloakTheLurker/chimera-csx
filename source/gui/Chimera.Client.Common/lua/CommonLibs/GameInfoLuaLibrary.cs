using Chimera.Emulation.Common;

using NLua;

// ReSharper disable UnusedMember.Global
// ReSharper disable UnusedAutoPropertyAccessor.Local
namespace Chimera.Client.Common
{
	/// <summary>
	/// The loaded rom's identity, for scripts that keep per-game configuration. This fork has no game
	/// database (no per-system hash tables, no dump statuses, no per-game options: see RomGame), so
	/// the library is trimmed to the two answers that are real here. BizHawk's gameinfo also had
	/// indatabase, getstatus, isstatusbad, getboardtype and getoptions, all backed by that database;
	/// they were removed rather than kept as constants (a script that calls one now fails loudly
	/// instead of reading a plausible lie). The board name, where a core offers one, is emu.getboardname.
	/// </summary>
	public sealed class GameInfoLuaLibrary : LuaLibraryBase
	{
		public GameInfoLuaLibrary(ILuaLibraries luaLibsImpl, ApiContainer apiContainer, Action<string> logOutputCallback)
			: base(luaLibsImpl, apiContainer, logOutputCallback) {}

		public override string Name => "gameinfo";

		[LuaMethodExample("local stgamget = gameinfo.getromname( );")]
		[LuaMethod("getromname", "returns the name of the currently loaded rom, if a rom is loaded: the rom file's name without its extension, underscores turned to spaces (this fork has no game database to take a proper title from)")]
		public string GetRomName()
			=> APIs.Emulation.GetGameInfo()?.Name ?? string.Empty;

		[LuaMethodExample("local stgamget = gameinfo.getromhash( );")]
		[LuaMethod("getromhash", "returns the hash of the currently loaded rom, if a rom is loaded: the SHA-1 of the whole rom file, hex, upper case (not BizHawk's per-system hash of the dump data, so values keyed by those do not carry over)")]
		public string GetRomHash()
			=> APIs.Emulation.GetGameInfo()?.Hash ?? string.Empty;
	}
}
