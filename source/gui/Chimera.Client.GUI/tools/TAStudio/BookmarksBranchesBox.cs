using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

using Chimera.Client.Common;
using Chimera.Client.GUI.Properties;
using Chimera.Common.CollectionExtensions;
using Chimera.Emulation.Common;

namespace Chimera.Client.GUI
{
	public partial class BookmarksBranchesBox : UserControl, IDialogParent
	{
		private const string BranchNumberColumnName = "BranchNumberColumn";
		private const string FrameColumnName = "FrameColumn";
		private const string UserTextColumnName = "TextColumn";

		private readonly ScreenshotForm _screenshot = new ScreenshotForm();

		private ITasMovie Movie => Tastudio.CurrentTasMovie;
		private ITasBranchCollection Branches => Movie.Branches;

		private IMainFormForTools MainForm => Tastudio.MainForm;
		private TasBranch _backupBranch;

		/// <summary>The branches a Remove took, with the place each had, so one Undo puts them all back (upstream 692).</summary>
		private readonly List<(int Index, TasBranch Branch)> _backupRemovals = new();

		private BranchUndo _branchUndo = BranchUndo.None;

		public void SetBackupMaxSteps(int value)
		{
			if (_backupBranch != null) _backupBranch.ChangeLog.MaxSteps = value;
			foreach (var (_, branch) in _backupRemovals) branch.ChangeLog.MaxSteps = value;
		}

		public void ClearBackupBranch()
		{
			_backupBranch = null;
			_backupRemovals.Clear();
			UndoBranchToolStripMenuItem.Enabled = UndoBranchButton.Enabled = false;
		}

		private enum BranchUndo
		{
			Load,
			Update,
			Text,
			Remove,
			None,
		}

		public TAStudio Tastudio { get; set; }

		public IDialogController DialogController => Tastudio.MainForm;

		public BookmarksBranchesBox()
		{
			InitializeComponent();
			UndoBranchButton.Image = Resources.Undo;
			JumpToBranchButton.Image = Resources.JumpTo;
			UpdateBranchButton.Image = Resources.Reboot;
			AddWithTextBranchButton.Image = Resources.AddEdit;
			AddBranchButton.Image = Resources.Add;
			LoadBranchButton.Image = Resources.Debugger;
			DeleteBranchButton.Image = Resources.Delete;
			AddBranchContextMenu.Image = Resources.Add;
			AddBranchWithTextContextMenuItem.Image = Resources.AddEdit;
			LoadBranchContextMenuItem.Image = Resources.Debugger;
			UpdateBranchContextMenuItem.Image = Resources.UpdateBranch;
			UpdateWithTextToolStripMenuItem.Image = Resources.UpdateWithText;
			EditBranchTextContextMenuItem.Image = Resources.Pencil;
			JumpToBranchContextMenuItem.Image = Resources.JumpTo;
			UndoBranchToolStripMenuItem.Image = Resources.Undo;
			RemoveBranchContextMenuItem.Image = Resources.Delete;
			SetupColumns();
			BranchView.QueryItemText += QueryItemText;
			BranchView.QueryItemBkColor += QueryItemBkColor;
		}

		public void UpdateHotkeyTooltips(Config config)
		{
			if (config.HotkeyBindings["Add Branch"].Length > 0)
			{
				toolTip1.SetToolTip(AddBranchButton, $"Add Branch ({config.HotkeyBindings["Add Branch"]})");
			}
			else
			{
				toolTip1.SetToolTip(AddBranchButton, "Add Branch");
			}

			if (config.HotkeyBindings["Delete Branch"].Length > 0)
			{
				toolTip1.SetToolTip(DeleteBranchButton, $"Remove Branch ({config.HotkeyBindings["Delete Branch"]})");
			}
			else
			{
				toolTip1.SetToolTip(DeleteBranchButton, "Remove Branch");
			}
		}

		private void SetupColumns()
		{
			BranchView.AllColumns.Clear();
			BranchView.AllColumns.Add(new(name: BranchNumberColumnName, widthUnscaled: 30, text: "#"));
			BranchView.AllColumns.Add(new(name: FrameColumnName, widthUnscaled: 64, text: "Frame"));
			BranchView.AllColumns.Add(new(name: UserTextColumnName, widthUnscaled: 90, text: "UserText"));
		}

