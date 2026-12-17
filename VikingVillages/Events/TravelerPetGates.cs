using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Walks a traveler's mount carrying its Viking through the gates of a village's stake wall, which its own paths
	/// treat as a wall while they're shut - when the wall's ring stands between the mount and where it carries its rider,
	/// it walks to the point before the gate that makes the shortest way, opens the gate if it's shut, walks straight
	/// through to the point past it, and shuts the gate behind it once the gateway is clear
	/// </summary>
	internal static class TravelerPetGates
	{
		/// <summary>
		/// How far out from a gateway's middle, on either side, the mount lines up before going through and walks to past
		/// it, in meters - room for a lox's body clear of the gate's swinging leaves
		/// </summary>
		internal const float Approach = 3.5f;

		/// <summary>
		/// How close to the point before the gate the mount has to come to go through, in meters
		/// </summary>
		private const float LinedUp = 1.5f;

		/// <summary>
		/// How close to the point past the gate the mount has to come to be through, in meters, and how long it has at
		/// most, in seconds
		/// </summary>
		private const float ThroughReach = 1f;
		private const float CrossTimeout = 10f;

		/// <summary>
		/// How long a gate the mount opened is kept on its list to shut, in seconds, so one held open for ever is let go
		/// </summary>
		private const float ShutTimeout = 60f;

		/// <summary>
		/// How often a mount looks again for the gate its way goes through, in seconds
		/// </summary>
		private const float RouteRefresh = 0.5f;

		/// <summary>
		/// A mount's way through a gate - the gate, where it lines up and where it comes out, until when they're kept,
		/// whether it's crossing, and the gate it opened and still has to shut behind it
		/// </summary>
		private class GateState
		{
			public Door Gate;
			public Vector3 Before;
			public Vector3 Past;
			public float RouteUntil;
			public bool Crossing;
			public float CrossUntil;
			public Door Opened;
			public float OpenedUntil;
		}

		/// <summary>
		/// Each mount's way through a gate
		/// </summary>
		private static readonly ConditionalWeakTable<Character, GateState> states = new ConditionalWeakTable<Character, GateState>();

		/// <summary>
		/// Works out where a mount carrying its rider walks next on its way to a spot - through a stake wall's gate when
		/// the wall stands between them, opening it if it's shut and shutting the one it opened behind it
		/// </summary>
		/// <param name="mount">The mount, on its owner</param>
		/// <param name="to">Where it carries its rider</param>
		/// <param name="waypoint">Set to where it walks next - the spot when it needs no gate</param>
		/// <param name="direct">Set to whether it walks straight at the waypoint, through the gateway, rather than
		/// pathfinding</param>
		/// <returns>True when its way goes through a gate</returns>
		public static bool Steer(Character mount, Vector3 to, out Vector3 waypoint, out bool direct)
		{
			waypoint = to;
			direct = false;
			GateState state = states.GetOrCreateValue(mount);
			Vector3 position = mount.transform.position;
			ShutBehind(state, position);
			if (state.Crossing)
			{
				if (Time.time < state.CrossUntil && Utils.DistanceXZ(position, state.Past) > ThroughReach)
				{
					waypoint = state.Past;
					direct = true;
					return(true);
				}
				state.Crossing = false;
				state.RouteUntil = 0f;
			}
			if (Time.time >= state.RouteUntil)
			{
				state.Gate = FindGate(position, to, out state.Before, out state.Past);
				state.RouteUntil = Time.time + RouteRefresh;
			}
			if (!state.Gate)
			{
				return(false);
			}
			if (Utils.DistanceXZ(position, state.Before) > LinedUp)
			{
				waypoint = state.Before;
				return(true);
			}
			if (VikingDoors.OpenFor(state.Gate, position))
			{
				state.Opened = state.Gate;
				state.OpenedUntil = Time.time + ShutTimeout;
			}
			state.Crossing = true;
			state.CrossUntil = Time.time + CrossTimeout;
			waypoint = state.Past;
			direct = true;
			return(true);
		}

		/// <summary>
		/// Shuts the gate a mount opened once it's through and the gateway is clear, or lets it go once it's been on the
		/// list too long
		/// </summary>
		/// <param name="state">The mount's way through a gate</param>
		/// <param name="position">Where the mount stands</param>
		private static void ShutBehind(GateState state, Vector3 position)
		{
			if (state.Opened is null || state.Crossing)
			{
				return;
			}
			if (!state.Opened || Time.time >= state.OpenedUntil)
			{
				state.Opened = null;
				return;
			}
			if (Utils.DistanceXZ(position, VikingDoors.DoorwayFloor(state.Opened)) >= Approach && VikingDoors.ShutWhenClear(state.Opened))
			{
				state.Opened = null;
			}
		}

		/// <summary>
		/// Finds the gate a mount's way to a spot goes through - in the stake wall of a loaded village whose ring stands
		/// between them, the one that makes the shortest walk through it
		/// </summary>
		/// <param name="position">Where the mount stands</param>
		/// <param name="to">Where it's going</param>
		/// <param name="before">Set to where it lines up before the gate, on its own side</param>
		/// <param name="past">Set to where it comes out past the gate</param>
		/// <returns>The gate, or null when its way crosses no wall or the wall has no gate loaded</returns>
		private static Door FindGate(Vector3 position, Vector3 to, out Vector3 before, out Vector3 past)
		{
			before = position;
			past = position;
			Door best = null;
			float bestWalk = float.MaxValue;
			foreach (Village village in Village.Loaded())
			{
				if (village.Zdo == null || village.IsCity())
				{
					continue;
				}
				float radius = village.Zdo.GetFloat(VillageFarmhouses.FenceKey, 0f);
				if (radius <= 0f || !Crosses(Utils.DistanceXZ(position, village.Farm), Utils.DistanceXZ(to, village.Farm), radius) || !VillageStakeWall.GetsWall(VillageCooking.BiomeAt(village.Farm)))
				{
					continue;
				}
				int side = ((Utils.DistanceXZ(position, village.Farm) > radius) ? 1 : -1);
				foreach (Door door in VikingDoors.Loaded())
				{
					if (!door || !VillageStakeWall.OnRing(Utils.DistanceXZ(door.transform.position, village.Farm), radius) || !VillageStakeWall.IsWallGate(door))
					{
						continue;
					}
					Vector3 middle = VikingDoors.DoorwayFloor(door);
					Vector3 near = SidePoint(middle, village.Farm, side);
					Vector3 far = SidePoint(middle, village.Farm, -side);
					float walk = Utils.DistanceXZ(position, near) + Utils.DistanceXZ(far, to);
					if (walk < bestWalk)
					{
						bestWalk = walk;
						best = door;
						before = near;
						past = far;
					}
				}
			}
			return(best);
		}

		/// <summary>
		/// Checks whether a village's wall stands between two spots - one inside its ring and the other outside
		/// </summary>
		/// <param name="from">How far the first spot is from the village's middle, in meters</param>
		/// <param name="to">How far the second is</param>
		/// <param name="radius">How far the wall stands from the middle, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool Crosses(float from, float to, float radius)
		{
			return((from > radius) != (to > radius));
		}

		/// <summary>
		/// Works out the point Approach out from a gateway's middle on one side of a village's wall
		/// </summary>
		/// <param name="middle">The gateway's middle</param>
		/// <param name="farm">The village's middle</param>
		/// <param name="side">1 for outside the wall or -1 for inside it</param>
		/// <returns>The point</returns>
		internal static Vector3 SidePoint(Vector3 middle, Vector3 farm, int side)
		{
			Vector3 outward = new Vector3(middle.x - farm.x, 0f, middle.z - farm.z);
			outward = ((outward.sqrMagnitude > 0.0001f) ? outward.normalized : Vector3.forward);
			return(middle + outward * (Approach * side));
		}
	}
}
