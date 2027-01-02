namespace VikingVillages
{
	/// <summary>
	/// What an Ashlands city keeps of the plants and sap its cooks make its mages' food and feasts from (see
	/// ASHLANDS_CITIES.md's What the City Needs a Day) - the sap, magecaps and jotun puffs only the Mistlands have, 6 days
	/// of each so that two missed visits from a Mistlands trader leave enough, and the fiddleheads and smoke puffs its
	/// Foragers pick, a week or so of each
	/// </summary>
	internal static class AshlandsSupplies
	{
		/// <summary>
		/// The asksvin hides a city's hunts bring home, which it sells
		/// </summary>
		internal const string AsksvinHide = "AskHide";

		/// <summary>
		/// How much of each the Cookhouse keeps
		/// </summary>
		internal const int SapKept = 200;
		internal const int MagecapsKept = 60;
		internal const int JotunPuffsKept = 24;
		internal const int FiddleheadsKept = 200;
		internal const int SmokePuffsKept = 100;
	}
}
