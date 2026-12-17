using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The floors the game joins two navmesh tiles at along the edge between them (see Pathfinding.ConnectAlongEdge).
	/// The game looks straight down at each meter along the edge and keeps each surface it hits that lies a creature's
	/// height or more from the last one it kept, so it gets one link a floor, but it goes through the hits in the order
	/// the physics engine gives them, which isn't from the top down - so the ground under a house's raised floor can
	/// come before the floor and keep it out, leaving the floor joined only where the hits happen to come in order, like
	/// a barracks' ground floor joined only at one wall. FindGround does the same from the top down, and leaves out a
	/// floor with a wall standing on it at the edge (see Walled)
	/// </summary>
	internal static class NavmeshStitch
	{
		/// <summary>
		/// How high the game looks down from, and how far, in meters
		/// </summary>
		private const float LookFrom = 6000f;
		private const float LookReach = 10000f;

		/// <summary>
		/// Sorts hits nearest first
		/// </summary>
		private static readonly Comparer<RaycastHit> Nearest = Comparer<RaycastHit>.Create((RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));

		/// <summary>
		/// The least area a patch of navmesh that joins no other keeps, for the agents the vikings walk as, in square
		/// meters - its edges are kept a creature's radius back from walls and drops first, so a 2x2 landing between two
		/// flights of ladders keeps 1.2 meters each way, which Unity's default of 2 throws away, leaving the ladders' links
		/// nothing to meet there. Tables and other furniture too narrow to keep that much stay without navmesh on top
		/// </summary>
		internal const float LeastRegionArea = 1f;

		/// <summary>
		/// Sets the least area a patch of navmesh keeps (see LeastRegionArea) for the agents the vikings walk as, for the
		/// tiles built from then on
		/// </summary>
		/// <param name="pathfinding">The game's pathfinding</param>
		public static void SetRegionArea(Pathfinding pathfinding)
		{
			foreach (Pathfinding.AgentType agent in NavmeshRoofs.VikingAgents)
			{
				Pathfinding.AgentSettings settings = pathfinding.GetSettings(agent);
				if (settings != null)
				{
					settings.m_build.minRegionArea = LeastRegionArea;
				}
			}
		}

		/// <summary>
		/// Finds the floors to join two tiles at below a point on the edge between them, the way Pathfinding.FindGround
		/// does but going through the surfaces hit from the top down
		/// </summary>
		/// <param name="pathfinding">The game's pathfinding</param>
		/// <param name="p">The point on the edge</param>
		/// <param name="testWater">Whether the water's surface counts, for creatures that swim</param>
		/// <param name="hits">The floors found, added to</param>
		/// <param name="settings">The kind of creature the navmesh is for</param>
		public static void FindGround(Pathfinding pathfinding, Vector3 p, bool testWater, List<Vector3> hits, Pathfinding.AgentSettings settings)
		{
			p.y = LookFrom;
			int water = pathfinding.m_waterLayers.value;
			int layerMask = (testWater ? (pathfinding.m_layers.value | water) : pathfinding.m_layers.value);
			float agentHeight = settings.m_build.agentHeight;
			float last = p.y;
			RaycastHit[] found = pathfinding.tempHitArray;
			int count = Physics.RaycastNonAlloc(p, Vector3.down, found, LookReach, layerMask);
			System.Array.Sort(found, 0, count, Nearest);
			for (int i = 0; i < count; i++)
			{
				Vector3 point = found[i].point;
				if (!Kept(point.y, last, agentHeight))
				{
					continue;
				}
				last = point.y;
				bool wet = (((1 << found[i].collider.gameObject.layer) & water) != 0);
				if (wet)
				{
					point.y -= settings.m_swimDepth;
				}
				else if (Walled(point, pathfinding.m_layers.value, WallGatePaths.ForVikings(settings.m_build.agentTypeID)))
				{
					continue;
				}
				hits.Add(point);
			}
		}

		/// <summary>
		/// Checks whether something solid stands on a floor where the tiles would be joined, like a wall or a shut door
		/// built across the edge between them - the game would join the tiles right through it, under the navmesh each
		/// side keeps back from it, so a creature's path would lead into the wall. For the Vikings, a leaf of a stake
		/// wall's gate doesn't count (see WallGatePaths)
		/// </summary>
		/// <param name="floor">The point on the floor</param>
		/// <param name="layers">The layers the navmesh is built from</param>
		/// <param name="vikings">Whether the navmesh is one the Vikings walk on</param>
		/// <returns>True when something stands there</returns>
		private static bool Walled(Vector3 floor, int layers, bool vikings)
		{
			if (terrainLayer < 0)
			{
				terrainLayer = LayerMask.NameToLayer("terrain");
			}
			int solid = ((terrainLayer >= 0) ? layers & ~(1 << terrainLayer) : layers);
			int count = Physics.OverlapBoxNonAlloc(floor + Vector3.up * WallLookLift, WallLookHalf, wallHits, Quaternion.identity, solid, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < count; i++)
			{
				if (!vikings || !VillageStakeWall.IsWallGateLeaf(wallHits[i], out Door _))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// The colliders found standing on a floor where the tiles would be joined
		/// </summary>
		private static readonly Collider[] wallHits = new Collider[16];

		/// <summary>
		/// The terrain's layer, left out of what counts as standing on a floor, or -1 until it's looked up
		/// </summary>
		private static int terrainLayer = -1;

		/// <summary>
		/// How far above a floor, and in a box how big, something has to stand to keep the tiles from being joined there,
		/// in meters - from knee to head height, a little to either side of the edge
		/// </summary>
		private const float WallLookLift = 1f;
		private static readonly Vector3 WallLookHalf = new Vector3(0.1f, 0.5f, 0.1f);

		/// <summary>
		/// Checks whether a surface hit looking down is kept as a floor to join the tiles at - a creature's height or
		/// more from the last one kept
		/// </summary>
		/// <param name="height">The surface's height</param>
		/// <param name="last">The height of the last floor kept, or where the look started</param>
		/// <param name="agentHeight">How tall the creature is, in meters</param>
		/// <returns>True when it's kept</returns>
		internal static bool Kept(float height, float last, float agentHeight)
		{
			return(Mathf.Abs(height - last) >= agentHeight);
		}

		/// <summary>
		/// Works out the floors kept from the heights of the surfaces hit looking down, going through them in the order
		/// given, as the game does, or from the top down
		/// </summary>
		/// <param name="heights">The surfaces' heights, in the order the physics engine gave them</param>
		/// <param name="agentHeight">How tall the creature is, in meters</param>
		/// <param name="topDown">Whether to go through them from the top down</param>
		/// <returns>The floors' heights, in the order kept</returns>
		internal static List<float> Floors(IList<float> heights, float agentHeight, bool topDown)
		{
			List<float> order = new List<float>(heights);
			if (topDown)
			{
				order.Sort((float a, float b) => b.CompareTo(a));
			}
			List<float> floors = new List<float>();
			float last = LookFrom;
			foreach (float height in order)
			{
				if (Kept(height, last, agentHeight))
				{
					floors.Add(height);
					last = height;
				}
			}
			return(floors);
		}
	}
}
