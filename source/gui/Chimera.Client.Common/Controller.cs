using System.Collections.Generic;
using System.Linq;

using Chimera.Common;
using Chimera.Common.CollectionExtensions;
using Chimera.Common.NumberExtensions;
using Chimera.Emulation.Common;

namespace Chimera.Client.Common
{
	public class Controller : IController
	{
		public Controller(ControllerDefinition definition)
		{
			Definition = definition;
			foreach (var (k, v) in Definition.Axes)
			{
				_axes[k] = v.Neutral;
				_axisRanges[k] = v;
			}
			foreach (var channel in Definition.HapticsChannels) _haptics[channel] = 0;
		}

		public ControllerDefinition Definition { get; }

		public bool IsPressed(string button)
			=> _buttons.GetValueOrDefault(button);

		public int AxisValue(string name)
			=> _axes.GetValueOrDefault(name);

		public IReadOnlyCollection<(string Name, int Strength)> GetHapticsSnapshot()
			=> _haptics.Select(kvp => (kvp.Key, kvp.Value)).ToArray();

		public void SetHapticChannelStrength(string name, int strength) => _haptics[name] = strength;

		private readonly Dictionary<string, List<string>> _bindings = new();

		private readonly Dictionary<string, bool> _buttons = new();

		private readonly Dictionary<string, int> _axes = new();

		private readonly Dictionary<string, AxisSpec> _axisRanges = new();

		private readonly Dictionary<string, AnalogBind> _axisBindings = new Dictionary<string, AnalogBind>();

		private readonly Dictionary<string, int> _haptics = new();

		private readonly Dictionary<string, FeedbackBind> _feedbackBindings = new Dictionary<string, FeedbackBind>();

#if CHIMERABUILD_SUPERCHIMERA
		public bool AnyInputHeld
			=> _buttons.ContainsValue(true) || _axes.Any(kvp => kvp.Value != _axisRanges[kvp.Key].Neutral);
#endif

		public bool IsMouseBound
			=> _axisBindings.Values.Any(static bind => bind.Value is "RMouse X" or "RMouse Y" or "WMouse X" or "WMouse Y");

		public bool this[string button] => IsPressed(button);

		/// <summary>Whether anything is bound to this control (a button, or an axis's +/- keys): a hidden column a held key can still record into (issue 762).</summary>
		public bool IsBound(string control)
			=> (_bindings.TryGetValue(control, out var binds) && binds.Count > 0)
				|| (_bindings.TryGetValue(control + "+", out var plus) && plus.Count > 0)
				|| (_bindings.TryGetValue(control + "-", out var minus) && minus.Count > 0);

		/// <summary>Whether an analog binding drives this axis (issue 762).</summary>
		public bool AxisIsBound(string axis)
			=> _axisBindings.ContainsKey(axis) || IsBound(axis);

		// Looks for bindings which are activated by the supplied physical button.
		public List<string> SearchBindings(string button)
			=> _bindings.Where(b => b.Value.Contains(button)).Select(static b => b.Key).ToList();

		/// <summary>
		/// Checks if the given button combination would be a controller input.
		/// This means Shift+A will return true if an input is bound to either A or Shift+A.
		/// </summary>
		public bool HasBinding(string button)
		{
			string[] buttons = SplitButtons(button);
			return _bindings
				.SelectMany(kvp => kvp.Value)
				.Any((boundCombination) => {
					string[] boundButtons = SplitButtons(boundCombination);
					return boundButtons.All((b) => buttons.Contains(b));
				});
		}

		/// <summary>
		/// Split a button (combination) into individual button components, e.g. Shift+A into Shift and A.
		/// Components ending with + are assumed to be part of an axes name and are not split.
		/// </summary>
		public static string[] SplitButtons(string button)
		{
			// assume buttons ending with '+' are axes +/- names and don't split those
			if (button.EndsWith('+'))
			{
				return button.Split('+', button.Count(c => c == '+'));
			}

			return button.Split('+');
		}

		/// <summary>
		/// uses the bindings to latch our own logical button state from the source controller's button state (which are assumed to be the physical side of the binding).
		/// this will clobber any existing data (use OR_* or other functions to layer in additional input sources)
		/// </summary>
		public void LatchFromPhysical(IController finalHostController)
		{
			_buttons.Clear();

			foreach (var (k, v) in _bindings)
			{
				_buttons[k] = false;
				foreach (var button in v)
				{
					if (finalHostController.IsPressed(button))
					{
						_buttons[k] = true;
						break;
					}
				}
			}

			foreach (var (k, v) in _axisBindings)
			{
				float value = 0;
				if (!string.IsNullOrEmpty(v.ButtonBindPositive) && finalHostController.IsPressed(v.ButtonBindPositive))
				{
					value++;
				}
				if (!string.IsNullOrEmpty(v.ButtonBindNegative) && finalHostController.IsPressed(v.ButtonBindNegative))
				{
					value--;
				}
				if (value == 0)
				{
					// values from finalHostController are ints in -10000..10000 (or 0..10000), so scale to -1..1, using floats to keep fractional part
					value = finalHostController.AxisValue(v.Value) / 10000.0f;
				}

				_axes[k] = AxisValueFromBind(v, k, value);
			}

			StepWheel();
		}

