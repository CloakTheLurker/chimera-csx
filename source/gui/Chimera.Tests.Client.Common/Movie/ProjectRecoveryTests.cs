using System.IO;
using System.Linq;

using Chimera.Client.Common;
using Chimera.Emulation.Common.Engine;

namespace Chimera.Tests.Client.Common.Movie
{
	/// <summary>
	/// The work in progress, after a crash nothing could catch (docs/project.md, "Recovery"): the
	/// engine's input journal and the project snapshot a session leaves behind are rebuilt into a
	/// separate project file, and a session that is still running is never mistaken for a crash.
	/// </summary>
	[TestClass]
	public class ProjectRecoveryTests
	{
		private string _dir = "";

		[TestInitialize]
		public void Setup()
		{
			// Everything under a folder of its own, and no CHIMERA_DATA_HOME: that is process-wide, and
			// test classes run side by side - setting it here moved another class's cache mid-test.
			_dir = Path.Combine(Path.GetTempPath(), "chimera-recovery-" + Path.GetRandomFileName());
			Directory.CreateDirectory(_dir);
		}

		[TestCleanup]
		public void Teardown()
		{
			try { Directory.Delete(_dir, recursive: true); } catch { }
		}

		private const string SavedLog = "[Input]\nLogKey:#P1 A|P1 B|\n|..|\n|A.|\n[/Input]\n";

		/// <summary>A project as it was last saved: two frames of input and a title.</summary>
		private string SaveProject(string title, string log = SavedLog)
		{
			var path = Path.Combine(_dir, "run.chimeraProject");
			using var project = EngineProject.New();
			project.Title = title;
			project.LogText = log;
			project.Save(path);
			return path;
		}

		/// <summary>The recovery folder a session would keep for the project (the per-user cache's, in real use).</summary>
		private string RecoveryDirOf(string projectPath)
		{
			var dir = Path.Combine(_dir, "recovery");
			Directory.CreateDirectory(dir);
			return dir;
		}

		/// <summary>A process id no running process has, and a start time no process had.</summary>
		private static void CrashedSession(string dir, string projectPath)
			=> ProjectRecovery.WriteSession(dir, new ProjectRecovery.SessionRecord
			{
				ProcessId = int.MaxValue,
				ProcessStartedUtcTicks = 1,
				ProjectPath = projectPath,
			});

		/// <summary>The session's inputs, journaled as they were entered - and the process gone without a close.</summary>
		private static void JournalWorkThenDie(string dir, Action<EngineMovieLog> work)
		{
			var log = new EngineMovieLog();
			Assert.IsTrue(log.Parse(SavedLog, out _));
			Assert.IsTrue(log.JournalTo(Path.Combine(dir, "inputs.journal")));
			work(log);
			log.Dispose();   // freed, never closed: what a crash leaves
		}

		private static string LogOf(string projectPath)
		{
			using var project = EngineProject.Open(projectPath);
			return project.LogText;
		}

		[TestMethod]
		public void EveryInputEnteredBeforeTheCrashIsRecovered()
		{
			var projectPath = SaveProject("before the crash");
			var dir = RecoveryDirOf(projectPath);
			File.Copy(projectPath, Path.Combine(dir, "snapshot.chimeraProject"));
			CrashedSession(dir, projectPath);
			JournalWorkThenDie(dir, static log =>
			{
				log.Add("|.B|");
				log.Add("|AB|");
				log.Set(0, "|A.|");
				log.Insert(1, "|..|");
			});

			var leftover = ProjectRecovery.FindUnfinishedIn(RecoveryDirOf(projectPath));
			Assert.IsNotNull(leftover, "a session whose process is gone left work behind");
			Assert.AreEqual(projectPath, leftover.ProjectPath);

			var backups = Path.Combine(_dir, "Backups");
			var copy = ProjectRecovery.BuildRecoveredCopy(leftover, projectPath, backups);
			StringAssert.StartsWith(copy, backups);
			StringAssert.Contains(Path.GetFileName(copy), "run.recovered ");
			Assert.AreEqual("[Input]\nLogKey:#P1 A|P1 B|\n|A.|\n|..|\n|A.|\n|.B|\n|AB|\n[/Input]\n", LogOf(copy));
			Assert.AreEqual(SavedLog, LogOf(projectPath), "the project itself is never overwritten");

			ProjectRecovery.Discard(leftover);
			Assert.IsNull(ProjectRecovery.FindUnfinishedIn(dir), "once kept elsewhere, it is not offered again");
		}

