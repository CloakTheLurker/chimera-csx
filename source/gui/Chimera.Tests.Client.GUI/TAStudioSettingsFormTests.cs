using System.Linq;
using System.Windows.Forms;

using Chimera.Client.GUI;
using Chimera.Emulation.Common;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// TAStudio's settings window has a "Branch screenshot size" box on its Misc page (issue 237),
	/// and the box accepts the sizes the setting allows.
	/// </summary>
	/// <remarks>
	/// The window is only built here, not shown: shown without a running TAStudio it closes
	/// itself. So what the box is loaded with and what the Apply button stores are not covered
	/// by this test; ScreenshotFormTests covers the default and the limits the value goes through.
	/// </remarks>
	[TestClass]
	public class TAStudioSettingsFormTests
	{
		[TestMethod]
		public void TheBranchScreenshotSizeBoxIsOnTheMiscPage()
		{
			TAStudio.AllSettings settings = new()
			{
				GeneralClientSettings = new TAStudio.TAStudioSettings(),
				// the patterns are what a running TAStudio fills in for the controller; none are needed here
				MovieSettings = new TAStudio.MovieClientSettings { BoolPatterns = [ ], AxisPatterns = [ ] },
			};
			Assert.AreEqual(320, settings.GeneralClientSettings.BranchScreenshotSide, "the default for new settings");
			var pad = new ControllerDefinition("pad") { BoolButtons = { "A" } }.MakeImmutable();
			using TAStudioSettingsForm form = new(settings, pad, static _ => { });
			var box = (NumericUpDown) form.Controls.Find("BranchScreenshotNum", searchAllChildren: true).Single();
			Assert.AreEqual("Misc", box.Parent.Text);
			Assert.AreEqual((decimal) ScreenshotForm.SmallestBranchPreviewSide, box.Minimum);
			Assert.AreEqual((decimal) ScreenshotForm.LargestBranchPreviewSide, box.Maximum);
		}

		/// <summary>
		/// "Crash copy every ... seconds" is on the Misc page, in seconds, and 0 is offered: it
		/// keeps no copy at all (upstream 0effb5f3, issue 746, user-decided: 60 by default).
		/// </summary>
		[TestMethod]
		public void TheCrashCopyIntervalIsOnTheMiscPage()
		{
			TAStudio.AllSettings settings = new()
			{
				GeneralClientSettings = new TAStudio.TAStudioSettings(),
				MovieSettings = new TAStudio.MovieClientSettings { BoolPatterns = [ ], AxisPatterns = [ ] },
			};
			Assert.AreEqual(60000u, settings.GeneralClientSettings.CrashCopyInterval, "the default for new settings");
			var pad = new ControllerDefinition("pad") { BoolButtons = { "A" } }.MakeImmutable();
			using TAStudioSettingsForm form = new(settings, pad, static _ => { });
			var box = (NumericUpDown) form.Controls.Find("CrashCopyIntervalNum", searchAllChildren: true).Single();
			Assert.AreEqual("Misc", box.Parent.Text);
			Assert.AreEqual(0m, box.Minimum, "0 keeps no copy");
			Assert.AreEqual(86400m, box.Maximum);
		}

		/// <summary>
		/// "Keep playing after rewinding" is on the Misc page, under the branch-load checkbox
		/// (upstream 97588401, issue 868). It is on at first here: this window always kept playing
		/// after a rewind made while playing, and the setting now lets a person turn that off.
		/// </summary>
		[TestMethod]
		public void KeepPlayingAfterRewindingIsOnTheMiscPageAndOnAtFirst()
		{
			TAStudio.AllSettings settings = new()
			{
				GeneralClientSettings = new TAStudio.TAStudioSettings(),
				MovieSettings = new TAStudio.MovieClientSettings { BoolPatterns = [ ], AxisPatterns = [ ] },
			};
			Assert.IsTrue(settings.GeneralClientSettings.KeepPlayingAfterRewinding, "the default for new settings");
			var pad = new ControllerDefinition("pad") { BoolButtons = { "A" } }.MakeImmutable();
			using TAStudioSettingsForm form = new(settings, pad, static _ => { });
			var box = (CheckBox) form.Controls.Find("KeepPlayingAfterRewindingCheckbox", searchAllChildren: true).Single();
			Assert.AreEqual("Misc", box.Parent.Text);
			Assert.AreEqual("Keep playing after rewinding", box.Text);
			// not shown, so its Load has not run to load the setting into the box (see the class remarks)
		}
	}
}