		private void QueryItemText(InputRoll sender, int index, RollColumn column, out string text, ref int offsetX, ref int offsetY)
		{
			text = "";

			// This could happen if the control is told to redraw while Tastudio is rebooting, as we would not have a TasMovie just yet
			if (Tastudio.CurrentTasMovie == null)
			{
				return;
			}

			text = column.Name switch
			{
				BranchNumberColumnName => (index + 1).ToString(),
				FrameColumnName => Branches[index].Frame.ToString(),
				UserTextColumnName => Branches[index].UserText,
				_ => text,
			};
		}

		private void QueryItemBkColor(InputRoll sender, int index, RollColumn column, ref Color color)
		{
			// This could happen if the control is told to redraw while Tastudio is rebooting, as we would not have a TasMovie just yet
			if (Tastudio.CurrentTasMovie == null)
			{
				return;
			}

			var branch = Branches[index];
			if (branch != null)
			{
				var record = Movie[branch.Frame];
				if (index == Branches.Current)
				{
					color = Tastudio.Palette.CurrentFrame_InputLog;
				}
				// the branch's own lag, as it was made or saved: an edit before it
				// must not change its colour (upstream 2dbcc1bc, issue 840)
				else if (branch.Lagged.HasValue)
				{
					color = branch.Lagged.Value
						? Tastudio.Palette.LagZone_InputLog
						: Tastudio.Palette.GreenZone_InputLog;
				}
				else if (record.Lagged.HasValue)
				{
					color = record.Lagged.Value
						? Tastudio.Palette.LagZone_InputLog
						: Tastudio.Palette.GreenZone_InputLog;
				}
			}

			// Highlight the branch cell a little, if hovering over it
			if (BranchView.CurrentCell is { RowIndex: int targetRow, Column.Name: BranchNumberColumnName }
				&& index == targetRow && column.Name is BranchNumberColumnName)
			{
				color = ThemeEngine.Hovered(color);
			}
		}

		// used to capture a reserved state immediately on branch creation
		// while also not doing a double state
		private class BufferedStatable : IStatable
		{
			private readonly byte[] _bufferedState;

			public BufferedStatable(byte[] state)
				=> _bufferedState = state;

			public bool AvoidRewind => true;

			public void SaveStateBinary(BinaryWriter writer)
				=> writer.Write(_bufferedState);

			public void LoadStateBinary(BinaryReader reader)
				=> throw new NotImplementedException();
		}

		/// <summary>
		/// Add a new branch. When the movie was edited at a row the machine has not
		/// run yet, the machine is first played up to this frame with the edit in
		/// it, and the branch is taken when that replay lands (upstream baf4b474):
		/// its input and its state are then of one moment.
		/// </summary>
		/// <param name="after">what the caller says once it exists - after the replay, when there is one</param>
		public void Branch(Action after = null)
		{
			if (Tastudio.CatchUpBeforeBranch(() =>
				{
					AddBranchNow();
					after?.Invoke();
				}))
			{
				return;
			}
			AddBranchNow();
			after?.Invoke();
		}

		/// <summary>The branch, from the machine as it stands.</summary>
		private void AddBranchNow()
		{
			var branch = CreateBranch();
			// a new branch takes a number no branch of this project has had (upstream 039e9f0d,
			// issue 733): its own text when it has one, the number's default name when it has none
			branch.UserText = Branches.TextForNewBranch(Movie.Branches.NewBranchText);
			Movie.Branches.NewBranchText = ""; // reset every time it's used
			Branches.Add(branch);
			branch.UserData = ScriptUserData.CaptureText(); // issue 534: the scripts' bag as it is now
			BranchView.RowCount = Branches.Count;
			Branches.Current = Branches.Count - 1;
			Movie.TasSession.UpdateValues(Tastudio.Emulator.Frame, Branches.Current);
			// the branch was made from the machine as it stands, so this frame is
			// worth having in the history too - and pinning it, which RefreshPins
			// does, keeps it there. Not when an edit the machine has not run
			// means this state is not the movie's (upstream baf4b474).
			if (!Tastudio.EditsWaiting(Tastudio.Emulator.Frame))
			{
				Movie.States.Capture(Tastudio.Emulator.Frame);
			}
			Movie.RefreshPins();
			TidyBranchStates();
			BranchView.ScrollToIndex(Branches.Current);
			BranchView.DeselectAll();
			Select(Branches.Current, true);
			BranchView.Refresh();
			Tastudio.RefreshDialog();
		}