		[TestMethod]
		public void AProjectRunningRightNowIsNotACrash()
		{
			var projectPath = SaveProject("open elsewhere");
			var dir = RecoveryDirOf(projectPath);
			File.Copy(projectPath, Path.Combine(dir, "snapshot.chimeraProject"));
			using (var me = System.Diagnostics.Process.GetCurrentProcess())
			{
				ProjectRecovery.WriteSession(dir, new ProjectRecovery.SessionRecord
				{
					ProcessId = me.Id,
					ProcessStartedUtcTicks = me.StartTime.ToUniversalTime().Ticks,
					ProjectPath = projectPath,
				});
			}
			JournalWorkThenDie(dir, static log => log.Add("|AB|"));
			Assert.IsNull(ProjectRecovery.FindUnfinishedIn(RecoveryDirOf(projectPath)));
			Assert.IsTrue(Directory.Exists(dir), "and its files are left alone");
		}

		[TestMethod]
		public void AProjectSavedAfterTheSnapshotIsTheBase()
		{
			// markers, branches and settings come from the newer of the two; inputs from the journal
			var projectPath = SaveProject("old title");
			var dir = RecoveryDirOf(projectPath);
			var snapshot = Path.Combine(dir, "snapshot.chimeraProject");
			File.Copy(projectPath, snapshot);
			File.SetLastWriteTimeUtc(snapshot, DateTime.UtcNow.AddMinutes(-10));
			using (var project = EngineProject.Open(projectPath))
			{
				project.Title = "saved since";
				project.Save(projectPath);
			}
			CrashedSession(dir, projectPath);
			JournalWorkThenDie(dir, static log => log.Add("|.B|"));

			var copy = ProjectRecovery.BuildRecoveredCopy(ProjectRecovery.FindUnfinishedIn(RecoveryDirOf(projectPath))!, projectPath, Path.Combine(_dir, "Backups"));
			using var recovered = EngineProject.Open(copy);
			Assert.AreEqual("saved since", recovered.Title);
			StringAssert.Contains(recovered.LogText, "|.B|");
		}

		[TestMethod]
		public void WithoutAJournalTheSnapshotIsTheWork()
		{
			var projectPath = SaveProject("saved");
			var dir = RecoveryDirOf(projectPath);
			var snapshot = Path.Combine(dir, "snapshot.chimeraProject");
			using (var project = EngineProject.Open(projectPath))
			{
				project.Title = "unsaved title";
				project.LogText = "[Input]\nLogKey:#P1 A|P1 B|\n|AB|\n[/Input]\n";
				project.Save(snapshot);
			}
			File.SetLastWriteTimeUtc(projectPath, DateTime.UtcNow.AddMinutes(-10));
			CrashedSession(dir, projectPath);

			var copy = ProjectRecovery.BuildRecoveredCopy(ProjectRecovery.FindUnfinishedIn(RecoveryDirOf(projectPath))!, projectPath, Path.Combine(_dir, "Backups"));
			using var recovered = EngineProject.Open(copy);
			Assert.AreEqual("unsaved title", recovered.Title);
			StringAssert.Contains(recovered.LogText, "|AB|");
		}

		[TestMethod]
		public void MarkersAndBranchesComeBackFromTheJournal()
		{
			// the project as last saved has none; everything below is work the journal alone holds
			var projectPath = SaveProject("markers and branches");
			var dir = RecoveryDirOf(projectPath);
			CrashedSession(dir, projectPath);
			var log = new EngineMovieLog();
			Assert.IsTrue(log.Parse(SavedLog, out _));
			Assert.IsTrue(log.JournalTo(Path.Combine(dir, "work.journal"), "M []\nO []\n"));
			log.JournalNote("""M [[1,false,"the jump"],[5,true,"caf\u00e9"]]""");
			log.JournalNote("""B {"id":"a","text":"route A","frame":1,"time":"2026-09-13T20:00:00.0000000Z","log":"|..|\n|A.|\n","markers":[[0,true,"start"]]}""");
			log.JournalNote("""B {"id":"b","text":"route B","frame":2,"time":"2026-09-13T20:01:00.0000000Z","log":"|.B|\n","markers":[]}""");
			log.JournalNote("""O ["b","a"]""");
			// and an edit afterwards, which is the one that counts
			log.JournalNote("""B {"id":"a","text":"route A, renamed","frame":1,"time":"2026-09-13T20:00:00.0000000Z","log":"|..|\n|A.|\n","markers":[[0,true,"start"]]}""");
			log.Dispose();

			var copy = ProjectRecovery.BuildRecoveredCopy(ProjectRecovery.FindUnfinishedIn(dir)!, projectPath, Path.Combine(_dir, "Backups"));
			using var recovered = EngineProject.Open(copy);
			Assert.AreEqual(2, recovered.MarkerCount);
			Assert.AreEqual(1, recovered.MarkerFrame(0));
			Assert.AreEqual(5, recovered.MarkerFrame(1));
			Assert.AreEqual(2, recovered.BranchCount, "the order record says which branches exist");
			Assert.AreEqual("route B", recovered.BranchName(0), "and in which order");
			Assert.AreEqual("route A, renamed", recovered.BranchName(1), "the last record of a branch is the branch");
			Assert.AreEqual("|..|\n|A.|\n", recovered.BranchLogText(1));
			Assert.AreEqual(1, recovered.BranchMarkerCount(1));
			StringAssert.Contains(recovered.LogText, "|..|", "and the inputs came back with them");
		}

