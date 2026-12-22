using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The professions of a city's vikings, how many of each kind it has (see CITIES.md's Population), and which each
	/// new viking takes - the Jarl first, then for a PC or NPC viking the profession of its kind furthest short of its
	/// count, so they fill up together as the city moves in. A Watch viking also takes the watch shift with the fewest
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
			new Slot { Profession = Profession.Hunter, NPC = false, Count = 17 },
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
		/// Picks the profession of a city's next new viking besides its Jarl - of its kind, the one furthest short of its
		/// count, by the share of it filled, ties going to the first in Slots, or when it's replacing one who died, the
		/// most needed of those short first (see NeedTier). With every one of its kind filled, the first of its kind is
		/// taken again
		/// </summary>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <param name="taken">The professions the city's other vikings of its kind have, the Jarl left out</param>
		/// <param name="replacing">Whether it's replacing one who died, rather than one of the city's first</param>
		/// <param name="allowed">Which professions it may take, or null for any</param>
		/// <returns>The profession</returns>
		internal static Profession Pick(bool npc, List<Profession> taken, bool replacing = false, System.Predicate<Profession> allowed = null)
		{
			Profession best = Profession.None;
			float bestShare = 1f;
			int bestTier = int.MaxValue;
			Profession first = Profession.None;
			foreach (Slot slot in Slots)
			{
				if (slot.NPC != npc || (allowed != null && !allowed(slot.Profession)))
				{
					continue;
				}
				if (first == Profession.None)
				{
					first = slot.Profession;
				}
				int have = taken.FindAll((Profession profession) => profession == slot.Profession).Count;
				float share = (float)have / slot.Count;
				int tier = (replacing ? NeedTier(slot.Profession) : 0);
				if (share < 1f && (tier < bestTier || (tier == bestTier && share < bestShare)))
				{
					best = slot.Profession;
					bestShare = share;
					bestTier = tier;
				}
			}
			return((best != Profession.None) ? best : first);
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
		/// Checks whether a city is short of any profession among some, for its vikings of a kind
		/// </summary>
		/// <param name="npc">Whether it's the NPC vikings' professions</param>
		/// <param name="taken">The professions the city's vikings of that kind have, the Jarl left out</param>
		/// <param name="allowed">Which professions to look at</param>
		/// <returns>True when it's short of one</returns>
		internal static bool ShortOf(bool npc, List<Profession> taken, System.Predicate<Profession> allowed)
		{
			foreach (Slot slot in Slots)
			{
				if (slot.NPC == npc && allowed(slot.Profession) && taken.FindAll((Profession profession) => profession == slot.Profession).Count < slot.Count)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Lists the own professions a city's vikings of a kind have, the Jarl left out, so one standing in for another
		/// counts as its own (see CityStandIns)
		/// </summary>
		/// <param name="npc">Whether it's the NPC vikings'</param>
		/// <param name="vikings">The city's vikings' ZDOs</param>
		/// <param name="except">A viking to leave out, or null</param>
		/// <returns>The professions</returns>
		public static List<Profession> TakenBy(bool npc, List<ZDO> vikings, ZDO except)
		{
			List<Profession> taken = new List<Profession>();
			foreach (ZDO other in vikings)
			{
				Profession theirs = OwnOf(other);
				if (other != except && theirs != Profession.Jarl && (other.GetPrefab() == Kriona.Vikings.VikingCore.NPCPrefabHash) == npc)
				{
					taken.Add(theirs);
				}
			}
			return(taken);
		}

		/// <summary>
		/// Gives a city's new viking its profession, and a Watch viking its shift
		/// </summary>
		/// <param name="zdo">The new viking's ZDO</param>
		/// <param name="jarl">Whether it's the Jarl</param>
		/// <param name="vikings">The city's other vikings' ZDOs</param>
		/// <param name="replacing">Whether it's replacing one who died, rather than one of the city's first</param>
		/// <param name="allowed">Which professions it may take, or null for any</param>
		/// <returns>The profession</returns>
		public static Profession Assign(ZDO zdo, bool jarl, List<ZDO> vikings, bool replacing, System.Predicate<Profession> allowed = null)
		{
			Profession profession = Profession.Jarl;
			if (!jarl)
			{
				bool npc = (zdo.GetPrefab() == Kriona.Vikings.VikingCore.NPCPrefabHash);
				profession = Pick(npc, TakenBy(npc, vikings, zdo), replacing, allowed);
				if (profession == Profession.Watch)
				{
					List<Shift> shifts = new List<Shift>();
					foreach (ZDO other in vikings)
					{
						if (other != zdo && OwnOf(other) == Profession.Watch)
						{
							shifts.Add(ShiftOf(other));
						}
					}
					zdo.Set(ShiftKey, (int)PickShift(shifts));
				}
			}
			zdo.Set(ProfessionKey, (int)profession);
			return(profession);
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
