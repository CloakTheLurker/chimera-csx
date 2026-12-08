namespace Chimera.Emulation.Common.Engine
{
	/// <summary>
	/// The core's machine died during a frame: it aborted, halted on finding its own memory
	/// corrupt, followed a wild pointer, exited, or asked for something the sandbox does not
	/// provide. The process is fine - miniBox hands control back - but the machine runs nothing
	/// more until a state is loaded, which brings back a machine that did exist. What to do
	/// about it is the frontend's choice, and none of the choices may cost the user's inputs.
	/// </summary>
	public sealed class CoreStoppedException : System.InvalidOperationException
	{
		public CoreStoppedException(string reason)
			: this(reason, CoreStoppedText.Reason(reason))
		{
		}

		private CoreStoppedException(string reason, string shown)
			: base("The core stopped: " + shown)
		{
			RawReason = reason;
			Reason = shown;
		}

		/// <summary>
		/// Why, as The core stopped window shows it: a capital to start, the core's own last
		/// words one to a line with an empty line between them, and no terminal escape codes
		/// (upstream 143b6de5, issue 745).
		/// </summary>
		public string Reason { get; }

		/// <summary>Exactly what the sandbox said, escape codes and all - what a core's own log keeps.</summary>
		public string RawReason { get; }
	}
}