		/// <summary>
		/// The copy's rest - details.chimeraProject, no movie and no branches - is what the last
		/// copy wrote, and the journal completes it (upstream 0effb5f3, issue 746).
		/// </summary>
		[TestMethod]
		public void TheRestOfTheProjectIsTheBaseTheJournalCompletes()
		{
			var projectPath = SaveProject("as last saved");
			File.SetLastWriteTimeUtc(projectPath, DateTime.UtcNow.AddMinutes(-30));
			var dir = RecoveryDirOf(projectPath);
			using (var project = EngineProject.Open(projectPath))
			{
				project.Title = "the whole copy";
				project.Save(Path.Combine(dir, "snapshot.chimeraProject"));
			}
			File.SetLastWriteTimeUtc(Path.Combine(dir, "snapshot.chimeraProject"), DateTime.UtcNow.AddMinutes(-10));
			using (var rest = EngineProject.New())
			{
				rest.Title = "the rest, written later";
				rest.Save(Path.Combine(dir, "details.chimeraProject"));
			}
			CrashedSession(dir, projectPath);
			JournalWorkThenDie(dir, static log => log.Add("|.B|"));

			var copy = ProjectRecovery.BuildRecoveredCopy(ProjectRecovery.FindUnfinishedIn(dir)!, projectPath, Path.Combine(_dir, "Backups"));
			using var recovered = EngineProject.Open(copy);
			Assert.AreEqual("the rest, written later", recovered.Title, "the settings and headers are the rest's");
			Assert.AreEqual("[Input]\nLogKey:#P1 A|P1 B|\n|..|\n|A.|\n|.B|\n[/Input]\n", recovered.LogText,
				"and the movie is the journal's, which holds what the rest cannot");
		}

		/// <summary>A journal that does not read leaves the whole snapshot: the movie, markers and branches and all (issue 746).</summary>
		[TestMethod]
		public void AJournalThatDoesNotReadLeavesTheWholeCopy()
		{
			var projectPath = SaveProject("as last saved");
			File.SetLastWriteTimeUtc(projectPath, DateTime.UtcNow.AddMinutes(-30));
			var dir = RecoveryDirOf(projectPath);
			using (var project = EngineProject.Open(projectPath))
			{
				project.Title = "the whole copy";
				project.LogText = "[Input]\nLogKey:#P1 A|P1 B|\n|AB|\n[/Input]\n";
				project.Save(Path.Combine(dir, "snapshot.chimeraProject"));
			}
			File.SetLastWriteTimeUtc(Path.Combine(dir, "snapshot.chimeraProject"), DateTime.UtcNow.AddMinutes(-10));
			using (var rest = EngineProject.New())
			{
				rest.Title = "the rest, whose movie would be the journal's";
				rest.Save(Path.Combine(dir, "details.chimeraProject"));
			}
			File.WriteAllText(Path.Combine(dir, "work.journal"), "this is not a journal\n");
			CrashedSession(dir, projectPath);

			var copy = ProjectRecovery.BuildRecoveredCopy(ProjectRecovery.FindUnfinishedIn(dir)!, projectPath, Path.Combine(_dir, "Backups"));
			using var recovered = EngineProject.Open(copy);
			Assert.AreEqual("the whole copy", recovered.Title, "without a journal, the rest alone would hold no movie to rebuild on");
			Assert.AreEqual("[Input]\nLogKey:#P1 A|P1 B|\n|AB|\n[/Input]\n", recovered.LogText);
		}

		/// <summary>
		/// The rest of the project on its own is not work: it holds no movie, and only the journal
		/// that complete it does. A folder with nothing else offers nothing, and is kept where
		/// it is rather than taken away (upstream a015284d).
		/// </summary>
		[TestMethod]
		public void TheRestOfTheProjectOnItsOwnIsNotWork()
		{
			var projectPath = SaveProject("as last saved");
			var dir = RecoveryDirOf(projectPath);
			using (var rest = EngineProject.New())
			{
				rest.Title = "rest alone";
				rest.Save(Path.Combine(dir, "details.chimeraProject"));
			}
			CrashedSession(dir, projectPath);

			Assert.IsNull(ProjectRecovery.FindUnfinishedIn(dir), "no movie and no journal: nothing to recover");
			Assert.IsTrue(Directory.Exists(dir), "and the folder is kept, not taken away");
		}

