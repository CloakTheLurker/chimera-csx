using System;
using System.IO;

using Chimera.Client.GUI;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// Issue 360: a person loading another branch over changes the current branch
	/// does not hold is asked whether to update it first (owner, 2026-10-24). Not
	/// when there is no current branch, not when it is the current branch that is
	/// loaded again, and not when nothing changed.
	/// </summary>
	[TestClass]
	public class BranchLoadAsksTests
	{
		[TestMethod]
		public void AnotherBranchOverChangesAsks()
		{
			Assert.IsTrue(BookmarksBranchesBox.AsksBeforeLoading(current: 0, target: 1, branchCount: 2, differs: () => true));
			Assert.IsFalse(BookmarksBranchesBox.AsksBeforeLoading(current: 0, target: 1, branchCount: 2, differs: () => false), "nothing changed");
		}

		/// <summary>
		/// The branch list's Remove button (upstream 692): it exists, it is in the
		/// panel, and it runs the removal the context menu runs, so one Undo puts
		/// all the picked branches back.
		/// </summary>
		[TestMethod]
		public void TheBranchListHasItsRemoveButton()
		{
			var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
			while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "official-cores.json"))) dir = dir.Parent;
			if (dir is null)
			{
				Assert.Inconclusive("the source tree is not beside this assembly, so the Designer file cannot be read");
				return;
			}
			var designer = File.ReadAllText(Path.Combine(dir.FullName, "source", "gui", "Chimera.Client.GUI",
				"tools", "TAStudio", "BookmarksBranchesBox.Designer.cs"));
			StringAssert.Contains(designer, "\n\t\t\tthis.DeleteBranchButton = new System.Windows.Forms.Button();\n");
			StringAssert.Contains(designer, "this.BookmarksBranchesGroupBox.Controls.Add(this.DeleteBranchButton);");
			StringAssert.Contains(designer, "this.DeleteBranchButton.Click += new System.EventHandler(this.RemoveBranchToolStripMenuItem_Click);");
		}

		[TestMethod]
		public void TheCurrentBranchAgainOrNoneDoesNotAsk()
		{
			var compared = 0;
			bool Differs() { compared++; return true; }

			Assert.IsFalse(BookmarksBranchesBox.AsksBeforeLoading(current: 1, target: 1, branchCount: 2, Differs), "going back to the current branch");
			Assert.IsFalse(BookmarksBranchesBox.AsksBeforeLoading(current: -1, target: 1, branchCount: 2, Differs), "no current branch");
			Assert.IsFalse(BookmarksBranchesBox.AsksBeforeLoading(current: 2, target: 1, branchCount: 2, Differs), "a current branch since removed");
			Assert.AreEqual(0, compared, "the movie is not compared when the answer is already known");
		}
	}
}
