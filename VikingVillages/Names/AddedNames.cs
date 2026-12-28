using System;
using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The names other mods and content packs add for new vikings (see VikingApi.AddFemaleName and VikingApi.AddMaleName),
	/// which join the mod's own
	/// </summary>
	internal class AddedNames
	{
		/// <summary>
		/// Every name added
		/// </summary>
		public static readonly AddedNames All = new AddedNames();

		private readonly List<string> female = new List<string>();
		private readonly List<string> male = new List<string>();

		/// <summary>
		/// Adds a name
		/// </summary>
		/// <param name="name">The name</param>
		/// <param name="woman">Whether it's a woman's, or a man's</param>
		/// <returns>Why it can't be added, or null once it's added</returns>
		public string Add(string name, bool woman)
		{
			if (string.IsNullOrWhiteSpace(name))
			{
				return("it's empty");
			}
			string trimmed = name.Trim();
			if (trimmed.Length > VikingNames.MaxLength)
			{
				return("it's longer than " + VikingNames.MaxLength + " characters");
			}
			if (VikingNames.IsMarkup(trimmed))
			{
				return("it has text markup in it");
			}
			if (Array.Exists(trimmed.ToCharArray(), char.IsWhiteSpace))
			{
				return("it's more than one word - the Vikings pick their own bynames");
			}
			if (Has(VikingNames.FemaleNames, trimmed) || Has(VikingNames.MaleNames, trimmed) || Has(female, trimmed) || Has(male, trimmed))
			{
				return("it's already one of the names");
			}
			(woman ? female : male).Add(trimmed);
			return(null);
		}

		/// <summary>
		/// Lists every name a new viking might be given, the added ones after the mod's own
		/// </summary>
		/// <param name="woman">Whether for a woman, or a man</param>
		/// <returns>The names</returns>
		public List<string> With(bool woman)
		{
			List<string> all = new List<string>(woman ? VikingNames.FemaleNames : VikingNames.MaleNames);
			all.AddRange(woman ? female : male);
			return(all);
		}

		/// <summary>
		/// Checks whether a list has a name, whatever its case
		/// </summary>
		/// <param name="names">The list</param>
		/// <param name="name">The name</param>
		/// <returns>True when it has</returns>
		internal static bool Has(IEnumerable<string> names, string name)
		{
			foreach (string other in names)
			{
				if (string.Equals(other, name, StringComparison.OrdinalIgnoreCase))
				{
					return(true);
				}
			}
			return(false);
		}
	}
}
