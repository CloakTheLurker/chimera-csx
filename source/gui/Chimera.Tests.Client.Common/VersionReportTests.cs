using Chimera.Client.Common;

namespace Chimera.Tests.Client.Common
{
	/// <summary>
	/// Help &gt; Copy Version Info (issue #188): the two lines a bug report starts
	/// with, in the template's own words, so they are pasted and not retyped.
	/// </summary>
	[TestClass]
	public class VersionReportTests
	{
		private const string Build = "Commit 1ab07c06c (2026-10-06 19:05 CEST)";

		[TestMethod]
		public void ARunningCoreIsNamedWithItsVersionUnderTheBuild()
			=> Assert.AreEqual(
				"**Chimera build:** Commit 1ab07c06c (2026-10-06 19:05 CEST)\n**Core and version:** RPCS3 2026-10-07 08:35 CEST  (1924ad8b)",
				VersionReport.Text(Build, "RPCS3", "2026-10-07 08:35 CEST  (1924ad8b)"));

		[TestMethod]
		public void WithNoCoreRunningThereIsOnlyTheBuild()
		{
			Assert.AreEqual("**Chimera build:** " + Build, VersionReport.Text(Build, null, null));
			Assert.AreEqual("**Chimera build:** " + Build, VersionReport.Text(Build, " ", "2026-10-07"));
		}

		[TestMethod]
		public void ACoreThatSaysNoVersionIsStillNamed()
			=> Assert.AreEqual(
				"**Chimera build:** " + Build + "\n**Core and version:** Ruffle",
				VersionReport.Text(Build, "Ruffle", ""));

		[TestMethod]
		public void ACoreIsAlsoNamedWithItsSystemAndRenderer()
			=> Assert.AreEqual(
				"**Chimera build:** " + Build
					+ "\n**Core and version:** Xenia 2026-12-01 (1234abc)"
					+ "\n**System:** Xbox 360 (X360)"
					+ "\n**Renderer:** vulkan-hw (the default)",
				VersionReport.Text(Build, "Xenia", "2026-12-01 (1234abc)", "Xbox 360 (X360)",
					new IssueReport.ChangedSetting("Renderer", "vulkan-hw", "vulkan-hw", "renderer")));

		[TestMethod]
		public void ACoreWithNoSystemOrRendererSaysSo()
			=> Assert.AreEqual(
				"**Chimera build:** " + Build
					+ "\n**Core and version:** Synth"
					+ "\n**System:** <!-- the core did not say -->"
					+ "\n**Renderer:** none (the core has no renderer setting)",
				VersionReport.Text(Build, "Synth", "", "", null));
	}
}
