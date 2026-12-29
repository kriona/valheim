using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The professions of a city's vikings, of which each kind of city has its own number (see CityKind.Slots and
	/// PLAINS_CITIES.md's Population), and which each new viking takes - the Jarl first, then for a PC or NPC viking the
	/// profession of its kind furthest short of its count, so they fill up together as the city moves in, while one
	/// replacing one who died takes the profession most needed and its kind (see CityFolk.Next). In a harbor, each
	/// place is a Viking's or a Dvergr's too, so its peoples keep their share of each profession. A Watch viking also
	/// takes the watch shift with the fewest. The professions other mods add have numbers past the city's own (see
	/// AddedProfessions), so a list by profession has no place for them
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
		/// What a city's viking is there - its profession, whether it's an NPC viking and whether it's a Dvergr
		/// </summary>
		internal struct Role
		{
			public Profession Profession;
			public bool NPC;
			public bool Dvergr;

			/// <summary>
			/// Makes the role of a Viking rather than a Dvergr
			/// </summary>
			/// <param name="viking">Its profession and whether it's an NPC viking</param>
			public static implicit operator Role((Profession Profession, bool NPC) viking)
			{
				return(new Role { Profession = viking.Profession, NPC = viking.NPC });
			}
		}

		/// <summary>
		/// How many of a profession a city has, of PC or NPC vikings, who are Vikings or Dvergr
		/// </summary>
		internal struct Slot
		{
			public Profession Profession;
			public bool NPC;
			public bool Dvergr;
			public int Count;

			/// <summary>
			/// What one of them is
			/// </summary>
			public Role Role
			{
				get { return(new Role { Profession = Profession, NPC = NPC, Dvergr = Dvergr }); }
			}
		}

		/// <summary>
		/// What picking a new Watch viking's shift needs to know of one of the others - its shift, and whether it's a
		/// Dvergr and a mage
		/// </summary>
		internal struct Watcher
		{
			public Shift Shift;
			public bool Dvergr;
			public bool Mage;
		}

		/// <summary>
		/// How many watch shifts there are
		/// </summary>
		internal const int Shifts = 4;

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
		/// Picks what one of a city's first vikings besides its Jarl is - of those it may be, the one furthest short of its
		/// count, by the share of it filled, ties going to the first in Slots. With every one of them filled, the first of
		/// them is taken again
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="filled">What each of the city's other vikings is</param>
		/// <param name="allowed">Which it may be</param>
		/// <returns>What it is, with the profession None when it may be nothing the city has</returns>
		internal static Role Pick(CityKind city, List<Role> filled, System.Predicate<Role> allowed)
		{
			Role best = default(Role);
			float bestShare = 1f;
			Role first = default(Role);
			foreach (Slot slot in city.Slots)
			{
				if (!allowed(slot.Role))
				{
					continue;
				}
				if (first.Profession == Profession.None)
				{
					first = slot.Role;
				}
				float share = (float)city.CountIn(slot, filled) / slot.Count;
				if (share < bestShare)
				{
					best = slot.Role;
					bestShare = share;
				}
			}
			return((best.Profession != Profession.None) ? best : first);
		}

		/// <summary>
		/// Finds the profession a city most needs one more of, PC or NPC, for replacing its dead - the lowest NeedTier of
		/// those short of their count, then the one furthest short, by the share of it filled, ties going to the first in
		/// Slots
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="filled">What each of the city's vikings is</param>
		/// <param name="allowed">Which may be found, or null for any</param>
		/// <param name="needed">Set to the profession, with its kind and people</param>
		/// <returns>False when the city is short of none</returns>
		internal static bool MostNeeded(CityKind city, List<Role> filled, System.Predicate<Role> allowed, out Slot needed)
		{
			needed = default(Slot);
			bool found = false;
			float bestShare = 1f;
			int bestTier = int.MaxValue;
			foreach (Slot slot in city.Slots)
			{
				if (allowed != null && !allowed(slot.Role))
				{
					continue;
				}
				float share = (float)city.CountIn(slot, filled) / slot.Count;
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
		/// Picks a new Watch viking's shift - the one with the fewest, then the one with the fewest of its people, then
		/// the earliest. A mage takes one short of a viking with no mage first, and anyone else leaves those for a mage
		/// when another shift has as few
		/// </summary>
		/// <param name="others">The city's other Watch vikings</param>
		/// <param name="dvergr">Whether the new one is one of a harbor's Dvergr</param>
		/// <param name="mage">Whether it's a mage, or a first Dvergr who becomes one where there's none (see BecomesMage)</param>
		/// <param name="perShift">How many keep each shift</param>
		/// <returns>The shift</returns>
		internal static Shift PickShift(List<Watcher> others, bool dvergr, bool mage, int perShift)
		{
			Shift best = Shift.Morning;
			(bool Later, int Have, bool Leaves, int People) fewest = (true, int.MaxValue, true, int.MaxValue);
			for (int i = 0; i < Shifts; i++)
			{
				Shift shift = (Shift)i;
				List<Watcher> on = others.FindAll((Watcher other) => other.Shift == shift);
				bool lacksMage = LacksMage(others, shift);
				bool later = (mage && !(lacksMage && on.Count < perShift));
				(bool Later, int Have, bool Leaves, int People) score = (later, on.Count, !mage && lacksMage, on.FindAll((Watcher other) => other.Dvergr == dvergr).Count);
				if (score.CompareTo(fewest) < 0)
				{
					best = shift;
					fewest = score;
				}
			}
			return(best);
		}

		/// <summary>
		/// Checks whether a watch shift has no mage
		/// </summary>
		/// <param name="others">The city's Watch vikings</param>
		/// <param name="shift">The shift</param>
		/// <returns>True when it has none</returns>
		internal static bool LacksMage(List<Watcher> others, Shift shift)
		{
			return(!others.Exists((Watcher other) => other.Shift == shift && other.Mage));
		}

		/// <summary>
		/// Works out whether a harbor's new Watch viking is a mage, so each shift has at least one - one of its first Dvergr
		/// when its shift has none, and anyone else when it was picked to be one or takes its shift's last place with none
		/// there
		/// </summary>
		/// <param name="others">The city's other Watch vikings</param>
		/// <param name="shift">The new one's shift</param>
		/// <param name="firstDvergr">Whether it's one of the Dvergr the harbor starts with</param>
		/// <param name="picked">Whether it was picked to be a mage (see Assign)</param>
		/// <param name="perShift">How many keep each shift</param>
		/// <returns>True when it is</returns>
		internal static bool BecomesMage(List<Watcher> others, Shift shift, bool firstDvergr, bool picked, int perShift)
		{
			bool lacksMage = LacksMage(others, shift);
			if (firstDvergr)
			{
				return(lacksMage);
			}
			return(picked || (lacksMage && others.FindAll((Watcher other) => other.Shift == shift).Count >= perShift - 1));
		}

		/// <summary>
		/// Reads what a city's viking is there, by its own profession
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>What it is</returns>
		public static Role RoleOf(ZDO zdo)
		{
			return(new Role { Profession = OwnOf(zdo), NPC = VikingCore.IsNPCPrefab(zdo.GetPrefab()), Dvergr = PCDvergr.Is(zdo) });
		}

		/// <summary>
		/// Lists what each of a city's vikings is, those out on its quests too - by their own professions, so one standing
		/// in for another counts as its own (see CityStandIns)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="vikings">Its vikings' ZDOs</param>
		/// <returns>What each is</returns>
		public static List<Role> FilledIn(Village village, List<ZDO> vikings)
		{
			List<Role> filled = vikings.ConvertAll(RoleOf);
			filled.AddRange(VillageQuests.AwayProfessions(village, vikings));
			return(filled);
		}

		/// <summary>
		/// Gives a city's new viking its profession, and a Watch viking its shift. In a city of a biome with mages, one of
		/// a profession with mages may become one along with it, but never one marked to bring the city a bow. One of the
		/// city's first Vikings is picked to be one by VikingGear.PCMage's odds, and one replacing one who died when that
		/// was a mage (see CityMages), and the Watch has one on each shift too (see BecomesMage)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The new viking's ZDO</param>
		/// <param name="profession">The profession</param>
		/// <param name="vikings">The city's other vikings' ZDOs</param>
		/// <param name="mayBeMage">Whether it may become a mage, its gear not rolled yet</param>
		public static void Assign(Village village, ZDO zdo, Profession profession, List<ZDO> vikings, bool mayBeMage)
		{
			CityKind city = CityKind.Of(village);
			List<ZDO> others = vikings.FindAll((ZDO other) => other != zdo);
			bool dvergr = (city.HasDvergr && PCDvergr.Is(zdo));
			bool mages = VikingGear.HasMages(city.Biome);
			bool mayBecome = (mages && mayBeMage && !zdo.GetBool(VikingCore.NeedsRangedKey) && CityGear.MayBeMage(profession) && (!dvergr || profession == Profession.Watch));
			bool first = !village.Zdo.GetBool(VillageRespawn.PopulatedKey);
			bool firstDvergr = (dvergr && first);
			bool becomes = (mayBecome && (first ? (!dvergr && VikingGear.PCMage(city.Biome, UnityEngine.Random.value)) : CityMages.Replaces(village, others, profession, dvergr)));
			if (profession == Profession.Watch)
			{
				List<Watcher> watch = VillageQuests.WatchAway(village, vikings);
				foreach (ZDO other in others)
				{
					if (OwnOf(other) == Profession.Watch)
					{
						watch.Add(new Watcher { Shift = ShiftOf(other), Dvergr = PCDvergr.Is(other), Mage = VikingCore.IsMage(other) });
					}
				}
				// One from outside the city may be a mage already
				bool mage = (becomes || (mayBecome && firstDvergr) || (mages && VikingCore.IsMage(zdo)));
				Shift shift = PickShift(watch, dvergr, mage, city.PerShift);
				zdo.Set(ShiftKey, (int)shift);
				becomes = (mayBecome && BecomesMage(watch, shift, firstDvergr, becomes, city.PerShift));
			}
			if (becomes && dvergr)
			{
				zdo.Set(PCDvergrMage.Key, PCDvergrMage.Pick(UnityEngine.Random.value));
			}
			else if (becomes)
			{
				zdo.Set(VikingCore.BecomesMageKey, true);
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
		/// Reads one of the city's own professions from its name, whatever its case and with or without spaces - so
		/// "farm guard" and "FarmGuard" both read as the Farm Guard
		/// </summary>
		/// <param name="name">The name</param>
		/// <param name="profession">Set to the profession, or None</param>
		/// <returns>True when it names one</returns>
		internal static bool TryOwn(string name, out Profession profession)
		{
			string joined = AddedProfessions.Joined(name);
			foreach (Profession each in System.Enum.GetValues(typeof(Profession)))
			{
				if (each != Profession.None && string.Equals(each.ToString(), joined, System.StringComparison.OrdinalIgnoreCase))
				{
					profession = each;
					return(true);
				}
			}
			profession = Profession.None;
			return(false);
		}

		/// <summary>
		/// What an added profession is called without its mod
		/// </summary>
		internal const string UnknownName = "Townsfolk";

		/// <summary>
		/// Names a profession, for the mark after its vikings' names, the log and the debug hover
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>Its name, in words - UnknownName for an added one whose mod is gone</returns>
		internal static string Name(Profession profession)
		{
			if (AddedProfessions.IsAdded(profession))
			{
				return(AddedProfessions.All.Of(profession)?.Name ?? UnknownName);
			}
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