		public TasBranch SelectedBranch
			=> BranchView.AnyRowsSelected ? Branches[BranchView.FirstSelectedRowIndex] : null;

		/// <summary>How big the last branch state written was: what decides whether an undo is worth one.</summary>
		private long _lastStateBytes;

		/// <summary>From this size on, the branch kept for "Undo Branch Load" has no state of its own.</summary>
		private const long UndoKeepsStateBelow = 512L * 1024 * 1024;

		/// <summary>
		/// The machine as it stands, in a file of its own beside the project's cache; null when it
		/// could not be written, and the branch then has its input alone and replays to its frame.
		/// The ENGINE writes it: it used to be cloned into a byte array, which cannot be more than
		/// 2 GiB, and a PS3's state is - creating a branch threw an overflow (issue #84).
		/// </summary>
		/// <param name="title">what the window says while it lasts: a branch made, or the machine kept for an undo</param>
		private string SaveBranchState(string title)
		{
			// An edit the machine has not run leaves a machine the movie does not
			// make: the branch keeps its input alone, and loading it replays to its
			// frame (upstream baf4b474).
			if (Tastudio.EditsWaiting(Tastudio.Emulator.Frame))
			{
				Tastudio.MainForm.AddOnScreenMessage(
					"This branch has no saved state (the movie was edited after the machine ran that frame); loading it will replay to its frame.");
				return null;
			}
			// Nor has a branch made after something changed the machine outside
			// its movie: what is here now is not what the movie makes, and a load
			// plays the branch's movie to its frame (upstream e040f65d,
			// user-decided 2026-12-02).
			if (Movie.States.ChangedAt >= 0)
			{
				Tastudio.MainForm.AddOnScreenMessage(
					"This branch has no saved state (memory or a state was changed outside the movie); loading it will replay to its frame.");
				return null;
			}
			try
			{
				var path = Movie.NewBranchStatePath(out var stateFile);
				// a window only if it lasts: milliseconds on a small machine, half a minute on a PS3
				using (ProgressDialog.Begin(Tastudio, title, showAfterMs: 400))
				{
					Tastudio.Emulator.AsStatable().SaveStateToFile(path);
				}
				_lastStateBytes = new FileInfo(path).Length;
				return stateFile;
			}
			catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
			{
				Tastudio.MainForm.AddOnScreenMessage($"This branch has no saved state ({ex.Message}); loading it will replay to its frame.");
				return null;
			}
		}

		/// <summary>State files no branch names any more - and not the undo's either - are removed: they can be gigabytes each.</summary>
		private void TidyBranchStates()
		{
			var keep = _backupRemovals.Select(static r => r.Branch.StateFile).ToList();
			if (_backupBranch?.StateFile is { } one) keep.Add(one);
			Movie.RemoveUnusedBranchStates(keep.Where(static s => s is not null).ToArray());
		}

		/// <summary>
		/// Writes the state a branch needs after it was reached by replaying,
		/// because the state it had belonged to another build of the core, and
		/// gives the branch that state, so the next load comes from it instead of
		/// replaying again (upstream issue 614). Nothing is written when the state
		/// cannot be made: the branch then keeps replaying, as it did before.
		/// </summary>
		public void SaveStateAfterReplay(TasBranch branch)
		{
			if (branch.StateFile is not null) return;
			// the machine was changed by something the movie does not hold, so
			// what plays now is not the branch's own movie (upstream e040f65d,
			// user-decided 2026-12-02)
			if (Movie.States.ChangedAt >= 0) return;
			var stateFile = SaveBranchState(SavingTitle);
			if (stateFile is null) return;
			branch.StateFile = stateFile;
			Movie.FlagChanges();
			// the branch can now be a place to go back to while the greenzone is off
			Movie.OfferBranchStates();
			TidyBranchStates();
		}

		/// <summary>The window's words while a branch's state is written.</summary>
		public const string SavingTitle = "Saving the branch";

