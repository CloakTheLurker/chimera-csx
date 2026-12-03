using Chimera.Client.Common;

namespace Chimera.Tests.Client.Common.Movie
{
	/// <summary>
	/// A branch's stored state may stand in for its frame only when the branch's movie and the
	/// project's agree, by the input they give the machine, at least up to that frame. The engine
	/// answers where they part (ce_session_input_divergent_point): -1 for the same movie, which the
	/// C# side reads as null, else the first row that differs.
	/// </summary>
	[TestClass]
	public class TasMovieBranchStateTests
	{
		[TestMethod]
		public void AStateFitsOnlyWhenTheInputsAgreeUpToItsFrame()
		{
			Assert.IsTrue(TasMovie.BranchStateFits(null, 10), "the same movie everywhere");
			Assert.IsTrue(TasMovie.BranchStateFits(10, 10), "they part on the branch's own frame");
			Assert.IsTrue(TasMovie.BranchStateFits(11, 10), "they part after it");
			Assert.IsFalse(TasMovie.BranchStateFits(9, 10), "they part before it");
			Assert.IsFalse(TasMovie.BranchStateFits(0, 10), "they part at the start");
		}
	}
}
