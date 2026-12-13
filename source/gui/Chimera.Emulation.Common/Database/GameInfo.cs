#nullable disable

namespace Chimera.Emulation.Common
{
	public interface IGameInfo
	{
		string Name { get; }
		string System { get; }

		/// <value>either CRC32, MD5, or SHA1, hex-encoded, unprefixed</value>
		string Hash { get; }

		string Region { get; }
		RomStatus Status { get; }
		bool NotInDatabase { get; }
		string ForcedCore { get; }
	}

	/// <summary>
	/// What this frontend knows about the loaded rom without opening it as a game: a name from its
	/// file name, a whole-file SHA-1, the system its core resolved to. This fork has no game
	/// database, so Status is always NotInDatabase and there are no per-game options (the options
	/// dictionary BizHawk filled from that database was removed with the Lua functions that read it;
	/// see RomGame and the gameinfo Lua library).
	/// </summary>
	public class GameInfo : IGameInfo
	{
		public string Name { get; set; }
		public string System { get; set; }
		public string Hash { get; set; }
		public string Region { get; set; }
		public RomStatus Status { get; set; } = RomStatus.NotInDatabase;
		public bool NotInDatabase { get; set; } = true;
		public string ForcedCore { get; private set; }

		public GameInfo()
		{
		}

		public GameInfo Clone()
		{
			return (GameInfo) MemberwiseClone();
		}

		public static readonly GameInfo NullInstance = new()
		{
			Name = "Null",
			System = NullEmulator.NullSystemId,
			Hash = "",
			Region = "",
			Status = RomStatus.GoodDump,
			ForcedCore = "",
			NotInDatabase = false,
		};
	}

	public static class GameInfoExtensions
	{
		public static bool IsNullInstance(this IGameInfo game)
		{
			return game == null || game.System == NullEmulator.NullSystemId;
		}
	}
}
