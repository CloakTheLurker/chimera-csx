using System.Collections.Generic;
using System.Windows.Forms;

using Chimera.Client.Common;

namespace Chimera.Client.GUI
{
	public partial class SoundConfig : ThemedForm, IDialogParent
	{
		private readonly Config _config;

		private readonly Func<ESoundOutputMethod, IEnumerable<string>> _getDeviceNamesCallback;

		/// <summary>Restarts the sound output so a change made here is heard at once (issue 813).</summary>
		private readonly Action<ESoundOutputMethod, string> _applySound;

		private bool _programmaticallyChangingValue;

		// What the settings were when the window opened: Cancel puts them back (issue 813).
		private bool _wasSoundEnabled, _wasSoundEnabledNormal, _wasSoundEnabledRWFF, _wasMuteFrameAdvance;
		private ESoundOutputMethod _wasOutputMethod;
		private int _wasBufferSizeMs, _wasVolume, _wasVolumeRWFF;
		private string _wasDevice = "<default>";

		// The output the sound is running on now: only a change of output method, device or
		// buffer size needs the output restarted; volume and switches are live as they are written.
		private ESoundOutputMethod _runningOutputMethod;
		private string _runningDevice = "<default>";
		private int _runningBufferSizeMs;

		public IDialogController DialogController { get; }

		public SoundConfig(IDialogController dialogController, Config config, Func<ESoundOutputMethod, IEnumerable<string>> getDeviceNamesCallback, Action<ESoundOutputMethod, string> applySound)
		{
			_config = config;
			_getDeviceNamesCallback = getDeviceNamesCallback;
			_applySound = applySound;
			DialogController = dialogController;
			InitializeComponent();
			// Changes the Load-time wiring does not cover: choosing another device, a buffer
			// size, the RWFF/mute switches (Apply ignores programmatic sets made while loading).
			cbEnableRWFF.CheckedChanged += (_, _) => Apply();
			cbMuteFrameAdvance.CheckedChanged += (_, _) => Apply();
			BufferSizeNumeric.ValueChanged += (_, _) => Apply();
			listBoxSoundDevices.SelectedIndexChanged += (_, _) => Apply();
		}

		private void SoundConfig_Load(object sender, EventArgs e)
		{
			_programmaticallyChangingValue = true;

			cbEnableMaster.Checked = _config.SoundEnabled;
			cbEnableNormal.Checked = _config.SoundEnabledNormal;
			cbEnableRWFF.Checked = _config.SoundEnabledRWFF;
			cbMuteFrameAdvance.Checked = _config.MuteFrameAdvance;

			rbOutputMethodOpenAL.Checked = _config.SoundOutputMethod == ESoundOutputMethod.OpenAL;
			BufferSizeNumeric.Value = _config.SoundBufferSizeMs;
			tbNormal.Value = _config.SoundVolume;
			nudNormal.Value = _config.SoundVolume;
			tbRWFF.Value = _config.SoundVolumeRWFF;
			nudRWFF.Value = _config.SoundVolumeRWFF;
			// The list starts empty and was only filled when the output method was picked, so
			// opening the window and pressing OK used to reset the device to the default.
			PopulateDeviceList();
			UpdateSoundDialog();

			_wasSoundEnabled = _config.SoundEnabled;
			_wasSoundEnabledNormal = _config.SoundEnabledNormal;
			_wasSoundEnabledRWFF = _config.SoundEnabledRWFF;
			_wasMuteFrameAdvance = _config.MuteFrameAdvance;
			_wasOutputMethod = _config.SoundOutputMethod;
			_wasBufferSizeMs = _config.SoundBufferSizeMs;
			_wasVolume = _config.SoundVolume;
			_wasVolumeRWFF = _config.SoundVolumeRWFF;
			_wasDevice = _config.SoundDevice;
			_runningOutputMethod = _config.SoundOutputMethod;
			_runningDevice = _config.SoundDevice;
			_runningBufferSizeMs = _config.SoundBufferSizeMs;

			_programmaticallyChangingValue = false;
		}

