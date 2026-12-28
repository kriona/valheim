using System.Collections.Generic;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// The lines and names other mods add (see ValkyrieApi.AddLines and ValkyrieApi.AddNames)
	/// </summary>
	internal class AddedLines
	{
		/// <summary>
		/// Where her name goes in a line that tells it
		/// </summary>
		internal const string NamePlace = "{0}";

		private readonly Dictionary<ValkyrieLine, List<string>> lines = new Dictionary<ValkyrieLine, List<string>>();
		private readonly List<string> names = new List<string>();

		/// <summary>
		/// Adds a line
		/// </summary>
		/// <param name="when">When she says it</param>
		/// <param name="line">The line</param>
		/// <returns>Why it can't be added, or null once it's added</returns>
		public string Add(ValkyrieLine when, string line)
		{
			if (!System.Enum.IsDefined(typeof(ValkyrieLine), when))
			{
				return("she has no such lines");
			}
			if (string.IsNullOrWhiteSpace(line))
			{
				return("it's empty");
			}
			if ((when == ValkyrieLine.WildIntroduction || when == ValkyrieLine.BefriendedIntroduction) && !line.Contains(NamePlace))
			{
				return("an introduction needs " + NamePlace + " where her name goes");
			}
			if (!lines.TryGetValue(when, out List<string> added))
			{
				added = new List<string>();
				lines[when] = added;
			}
			added.Add(line);
			return(null);
		}

		/// <summary>
		/// Adds a name
		/// </summary>
		/// <param name="name">The name</param>
		/// <returns>Why it can't be added, or null once it's added</returns>
		public string AddName(string name)
		{
			if (string.IsNullOrWhiteSpace(name))
			{
				return("it's empty");
			}
			names.Add(name);
			return(null);
		}

		/// <summary>
		/// Lists every line she might say, the added ones after the mod's own
		/// </summary>
		/// <param name="when">When she says it</param>
		/// <param name="own">The mod's own lines</param>
		/// <returns>The lines</returns>
		public string[] With(ValkyrieLine when, string[] own)
		{
			return((lines.TryGetValue(when, out List<string> added) ? Join(own, added) : own));
		}

		/// <summary>
		/// Lists every name she might be given, the added ones after the mod's own
		/// </summary>
		/// <param name="own">The mod's own names</param>
		/// <returns>The names</returns>
		public string[] WithNames(string[] own)
		{
			return(Join(own, names));
		}

		/// <summary>
		/// Puts two lists together
		/// </summary>
		/// <param name="own">The first</param>
		/// <param name="added">The second</param>
		/// <returns>Both</returns>
		private static string[] Join(string[] own, List<string> added)
		{
			List<string> all = new List<string>(own);
			all.AddRange(added);
			return(all.ToArray());
		}
	}
}
