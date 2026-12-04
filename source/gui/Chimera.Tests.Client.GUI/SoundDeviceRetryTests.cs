using System;
using System.Collections.Generic;
using System.Linq;

using Chimera.Audio;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// A lost sound device is looked for again (upstream 94cdefba): the device chosen in Config &gt; Sound, else the
	/// system's own, at most once a second, the reopening said once and the reason none opened said once.
	/// </summary>
	[TestClass]
	public class SoundDeviceRetryTests
	{
		private sealed class Devices
		{
			public readonly List<string> Asked = new();
			public readonly List<string> Said = new();
			public readonly HashSet<string> Open = new(StringComparer.Ordinal);
			public DateTime Now = new(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

			public bool OpenDevice(string name)
			{
				Asked.Add(name ?? "(system)");
				return Open.Contains(name ?? "");
			}

			public SoundDeviceRetry Retry(string chosen) => new(chosen, OpenDevice, Said.Add, () => Now);
		}

		/// <summary>
		/// The chosen device is tried first; one that will not open gives way to the system's own, and both in
		/// one look, as upstream does.
		/// </summary>
		[TestMethod]
		public void TheChosenDeviceIsTriedElseTheSystems()
		{
			var devices = new Devices();
			devices.Open.Add("");
			var retry = devices.Retry("Speakers");
			Assert.IsTrue(retry.TryOpen(out var on), "the system's own opened");
			CollectionAssert.AreEqual(new[] { "Speakers", "(system)" }, devices.Asked);
			Assert.AreEqual("", on, "it is the system's own");
			StringAssert.Contains(devices.Said.Single(), "the sound plays again on the system's own device");
		}

		/// <summary>A chosen device that opens is the one said, and nothing else is asked.</summary>
		[TestMethod]
		public void AChosenDeviceThatOpensIsTheOneSaid()
		{
			var devices = new Devices();
			devices.Open.Add("Speakers");
			var retry = devices.Retry("Speakers");
			Assert.IsTrue(retry.TryOpen(out var on));
			CollectionAssert.AreEqual(new[] { "Speakers" }, devices.Asked);
			Assert.AreEqual("Speakers", on);
			StringAssert.Contains(devices.Said.Single(), "the sound plays again on Speakers");
		}

		/// <summary>
		/// Nothing opens: it is said once that none would, and looking again waits a second; it is said again only
		/// when the device comes back, once.
		/// </summary>
		[TestMethod]
		public void NoDeviceIsSaidOnceAndLookedForOnceASecond()
		{
			var devices = new Devices();
			var retry = devices.Retry("Speakers");
			Assert.IsFalse(retry.TryOpen(out _), "none would open");
			Assert.AreEqual(1, devices.Said.Count);
			StringAssert.Contains(devices.Said[0], "no sound device would open; trying again every second");

			devices.Asked.Clear();
			Assert.IsFalse(retry.TryOpen(out _), "not yet a second");
			Assert.AreEqual(0, devices.Asked.Count, "nothing was asked of the driver");

			devices.Now = devices.Now.AddSeconds(1);
			devices.Open.Add("");
			Assert.IsTrue(retry.TryOpen(out var on), "a second has passed");
			Assert.AreEqual("", on);
			Assert.AreEqual(2, devices.Said.Count, "the reopening is said, and the reason once");
			StringAssert.Contains(devices.Said[1], "the sound plays again");
		}
	}
}
