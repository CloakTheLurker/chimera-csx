#nullable enable

using System.Collections.Generic;
using Chimera.Emulation.Common;

namespace Chimera.Client.Common
{
	/// <summary>
	/// Used to enable recording a subset of a controller's buttons, while keeping the existing inputs for the other buttons.
	/// Also used to allow TAStudio to clear (or otherwise edit) a subset of input columns.
	/// </summary>
	internal class MultitrackAdapter : IController
	{
		/// <summary>
		/// Input states in this definition will come from <see cref="ActiveSource"/>. All others will come from <see cref="BackingSource"/>.
		/// </summary>
		public ControllerDefinition ActiveDefinition { get; set; }

		public IController ActiveSource { get; set; }

		public IController BackingSource { get; set; }

		public ControllerDefinition Definition => BackingSource.Definition;

		/// <summary>Hidden controls a held key or pad may still press (issue 762); null for none.</summary>
		public System.Func<string, bool> PressableButtons { get; set; }

		/// <summary>Hidden analog controls the person's own stick, key or mouse may still move (issue 762); null for none.</summary>
		public System.Func<string, bool> PressableAxes { get; set; }

		public MultitrackAdapter(IController active, IController backing, ControllerDefinition activeDefinition,
			System.Func<string, bool> pressableButtons = null, System.Func<string, bool> pressableAxes = null)
		{
			ActiveSource = active;
			BackingSource = backing;
			ActiveDefinition = activeDefinition;
			PressableButtons = pressableButtons;
			PressableAxes = pressableAxes;
		}

		public bool IsPressed(string button)
		{
			if (ActiveDefinition.BoolButtons.Contains(button))
			{
				return ActiveSource.IsPressed(button);
			}
			else if (PressableButtons != null && PressableButtons(button))
			{
				// a hidden column's button is recorded only to press it (issue 762):
				// held, or already pressed in the movie, it stays pressed
				return ActiveSource.IsPressed(button) || BackingSource.IsPressed(button);
			}
			else
			{
				return BackingSource.IsPressed(button);
			}
		}
		public int AxisValue(string name)
		{
			if (ActiveDefinition.Axes.ContainsKey(name))
			{
				return ActiveSource.AxisValue(name);
			}
			else if (PressableAxes != null && PressableAxes(name))
			{
				// a hidden analog control the person's stick, key or mouse moves is
				// recorded; at rest it keeps what the frame had (issue 762)
				var live = ActiveSource.AxisValue(name);
				var neutral = BackingSource.Definition.Axes.TryGetValue(name, out var spec) ? spec.Neutral : 0;
				return live != neutral ? live : BackingSource.AxisValue(name);
			}
			else
			{
				return BackingSource.AxisValue(name);
			}
		}

		public IReadOnlyCollection<(string Name, int Strength)> GetHapticsSnapshot() => throw new NotImplementedException(); // don't use this
		public void SetHapticChannelStrength(string name, int strength) => throw new NotImplementedException(); // don't use this
	}
}