		/// <summary>
		/// Writes the window's controls into the configuration and, when what changed needs the
		/// output restarted (its method, device or buffer size), restarts it, so a change is heard
		/// while the window is open (issue 813).
		/// </summary>
		private void Apply()
		{
			if (_programmaticallyChangingValue) return;
			_config.SoundEnabled = cbEnableMaster.Checked;
			_config.SoundEnabledNormal = cbEnableNormal.Checked;
			_config.SoundEnabledRWFF = cbEnableRWFF.Checked;
			_config.MuteFrameAdvance = cbMuteFrameAdvance.Checked;
			_config.SoundOutputMethod = GetSelectedOutputMethod();
			_config.SoundBufferSizeMs = (int)BufferSizeNumeric.Value;
			_config.SoundVolume = tbNormal.Value;
			_config.SoundVolumeRWFF = tbRWFF.Value;
			_config.SoundDevice = (string)listBoxSoundDevices.SelectedItem ?? "<default>";
			if (_config.SoundOutputMethod != _runningOutputMethod || _config.SoundDevice != _runningDevice
				|| _config.SoundBufferSizeMs != _runningBufferSizeMs)
			{
				_applySound(_runningOutputMethod, _runningDevice);
				_runningOutputMethod = _config.SoundOutputMethod;
				_runningDevice = _config.SoundDevice;
				_runningBufferSizeMs = _config.SoundBufferSizeMs;
			}
		}

		private ESoundOutputMethod GetSelectedOutputMethod()
			=> rbOutputMethodOpenAL.Checked ? ESoundOutputMethod.OpenAL : ESoundOutputMethod.Dummy;

		private void Ok_Click(object sender, EventArgs e)
		{
			// Everything is already live (Apply on every change); OK just keeps it.
			DialogResult = DialogResult.OK;
		}

		private void Cancel_Click(object sender, EventArgs e)
		{
			// Puts back what the window opened with, and restarts the output for it (issue 813).
			_config.SoundEnabled = _wasSoundEnabled;
			_config.SoundEnabledNormal = _wasSoundEnabledNormal;
			_config.SoundEnabledRWFF = _wasSoundEnabledRWFF;
			_config.MuteFrameAdvance = _wasMuteFrameAdvance;
			_config.SoundOutputMethod = _wasOutputMethod;
			_config.SoundBufferSizeMs = _wasBufferSizeMs;
			_config.SoundVolume = _wasVolume;
			_config.SoundVolumeRWFF = _wasVolumeRWFF;
			_config.SoundDevice = _wasDevice;
			if (_config.SoundOutputMethod != _runningOutputMethod || _config.SoundDevice != _runningDevice
				|| _config.SoundBufferSizeMs != _runningBufferSizeMs)
			{
				_applySound(_runningOutputMethod, _runningDevice);
			}
			Close();
		}

		private void PopulateDeviceList()
		{
			listBoxSoundDevices.Items.Clear();
			listBoxSoundDevices.Items.Add("<default>");
			listBoxSoundDevices.SelectedIndex = 0;
			foreach (var name in _getDeviceNamesCallback(GetSelectedOutputMethod()))
			{
				listBoxSoundDevices.Items.Add(name);
				if (name == _config.SoundDevice)
				{
					listBoxSoundDevices.SelectedItem = name;
				}
			}
		}

		private void OutputMethodRadioButtons_CheckedChanged(object sender, EventArgs e)
		{
			if (((RadioButton)sender).Checked)
			{
				PopulateDeviceList();
			}
			Apply();
		}

		private void TrackBar1_Scroll(object sender, EventArgs e)
		{
			nudNormal.Value = tbNormal.Value;
			Apply();
		}

		private void TbRwff_Scroll(object sender, EventArgs e)
		{
			nudRWFF.Value = tbRWFF.Value;
			Apply();
		}

		private void SoundVolNumeric_ValueChanged(object sender, EventArgs e)
		{
			tbNormal.Value = (int)nudNormal.Value;

			// If the user is changing the volume, automatically turn on/off sound accordingly
			if (!_programmaticallyChangingValue)
			{
				cbEnableNormal.Checked = tbNormal.Value != 0;
			}
			Apply();
		}

		private void UpdateSoundDialog()
		{
			cbEnableRWFF.Enabled = cbEnableNormal.Checked;
			grpSoundVol.Enabled = cbEnableMaster.Checked;
		}

		private void UpdateSoundDialog(object sender, EventArgs e)
		{
			UpdateSoundDialog();
			Apply();
		}

		private void nudRWFF_ValueChanged(object sender, EventArgs e)
		{
			tbRWFF.Value = (int)nudRWFF.Value;
			Apply();
		}
	}
}
