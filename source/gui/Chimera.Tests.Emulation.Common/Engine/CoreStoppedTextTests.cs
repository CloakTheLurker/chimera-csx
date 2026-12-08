#nullable enable

using Chimera.Emulation.Common.Engine;

namespace Chimera.Tests.Emulation.Common
{
	/// <summary>
	/// Why a core stopped, as The core stopped window shows it (upstream 143b6de5, issue 745):
	/// the reason's first letter a capital, each of the core's last lines on its own with an
	/// empty line between them, and the terminal escape codes a core prints left out.
	/// </summary>
	[TestClass]
	public class CoreStoppedTextTests
	{
		[TestMethod]
		public void TheReasonStartsWithACapital()
		{
			Assert.AreEqual("The core aborted (status 6)", CoreStoppedText.Reason("the core aborted (status 6)"));
			Assert.AreEqual("Already a capital", CoreStoppedText.Reason("Already a capital"));
			// a reason already given as one of the reasons is left alone
			Assert.AreEqual("", CoreStoppedText.Reason(""));
		}

		/// <summary>Every language Chimera has: the Latin, Greek and Cyrillic letters a reason starts with.</summary>
		[TestMethod]
		public void TheFirstLetterIsRaisedInEveryAlphabetTheReasonsUse()
		{
			Assert.AreEqual("\u00c9chec", CoreStoppedText.Reason("\u00e9chec"));                 // e acute
			Assert.AreEqual("\u00c9chec", CoreStoppedText.Reason("\u00c9chec"));                 // already
			Assert.AreEqual("\u010cone", CoreStoppedText.Reason("\u010done"));                   // c caron
			Assert.AreEqual("\u0158e\u0161en\u00ed", CoreStoppedText.Reason("\u0159e\u0161en\u00ed")); // r caron
			Assert.AreEqual("\u0391\u03c0\u03cc\u03bb\u03b5\u03b9\u03b1", CoreStoppedText.Reason("\u03b1\u03c0\u03cc\u03bb\u03b5\u03b9\u03b1")); // alpha
			Assert.AreEqual("\u041e\u0448\u0438\u0431\u043a\u0430", CoreStoppedText.Reason("\u043e\u0448\u0438\u0431\u043a\u0430"));        // o
		}

		/// <summary>
		/// The sandbox joins the core's last lines with " | ", and colours come through as the
		/// escape codes a terminal reads: a core that printed them showed a square and "[m".
		/// </summary>
		[TestMethod]
		public void TheCoresLastLinesAreOneToALineAndEscapeCodesAreLeftOut()
		{
			var said = "the core aborted. It said: \u001b[0;37mstarting\u001b[m | \u001b[31mthe bad thing\u001b[m | done";
			Assert.AreEqual("The core aborted. It said:\nstarting\n\nthe bad thing\n\ndone", CoreStoppedText.Reason(said));

			// a tab and a new line are text; the other control characters are not
			Assert.AreEqual("a\tb\nc", CoreStoppedText.Printable("a\tb\nc\u0007\u0000"));
			// a command to the terminal (its title) is not text either
			Assert.AreEqual("xy", CoreStoppedText.Printable("x\u001b]0;title\u0007y"));
			// an escape that is not a colour still ends where the terminal says it does
			Assert.AreEqual("ok", CoreStoppedText.Printable("\u001b(Bok"));
		}

		/// <summary>The exception keeps both what the window shows and exactly what the sandbox said.</summary>
		[TestMethod]
		public void TheExceptionKeepsTheRawReasonBesideTheShownOne()
		{
			var raw = "the core aborted. It said: \u001b[0;37mone\u001b[m | two";
			var stopped = new CoreStoppedException(raw);
			Assert.AreEqual("The core aborted. It said:\none\n\ntwo", stopped.Reason);
			Assert.AreEqual(raw, stopped.RawReason);
			StringAssert.Contains(stopped.Message, "one");
		}
	}
}