		/// <summary>
		/// The window's words while the machine is kept for Undo Branch Load, before a branch
		/// loads: it said "Saving the branch", which no branch was (issue 360).
		/// </summary>
		public const string KeepingForUndoTitle = "Keeping the machine as it is, for Undo Branch Load";

		private TasBranch CreateBranch(bool withState = true, string title = SavingTitle)
		{
			return new()
			{
				Frame = Tastudio.Emulator.Frame,
				Lagged = Movie[Tastudio.Emulator.Frame].Lagged,
				StateFile = withState ? SaveBranchState(title) : null,
				InputLog = Movie.GetLogEntries().Clone(),
				CoreFrameBuffer = MainForm.MakeScreenshotImage(),
				OSDFrameBuffer = MainForm.CaptureOSD(),
				// with what the window drew over it, for the preview (issue 766); not for the undo backup
				PreviewFrameBuffer = Tastudio.Settings.BranchScreenshotsShowOsd && title == SavingTitle
					? MainForm.CaptureShownPicture(ScreenshotForm.BranchPreviewSideFor(Tastudio.Settings.BranchScreenshotSide))
					: null,
				ChangeLog = Movie.ChangeLog.Clone(),
				TimeStamp = DateTime.Now,
				Markers = Movie.Markers.DeepClone(),
				UserText = Movie.Branches.NewBranchText,
			};
		}

		private bool LoadSelectedBranch()
		{
			if (SelectedBranch == null) return false;
			Branches.Current = BranchView.FirstSelectedRowIndex;
			Tastudio.LoadBranch(SelectedBranch);
			BranchView.Refresh();
			Tastudio.MainForm.AddOnScreenMessage($"Loaded branch {Branches.Current + 1}");
			return true;
		}

		private void BranchesContextMenu_Opening(object sender, CancelEventArgs e)
		{
			RemoveBranchContextMenuItem.Enabled = SelectedBranch != null;

			UpdateBranchContextMenuItem.Enabled =
				LoadBranchContextMenuItem.Enabled =
				EditBranchTextContextMenuItem.Enabled =
				JumpToBranchContextMenuItem.Enabled =
					BranchView.SelectedRows.CountIsExactly(1);
		}

		private void AddBranchToolStripMenuItem_Click(object sender, EventArgs e)
		{
			Branch(() =>
			{
				Tastudio.BranchSavedCallback?.Invoke(Branches.Count - 1);
				Tastudio.MainForm.AddOnScreenMessage($"Added branch {Branches.Current + 1}");
			});
		}

		private void AddBranchWithTexToolStripMenuItem_Click(object sender, EventArgs e)
		{
			Branch(() =>
			{
				EditBranchTextPopUp(Branches.Current);
				Tastudio.BranchSavedCallback?.Invoke(Branches.Count - 1);
				Tastudio.MainForm.AddOnScreenMessage($"Added branch {Branches.Current + 1}");
			});
		}

		/// <summary>
		/// Before another branch is loaded over changes the current branch does not
		/// hold, the person is offered to keep them in it first (owner, 2026-10-24,
		/// issue 360): a branch changes only on Add or Update, and a load replaces
		/// the movie. False when they chose to load nothing.
		/// </summary>
		private bool OfferToUpdateCurrentBranch()
		{
			var current = Branches.Current;
			var target = BranchView.FirstSelectedRowIndex;
			if (!AsksBeforeLoading(current, target, Branches.Count, () => Movie.DiffersFrom(Branches[current]))) return true;
			var answer = Tastudio.ModalMessageBox3(
				$"Branch {current + 1} does not hold the inputs or markers changed since it was loaded or updated.\n\n"
					+ $"Update branch {current + 1} with them before loading branch {target + 1}?\n\n"
					+ "Yes: update it, then load.\n"
					+ "No: load without updating it (Undo Branch Load brings the changes back).\n"
					+ "Cancel: load nothing.",
				"Update the current branch?",
				EMsgBoxIcon.Question);
			if (answer is null) return false;
			// now, because the load follows at once; a machine an edit has left
			// behind keeps no state in it (upstream baf4b474)
			if (answer.Value) UpdateBranchAtNow(current);
			return true;
		}

