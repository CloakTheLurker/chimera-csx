using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

using Chimera.Client.Common;
using Chimera.Client.GUI;

namespace Chimera.Tests.Client.GUI
{
	/// <summary>
	/// The order of a slot's files is part of the machine - the first is in the drive at boot and
	/// the rest follow in swap order - so it can be changed without removing everything and
	/// starting again (user, 2026-09-17: a PC-98 game can want its second disk booted).
	/// </summary>
	[TestClass]
	public class WizardFileOrderTests
	{
		private const string Declaration = """
			{
			  "slots": [
			    { "id": "floppy", "title": "Floppy disks", "min": 0, "max": -1, "formats": ["fdi"] },
			    { "id": "hdd", "title": "Hard disk", "min": 0, "max": 1, "formats": ["hdd"] }
			  ]
			}
			""";

		private static NewProjectWizard MakeForm()
		{
			NewProjectWizard form = new([ ], static _ => [ ]);
			form.Show();
			form.UseDeclaration(TestPackages.Slots(Declaration));
			foreach (var disk in new[] { "A", "B", "C" }) form.AddFileToSlot("floppy", $"/games/Disk {disk}.fdi");
			return form;
		}

		private static string[] Order(NewProjectWizard form)
			=> form.FilesInSlot("floppy").Select(static p => System.IO.Path.GetFileNameWithoutExtension(p)).ToArray();

		[TestMethod]
		public void AFileMovesUpAndDownAndTheRestKeepTheirOrder()
		{
			using var form = MakeForm();
			CollectionAssert.AreEqual(new[] { "Disk A", "Disk B", "Disk C" }, Order(form));
			form.MoveFileInSlot("floppy", 1, -1);
			CollectionAssert.AreEqual(new[] { "Disk B", "Disk A", "Disk C" }, Order(form), "the second disk is now the one that boots");
			form.MoveFileInSlot("floppy", 0, +1);
			form.MoveFileInSlot("floppy", 1, +1);
			CollectionAssert.AreEqual(new[] { "Disk A", "Disk C", "Disk B" }, Order(form));
		}

		[TestMethod]
		public void MovingPastEitherEndOrFromNowhereChangesNothing()
		{
			using var form = MakeForm();
			form.MoveFileInSlot("floppy", 0, -1);
			form.MoveFileInSlot("floppy", 2, +1);
			form.MoveFileInSlot("floppy", -1, +1);
			form.MoveFileInSlot("floppy", 7, -1);
			form.MoveFileInSlot("no such slot", 0, +1);
			CollectionAssert.AreEqual(new[] { "Disk A", "Disk B", "Disk C" }, Order(form));
		}

		private static IEnumerable<Button> Arrows(Control root)
			=> root.Controls.Cast<Control>().SelectMany(static c => Arrows(c).Concat(c is Button { Text: "▲" or "▼" } b ? new[] { b } : [ ]));

		[TestMethod]
		public void OnlyASlotThatTakesSeveralFilesHasTheButtonsAndTheyFollowTheSelection()
		{
			using var form = MakeForm();
			var arrows = Arrows(form).ToList();
			Assert.AreEqual(2, arrows.Count, "the floppy list has an Up and a Down; the single hard disk slot has neither");
			var up = arrows.Single(static b => b.Text == "▲");
			var down = arrows.Single(static b => b.Text == "▼");
			Assert.IsFalse(up.Enabled || down.Enabled, "nothing is selected, so there is nothing to move");

			var list = up.Parent.Controls.OfType<ListBox>().Single();
			list.SelectedIndex = 0;
			Assert.IsFalse(up.Enabled, "the first cannot go up");
			Assert.IsTrue(down.Enabled);

			down.PerformClick();
			CollectionAssert.AreEqual(new[] { "Disk B", "Disk A", "Disk C" }, Order(form));
			Assert.AreEqual(1, list.SelectedIndex, "the moved file stays selected, so the button can be pressed again");
			Assert.IsTrue(up.Enabled && down.Enabled);
			down.PerformClick();
			Assert.IsFalse(down.Enabled, "the last cannot go down");
		}

		/// <summary>
		/// A file chosen with others is added in the order of its name, not the
		/// order the picker hands them over: "Disc 2" before "Disc 10" (upstream
		/// 658). One at a time keeps the order it was added in.
		/// </summary>
		[TestMethod]
		public void NamesAddedTogetherComeInTheOrderAPersonReadsThem()
		{
			Assert.IsTrue(NewProjectWizard.NaturalCompare("Disc 2", "Disc 10") < 0, "2 before 10");
			Assert.AreEqual(0, NewProjectWizard.NaturalCompare("disc 02", "Disc 2"), "a leading zero is not part of the number");
			Assert.IsTrue(NewProjectWizard.NaturalCompare("Disc", "Disc 1") < 0, "a name that is a prefix comes first");
			Assert.AreEqual(0, NewProjectWizard.NaturalCompare("DISC 2", "disc 2"), "case does not matter");

			CollectionAssert.AreEqual(
				new[] { "/games/disc 1.chd", "/games/Disc 2.chd", "/games/Disc 10.chd" },
				NewProjectWizard.InNaturalOrder(new[] { "/games/Disc 10.chd", "/games/disc 1.chd", "/games/Disc 2.chd" }).ToArray());
		}

		/// <summary>
		/// After Remove a file stays picked - the one that took the removed file's
		/// place, or the last - so the button can be pressed again without hunting
		/// (upstream 657).
		/// </summary>
		[TestMethod]
		public void RemovingAFileKeepsAFilePicked()
		{
			using var form = MakeForm();
			var list = Arrows(form).First().Parent.Controls.OfType<ListBox>().Single();

			list.SelectedIndex = 1;
			form.RemoveFileInSlot("floppy", 1);
			CollectionAssert.AreEqual(new[] { "Disk A", "Disk C" }, Order(form));
			Assert.AreEqual(1, list.SelectedIndex, "the file that took its place is picked");

			form.RemoveFileInSlot("floppy", 1);
			Assert.AreEqual(0, list.SelectedIndex, "the last one is picked when the end goes");

			form.RemoveFileInSlot("floppy", 0);
			Assert.AreEqual(-1, list.SelectedIndex, "nothing is picked when the list is empty");

			form.RemoveFileInSlot("no such slot", 0); // a slot that does not exist is nothing, not an error
		}
	}
}
