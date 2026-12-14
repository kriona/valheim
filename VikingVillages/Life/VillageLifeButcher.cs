using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The butcher knife a village from the Mountains on keeps in its chests for its vikings to slaughter its
	/// livestock with - taken out for each slaughter and put back after, repaired at the forge first when it's worn,
	/// and crafted again as the village's goal when it's lost (see LookAtGoal) - the critical hit a viking's blow on its
	/// own village's livestock always lands as, and the animal it gives up when its swings keep landing on the
	/// village's pieces
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The game's butcher knife, which only hurts tamed creatures
		/// </summary>
		internal const string ButcherKnifePrefab = "KnifeButcher";

		/// <summary>
		/// Checks whether a village of a biome keeps a butcher knife - from the Mountains on
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>True when it does</returns>
		internal static bool KeepsButcherKnife(int biome)
		{
			return(biome >= ResourceBook.Mountain);
		}

		/// <summary>
		/// Checks whether a village is short of the butcher knife it keeps
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="held">How many butcher knives it has, in its chests, on its vikings and lying in the village</param>
		/// <returns>True when it keeps one and has none</returns>
		internal static bool WantsButcherKnife(int biome, int held)
		{
			return(KeepsButcherKnife(biome) && held <= 0);
		}

		/// <summary>
		/// Checks whether an item is a butcher knife
		/// </summary>
		/// <param name="item">The item, or null</param>
		/// <returns>True when it is</returns>
		private static bool IsButcherKnife(ItemDrop.ItemData item)
		{
			return(item != null && item.m_dropPrefab != null && item.m_dropPrefab.name == ButcherKnifePrefab);
		}

		/// <summary>
		/// Checks whether the viking is slaughtering a creature - one of the village's livestock it's after
		/// </summary>
		/// <param name="creature">The creature, or null</param>
		/// <returns>True when it is</returns>
		public bool Slaughtering(Character creature)
		{
			return(creature != null && job is HuntJob hunt && hunt.Slaughters() && hunt.IsPreyOf(creature));
		}

		/// <summary>
		/// Checks whether the viking is after a creature it fights - any it targets but the livestock it's slaughtering
		/// </summary>
		/// <returns>True when it is</returns>
		private bool AfterFoe()
		{
			return(ai.m_targetCreature != null && !Slaughtering(ai.m_targetCreature));
		}

		/// <summary>
		/// How long a viking's swings at the livestock it's slaughtering can keep landing on a village's pieces, with the
		/// animal taking no hit, before it gives the animal up, in seconds - one standing up on its pen's wall, say, which
		/// every swing meets first (see SlaughterSwingsBlocked)
		/// </summary>
		internal const float SlaughterBlockedTime = 10f;

		/// <summary>
		/// When a swing of the viking's at the livestock it's slaughtering first landed on a village's piece since the
		/// animal last lost health, or -1 when none has, and the animal's health when last looked at
		/// </summary>
		private float sparedSince = -1f;
		private float sparedPreyHealth;

		/// <summary>
		/// Notes the viking's hit on a village's piece, which leaves it whole (see VillagePieceHits.SparesPiece), when it
		/// came while the viking was after the livestock it's slaughtering
		/// </summary>
		public void NoteSparedSwing()
		{
			if (sparedSince < 0f && ai != null && Slaughtering(ai.m_targetCreature))
			{
				sparedSince = Time.time;
			}
		}

		/// <summary>
		/// Checks whether a viking's swings at the livestock it's slaughtering have kept landing on a village's pieces
		/// for SlaughterBlockedTime seconds
		/// </summary>
		/// <param name="since">When the first of them landed on a piece since the animal last lost health, or -1 when
		/// none has</param>
		/// <param name="now">The time now</param>
		/// <returns>True when they have</returns>
		internal static bool SwingsBlocked(float since, float now)
		{
			return(since >= 0f && now - since >= SlaughterBlockedTime);
		}

		/// <summary>
		/// Checks whether the viking's swings at the livestock it's slaughtering have kept landing on a village's pieces
		/// for SlaughterBlockedTime seconds without the animal losing any health (see SwingsBlocked) - starting the count
		/// over whenever it loses some, or the viking goes after another
		/// </summary>
		/// <param name="animal">The livestock it's slaughtering</param>
		/// <param name="fresh">True when the viking has just gone after it</param>
		/// <returns>True when they have</returns>
		private bool SlaughterSwingsBlocked(Character animal, bool fresh)
		{
			float health = animal.GetHealth();
			if (fresh || health < sparedPreyHealth)
			{
				sparedSince = -1f;
			}
			sparedPreyHealth = health;
			if (!SwingsBlocked(sparedSince, Time.time))
			{
				return(false);
			}
			TestLog.Count("Slaughters given up", "swings landing on the village's pieces");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Slaughter: " + LogName() + " gives up on " + TestLog.Name(animal) + " - its swings have landed on the village's pieces for " + SlaughterBlockedTime.ToString("F0") + "s without hurting it");
			}
			sparedSince = -1f;
			return(true);
		}

		/// <summary>
		/// Finds the butcher knife the viking holds as its own - not carried for a chest or held for show
		/// </summary>
		/// <param name="working">True to leave out one with no durability left</param>
		/// <returns>The knife, or null when it has none</returns>
		public ItemDrop.ItemData OwnButcherKnife(bool working)
		{
			return(humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => IsButcherKnife(item) && !VikingItems.IsCarried(item) && !VikingItems.IsProp(item) && (!working || !item.m_shared.m_useDurability || item.m_durability > 0f)));
		}

		/// <summary>
		/// Finds the butcher knife the viking is carrying back to a chest (see PutButcherKnifeAway)
		/// </summary>
		/// <returns>The knife, or null when it carries none</returns>
		private ItemDrop.ItemData CarriedButcherKnife()
		{
			return(humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => IsButcherKnife(item) && IsCarriedFor(item, CarryLoot)));
		}

		/// <summary>
		/// Gets the village's butcher knife for the viking to slaughter with - one it carries for a chest becomes its
		/// own again, and otherwise it takes one from the nearest chest holding one
		/// </summary>
		/// <returns>Its run to the chest, or null when it has one already or no chest holds one</returns>
		private ItemRun ButcherKnifeRun()
		{
			if (OwnButcherKnife(false) != null)
			{
				return(null);
			}
			ItemDrop.ItemData carried = CarriedButcherKnife();
			if (carried != null)
			{
				carried.m_customData.Remove(VikingItems.CarryKey);
				humanoid.GetInventory().Changed();
				return(null);
			}
			Container chest = ChestWithCraft(ButcherKnifePrefab);
			// The chest's knife is all it's after, so with none left there it slaughters with its own knife rather than
			// crafting one
			return((chest != null) ? new ItemRun(this, chest, IsButcherKnife, null, null) : null);
		}

		/// <summary>
		/// How long a PC viking holds off slaughtering while the village's butcher knife is busy, in seconds, and how
		/// long it goes without finding the knife busy before that wait starts over (see WaitsForButcherKnife)
		/// </summary>
		internal const float KnifeWaitLimit = 90f;
		internal const float KnifeWaitGap = 60f;

		/// <summary>
		/// The key the wait for the butcher knife is noted under among the waits for NPC vikings (see LeavesToNPC)
		/// </summary>
		private const string KnifeWaitKey = "ButcherKnife";

		/// <summary>
		/// Checks whether a PC viking holds off slaughtering for the village's butcher knife, rather than slaughtering with
		/// its own weapon - while the knife is busy (see ButcherKnifeBusy), for up to KnifeWaitLimit seconds from when it
		/// first found it busy. Once the wait is up, or with no knife in the village at all, it slaughters with its own
		/// weapon
		/// </summary>
		/// <returns>True while it holds off</returns>
		private bool WaitsForButcherKnife()
		{
			if (!ButcherKnifeBusy(out string why))
			{
				deferred.Remove(KnifeWaitKey);
				return(false);
			}
			float first = -1f;
			float last = -1f;
			if (deferred.TryGetValue(KnifeWaitKey, out KeyValuePair<float, float> seen))
			{
				first = seen.Key;
				last = seen.Value;
			}
			bool waits = Defers(ref first, ref last, Time.time, KnifeWaitLimit, KnifeWaitGap);
			deferred[KnifeWaitKey] = new KeyValuePair<float, float>(first, last);
			TestLog.Count("Slaughters put off for the butcher knife", (waits ? why : "waited long enough - " + why));
			return(waits);
		}

		/// <summary>
		/// Checks whether the village's butcher knife is there but not free for a PC viking about to slaughter to take -
		/// another viking holds it, or the chest holding it is in use or one the viking is leaving alone. An NPC viking,
		/// a village that keeps no knife, and a viking that has one or can take one from a chest never find it busy
		/// </summary>
		/// <param name="why">Set to what keeps the knife from it, for the totals</param>
		/// <returns>True when it's busy</returns>
		private bool ButcherKnifeBusy(out string why)
		{
			why = null;
			if (Peaceful() || village == null || !KeepsButcherKnife(VillageCooking.BiomeAt(village.Farm)) || OwnButcherKnife(false) != null || CarriedButcherKnife() != null || ChestWithCraft(ButcherKnifePrefab) != null)
			{
				return(false);
			}
			if (village.Vikings().Exists((Character other) => other != humanoid && other is Humanoid held && held.GetInventory().GetAllItems().Exists(IsButcherKnife)))
			{
				why = "another viking holds it";
				return(true);
			}
			foreach (Container chest in LoadedChests())
			{
				if (chest != null && IsVillageChest(village, chest) && chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => IsButcherKnife(item) && !VikingItems.IsCarried(item)))
				{
					why = "its chest is in use or left alone";
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Puts the butcher knife the viking holds back in a chest - unless it has worn down to GearWornShare and the
		/// village's forge can repair it, when the viking keeps it for its next repair at the forge (see FindGearWork),
		/// which puts it away after
		/// </summary>
		private void PutButcherKnifeAway()
		{
			ItemDrop.ItemData knife = OwnButcherKnife(false);
			if (knife == null)
			{
				return;
			}
			float max = knife.GetMaxDurability();
			bool worn = (knife.m_shared.m_useDurability && max > 0f && knife.m_durability < max * GearWornShare);
			CraftingStation forge = (worn ? FindStation(ForgeHash) : null);
			if (forge != null && CanRepairAt(knife, forge))
			{
				return;
			}
			PutToolAway(ButcherKnifePrefab);
		}

		/// <summary>
		/// Checks whether a hit on a creature is a PC or NPC viking's blow on its own village's livestock - one of the
		/// livestock in or near the village the viking belongs to - which always lands as a critical hit (see
		/// CriticalHitPatch)
		/// </summary>
		/// <param name="animal">The creature hit</param>
		/// <param name="hit">The hit, or null</param>
		/// <returns>True when it is</returns>
		internal static bool IsOwnLivestockHit(Character animal, HitData hit)
		{
			if (animal == null || hit == null || !FarmSpawns.IsLivestock(animal))
			{
				return(false);
			}
			Character attacker = hit.GetAttacker();
			if (attacker == null || !VikingCore.IsPlayerLikeViking(attacker) || attacker.m_nview == null || !attacker.m_nview.IsValid())
			{
				return(false);
			}
			Village home = Village.Of(attacker.m_nview.GetZDO());
			return(home != null && Village.Find(animal.transform.position) == home);
		}
	}
}