		/// <summary>
		/// Whether loading branch <paramref name="target"/> first asks about the
		/// current branch: only when there is one, it is another branch (loading the
		/// current one again is how a person goes back to it), and the movie holds
		/// what it does not (<paramref name="differs"/>, asked last: it compares the
		/// whole input log).
		/// </summary>
		public static bool AsksBeforeLoading(int current, int target, int branchCount, Func<bool> differs)
			=> current >= 0 && current < branchCount && current != target && differs();

		private bool PrepareHistoryAndLoadSelectedBranch(bool ask = false)
		{
			if (ask && BranchView.AnyRowsSelected && !OfferToUpdateCurrentBranch()) return false;

			// What "Undo Branch Load" goes back to. For a machine whose state is hundreds of
			// megabytes that is a second state written on EVERY load, to serve an undo that is
			// rarely used; such a backup keeps its input alone and the undo replays to it.
			_backupRemovals.Clear();
			_backupBranch = CreateBranch(withState: _lastStateBytes < UndoKeepsStateBelow, title: KeepingForUndoTitle);

			var currentHashes = Branches.Select(b => b.Uuid.GetHashCode()).ToList();
			do
			{
#pragma warning disable RS0030 // this is to ensure no collisions
				_backupBranch.Uuid = Guid.NewGuid();
#pragma warning restore RS0030
			}
			while (currentHashes.Contains(_backupBranch.Uuid.GetHashCode()));

			UndoBranchToolStripMenuItem.Enabled = UndoBranchButton.Enabled = true;
			UndoBranchToolStripMenuItem.Text = "Undo Branch Load";
			toolTip1.SetToolTip(UndoBranchButton, "Undo Branch Load");
			_branchUndo = BranchUndo.Load;

			if (!BranchView.AnyRowsSelected) return false; // why'd we do all that then

			// the person's own load (the menu, a double click, a hotkey: ask) may keep
			// playing after it (issue 786); a script's or the MCP server's never does
			Tastudio.BranchLoadByPerson = ask;
			var success = LoadSelectedBranch();
			return success;
		}

		private void LoadBranchToolStripMenuItem_Click(object sender, EventArgs e)
			=> PrepareHistoryAndLoadSelectedBranch(ask: true);

		private void UpdateSelectedBranch(Action after = null)
		{
			if (SelectedBranch == null)
			{
				return;
			}

			UpdateBranchAt(BranchView.FirstSelectedRowIndex, after);
		}

		private void UpdateBranchAt(int index, Action after = null)
		{
			// the machine as the movie makes it at this frame, not as an edit the
			// machine has not run left it (upstream baf4b474)
			if (Tastudio.CatchUpBeforeBranch(() =>
				{
					UpdateBranchAtNow(index);
					after?.Invoke();
				}))
			{
				return;
			}
			UpdateBranchAtNow(index);
			after?.Invoke();
		}

		private void UpdateBranchAtNow(int index)
		{
			var updated = Branches[index];
			Branches.Current = index;

			_backupRemovals.Clear();
			_backupBranch = updated.Clone();
			UndoBranchToolStripMenuItem.Enabled = UndoBranchButton.Enabled = true;
			UndoBranchToolStripMenuItem.Text = "Undo Branch Update";
			toolTip1.SetToolTip(UndoBranchButton, "Undo Branch Update");
			_branchUndo = BranchUndo.Update;

			BranchView.ScrollToIndex(Branches.Current);
			var branch = CreateBranch();
			Branches.Replace(updated, branch);
			if (!Tastudio.EditsWaiting(Tastudio.Emulator.Frame))
			{
				Movie.States.Capture(Tastudio.Emulator.Frame);
			}
			Movie.RefreshPins();
			TidyBranchStates();
			Tastudio.BranchSavedCallback?.Invoke(Branches.Current);
		}

		private void UpdateBranchToolStripMenuItem_Click(object sender, EventArgs e)
		{
			UpdateSelectedBranch(() =>
			{
				Tastudio.RefreshDialog();
				Tastudio.MainForm.AddOnScreenMessage($"Saved branch {Branches.Current + 1}");
			});
		}

		private void UpdateWithTextToolStripMenuItem_Click(object sender, EventArgs e)
		{
			UpdateSelectedBranch(() =>
			{
				EditBranchTextPopUp(BranchView.FirstSelectedRowIndex);
				// no need to do anything with branch undo: undoing the replacement will also restore the original text
				Tastudio.RefreshDialog();
				Tastudio.MainForm.AddOnScreenMessage($"Saved branch {Branches.Current + 1}");
			});
		}