		/// <summary>
		/// Every ended window's folder is offered, a running window's is left alone,
		/// this window's own is skipped, and a name that is not a window's (or whose
		/// start could not be read) is not Chimera's to read (upstream f6cd0d82).
		/// </summary>
		[TestMethod]
		public void EveryEndedWindowsWorkIsFoundAndARunningWindowsIsLeftAlone()
		{
			var projectPath = SaveProject("two windows");
			var root = Path.Combine(_dir, "Recovery", "someproject");
			Directory.CreateDirectory(root);

			string EndedWindow(string pid, string journalEntry)
			{
				var dir = Path.Combine(root, pid + "-1000");
				Directory.CreateDirectory(dir);
				File.Copy(projectPath, Path.Combine(dir, "snapshot.chimeraProject"));
				ProjectRecovery.WriteSession(dir, new ProjectRecovery.SessionRecord
				{
					ProcessId = int.Parse(pid), ProcessStartedUtcTicks = 1000, ProjectPath = projectPath,
				});
				var log = new EngineMovieLog();
				Assert.IsTrue(log.Parse(SavedLog, out _));
				Assert.IsTrue(log.JournalTo(Path.Combine(dir, "inputs.journal")));
				log.Add(journalEntry);
				log.Dispose();
				return dir;
			}

			var first = EndedWindow("2147483647", "|A.|");
			var second = EndedWindow("2147483646", "|.A|");
			var running = Path.Combine(root, $"{System.Diagnostics.Process.GetCurrentProcess().Id}-{System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime().Ticks}");
			Directory.CreateDirectory(running);
			File.Copy(projectPath, Path.Combine(running, "snapshot.chimeraProject"));
			var own = Path.Combine(root, "12345-1000");
			Directory.CreateDirectory(own);
			File.Copy(projectPath, Path.Combine(own, "snapshot.chimeraProject"));
			var unreadable = Path.Combine(root, "999--1");
			Directory.CreateDirectory(unreadable);
			File.Copy(projectPath, Path.Combine(unreadable, "snapshot.chimeraProject"));

			var found = ProjectRecovery.FindUnfinishedWindowsIn(root, "12345-1000");
			Assert.AreEqual(2, found.Count, "both ended windows' work, and neither the running one's nor this window's own");
			Assert.IsTrue(found.Any(l => l.Directory == first) && found.Any(l => l.Directory == second));
			Assert.IsTrue(Directory.Exists(running), "a running window's folder is left alone");
		}

		/// <summary>
		/// A project file saved since the crash may already hold the crashed work:
		/// rebuilt and compared, it matches, and there is nothing to offer
		/// (upstream 8954570a). Different work does not match.
		/// </summary>
		[TestMethod]
		public void WorkAlreadyInTheProjectFileMatchesAndIsNotOfferedAgain()
		{
			var projectPath = SaveProject("saved since");
			var dir = RecoveryDirOf(projectPath);
			File.Copy(projectPath, Path.Combine(dir, "snapshot.chimeraProject"));
			CrashedSession(dir, projectPath);
			JournalWorkThenDie(dir, static log => log.Add("|.B|"));

			var withWork = Path.Combine(_dir, "withwork.chimeraProject");
			using (var project = EngineProject.Open(projectPath))
			{
				project.LogText = "[Input]\nLogKey:#P1 A|P1 B|\n|..|\n|A.|\n|.B|\n[/Input]\n";
				project.Save(withWork);
			}
			File.SetLastWriteTimeUtc(withWork, DateTime.UtcNow.AddMinutes(5));

			var leftover = ProjectRecovery.FindUnfinishedIn(dir);
			Assert.IsNotNull(leftover);
			Assert.IsTrue(ProjectRecovery.RebuiltWorkMatchesProject(leftover, withWork),
				"the work the journal rebuilds is already in the saved project");
			Assert.IsFalse(ProjectRecovery.RebuiltWorkMatchesProject(leftover, projectPath),
				"the project as last saved, without the journal's frame, does not hold it");
		}

		[TestMethod]
		public void AFolderWithNothingInItOffersNothing()
		{
			var projectPath = SaveProject("nothing to recover");
			var dir = RecoveryDirOf(projectPath);
			CrashedSession(dir, projectPath);
			Assert.IsNull(ProjectRecovery.FindUnfinishedIn(dir));
			Assert.IsTrue(Directory.Exists(dir), "and the empty folder is kept, not taken away");
		}
	}
}
