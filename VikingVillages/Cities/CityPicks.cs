using System;
using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Picks which designs a city is built from when there's more than one of the same kind, like Gate, Gate2 and
	/// Gate_Stone - one of each kind, and CityDesigns.Taverns taverns. A city's picks are kept beside its seed (see
	/// CityAnchor.DesignsKey), so a design added to the mod later leaves the cities already in a world as they are
	/// </summary>
	internal static class CityPicks
	{
		/// <summary>
		/// What separates the designs' names in a city's picks, which no file name can have
		/// </summary>
		private const char Separator = '|';

		/// <summary>
		/// What a city's seed is mixed with for the random that picks its designs, so they leave its layout's picks as
		/// they are
		/// </summary>
		private const int Salt = 0x2b6f13c9;

		/// <summary>
		/// The kinds of design the mod knows by name, which a design is one of when its name is theirs or goes on from it
		/// with a number or an underscore (see CityDesigns.Is)
		/// </summary>
		private static readonly List<string> known = ListKnown();

		/// <summary>
		/// Lists the kinds of design the mod knows by name
		/// </summary>
		/// <returns>The kinds</returns>
		private static List<string> ListKnown()
		{
			List<string> names = new List<string> { CityDesigns.PlazaName, CityDesigns.GateName, CityDesigns.TowerName, CityDesigns.WallName, CityDesigns.StairsName, CityDesigns.ApiaryName, CityHomes.PlayerHouseName, CityHub.HubDesign };
			names.AddRange(ChestSigns.Names.Keys);
			return(names);
		}

		/// <summary>
		/// Gets the kind of design one is - a kind the mod knows by name, or for any other, its name without the number at
		/// its end
		/// </summary>
		/// <param name="name">The design's file name, without its extension</param>
		/// <returns>The kind, like Gate for Gate, Gate2 and Gate_Stone</returns>
		internal static string KindOf(string name)
		{
			string kind = known.Find((string candidate) => CityDesigns.Is(name, candidate));
			if (kind != null)
			{
				return(kind);
			}
			string bare = name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9').TrimEnd('_');
			return((bare.Length > 0) ? bare : name);
		}

		/// <summary>
		/// Sorts designs by their kind, each kind's in name order, the one named for the kind first
		/// </summary>
		/// <param name="names">The designs' names</param>
		/// <returns>The designs of each kind, the kinds in name order</returns>
		internal static SortedDictionary<string, List<string>> ByKind(IEnumerable<string> names)
		{
			SortedDictionary<string, List<string>> kinds = new SortedDictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
			foreach (string name in names)
			{
				string kind = KindOf(name);
				if (!kinds.TryGetValue(kind, out List<string> list))
				{
					list = new List<string>();
					kinds[kind] = list;
				}
				list.Add(name);
			}
			foreach (List<string> list in kinds.Values)
			{
				list.Sort(StringComparer.OrdinalIgnoreCase);
			}
			return(kinds);
		}

		/// <summary>
		/// Gets how many designs of a kind a city is built from
		/// </summary>
		/// <param name="kind">The kind</param>
		/// <returns>How many</returns>
		private static int CountOf(string kind)
		{
			return(string.Equals(kind, CityDesigns.TavernName, StringComparison.OrdinalIgnoreCase) ? CityDesigns.Taverns : 1);
		}

		/// <summary>
		/// Picks a new city's designs - one of each kind at random, and as many different taverns as it has when there are
		/// enough
		/// </summary>
		/// <param name="names">The names of the designs there are</param>
		/// <param name="seed">The city's seed, which picks the same ones from the same designs</param>
		/// <returns>The picks, in the order of their kinds</returns>
		internal static List<string> Pick(IEnumerable<string> names, int seed)
		{
			Random random = new Random(seed ^ Salt);
			List<string> picks = new List<string>();
			foreach (KeyValuePair<string, List<string>> kind in ByKind(names))
			{
				List<string> left = new List<string>(kind.Value);
				for (int i = CountOf(kind.Key); i > 0 && left.Count > 0; i--)
				{
					int index = random.Next(left.Count);
					picks.Add(left[index]);
					left.RemoveAt(index);
				}
			}
			return(picks);
		}

		/// <summary>
		/// Lists the first designs of each kind, which a city with no picks kept is built from
		/// </summary>
		/// <param name="names">The names of the designs there are</param>
		/// <returns>The designs, in the order of their kinds</returns>
		internal static List<string> First(IEnumerable<string> names)
		{
			List<string> first = new List<string>();
			foreach (KeyValuePair<string, List<string>> kind in ByKind(names))
			{
				first.AddRange(kind.Value.GetRange(0, Math.Min(CountOf(kind.Key), kind.Value.Count)));
			}
			return(first);
		}

		/// <summary>
		/// Finds a city's picks among the designs there are, with the first of its kind in place of one that's gone
		/// </summary>
		/// <param name="picks">The city's picks</param>
		/// <param name="names">The names of the designs there are</param>
		/// <returns>The designs, in the picks' order, each once, without the picks whose kind has none left</returns>
		internal static List<string> Found(List<string> picks, IEnumerable<string> names)
		{
			SortedDictionary<string, List<string>> kinds = ByKind(names);
			List<string> found = new List<string>();
			foreach (string pick in picks)
			{
				if (!kinds.TryGetValue(KindOf(pick), out List<string> list))
				{
					continue;
				}
				string name = (list.Find((string candidate) => string.Equals(candidate, pick, StringComparison.OrdinalIgnoreCase)) ?? list[0]);
				if (!found.Contains(name))
				{
					found.Add(name);
				}
			}
			return(found);
		}

		/// <summary>
		/// Writes a city's picks as they're kept
		/// </summary>
		/// <param name="picks">The picks</param>
		/// <returns>The text</returns>
		internal static string Write(List<string> picks)
		{
			return(string.Join(Separator.ToString(), picks));
		}

		/// <summary>
		/// Reads a city's picks as they're kept
		/// </summary>
		/// <param name="text">The text, or "" for a city with none kept</param>
		/// <returns>The picks</returns>
		internal static List<string> Read(string text)
		{
			return(new List<string>(text.Split(new[] { Separator }, StringSplitOptions.RemoveEmptyEntries)));
		}
	}
}
