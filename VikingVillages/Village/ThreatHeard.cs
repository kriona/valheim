using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Who has heard of an enemy - each call for help about it, where and when, noted on every client as it arrives
	/// (see VillageSignals.OnDistress) - so a viking only shouts about an enemy while someone near it hasn't heard of it
	/// </summary>
	/// <remarks>
	/// A call for help goes out to every client as someone is hurt and with every shout, so those near a fight keep
	/// hearing of the enemy while it goes on. A shout skipped for everyone having heard still sends its call, which
	/// brings the vikings to help
	/// </remarks>
	internal static class ThreatHeard
	{
		/// <summary>
		/// How near a call has to be for a viking or player to hear it, in meters - as far as a call brings the vikings to
		/// help (see VillageLife.DefendRange)
		/// </summary>
		internal const float Reach = 30f;

		/// <summary>
		/// How long a call keeps those who heard it knowing of the enemy, in seconds
		/// </summary>
		internal const float Memory = 30f;

		/// <summary>
		/// The most calls kept for each enemy, the latest
		/// </summary>
		internal const int MostCalls = 16;

		/// <summary>
		/// A call about an enemy - where it came from, and when, in Time.time seconds
		/// </summary>
		internal struct Call
		{
			public Vector3 Where;
			public float At;
		}

		/// <summary>
		/// The calls heard on this client, by the enemy's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, List<Call>> calls = new Dictionary<ZDOID, List<Call>>();

		/// <summary>
		/// Notes a call about an enemy heard on this client
		/// </summary>
		/// <param name="enemy">The enemy's ZDO</param>
		/// <param name="where">Where the call came from</param>
		public static void Note(ZDOID enemy, Vector3 where)
		{
			Note(calls, enemy, where, Time.time);
		}

		/// <summary>
		/// Notes a call about an enemy, keeping its latest MostCalls calls and forgetting the enemies whose last call is
		/// older than Memory
		/// </summary>
		/// <param name="heard">The calls, by the enemy's ZDO, added to and dropped from</param>
		/// <param name="enemy">The enemy's ZDO</param>
		/// <param name="where">Where the call came from</param>
		/// <param name="now">The time, in seconds</param>
		internal static void Note(Dictionary<ZDOID, List<Call>> heard, ZDOID enemy, Vector3 where, float now)
		{
			List<ZDOID> stale = new List<ZDOID>();
			foreach (KeyValuePair<ZDOID, List<Call>> entry in heard)
			{
				List<Call> list = entry.Value;
				if (list.Count == 0 || now - list[list.Count - 1].At >= Memory)
				{
					stale.Add(entry.Key);
				}
			}
			foreach (ZDOID old in stale)
			{
				heard.Remove(old);
			}
			if (!heard.TryGetValue(enemy, out List<Call> enemyCalls))
			{
				enemyCalls = new List<Call>();
				heard[enemy] = enemyCalls;
			}
			enemyCalls.Add(new Call { Where = where, At = now });
			if (enemyCalls.Count > MostCalls)
			{
				enemyCalls.RemoveAt(0);
			}
		}

		/// <summary>
		/// Checks whether someone standing at a place has heard of an enemy - within Reach of a call about it in the last
		/// Memory seconds
		/// </summary>
		/// <param name="heard">The calls, by the enemy's ZDO</param>
		/// <param name="enemy">The enemy's ZDO</param>
		/// <param name="at">Where they stand</param>
		/// <param name="now">The time, in seconds</param>
		/// <returns>True when they have</returns>
		internal static bool Heard(Dictionary<ZDOID, List<Call>> heard, ZDOID enemy, Vector3 at, float now)
		{
			if (!heard.TryGetValue(enemy, out List<Call> enemyCalls))
			{
				return(false);
			}
			foreach (Call call in enemyCalls)
			{
				if (now - call.At < Memory && Vector3.Distance(call.Where, at) <= Reach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether everyone a viking's shout about an enemy would reach has heard of it already - every awake
		/// viking of a village and every player within Reach of it but itself, those after the enemy or the enemy is
		/// after knowing of it too. With no one in reach, there's no one to tell
		/// </summary>
		/// <param name="shouter">The viking shouting</param>
		/// <param name="enemy">The enemy it shouts about</param>
		/// <returns>True when everyone has</returns>
		public static bool AllHeard(Character shouter, Character enemy)
		{
			if (shouter == null || enemy == null)
			{
				return(false);
			}
			ZDOID id = enemy.GetZDOID();
			Vector3 from = shouter.transform.position;
			float now = Time.time;
			BaseAI enemyAI = enemy.GetBaseAI();
			Character enemyTarget = ((enemyAI != null) ? enemyAI.GetTargetCreature() : null);
			foreach (VillageLife life in VillageLife.All)
			{
				Character other = ((life != null) ? life.Body() : null);
				if (other == null || other == shouter || other.IsDead() || Vector3.Distance(other.transform.position, from) > Reach || VikingSpeech.Asleep(other))
				{
					continue;
				}
				BaseAI otherAI = other.GetBaseAI();
				bool fighting = (other == enemyTarget || (otherAI != null && otherAI.GetTargetCreature() == enemy));
				if (!fighting && !Heard(calls, id, other.transform.position, now))
				{
					return(false);
				}
			}
			foreach (Player player in Player.GetAllPlayers())
			{
				if (player == null || player.IsDead() || Vector3.Distance(player.transform.position, from) > Reach)
				{
					continue;
				}
				if (player != enemyTarget && !Heard(calls, id, player.transform.position, now))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Forgets every call, for a new world
		/// </summary>
		public static void Clear()
		{
			calls.Clear();
		}
	}
}
