using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The enemies near a village that hold back its quests, picking one or setting one out (see VillageQuests.Pick and
	/// LookAt) - every enemy within Reach of its edge the PC vikings would fight (see Village.FindHoldingEnemies), or for a
	/// city every one inside its walls, and those by its gates while every gate has one (see CityGates.GateHolders), as
	/// its quests leave by a gate no enemy holds (see VillageQuests.ExitOf), while one leaving through a portal inside
	/// the walls is held back only by those inside them (see HoldingBack) - but for one after no one outside a village
	/// without walls, which holds them back only within IdleReach of its edge (see IdleNear), and one that has been after
	/// no one outside the village's walls - or its ground, for a village without walls - for VillageRespawn.EnemyPatience,
	/// which doesn't - noted for the village's or city's PC vikings to go after while they hold a quest back (see
	/// VillageLife.UpdateClearWay)
	/// </summary>
	internal static class QuestHold
	{
		/// <summary>
		/// How far past a village's edge an enemy holds back its quests, in meters
		/// </summary>
		internal const float Reach = 30f;

		/// <summary>
		/// How far past the edge of a village without walls an enemy after no one holds back its quests, in meters - as
		/// near as one keeps a viking from coming back
		/// </summary>
		internal const float IdleReach = VillageRespawn.EnemyReach;

		/// <summary>
		/// How long a look at a village's enemies, or a quest held back by them, still counts, in seconds - two of the
		/// village's looks at its quests, which come every 10 seconds
		/// </summary>
		internal const float Keep = 20f;

		/// <summary>
		/// What was last seen of the enemies near a village - those holding its quests back, whether they hold every gate
		/// of a city, when they were last looked for and when a quest was last held back by them, by Time.time, since when
		/// each enemy near has been after no one, by its ZDO, and those that waited out EnemyPatience, already written to
		/// the log - both kept for one that wandered out of reach while it's still idle (see CarryOver)
		/// </summary>
		private class Hold
		{
			public List<Character> Enemies = new List<Character>();
			public bool GatesHeld;
			public float LookedAt = float.MinValue;
			public float HeldAt = float.MinValue;
			public Dictionary<ZDOID, float> IdleSince = new Dictionary<ZDOID, float>();
			public HashSet<ZDOID> WaitedOut = new HashSet<ZDOID>();
		}

		/// <summary>
		/// What was last seen of the enemies near each village this client runs, by its ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, Hold> holds = new Dictionary<ZDOID, Hold>();

		/// <summary>
		/// Finds the enemies near a village that hold back its quests (see Holds), noting them, and since when each has
		/// been after no one - writing to the log once when one stops holding them back, having waited out EnemyPatience
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <returns>The enemies holding its quests back</returns>
		public static List<Character> Look(Village village)
		{
			ZDOID id = village.Zdo.m_uid;
			if (!holds.TryGetValue(id, out Hold hold))
			{
				hold = new Hold();
				holds[id] = hold;
			}
			float now = Time.time;
			// A look missed means the village wasn't run here in between, so how long its enemies were after no one starts
			// over
			bool carried = Fresh(hold.LookedAt, now);
			Dictionary<ZDOID, float> idleSince = new Dictionary<ZDOID, float>();
			HashSet<ZDOID> waitedOut = new HashSet<ZDOID>();
			List<Character> holding = new List<Character>();
			List<Character> found = village.FindHoldingEnemies(Reach);
			// A city's quests leave by a gate no enemy holds, so those by its gates outside its walls are weighed too, and
			// hold them back only while every gate has one
			List<List<Character>> byGate = (village.IsCity() ? CityGates.GateHolders(village) : null);
			if (byGate != null)
			{
				foreach (List<Character> atGate in byGate)
				{
					found.AddRange(atGate.FindAll((Character enemy) => !found.Contains(enemy)));
				}
			}
			foreach (Character enemy in found)
			{
				ZDOID enemyId = enemy.GetZDOID();
				bool after = VillageLife.AfterSomeone(enemy);
				float since = ((carried && !after && hold.IdleSince.TryGetValue(enemyId, out float noted)) ? noted : now);
				idleSince[enemyId] = since;
				bool near = IdleNear(village.IsCity(), village.DistanceOutside(enemy.transform.position));
				if (Holds(after, Inside(village, enemy.transform.position), near, since, now))
				{
					holding.Add(enemy);
					continue;
				}
				// One idling too far off to hold them back isn't waited out there, but one waited out nearer the edge stays so
				// when it wanders off, so it isn't written to the log again as it comes back
				if (!near)
				{
					if (carried && hold.WaitedOut.Contains(enemyId))
					{
						waitedOut.Add(enemyId);
					}
					continue;
				}
				waitedOut.Add(enemyId);
				if (!hold.WaitedOut.Contains(enemyId))
				{
					Plugin.Log.LogInfo("Quest: the village at " + Coords.Of(village.Farm) + " no longer waits on " + VillageQuests.EnemyPhrase(village, enemy) + " - after no one outside its walls for " + (now - since).ToString("F0") + "s");
					TestLog.Count("Quests", "enemy after no one outside the walls waited out");
				}
			}
			if (carried)
			{
				CarryOver(hold.IdleSince, hold.WaitedOut, idleSince, waitedOut, StillIdle);
			}
			bool gatesHeld = (byGate != null && EveryGateHeld(byGate, (Character enemy) => holding.Contains(enemy)));
			if (byGate != null && !gatesHeld)
			{
				holding.RemoveAll((Character enemy) => !Inside(village, enemy.transform.position));
			}
			hold.Enemies = holding;
			hold.GatesHeld = gatesHeld;
			hold.IdleSince = idleSince;
			hold.WaitedOut = waitedOut;
			hold.LookedAt = now;
			return(holding);
		}

		/// <summary>
		/// Checks whether an enemy is still about and after no one - loaded, alive and not after anyone or anything (see
		/// VillageLife.AfterSomeone)
		/// </summary>
		/// <param name="id">The enemy's ZDO</param>
		/// <returns>True when it is</returns>
		private static bool StillIdle(ZDOID id)
		{
			GameObject found = ZNetScene.instance.FindInstance(id);
			Character enemy = ((found != null) ? found.GetComponent<Character>() : null);
			return(enemy != null && !enemy.IsDead() && !VillageLife.AfterSomeone(enemy));
		}

		/// <summary>
		/// Carries over what was noted of the enemies a look didn't find - since when each has been after no one, and
		/// whether it waited out EnemyPatience - while they're still idle, so one wandering in and out of Reach keeps its
		/// time
		/// </summary>
		/// <typeparam name="T">What an enemy is told by</typeparam>
		/// <param name="notedSince">Since when each enemy had been after no one, as the last look noted it</param>
		/// <param name="notedOut">Those that had waited out EnemyPatience, as the last look noted them</param>
		/// <param name="idleSince">Since when each enemy this look found has been after no one, added to</param>
		/// <param name="waitedOut">Those this look found that waited out EnemyPatience, added to</param>
		/// <param name="stillIdle">Checks whether an enemy is still about and after no one (see StillIdle)</param>
		internal static void CarryOver<T>(Dictionary<T, float> notedSince, HashSet<T> notedOut, Dictionary<T, float> idleSince, HashSet<T> waitedOut, System.Predicate<T> stillIdle)
		{
			foreach (KeyValuePair<T, float> noted in notedSince)
			{
				if (idleSince.ContainsKey(noted.Key) || !stillIdle(noted.Key))
				{
					continue;
				}
				idleSince[noted.Key] = noted.Value;
				if (notedOut.Contains(noted.Key))
				{
					waitedOut.Add(noted.Key);
				}
			}
		}

		/// <summary>
		/// Finds which of the enemies holding back a village's quests hold one back by the way it leaves (see the other
		/// HoldingBack)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="enemies">The enemies holding its quests back (see Look)</param>
		/// <param name="byPortal">Whether the quest leaves through a portal inside a city's walls</param>
		/// <returns>The enemies holding it back</returns>
		public static List<Character> HoldingBack(Village village, List<Character> enemies, bool byPortal)
		{
			return(HoldingBack(enemies, (Character enemy) => Inside(village, enemy.transform.position), byPortal));
		}

		/// <summary>
		/// Picks which of the enemies holding back a village's quests hold one back by the way it leaves - all of them one
		/// going by the road, and only those inside the walls one leaving through a portal there, which needs no gate and
		/// whose way to the portal is all inside
		/// </summary>
		/// <typeparam name="T">What an enemy is told by</typeparam>
		/// <param name="enemies">The enemies holding the village's quests back</param>
		/// <param name="inside">Checks whether an enemy is inside the walls</param>
		/// <param name="byPortal">Whether the quest leaves through a portal inside the walls</param>
		/// <returns>The enemies holding it back</returns>
		internal static List<T> HoldingBack<T>(List<T> enemies, System.Predicate<T> inside, bool byPortal)
		{
			return(byPortal ? enemies.FindAll(inside) : enemies);
		}

		/// <summary>
		/// Checks whether enemies held every gate of a city at its last look, so no quest can set out by the road (see
		/// EveryGateHeld). Only a village this client runs is known
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when they did, false for a village that isn't a city</returns>
		public static bool GatesHeld(Village village)
		{
			return(holds.TryGetValue(village.Zdo.m_uid, out Hold hold) && hold.GatesHeld && Fresh(hold.LookedAt, Time.time));
		}

		/// <summary>
		/// Notes that one of a village's quests was held back by the enemies last found holding them (see Look), so its
		/// PC vikings go after them (see HeldBy)
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		public static void Held(Village village)
		{
			if (holds.TryGetValue(village.Zdo.m_uid, out Hold hold))
			{
				hold.HeldAt = Time.time;
			}
		}

		/// <summary>
		/// Gets the enemies holding back one of a village's quests, as its last look found them - while a quest was held
		/// back within Keep seconds, and only those still alive. Only a village this client runs is known
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The enemies, or an empty list when none holds a quest back</returns>
		public static List<Character> HeldBy(Village village)
		{
			List<Character> enemies = new List<Character>();
			if (!holds.TryGetValue(village.Zdo.m_uid, out Hold hold) || !Fresh(hold.HeldAt, Time.time))
			{
				return(enemies);
			}
			foreach (Character enemy in hold.Enemies)
			{
				if (enemy != null && !enemy.IsDead())
				{
					enemies.Add(enemy);
				}
			}
			return(enemies);
		}

		/// <summary>
		/// Forgets what was seen of every village's enemies, for the world being left
		/// </summary>
		public static void Forget()
		{
			holds.Clear();
		}

		/// <summary>
		/// Checks whether a point is inside a village's walls - a city's, or the ground of a village without walls
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		private static bool Inside(Village village, Vector3 point)
		{
			return(village.IsCity() ? CityBounds.Inside(village, point) : village.Contains(point));
		}

		/// <summary>
		/// Works out whether an enemy near a village holds back its quests - one after someone or something, one inside
		/// its walls, or one near enough that has been after no one for less than VillageRespawn.EnemyPatience, so one
		/// idling outside that no viking gets to, like one out of reach, doesn't hold them back for good
		/// </summary>
		/// <param name="afterSomeone">Whether it's after anyone or anything (see VillageLife.AfterSomeone)</param>
		/// <param name="inside">Whether it's inside the village's walls (see Inside)</param>
		/// <param name="near">Whether it's near enough to hold them back while after no one (see IdleNear)</param>
		/// <param name="idleSince">Since when it has been after no one, in seconds</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>True when it does</returns>
		internal static bool Holds(bool afterSomeone, bool inside, bool near, float idleSince, float now)
		{
			return(afterSomeone || inside || (near && now - idleSince < VillageRespawn.EnemyPatience));
		}

		/// <summary>
		/// Works out whether an enemy is near enough to a village to hold back its quests while it's after no one - within
		/// IdleReach of the edge of a village without walls, or anywhere it's weighed near a city, as those outside its
		/// walls are only weighed by its gates (see CityGates.GateHolders)
		/// </summary>
		/// <param name="city">Whether the village is a city</param>
		/// <param name="outside">How far past the village's edge the enemy is, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool IdleNear(bool city, float outside)
		{
			return(city || outside <= IdleReach);
		}

		/// <summary>
		/// Checks whether every one of a city's gates is held - each with an enemy by it that holds the quests back - so
		/// none is left for them to leave by
		/// </summary>
		/// <typeparam name="T">What an enemy is told by</typeparam>
		/// <param name="byGate">The enemies by each gate (see CityGates.GateHolders)</param>
		/// <param name="holds">Checks whether an enemy holds the quests back</param>
		/// <returns>True when every gate is held, false too for a city with no gates</returns>
		internal static bool EveryGateHeld<T>(List<List<T>> byGate, System.Predicate<T> holds)
		{
			if (byGate.Count == 0)
			{
				return(false);
			}
			foreach (List<T> atGate in byGate)
			{
				if (!atGate.Exists(holds))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether something noted at a time still counts - no more than Keep seconds ago
		/// </summary>
		/// <param name="at">When it was noted, in seconds</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>True when it does</returns>
		internal static bool Fresh(float at, float now)
		{
			return(now - at <= Keep);
		}
	}
}
