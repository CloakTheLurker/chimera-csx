using System.IO;
using System.Linq;

using Chimera.Client.Common;
using Chimera.Emulation.Common;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using Newtonsoft.Json;

namespace Chimera.Tests.Client.Common.CorePackages
{
	/// <summary>
	/// A firmware entry may take any file of its size and name its known dumps
	/// (user-decided 2026-12-04, issue 725). Its "sha1" and "sha1s" are then the
	/// dumps it knows to be good, found by hash and named; any other file of the
	/// declared size is the person's own, pinned by its hash, and a file of
	/// another size is refused. An item of "sha1s" may be a hash or a hash with
	/// the name the package gives that dump. An entry without the key behaves as
	/// it always did: exact files only.
	/// </summary>
	[TestClass]
	public class FirmwareAnyDumpTests
	{
		private const string Verified = "1293D68BF9643BC4F36954C1E80E38F39864528D";
		private const string Other = "DF5A0D2D49DE38FBD31CC2AAB8E62C8550E655C0";
		private const string Named = "CE31CFD83A86A850B5B110A3AC05B634F186C1F1";
		private const string Unknown = "2222222222222222222222222222222222222222";

		private static CoreFirmwareDecl AnyDecl() => JsonConvert.DeserializeObject<CoreFirmwareDecl>(
			$"{{\"id\":\"logo\",\"display\":\"The logo\",\"size\":16,\"sha1\":\"{Verified}\",\"label\":\"Rev 1\",\"acceptAny\":true,"
			+ $"\"sha1s\":[\"{Other}\",{{\"sha1\":\"{Named}\",\"label\":\"Rev 2\"}}]}}")!;

		private static string FileOf(int size, byte seed)
		{
			var path = Path.Combine(Path.GetTempPath(), $"chimera-fw-any-{Path.GetRandomFileName()}");
			var bytes = new byte[size];
			for (var i = 0; i < size; i++) bytes[i] = (byte) (i + seed);
			File.WriteAllBytes(path, bytes);
			return path;
		}

		[TestMethod]
		public void ADumpMayBeAHashOrANamedOne()
		{
			var decl = AnyDecl();
			CollectionAssert.AreEqual(new[] { Verified, Other, Named }, decl.KnownSha1s.ToArray(),
				"the verified dump first, then each of the others, named or not");
			Assert.AreEqual("Rev 1", decl.KnownDumpName(Verified), "the entry's label names its own dump when it takes any file");
			Assert.AreEqual("Rev 2", decl.KnownDumpName(Named), "a named item names its dump");
			Assert.AreEqual("", decl.KnownDumpName(Other), "an item written as a bare hash names nothing");
			Assert.AreEqual("", decl.KnownDumpName(Unknown), "a hash the entry never heard of");
			Assert.IsTrue(decl.AcceptAny);
		}

		[TestMethod]
		public void AnEntryWithoutTheKeyNamesNoDump()
		{
			var exact = JsonConvert.DeserializeObject<CoreFirmwareDecl>(
				$"{{\"id\":\"logo\",\"size\":16,\"label\":\"Rev 1\",\"sha1\":\"{Verified}\"}}")!;
			Assert.IsFalse(exact.AcceptAny);
			Assert.AreEqual("", exact.KnownDumpName(Verified),
				"without the key the label is the release the entry stands for, never a dump's name");
			CollectionAssert.AreEqual(new[] { Verified }, exact.KnownSha1s.ToArray());
		}

