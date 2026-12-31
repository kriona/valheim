using System.Collections.Generic;
using UnityEngine;

namespace ZombieApocalypse
{
	/// <summary>
	/// Keeps the dead the safe circle keeps out (see SafeCircle.KeepsOut) from hunting anyone inside it or walking into
	/// it
	/// </summary>
	/// <remarks>
	/// A monster's AI turns back from a trader's camp through the game's no-monster areas - when it has nothing to
	/// fight near one, it runs from the area's center. The safe circle can't be one of those areas, since they keep out
	/// every monster, so while one of the dead updates, the circle answers the game's question in their place with a
	/// marker at its center that the game never lists among its areas. What's inside is dropped as a target, and left
	/// out when the dead look for one
	/// </remarks>
	internal static class SafeCircleAI
	{
		/// <summary>
		/// The farthest a creature hunting players looks for one, as BaseAI.FindEnemy has it
		/// </summary>
		private const float HuntRange = 200f;

		/// <summary>
		/// How far outside the edge a Skelett waits for the player it follows
		/// </summary>
		private const float WaitDistance = 5f;

		/// <summary>
		/// How many meters around the circle a Skelett heads at a time
		/// </summary>
		private const float AroundStep = 30f;

		/// <summary>
		/// How far a Skelett has to go before it runs, as BaseAI.Follow has it
		/// </summary>
		private const float RunDistance = 10f;

		/// <summary>
		/// The monster whose AI is updating, or null between updates
		/// </summary>
		private static MonsterAI updating;

		/// <summary>
		/// The inactive area at the circle's center, which the dead run from
		/// </summary>
		private static EffectArea marker;

		/// <summary>
		/// Notes the monster whose AI is about to update
		/// </summary>
		/// <param name="ai">The monster's AI</param>
		public static void Begin(MonsterAI ai)
		{
			updating = ai;
		}

		/// <summary>
		/// Forgets the monster once its AI has updated
		/// </summary>
		public static void End()
		{
			updating = null;
		}

		/// <summary>
		/// Gives the area a monster with nothing to fight runs from when it's at the safe circle, while one of the dead
		/// updates
		/// </summary>
		/// <param name="point">Where the monster stands</param>
		/// <returns>The marker at the circle's center, or null when the monster isn't one of the dead at the circle</returns>
		public static EffectArea TurnBackFrom(Vector3 point)
		{
			if (updating == null || !SafeCircle.TurnsBack(point) || !SafeCircle.KeepsOut(updating.m_character))
			{
				return(null);
			}
			return(Marker());
		}

		/// <summary>
		/// Runs one of the dead with nothing to fight away from the circle's center when it's at the circle, as the
		/// game's MonsterAI runs a monster from a trader's camp - for the zombie animals, whose AI is the mod's own (see
		/// ZombieCharge)
		/// </summary>
		/// <param name="ai">The creature's AI</param>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>True when it turns back</returns>
		public static bool TurnBack(BaseAI ai, float dt)
		{
			if (!SafeCircle.TurnsBack(ai.transform.position) || !SafeCircle.KeepsOut(ai.m_character))
			{
				return(false);
			}
			ai.Flee(dt, Marker().transform.position);
			return(true);
		}

		/// <summary>
		/// Walks a Skelett following a player around the circle in place of through it, waiting outside the wall at the
		/// spot nearest a player who is inside
		/// </summary>
		/// <param name="ai">The creature's AI</param>
		/// <param name="target">Who it follows</param>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>True when the circle is in the way, false to follow as usual</returns>
		public static bool FollowAround(BaseAI ai, GameObject target, float dt)
		{
			Vector3 from = ai.transform.position;
			Vector3 to = target.transform.position;
			if (!SafeCircle.Active() || from.y > CircleMath.InteriorHeight || to.y > CircleMath.InteriorHeight || !SafeCircle.KeepsOut(ai.m_character))
			{
				return(false);
			}
			SafeCircle.TryGetCenter(out Vector3 center);
			if (!CircleMath.Crosses(center, SafeCircle.Radius, from, to))
			{
				return(false);
			}
			Vector3 point = CircleMath.WayAround(center, SafeCircle.Radius + WaitDistance, AroundStep, from, to);
			point.y = ((ZoneSystem.instance.GetSolidHeight(point, out float height)) ? height : from.y);
			ai.MoveTo(dt, point, 0f, Utils.DistanceXZ(point, from) > RunDistance);
			return(true);
		}

