using System.Text.RegularExpressions;

namespace Subtitles
{
	/// <summary>
	/// A file that gives another mod's sounds their subtitles - Sounds.txt, Subtitles.pot or a language's .po
	/// </summary>
	internal class ModFile
	{
		/// <summary>
		/// The end of an embedded file's name, whose folders are divided by dots unless its project names it otherwise
		/// </summary>
		private static readonly Regex embedded = new Regex(@"(?:^|[./\\])Subtitles[./\\]([^./\\]+\.(?:txt|pot|po))$", RegexOptions.IgnoreCase);

		/// <summary>
		/// The mod's name, for the log
		/// </summary>
		public string Mod { get; }

		/// <summary>
		/// The file's name, like German.po
		/// </summary>
		public string Name { get; }

		public string Contents { get; }

		/// <summary>
		/// Creates a file
		/// </summary>
		/// <param name="mod">The mod's name</param>
		/// <param name="name">The file's name, without its folder</param>
		/// <param name="contents">What it holds</param>
		public ModFile(string mod, string name, string contents)
		{
			Mod = mod;
			Name = name;
			Contents = contents;
		}

		/// <summary>
		/// Gets the name of a file in a Subtitles folder embedded in a DLL
		/// </summary>
		/// <param name="resource">The name it's embedded under, like MyMod.Subtitles.German.po or Subtitles/German.po</param>
		/// <returns>The file's name, or null when it isn't one of a Subtitles folder's</returns>
		public static string NameOf(string resource)
		{
			Match match = embedded.Match(resource);
			return(match.Success ? match.Groups[1].Value : null);
		}
	}
}
