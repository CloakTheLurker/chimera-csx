using System;

namespace Chimera.Audio
{
	/// <summary>
	/// A sound device that was lost, and the looking for another (upstream 94cdefba): the device chosen in Config
	/// &gt; Sound, else the system's own, at most once a second; the reopening said once, and the reason no device
	/// opened said once. The opening and the saying are given in, so these rules are tried without a sound card.
	/// </summary>
	public sealed class SoundDeviceRetry
	{
		private readonly string _chosen;
		private readonly Func<string, bool> _open;
		private readonly Action<string> _say;
		private readonly Func<DateTime> _now;
		private DateTime _tryNext = DateTime.MinValue;
		private bool _saidNone;

		/// <param name="chosen">the device chosen in Config &gt; Sound, or null/"" for whatever the system gives</param>
		/// <param name="open">opens a device: the one named, or null for the system's own; false when it will not</param>
		/// <param name="say">where a line for the log goes, in the program's voice</param>
		/// <param name="now">the clock; a test gives its own so it need not wait a second</param>
		public SoundDeviceRetry(string chosen, Func<string, bool> open, Action<string> say, Func<DateTime> now = null)
		{
			_chosen = string.IsNullOrEmpty(chosen) ? null : chosen;
			_open = open;
			_say = say;
			_now = now ?? (static () => DateTime.UtcNow);
		}

		/// <summary>
		/// Looks for a device, no more often than once a second. True when one opened, its name in
		/// <paramref name="on"/> ("" for the system's own device); false while none would.
		/// </summary>
		public bool TryOpen(out string on)
		{
			on = "";
			var now = _now();
			if (now < _tryNext) return false;
			if (_open(_chosen)) return Opened(out on, _chosen);
			// the device named would not open: the system's own is tried, as a core without a chosen one is
			if (_chosen is not null && _open(null)) return Opened(out on, null);
			if (!_saidNone)
			{
				_say("the sound device was lost and no sound device would open; trying again every second");
				_saidNone = true;
			}
			_tryNext = now.AddSeconds(1);
			return false;
		}

		private bool Opened(out string on, string name)
		{
			on = name ?? string.Empty;
			_saidNone = false;
			_say($"the sound device was lost; the sound plays again on {(name is null ? "the system's own device" : name)}");
			return true;
		}
	}
}