		private void EditBranchTextToolStripMenuItem_Click(object sender, EventArgs e)
		{
			if (SelectedBranch == null)
			{
				return;
			}

			var index = BranchView.FirstSelectedRowIndex;
			string oldText = SelectedBranch.UserText;

			if (EditBranchTextPopUp(index))
			{
				_backupRemovals.Clear();
				_backupBranch = SelectedBranch.Clone();
				_backupBranch.UserText = oldText;
				UndoBranchToolStripMenuItem.Enabled = UndoBranchButton.Enabled = true;
				UndoBranchToolStripMenuItem.Text = "Undo Branch Text Edit";
				toolTip1.SetToolTip(UndoBranchButton, "Undo Branch Text Edit");
				_branchUndo = BranchUndo.Text;

				Tastudio.MainForm.AddOnScreenMessage($"Edited branch {index + 1}");
			}
		}

		private void JumpToBranchToolStripMenuItem_Click(object sender, EventArgs e)
		{
			if (BranchView.AnyRowsSelected) Tastudio.GoToFrame(Branches[BranchView.FirstSelectedRowIndex].Frame);
		}

		private void RemoveBranchToolStripMenuItem_Click(object sender, EventArgs e)
		{
			if (!BranchView.AnyRowsSelected)
			{
				return;
			}

			var indices = BranchView.SelectedRows.ToList();
			var branches = Branches.ToList();
			_backupBranch = null;
			_backupRemovals.Clear();
			foreach (var index in indices)
			{
				// each picked branch, and where it was, so one Undo puts them all back
				_backupRemovals.Add((index, branches[index].Clone()));
				Branches.Remove(branches[index]);
				Tastudio.BranchRemovedCallback?.Invoke(index);
				Tastudio.MainForm.AddOnScreenMessage($"Removed branch {index + 1}");

				if (index == Branches.Current)
				{
					Branches.Current = -1;
				}
				else if (index < Branches.Current)
				{
					Branches.Current--;
				}
			}

			UndoBranchToolStripMenuItem.Enabled = UndoBranchButton.Enabled = true;
			UndoBranchToolStripMenuItem.Text = "Undo Branch Removal";
			toolTip1.SetToolTip(UndoBranchButton, "Undo Branch Removal");
			_branchUndo = BranchUndo.Remove;

			BranchView.RowCount = Branches.Count;
			Tastudio.RefreshDialog(refreshBranches: false);
		}

		private void UndoBranchToolStripMenuItem_Click(object sender, EventArgs e)
		{
			if (_branchUndo == BranchUndo.Load)
			{
				Tastudio.BranchLoadByPerson = true;
				Tastudio.LoadBranch(_backupBranch);
				Tastudio.MainForm.AddOnScreenMessage("Branch Load canceled");
			}
			else if (_branchUndo == BranchUndo.Update)
			{
				var branch = Branches.SingleOrDefault(b => b.Uuid == _backupBranch.Uuid);
				if (branch != null)
				{
					Branches.Replace(branch, _backupBranch);
					Tastudio.BranchSavedCallback?.Invoke(Branches.IndexOf(_backupBranch));
					Tastudio.MainForm.AddOnScreenMessage("Branch Update canceled");
				}
			}
			else if (_branchUndo == BranchUndo.Text)
			{
				var branch = Branches.SingleOrDefault(b => b.Uuid == _backupBranch.Uuid);
				if (branch != null)
				{
					branch.UserText = _backupBranch.UserText;
				}

				Tastudio.MainForm.AddOnScreenMessage("Branch Text Edit canceled");
			}
			else if (_branchUndo == BranchUndo.Remove)
			{
				// the places were taken before the removals, so putting them back in
				// the order they came out restores the list as it was (upstream 692)
				foreach (var (index, branch) in _backupRemovals.OrderBy(static r => r.Index))
				{
					var at = System.Math.Min(index, Branches.Count);
					Branches.Insert(at, branch);
					Tastudio.BranchSavedCallback?.Invoke(at);
				}
				if (_backupRemovals.Count is not 0)
				{
					Movie.FlagChanges();
					Movie.OfferBranchStates();
				}
				BranchView.RowCount = Branches.Count;
				Tastudio.MainForm.AddOnScreenMessage("Branch Removal canceled");
			}

			UndoBranchToolStripMenuItem.Enabled = UndoBranchButton.Enabled = false;
			BranchView.Refresh();
			Tastudio.RefreshDialog();
		}

