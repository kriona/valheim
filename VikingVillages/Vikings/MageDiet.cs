namespace VikingVillages
{
	/// <summary>
	/// What a food mostly gives - health, more stamina than health, or more eitr than either
	/// </summary>
	internal enum FoodKind
	{
		Health,
		Stamina,
		Eitr
	}

	/// <summary>
	/// What a mage eats (see VikingCore.IsMage) - EitrFoods eitr foods and HealthFoods health food at once, out of the
	/// three foods a viking eats, filling its places with whatever else there is when it can't get those
	/// </summary>
	internal static class MageDiet
	{
		/// <summary>
		/// How many eitr foods and health foods a mage wants to have eaten at once
		/// </summary>
		internal const int EitrFoods = 2;
		internal const int HealthFoods = 1;

		/// <summary>
		/// How many of each eitr food a village keeps for each of its mages
		/// </summary>
		internal const int KeepEach = 2;

		/// <summary>
		/// The rank of a food that only fills a place (see Rank) - any food ranked below it is one the mage wants
		/// </summary>
		internal const int Filler = 2;

		/// <summary>
		/// Works out what kind of food one is from what it gives (see FoodKind), so a food giving as much eitr as health,
		/// like a magecap, is a health food
		/// </summary>
		/// <param name="health">Its health</param>
		/// <param name="stamina">Its stamina</param>
		/// <param name="eitr">Its eitr</param>
		/// <returns>The kind</returns>
		internal static FoodKind KindOf(float health, float stamina, float eitr)
		{
			if (eitr > health && eitr > stamina)
			{
				return(FoodKind.Eitr);
			}
			return(VikingFood.IsStamina(health, stamina) ? FoodKind.Stamina : FoodKind.Health);
		}

		/// <summary>
		/// Ranks a food by how much a mage wants it now, from 0 for the most - an eitr food while it has eaten fewer than
		/// EitrFoods others, then a health food while it has eaten fewer than HealthFoods others, or the other way around
		/// when it's wounded, since a health food heals it faster. After those comes any food but another eitr food (see
		/// Filler), and last another eitr food
		/// </summary>
		/// <param name="kind">The food's kind</param>
		/// <param name="eitrOthers">How many other eitr foods it has eaten that still last</param>
		/// <param name="healthOthers">How many other health foods it has eaten that still last</param>
		/// <param name="wounded">Whether it's eating for its wounds</param>
		/// <returns>The rank</returns>
		internal static int Rank(FoodKind kind, int eitrOthers, int healthOthers, bool wounded)
		{
			if (kind == FoodKind.Eitr)
			{
				return((eitrOthers < EitrFoods) ? (wounded ? 1 : 0) : Filler + 1);
			}
			if (kind == FoodKind.Health && healthOthers < HealthFoods)
			{
				return(wounded ? 0 : 1);
			}
			return(Filler);
		}

		/// <summary>
		/// Works out how many of an eitr food a village keeps in its chests before its vikings stop making more of it -
		/// KeepEach for each of its mages, so a village without any makes none
		/// </summary>
		/// <param name="mages">How many mages the village has</param>
		/// <returns>How many</returns>
		internal static int Keep(int mages)
		{
			return(KeepEach * System.Math.Max(0, mages));
		}
	}
}
