using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A wandering merchant at a city low on food, giving it all the food they have for sale (see CityBuying.Gifts), each
	/// food in the nearest chest with room for it (see FoodGiftJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How long a trader waits after a round of giving food before they look for room for what's left of it, in
		/// seconds, so they don't walk over with a food or two each time some of it is eaten
		/// </summary>
		internal const float FoodGiftWait = 300f;

		/// <summary>
		/// When the merchant next looks for food to give, in Time.time seconds
		/// </summary>
		private float nextFoodGift;

		/// <summary>
		/// Lists the food a trader gives a city low on food, the strongest first (see VikingFood.StrongestOrder)
		/// </summary>
		/// <param name="trader">The trader's ZDO</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf)</param>
		/// <returns>The foods' prefab names</returns>
		private static List<string> GiftFoodsOf(ZDO trader, CityKind city)
		{
			List<string> foods = CityBuying.Gifts(TraderTrade.StockOf(trader), (string prefab) => VikingFood.IsFood(ItemOf(prefab)), city);
			foods.Sort((string a, string b) =>
			{
				ItemDrop.ItemData.SharedData first = Merchant.ItemData(a).m_shared;
				ItemDrop.ItemData.SharedData second = Merchant.ItemData(b).m_shared;
				return(VikingFood.StrongestOrder(first.m_food, first.m_foodRegen, second.m_food, second.m_foodRegen));
			});
			return(foods);
		}

		/// <summary>
		/// Finds the next food a trader gives a city low on food, and the nearest chest with room for it - the chest
		/// keeping it, or for the city's backup food (see CityFood.BackupFood) the Cookhouse's pantry or the Storage
		/// Hall's chests past it
		/// </summary>
		/// <param name="trader">The trader's ZDO</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf)</param>
		/// <param name="chests">The city's chests the trader may use</param>
		/// <param name="from">Where the trader is</param>
		/// <param name="prefab">Set to the food's prefab name</param>
		/// <param name="chest">Set to the chest</param>
		/// <returns>False when the trader has no food any of the chests has room for</returns>
		internal static bool NextFoodGift(ZDO trader, CityKind city, List<Container> chests, Vector3 from, out string prefab, out Container chest)
		{
			prefab = null;
			chest = null;
			foreach (string food in GiftFoodsOf(trader, city))
			{
				ItemDrop.ItemData sample = ItemOf(food);
				bool nearestLast = false;
				float nearest = float.MaxValue;
				foreach (Container candidate in chests)
				{
					CityChests.Kept[] keeps = CityChests.KeepsOf(candidate);
					if (keeps == null || CityChests.RoomIn(keeps, candidate, sample) <= 0)
					{
						continue;
					}
					bool last = CityChests.RanksLast(keeps, sample);
					float distance = Vector3.Distance(candidate.transform.position, from);
					if (chest == null || (last ? (nearestLast && distance < nearest) : (nearestLast || distance < nearest)))
					{
						chest = candidate;
						nearestLast = last;
						nearest = distance;
					}
				}
				if (chest != null)
				{
					prefab = food;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Puts as much of a trader's food as a chest takes in it, out of what the trader has for sale, on the client that
		/// runs the trader
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="trader">The trader's ZDO</param>
		/// <param name="chest">The chest, brought up to date (see OpenChest)</param>
		/// <param name="prefab">The food's prefab name</param>
		/// <param name="name">The trader's name for the log</param>
		/// <returns>How many it put in</returns>
		internal static int GiveFood(Village village, ZDO trader, Container chest, string prefab, string name)
		{
			int put = PutInCity(new List<Container> { chest }, prefab, (TraderTrade.StockOf(trader).TryGetValue(prefab, out int has) ? has : 0));
			if (put <= 0)
			{
				return(0);
			}
			TraderTrade.ChangeStock(trader, prefab, -put);
			FoodLedger.In(village, "given by traders", prefab, put);
			bool festival = (CityCelebration.Of(village) == CityCelebration.Stage.Harvest);
			Plugin.Log.LogInfo("City: " + name + " gives " + put + " " + prefab + " to " + VillageNames.Get(village) + ", low on food" + (festival ? ", for the festival" : "") + ((has > put) ? ", keeping " + (has - put) + " the chest had no room for" : ""));
			if (festival)
			{
				TestLog.Count("City celebrations", "trader's gift of " + prefab);
			}
			TestLog.Count("City", "Trader's gift of food to a city low on food: " + prefab, put);
			return(put);
		}

		/// <summary>
		/// Finds a wandering merchant's gift of food for a city low on food, while they have food a chest has room for
		/// </summary>
		/// <returns>The job, or null when they have none to give</returns>
		private Job FindFoodGiftWork()
		{
			if (!IsMerchant() || !CityGuest() || Time.time < nextFoodGift || !CityLowOnFood())
			{
				return(null);
			}
			return(NextFoodGift(nview.GetZDO(), CityKind.BaseOf(village), UsableChests(), transform.position, out string _, out Container _) ? new FoodGiftJob(this) : null);
		}

		/// <summary>
		/// The merchant giving their food - walking to the nearest chest with room for each food in turn and putting all
		/// that fits there, until they have none left or no chest has room, saying as they put the first that they're sorry
		/// for the city's hard times, or on the Harvest Festival's day, that it's for the festival
		/// </summary>
		private class FoodGiftJob : Job
		{
			private string food;
			private Container chest;
			private bool spoken;
			private float actAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The merchant's life</param>
			public FoodGiftJob(VillageLife owner) : base(owner)
			{
			}

			/// <summary>
			/// Walks to each food's chest and puts the food there
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once they have given all they can</returns>
			public override bool Tick(float dt)
			{
				if (chest == null || !life.Usable(chest))
				{
					actAt = -1f;
					if (!NextFoodGift(life.nview.GetZDO(), CityKind.BaseOf(life.village), life.UsableChests(), life.transform.position, out food, out chest))
					{
						life.nextFoodGift = Time.time + FoodGiftWait;
						return(true);
					}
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
						life.Avoid(chest.m_nview);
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
			/// Puts all of the food that fits in the chest, leaving the chest alone for a while when none does
			/// </summary>
			private void Give()
			{
				if (!life.OpenChest(chest) || GiveFood(life.village, life.nview.GetZDO(), chest, food, life.LogName()) <= 0)
				{
					life.Avoid(chest.m_nview);
					return;
				}
				if (!spoken)
				{
					spoken = true;
					bool festival = (CityCelebration.Of(life.village) == CityCelebration.Stage.Harvest);
					string[] dvergrs = life.PartyLines(festival ? DvergrMerchantSpeech.FestivalGift : DvergrMerchantSpeech.FoodGift);
					life.SayAsTraveler(LineMemory.ChooseFor(life.humanoid, (life.IsDvergr() ? dvergrs : (festival ? FestivalSpeech.TraderGift : MerchantSpeech.FoodGift))));
				}
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Giving the city food");
			}
		}
	}
}
