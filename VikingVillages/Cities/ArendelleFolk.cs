using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The vikings a city built with the name Arendelle starts with (see PLAINS_CITIES.md's Name and Colors) - Elsa, its NPC
	/// Jarl, married to Honeymaren, and Anna and Kristoff, married to each other, one of them keeping a shop whose house
	/// they share. Each is one of the city's first vikings, named as the one of its profession and kind moves in, so the
	/// city has as many of each as any other. Olaf comes along too, as the first with no part in either couple. Each comes
	/// once, and no other viking there is given the couples' names, so when one dies the city's usual rules replace them
	/// </summary>
	internal static class ArendelleFolk
	{
		/// <summary>
		/// On the anchor of a city built with the name Arendelle, the seed Anna and Kristoff's professions are picked by,
		/// never 0 (see PickRoles), and which of Names and Olaf have come, a bit each
		/// </summary>
		private static readonly int SeedKey = "kriona.VikingVillages.arendelleSeed".GetStableHashCode();
		private static readonly int CameKey = "kriona.VikingVillages.arendelleCame".GetStableHashCode();

		/// <summary>
		/// The two couples, each viking beside their spouse
		/// </summary>
		internal static readonly string[] Names = { VikingNames.ElsaName, "Honeymaren", VikingNames.AnnaName, "Kristoff" };

		/// <summary>
		/// The one who comes with them, and their bit in what CameKey notes, after those of Names
		/// </summary>
		internal const string OlafName = "Olaf";
		private const int OlafBit = 4;

		/// <summary>
		/// Notes a city as Arendelle as it's built, before its first vikings come
		/// </summary>
		/// <param name="anchor">The city's anchor's ZDO, owned by this client</param>
		/// <returns>True when it's named Arendelle</returns>
		public static bool Found(ZDO anchor)
		{
			if (!VillageNames.At(anchor, out string name, out string _) || !CityColors.IsGreenCity(name))
			{
				return(false);
			}
			anchor.Set(SeedKey, UnityEngine.Random.Range(1, int.MaxValue));
			return(true);
		}

		/// <summary>
		/// Picks the profession and kind of each of Names, by the same index - Elsa the NPC Jarl, Honeymaren of the
		/// profession picked for the Jarl's spouse, and of Anna and Kristoff one a shopkeeper and the other any marriage
		/// candidate, either way around
		/// </summary>
		/// <param name="jarlSpouse">The profession picked for the Jarl's spouse (see CityMarriage.PickJarlSpouse)</param>
		/// <param name="pick">Picks a number below the one given, at random</param>
		/// <returns>The professions and kinds, no more of any than the city has</returns>
		internal static CityProfessions.Slot[] PickRoles(CityProfessions.Profession jarlSpouse, System.Func<int, int> pick)
		{
			CityProfessions.Slot jarl = new CityProfessions.Slot { Profession = CityProfessions.Profession.Jarl, NPC = true, Count = 1 };
			List<CityProfessions.Slot> keepers = new List<CityProfessions.Slot>();
			List<CityProfessions.Slot> candidates = new List<CityProfessions.Slot>();
			foreach (CityProfessions.Slot slot in CityKind.Plains.Slots)
			{
				if (CityMarriage.IsMarried(slot.Profession))
				{
					keepers.Add(slot);
				}
				else if (CityMarriage.IsCandidate(slot.Profession, slot.NPC))
				{
					candidates.Add(slot);
				}
			}
			CityProfessions.Slot honeymaren = candidates.Find((CityProfessions.Slot slot) => slot.Profession == jarlSpouse);
			// The city's one Maintenance Worker can't be both Honeymaren and Anna or Kristoff
			candidates.RemoveAll((CityProfessions.Slot slot) => slot.Count < 2 && slot.Profession == honeymaren.Profession && slot.NPC == honeymaren.NPC);
			CityProfessions.Slot keeper = keepers[pick(keepers.Count)];
			CityProfessions.Slot mover = candidates[pick(candidates.Count)];
			bool annaKeeps = (pick(2) == 0);
			return(new[] { jarl, honeymaren, (annaKeeps ? keeper : mover), (annaKeeps ? mover : keeper) });
		}

		/// <summary>
		/// Picks the profession and kind of each of Names in a city by the seed on its anchor, the same each time (see
		/// PickRoles)
		/// </summary>
		/// <param name="anchor">The city's anchor's ZDO</param>
		/// <param name="jarlSpouse">The profession picked for the Jarl's spouse</param>
		/// <returns>The professions and kinds, or null when the city isn't an Arendelle</returns>
		public static CityProfessions.Slot[] RolesIn(ZDO anchor, CityProfessions.Profession jarlSpouse)
		{
			int seed = anchor.GetInt(SeedKey);
			if (seed == 0)
			{
				return(null);
			}
			System.Random random = new System.Random(seed);
			return(PickRoles(jarlSpouse, (int count) => random.Next(count)));
		}

		/// <summary>
		/// Works out the name one of the city's first vikings is given by its profession and kind - the first of Names with
		/// that role who hasn't come, or else Olaf's
		/// </summary>
		/// <param name="roles">The profession and kind of each of Names (see PickRoles)</param>
		/// <param name="came">Which have come, a bit each</param>
		/// <param name="profession">The viking's profession</param>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <param name="bit">Set to the bit of the one it is</param>
		/// <returns>The name, or null when it's to be named as any other viking</returns>
		internal static string NameFor(CityProfessions.Slot[] roles, int came, CityProfessions.Profession profession, bool npc, out int bit)
		{
			for (bit = 0; bit < Names.Length; bit++)
			{
				if (!Came(came, bit) && roles[bit].Profession == profession && roles[bit].NPC == npc)
				{
					return(Names[bit]);
				}
			}
			bit = OlafBit;
			return(Came(came, OlafBit) ? null : OlafName);
		}

		/// <summary>
		/// Checks whether one of those CameKey notes has come
		/// </summary>
		/// <param name="came">Which have come, a bit each</param>
		/// <param name="bit">The one's bit</param>
		/// <returns>True when they have</returns>
		private static bool Came(int came, int bit)
		{
			return((came & (1 << bit)) != 0);
		}

		/// <summary>
		/// Finds which of Names a viking goes by, whatever its case and byname
		/// </summary>
		/// <param name="name">The viking's name, or null</param>
		/// <returns>The index, or -1 for none</returns>
		internal static int IndexOf(string name)
		{
			return(System.Array.FindIndex(Names, (string one) => VikingNames.GoesBy(name, one)));
		}

		/// <summary>
		/// Gets the index in Names of the spouse of one of them
		/// </summary>
		/// <param name="index">The one's index</param>
		/// <returns>The spouse's index</returns>
		internal static int SpouseOf(int index)
		{
			return(index ^ 1);
		}

		/// <summary>
		/// Checks whether a viking is one of Names whose spouse is still to come
		/// </summary>
		/// <param name="came">Which have come, a bit each</param>
		/// <param name="name">The viking's name</param>
		/// <returns>True when it is</returns>
		internal static bool Awaits(int came, string name)
		{
			int index = IndexOf(name);
			return(index >= 0 && Came(came, index) && !Came(came, SpouseOf(index)));
		}

		/// <summary>
		/// Checks whether a city's viking is waiting for the spouse it's meant for to move in, so it marries no one else -
		/// only while an Arendelle's first vikings are still coming
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>True when it is</returns>
		public static bool Awaits(Village village, ZDO zdo)
		{
			return(MovingIn(village) && Awaits(village.Zdo.GetInt(CameKey), NameOf(zdo)));
		}

		/// <summary>
		/// Finds the viking one of an Arendelle's first vikings is meant to marry, among those who have come
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="others">The city's other vikings' ZDOs</param>
		/// <returns>The spouse's ZDO, or null when it's meant for no one or they aren't there</returns>
		public static ZDO MeantFor(Village village, ZDO zdo, List<ZDO> others)
		{
			int index = (MovingIn(village) ? IndexOf(NameOf(zdo)) : -1);
			return((index >= 0) ? others.Find((ZDO other) => IndexOf(NameOf(other)) == SpouseOf(index)) : null);
		}

		/// <summary>
		/// Names one of a city's first vikings before it's rolled, when the city is an Arendelle and one of its own is to
		/// come as a viking of its profession and kind (see NameFor)
		/// </summary>
		/// <param name="village">The city, whose anchor this client owns</param>
		/// <param name="zdo">The viking's ZDO, owned by this client, with its profession and not rolled yet</param>
		public static void NameNew(Village village, ZDO zdo)
		{
			if (!MovingIn(village))
			{
				return;
			}
			CityProfessions.Profession[] spouses = CityMarriage.FirstSpouses(village.Zdo);
			CityProfessions.Profession jarlSpouse = ((spouses != null) ? spouses[(int)CityProfessions.Profession.Jarl] : CityProfessions.Profession.None);
			int came = village.Zdo.GetInt(CameKey);
			string name = NameFor(RolesIn(village.Zdo, jarlSpouse), came, CityProfessions.OwnOf(zdo), VikingCore.IsNPCPrefab(zdo.GetPrefab()), out int bit);
			if (name == null)
			{
				return;
			}
			VikingNames.Preset(zdo, name);
			village.Zdo.Set(CameKey, came | (1 << bit));
		}

		/// <summary>
		/// Lists the names no new viking or guest of the village at a farm is given - the couples' in an Arendelle
		/// </summary>
		/// <param name="farm">The village's farm, or zero for none</param>
		/// <returns>The names, none in any other village</returns>
		public static string[] KeptAt(UnityEngine.Vector3 farm)
		{
			ZDO anchor = ((farm != UnityEngine.Vector3.zero) ? VillageRespawn.FindGenerator(farm) : null);
			return((anchor != null && anchor.GetInt(SeedKey) != 0) ? Names : new string[0]);
		}

		/// <summary>
		/// Checks whether a village is an Arendelle whose first vikings are still coming
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it is</returns>
		private static bool MovingIn(Village village)
		{
			return(village.Zdo.GetInt(SeedKey) != 0 && !village.Zdo.GetBool(VillageRespawn.PopulatedKey));
		}

		/// <summary>
		/// Reads a viking's name as it was given
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>The name, or ""</returns>
		private static string NameOf(ZDO zdo)
		{
			VikingNames.ReadRaw(zdo, out string name, out string _);
			return(name);
		}
	}
}
