using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The butcher knife a village from the Mountains on keeps in its chests for its vikings to slaughter its
	/// livestock with - taken out for each slaughter and put back after, repaired at the forge first when it's worn,
	/// and crafted again as the village's goal when it's lost (see LookAtGoal) - the silver weapon that takes its place
	/// while the dead rise, the critical hit a viking's blow on its own village's livestock always lands as, and the
	/// animal it gives up when its swings stop hurting it, it has nowhere to shoot it from or it can't strike without
	/// the animal rising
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
		/// How long a viking's swings at the livestock it's slaughtering can go on without the animal losing any health
		/// before it gives the animal up, in seconds - one standing up on its pen's wall, say, which every swing meets
		/// first, or one its swings keep missing (see SlaughterSwingsBlocked) - and how long an archer holds its fire at one
		/// with nowhere to shoot it from before it does (see SlaughterShotBlocked)
		/// </summary>
		internal const float SlaughterBlockedTime = 10f;

		/// <summary>
		/// When the viking first swung at the livestock it's slaughtering since the animal last lost health, or -1 when
		/// it hasn't, and the animal's health when last looked at
		/// </summary>
		private float swungSince = -1f;
		private float preyHealthSeen;

		/// <summary>
		/// Notes an attack the viking just started - a swing at the livestock it's slaughtering, for when its swings
		/// stop hurting the animal (see SlaughterSwingsBlocked) and the log of a long slaughter (see LogLongSlaughter),
		/// or an arrow at the enemy it weighs its shots at, for the log (see NoteArrowLoosed)
		/// </summary>
		public void NoteAttackStarted()
		{
			if (ai == null)
			{
				return;
			}
			Character target = ai.m_targetCreature;
			if (Slaughtering(target))
			{
				if (swungSince < 0f)
				{
					swungSince = Time.time;
				}
				slaughterSwings++;
			}
			NoteArrowLoosed(target);
		}

		/// <summary>
		/// Checks whether a viking's swings at the livestock it's slaughtering have gone on for SlaughterBlockedTime
		/// seconds without hurting it
		/// </summary>
		/// <param name="since">When the first of them was swung since the animal last lost health, or -1 when none
		/// has been</param>
		/// <param name="now">The time now</param>
		/// <returns>True when they have</returns>
		internal static bool SwingsBlocked(float since, float now)
		{
			return(since >= 0f && now - since >= SlaughterBlockedTime);
		}

		/// <summary>
		/// Checks whether the viking's swings at the livestock it's slaughtering have gone on for SlaughterBlockedTime
		/// seconds without the animal losing any health (see SwingsBlocked) - landing on a village's piece, which a
		/// viking's swings leave whole, or missing it - starting the count over whenever it loses some, or the viking
		/// goes after another
		/// </summary>
		/// <param name="animal">The livestock it's slaughtering</param>
		/// <param name="fresh">True when the viking has just gone after it</param>
		/// <returns>True when they have</returns>
		private bool SlaughterSwingsBlocked(Character animal, bool fresh)
		{
			float health = animal.GetHealth();
			KeepSlaughterLog(animal, health);
			if (fresh)
			{
				swungSince = -1f;
			}
			else if (health < preyHealthSeen)
			{
				swungSince = -1f;
				slaughterHurts++;
			}
			preyHealthSeen = health;
			if (!SwingsBlocked(swungSince, Time.time))
			{
				return(false);
			}
			TestLog.Count("Slaughters given up", "swings not hurting it");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Slaughter: " + LogName() + " gives up on " + TestLog.Name(animal) + " - its swings haven't hurt it for " + SlaughterBlockedTime.ToString("F0") + "s - " + LogSlaughterSwings(animal));
			}
			swungSince = -1f;
			return(true);
		}

		/// <summary>
		/// Since when the archer has held its fire at the livestock it's slaughtering with nowhere to shoot it from, or -1
		/// while it hasn't
		/// </summary>
		private float noShotSince = -1f;

		/// <summary>
		/// Works out since when an archer has had nowhere to shoot an animal from, starting the count over whenever it has
		/// a clear shot or a spot for one
		/// </summary>
		/// <param name="since">Since when it had none at the last look, or -1 when it had one</param>
		/// <param name="noSpot">Whether it has none now</param>
		/// <param name="now">The time now</param>
		/// <returns>Since when it has had none, or -1 when it has one</returns>
		internal static float NoShotSince(float since, bool noSpot, float now)
		{
			if (!noSpot)
			{
				return(-1f);
			}
			return((since >= 0f) ? since : now);
		}

		/// <summary>
		/// Checks whether the archer has held its fire at the livestock it's slaughtering for SlaughterBlockedTime seconds
		/// with nowhere to shoot it from (see HoldsFireAt), like in a pen too small to step back in - never counting the
		/// time it's on its way to a spot with a clear shot
		/// </summary>
		/// <param name="animal">The livestock it's slaughtering</param>
		/// <param name="fresh">True when the viking has just gone after it</param>
		/// <returns>True when it has</returns>
		private bool SlaughterShotBlocked(Character animal, bool fresh)
		{
			noShotSince = NoShotSince((fresh ? -1f : noShotSince), HoldsFireAt(animal), Time.time);
			if (noShotSince < 0f || Time.time - noShotSince < SlaughterBlockedTime)
			{
				return(false);
			}
			TestLog.Count("Slaughters given up", "nowhere to shoot it from");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Slaughter: " + LogName() + " gives up on " + TestLog.Name(animal) + " - it has had nowhere to shoot it from for " + SlaughterBlockedTime.ToString("F0") + "s - " + LogSlaughterSwings(animal));
			}
			noShotSince = -1f;
			return(true);
		}

		/// <summary>
		/// What a viking strikes the livestock it's slaughtering with (see StrikeWith)
		/// </summary>
		internal enum SlaughterStrike
		{
			Knife,
			Silver,
			Own,
			None
		}

		/// <summary>
		/// Works out what a viking strikes the livestock it's slaughtering with - the village's butcher knife while it
		/// holds a working one, and else, while Zombie Apocalypse raises the dead, a silver weapon, since an animal slain
		/// by either stays dead. While the dead rise, a viking of a village that keeps a butcher knife strikes with
		/// nothing else, and otherwise it strikes with its own weapon
		/// </summary>
		/// <param name="zombies">Whether Zombie Apocalypse is running</param>
		/// <param name="keepsKnife">Whether the village keeps a butcher knife (see KeepsButcherKnife)</param>
		/// <param name="knife">Whether the viking holds a working butcher knife</param>
		/// <param name="silver">Whether it has a silver weapon it can fight with</param>
		/// <returns>What it strikes with, or None when it can't strike without the animal rising</returns>
		internal static SlaughterStrike StrikeWith(bool zombies, bool keepsKnife, bool knife, bool silver)
		{
			if (knife)
			{
				return(SlaughterStrike.Knife);
			}
			if (!zombies)
			{
				return(SlaughterStrike.Own);
			}
			if (silver)
			{
				return(SlaughterStrike.Silver);
			}
			return(keepsKnife ? SlaughterStrike.None : SlaughterStrike.Own);
		}

		/// <summary>
		/// Checks whether the viking's village keeps a butcher knife (see KeepsButcherKnife)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool VillageKeepsKnife()
		{
			return(village != null && KeepsButcherKnife(VillageCooking.BiomeAt(village.Farm)));
		}

		/// <summary>
		/// Checks whether the viking slaughters with a silver weapon in place of the village's butcher knife - while
		/// Zombie Apocalypse is running, with a silver weapon it can fight with (see VikingCore.SilverWeapon)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool SlaughtersWithSilver()
		{
			return(viking != null && ZombieLink.Active() && viking.SilverWeapon() != null);
		}

		/// <summary>
		/// Checks whether the viking can't strike the livestock it slaughters without the animal rising (see StrikeWith)
		/// - while the dead rise, in a village that keeps a butcher knife, with no working knife and no silver weapon
		/// </summary>
		/// <param name="knife">Whether it holds a working butcher knife, or can take one now</param>
		/// <returns>True when it can't</returns>
		private bool SlaughterWouldRise(bool knife)
		{
			if (!ZombieLink.Active() || !VillageKeepsKnife())
			{
				return(false);
			}
			return(StrikeWith(true, true, knife, viking != null && viking.SilverWeapon() != null) == SlaughterStrike.None);
		}

		/// <summary>
		/// Checks whether the viking holds a working butcher knife, carries one back to a chest or can take one from a
		/// chest now
		/// </summary>
		/// <returns>True when it does or can</returns>
		private bool ButcherKnifeAtHand()
		{
			return(OwnButcherKnife(true) != null || CarriedButcherKnife() != null || ChestWithCraft(ButcherKnifePrefab) != null);
		}

		/// <summary>
		/// Checks whether the viking gives up the livestock it's slaughtering because it can't strike it without the
		/// animal rising (see SlaughterWouldRise) - its butcher knife broken or never taken, with no silver weapon
		/// </summary>
		/// <param name="animal">The livestock it's slaughtering</param>
		/// <returns>True when it gives it up</returns>
		private bool SlaughterLeftToRise(Character animal)
		{
			if (!SlaughterWouldRise(OwnButcherKnife(true) != null))
			{
				return(false);
			}
			string why = ((OwnButcherKnife(false) != null) ? "its butcher knife broke" : "it has no butcher knife");
			TestLog.Count("Slaughters given up", why + " and no silver weapon, while the dead rise");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Slaughter: " + LogName() + " gives up on " + TestLog.Name(animal) + " - " + why + " and it has no silver weapon, so the animal would rise - " + LogSlaughterSwings(animal));
			}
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
		/// own again, and otherwise it takes one from the nearest chest holding one. A viking that slaughters with a
		/// silver weapon leaves the knife be (see SlaughtersWithSilver)
		/// </summary>
		/// <returns>Its run to the chest, or null when it has one already, slaughters with silver or no chest holds
		/// one</returns>
		private ItemRun ButcherKnifeRun()
		{
			if (OwnButcherKnife(false) != null || SlaughtersWithSilver())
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
		/// How long a PC viking holds off slaughtering while the village's butcher knife is busy, unless the dead rise
		/// (see WaitsForButcherKnife), in seconds, and how
		/// long it goes without finding the knife busy before that wait starts over (see WaitsForButcherKnife)
		/// </summary>
		internal const float KnifeWaitLimit = 90f;
		internal const float KnifeWaitGap = 60f;

		/// <summary>
		/// The key the wait for the butcher knife is noted under among the waits for NPC vikings (see LeavesToNPC)
		/// </summary>
		private const string KnifeWaitKey = "ButcherKnife";

		/// <summary>
		/// Checks whether a viking holds off slaughtering for the village's butcher knife, rather than slaughtering with
		/// its own weapon. While the dead rise, one with no silver weapon holds off for as long as it can't take the
		/// knife, NPC vikings too, since an animal it slew would rise (see SlaughterWouldRise). Otherwise a PC viking
		/// holds off while the knife is busy (see ButcherKnifeBusy), for up to KnifeWaitLimit seconds from when it first
		/// found it busy, and once the wait is up, or with no knife in the village at all, it slaughters with its own
		/// weapon
		/// </summary>
		/// <returns>True while it holds off</returns>
		private bool WaitsForButcherKnife()
		{
			if (SlaughterWouldRise(ButcherKnifeAtHand()))
			{
				TestLog.Count("Slaughters put off for the butcher knife", "no knife or silver weapon while the dead rise");
				return(true);
			}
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
		/// a village that keeps no knife, a viking that has one or can take one from a chest and one that slaughters with
		/// a silver weapon (see SlaughtersWithSilver) never find it busy
		/// </summary>
		/// <param name="why">Set to what keeps the knife from it, for the totals</param>
		/// <returns>True when it's busy</returns>
		private bool ButcherKnifeBusy(out string why)
		{
			why = null;
			if (Peaceful() || !VillageKeepsKnife() || OwnButcherKnife(false) != null || CarriedButcherKnife() != null || SlaughtersWithSilver() || ChestWithCraft(ButcherKnifePrefab) != null)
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
			if (worn && FindRepairStation(knife) != null)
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
