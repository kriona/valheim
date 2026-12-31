using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Stepping back onto a room's floor out of a pocket between its furniture and a wall, too narrow for navmesh, where
	/// every path starts past the wall (see Pockets)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Whether the viking has looked since it last got anywhere (see CheckStuck) for a way out of a pocket between
		/// furniture and a wall (see StepOutOfPocket), so it looks once each time it's held up
		/// </summary>
		private bool pocketTried;

		/// <summary>
		/// How many spots around a viking in a pocket are checked for joining the house's floor, as each check searches
		/// the navmesh
		/// </summary>
		private const int PocketFloorTries = 4;

		/// <summary>
		/// Steps a held-up viking out of a pocket between a room's furniture and its wall - standing on the floor of one
		/// of the village's houses with the nearest navmesh, where the game starts its paths, out of sight past a wall
		/// (see Pockets.Caught) - back onto the navmesh of the room it's in (see PocketWayOut). It leaves alone one that's
		/// lying, sitting or riding, in the air or the water, jumping, on a boat, a cart, a ladder or on top of furniture,
		/// and one at a doorway
		/// </summary>
		/// <param name="toward">Where it's going, for the log</param>
		/// <returns>True when it stepped out</returns>
		private bool StepOutOfPocket(Vector3 toward)
		{
			if (village == null || Pathfinding.instance == null || attachPoint != null || inBed || humanoid.IsAttached() || !humanoid.IsOnGround() || humanoid.InWater() || hopPhase != HopPhase.None || humanoid.GetStandingOnShip() != null)
			{
				return(false);
			}
			Vector3 feet = transform.position;
			if (NavmeshPoints.FindValidPoint(out Vector3 _, feet, Pockets.Edge, ai.m_pathAgentType))
			{
				return(false);
			}
			if (!NavmeshPoints.FindValidPoint(out Vector3 nearest, feet, Pockets.Reach, ai.m_pathAgentType) || !Pockets.Caught(Vector3.Distance(feet, nearest), VikingDoors.InSight(feet, nearest, null)))
			{
				return(false);
			}
			if (VikingDoors.IsCrossing(humanoid) || VikingDoors.IsWaiting(humanoid) || VikingDoors.NearDoorway(feet) || LadderLinks.OnLadder(feet, out LadderRuns.Ladder _))
			{
				return(false);
			}
			Collider under = humanoid.m_lastGroundCollider;
			if (under != null && under.GetComponentInParent<Vagon>() != null)
			{
				return(false);
			}
			WearNTear furniture = FurnitureTops.Under((under != null) ? under.GetComponentInParent<WearNTear>() : null);
			if (furniture != null && FurnitureTops.OnTop(feet.y, furniture.transform.position.y))
			{
				return(false);
			}
			if (!village.HouseAround(feet, 0f, out VillagePaths.House _) || !PocketWayOut(feet, out Vector3 spot))
			{
				return(false);
			}
			Vector3 toNearest = nearest - feet;
			toNearest.y = 0f;
			float across = toNearest.magnitude;
			bool report = (TestLog.On || Player.m_debugMode);
			string between = ((report && across > 0.01f) ? FirstAlong(KneeProbeHeight, toNearest / across, across) : "a floor");
			Vector3 put = PutAt(spot);
			TestLog.Count("Troubles", "stepped out of a pocket between furniture and a wall");
			if (report)
			{
				Character enemy = ai.m_targetCreature;
				Plugin.Log.LogInfo("Pocket: " + TestLog.Label(humanoid) + " at " + Coords.Of(feet, "F1") + " was held up on its way to " + Coords.Of(toward, "F1") + ", its nearest navmesh at " + Coords.Of(nearest, "F1") + ", " + across.ToString("F1") + "m off with " + between + " between, so it steps back onto the room's floor at " + Coords.Of(put, "F1") + ", " + Utils.DistanceXZ(feet, put).ToString("F1") + "m off - job: " + ((job != null) ? job.Describe() : "none") + ((enemy != null) ? ", fighting " + TestLog.Name(enemy) : ""));
			}
			return(true);
		}

		/// <summary>
		/// Finds where a viking caught in a pocket steps out to - the nearest of the spots around it (see Pockets.Spots)
		/// on the navmesh at its floor's height, in the same room with only furniture between (see OnlyFurnitureBetween),
		/// with room for its body, clear of flames, and joining the floor of the house it's in
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="spot">Set to the spot, on the navmesh</param>
		/// <returns>False when there's none</returns>
		private bool PocketWayOut(Vector3 feet, out Vector3 spot)
		{
			spot = feet;
			int tries = 0;
			foreach (Vector3 point in Pockets.Spots(feet))
			{
				if (!NavmeshPoints.FindValidPoint(out Vector3 valid, point, SidestepSnap, ai.m_pathAgentType) || Mathf.Abs(valid.y - feet.y) > SidestepRise)
				{
					continue;
				}
				if (!OnlyFurnitureBetween(feet, valid) || !ChairStand.StandsAt(valid, feet.y, humanoid.m_collider, out Vector3 _) || Village.NearFlames(valid))
				{
					continue;
				}
				if (!VikingDoors.InOneRoom(feet, valid))
				{
					continue;
				}
				if (JoinsFloorOf(valid, feet))
				{
					spot = valid;
					return(true);
				}
				tries++;
				if (tries >= PocketFloorTries)
				{
					return(false);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether nothing but low furniture stands between two spots on a floor - nothing at all at any of the
		/// SightHeights, and no fence, low wall or door (see Hoppable) or anything not built at a fence's heights
		/// </summary>
		/// <param name="from">One spot</param>
		/// <param name="to">The other</param>
		/// <returns>True when that's all there is</returns>
		private static bool OnlyFurnitureBetween(Vector3 from, Vector3 to)
		{
			EnsureHopMask();
			foreach (float height in VikingDoors.SightHeights)
			{
				if (Physics.Linecast(from + Vector3.up * height, to + Vector3.up * height, hopMask, QueryTriggerInteraction.Ignore))
				{
					return(false);
				}
			}
			Vector3 line = to - from;
			float length = line.magnitude;
			if (length < 0.01f)
			{
				return(true);
			}
			foreach (float height in FenceHeights)
			{
				foreach (RaycastHit hit in Physics.RaycastAll(from + Vector3.up * height, line / length, length, hopMask, QueryTriggerInteraction.Ignore))
				{
					if (hit.collider.GetComponentInParent<WearNTear>() == null || Hoppable(hit.collider))
					{
						return(false);
					}
				}
			}
			return(true);
		}
	}
}
