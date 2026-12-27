using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Vikings;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Checks whether a viking can roll some way safely - over open ground the navmesh covers all along, which leaves
	/// out ledges, deep water, lava, stakes and a city's moat, clear of fires, walls and anyone standing there, and never
	/// from a ship, a ladder, a roof or a city's walls
	/// </summary>
	internal static class RollGround
	{
		/// <summary>
		/// How much farther than a roll goes the way has to be clear, how near the viking the navmesh has to start, and how
		/// far past a fire's flames the roll keeps, in meters
		/// </summary>
		private const float Spare = 0.5f;
		private const float NavmeshReach = 0.6f;
		private const float FireMargin = 0.6f;

		/// <summary>
		/// The ball cast along the way to find walls and furniture, by its radius and its height above the ground, in
		/// meters
		/// </summary>
		private const float CastRadius = 0.35f;
		private const float CastHeight = 0.9f;

		/// <summary>
		/// How far apart the points checked for fires along the way are, in meters
		/// </summary>
		private const float FireStep = 0.8f;

		/// <summary>
		/// How much of two bodies' size is kept between a rolling viking and anyone in the way
		/// </summary>
		private const float BodyShare = 0.9f;

		/// <summary>
		/// How deep the water at the end can be, in meters
		/// </summary>
		private const float WadeDepth = 0.6f;

		/// <summary>
		/// The creatures near the viking, kept to save making a list each time
		/// </summary>
		private static readonly List<Character> near = new List<Character>();

		/// <summary>
		/// The layers a roll is stopped by, looked up on first use
		/// </summary>
		private static int blockMask;

		/// <summary>
		/// Says why where the viking stands is no place to roll from
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>Why, in a few words, or null when it can</returns>
		public static string WhyNotHere(LivingVikingBody viking)
		{
			Vector3 here = viking.transform.position;
			if (viking.GetStandingOnShip() != null)
			{
				return("on a ship");
			}
			if (LadderLinks.OverLadder(here, out LadderRuns.Ladder _))
			{
				return("on a ladder");
			}
			if (NavmeshRoofs.OnRoof(here))
			{
				return("on a roof");
			}
			if (viking.TryGetComponent(out VillageLife life) && life.UpOnCityWalls())
			{
				return("up on the walls");
			}
			return(null);
		}

		/// <summary>
		/// Says why the viking can't safely roll some way (see WhyNotHere for where it starts)
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="heading">The way, flat on the ground and of length 1</param>
		/// <returns>Why, in a few words, or null when it can</returns>
		public static string WhyNot(LivingVikingBody viking, Vector3 heading)
		{
			BaseAI ai = viking.GetBaseAI();
			VikingCore core = viking.GetComponent<VikingCore>();
			Pathfinding.AgentSettings settings = ((ai != null && core != null && Pathfinding.instance != null) ? Pathfinding.instance.GetSettings(ai.m_pathAgentType) : null);
			if (settings == null)
			{
				return("no navmesh");
			}
			Vector3 here = viking.transform.position;
			float length = DodgeRules.RollLength + Spare;
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = settings.m_areaMask & ~core.AvoidedAreas() };
			if (!NavMesh.SamplePosition(here, out NavMeshHit start, NavmeshReach, filter))
			{
				return("not on open ground");
			}
			if (NavMesh.Raycast(start.position, start.position + heading * length, out NavMeshHit end, filter))
			{
				return("the ground ends " + end.distance.ToString("F1") + "m on");
			}
			Collider under = viking.m_lastGroundCollider;
			bool onPiece = (under != null && under.GetComponent<Heightmap>() == null);
			if (DodgeRules.TooSteep(end.position.y - start.position.y, onPiece))
			{
				return("too steep");
			}
			if (Floating.GetLiquidLevel(end.position, 1f, LiquidType.Water) - end.position.y > WadeDepth)
			{
				return("into the water");
			}
			for (float along = FireStep; along <= length; along += FireStep)
			{
				if (FireSafety.ByFire(Vector3.Lerp(here, end.position, along / length), FireMargin))
				{
					return("by a fire");
				}
			}
			if (blockMask == 0)
			{
				blockMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "vehicle");
			}
			Vector3 lift = Vector3.up * CastHeight;
			Vector3 way = end.position - here;
			if (Physics.SphereCast(here + lift, CastRadius, way.normalized, out RaycastHit _, way.magnitude, blockMask, QueryTriggerInteraction.Ignore))
			{
				return("something is in the way");
			}
			near.Clear();
			Character.GetCharactersInRange(here, length + 3f, near);
			foreach (Character other in near)
			{
				if (other != viking && !other.IsDead() && DodgeRules.InWay(here, heading, DodgeRules.RollLength, other.transform.position, (BodyRadius(other) + BodyRadius(viking)) * BodyShare))
				{
					return("someone is in the way");
				}
			}
			return(null);
		}

		/// <summary>
		/// Gets how far a creature's body reaches from its middle, from its collider, since Character.GetRadius gives 1.7
		/// times that for anyone but a player
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>The distance, in meters</returns>
		private static float BodyRadius(Character character)
		{
			return(character.m_collider.radius * character.transform.localScale.x);
		}

		/// <summary>
		/// Finds the first of some ways the viking can safely roll
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="ways">The ways, best first, flat on the ground and of length 1</param>
		/// <param name="heading">Set to the way</param>
		/// <param name="why">Set to why it can't roll the first of them, or from where it stands, when it can roll none</param>
		/// <returns>True when there's one</returns>
		public static bool Find(LivingVikingBody viking, Vector3[] ways, out Vector3 heading, out string why)
		{
			heading = Vector3.zero;
			why = WhyNotHere(viking);
			if (why != null)
			{
				return(false);
			}
			foreach (Vector3 way in ways)
			{
				string not = WhyNot(viking, way);
				if (not == null)
				{
					heading = way;
					why = null;
					return(true);
				}
				why = (why ?? not);
			}
			return(false);
		}
	}
}
