namespace VikingVillages
{
	/// <summary>
	/// A kind of city - the Plains' walled city, or the Mistlands' harbor over the water - with what sets it apart: its
	/// biome, the blueprints it's built from, how many vikings of each profession it has and the names it can be given.
	/// A city keeps its kind on its anchor
	/// </summary>
	/// <remarks>
	/// No harbor is placed in a world yet. Its Fishers and which of its vikings are Dvergr aren't among its professions
	/// here, and it goes by the Plains city's diet, chests, layout and ground
	/// </remarks>
	internal class CityKind
	{
		/// <summary>
		/// On a city's anchor and ground markers, its kind's Id, unset for a Plains city
		/// </summary>
		public static readonly int KindKey = "kriona.VikingVillages.cityKind".GetStableHashCode();

		/// <summary>
		/// How many NPC vikings a Plains city has besides its Jarl, for what's worked out from it as the game is built
		/// </summary>
		internal const int PlainsNPCs = 15;

		/// <summary>
		/// How many of a city's vikings live in its houses - the Jarl, the six shopkeepers and a spouse for each
		/// </summary>
		private const int Housed = 14;

		/// <summary>
		/// The walled city of the Plains
		/// </summary>
		internal static readonly CityKind Plains = new CityKind(0, "city", ResourceBook.Plains, "Plains", VillageNames.CityNames, new[]
		{
			PC(CityProfessions.Profession.Watch, 24),
			PC(CityProfessions.Profession.Hunter, 12),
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
		/// The harbor of the Mistlands, whose names are those kept for the Mistlands, ending in -ness
		/// </summary>
		internal static readonly CityKind Harbor = new CityKind(1, "harbor", ResourceBook.Mistlands, "Mistlands", System.Array.FindAll(VillageNames.AutoNames, (string name) => VillageNames.KeptBiome(name) == ResourceBook.Mistlands), new[]
		{
			PC(CityProfessions.Profession.Watch, 12),
			PC(CityProfessions.Profession.Hunter, 6),
			PC(CityProfessions.Profession.Adventurer, 6),
			PC(CityProfessions.Profession.Woodcutter, 1),
			PC(CityProfessions.Profession.Forager, 2),
			NPC(CityProfessions.Profession.Baker, 1),
			NPC(CityProfessions.Profession.Chef, 1),
			NPC(CityProfessions.Profession.Forager, 1),
			NPC(CityProfessions.Profession.Brewer, 1),
			NPC(CityProfessions.Profession.Smith, 1),
			NPC(CityProfessions.Profession.Merchant, 2),
			NPC(CityProfessions.Profession.Weaver, 1),
			NPC(CityProfessions.Profession.MaintenanceWorker, 1),
			NPC(CityProfessions.Profession.Tavernkeeper, 1)
		});

		/// <summary>
		/// Every kind, by its Id
		/// </summary>
		internal static readonly CityKind[] All = { Plains, Harbor };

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
			foreach (CityProfessions.Slot slot in slots)
			{
				Population += slot.Count;
				NPCs += (slot.NPC ? slot.Count : 0);
			}
			PerShift = CountOf(CityProfessions.Profession.Watch, false) / CityProfessions.Shifts;
			SharedSleepers = Population - Housed;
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
		/// Counts the vikings of a profession and kind a city of this kind has
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="npc">Whether they're NPC vikings</param>
		/// <returns>How many</returns>
		internal int CountOf(CityProfessions.Profession profession, bool npc)
		{
			foreach (CityProfessions.Slot slot in Slots)
			{
				if (slot.Profession == profession && slot.NPC == npc)
				{
					return(slot.Count);
				}
			}
			return(0);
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
		/// Reads a city's kind
		/// </summary>
		/// <param name="zdo">The ZDO of its anchor or one of its ground markers</param>
		/// <returns>The kind</returns>
		public static CityKind Of(ZDO zdo)
		{
			return((zdo != null) ? ById(zdo.GetInt(KindKey)) : Plains);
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
		/// Notes a city's kind on its anchor or a ground marker, leaving a Plains city's unset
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
