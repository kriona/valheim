namespace VikingVillages
{
	/// <summary>
	/// Who goes on each of a city's quests, by profession (see CITIES.md's Quests) - the Hunters hunt, the Woodcutters
	/// chop trees, the Foragers forage and find bees, the Merchant trades with an Adventurer along, the Foragers and the
	/// Jarl buy their own pockets, and the Adventurers go on the rest
	/// </summary>
	internal static class CityQuests
	{
		/// <summary>
		/// Checks whether a Viking of a profession goes on a city's quest
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="profession">The Viking's profession</param>
		/// <returns>True when they do</returns>
		internal static bool Goes(QuestKind kind, CityProfessions.Profession profession)
		{
			switch (kind)
			{
				case QuestKind.Hunt:
					return(profession == CityProfessions.Profession.Hunter);
				case QuestKind.ChopTrees:
					return(profession == CityProfessions.Profession.Woodcutter);
				case QuestKind.Forage:
				case QuestKind.FindBees:
					return(profession == CityProfessions.Profession.Forager);
				case QuestKind.SellTreasure:
				case QuestKind.BuyCirclet:
				case QuestKind.BuyBelt:
				case QuestKind.BuyBarrelHoops:
				case QuestKind.BuyYmirFlesh:
				case QuestKind.TradeFood:
					return(profession == CityProfessions.Profession.Merchant || profession == CityProfessions.Profession.Adventurer);
				case QuestKind.BuyWiderPockets:
					return(profession == CityProfessions.Profession.Forager || profession == CityProfessions.Profession.Jarl || profession == CityProfessions.Profession.Adventurer);
				case QuestKind.BuyDeeperPockets:
					return(profession == CityProfessions.Profession.Forager || profession == CityProfessions.Profession.Adventurer);
				default:
					return(profession == CityProfessions.Profession.Adventurer);
			}
		}
	}
}
