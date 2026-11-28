using System.IO;

using Chimera.Client.Common;

namespace Chimera.Tests.Client.Common
{
	/// <summary>
	/// A core's own files go in one Output folder, in a folder named after the core
	/// (upstream 655): the core's name in lower case, spaces as dashes, characters
	/// a file name cannot hold removed. The per-system paths are gone; an old
	/// config's rows for them are left on disk and never read.
	/// </summary>
	[TestClass]
	public class OutputPathsTests
	{
		[TestMethod]
		public void ACoreFolderIsItsNameAsAPlainFileName()
		{
			Assert.AreEqual("flycast", PathEntryCollection.CoreIdFor("Flycast"));
			Assert.AreEqual("genesis-plus-gx", PathEntryCollection.CoreIdFor("Genesis Plus GX"));
			Assert.AreEqual("bsnes-v115", PathEntryCollection.CoreIdFor("bsnes v115"));
			Assert.AreEqual("", PathEntryCollection.CoreIdFor(" . "), "a name that is only dots has no folder");
			Assert.AreEqual("", PathEntryCollection.CoreIdFor(""));
			Assert.AreEqual("", PathEntryCollection.CoreIdFor((string)null));
		}

		[TestMethod]
		public void FilesGoInTheOutputFolderOfTheCore()
		{
			PathEntryCollection paths = new();
			var output = Path.Combine(paths.GlobalBaseAbsolutePath(), "output");
			Assert.AreEqual(Path.GetFullPath(output), paths.OutputAbsolutePath());
			Assert.AreEqual(Path.GetFullPath(Path.Combine(output, "flycast")), paths.OutputForCore("Flycast"));
			Assert.AreEqual(Path.GetFullPath(output), paths.OutputForCore(""), "no core open: Output itself");
		}

		[TestMethod]
		public void AnOldPerSystemPathIsNotRead()
		{
			PathEntryCollection paths = new();
			var old = Path.Combine(Path.GetTempPath(), "chimera-old-nes-folder");
			paths.Paths.Add(new("NES", "ROM", old));
			Assert.AreNotEqual(Path.GetFullPath(old), paths.RomAbsolutePath(), "the NES row is ignored");
			Assert.AreEqual(Path.GetFullPath(paths.GlobalBaseAbsolutePath()), paths.RomAbsolutePath(),
				"the ROM folder is the global one, which defaults to the base");
		}
	}
}
