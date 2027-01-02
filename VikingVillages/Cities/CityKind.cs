using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// A kind of city - the Plains' walled city, the Mistlands' harbor over the water, the Ashlands' walled city, or the
	/// Deep North's city - with what sets it apart: its biome, the blueprints it's built from, how many vikings of each
	/// profession it has and the names it can be given. A city keeps its kind on its anchor
	/// </summary>
	/// <remarks>
	/// No harbor, Ashlands or Deep North city is placed in a world yet. A harbor's Fishers aren't among its professions
	/// here, and it goes by the Plains city's layout and ground
	/// </remarks>
	internal class CityKind
	{
		/// <summary>
		/// On a city's anchor, its ground markers and the chests it was built with, its kind's Id, unset for a Plains city
		/// </summary>
		public static readonly int KindKey = "kriona.VikingVillages.cityKind".GetStableHashCode();

		/// <summary>
		/// How many NPC vikings a Plains city has besides its Jarl, for what's worked out from it as the game is built
		/// </summary>
		internal const int PlainsNPCs = 15;

		/// <summary>
		/// The walled city of the Plains
		/// </summary>
		internal static readonly CityKind Plains = new CityKind(0, "city", ResourceBook.Plains, "Plains", VillageNames.CityNames, new[]
		{
			PC(CityProfessions.Profession.Watch, 24),
			PC(CityProfessions.Profession.Hunter, 10),
			PC(CityProfessions.Profession.Adventurer, 7),
			PC(CityProfessions.Profession.Woodcutter, 1),
			PC(CityProfessions.Profession.FarmGuard, 2),
			PC(CityProfessions.Profession.Forager, 1),
			NPC(CityProfessions.Profession.Farmer, 4),
			NPC(CityProfessions.Profession.Baker, 1),
			NPC(CityProfessions.Profession.Chef, 1),
			NPC(CityProfessions.Profession.Forager, 2),
			NPC(CityProfessions.Profession.Brewer, 1),
			NPC(CityProfessions.Profession.Smith, 1),
			NPC(CityProfessions.Profession.Merchant, 1),
			NPC(CityProfessions.Profession.Weaver, 1),
			NPC(CityProfessions.Profession.MaintenanceWorker, 1),
			NPC(CityProfessions.Profession.Tavernkeeper, 2)
		});

		/// <summary>
		/// The harbor of the Mistlands, whose names are those kept for the Mistlands, ending in -ness. About half its vikings
		/// are Dvergr, its Jarl a Viking. The Watch's Dvergr have a mage on each shift (see CityProfessions.PickShift)
		/// </summary>
		internal static readonly CityKind Mistlands = new CityKind(1, "harbor", ResourceBook.Mistlands, "Mistlands", System.Array.FindAll(VillageNames.AutoNames, (string name) => VillageNames.KeptBiome(name) == ResourceBook.Mistlands), new[]
		{
			PC(CityProfessions.Profession.Watch, 6),
			Dvergr(PC(CityProfessions.Profession.Watch, 6)),
			PC(CityProfessions.Profession.Hunter, 3),
			Dvergr(PC(CityProfessions.Profession.Hunter, 3)),
			PC(CityProfessions.Profession.Adventurer, 3),
			Dvergr(PC(CityProfessions.Profession.Adventurer, 3)),
			PC(CityProfessions.Profession.Woodcutter, 1),
			Dvergr(PC(CityProfessions.Profession.Forager, 3)),
			NPC(CityProfessions.Profession.Baker, 1),
			NPC(CityProfessions.Profession.Chef, 1),
			NPC(CityProfessions.Profession.Forager, 1),
			NPC(CityProfessions.Profession.Brewer, 1),
			Dvergr(NPC(CityProfessions.Profession.Smith, 1)),
			NPC(CityProfessions.Profession.Merchant, 1),
			Dvergr(NPC(CityProfessions.Profession.Merchant, 1)),
			Dvergr(NPC(CityProfessions.Profession.MaintenanceWorker, 1)),
			Dvergr(NPC(CityProfessions.Profession.Tavernkeeper, 1))
		});

		/// <summary>
		/// The walled city of the Ashlands, whose names are those kept for the Ashlands, ending in -borg or -berg. Half its
		/// vikings are Dvergr, its Jarl a Viking, as in a harbor. One of its Chefs, Merchants and Farmers each is a Dvergr
		/// </summary>
		internal static readonly CityKind Ashlands = new CityKind(2, "Ashlands city", ResourceBook.AshLands, "Ashlands", System.Array.FindAll(VillageNames.AutoNames, (string name) => VillageNames.KeptBiome(name) == ResourceBook.AshLands), new[]
		{
			PC(CityProfessions.Profession.Watch, 6),
			Dvergr(PC(CityProfessions.Profession.Watch, 6)),
			PC(CityProfessions.Profession.Hunter, 3),
			Dvergr(PC(CityProfessions.Profession.Hunter, 3)),
			PC(CityProfessions.Profession.Adventurer, 3),
			Dvergr(PC(CityProfessions.Profession.Adventurer, 3)),
			PC(CityProfessions.Profession.Woodcutter, 1),
			Dvergr(PC(CityProfessions.Profession.Forager, 2)),
			NPC(CityProfessions.Profession.Farmer, 1),
			Dvergr(NPC(CityProfessions.Profession.Farmer, 1)),
			NPC(CityProfessions.Profession.Baker, 1),
			NPC(CityProfessions.Profession.Chef, 1),
			Dvergr(NPC(CityProfessions.Profession.Chef, 1)),
			NPC(CityProfessions.Profession.Forager, 1),
			NPC(CityProfessions.Profession.Brewer, 1),
			Dvergr(NPC(CityProfessions.Profession.Smith, 1)),
			NPC(CityProfessions.Profession.Merchant, 1),
			Dvergr(NPC(CityProfessions.Profession.Merchant, 1)),
			Dvergr(NPC(CityProfessions.Profession.MaintenanceWorker, 1)),
			Dvergr(NPC(CityProfessions.Profession.Tavernkeeper, 1))
		});

		/// <summary>
		/// The city of the Deep North, whose names are those kept for the Deep North, ending in -heim. Half its vikings are
		/// Dvergr, its Jarl a Viking, as in an Ashlands city. Its one Farmer and one Farm Guard are both Vikings, as is its
		/// one Chef, and its Foragers are both PC Dvergr
		/// </summary>
		internal static readonly CityKind DeepNorth = new CityKind(3, "Deep North city", ResourceBook.DeepNorth, "DeepNorth", System.Array.FindAll(VillageNames.AutoNames, (string name) => VillageNames.KeptBiome(name) == ResourceBook.DeepNorth), new[]
		{
			PC(CityProfessions.Profession.Watch, 6),
			Dvergr(PC(CityProfessions.Profession.Watch, 6)),
			PC(CityProfessions.Profession.Hunter, 3),
			Dvergr(PC(CityProfessions.Profession.Hunter, 3)),
			PC(CityProfessions.Profession.Adventurer, 2),
			Dvergr(PC(CityProfessions.Profession.Adventurer, 4)),
			PC(CityProfessions.Profession.Woodcutter, 1),
			Dvergr(PC(CityProfessions.Profession.Woodcutter, 1)),
			PC(CityProfessions.Profession.FarmGuard, 1),
			Dvergr(PC(CityProfessions.Profession.Forager, 2)),
			NPC(CityProfessions.Profession.Farmer, 1),
			NPC(CityProfessions.Profession.Baker, 1),
			NPC(CityProfessions.Profession.Chef, 1),
			NPC(CityProfessions.Profession.Brewer, 1),
			Dvergr(NPC(CityProfessions.Profession.Smith, 1)),
			NPC(CityProfessions.Profession.Merchant, 1),
			Dvergr(NPC(CityProfessions.Profession.Merchant, 1)),
			Dvergr(NPC(CityProfessions.Profession.MaintenanceWorker, 1)),
			NPC(CityProfessions.Profession.Tavernkeeper, 1),
			Dvergr(NPC(CityProfessions.Profession.Tavernkeeper, 1))
		});

		/// <summary>
		/// Every kind, by its Id
		/// </summary>
		internal static readonly CityKind[] All = { Plains, Mistlands, Ashlands, DeepNorth };

		/// <summary>
		/// Its number on an anchor, which never changes, and what the log calls a city of it
		/// </summary>
		public readonly int Id;
		public readonly string Name;

		/// <summary>
		/// Its biome, by VikingGear's order, and the folder of its blueprints in Blueprints\Cities
		/// </summary>
		public readonly int Biome;
		public readonly string Folder;

		/// <summary>
		/// The names a city of it can be given
		/// </summary>
		public readonly string[] Names;

		/// <summary>
		/// Its professions besides the Jarl, in the order ties are broken
		/// </summary>
		public readonly CityProfessions.Slot[] Slots;

		/// <summary>
		/// How many vikings it has, its Jarl among them, how many are NPC vikings besides the Jarl, how many Watch vikings
		/// keep each shift, and how many live in the barracks and taverns rather than in a house
		/// </summary>
		public readonly int Population;
		public readonly int NPCs;
		public readonly int PerShift;
		public readonly int SharedSleepers;

		/// <summary>
		/// Whether some of its vikings are Dvergr, so each of its places is a Viking's or a Dvergr's
		/// </summary>
		public readonly bool HasDvergr;

		/// <summary>
		/// Makes a kind, counting its vikings from its professions
		/// </summary>
		/// <param name="id">Its number on an anchor</param>
		/// <param name="name">What the log calls a city of it</param>
		/// <param name="biome">Its biome, by VikingGear's order</param>
		/// <param name="folder">The folder of its blueprints</param>
		/// <param name="names">The names a city of it can be given</param>
		/// <param name="slots">Its professions besides the Jarl</param>
		private CityKind(int id, string name, int biome, string folder, string[] names, CityProfessions.Slot[] slots)
		{
			Id = id;
			Name = name;
			Biome = biome;
			Folder = folder;
			Names = names;
			Slots = slots;
			Population = 1;
			// The Jarl's house and one for each kind of shop, each with 2 beds
			int houses = 1;
			for (int i = 0; i < slots.Length; i++)
			{
				CityProfessions.Slot slot = slots[i];
				Population += slot.Count;
				NPCs += (slot.NPC ? slot.Count : 0);
				HasDvergr |= slot.Dvergr;
				bool counted = (System.Array.FindIndex(slots, (CityProfessions.Slot other) => other.Profession == slot.Profession) < i);
				houses += ((CityProfessions.KeepsShop(slot.Profession) && !counted) ? 1 : 0);
			}
			PerShift = CountOf(CityProfessions.Profession.Watch, false) / CityProfessions.Shifts;
			SharedSleepers = Population - houses * 2;
		}

		/// <summary>
		/// Makes a number of PC vikings of a profession
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="count">How many</param>
		/// <returns>The slot</returns>
		private static CityProfessions.Slot PC(CityProfessions.Profession profession, int count)
		{
			return(new CityProfessions.Slot { Profession = profession, NPC = false, Count = count });
		}

		/// <summary>
		/// Makes a number of NPC vikings of a profession
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="count">How many</param>
		/// <returns>The slot</returns>
		private static CityProfessions.Slot NPC(CityProfessions.Profession profession, int count)
		{
			return(new CityProfessions.Slot { Profession = profession, NPC = true, Count = count });
		}

		/// <summary>
		/// Makes a number of a city's vikings Dvergr
		/// </summary>
		/// <param name="slot">How many of which profession and kind</param>
		/// <returns>The slot</returns>
		private static CityProfessions.Slot Dvergr(CityProfessions.Slot slot)
		{
			slot.Dvergr = true;
			return(slot);
		}

		/// <summary>
		/// Counts the vikings of a profession and kind a city of this kind has, its Dvergr too
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="npc">Whether they're NPC vikings</param>
		/// <returns>How many</returns>
		internal int CountOf(CityProfessions.Profession profession, bool npc)
		{
			int count = 0;
			foreach (CityProfessions.Slot slot in Slots)
			{
				count += ((slot.Profession == profession && slot.NPC == npc) ? slot.Count : 0);
			}
			return(count);
		}

		/// <summary>
		/// Counts how many of a city's vikings have the places of a slot - whichever people they are, in a city with no
		/// places for Dvergr
		/// </summary>
		/// <param name="slot">The slot, one of Slots</param>
		/// <param name="filled">What each of the city's vikings is</param>
		/// <returns>How many</returns>
		internal int CountIn(CityProfessions.Slot slot, System.Collections.Generic.List<CityProfessions.Role> filled)
		{
			return(filled.FindAll((CityProfessions.Role one) => one.Profession == slot.Profession && one.NPC == slot.NPC && SamePeople(slot.Dvergr, one.Dvergr)).Count);
		}

		/// <summary>
		/// Checks whether a place is open to a viking by its people - any, in a city with no places for Dvergr
		/// </summary>
		/// <param name="place">Whether the place is a Dvergr's</param>
		/// <param name="viking">Whether the viking is a Dvergr</param>
		/// <returns>True when it is</returns>
		internal bool SamePeople(bool place, bool viking)
		{
			return(!HasDvergr || place == viking);
		}

		/// <summary>
		/// Checks whether a profession lives with others than a spouse in a city of this kind, so none of it marries - in a
		/// shop one of whose keepers is a Dvergr
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>True when it does</returns>
		internal bool SharesHome(CityProfessions.Profession profession)
		{
			return(CityProfessions.KeepsShop(profession) && System.Array.Exists(Slots, (CityProfessions.Slot slot) => slot.Profession == profession && slot.Dvergr));
		}

		/// <summary>
		/// Finds a kind by its number
		/// </summary>
		/// <param name="id">The number on an anchor</param>
		/// <returns>The kind, the Plains city for a number no kind has</returns>
		internal static CityKind ById(int id)
		{
			return((id >= 0 && id < All.Length) ? All[id] : Plains);
		}

		/// <summary>
		/// Finds a kind by its blueprints' folder
		/// </summary>
		/// <param name="folder">The folder's name, in any case, or null for none</param>
		/// <returns>The kind, the Plains city for a folder no kind has</returns>
		internal static CityKind ByFolder(string folder)
		{
			return(System.Array.Find(All, (CityKind kind) => string.Equals(kind.Folder, folder, System.StringComparison.OrdinalIgnoreCase)) ?? Plains);
		}

		/// <summary>
		/// Finds the kind of city of a biome
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <returns>The kind, the Plains city for a biome with no city of its own</returns>
		internal static CityKind ByBiome(int biome)
		{
			return(System.Array.Find(All, (CityKind kind) => kind.Biome == biome) ?? Plains);
		}

		/// <summary>
		/// The one of All it is, without the places for added professions (see With)
		/// </summary>
		internal CityKind Base => ById(Id);

		/// <summary>
		/// Reads which of All a city is, for how it's built and where it stands
		/// </summary>
		/// <param name="zdo">The ZDO of its anchor, one of its ground markers or a chest it was built with, or null</param>
		/// <returns>The kind</returns>
		public static CityKind BaseOf(ZDO zdo)
		{
			return((zdo != null) ? ById(zdo.GetInt(KindKey)) : Plains);
		}

		/// <summary>
		/// Reads which of All a village is
		/// </summary>
		/// <param name="village">The village, or null</param>
		/// <returns>The kind, the Plains city for a village that isn't a city</returns>
		public static CityKind BaseOf(Village village)
		{
			return((village != null && village.IsCity()) ? BaseOf(village.Zdo) : Plains);
		}

		/// <summary>
		/// Checks whether a village is a harbor
		/// </summary>
		/// <param name="village">The village, or null</param>
		/// <returns>True when it is, false for any other city or village</returns>
		public static bool IsHarbor(Village village)
		{
			return(BaseOf(village) == Mistlands);
		}

		/// <summary>
		/// Reads a city's kind, with places for the professions other mods had added when the city was picked (see With),
		/// for who lives in it. Compare BaseOf with one of All instead
		/// </summary>
		/// <param name="zdo">The ZDO of its anchor</param>
		/// <returns>The kind</returns>
		public static CityKind Of(ZDO zdo)
		{
			CityKind kind = BaseOf(zdo);
			return((zdo != null) ? kind.With(zdo.GetString(CityAnchor.ProfessionsKey)) : kind);
		}

		/// <summary>
		/// The kinds with places for added professions, by their Id and the professions noted
		/// </summary>
		private static readonly Dictionary<(int, string), CityKind> widened = new Dictionary<(int, string), CityKind>();

		/// <summary>
		/// Gets this kind with places for added professions too, after its own
		/// </summary>
		/// <param name="noted">The professions as they're noted on an anchor (see AddedProfessions.Write), or "" for none</param>
		/// <returns>The kind, the same each time for the same professions</returns>
		internal CityKind With(string noted)
		{
			if (noted.Length == 0)
			{
				return(this);
			}
			if (!widened.TryGetValue((Id, noted), out CityKind kind))
			{
				List<CityProfessions.Slot> slots = new List<CityProfessions.Slot>(Slots);
				slots.AddRange(AddedProfessions.Read(noted));
				kind = new CityKind(Id, Name, Biome, Folder, Names, slots.ToArray());
				widened[(Id, noted)] = kind;
			}
			return(kind);
		}

		/// <summary>
		/// Reads a city's kind
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The kind</returns>
		public static CityKind Of(Village village)
		{
			return(Of(village.Zdo));
		}

		/// <summary>
		/// Notes a city's kind on its anchor, a ground marker or a chest, leaving a Plains city's unset
		/// </summary>
		/// <param name="zdo">The ZDO, owned by this client</param>
		internal void Note(ZDO zdo)
		{
			if (Id != 0)
			{
				zdo.Set(KindKey, Id);
			}
		}
	}
}