		/// <summary>
		/// Gets the marker at the circle's center, making it the first time - inactive, so it never wakes and joins the
		/// game's areas
		/// </summary>
		/// <returns>The marker</returns>
		private static EffectArea Marker()
		{
			if (marker == null)
			{
				GameObject go = new GameObject("ZombieApocalypse_SafeCircleCenter");
				go.SetActive(false);
				Object.DontDestroyOnLoad(go);
				marker = go.AddComponent<EffectArea>();
			}
			SafeCircle.TryGetCenter(out Vector3 center);
			marker.transform.position = center;
			return(marker);
		}

		/// <summary>
		/// Drops the target one of the dead has picked when it's inside the circle - a creature, a player or a player's
		/// building
		/// </summary>
		/// <param name="ai">The monster's AI, right after it picked its target</param>
		/// <param name="canHearTarget">Whether it hears its target, false once the target is dropped</param>
		/// <param name="canSeeTarget">Whether it sees its target, false once the target is dropped</param>
		public static void DropSheltered(MonsterAI ai, ref bool canHearTarget, ref bool canSeeTarget)
		{
			if (ai.m_targetCreature == null && ai.m_targetStatic == null)
			{
				return;
			}
			if (!SafeCircle.KeepsOut(ai.m_character))
			{
				return;
			}
			if (ai.m_targetCreature != null && SafeCircle.Shelters(ai.m_targetCreature))
			{
				ai.m_targetCreature = null;
				ai.SetTargetInfo(ZDOID.None);
				canHearTarget = false;
				canSeeTarget = false;
			}
			if (ai.m_targetStatic != null && SafeCircle.Contains(ai.m_targetStatic.transform.position))
			{
				ai.m_targetStatic = null;
			}
		}

		/// <summary>
		/// Finds the nearest enemy one of the dead can sense outside the circle, or the nearest player outside it for one
		/// hunting players, as BaseAI.FindEnemy does with the circle's sheltered left out
		/// </summary>
		/// <param name="ai">The creature's AI</param>
		/// <returns>The enemy, or null when there's none</returns>
		public static Character FindUnsheltered(BaseAI ai)
		{
			Character me = ai.m_character;
			Character closest = null;
			float closestDistance = float.MaxValue;
			foreach (Character other in Character.GetAllCharacters())
			{
				if (!BaseAI.IsEnemy(me, other) || other.IsDead() || (other == Player.m_localPlayer && CinematicsManager.IsPlaying()) || other.m_aiSkipTarget || SafeCircle.Shelters(other))
				{
					continue;
				}
				BaseAI otherAI = other.GetBaseAI();
				if ((otherAI != null && otherAI.IsSleeping()) || !ai.CanSenseTarget(other))
				{
					continue;
				}
				float distance = Vector3.Distance(other.transform.position, ai.transform.position);
				if (distance < closestDistance)
				{
					closest = other;
					closestDistance = distance;
				}
			}
			if (closest == null && ai.HuntPlayer())
			{
				closest = ClosestUnshelteredPlayer(ai.transform.position);
			}
			return(closest);
		}

		/// <summary>
		/// Finds the nearest player within HuntRange outside the circle, leaving out one flying in debug mode or in ghost
		/// mode as BaseAI.FindEnemy does
		/// </summary>
		/// <param name="position">Where to look from</param>
		/// <returns>The player, or null when there's none</returns>
		private static Player ClosestUnshelteredPlayer(Vector3 position)
		{
			Player closest = null;
			float closestDistance = HuntRange;
			List<Player> players = Player.GetAllPlayers();
			foreach (Player player in players)
			{
				if (player.InDebugFlyMode() || player.InGhostMode() || SafeCircle.Shelters(player))
				{
					continue;
				}
				float distance = Vector3.Distance(player.transform.position, position);
				if (distance < closestDistance)
				{
					closest = player;
					closestDistance = distance;
				}
			}
			return(closest);
		}
	}
}
