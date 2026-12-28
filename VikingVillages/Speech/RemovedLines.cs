using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace VikingVillages
{
	/// <summary>
	/// The lines and talks other mods and content packs take out (see VikingApi.RemoveLine), which are left out wherever
	/// one is picked. With nothing left to pick from, nothing is said
	/// </summary>
	internal class RemovedLines
	{
		/// <summary>
		/// Every line taken out
		/// </summary>
		public static readonly RemovedLines All = new RemovedLines();

		/// <summary>
		/// A placeholder in a line, like "{player}" or "{0}"
		/// </summary>
		private static readonly Regex Placeholder = new Regex("\\{[^{}]*\\}");

		private readonly HashSet<string> removed = new HashSet<string>();

		/// <summary>
		/// Takes out a line, or the talk or story starting with it
		/// </summary>
		/// <param name="line">The line as it's written in DIALOG.md, whatever its placeholders are called</param>
		/// <returns>Why it can't be taken out, or null once it is</returns>
		public string Remove(string line)
		{
			if (string.IsNullOrWhiteSpace(line))
			{
				return("it's empty");
			}
			string plain = Plain(line);
			if (plain.Replace("{}", "").Trim().Length == 0)
			{
				return("it's only a placeholder");
			}
			removed.Add(plain);
			return(null);
		}

		/// <summary>
		/// Checks whether a line is taken out
		/// </summary>
		/// <param name="line">The line as it's written, before it's filled in, or null</param>
		/// <returns>True when it is</returns>
		public bool Has(string line)
		{
			return(removed.Count > 0 && line != null && removed.Contains(Plain(line)));
		}

		/// <summary>
		/// Leaves out what's taken out of what a viking could say
		/// </summary>
		/// <typeparam name="T">What's picked from, like a line or a talk</typeparam>
		/// <param name="options">What it could say</param>
		/// <param name="key">The line each starts with</param>
		/// <returns>What's left, which is the options themselves when nothing is taken out of them</returns>
		public IList<T> Kept<T>(IList<T> options, Func<T, string> key)
		{
			if (removed.Count == 0 || options == null)
			{
				return(options);
			}
			List<T> kept = new List<T>();
			foreach (T option in options)
			{
				if (!Has(key(option)))
				{
					kept.Add(option);
				}
			}
			return((kept.Count == options.Count) ? options : kept);
		}

		/// <summary>
		/// Leaves out the lines taken out
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <returns>What's left</returns>
		public IList<string> Kept(IList<string> lines)
		{
			return(Kept(lines, (string line) => line));
		}

		/// <summary>
		/// Leaves out the talks starting with a line taken out
		/// </summary>
		/// <param name="talks">The talks</param>
		/// <returns>What's left</returns>
		public IList<string[]> Kept(IList<string[]> talks)
		{
			return(Kept(talks, VikingSpeech.FirstLine));
		}

		/// <summary>
		/// Gets a line the way it's compared, with every placeholder alike
		/// </summary>
		/// <param name="line">The line</param>
		/// <returns>The line, with "{}" for each placeholder</returns>
		internal static string Plain(string line)
		{
			return(Placeholder.Replace(line.Trim(), "{}"));
		}
	}
}
