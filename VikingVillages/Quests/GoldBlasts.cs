namespace VikingVillages
{
	/// <summary>
	/// How many ember charges blasting gold takes - the petrified gammeltrolls of the Deep North stand above any pickaxe's
	/// tier, so the vikings blow them apart the way a player can, each charge breaking every hit area within its reach
	/// </summary>
	/// <remarks>
	/// The hit areas each charge breaks were measured from the game's goldvein_frac, the 102 hit areas a gold vein
	/// splits into: the first charge splits the standing vein and breaks none of them, then each one after is set where
	/// it breaks the most of what's left within the ember charge's 3 meter reach - 71, then 21, then the last 10 (see
	/// MineRock5.Damage, which damages every hit area within a blast's radius)
	/// </remarks>
	internal static class GoldBlasts
	{
		/// <summary>
		/// The prefab a gold vein splits into, whose hit areas drop the petrified tissue
		/// </summary>
		internal const string VeinPieces = "goldvein_frac";

		/// <summary>
		/// The hit areas each charge on a vein breaks, in turn
		/// </summary>
		internal static readonly int[] AreasPerCharge = { 0, 71, 21, 10 };

		/// <summary>
		/// How many charges break a whole vein
		/// </summary>
		internal const int ChargesPerVein = 4;

		/// <summary>
		/// How much petrified tissue a hit area drops on average, when the game's vein can't be read - 2 to 3 drops, each
		/// one in three petrified tissue and the rest stone
		/// </summary>
		internal const float DefaultTissuePerArea = 2.5f / 3f;

		/// <summary>
		/// How far a count worked out from a fraction can fall short of a whole number and still be it, so 102 hit areas
		/// at 2.5 / 3 each come to 85, not 84.99999
		/// </summary>
		private const double Rounding = 0.0001;

		/// <summary>
		/// Works out how many charges it takes to break enough hit areas for so much petrified tissue - a vein at a time,
		/// each starting with the charge that splits it - using no more than there are
		/// </summary>
		/// <param name="tissue">How much petrified tissue is wanted</param>
		/// <param name="perArea">How much a hit area drops on average</param>
		/// <param name="most">The most charges there are</param>
		/// <param name="areas">Set to how many hit areas they break</param>
		/// <returns>How many charges</returns>
		internal static int ChargesFor(int tissue, float perArea, int most, out int areas)
		{
			areas = 0;
			int charges = 0;
			if (tissue <= 0 || perArea <= 0f)
			{
				return(0);
			}
			while (charges < most && (double)areas * perArea + Rounding < tissue)
			{
				areas += AreasPerCharge[charges % AreasPerCharge.Length];
				charges++;
			}
			return(charges);
		}

		/// <summary>
		/// Works out how much petrified tissue a blast brings home - what the hit areas it broke drop, but no more than
		/// was wanted, which is all they have room to carry
		/// </summary>
		/// <param name="tissue">How much was wanted</param>
		/// <param name="perArea">How much a hit area drops on average</param>
		/// <param name="areas">How many hit areas were broken</param>
		/// <returns>How much</returns>
		internal static int TissueFrom(int tissue, float perArea, int areas)
		{
			return(System.Math.Max(0, System.Math.Min(tissue, (int)System.Math.Floor((double)areas * perArea + Rounding))));
		}
	}
}
