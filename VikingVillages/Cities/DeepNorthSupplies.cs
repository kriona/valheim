namespace VikingVillages
{
	/// <summary>
	/// What a Deep North city keeps of the crops its farm in the Meadows grows, and the hides and sinew its hunts bring home
	/// (see DEEP_NORTH_CITIES.md's What the City Needs a Day)
	/// </summary>
	internal static class DeepNorthSupplies
	{
		/// <summary>
		/// What its moose and seals give beside the meat and blubber, which it sells
		/// </summary>
		internal const string MooseHide = "MooseHide";
		internal const string MooseSinew = "MooseSinew";
		internal const string SealPelt = "SealHide";

		/// <summary>
		/// How much of each crop it keeps for its cooks, about 6 days of each, the oats counting those ground into flour
		/// </summary>
		internal const int PoteitrKept = 200;
		internal const int OatsKept = 150;
		internal const int KaleKept = 120;
	}
}
