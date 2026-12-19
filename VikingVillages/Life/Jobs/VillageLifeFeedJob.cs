using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Feeding the village's hens by day, so they lay eggs (see FeedJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// On feed a viking put down for the village's hens, that it's the hens' and not loot to pick up
		/// </summary>
		private static readonly int FeedKey = "kriona.VikingVillages.henFeed".GetStableHashCode();

		/// <summary>
		/// On a PC or NPC viking, until when in ZNet time ticks it's feeding the hens, so one viking does at a time
		/// </summary>
		private static readonly int FeedingKey = "kriona.VikingVillages.vikingFeeding".GetStableHashCode();

		/// <summary>
		/// How often a viking looks for hungry hens, in seconds, and how near a hen it puts its feed down, in meters
		/// </summary>
		private const float FeedCheckInterval = 20f;
		private const float FeedReach = 1f;

		/// <summary>
		/// When the viking next looks for hungry hens, by Time.time
		/// </summary>
		private float nextFeedCheck;

		/// <summary>
		/// Finds the village's hungry hens for the viking to feed by day, one viking at a time - its livestock that lays
		/// eggs and is hungry, when the chests hold something it eats beyond what the fields hold back (see FieldHeld)
		/// </summary>
		/// <returns>The job, or null when no hen is hungry or there's nothing to feed them</returns>
		private Job FindFeedWork()
		{
			if (Time.time < nextFeedCheck || IsNight() || IsDusk() || OtherDoing(FeedingKey))
			{
				return(null);
			}
			nextFeedCheck = Time.time + FeedCheckInterval;
			List<Character> hungry = HungryHens();
			if (hungry.Count == 0)
			{
				return(null);
			}
			string feed = HenFeed(hungry[0]);
			return((feed != null) ? new FeedJob(this, feed) : null);
		}

		/// <summary>
		/// Finds hungry hens to feed for the vv_job console command, without waiting out FeedCheckInterval
		/// </summary>
		/// <returns>The job, or null when no hen is hungry or there's nothing to feed them</returns>
		private Job ForcedFeed()
		{
			nextFeedCheck = 0f;
			return(FindFeedWork());
		}

		/// <summary>
		/// Lists the village's loaded hens that are hungry
		/// </summary>
		/// <returns>The hens</returns>
		private List<Character> HungryHens()
		{
			List<Character> hungry = new List<Character>();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead() || Utils.GetPrefabName(character.gameObject) != Livestock.HenPrefab || !FarmSpawns.IsLivestock(character) || !village.Contains(character.transform.position))
				{
					continue;
				}
				Tameable tame = character.GetComponent<Tameable>();
				if (tame != null && tame.IsHungry())
				{
					hungry.Add(character);
				}
			}
			return(hungry);
		}

		/// <summary>
		/// Finds the village's hungry hen nearest the viking
		/// </summary>
		/// <returns>The hen, or null when none is hungry</returns>
		private Character NearestHungryHen()
		{
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Character hen in HungryHens())
			{
				float distance = Utils.DistanceXZ(hen.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = hen;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Finds what the village feeds a hen - the first thing it eats that the chests hold more of than the fields hold
		/// back for planting
		/// </summary>
		/// <param name="hen">The hen</param>
		/// <returns>The feed's prefab name, or null when the chests hold none to spare</returns>
		private string HenFeed(Character hen)
		{
			MonsterAI ai = hen.GetBaseAI() as MonsterAI;
			if (ai == null || ai.m_consumeItems == null)
			{
				return(null);
			}
			List<Container> chests = UsableChests();
			foreach (ItemDrop eats in ai.m_consumeItems)
			{
				string name = ((eats != null) ? eats.gameObject.name : null);
				if (name != null && Stored(name, chests) + CarriedByOthers(name) > FieldHeld(village, name))
				{
					return(name);
				}
			}
			return(null);
		}

		/// <summary>
		/// Feeding the village's hungry hens - taking one of their feed from a chest for each, then walking up to each
		/// hen, jumping into its pen when it has to, and putting it down at its feet for the hen to eat. What it doesn't
		/// put down goes back in a chest
		/// </summary>
		private class FeedJob : Job
		{
			private readonly string feed;
			private Container chest;
			private Character hen;
			private float actAt = -1f;
			private float nextRenew;
			private bool fetched;

			/// <summary>
			/// Taking the feed no chest holds from another viking of the village who carries it, or null while it isn't (see
			/// HandOver)
			/// </summary>
			private HandOver giving;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="feedPrefab">The prefab name of what it feeds the hens</param>
			public FeedJob(VillageLife owner, string feedPrefab) : base(owner)
			{
				feed = feedPrefab;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name and what it feeds them</returns>
			public override string Describe()
			{
				return("Feed the hens (" + feed + ")");
			}

			/// <summary>
			/// Notes that the viking is feeding the hens, so no other viking of the village starts to
			/// </summary>
			public override void Begin()
			{
				life.SetDoing(FeedingKey, true);
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Gets the feed, then feeds each hungry hen in turn
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once every hen is fed, it has no feed left, or it's dusk</returns>
			public override bool Tick(float dt)
			{
				if (IsNight() || IsDusk())
				{
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					life.SetDoing(FeedingKey, true);
				}
				if (!fetched)
				{
					return(Fetch(dt));
				}
				if (life.CarriedCraft(feed) <= 0)
				{
					return(true);
				}
				if (hen == null || hen.IsDead() || !HungryNow(hen))
				{
					hen = life.NearestHungryHen();
					actAt = -1f;
					if (hen == null)
					{
						return(true);
					}
				}
				if (actAt >= 0f)
				{
					if (Time.time < actAt)
					{
						return(false);
					}
					PutDown();
					hen = null;
					actAt = -1f;
					return(false);
				}
				if (Utils.DistanceXZ(hen.transform.position, life.transform.position) > FeedReach)
				{
					life.Go(dt, hen.transform.position, FeedReach, false);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						return(true);
					}
					return(false);
				}
				life.Face(hen.transform.position);
				VikingPoses.Interact(life.humanoid);
				actAt = Time.time + ReachTime;
				return(false);
			}

			/// <summary>
			/// Checks whether a hen is still hungry
			/// </summary>
			/// <param name="hen">The hen</param>
			/// <returns>True when it is</returns>
			private static bool HungryNow(Character hen)
			{
				Tameable tame = hen.GetComponent<Tameable>();
				return(tame != null && tame.IsHungry());
			}

			/// <summary>
			/// Walks to the nearest chest with the feed and takes one for each hungry hen - with no chest holding it, taking
			/// it from another viking of the village who carries it (see HandOver)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when it gives up, with neither a chest nor a viking holding the feed, or none it can get
			/// to</returns>
			private bool Fetch(float dt)
			{
				if (giving != null)
				{
					if (giving.Tick(dt))
					{
						fetched = (giving.Got > 0);
						giving = null;
					}
					return(false);
				}
				if (chest == null || !life.Usable(chest))
				{
					chest = life.ChestWithCraft(feed);
					actAt = -1f;
					if (chest == null)
					{
						giving = HandOver.Start(life, feed, Mathf.Min(SpareFeed(), life.HungryHens().Count), CarryCraft);
						return(giving == null);
					}
				}
				if (!life.AtChest(chest))
				{
					life.GoToChest(dt, chest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(chest.m_nview);
						return(true);
					}
					return(false);
				}
				if (actAt < 0f)
				{
					life.Face(chest.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(chest);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				int took = life.TakeCraft(chest, feed, Mathf.Min(SpareFeed(), life.HungryHens().Count));
				actAt = -1f;
				chest = null;
				fetched = true;
				return(took <= 0);
			}

			/// <summary>
			/// Puts one of the feed down at the hen's feet, marked as the hens', so no viking picks it up as loot
			/// </summary>
			private void PutDown()
			{
				ItemDrop.ItemData item = ItemOf(feed);
				if (item == null || !life.UseCarried(feed, 1))
				{
					return;
				}
				ItemDrop.ItemData one = item.Clone();
				one.m_stack = 1;
				TestLog.Count("Fed to the hens", TestLog.ItemName(item));
				FoodLedger.Out(life.village, "fed to the hens", item, 1);
				ItemDrop dropped = ItemDrop.DropItem(one, 1, hen.transform.position + Vector3.up * 0.3f, Quaternion.identity);
				ZNetView view = ((dropped != null) ? dropped.GetComponent<ZNetView>() : null);
				if (view != null && view.GetZDO() != null)
				{
					view.GetZDO().Set(FeedKey, true);
				}
			}

			/// <summary>
			/// Counts how much of the feed the village has beyond what the fields hold back - in the chests and with the
			/// other vikings (see CarriedByOthers)
			/// </summary>
			/// <returns>How much, which may be 0 or less</returns>
			private int SpareFeed()
			{
				return(Stored(feed, life.UsableChests()) + life.CarriedByOthers(feed) - FieldHeld(life.village, feed));
			}

			/// <summary>
			/// Carries what's left of the feed back to a chest and notes it's no longer feeding the hens
			/// </summary>
			public override void End()
			{
				if (giving != null)
				{
					giving.End();
				}
				life.ReturnCraft();
				life.SetDoing(FeedingKey, false);
			}
		}
	}
}
