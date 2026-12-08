using Chimera.Client.GUI;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// Issue 739: a seek that would replay for long asks first. With Turbo seek
	/// off, the question says turning it on would be much faster, and where the
	/// box is; nothing is added while it is on.
	/// </summary>
	[TestClass]
	public class LongSeekQuestionTests
	{
		[TestMethod]
		public void WithTurboSeekOffTheQuestionSaysTurningItOnIsFaster()
		{
			var text = TAStudio.LongSeekQuestion(12000, 9000, 3500, turboSeek: false);

			StringAssert.Contains(text, "Turbo seek is off");
			StringAssert.Contains(text, "Playback box", "it says where the box is");
			StringAssert.Contains(text, "much faster");
		}

		[TestMethod]
		public void WithTurboSeekOnNothingIsAdded()
		{
			var text = TAStudio.LongSeekQuestion(12000, 9000, 3500, turboSeek: true);

			Assert.IsFalse(text.Contains("Turbo seek"), "no note while it is on");
		}

		[TestMethod]
		public void TheQuestionNamesTheFrameTheFramesAndTheSpeed()
		{
			var text = TAStudio.LongSeekQuestion(12000, 9000, 3500, turboSeek: true);

			StringAssert.Contains(text, "12000", "the frame asked for");
			StringAssert.Contains(text, 9000.ToString("n0"), "the frames the seek replays");
			StringAssert.Contains(text, 3500.ToString("F0"), "the speed the last seek ran at");
		}
	}
}
