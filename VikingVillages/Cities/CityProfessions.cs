using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The professions of a city's vikings, how many of each kind it has (see CITIES.md's Population), and which each
	/// new viking takes - the Jarl first, then for a PC or NPC viking the profession of its kind furthest short of its
	/// count, so they fill up together as the city moves in, while one replacing one who died takes the profession most
	/// needed and its kind (see CityFolk.Next). A Watch viking also takes the watch shift with the fewest
	/// </summary>
	internal static class CityProfessions
	{
		/// <summary>
		/// A city viking's profession
		/// </summary>
		internal enum Profession
		{
			None = 0,
			Jarl,
			Watch,
			Hunter,
			Adventurer,
			Woodcutter,
			FarmGuard,
			Forager,
			Farmer,
			MaintenanceWorker,
			Tavernkeeper,
			Baker,
			Brewer,
			Chef,
			Merchant,
			Smith,
			Weaver
		}

		/// <summary>
		/// The four watch shifts, by when they start keeping watch
		/// </summary>
		internal enum Shift
		{
			Morning = 0,
			Day,
			Afternoon,
			Night
		}

		/// <summary>
		/// On a city viking, its profession and, for the Watch, its shift
		/// </summary>
		public static readonly int ProfessionKey = "kriona.VikingVillages.cityProfession".GetStableHashCode();
		public static readonly int ShiftKey = "kriona.VikingVillages.cityShift".GetStableHashCode();

		/// <summary>
		/// How many of a profession a city has, of PC or NPC vikings
		/// </summary>
		internal struct Slot
		{
			public Profession Profession;
			public bool NPC;
			public int Count;
		}

		/// <summary>
		/// The city's professions besides the Jarl, in the order ties are broken
		/// </summary>
		internal static readonly Slot[] Slots =
		{
			new Slot { Profession = Profession.Watch, NPC = false, Count = 24 },
			new Slot { Profession = Profession.Hunter, NPC = false, Count = 12 },
			new Slot { Profession = Profession.Adventurer, NPC = false, Count = 7 },
			new Slot { Profession = Profession.Woodcutter, NPC = false, Count = 1 },
			new Slot { Profession = Profession.FarmGuard, NPC = false, Count = 2 },
			new Slot { Profession = Profession.Forager, NPC = false, Count = 1 },
			new Slot { Profession = Profession.Farmer, NPC = true, Count = 4 },
			new Slot { Profession = Profession.Baker, NPC = true, Count = 1 },
			new Slot { Profession = Profession.Chef, NPC = true, Count = 1 },
			new Slot { Profession = Profession.Forager, NPC = true, Count = 2 },
			new Slot { Profession = Profession.Brewer, NPC = true, Count = 1 },
			new Slot { Profession = Profession.Smith, NPC = true, Count = 1 },
			new Slot { Profession = Profession.Merchant, NPC = true, Count = 1 },
			new Slot { Profession = Profession.Weaver, NPC = true, Count = 1 },
			new Slot { Profession = Profession.MaintenanceWorker, NPC = true, Count = 1 },
			new Slot { Profession = Profession.Tavernkeeper, NPC = true, Count = 2 }
		};

		/// <summary>
		/// Counts the vikings the city's professions take, besides the Jarl
		/// </summary>
		/// <returns>How many</returns>
		internal static int Filled()
		{
			int count = 0;
			foreach (Slot slot in Slots)
			{
				count += slot.Count;
			}
			return(count);
		}

		/// <summary>
		/// How many watch shifts there are, and how many Watch vikings keep each
		/// </summary>
		internal const int Shifts = 4;
		internal const int PerShift = 6;

		/// <summary>
		/// Works out how badly a city misses a profession when it's short of one, for replacing its dead - the Hunters
		/// first, then the Farmers, the Watch and the Merchant, then the rest
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>Its tier, lowest first</returns>
		internal static int NeedTier(Profession profession)
		{
			switch (profession)
			{
				case Profession.Hunter:
					return(0);
				case Profession.Farmer:
					return(1);
				case Profession.Watch:
					return(2);
				case Profession.Merchant:
					return(3);
				default:
					return(4);
			}
		}

		/// <summary>
		/// Picks the profession of one of a city's first vikings besides its Jarl - of its kind, the one furthest short of
		/// its count, by the share of it filled, ties going to the first in Slots. With every one of its kind filled, the
		/// first of its kind is taken again
		/// </summary>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <param name="taken">The professions the city's other vikings of its kind have, the Jarl left out</param>
		/// <returns>The profession</returns>
		internal static Profession Pick(bool npc, List<Profession> taken)
		{
			Profession best = Profession.None;
			float bestShare = 1f;
			Profession first = Profession.None;
			foreach (Slot slot in Slots)
			{
				if (slot.NPC != npc)
				{
					continue;
				}
				if (first == Profession.None)
				{
					first = slot.Profession;
				}
				int have = taken.FindAll((Profession profession) => profession == slot.Profession).Count;
				float share = (float)have / slot.Count;
				if (share < bestShare)
				{
					best = slot.Profession;
					bestShare = share;
				}
			}
			return((best != Profession.None) ? best : first);
		}

		/// <summary>
		/// Finds the profession a city most needs one more of, PC or NPC, for replacing its dead - the lowest NeedTier of
		/// those short of their count, then the one furthest short, by the share of it filled, ties going to the first in
		/// Slots
		/// </summary>
		/// <param name="filled">The profession and kind of each of the city's vikings</param>
		/// <param name="allowed">Which professions may be found, given each one's kind, or null for any</param>
		/// <param name="needed">Set to the profession, with its kind</param>
		/// <returns>False when the city is short of none</returns>
		internal static bool MostNeeded(List<(Profession Profession, bool NPC)> filled, System.Func<Profession, bool, bool> allowed, out Slot needed)
		{
			needed = default(Slot);
			bool found = false;
			float bestShare = 1f;
			int bestTier = int.MaxValue;
			foreach (Slot slot in Slots)
			{
				if (allowed != null && !allowed(slot.Profession, slot.NPC))
				{
					continue;
				}
				int have = filled.FindAll(((Profession Profession, bool NPC) one) => one.Profession == slot.Profession && one.NPC == slot.NPC).Count;
				float share = (float)have / slot.Count;
				int tier = NeedTier(slot.Profession);
				if (share < 1f && (tier < bestTier || (tier == bestTier && share < bestShare)))
				{
					needed = slot;
					found = true;
					bestShare = share;
					bestTier = tier;
				}
			}
			return(found);
		}

		/// <summary>
		/// Picks a new Watch viking's shift - the one with the fewest, the earliest of them
		/// </summary>
		/// <param name="taken">The shifts of the city's other Watch vikings</param>
		/// <returns>The shift</returns>
		internal static Shift PickShift(List<Shift> taken)
		{
			Shift best = Shift.Morning;
			int fewest = int.MaxValue;
			for (int i = 0; i < Shifts; i++)
			{
				Shift shift = (Shift)i;
				int have = taken.FindAll((Shift other) => other == shift).Count;
				if (have < fewest)
				{
					best = shift;
					fewest = have;
				}
			}
			return(best);
		}

		/// <summary>
		/// Lists the profession and kind of each of a city's vikings, those out on its quests too - their own professions,
		/// so one standing in for another counts as its own (see CityStandIns)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="vikings">Its vikings' ZDOs</param>
		/// <returns>The professions and kinds</returns>
		public static List<(Profession Profession, bool NPC)> FilledIn(Village village, List<ZDO> vikings)
		{
			List<(Profession Profession, bool NPC)> filled = vikings.ConvertAll((ZDO zdo) => (OwnOf(zdo), zdo.GetPrefab() == Kriona.Vikings.VikingCore.NPCPrefabHash));
			filled.AddRange(VillageQuests.AwayProfessions(village, vikings));
			return(filled);
		}

		/// <summary>
		/// Gives a city's new viking its profession, and a Watch viking its shift
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The new viking's ZDO</param>
		/// <param name="profession">The profession</param>
		/// <param name="vikings">The city's other vikings' ZDOs</param>
		public static void Assign(Village village, ZDO zdo, Profession profession, List<ZDO> vikings)
		{
			if (profession == Profession.Watch)
			{
				List<Shift> shifts = VillageQuests.AwayShifts(village, vikings);
				foreach (ZDO other in vikings)
				{
					if (other != zdo && OwnOf(other) == Profession.Watch)
					{
						shifts.Add(ShiftOf(other));
					}
				}
				zdo.Set(ShiftKey, (int)PickShift(shifts));
			}
			zdo.Set(ProfessionKey, (int)profession);
		}

		/// <summary>
		/// Reads the profession a viking works at - the one it stands in for (see CityStandIns), or else its own. Its
		/// schedule, chores, foods and quests go by this one, while its home, marriage, gear and place in the city go by
		/// its own (see OwnOf)
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>The profession, or None for a viking that isn't a city's</returns>
		public static Profession Of(ZDO zdo)
		{
			Profession standIn = CityStandIns.Of(zdo);
			return((standIn != Profession.None) ? standIn : OwnOf(zdo));
		}

		/// <summary>
		/// Reads a viking's own profession, whatever it stands in for
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>The profession, or None for a viking that isn't a city's</returns>
		public static Profession OwnOf(ZDO zdo)
		{
			return((zdo != null) ? (Profession)zdo.GetInt(ProfessionKey) : Profession.None);
		}

		/// <summary>
		/// Reads a Watch viking's shift
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>The shift</returns>
		public static Shift ShiftOf(ZDO zdo)
		{
			return((zdo != null) ? (Shift)zdo.GetInt(ShiftKey) : Shift.Morning);
		}

		/// <summary>
		/// Checks whether a profession keeps a shop it minds when there's no work for it - the Baker, Brewer, Chef,
		/// Merchant, Smith and Weaver - rather than the tavern the Tavernkeepers mind
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>True when it does</returns>
		internal static bool KeepsShop(Profession profession)
		{
			switch (profession)
			{
				case Profession.Baker:
				case Profession.Brewer:
				case Profession.Chef:
				case Profession.Merchant:
				case Profession.Smith:
				case Profession.Weaver:
					return(true);
				default:
					return(false);
			}
		}

		/// <summary>
		/// Names a profession for the log and the debug hover
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>Its name, in words</returns>
		internal static string Name(Profession profession)
		{
			switch (profession)
			{
				case Profession.FarmGuard:
					return("Farm Guard");
				case Profession.MaintenanceWorker:
					return("Maintenance Worker");
				default:
					return(profession.ToString());
			}
		}

		/// <summary>
		/// Names a profession for the log after "a", or "an" before a vowel, like "a Chef" or "an Adventurer"
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>Its name, in words, after its article</returns>
		internal static string NameWithArticle(Profession profession)
		{
			string name = Name(profession);
			return(((name.Length > 0 && "aeiouAEIOU".IndexOf(name[0]) >= 0) ? "an " : "a ") + name);
		}
	}
}