		/// <summary>
		/// A branch taken from outside the window - a hotkey, a script or an agent -
		/// which is answered with the branch as soon as it exists. The machine is
		/// not replayed first, so a branch made while an edit waits keeps its input
		/// alone and a load replays to its frame (upstream baf4b474).
		/// </summary>
		public void AddBranchExternal()
		{
			AddBranchNow();
			Tastudio.BranchSavedCallback?.Invoke(Branches.Count - 1);
			Tastudio.MainForm.AddOnScreenMessage($"Added branch {Branches.Current + 1}");
		}

		/// <param name="ask">a person's own load (a hotkey): offered to update the current branch first; a script's or an agent's is not asked</param>
		public bool LoadBranchExternal(int slot = -1, bool ask = false)
		{
			if (slot != -1)
			{
				if (Branches[slot] != null)
				{
					BranchView.DeselectAll();
					Select(slot, true);
				}
				else
				{
					NonExistentBranchMessage(slot);
					return false;
				}
			}

			return PrepareHistoryAndLoadSelectedBranch(ask);
		}

		public void UpdateBranchExternal(int slot = -1)
		{
			if (slot != -1)
			{
				if (Branches[slot] != null)
				{
					BranchView.DeselectAll();
					Select(slot, true);
				}
				else
				{
					//NonExistentBranchMessage(slot); // some people can't get used to creating branches explicitly with unusual hotkeys
					AddBranchExternal(); // so just make a new branch, even though the index may be wrong
					return;
				}
			}

			UpdateBranchToolStripMenuItem_Click(null, EventArgs.Empty);
		}

		public void RemoveBranchExternal()
			=> RemoveBranchToolStripMenuItem_Click(null, EventArgs.Empty);

		public void SelectBranchExternal(int slot)
		{
			if (Branches[slot] != null)
			{
				Select(slot, true);
				BranchView.Refresh();
			}
			else
			{
				NonExistentBranchMessage(slot);
			}
		}

		public void SelectBranchExternal(bool next)
		{
			if (SelectedBranch == null)
			{
				if (Branches.Current != -1)
				{
					Select(Branches.Current, true);
					BranchView.Refresh();
				}
				return;
			}

			var sel = BranchView.FirstSelectedRowIndex;
			if (next)
			{
				if (Branches[sel + 1] != null)
				{
					Select(sel, false);
					Select(sel + 1, true);
				}
			}
			else // previous
			{
				if (Branches[sel - 1] != null)
				{
					Select(sel, false);
					Select(sel - 1, true);
				}
			}

			BranchView.Refresh();
		}

		private void UpdateButtons()
		{
			UpdateBranchButton.Enabled =
				LoadBranchButton.Enabled =
				JumpToBranchButton.Enabled =
					BranchView.SelectedRows.CountIsExactly(1);
			DeleteBranchButton.Enabled = BranchView.AnyRowsSelected;
		}

		private void Select(int index, bool value)
		{
			BranchView.SelectRow(index, value);
			UpdateButtons();
		}

		public void NonExistentBranchMessage(int slot)
		{
			Tastudio.MainForm.AddOnScreenMessage($"Branch {slot + 1} does not exist");
			Tastudio.MainForm.AddOnScreenMessage($"Use {Tastudio.Config!.HotkeyBindings["Add Branch"]} to add branches");
		}

		public void UpdateValues()
		{
			BranchView.RowCount = Branches.Count;
		}

		public void Restart()
		{
			BranchView.RowCount = Branches.Count;

			if (BranchView.RowCount == 0)
			{
				SetupColumns();
			}

			BranchView.Refresh();
		}

		public void UpdateTextColumnWidth()
		{
			if (Branches.Count is not 0)
			{
				var longestBranchText = Branches
					.OrderBy(b => b.UserText?.Length ?? 0)
					.Last()
					.UserText;

				BranchView.ExpandColumnToFitText(UserTextColumnName, longestBranchText);
			}
		}