		/// <summary>The binding arithmetic for one axis value: dead zone, multiplier, the larger side of the range around the rest value, rounded and kept in range.</summary>
		private int AxisValueFromBind(AnalogBind v, string k, float value)
		{
			// apply deadzone (and scale diminished range back up to -1..1)
			var deadzone = v.Deadzone;
			if (value < -deadzone) value += deadzone;
			else if (value < deadzone) value = 0.0f;
			else value -= deadzone;
			value /= 1.0f - deadzone;

			// scale by user-set multiplier (which is -2..2, therefore value is now in -2..2)
			value *= v.Mult;

			// -1..1 -> -A..A (where A is the larger "side" of the range e.g. a range of 0..50, neutral=10 would give A=40, and thus a value in -40..40)
			var range = _axisRanges[k]; // this was `GetValueOrPutNew`, but I really hope it was always found, since `new AxisSpec()` isn't valid --yoshi
			if (range.IsReversed) value = -value;
			value *= Math.Max(range.Neutral - range.Min, range.Max - range.Neutral);

			// shift the midpoint, so a value of 0 becomes range.Neutral (and, assuming >=1x multiplier, all values in range are reachable)
			value += range.Neutral;

			// finally, constrain to range
			return ((int)Math.Round(value)).ConstrainWithin(range.Range);
		}

		/// <summary>The mouse wheel's bound names (issue 757): a notch is a one-frame press of what either is bound to.</summary>
		public const string WheelUpName = "WMouse WheelUp";
		public const string WheelDownName = "WMouse WheelDown";
		private const int WheelWaitingMax = 35;

		private readonly object _wheelLock = new();
		private int _wheelRest;
		private int _wheelUpWaiting, _wheelDownWaiting;
		private bool _wheelUpOn, _wheelDownOn;

		/// <summary>
		/// The wheel turned over the picture, in WinForms mouse-wheel units (120 a notch):
		/// each whole notch waits to press what <see cref="WheelUpName"/> or
		/// <see cref="WheelDownName"/> is bound to for one frame (issue 757). A trackpad's
		/// small steps add up to notches; at most 35 wait in each direction.
		/// </summary>
		public void QueueWheel(int delta)
		{
			lock (_wheelLock)
			{
				_wheelRest += delta < -1200000 ? -1200000 : delta > 1200000 ? 1200000 : delta;
				var notches = _wheelRest / 120;
				_wheelRest -= notches * 120;
				if (notches > 0) _wheelUpWaiting = Math.Min(_wheelUpWaiting + notches, WheelWaitingMax);
				else if (notches < 0) _wheelDownWaiting = Math.Min(_wheelDownWaiting - notches, WheelWaitingMax);
			}
		}

		/// <summary>One frame of the wheel (issue 757): a notch presses for this frame, and the next frame lets go, so a game that acts on a press sees each notch.</summary>
		private void StepWheel()
		{
			StepWheelDirection(WheelUpName, ref _wheelUpWaiting, ref _wheelUpOn);
			StepWheelDirection(WheelDownName, ref _wheelDownWaiting, ref _wheelDownOn);
		}

		private void StepWheelDirection(string name, ref int waiting, ref bool pressed)
		{
			lock (_wheelLock)
			{
				if (pressed) { pressed = false; return; }
				if (waiting <= 0) return;
				waiting--;
				pressed = true;
			}
			foreach (var control in SearchBindings(name)) _buttons[control] = true;
			foreach (var (axis, bind) in _axisBindings)
			{
				float value = 0;
				if (bind.ButtonBindPositive == name) value = 1;
				else if (bind.ButtonBindNegative == name) value = -1;
				else continue;
				_axes[axis] = AxisValueFromBind(bind, axis, value);
			}
		}

		public void PrepareHapticsForHost(SimpleController finalHostController)
		{
			foreach (var (k, v) in _feedbackBindings)
			{
				if (_haptics.TryGetValue(k, out var strength))
				{
					foreach (var hostChannel in v.Channels!.Split('+'))
					{
						const double S32_MAX_AS_F64 = int.MaxValue;
						finalHostController.SetHapticChannelStrength(
							v.GamepadPrefix + hostChannel,
							(v.Prescale * (double) strength).Clamp(min: 0.0, max: S32_MAX_AS_F64).RoundToInt());
					}
				}
			}
		}

		public void ApplyAxisConstraints(string constraintClass)
			=> Definition.ApplyAxisConstraints(constraintClass, _axes);

		/// <summary>
		/// merges pressed logical buttons from the supplied controller, effectively ORing it with the current state
		/// </summary>
		public void OR_FromLogical(IController controller)
		{
			// change: or from each button that the other input controller has
			// foreach (string button in type.BoolButtons)
			if (controller.Definition != null)
			{
				foreach (var button in controller.Definition.BoolButtons)
				{
					if (controller.IsPressed(button))
					{
						_buttons[button] = true;
					}
				}
			}
		}

		public void Overrides(OverrideAdapter controller)
		{
			foreach (var button in controller.Overrides)
			{
				_buttons[button] = controller.IsPressed(button);
			}

			foreach (var button in controller.AxisOverrides)
			{
				_axes[button] = controller.AxisValue(button);
			}

			foreach (var button in controller.InversedButtons) _buttons[button] = !_buttons.GetValueOrDefault(button);
		}

		public void BindMulti(string button, string controlString)
		{
			if (string.IsNullOrEmpty(controlString))
			{
				return;
			}

			var controlBindings = controlString.Split(',');
			foreach (var control in controlBindings)
			{
				_bindings.GetValueOrPutNew(button).Add(control.Trim());
			}
		}

		public void BindAxis(string button, AnalogBind bind)
		{
			_axisBindings[button] = bind;
		}

		public void BindFeedbackChannel(string channel, FeedbackBind binding) => _feedbackBindings[channel] = binding;

		public List<string> PressedButtons => _buttons
			.Where(kvp => kvp.Value)
			.Select(kvp => kvp.Key)
			.ToList();
	}
}
