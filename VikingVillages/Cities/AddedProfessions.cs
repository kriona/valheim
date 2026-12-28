using System;
using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The professions other mods add to cities (see VikingApi.AddProfession). Each goes by a number worked out from its
	/// ID, so it's kept and sent the way the city's own professions are. A new city notes the ones there are on its anchor
	/// (see Write), which gives it places for them (see CityKind.Of) for as long as it stands
	/// </summary>
	/// <remarks>
	/// Without its mod, a profession's number has no entry here. Its vikings then live on in the city with no work
	/// </remarks>
	internal class AddedProfessions
	{
		/// <summary>
		/// Every profession added
		/// </summary>
		public static readonly AddedProfessions All = new AddedProfessions();

		/// <summary>
		/// The lowest number an added profession can have, far above the city's own, and the bits of its ID's hash added to
		/// it, which leave room above for the numbers kept one higher (see CityStandIns)
		/// </summary>
		private const int FirstNumber = 0x20000000;
		private const int HashBits = 0x1FFFFFFF;

		/// <summary>
		/// The most vikings of an added profession a city can have
		/// </summary>
		internal const int CountMost = 4;

		/// <summary>
		/// What's between the professions noted on an anchor, and between the parts of each
		/// </summary>
		private const char Between = ';';
		private const char Within = ':';

		/// <summary>
		/// The mark of a noted profession of NPC vikings, and of one of PC vikings
		/// </summary>
		private const string NPCMark = "NPC";
		private const string PCMark = "PC";

		/// <summary>
		/// A profession as its mod described it when it was added
		/// </summary>
		internal sealed class Entry
		{
			public string Id;
			public CityProfessions.Profession Number;
			public string Name;
			public int Count;
			public bool NPC;
			public string Building;
			public bool RisesEarly;
			public CityRange.Range Range;
			public VikingChores Chores;
		}

		/// <summary>
		/// The professions, in the order they were added
		/// </summary>
		public readonly List<Entry> Professions = new List<Entry>();

		/// <summary>
		/// Adds a profession
		/// </summary>
		/// <param name="added">The profession as its mod describes it</param>
		/// <returns>Why it can't be added, or null once it's added</returns>
		public string Add(VikingProfession added)
		{
			string problem = Problem(added);
			if (problem != null)
			{
				return(problem);
			}
			Professions.Add(new Entry
			{
				Id = added.Id,
				Number = NumberOf(added.Id),
				Name = added.Name.Trim(),
				Count = added.Count,
				NPC = (added.Who == VikingKinds.NPC),
				Building = (string.IsNullOrWhiteSpace(added.Building) ? null : added.Building.Trim()),
				RisesEarly = added.RisesEarly,
				Range = RangeOf(added.Range),
				Chores = added.Chores
			});
			return(null);
		}

		/// <summary>
		/// Lists the professions' IDs, for the server to compare with a joining player's (see AddedCheck)
		/// </summary>
		/// <returns>The IDs</returns>
		public List<string> Ids()
		{
			return(Professions.ConvertAll((Entry entry) => entry.Id));
		}

		/// <summary>
		/// Checks whether a profession is one a mod added, whether or not the mod is still there
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>True when it is</returns>
		public static bool IsAdded(CityProfessions.Profession profession)
		{
			return((int)profession >= FirstNumber);
		}

		/// <summary>
		/// Works out an added profession's number from its ID, whatever the ID's case - the same in every game
		/// </summary>
		/// <param name="id">The ID</param>
		/// <returns>The number, as a profession</returns>
		public static CityProfessions.Profession NumberOf(string id)
		{
			return((CityProfessions.Profession)(FirstNumber + (id.ToLowerInvariant().GetStableHashCode() & HashBits)));
		}

		/// <summary>
		/// Finds an added profession by its number
		/// </summary>
		/// <param name="profession">The number</param>
		/// <returns>The profession, or null for one of the city's own, or one whose mod is gone</returns>
		public Entry Of(CityProfessions.Profession profession)
		{
			return(IsAdded(profession) ? Professions.Find((Entry entry) => entry.Number == profession) : null);
		}

		/// <summary>
		/// Finds an added profession by its ID, whatever its case
		/// </summary>
		/// <param name="id">The ID</param>
		/// <returns>The profession, or null when none has it</returns>
		public Entry WithId(string id)
		{
			return(Professions.Find((Entry entry) => string.Equals(entry.Id, id, StringComparison.OrdinalIgnoreCase)));
		}

		/// <summary>
		/// Finds an added profession by its name, whatever its case and with or without spaces
		/// </summary>
		/// <param name="name">The name</param>
		/// <returns>The profession, or null when none has it</returns>
		public Entry Named(string name)
		{
			string joined = Joined(name);
			return(Professions.Find((Entry entry) => string.Equals(Joined(entry.Name), joined, StringComparison.OrdinalIgnoreCase)));
		}

		/// <summary>
		/// Takes the spaces out of a name
		/// </summary>
		/// <param name="name">The name</param>
		/// <returns>The name in one word</returns>
		internal static string Joined(string name)
		{
			return(name.Replace(" ", ""));
		}

		/// <summary>
		/// Checks whether an added profession works in a building of a design
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="design">The design's file name</param>
		/// <returns>True when it does</returns>
		public bool WorksIn(CityProfessions.Profession profession, string design)
		{
			return(WorksIn(Of(profession), design));
		}

		/// <summary>
		/// Checks whether any added profession works in a building of a design
		/// </summary>
		/// <param name="design">The design's file name</param>
		/// <returns>True when one does</returns>
		public bool HasWorker(string design)
		{
			return(Professions.Exists((Entry entry) => WorksIn(entry, design)));
		}

		/// <summary>
		/// Checks whether an added profession works in a building of a design
		/// </summary>
		/// <param name="entry">The profession, or null</param>
		/// <param name="design">The design's file name</param>
		/// <returns>True when it does</returns>
		private static bool WorksIn(Entry entry, string design)
		{
			return(entry != null && entry.Building != null && CityDesigns.Is(design, entry.Building));
		}

		/// <summary>
		/// Checks whether an added profession helps with one of the city's chores
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="chore">The chore</param>
		/// <returns>True when it does</returns>
		public bool Takes(CityProfessions.Profession profession, CityChores.Chore chore)
		{
			Entry entry = Of(profession);
			return(entry != null && (entry.Chores & GroupOf(chore)) != 0);
		}

		/// <summary>
		/// Finds which of the chores a mod can pick one of the city's is part of
		/// </summary>
		/// <param name="chore">The chore</param>
		/// <returns>The chores it's part of, or None for one an added profession never does</returns>
		private static VikingChores GroupOf(CityChores.Chore chore)
		{
			switch (chore)
			{
				case CityChores.Chore.Repair:
				case CityChores.Chore.Snow:
				case CityChores.Chore.Fire:
					return(VikingChores.Repairs);
				case CityChores.Chore.Wood:
					return(VikingChores.Fires);
				case CityChores.Chore.Lights:
					return(VikingChores.Lights);
				case CityChores.Chore.Sort:
					return(VikingChores.Chests);
				default:
					return(VikingChores.None);
			}
		}

		/// <summary>
		/// Works out where a profession's jobs may take a viking from the range its mod set
		/// </summary>
		/// <param name="range">The range</param>
		/// <returns>Where</returns>
		private static CityRange.Range RangeOf(VikingRange range)
		{
			switch (range)
			{
				case VikingRange.CityAndFarms:
					return(CityRange.Range.CityAndFarm);
				case VikingRange.Anywhere:
					return(CityRange.Range.Anywhere);
				default:
					return(CityRange.Range.City);
			}
		}

		/// <summary>
		/// Writes the professions down for a new city to note on its anchor (see CityAnchor.ProfessionsKey), like
		/// "mymod.potter:2:NPC"
		/// </summary>
		/// <returns>The professions, or "" for none</returns>
		public string Write()
		{
			return(string.Join(Between.ToString(), Professions.ConvertAll((Entry entry) => entry.Id + Within + entry.Count + Within + (entry.NPC ? NPCMark : PCMark))));
		}

		/// <summary>
		/// Reads the professions noted on a city's anchor (see Write), leaving out any it can't
		/// </summary>
		/// <param name="noted">What's noted</param>
		/// <returns>How many of each the city has</returns>
		public static List<CityProfessions.Slot> Read(string noted)
		{
			List<CityProfessions.Slot> slots = new List<CityProfessions.Slot>();
			foreach (string one in noted.Split(Between))
			{
				string[] parts = one.Split(Within);
				if (parts.Length == 3 && parts[0].Length > 0 && int.TryParse(parts[1], out int count) && count > 0)
				{
					slots.Add(new CityProfessions.Slot { Profession = NumberOf(parts[0]), NPC = (parts[2] == NPCMark), Count = Math.Min(count, CountMost) });
				}
			}
			return(slots);
		}

		/// <summary>
		/// Finds what's wrong with a profession
		/// </summary>
		/// <param name="added">The profession</param>
		/// <returns>What's wrong, or null when it can be added</returns>
		private string Problem(VikingProfession added)
		{
			if (added == null)
			{
				return("there's no profession");
			}
			string idProblem = AddedIds.Problem(added.Id, Ids(), "a profession", "mymod.potter");
			if (idProblem != null)
			{
				return(idProblem);
			}
			if (Of(NumberOf(added.Id)) != null)
			{
				return("its ID is too like that of " + Of(NumberOf(added.Id)).Id + ", so it needs another");
			}
			if (string.IsNullOrWhiteSpace(added.Name))
			{
				return("it has no name");
			}
			if (CityProfessions.TryOwn(added.Name, out CityProfessions.Profession _) || Named(added.Name) != null)
			{
				return("there's already a profession called " + added.Name.Trim());
			}
			if (added.Count < 1 || added.Count > CountMost)
			{
				return("a city can have 1 to " + CountMost + " of it");
			}
			if (added.Who != VikingKinds.PC && added.Who != VikingKinds.NPC)
			{
				return("it has to be for either PC or NPC Vikings");
			}
			if (!Enum.IsDefined(typeof(VikingRange), added.Range))
			{
				return("its range isn't one there is");
			}
			return(null);
		}
	}
}
