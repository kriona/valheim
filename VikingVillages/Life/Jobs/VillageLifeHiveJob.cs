using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Building a beehive (see HiveJob), and taking the honey from the village's hives
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Finds a beehive for the viking to build - when the village's biome keeps them (see VillageHives.AllowedIn),
		/// it has fewer than VillageHives.HivesMax, no other
		/// viking is building one, there's a queen bee it carries or can take from a chest, wood it can get, and a spot
		/// for one
		/// </summary>
		/// <returns>The job, or null when there's no hive to build</returns>
		private Job FindHiveWork()
		{
			if (!VillageHives.AllowedIn(VillageCooking.VillageBiome(village)) || OtherDoing(HiveKey) || VillageHives.Count(village) >= VillageHives.HivesMax)
			{
				return(null);
			}
			int wood = VillageHives.WoodCost();
			ItemDrop.ItemData queen = ItemOf(VillageHives.QueenBeePrefab);
			if (wood < 0 || queen == null || (CarriedLootOf(queen) <= 0 && FindQueenChest() == null))
			{
				return(null);
			}
			if (Time.time < noWoodUntil && CarriedWood() < wood && FindWoodChest() == null)
			{
				return(null);
			}
			if (!VillageHives.FindSpot(village, out Vector3 spot, out Quaternion rotation))
			{
				return(null);
			}
			return(new HiveJob(this, spot, rotation, wood));
		}

		/// <summary>
		/// Finds the nearest of the village's chests with a queen bee in it, leaving out those the viking couldn't get to
		/// </summary>
		/// <returns>The chest, or null when there's none</returns>
		private Container FindQueenChest()
		{
			Container nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Container chest in UsableChests())
			{
				if (Avoided(chest.m_nview.GetZDO().m_uid) || QueenIn(chest) == null)
				{
					continue;
				}
				float distance = Vector3.Distance(chest.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = chest;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Finds a queen bee in a chest
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>The queen bee's stack, or null when there's none</returns>
		private static ItemDrop.ItemData QueenIn(Container chest)
		{
			return(chest.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == VillageHives.QueenBeePrefab));
		}

		/// <summary>
		/// Takes a queen bee out of a chest the viking has reached, to carry
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>False when there was none, or it couldn't be used or carried</returns>
		private bool TakeQueen(Container chest)
		{
			if (!OpenChest(chest))
			{
				return(false);
			}
			ItemDrop.ItemData queen = QueenIn(chest);
			if (queen == null || Carry(queen, 1, CarryLoot) <= 0)
			{
				return(false);
			}
			chest.GetInventory().RemoveItem(queen, 1);
			chest.m_closeEffects.Create(chest.transform.position, chest.transform.rotation);
			return(true);
		}

		/// <summary>
		/// Uses up a queen bee the viking carries
		/// </summary>
		/// <returns>False when it carries none</returns>
		private bool UseQueen()
		{
			ItemDrop.ItemData carried = humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => IsCarriedFor(item, CarryLoot) && item.m_dropPrefab != null && item.m_dropPrefab.name == VillageHives.QueenBeePrefab);
			if (carried == null)
			{
				return(false);
			}
			UseCarried(carried, 1);
			return(true);
		}

		/// <summary>
		/// Building a beehive by day - taking a queen bee from a chest when it carries none, getting the wood, then
		/// walking to the hive's spot and hammering it together, using up the queen bee and the wood. One viking builds a
		/// hive at a time
		/// </summary>
		private class HiveJob : Job
		{
			private readonly Vector3 spot;
			private readonly Quaternion rotation;
			private readonly int wood;
			private Container chest;
			private float takeAt = -1f;
			private WoodRun run;
			private HammerWork work;
			private float nextRenew;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="where">Where the hive goes, on the ground</param>
			/// <param name="facing">Which way it faces</param>
			/// <param name="cost">The wood it takes</param>
			public HiveJob(VillageLife owner, Vector3 where, Quaternion facing, int cost) : base(owner)
			{
				spot = where;
				rotation = facing;
				wood = cost;
				work = new HammerWork(owner, RebuildSwings);
			}

			/// <summary>
			/// Marks the viking as building a hive, so no other viking starts one
			/// </summary>
			public override void Begin()
			{
				life.SetDoing(HiveKey, true);
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Build beehive at " + Coords.Of(spot));
			}

			/// <summary>
			/// Gets the queen bee and the wood, then builds the hive
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's built, or it can't be - there's no queen bee, wood or room left, or it's dusk</returns>
			public override bool Tick(float dt)
			{
				if (IsNight() || IsDusk())
				{
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					life.SetDoing(HiveKey, true);
				}
				ItemDrop.ItemData queen = ItemOf(VillageHives.QueenBeePrefab);
				if (queen == null)
				{
					return(true);
				}
				if (life.CarriedLootOf(queen) <= 0)
				{
					return(FetchQueen(dt));
				}
				if (!life.HaveWood(wood, ref run, dt, out bool done))
				{
					return(done);
				}
				if (!work.Tick(dt, spot))
				{
					if (life.moveFailed)
					{
						life.moveFailed = false;
						return(true);
					}
					return(false);
				}
				// Someone may have built or dropped something there while it was getting the wood
				if (VillageHives.HasRoom(life.village, spot, rotation) && life.CarriedWood() >= wood && life.UseQueen())
				{
					life.UseWood(wood);
					VillageHives.Build(life.village, spot, rotation);
				}
				return(true);
			}

			/// <summary>
			/// Walks to the nearest chest with a queen bee and takes one
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when there's no queen bee to be had, which ends the job</returns>
			private bool FetchQueen(float dt)
			{
				if (chest == null || !life.Usable(chest) || QueenIn(chest) == null)
				{
					chest = life.FindQueenChest();
					takeAt = -1f;
					if (chest == null)
					{
						return(true);
					}
				}
				if (takeAt >= 0f)
				{
					if (Time.time < takeAt)
					{
						return(false);
					}
					takeAt = -1f;
					if (!life.TakeQueen(chest))
					{
						chest = null;
					}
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
				chest.m_openEffects.Create(chest.transform.position, chest.transform.rotation);
				takeAt = Time.time + ReachTime;
				return(false);
			}

			/// <summary>
			/// Checks whether the wood the viking is after lies outside the village
			/// </summary>
			/// <returns>True when it does</returns>
			public override bool Outing()
			{
				return(run != null && run.Outing());
			}

			/// <summary>
			/// Lets go of the wood it was after and its mark as the one building a hive
			/// </summary>
			public override void End()
			{
				if (run != null)
				{
					run.Release();
				}
				life.SetDoing(HiveKey, false);
			}
		}

		/// <summary>
		/// Finds the nearest beehive built in the village with honey in it that no other viking is after, that the
		/// viking has room to carry the honey of and one of the village's chests has room for
		/// </summary>
		/// <param name="fullOnly">True to look only at hives full of honey, which make no more until it's taken</param>
		/// <returns>The beehive, or null when there's none</returns>
		private Beehive FindHive(bool fullOnly = false)
		{
			List<Container> chests = UsableChests();
			if (chests.Count == 0)
			{
				return(null);
			}
			Beehive nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Beehive hive in LoadedHives())
			{
				ZNetView view = ((hive != null) ? hive.m_nview : null);
				if (view == null || !view.IsValid() || !village.OwnsPiece(view.transform.position))
				{
					continue;
				}
				ZDOID id = view.GetZDO().m_uid;
				int level = hive.GetHoneyLevel();
				if (Avoided(id) || hive.m_honeyItem == null || level <= 0 || (fullOnly && level < hive.m_maxHoney))
				{
					continue;
				}
				if (workClaims.TryGetValue(id, out VillageLife holder) && holder != this && holder != null && holder.job != null)
				{
					continue;
				}
				float distance = Vector3.Distance(view.transform.position, transform.position);
				if (distance >= nearestDistance)
				{
					continue;
				}
				ItemDrop.ItemData honey = ItemOf(hive.m_honeyItem.gameObject.name);
				if (honey == null)
				{
					continue;
				}
				int amount = HoneyIn(hive, honey);
				honey.m_stack = CarriedLootOf(honey) + amount;
				if (CarryRoom(honey, CarryLoot) >= amount && AnyHasRoom(honey, chests))
				{
					nearest = hive;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Works out how much honey a beehive gives, the way it gives a player - one for each of its honey, scaled by the
		/// world's resource rate
		/// </summary>
		/// <param name="hive">The beehive</param>
		/// <param name="honey">Its honey</param>
		/// <returns>How much</returns>
		private static int HoneyIn(Beehive hive, ItemDrop.ItemData honey)
		{
			int amount = 0;
			for (int i = hive.GetHoneyLevel(); i > 0; i--)
			{
				amount += ((Game.instance != null) ? Game.instance.ScaleDrops(honey, 1) : 1);
			}
			return(amount);
		}

		/// <summary>
		/// Takes the honey out of a beehive the viking has reached, the same as a player, carried for a chest rather than
		/// dropped
		/// </summary>
		/// <param name="hive">The beehive</param>
		/// <returns>How much it took</returns>
		private int TakeHoney(Beehive hive)
		{
			if (hive == null || hive.m_nview == null || !hive.m_nview.IsValid() || hive.m_honeyItem == null)
			{
				return(0);
			}
			if (!hive.m_nview.IsOwner())
			{
				hive.m_nview.ClaimOwnership();
			}
			ItemDrop.ItemData honey = ItemOf(hive.m_honeyItem.gameObject.name);
			int amount = ((honey != null) ? HoneyIn(hive, honey) : 0);
			if (amount <= 0 || CarryRoom(honey, CarryLoot) < amount)
			{
				return(0);
			}
			int taken = Carry(honey, amount, CarryLoot);
			if (taken > 0)
			{
				TestLog.Count("Gathered", TestLog.ItemName(honey), taken);
				FoodLedger.In(village, "gathered", honey, taken);
				NoteFoodFound();
				hive.ResetLevel();
				hive.m_spawnEffect.Create(hive.m_spawnPoint.position, Quaternion.identity);
			}
			return(taken);
		}

		/// <summary>
		/// The honey's prefab
		/// </summary>
		private const string HoneyPrefab = "Honey";

		/// <summary>
		/// Below how much honey in the city's chests its Brewer goes round the beehives before any is full, and the least
		/// the hives have to hold between them for that round
		/// </summary>
		internal const int HoneyLow = 20;
		internal const int HoneyRoundLeast = 8;

		/// <summary>
		/// How often a city's Brewer looks at the beehives for a round of them, in seconds
		/// </summary>
		private const float HoneyCheckInterval = 15f;

		/// <summary>
		/// When the viking next looks at the beehives for a round of them, by Time.time
		/// </summary>
		private float nextHoneyCheck;

		/// <summary>
		/// Finds a round of the city's beehives for its Brewer to take the honey from - those at the Brewery and on the
		/// farms' apiaries - by day, once one of them is full or the chests run low on honey (see HoneyRoundDue)
		/// </summary>
		/// <returns>The job, or null when no round is due or no hive's honey can be taken</returns>
		private Job FindBrewerHoneyWork()
		{
			if (village == null || !village.IsCity() || Time.time < nextHoneyCheck || IsNight() || IsDusk())
			{
				return(null);
			}
			nextHoneyCheck = Time.time + HoneyCheckInterval;
			int inHives = 0;
			bool anyFull = false;
			foreach (Beehive hive in LoadedHives())
			{
				ZNetView view = ((hive != null) ? hive.m_nview : null);
				if (view == null || !view.IsValid() || !village.OwnsPiece(view.transform.position))
				{
					continue;
				}
				int level = hive.GetHoneyLevel();
				inHives += level;
				anyFull = (anyFull || level >= hive.m_maxHoney);
			}
			if (!HoneyRoundDue(anyFull, Stored(HoneyPrefab, UsableChests()), inHives) || FindHive() == null)
			{
				return(null);
			}
			return(new HoneyJob(this));
		}

		/// <summary>
		/// Checks whether a city's Brewer goes round the beehives - once one is full, since a full hive makes no more until
		/// its honey is taken, or once the chests hold less than HoneyLow and the hives HoneyRoundLeast between them
		/// </summary>
		/// <param name="anyFull">Whether a hive is full of honey</param>
		/// <param name="stored">How much honey the city's chests hold</param>
		/// <param name="inHives">How much honey the hives hold between them</param>
		/// <returns>True when it does</returns>
		internal static bool HoneyRoundDue(bool anyFull, int stored, int inHives)
		{
			return(anyFull || (stored < HoneyLow && inHives >= HoneyRoundLeast));
		}

		/// <summary>
		/// A city's Brewer going round the city's beehives by day, nearest first, taking the honey from each that holds
		/// any, until none is left that it can carry and a chest has room for - then the honey it carries is put away as
		/// loot, in the Brewery's honey chest
		/// </summary>
		/// <remarks>
		/// When an enemy comes for it or it's hurt outside the city, UpdateFlee runs it home for help
		/// </remarks>
		private class HoneyJob : Job
		{
			private Beehive hive;
			private ZDOID hiveId;
			private float takeAt = -1f;
			private int taken;
			private int hives;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			public HoneyJob(VillageLife owner) : base(owner)
			{
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name and the honey taken so far</returns>
			public override string Describe()
			{
				return("Honey, " + taken + " taken from " + hives + " beehives");
			}

			/// <summary>
			/// Checks whether the beehive it's after is outside the city's walls, like one on a farm's apiary
			/// </summary>
			/// <returns>True when it is</returns>
			public override bool Outing()
			{
				return(hive != null && !life.village.Contains(hive.transform.position));
			}

			/// <summary>
			/// Walks to the nearest beehive with honey in it and takes the honey, one after another - leaving a hive it
			/// can't get to alone, and heading home as soon as an enemy comes near
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once no hive is left to take honey from, or it's dusk</returns>
			public override bool Tick(float dt)
			{
				if (IsNight() || IsDusk())
				{
					return(true);
				}
				if (!life.village.Contains(life.transform.position) && life.DangerNear(life.transform.position))
				{
					life.fleeing = true;
					return(true);
				}
				if (hive == null || hive.m_nview == null || !hive.m_nview.IsValid() || hive.GetHoneyLevel() <= 0)
				{
					Release();
					hive = life.FindHive();
					if (hive == null)
					{
						return(true);
					}
					hiveId = hive.m_nview.GetZDO().m_uid;
					life.ClaimWork(hiveId);
					life.UpdateOuting(Outing());
					takeAt = -1f;
					return(false);
				}
				if (takeAt >= 0f)
				{
					if (Time.time < takeAt)
					{
						return(false);
					}
					int got = life.TakeHoney(hive);
					if (got > 0)
					{
						taken += got;
						hives++;
					}
					else
					{
						// Honey it couldn't take, so it doesn't come back to the hive over and over
						life.Avoid(hive.m_nview);
					}
					Release();
					hive = null;
					return(false);
				}
				if (Utils.DistanceXZ(hive.transform.position, life.transform.position) > ChestReach)
				{
					life.Go(dt, hive.transform.position, ChestReach, false);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(hive.m_nview);
						Release();
						hive = null;
					}
					return(false);
				}
				life.Face(hive.transform.position);
				VikingPoses.Interact(life.humanoid);
				Worked();
				takeAt = Time.time + ReachTime;
				return(false);
			}

			/// <summary>
			/// Lets go of the beehive it was after
			/// </summary>
			private void Release()
			{
				if (hiveId != ZDOID.None)
				{
					life.ReleaseWork(hiveId);
					hiveId = ZDOID.None;
				}
			}

			/// <summary>
			/// Lets go of the beehive it was after, keeping the honey it took to put away, and writes to the log how much it
			/// took from how many hives
			/// </summary>
			public override void End()
			{
				Release();
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Honey: " + TestLog.Name(life.humanoid) + " took " + taken + " honey from " + hives + " beehives on day " + EnvMan.instance.GetDay() + (life.fleeing ? ", heading home from danger" : ""));
				}
				TestLog.Count("Honey rounds, by honey taken", ((taken <= 0) ? "none" : ((taken < 20) ? "1-19" : ((taken < 40) ? "20-39" : "40 or more"))));
			}
		}
	}
}
