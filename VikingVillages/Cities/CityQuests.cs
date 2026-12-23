namespace VikingVillages
{
	/// <summary>
	/// Who goes on each of a city's quests, by profession (see CITIES.md's Quests) - the Hunters hunt, the Woodcutters
	/// chop trees, the Foragers forage and find bees, the Merchant trades with an Adventurer along, the Foragers and the
	/// Jarl buy their own pockets, and the Adventurers go on the rest, every one of them on a quest that takes extra
	/// Vikings. A Viking who took up another profession for the day goes on its quests too, and while food is very low the
	/// Adventurers hunt with the Hunters
	/// </summary>
	internal static class CityQuests
	{
		private static readonly CityProfessions.Profession[] Hunters = { CityProfessions.Profession.Hunter };
		private static readonly CityProfessions.Profession[] Woodcutters = { CityProfessions.Profession.Woodcutter };
		private static readonly CityProfessions.Profession[] Foragers = { CityProfessions.Profession.Forager };
		private static readonly CityProfessions.Profession[] Traders = { CityProfessions.Profession.Merchant, CityProfessions.Profession.Adventurer };
		private static readonly CityProfessions.Profession[] WiderPockets = { CityProfessions.Profession.Forager, CityProfessions.Profession.Jarl, CityProfessions.Profession.Adventurer };
		private static readonly CityProfessions.Profession[] DeeperPockets = { CityProfessions.Profession.Forager, CityProfessions.Profession.Adventurer };
		private static readonly CityProfessions.Profession[] Adventurers = { CityProfessions.Profession.Adventurer };

		/// <summary>
		/// Gets the professions that go on a city's quest
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>The professions</returns>
		private static CityProfessions.Profession[] Goers(QuestKind kind)
		{
			switch (kind)
			{
				case QuestKind.Hunt:
					return(Hunters);
				case QuestKind.ChopTrees:
					return(Woodcutters);
				case QuestKind.Forage:
				case QuestKind.FindBees:
					return(Foragers);
				case QuestKind.SellTreasure:
				case QuestKind.BuyCirclet:
				case QuestKind.BuyBelt:
				case QuestKind.BuyBarrelHoops:
				case QuestKind.BuyYmirFlesh:
				case QuestKind.BuyFireworks:
				case QuestKind.TradeFood:
				case QuestKind.BuyBarley:
				case QuestKind.SellExcess:
					return(Traders);
				case QuestKind.BuyWiderPockets:
					return(WiderPockets);
				case QuestKind.BuyDeeperPockets:
					return(DeeperPockets);
				default:
					return(Adventurers);
			}
		}

		/// <summary>
		/// Checks whether a city's quest waits while its food is low (see CityFood), keeping the coins it would spend for
		/// food - buying pockets, circlets, belts, barrel hoops or Ymir flesh from Haldor. A celebration's fireworks still
		/// go
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>True when it waits</returns>
		internal static bool WaitsForFood(QuestKind kind)
		{
			switch (kind)
			{
				case QuestKind.BuyWiderPockets:
				case QuestKind.BuyDeeperPockets:
				case QuestKind.BuyCirclet:
				case QuestKind.BuyBelt:
				case QuestKind.BuyBarrelHoops:
				case QuestKind.BuyYmirFlesh:
					return(true);
				default:
					return(false);
			}
		}

		/// <summary>
		/// Checks whether a Viking of a profession goes on a city's quest
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="profession">The Viking's profession</param>
		/// <returns>True when they do</returns>
		internal static bool Goes(QuestKind kind, CityProfessions.Profession profession)
		{
			return(System.Array.IndexOf(Goers(kind), profession) >= 0);
		}

		/// <summary>
		/// Checks whether a Viking goes on a city's quest - one of their own profession's, or of the one they took up for
		/// the day (see CityDayWork)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="own">Their own profession</param>
		/// <param name="day">The profession they took up for the day, or None</param>
		/// <returns>True when they do</returns>
		internal static bool Goes(QuestKind kind, CityProfessions.Profession own, CityProfessions.Profession day)
		{
			return(Goes(kind, own) || (day != CityProfessions.Profession.None && Goes(kind, day)));
		}

		/// <summary>
		/// Checks whether a Viking goes on a city's quest (see Goes) - while its food is very low, one who took up Hunter
		/// or Farmer for the day goes only on that profession's quests, so the food work keeps them - and one who took up
		/// Hunter also on their own profession's trip for barley, which the fields can't be replanted without
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="own">Their own profession</param>
		/// <param name="day">The profession they took up for the day, or None</param>
		/// <param name="veryLow">True when the city's food is very low</param>
		/// <returns>True when they do</returns>
		internal static bool Goes(QuestKind kind, CityProfessions.Profession own, CityProfessions.Profession day, bool veryLow)
		{
			if (veryLow && (day == CityProfessions.Profession.Hunter || day == CityProfessions.Profession.Farmer))
			{
				return(Goes(kind, day) || (day == CityProfessions.Profession.Hunter && kind == QuestKind.BuyBarley && Goes(kind, own)));
			}
			return(Goes(kind, own, day));
		}

		/// <summary>
		/// Checks whether a Viking joins a city's hunt for lox meat before taking up Hunter for the day - an Adventurer
		/// who has taken up nothing that day, while the city's food is very low and it isn't shorter of what the fields
		/// grow. Hunts are picked overnight and set out before the Adventurers' work time starts
		/// </summary>
		/// <param name="own">Their own profession</param>
		/// <param name="day">The profession they took up for the day, or None</param>
		/// <param name="veryLow">True when the city's food is very low</param>
		/// <param name="farmFirst">True when the city is shorter of onions or barley than of lox meat (see
		/// CityNeeds.FarmFirst)</param>
		/// <returns>True when they do</returns>
		internal static bool JoinsFoodHunt(CityProfessions.Profession own, CityProfessions.Profession day, bool veryLow, bool farmFirst)
		{
			return(veryLow && !farmFirst && own == CityProfessions.Profession.Adventurer && day == CityProfessions.Profession.None);
		}

		/// <summary>
		/// Counts how many of a city's Vikings have a profession that goes on a quest, so it needs no more of them than
		/// that (see QuestRules.GroupSize) - its one Woodcutter chopping trees alone
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>How many</returns>
		internal static int Staffed(QuestKind kind)
		{
			int count = 0;
			foreach (CityProfessions.Slot slot in CityProfessions.Slots)
			{
				if (Goes(kind, slot.Profession))
				{
					count += slot.Count;
				}
			}
			return(count);
		}
	}
}
