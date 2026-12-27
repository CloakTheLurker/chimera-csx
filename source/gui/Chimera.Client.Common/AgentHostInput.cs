using System;
using System.Collections.Generic;

namespace Chimera.Client.Common
{
	/// <summary>
	/// Virtual host keyboard and pointer input held for running Lua scripts by an MCP agent
	/// (lua_input, upstream cf945cf2, issue 876): kept separate from the window's real input so
	/// focus loss or pointer jitter does not disturb it, and cleared when the MCP server stops
	/// or its client disconnects. Scripts polling input.get(), input.getmouse() and
	/// input.get_pressed_axes() see it merged over the real host state (see InputApi); game
	/// controllers are never touched. Pointer coordinates are in game pixels, as
	/// input.getmouse() reports them.
	/// </summary>
	public sealed class AgentHostInput
	{
		public const long MouseLeft = 1, MouseMiddle = 2, MouseRight = 4, MouseX1 = 8, MouseX2 = 16;

		private readonly object _lock = new();

		private readonly List<string> _keys = [];

		private readonly HashSet<string> _keySet = new(StringComparer.Ordinal);

		private bool _mouseActive;

		private long _mouseX, _mouseY, _mouseButtons, _mouseWheel;

		public bool HasKey(string name)
		{
			lock (_lock) return _keySet.Contains(name);
		}

		/// <summary>Holds or releases one agent key, by the name input.get() reports.</summary>
		public void SetKey(string name, bool down)
		{
			if (name.Length is 0) return;
			lock (_lock)
			{
				if (down)
				{
					if (_keySet.Add(name)) _keys.Add(name);
				}
				else if (_keySet.Remove(name))
				{
					_keys.Remove(name);
				}
			}
		}

		/// <summary>The agent keys held, in the order they were pressed.</summary>
		public IReadOnlyList<string> Keys
		{
			get
			{
				lock (_lock) return _keys.ToArray();
			}
		}

		/// <summary>Whether the agent pointer overlay is in front of the window's real mouse.</summary>
		public bool MouseActive
		{
			get
			{
				lock (_lock) return _mouseActive;
			}
		}

		/// <summary>
		/// Moves the agent pointer: <paramref name="seed"/> is the real mouse state, taken when the
		/// overlay first activates (so a buttons-only call does not teleport the pointer); the
		/// given parts then replace or adjust it, buttons being set and cleared by bitmask.
		/// </summary>
		public void SetMouse((long X, long Y, long Buttons, long Wheel) seed, long? x, long? y, long buttonsSet, long buttonsClear, long? wheel, long? wheelDelta)
		{
			lock (_lock)
			{
				if (!_mouseActive)
				{
					_mouseX = seed.X;
					_mouseY = seed.Y;
					_mouseButtons = seed.Buttons;
					_mouseWheel = seed.Wheel;
					_mouseActive = true;
				}
				if (x is { } px) _mouseX = px;
				if (y is { } py) _mouseY = py;
				_mouseButtons = (_mouseButtons & ~buttonsClear) | buttonsSet;
				if (wheel is { } w) _mouseWheel = w;
				if (wheelDelta is { } wd) _mouseWheel += wd;
			}
		}

		/// <summary>Lets one agent mouse button go, without activating the overlay to do it.</summary>
		public void ReleaseButton(long button)
		{
			lock (_lock)
			{
				if (_mouseActive) _mouseButtons &= ~button;
			}
		}

		/// <summary>The agent pointer's state (meaningful while <see cref="MouseActive"/>).</summary>
		public (long X, long Y, long Buttons, long Wheel) MouseState
		{
			get
			{
				lock (_lock) return (_mouseX, _mouseY, _mouseButtons, _mouseWheel);
			}
		}

		/// <summary>Releases every agent key and hands the pointer back to the window.</summary>
		public void Clear()
		{
			lock (_lock)
			{
				_keys.Clear();
				_keySet.Clear();
				_mouseActive = false;
				_mouseButtons = 0;
			}
		}

		/// <summary>The real held keys with the agent's merged over them, each name once.</summary>
		public List<string> EffectiveKeys(IEnumerable<string> realKeys)
		{
			var effective = new List<string>();
			var seen = new HashSet<string>(StringComparer.Ordinal);
			foreach (var key in realKeys)
			{
				if (seen.Add(key)) effective.Add(key);
			}
			lock (_lock)
			{
				foreach (var key in _keys)
				{
					if (seen.Add(key)) effective.Add(key);
				}
			}
			return effective;
		}
	}
}
