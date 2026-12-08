using Chimera.Client.Common;

namespace Chimera.Tests.Client.Common.Movie
{
	/// <summary>
	/// Issue 733: a new branch takes a number no branch of the project has had,
	/// so two branches never share a name - after a removal too, and when the
	/// only record of the numbers is the names a project from before the count
	/// carries.
	/// </summary>
	[TestClass]
	public class TasBranchNumberTests
	{
		private static string Next(TasMovie movie) => movie.Branches.TextForNewBranch(movie.Branches.NewBranchText);

		[TestMethod]
		public void BranchesWithNoNameTakeOneNumberEach()
		{
			var movie = TasMovieTests.MakeMovie(10);

			Assert.AreEqual("Branch 1", Next(movie));
			Assert.AreEqual("Branch 2", Next(movie));
		}

		[TestMethod]
		public void ARemovedBranchesNumberIsNotGivenAgain()
		{
			var movie = TasMovieTests.MakeMovie(10);
			var first = new TasBranch { UserText = Next(movie) };
			movie.Branches.Add(first);
			Assert.AreEqual("Branch 2", Next(movie), "the second branch");

			movie.Branches.Remove(first);

			Assert.AreEqual("Branch 3", Next(movie), "the count outlives the branch it counted");
		}

		[TestMethod]
		public void ABranchWithANameStillTakesItsNumber()
		{
			var movie = TasMovieTests.MakeMovie(10);

			Assert.AreEqual("my branch", movie.Branches.TextForNewBranch("my branch"));
			Assert.AreEqual("Branch 2", Next(movie), "the number the named branch took is spent");
		}

		[TestMethod]
		public void AProjectFromBeforeTheCountGoesByItsNames()
		{
			var movie = TasMovieTests.MakeMovie(10);
			// a project written before LastBranchNumber existed: the names are all it has
			movie.Branches.Add(new TasBranch { UserText = "Branch 12" });
			movie.Branches.Add(new TasBranch { UserText = "somewhere else" });

			Assert.AreEqual(13, movie.Branches.NextBranchNumber());
			Assert.AreEqual("Branch 13", Next(movie));
		}

		[TestMethod]
		public void TheCountTheProjectKeptIsUsedFromWhereItStopped()
		{
			var movie = TasMovieTests.MakeMovie(10);
			movie.Branches.LastBranchNumber = 40;
			movie.Branches.Add(new TasBranch { UserText = "Branch 3" });

			Assert.AreEqual(41, movie.Branches.NextBranchNumber(), "the kept number wins over an older name");
		}

		[TestMethod]
		public void AddingABranchTheWayAProjectLoadsOneKeepsItsName()
		{
			var movie = TasMovieTests.MakeMovie(10);
			var loaded = new TasBranch { UserText = "Branch 9" };

			movie.Branches.Add(loaded);

			Assert.AreEqual("Branch 9", loaded.UserText, "a project's branches are added as they were written");
			Assert.AreEqual(10, movie.Branches.NextBranchNumber());
		}
	}
}
