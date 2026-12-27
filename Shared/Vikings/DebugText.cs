using System.Text.RegularExpressions;

namespace Kriona.Vikings
{
	/// <summary>
	/// How debug mode's text about vikings and villages looks - gray, with each line's header, like "Owner:", in a
	/// darker gray so it stands apart from what the line says
	/// </summary>
	internal static class DebugText
	{
		/// <summary>
		/// The gray the text shows in, and the darker gray of each line's header
		/// </summary>
		public const string TextColor = "#C0C0C0";
		public const string HeaderColor = "#8C8C8C";

		/// <summary>
		/// A line's header - a label at its start, indented or not, of letters and the like but no comma, ending in a
		/// colon before a space or the line's end
		/// </summary>
		private static readonly Regex HeaderPattern = new Regex("^([ \\t]*)([A-Za-z][A-Za-z0-9 '()/-]*:)(?= |$)", RegexOptions.Multiline);

		/// <summary>
		/// Shows each line's header in HeaderColor (see HeaderPattern)
		/// </summary>
		/// <param name="text">The lines</param>
		/// <returns>The lines, their headers wrapped in color tags</returns>
		public static string GrayHeaders(string text)
		{
			return(HeaderPattern.Replace(text, "$1<color=" + HeaderColor + ">$2</color>"));
		}

		/// <summary>
		/// The rich text tags the game's text shows, opening or closing, with or without a value - like
		/// &lt;color=#C0C0C0&gt;, &lt;/b&gt; or &lt;size=80%&gt;
		/// </summary>
		private static readonly Regex TagPattern = new Regex("</?(color|b|i|u|s|size|alpha|mark|sup|sub|noparse|align|font|voffset|line-height|nobr|lowercase|uppercase|smallcaps)(=[^<>]*)?>", RegexOptions.IgnoreCase);

		/// <summary>
		/// Takes the rich text tags out of text, for copying it as plain text (see TagPattern)
		/// </summary>
		/// <param name="text">The text</param>
		/// <returns>The text without them</returns>
		public static string Plain(string text)
		{
			return(string.IsNullOrEmpty(text) ? "" : TagPattern.Replace(text, ""));
		}

		/// <summary>
		/// Doubles the backslashes in text for the console or a message on screen, which read "\t" and the like as a
		/// tab or another character and "\\" as a single backslash - for a file's path, like "C:\Logs\testlog-1.log"
		/// </summary>
		/// <param name="text">The text</param>
		/// <returns>The text, which shows with its backslashes as they are</returns>
		public static string EscapeBackslashes(string text)
		{
			return(string.IsNullOrEmpty(text) ? "" : text.Replace("\\", "\\\\"));
		}

		/// <summary>
		/// Shows lines in TextColor, with their headers in HeaderColor
		/// </summary>
		/// <param name="text">The lines</param>
		/// <returns>The lines, wrapped in color tags</returns>
		public static string Gray(string text)
		{
			return("<color=" + TextColor + ">" + GrayHeaders(text) + "</color>");
		}
	}
}
