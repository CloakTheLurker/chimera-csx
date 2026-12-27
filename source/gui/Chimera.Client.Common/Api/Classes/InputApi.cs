using System.Collections.Generic;
using System.Linq;

namespace Chimera.Client.Common
{
	public sealed class InputApi : IInputApi
	{
		private readonly DisplayManagerBase _displayManager;

		private readonly InputManager _inputManager;

		public InputApi(DisplayManagerBase displayManager, InputManager inputManager)
		{
			_displayManager = displayManager;
			_inputManager = inputManager;
		}

		public Dictionary<string, bool> Get()
		{
			var buttons = new Dictionary<string, bool>();
			foreach (var button in GetPressedButtons()) buttons[button] = true;
			return buttons;
		}

		public IReadOnlyDictionary<string, object> GetMouse()
		{
			// an agent's pointer overlay (lua_input, issue 876) stands in front of the window's
			// real mouse, already in game pixels as the agent was given them
			if (_inputManager.AgentInput.MouseActive)
			{
				var mouse = _inputManager.AgentInput.MouseState;
				return new Dictionary<string, object>
				{
					["X"] = mouse.X,
					["Y"] = mouse.Y,
					["Left"] = (mouse.Buttons & AgentHostInput.MouseLeft) != 0,
					["Middle"] = (mouse.Buttons & AgentHostInput.MouseMiddle) != 0,
					["Right"] = (mouse.Buttons & AgentHostInput.MouseRight) != 0,
					["XButton1"] = (mouse.Buttons & AgentHostInput.MouseX1) != 0,
					["XButton2"] = (mouse.Buttons & AgentHostInput.MouseX2) != 0,
					["Wheel"] = mouse.Wheel,
				};
			}
			var (pos, scroll, lmb, mmb, rmb, x1mb, x2mb) = _inputManager.GetMainFormMouseInfo();
			// TODO - need to specify whether in "emu" or "native" coordinate space.
			var p = _displayManager.UntransformPoint(pos);
			return new Dictionary<string, object>
			{
				["X"] = p.X,
				["Y"] = p.Y,
				["Left"] = lmb,
				["Middle"] = mmb,
				["Right"] = rmb,
				["XButton1"] = x1mb,
				["XButton2"] = x2mb,
				["Wheel"] = scroll,
			};
		}

		public IReadOnlyDictionary<string, int> GetPressedAxes()
		{
			var axes = _inputManager.ControllerInputCoalescer.AxisValues().ToDictionary();
			if (_inputManager.AgentInput.MouseActive)
			{
				var mouse = _inputManager.AgentInput.MouseState;
				axes["WMouse X"] = unchecked((int) mouse.X);
				axes["WMouse Y"] = unchecked((int) mouse.Y);
			}
			return axes;
		}

		public IReadOnlyList<string> GetPressedButtons()
			=> _inputManager.AgentInput.EffectiveKeys(
				_inputManager.HostInputCoalescer.BoolButtons().Where(static kvp => kvp.Value).Select(static kvp => kvp.Key));
	}
}

