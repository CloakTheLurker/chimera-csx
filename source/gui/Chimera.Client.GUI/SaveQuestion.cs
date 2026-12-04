namespace Chimera.Client.GUI
{
	/// <summary>
	/// The "save changes?" question. Closing a project has always asked it; a
	/// restart of the machine asks it too since upstream 9ccec5a8 (user-decided
	/// there 2026-12-02), titled by what is restarting rather than by a close,
	/// and a save that wrote nothing no longer lets the restart go on. Both of
	/// those rules are decided here, so the window's restart paths and the tools
	/// that answer them ask one thing.
	/// </summary>
	public static class SaveQuestion
	{
		/// <summary>What the box has always been titled when a close asks.</summary>
		public const string Closing = "Closing with Unsaved Changes";

		/// <summary>
		/// What the box is titled: what is asking, when it is not a close. A
		/// restart is not a close, and says what restarted the machine instead -
		/// "Reboot Core", "Project Settings" - as upstream's dialog does.
		/// </summary>
		public static string Caption(string because)
			=> string.IsNullOrEmpty(because) ? Closing : because;

		/// <summary>
		/// Whether what waited for the save goes on: only a save that wrote the
		/// file lets it. A Save As whose picker was closed wrote nothing, so the
		/// restart - or the close - does not happen (upstream's cancelled Save As
		/// cancels the restart).
		/// </summary>
		public static bool WroteTheFile(bool saveAsWasClosed) => !saveAsWasClosed;
	}
}
