using Chimera.Client.Common;

namespace Chimera.Tests.Client.Common.config
{
	/// <summary>
	/// Issue 738: Turbo seek is on unless the person turned it off. A config
	/// written before the change carries the old default - false - for everyone,
	/// the person's choice or not, so it is turned on once and a later choice
	/// stands; the same one-time rule as the tools no longer floating.
	/// </summary>
	[TestClass]
	public class TurboSeekDefaultTests
	{
		[TestMethod]
		public void AFreshConfigHasTurboSeekOn()
		{
			var config = new Config();

			config.ResolveDefaults();

			Assert.IsTrue(config.TurboSeek);
		}

		[TestMethod]
		public void AConfigFromBeforeTheChangeIsTurnedOnOnce()
		{
			var config = new Config { TurboSeek = false, TurboSeekDefaultedOn = false };

			config.ResolveDefaults();

			Assert.IsTrue(config.TurboSeek);
			Assert.IsTrue(config.TurboSeekDefaultedOn, "the flip is remembered, so it happens once");
		}

		[TestMethod]
		public void AChoiceMadeAfterTheChangeStands()
		{
			var config = new Config { TurboSeek = false, TurboSeekDefaultedOn = true };

			config.ResolveDefaults();

			Assert.IsFalse(config.TurboSeek, "turned off after the change, it stays off");
		}
	}
}
