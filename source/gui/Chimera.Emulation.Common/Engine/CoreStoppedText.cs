#nullable enable

using System.Text;

namespace Chimera.Emulation.Common.Engine
{
	/// <summary>
	/// Why a core stopped, as The core stopped window shows it (upstream 143b6de5, issue 745).
	/// The sandbox joins the reason and the core's own last words in one run ("... It said:
	/// line | line"), with the terminal escape codes the core printed. Here the reason starts
	/// with a capital, each of the core's last lines is on its own with an empty line between
	/// them, and escape codes and control characters other than a new line and a tab are left
	/// out. <see cref="CoreStoppedException.RawReason"/> keeps exactly what the sandbox said.
	/// </summary>
	public static class CoreStoppedText
	{
		/// <summary>The text as it can be read: escape codes and control characters out, a new line and a tab kept.</summary>
		public static string Printable(string text)
		{
			if (string.IsNullOrEmpty(text)) return "";
			var sb = new StringBuilder(text.Length);
			var n = text.Length;
			for (var i = 0; i < n;)
			{
				var c = text[i];
				if (c == '\x1b')
				{
					i++;
					if (i < n && text[i] == '[')
					{
						// a control sequence, a colour's among them: numbers and marks, then one
						// letter that ends it
						i++;
						while (i < n && text[i] >= '\x20' && text[i] <= '\x3f') i++;
						if (i < n && text[i] >= '\x40' && text[i] <= '\x7e') i++;
					}
					else if (i < n && text[i] == ']')
					{
						// a command to the terminal (its title, say), ended by BEL or ESC backslash
						while (i < n && text[i] != '\x07' && text[i] != '\x1b') i++;
						if (i < n && text[i] == '\x07') i++;
						else if (i + 1 < n && text[i + 1] == '\\') i += 2;
					}
					else
					{
						// any other escape: marks, then one character that ends it
						while (i < n && text[i] >= '\x20' && text[i] <= '\x2f') i++;
						if (i < n && text[i] >= '\x30' && text[i] <= '\x7e') i++;
					}
					continue;
				}
				// the other control characters, but a new line and a tab, and the second set
				// (U+0080 to U+009F)
				if ((c < '\x20' && c != '\n' && c != '\t') || c == '\x7f' || (c >= '\x80' && c <= '\x9f'))
				{
					i++;
					continue;
				}
				sb.Append(c);
				i++;
			}
			return sb.ToString();
		}

		/// <summary>
		/// What The core stopped window shows: <see cref="Printable"/>, the reason's first letter
		/// a capital, and the core's last lines one to a line with an empty line between them.
		/// </summary>
		public static string Reason(string death)
		{
			var text = Printable(death);
			// miniBox's words before the core's (guest_last_words, host.c)
			const string said = ". It said:";
			var at = text.IndexOf(said, System.StringComparison.Ordinal);
			if (at < 0) return CapitalFirst(text);
			var sb = new StringBuilder(CapitalFirst(text[..(at + said.Length)]));
			var words = text[(at + said.Length)..];
			var first = true;
			for (var from = 0; ;)
			{
				var bar = words.IndexOf(" | ", from, System.StringComparison.Ordinal);
				var line = (bar < 0 ? words[from..] : words[from..bar]).Trim(' ', '\t', '\n');
				if (line.Length != 0)
				{
					sb.Append(first ? "\n" : "\n\n").Append(line);
					first = false;
				}
				if (bar < 0) break;
				from = bar + 3;
			}
			return sb.ToString();
		}

		/// <summary>
		/// The first letter as a capital: the Latin, Greek and Cyrillic letters a reason starts
		/// with, in every language Chimera has. miniBox's reasons and the engine's start small
		/// because they are also put after a colon.
		/// </summary>
		private static string CapitalFirst(string text)
		{
			if (text.Length == 0) return text;
			var c = text[0];
			if (c < 0x80) return c >= 'a' && c <= 'z' ? char.ToUpperInvariant(c).ToString() + text[1..] : text;
			var up = Uppercase(c);
			return up == c ? text : up.ToString() + text[1..];
		}

		private static char Uppercase(char c)
		{
			int code = c;
			if (code >= 0xE0 && code <= 0xFE && code != 0xF7) code -= 32;                            // a with grave .. thorn
			else if ((code >= 0x100 && code <= 0x12F) || (code >= 0x132 && code <= 0x137) || (code >= 0x14A && code <= 0x177)) code &= ~1;
			else if ((code >= 0x139 && code <= 0x148) || (code >= 0x179 && code <= 0x17E)) code = (code & 1) != 0 ? code : code - 1;
			else if (code == 0x3AC) code = 0x386;
			else if (code >= 0x3AD && code <= 0x3AF) code -= 37;
			else if (code == 0x3C2) code = 0x3A3;
			else if (code >= 0x3B1 && code <= 0x3C9) code -= 32;
			else if (code == 0x3CC) code = 0x38C;
			else if (code == 0x3CD || code == 0x3CE) code -= 63;
			else if (code >= 0x430 && code <= 0x44F) code -= 32;                                     // a .. ya
			else if (code >= 0x450 && code <= 0x45F) code -= 80;                                     // ye .. dzhe
			else if (code == 0x491) code = 0x490;                                                    // gjr
			return (char) code;
		}
	}
}
