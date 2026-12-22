using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A wandering merchant at a city low on food, leaving it a gift of food once a visit - a stack of each of 2 foods,
	/// each in the nearest chest with room for it (see FoodGiftJob and GiftFoodsOf)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// On a wandering merchant, whether it has left its gift of food for the city
		/// </summary>
		private static readonly int FoodGiftKey = "kriona.VikingVillages.foodGift".GetStableHashCode();

		/// <summary>
		/// The foods a merchant who came by road leaves, a stack of each
		/// </summary>
		internal static readonly string[] GiftFoods = { "Bread", "CookedLoxMeat" };

		/// <summary>
		/// How many foods a merchant who came through the city's portal hub leaves, a stack of each
		/// </summary>
		private const int PortalGiftFoods = 2;

		/// <summary>
		/// Gets the foods a merchant leaves as its gift - one who came by road the city's bread and cooked lox meat, and
		/// one who came through the city's portal hub from an easier biome the foods with the most health of those it sells
		/// (see VikingFood.StrongestOrder), or the road's when it sells none
		/// </summary>
		/// <returns>The foods' prefab names</returns>
		private string[] GiftFoodsOf()
		{
			if (!CamePortal())
			{
				return(GiftFoods);
			}
			List<TraderTrade.Ware> foods = TraderTrade.WaresOf(nview.GetZDO()).FindAll((TraderTrade.Ware ware) => !ware.BuyOnly && VikingFood.IsFood(ware.Item));
			if (foods.Count == 0)
			{
				return(GiftFoods);
			}
			foods.Sort((TraderTrade.Ware a, TraderTrade.Ware b) => VikingFood.StrongestOrder(a.Item.m_shared.m_food, a.Item.m_shared.m_foodRegen, b.Item.m_shared.m_food, b.Item.m_shared.m_foodRegen));
			List<string> best = new List<string>();
			for (int i = 0; i < foods.Count && best.Count < PortalGiftFoods; i++)
			{
				best.Add(foods[i].Prefab);
			}
			return(best.ToArray());
		}

		/// <summary>
		/// Finds a wandering merchant's gift of food for a city low on food, once a visit
		/// </summary>
		/// <returns>The job, or null when it has none to leave</returns>
		private Job FindFoodGiftWork()
		{
			if (!IsMerchant() || !CityGuest() || nview.GetZDO().GetBool(FoodGiftKey) || !CityLowOnFood())
			{
				return(null);
			}
			return(new FoodGiftJob(this));
		}

		/// <summary>
		/// The merchant leaving its gift - walking to the nearest chest with room for each food in turn and putting a stack
		/// of it there, or what fits, saying as it puts the first that it's sorry for the city's hard times, or on the
		/// Harvest Festival's day, that it's for the festival
		/// </summary>
		private class FoodGiftJob : Job
		{
			private readonly string[] foods;
			private int food;
			private Container chest;
			private float actAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The merchant's life</param>
			public FoodGiftJob(VillageLife owner) : base(owner)
			{
				foods = owner.GiftFoodsOf();
			}

			/// <summary>
			/// Picks the chest for the first food
			/// </summary>
			public override void Begin()
			{
				chest = ChestFor(foods[food]);
			}

			/// <summary>
			/// Finds the nearest chest with room for a food - the chest keeping it, or for the city's backup food (see
			/// CityFood.BackupFood) the Cookhouse's pantry or the Storage Hall's chests past it
			/// </summary>
			/// <param name="prefab">The food's prefab name</param>
			/// <returns>The chest, or null when none has room</returns>
			private Container ChestFor(string prefab)
			{
				List<Container> chests = life.UsableChests().FindAll((Container candidate) => CityChests.KeepsOf(candidate) != null && RoleRoomIn(candidate, prefab) > 0);
				ItemDrop.ItemData sample = ItemOf(prefab);
				List<Container> main = chests.FindAll((Container candidate) => sample != null && !CityChests.RanksLast(CityChests.KeepsOf(candidate), sample));
				return(life.Nearest((main.Count > 0) ? main : chests));
			}

			/// <summary>
			/// Works out how many more of a food a chest takes
			/// </summary>
			/// <param name="store">The chest</param>
			/// <param name="prefab">The food's prefab name</param>
			/// <returns>How many</returns>
			private static int RoleRoomIn(Container store, string prefab)
			{
				ItemDrop.ItemData sample = ItemOf(prefab);
				return((sample != null) ? CityChests.RoomIn(CityChests.KeepsOf(store), store, sample) : 0);
			}

			/// <summary>
			/// Walks to each food's chest and puts the food there
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has left both, or has nowhere to</returns>
			public override bool Tick(float dt)
			{
				while (chest == null)
				{
					food++;
					if (food >= foods.Length)
					{
						life.nview.GetZDO().Set(FoodGiftKey, true);
						return(true);
					}
					chest = ChestFor(foods[food]);
				}
				if (actAt >= 0f)
				{
					if (Time.time < actAt)
					{
						return(false);
					}
					Give();
					actAt = -1f;
					chest = null;
					return(false);
				}
				if (!life.AtChest(chest))
				{
					life.GoToChest(dt, chest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						chest = null;
					}
					return(false);
				}
				life.Face(chest.transform.position);
				VikingPoses.Interact(life.humanoid);
				life.ShowChestOpen(chest);
				actAt = Time.time + ReachTime;
				return(false);
			}

			/// <summary>
			/// Puts a stack of the food in the chest, or what fits
			/// </summary>
			private void Give()
			{
				if (!life.OpenChest(chest))
				{
					return;
				}
				string prefab = foods[food];
				ItemDrop.ItemData gift = ItemOf(prefab);
				if (gift == null)
				{
					return;
				}
				gift.m_stack = Mathf.Min(gift.m_shared.m_maxStackSize, RoleRoomIn(chest, prefab));
				if (gift.m_stack <= 0 || !chest.GetInventory().AddItem(gift))
				{
					return;
				}
				bool festival = (CityCelebration.Of(life.village) == CityCelebration.Stage.Harvest);
				if (food == 0)
				{
					VikingSpeech.Say(life.humanoid, LineMemory.ChooseFor(life.humanoid, (festival ? FestivalSpeech.TraderGift : MerchantSpeech.FoodGift)), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				}
				Plugin.Log.LogInfo("City: " + life.LogName() + " leaves " + gift.m_stack + " " + prefab + " for " + VillageNames.Get(life.village) + ", low on food" + (festival ? ", for the festival" : ""));
				if (festival)
				{
					TestLog.Count("City celebrations", "trader's gift of " + prefab);
				}
				TestLog.Count("City", "Trader's gift of food to a city low on food: " + prefab, gift.m_stack);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Leaving a gift of food for the city");
			}
		}
	}
}