		[TestMethod]
		public void WhatAFileIsToAnEntry()
		{
			var any = AnyDecl();
			Assert.AreEqual(FirmwareTake.Known, FirmwareRule.Take(any, Named, 16, gameCore: false), "a named dump is known");
			Assert.AreEqual(FirmwareTake.Own, FirmwareRule.Take(any, Unknown, 16, gameCore: false), "another file of its size is the person's own");
			Assert.AreEqual(FirmwareTake.WrongSize, FirmwareRule.Take(any, Unknown, 15, gameCore: false), "another size is refused");
			Assert.AreEqual(FirmwareTake.WrongSize, FirmwareRule.Take(any, Unknown, -1, gameCore: false), "a size that cannot be measured is judged as wrong");

			var exact = new CoreFirmwareDecl { Id = "logo", Size = 16, Sha1 = Verified };
			Assert.AreEqual(FirmwareTake.Refused, FirmwareRule.Take(exact, Unknown, 16, gameCore: false), "an entry without the key takes exact files only");
			Assert.AreEqual(FirmwareTake.Own, FirmwareRule.Take(exact, Unknown, 16, gameCore: true), "a game core's file of its own, as before");
			Assert.AreEqual(FirmwareTake.Known, FirmwareRule.Take(exact, Verified, 16, gameCore: true));

			var unpinned = new CoreFirmwareDecl { Id = "eeprom", Name = "eeprom.bin" };
			Assert.AreEqual(FirmwareTake.Unpinned, FirmwareRule.Take(unpinned, Unknown, 3, gameCore: false), "an entry that pins no hash takes the one file");
		}

		/// <summary>
		/// A file of the person's own for an entry that takes any is remembered
		/// under its own hash as well as for the id, never under the original's,
		/// and the dump the entry showed before is dropped (issue 725).
		/// </summary>
		[TestMethod]
		public void AFileOfThePersonsOwnIsRememberedByItsOwnHash()
		{
			var mine = FileOf(16, seed: 3);
			var sha1 = CoreFirmwareStore.Sha1Of(File.ReadAllBytes(mine));
			try
			{
				Assert.AreNotEqual(Verified, sha1);
				Config config = new();
				// the known dump the entry showed before
				config.CoreFirmware[CoreFirmwareStore.KeyFor("synth", new CoreFirmwareDecl { Id = "logo", Sha1 = Verified })] = "the original.bin";

				CoreFirmwareStore.RememberChosen(config, "synth", AnyDecl(), mine);

				Assert.IsTrue(config.CoreFirmware.TryGetValue($"synth/logo#{sha1}", out var own), "a file of the person's own is known by its own hash, upper case");
				Assert.AreEqual(mine, own);
				Assert.AreEqual(mine, CoreFirmwareStore.GetPath(config, "synth", "logo"));
				Assert.IsFalse(config.CoreFirmware.ContainsKey($"synth/logo#{Verified}"),
					"the known dump chosen before is no longer the answer");
				var entry = CoreFirmwareStore.Describe(config, "synth", AnyDecl());
				Assert.AreEqual(CoreFirmwareState.Unrecognised, entry.State, "the right size, a dump the core never saw");
				Assert.AreEqual(mine, entry.Path);

				CoreFirmwareStore.RememberChoice(config, "synth", AnyDecl(), null, sha1);
				Assert.IsFalse(config.CoreFirmware.ContainsKey($"synth/logo#{sha1}"), "clearing forgets the own dump");
				Assert.IsFalse(config.CoreFirmware.ContainsKey("synth/logo"), "and the id");
			}
			finally
			{
				File.Delete(mine);
			}
		}

		[TestMethod]
		public void AKnownDumpIsNamedWhereverItIsFound()
		{
			var file = FileOf(16, seed: 9);
			var sha1 = CoreFirmwareStore.Sha1Of(File.ReadAllBytes(file));
			try
			{
				var decl = new CoreFirmwareDecl
				{
					Id = "logo",
					Display = "The logo",
					Size = 16,
					AcceptAny = true,
					Sha1 = Unknown,
					Sha1s = [ new FirmwareDump { Sha1 = sha1, Label = "Revised logo" } ],
				};
				Config config = new();
				CoreFirmwareStore.RememberChosen(config, "synth", decl, file);
				var entry = CoreFirmwareStore.Describe(config, "synth", decl);
				Assert.AreEqual(CoreFirmwareState.Good, entry.State);
				Assert.AreEqual("Revised logo", entry.KnownDumpName, "the dump on hand is named");
			}
			finally
			{
				File.Delete(file);
			}
		}
	}
}
