using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A wandering merchant at a city low on food on its Harvest Festival's day, leaving it a gift of food - a stack of
	/// bread and a stack of cooked lox meat, each in the nearest chest with room for it (see FestivalGiftJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// On a wandering merchant, whether it has left its gift of food for the city's festival
		/// </summary>
		private static readonly int FestivalGiftKey = "kriona.VikingVillages.festivalGift".GetStableHashCode();

		/// <summary>
		/// The foods the merchant leaves, a stack of each
		/// </summary>
		internal static readonly string[] FestivalGiftFoods = { "Bread", "CookedLoxMeat" };

		/// <summary>
		/// Finds a wandering merchant's gift of food for a city low on food on its Harvest Festival's day, once a visit
		/// </summary>
		/// <returns>The job, or null when it has none to leave</returns>
		private Job FindFestivalGiftWork()
		{
			if (!IsMerchant() || !CityGuest() || nview.GetZDO().GetBool(FestivalGiftKey) || CityCelebration.Of(village) != CityCelebration.Stage.Harvest || !CityLowOnFood())
			{
				return(null);
			}
			return(new FestivalGiftJob(this));
		}

		/// <summary>
		/// The merchant leaving its gift - walking to the nearest chest with room for each food in turn and putting a stack
		/// of it there, or what fits, saying as it puts the first that it isn't much
		/// </summary>
		private class FestivalGiftJob : Job
		{
			private int food;
			private Container chest;
			private float actAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The merchant's life</param>
			public FestivalGiftJob(VillageLife owner) : base(owner)
			{
			}

			/// <summary>
			/// Picks the chest for the first food
			/// </summary>
			public override void Begin()
			{
				chest = ChestFor(FestivalGiftFoods[food]);
			}

			/// <summary>
			/// Finds the nearest chest with room for a food
			/// </summary>
			/// <param name="prefab">The food's prefab name</param>
			/// <returns>The chest, or null when none has room</returns>
			private Container ChestFor(string prefab)
			{
				List<Container> chests = life.UsableChests().FindAll((Container candidate) => CityChests.KeepsOf(candidate) != null && RoleRoomIn(candidate, prefab) > 0);
				return(life.Nearest(chests));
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
					if (food >= FestivalGiftFoods.Length)
					{
						life.nview.GetZDO().Set(FestivalGiftKey, true);
						return(true);
					}
					chest = ChestFor(FestivalGiftFoods[food]);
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
				string prefab = FestivalGiftFoods[food];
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
				if (food == 0)
				{
					VikingSpeech.Say(life.humanoid, LineMemory.ChooseFor(life.humanoid, FestivalSpeech.TraderGift), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				}
				Plugin.Log.LogInfo("City: " + life.LogName() + " leaves " + gift.m_stack + " " + prefab + " for the festival");
				TestLog.Count("City celebrations", "trader's gift of " + prefab);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Leaving a gift of food for the festival");
			}
		}
	}
}