		public bool EditBranchTextPopUp(int index)
		{
			var branch = Branches[index];
			if (branch == null)
			{
				return false;
			}

			var i = new InputPrompt
			{
				Text = $"Text for branch {index + 1}",
				TextInputType = InputPrompt.InputType.Text,
				Message = "Enter a message",
				InitialValue = branch.UserText,
			};

			i.FollowMousePointer();
			if (i.ShowDialogOnScreen().IsOk())
			{
				branch.UserText = i.PromptText;
				UpdateTextColumnWidth();
				UpdateValues();
				return true;
			}

			return false;
		}

		private void BranchView_MouseDown(object sender, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				if (BranchView.CurrentCell is { RowIndex: not null, Column.Name: BranchNumberColumnName } currentCell && currentCell.RowIndex < Branches.Count)
				{
					BranchView.DragCurrentCell();
				}
			}
		}

		private void BranchView_MouseUp(object sender, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				BranchView.ReleaseCurrentCell();
			}
		}

		private void BranchView_MouseDoubleClick(object sender, MouseEventArgs e)
		{
			if (Tastudio.Settings.LoadBranchOnDoubleClick)
			{
				PrepareHistoryAndLoadSelectedBranch(ask: true);
			}
		}

		private void BranchView_MouseMove(object sender, MouseEventArgs e)
		{
			if (BranchView.CurrentCell?.RowIndex == null || BranchView.CurrentCell.Column == null)
			{
				_screenshot.FadeOut();
			}
		}

		private void BranchView_MouseLeave(object sender, EventArgs e)
		{
			_screenshot.FadeOut();
		}

		private void BranchView_CellDropped(object sender, InputRoll.CellEventArgs e)
		{
			if (e.NewCell.IsDataCell() && e.OldCell.RowIndex < Branches.Count)
			{
				// no current branch is -1 (the current one was deleted), and an index past the end is none either
				var guid = Branches.Current < 0 || Branches.Current >= Branches.Count
					? Guid.Empty
					: Branches[Branches.Current].Uuid;

				Branches.Swap(e.OldCell.RowIndex.Value, e.NewCell.RowIndex.Value);
				int newIndex = Branches.IndexOfHash(guid);
				Branches.Current = newIndex;
				BranchView.DeselectAll();
				if (newIndex >= 0) Select(newIndex, true);
			}

			Refresh();
		}

		private void BranchView_PointedCellChanged(object sender, InputRoll.CellEventArgs e)
		{
			if (e.NewCell?.RowIndex != null && e.NewCell.Column != null && e.NewCell.RowIndex < Branches.Count)
			{
				// A branch's screenshot lives in the project's cache, never in the project file, so a branch
				// opened without that cache - another machine, a cleared cache, one set aside because another
				// build of the core made it - has none to show. Hovering it threw (issue #79).
				if (BranchView.CurrentCell is { RowIndex: int targetRow, Column.Name: BranchNumberColumnName }
					&& targetRow < Branches.Count
					&& Branches[targetRow] is { } branch
					&& (branch.PreviewFrameBuffer ?? branch.OSDFrameBuffer) is { } bb)
				{
					var shown = ScreenshotForm.FitWithin(bb.Width, bb.Height,
						ScreenshotForm.BranchPreviewSideFor(Tastudio.Settings.BranchScreenshotSide));
					var width = shown.Width;
					Point location = PointToScreen(Location);
					var bottom = location.Y + shown.Height;
					location.Offset(-width, 0);

					if (location.X < 0)
					{
						// show on the right of branch control
						location.Offset(width + Width, 0);
					}

					location.Y = Math.Max(0, location.Y);
					var screen = DrawingExtensions.BoundsOfDisplayContaining(location)
						?? default; //TODO is zeroed the correct fallback value? --yoshi
					var h = screen.Bottom - bottom;

					if (h < 0)
					{
						// move up to become fully visible
						location.Y += h;
					}

					_screenshot.UpdateValues(bb, location, width: width, height: shown.Height);
					_screenshot.FadeIn();
				}
				else
				{
					_screenshot.FadeOut();
				}
			}
			else
			{
				_screenshot.FadeOut();
			}
		}

		private void BranchView_SelectedIndexChanged(object sender, EventArgs e)
		{
			UpdateButtons();
		}
	}
}
