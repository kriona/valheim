using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Tames the animals a village's pens spawned that came out wild - an abandoned farm's or a city's (see
	/// Livestock.KeepsLivestock) - while the village has vikings to keep them or is still waiting for the ones it
	/// starts with
	/// </summary>
	/// <remarks>
	/// A pen's animal is tamed as it spawns when its village has vikings, or hasn't had its first vikings yet (see
	/// VikingFarmAnimalsPatch), so a new village's livestock is never wild. The pens can spawn before the village's
	/// vikings have loaded, or before its farm's generator is known, so each farm's spawners are looked through every
	/// CheckInterval seconds as well, and a new village's pens again right before its first vikings are spawned (see
	/// VillageRespawn.Populated), so they never see the animals as wild ones to fight. The animal each one spawned is tamed by the client that owns it, so it's the vikings'
	/// livestock like the rest. Only what a village's pens' spawners spawned is tamed, not wild animals that wander in.
	///
	/// The livestock fights off the enemies that come near its pen, the way the vikings do (see Guard). A boar's own AI
	/// runs from an enemy more than its alert range off rather than fighting it, lets go of it near a fire, and, once
	/// it's tamed, lets go of one more than its alert range from the point it keeps to - so each client that has the
	/// animal loaded sets its AI up to stand and fight, whoever owns it now or later.
	///
	/// The livestock stays in its pen even with the gate open (see KeepInPens). The game has an animal from a pen's
	/// spawner keep to where it spawned, near the back of the pen, and wander up to 10 or 20 meters from there, farther
	/// than any pen reaches
	/// </remarks>
	internal static class VillageLivestock
	{
		/// <summary>
		/// Seconds between looks at the farms' spawners
		/// </summary>
		private const float CheckInterval = 1f;

		/// <summary>
		/// How far from its pen's middle livestock goes for an enemy, and how near it notices one, in meters - past the pen
		/// it stands in, so it meets what comes at the pen
		/// </summary>
		private const float GuardRange = 12f;

		/// <summary>
		/// How far the point an animal keeps to can be from its pen's middle before it's set again, in meters
		/// </summary>
		private const float HomeSlack = 0.1f;

		private static float nextCheck;

		/// <summary>
		/// Tames the wild animals the loaded farms' pens spawned, in villages with PC vikings, sets their livestock up to
		/// fight off enemies, and keeps every village's livestock in its pens - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (Time.time < nextCheck || ZNetScene.instance == null || !ServerCheck.Active)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			List<Village> villages = new List<Village>();
			foreach (Village village in Village.Loaded())
			{
				if (village.Vikings().Count > 0 || Awaiting(village.Zdo))
				{
					villages.Add(village);
				}
			}
			TamePens(villages);
			KeepInPens();
		}

		/// <summary>
		/// Keeps every loaded village's livestock to its own pen, even with the gate open (see KeepIn) - a village whose
		/// vikings are all away or gone included, as its pens still stand
		/// </summary>
		private static void KeepInPens()
		{
			foreach (Character animal in Character.GetAllCharacters())
			{
				if (animal == null || animal.IsDead() || !animal.IsTamed() || !FarmSpawns.IsLivestock(animal))
				{
					continue;
				}
				FarmPens.Pen pen = PenOf(animal);
				if (pen != null)
				{
					KeepIn(animal, pen);
				}
			}
		}

		/// <summary>
		/// Finds the pen an animal belongs to - the one of its kind, among the loaded villages' and cities', that it
		/// spawned in, which its ZDO keeps wherever the animal is now
		/// </summary>
		/// <param name="animal">The livestock</param>
		/// <returns>The pen, or null for one that spawned in none, like in a pen of the game's own</returns>
		internal static FarmPens.Pen PenOf(Character animal)
		{
			BaseAI ai = animal.GetBaseAI();
			if (ai == null)
			{
				return(null);
			}
			string kind = Utils.GetPrefabName(animal.gameObject);
			foreach (Village village in Village.Loaded())
			{
				foreach (FarmPens.Pen pen in village.Pens)
				{
					if (pen.Animal == kind && FarmPens.Contains(pen, ai.m_spawnPoint, 0f))
					{
						return(pen);
					}
				}
			}
			return(null);
		}

		/// <summary>
		/// Has an animal keep to its pen's middle and wander no farther from it than its body fits inside the fence (see
		/// FarmPens.RoamRange), so it stays in with the gate open, and heads back when it's outside. The point it keeps
		/// to is saved with the animal, so only the client that owns it sets it, while how far it wanders is each
		/// client's own
		/// </summary>
		/// <param name="animal">The livestock</param>
		/// <param name="pen">Its pen</param>
		private static void KeepIn(Character animal, FarmPens.Pen pen)
		{
			BaseAI ai = animal.GetBaseAI();
			float body = ((animal.m_collider != null) ? animal.m_collider.radius * animal.transform.localScale.x : 0f);
			ai.m_randomMoveRange = Mathf.Min(ai.m_randomMoveRange, FarmPens.RoamRange(FarmPens.Half(pen.Animal), body));
			if (!animal.m_nview.IsOwner())
			{
				return;
			}
			ZDO zdo = animal.m_nview.GetZDO();
			if (!zdo.GetBool(ZDOVars.s_patrol) || Utils.DistanceXZ(zdo.GetVec3(ZDOVars.s_patrolPoint, Vector3.zero), pen.Center) > HomeSlack)
			{
				ai.SetPatrolPoint(pen.Center);
			}
		}

		/// <summary>
		/// Checks whether a farm's village is still waiting for the vikings it starts with, so the animals its pens
		/// spawn are already its livestock
		/// </summary>
		/// <param name="generator">The farm's generator's ZDO, or null</param>
		/// <returns>True when it is - a farm's village, not one a player started, that hasn't had its first vikings yet</returns>
		private static bool Awaiting(ZDO generator)
		{
			return(generator != null && generator.GetPrefab() == VillagePaths.GeneratorHash && !generator.GetBool(VillageRespawn.PopulatedKey));
		}

		/// <summary>
		/// Checks whether the farm at a point is a village still waiting for the vikings it starts with (see Awaiting)
		/// </summary>
		/// <remarks>
		/// The generator stands at the farm's middle, which a pen can be too far from to be looked up
		/// from, so it's found from the farm the point is in
		/// </remarks>
		/// <param name="position">The point, like where a pen's spawner stands</param>
		/// <returns>True when it is</returns>
		public static bool AwaitsVikings(Vector3 position)
		{
			Location farm = FarmSpawns.FindFarm(position);
			return(farm != null && Awaiting(VillageRespawn.FindGenerator(farm.transform.position)));
		}

		/// <summary>
		/// Tames the wild animals a village's pens spawned, and sets its livestock up to fight off enemies - called right
		/// before a new village's first vikings are spawned, so they never see the animals as wild ones to fight
		/// </summary>
		/// <param name="village">The village</param>
		public static void TamePens(Village village)
		{
			if (ZNetScene.instance != null)
			{
				TamePens(new List<Village> { village });
			}
		}

		/// <summary>
		/// Checks whether a point is in a loaded village with PC vikings, whose pens' animals are its livestock
		/// </summary>
		/// <param name="position">The point</param>
		/// <returns>True when it is</returns>
		public static bool InKeptVillage(Vector3 position)
		{
			foreach (Village village in Village.Loaded())
			{
				if (village.DistanceOutside(position) <= Village.PieceMargin && village.Vikings().Count > 0)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Tames the wild animals the loaded farms' pens in some villages spawned, and sets their livestock up to fight
		/// off enemies - going through the game's own list of loaded spawners, as a city has tens of thousands of other
		/// objects loaded around it
		/// </summary>
		/// <param name="villages">The villages</param>
		private static void TamePens(List<Village> villages)
		{
			if (villages.Count == 0)
			{
				return;
			}
			List<CreatureSpawner> spawners = CreatureSpawner.m_creatureSpawners;
			for (int i = spawners.Count - 1; i >= 0; i--)
			{
				CreatureSpawner spawner = spawners[i];
				if (spawner == null || spawner.m_nview == null || !spawner.m_nview.IsValid())
				{
					continue;
				}
				ZDO zdo = spawner.m_nview.GetZDO();
				Vector3 position = zdo.GetPosition();
				bool near = false;
				foreach (Village village in villages)
				{
					if (village.DistanceOutside(position) <= Village.PieceMargin)
					{
						near = true;
						break;
					}
				}
				if (!near)
				{
					continue;
				}
				if (Livestock.KeepsLivestock(spawner))
				{
					Tame(zdo.GetConnectionZDOID(ZDOExtraData.ConnectionType.Spawned));
				}
			}
		}

		/// <summary>
		/// Tames an animal a farm's pen spawned when it's wild, alive, not a zombie, and owned by this client, and sets up
		/// livestock to fight off enemies (see Guard), or a calm animal to wander only a few meters (see Livestock.Settle)
		/// </summary>
		/// <remarks>
		/// A hen comes out of its spawner already tame (see Livestock.StartsTamed), so one that isn't livestock yet is
		/// taken in the same as a wild one, while an animal a player tamed is left theirs
		/// </remarks>
		/// <param name="spawned">The animal's ZDO, or ZDOID.None when the spawner has none</param>
		private static void Tame(ZDOID spawned)
		{
			if (spawned == ZDOID.None)
			{
				return;
			}
			GameObject found = ZNetScene.instance.FindInstance(spawned);
			Character animal = ((found != null) ? found.GetComponent<Character>() : null);
			if (animal == null || animal.IsDead() || !Livestock.Keepable(animal) || ZombieState.IsZombie(animal))
			{
				return;
			}
			if (animal.IsTamed() && (FarmSpawns.IsLivestock(animal) || !Livestock.StartsTamed(animal)))
			{
				if (FarmSpawns.IsLivestock(animal))
				{
					Guard(animal);
					Livestock.Settle(animal);
				}
				return;
			}
			if (animal.m_nview == null || !animal.m_nview.IsValid() || !animal.m_nview.IsOwner())
			{
				return;
			}
			animal.m_nview.GetZDO().Set(FarmSpawns.LivestockKey, true);
			animal.SetTamed(true);
			Guard(animal);
			Livestock.Settle(animal);
			Plugin.Log.LogInfo("Tamed the " + animal.GetHoverName() + " at " + Coords.Of(animal.transform.position) + " as a farm's livestock");
		}

		/// <summary>
		/// Puts the AI of every loaded livestock, its deer's sounds and the farms' animal spawners back as their prefabs
		/// have them, for when the mod is turned off - Update and the spawners' patch set them up again once it's on - and
		/// has the animals this client owns keep to where they spawned, as the game's spawners set them to
		/// </summary>
		public static void PutBackAll()
		{
			if (ZNetScene.instance == null)
			{
				return;
			}
			foreach (Character animal in Character.GetAllCharacters())
			{
				if (animal == null || !FarmSpawns.IsLivestock(animal))
				{
					continue;
				}
				if (DeerSnort.IsDeer(animal.gameObject))
				{
					DeerSnort.PutBack(animal);
				}
				GameObject prefab = ZNetScene.instance.GetPrefab(Utils.GetPrefabName(animal.gameObject));
				BaseAI ai = animal.GetBaseAI();
				BaseAI original = ((prefab != null) ? prefab.GetComponent<BaseAI>() : null);
				if (ai == null || original == null)
				{
					continue;
				}
				ai.m_randomMoveRange = original.m_randomMoveRange;
				ai.m_randomMoveInterval = original.m_randomMoveInterval;
				if (animal.m_nview.IsOwner() && animal.m_nview.GetZDO().GetBool(ZDOVars.s_patrol))
				{
					ai.SetPatrolPoint(ai.m_spawnPoint);
				}
				if (ai is MonsterAI monster && original is MonsterAI originalMonster)
				{
					monster.m_fleeIfNotAlerted = originalMonster.m_fleeIfNotAlerted;
					monster.m_afraidOfFire = originalMonster.m_afraidOfFire;
					monster.m_avoidFire = originalMonster.m_avoidFire;
					monster.m_alertRange = originalMonster.m_alertRange;
				}
			}
			foreach (CreatureSpawner spawner in Object.FindObjectsByType<CreatureSpawner>(FindObjectsSortMode.None))
			{
				if (!Livestock.KeepsLivestock(spawner))
				{
					continue;
				}
				GameObject prefab = ZNetScene.instance.GetPrefab(Utils.GetPrefabName(spawner.gameObject));
				CreatureSpawner original = ((prefab != null) ? prefab.GetComponent<CreatureSpawner>() : null);
				if (original != null)
				{
					spawner.m_creaturePrefab = original.m_creaturePrefab;
					spawner.m_spawnInPlayerBase = original.m_spawnInPlayerBase;
					spawner.m_respawnTimeMinuts = original.m_respawnTimeMinuts;
				}
			}
		}

		/// <summary>
		/// Sets livestock's AI up to fight the enemies that come near its pen rather than run from them - it neither runs
		/// from an enemy it isn't alerted to nor lets go of one near a fire, though it still keeps out of the flames, and
		/// goes for one within GuardRange of its pen's middle
		/// </summary>
		/// <param name="animal">The livestock</param>
		private static void Guard(Character animal)
		{
			MonsterAI ai = animal.GetBaseAI() as MonsterAI;
			if (ai == null || (!ai.m_fleeIfNotAlerted && !ai.m_afraidOfFire && ai.m_alertRange >= GuardRange))
			{
				return;
			}
			ai.m_fleeIfNotAlerted = false;
			ai.m_afraidOfFire = false;
			ai.m_avoidFire = true;
			ai.m_alertRange = Mathf.Max(ai.m_alertRange, GuardRange);
		}
	}
}
