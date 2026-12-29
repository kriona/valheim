using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Picks which designs a city is built from when there's more than one of the same kind, like Gate, Gate2 and
	/// Gate_Stone - one of each kind, and CityDesigns.Taverns taverns. A city's picks are kept beside its seed (see
	/// CityAnchor.DesignsKey), so a design added to the mod later leaves the cities already built as they are
	/// </summary>
	/// <remarks>
	/// A pick is a design's ID (see VillageBlueprints.Design.Id) - Gate2 for one of the mod's own, and Gate2@3f9a1c07 for
	/// one another mod or a content pack added, whose last part is worked out from what's in it. A building's is followed
	/// by its footprint, like Chapel@3f9a1c07:4,4,0,1,0,0, so a city whose mod is gone is still laid out as it was built
	/// </remarks>
	internal static class CityPicks
	{
		/// <summary>
		/// What separates the designs' names in a city's picks, which no file name can have
		/// </summary>
		private const char Separator = '|';

		/// <summary>
		/// What starts the part of an added design's ID worked out from what's in it, the footprint after an ID, and each
		/// number of the footprint after its first
		/// </summary>
		private const char ContentMark = '@';
		private const char FootprintMark = ':';
		private const char NumberGap = ',';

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
		/// Works out an added design's ID, the same in every game that has the same blueprint
		/// </summary>
		/// <param name="name">Its file name, without the extension</param>
		/// <param name="lines">The blueprint's lines</param>
		/// <returns>The ID</returns>
		internal static string IdOf(string name, IEnumerable<string> lines)
		{
			List<string> trimmed = new List<string>();
			foreach (string line in lines)
			{
				trimmed.Add(line.Trim());
			}
			return(name + ContentMark + string.Join("\n", trimmed).GetStableHashCode().ToString("x8"));
		}

		/// <summary>
		/// Gets the ID in a pick
		/// </summary>
		/// <param name="pick">The pick</param>
		/// <returns>The design's ID</returns>
		internal static string IdIn(string pick)
		{
			int mark = pick.IndexOf(FootprintMark);
			return((mark >= 0) ? pick.Substring(0, mark) : pick);
		}

		/// <summary>
		/// Gets the design's name in a pick or an ID
		/// </summary>
		/// <param name="pick">The pick or ID</param>
		/// <returns>The design's file name, without its extension</returns>
		internal static string NameIn(string pick)
		{
			int mark = pick.IndexOfAny(new[] { ContentMark, FootprintMark });
			return((mark >= 0) ? pick.Substring(0, mark) : pick);
		}

		/// <summary>
		/// Checks whether a pick is an added design
		/// </summary>
		/// <param name="pick">The pick</param>
		/// <returns>True when it is</returns>
		internal static bool IsAdded(string pick)
		{
			return(pick.IndexOf(ContentMark) >= 0);
		}

		/// <summary>
		/// Writes the pick of an added building, with its footprint
		/// </summary>
		/// <param name="design">The design, its pieces looked up</param>
		/// <returns>The pick</returns>
		internal static string WithFootprint(VillageBlueprints.Design design)
		{
			float[] numbers = { design.Half.x, design.Half.y, design.DoorDirection.x, design.DoorDirection.z, design.HiveDirection.x, design.HiveDirection.z };
			return(design.Id + FootprintMark + string.Join(NumberGap.ToString(), Array.ConvertAll(numbers, (float number) => number.ToString("R", CultureInfo.InvariantCulture))));
		}

		/// <summary>
		/// Makes a design with a picked building's footprint and no pieces, which holds its place in the layout of a city
		/// built with it once the mod that added it is gone
		/// </summary>
		/// <param name="pick">The pick</param>
		/// <returns>The design, or null when the pick has no footprint</returns>
		internal static VillageBlueprints.Design StandIn(string pick)
		{
			int mark = pick.IndexOf(FootprintMark);
			if (mark < 0)
			{
				return(null);
			}
			string[] fields = pick.Substring(mark + 1).Split(NumberGap);
			float[] numbers = new float[6];
			if (fields.Length != numbers.Length)
			{
				return(null);
			}
			for (int i = 0; i < numbers.Length; i++)
			{
				if (!float.TryParse(fields[i], NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[i]))
				{
					return(null);
				}
			}
			string name = NameIn(pick);
			return(new VillageBlueprints.Design
			{
				Name = name,
				File = name + VillageBlueprints.ResourceExtension,
				Id = IdIn(pick),
				Half = new Vector2(numbers[0], numbers[1]),
				DoorDirection = new Vector3(numbers[2], 0f, numbers[3]),
				HiveDirection = new Vector3(numbers[4], 0f, numbers[5]),
				Usable = true,
				GroundMarked = true
			});
		}

		/// <summary>
		/// Gets the kind of design one is - a kind the mod knows by name, or for any other, its name without the number at
		/// its end, which the last of a size like 3x3 isn't
		/// </summary>
		/// <param name="pick">The design's file name without its extension, its ID or a pick of it</param>
		/// <returns>The kind, like Gate for Gate, Gate2 and Gate_Stone</returns>
		internal static string KindOf(string pick)
		{
			string name = NameIn(pick);
			string kind = known.Find((string candidate) => CityDesigns.Is(name, candidate));
			if (kind != null)
			{
				return(kind);
			}
			string bare = name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9').TrimEnd('_');
			bool sized = (bare.Length > 1 && bare[bare.Length - 1] == 'x' && char.IsDigit(bare[bare.Length - 2]));
			return((bare.Length > 0 && !sized) ? bare : name);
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
			System.Random random = new System.Random(seed ^ Salt);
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
		/// Finds a city's picks among the designs there are - for one that's gone, the pick itself when it has a footprint
		/// (see StandIn), and otherwise the first of its kind
		/// </summary>
		/// <param name="picks">The city's picks</param>
		/// <param name="names">The IDs of the designs there are</param>
		/// <returns>The IDs, in the picks' order, each once, without the picks whose kind has none left</returns>
		internal static List<string> Found(List<string> picks, IEnumerable<string> names)
		{
			SortedDictionary<string, List<string>> kinds = ByKind(names);
			List<string> found = new List<string>();
			foreach (string pick in picks)
			{
				kinds.TryGetValue(KindOf(pick), out List<string> list);
				string id = IdIn(pick);
				string name = list?.Find((string candidate) => string.Equals(candidate, id, StringComparison.OrdinalIgnoreCase));
				if (name == null)
				{
					name = ((StandIn(pick) != null) ? pick : list?[0]);
				}
				if (name != null && !found.Contains(name))
				{
					found.Add(name);
				}
			}
			return(found);
		}

		/// <summary>
		/// Takes the added building with the largest footprint out of a city's picks, for a city that wouldn't fit its
		/// ground with it (see CityBuilder.Fitting), putting one of the mod's own of its kind in its place when it has one
		/// </summary>
		/// <param name="picks">The picks, changed</param>
		/// <param name="names">The IDs of the designs there are</param>
		/// <returns>The pick taken out, or null when none is an added building</returns>
		internal static string TakeLargest(List<string> picks, IEnumerable<string> names)
		{
			int largest = -1;
			float most = 0f;
			for (int i = 0; i < picks.Count; i++)
			{
				VillageBlueprints.Design footprint = StandIn(picks[i]);
				if (footprint != null && footprint.Half.x * footprint.Half.y > most)
				{
					most = footprint.Half.x * footprint.Half.y;
					largest = i;
				}
			}
			if (largest < 0)
			{
				return(null);
			}
			string taken = picks[largest];
			picks.RemoveAt(largest);
			if (ByKind(names).TryGetValue(KindOf(taken), out List<string> kind))
			{
				string own = kind.Find((string name) => !IsAdded(name) && !picks.Contains(name));
				if (own != null)
				{
					picks.Insert(largest, own);
				}
			}
			return(taken);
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
