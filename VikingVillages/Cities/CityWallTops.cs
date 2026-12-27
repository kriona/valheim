using System.Collections.Generic;
using Kriona.Ground;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Finds where a Viking stands up on a city's walls, towers and gates - the walkway between their parapets, and the
	/// towers' top floors at the same height - from the navmesh, so a spot is only ever one a Viking can walk to, up the
	/// walls' stairs - those on either side of each gate, and the one on each side without a gate beside where its gate
	/// would stand (see CityWalls)
	/// </summary>
	internal static class CityWallTops
	{
		/// <summary>
		/// How far above the city's ground the walkway is, from the blueprints, and how far above it a spot has to be to
		/// count as up top, in meters
		/// </summary>
		internal const float WalkwayRise = 4.5f;
		internal const float MinRise = 3f;

		/// <summary>
		/// How far from a probe the walkway is looked for, in meters
		/// </summary>
		private const float ProbeReach = 1f;

		/// <summary>
		/// The rings of probes around a spot, how far out each is, in meters, and how many probes go around each one past
		/// the first, which is the spot itself
		/// </summary>
		private static readonly float[] Rings = { 0f, 1.5f, 3f };
		private const int ProbesAround = 8;

		/// <summary>
		/// How far from a spot the walkway is looked for at most - the outer ring of probes and the reach past it, in
		/// meters
		/// </summary>
		internal static float LookReach
		{
			get
			{
				return(Rings[Rings.Length - 1] + ProbeReach);
			}
		}

		/// <summary>
		/// The game's walkable navmesh area, the only one a spot up top is taken from - not a roof's (see NavmeshRoofs)
		/// </summary>
		private const int WalkableMask = 1;

		/// <summary>
		/// Finds the spot up top nearest a spot seen from above - the spot itself, or the first of the probes around it
		/// that's on the walkway. A probe whose nearest navmesh lies below the walkway's height (see AtWalkwayHeight), like
		/// part way up a tower's stepladders under the opening at its corner, is passed over for the next
		/// </summary>
		/// <param name="spot">The spot, in the world</param>
		/// <param name="level">The height the city's ground is leveled to</param>
		/// <param name="agent">The agent the Viking walks as</param>
		/// <param name="top">The spot up top</param>
		/// <returns>False when none of the probes is up top</returns>
		internal static bool Find(Vector3 spot, float level, Pathfinding.AgentType agent, out Vector3 top)
		{
			top = spot;
			if (Pathfinding.instance == null)
			{
				return(false);
			}
			Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(agent);
			if (settings == null)
			{
				return(false);
			}
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = WalkableMask };
			foreach (Vector2 offset in Probes())
			{
				Vector3 probe = new Vector3(spot.x + offset.x, level + WalkwayRise, spot.z + offset.y);
				Pathfinding.instance.PokePoint(probe, agent);
				if (NavMesh.SamplePosition(probe, out NavMeshHit hit, ProbeReach, filter) && AtWalkwayHeight(hit.position.y, level))
				{
					top = hit.position;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Lists the probes around a spot, the spot itself first, then each ring outward
		/// </summary>
		/// <returns>Their offsets from the spot, across the ground</returns>
		internal static List<Vector2> Probes()
		{
			List<Vector2> probes = new List<Vector2>();
			foreach (float ring in Rings)
			{
				if (ring <= 0f)
				{
					probes.Add(Vector2.zero);
					continue;
				}
				for (int i = 0; i < ProbesAround; i++)
				{
					float angle = i * Mathf.PI * 2f / ProbesAround;
					probes.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ring);
				}
			}
			return(probes);
		}

		/// <summary>
		/// Checks whether a height is up on the walls rather than on the city's ground
		/// </summary>
		/// <param name="height">The height</param>
		/// <param name="level">The height the city's ground is leveled to</param>
		/// <returns>True when it is</returns>
		internal static bool IsUpTop(float height, float level)
		{
			return(height >= level + MinRise);
		}

		/// <summary>
		/// Checks whether a point seen from above is on the walls' strip - outside the ring road's outer edge, where the
		/// walls, their stairs, gates and towers stand - rather than over the city inside them, like a house's upstairs
		/// </summary>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <param name="walls">The city's walls</param>
		/// <returns>True when it is</returns>
		internal static bool OnWallStrip(Vector2 point, CityWalls.Plan walls)
		{
			return(!walls.RingOuter.Contains(point));
		}

		/// <summary>
		/// Checks whether a height is at the walkway's, no lower than WalkwayRise above the city's ground - which a spot
		/// part way up a tower's stepladders or the walls' stairs isn't, though it's up top for IsUpTop
		/// </summary>
		/// <param name="height">The height</param>
		/// <param name="level">The height the city's ground is leveled to</param>
		/// <returns>True when it is</returns>
		internal static bool AtWalkwayHeight(float height, float level)
		{
			return(height >= level + WalkwayRise);
		}

		/// <summary>
		/// Why no spot up top was found around a point (see JudgeMiss) - the navmesh there was never built, it hasn't
		/// caught up with the walls since the first look there found none, or it was built again since then and still has
		/// no walkway there
		/// </summary>
		internal enum Miss
		{
			NotBuilt,
			NotCaughtUp,
			Stands
		}

		/// <summary>
		/// Judges why no spot up top was found around a point. A navmesh tile holds what was loaded when it was last
		/// built, so one built while the walls there were unloaded, or before their pieces had all arrived, has only the
		/// ground. A miss only stands once every tile there has been built again since the first look found none, with the
		/// walls' zone settled - until then the tiles may not have caught up with the walls
		/// </summary>
		/// <param name="neverBuilt">Whether a tile there was never built</param>
		/// <param name="firstLook">Whether this is the first look there to find none since tiles there were built</param>
		/// <param name="builtSince">Whether every tile there has been built since the first look found none</param>
		/// <param name="settled">Whether the zone there has been loaded long enough for all of its pieces to have
		/// arrived</param>
		/// <returns>Why</returns>
		internal static Miss JudgeMiss(bool neverBuilt, bool firstLook, bool builtSince, bool settled)
		{
			if (neverBuilt)
			{
				return(Miss.NotBuilt);
			}
			if (firstLook || !builtSince || !settled)
			{
				return(Miss.NotCaughtUp);
			}
			return(Miss.Stands);
		}

		/// <summary>
		/// Names why no spot up top was found around a point, for the log and its count (see JudgeMiss)
		/// </summary>
		/// <param name="miss">Why</param>
		/// <returns>Its name</returns>
		internal static string MissName(Miss miss)
		{
			switch (miss)
			{
				case Miss.NotBuilt:
					return("navmesh not built yet");
				case Miss.NotCaughtUp:
					return("navmesh not caught up since its first look");
				default:
					return("navmesh built since its first look");
			}
		}

		/// <summary>
		/// Judges why no spot up top was found around a point on the walkway (see JudgeMiss) - noting the first look to
		/// find none with the navmesh there built, and poking the tiles there not built since, so the game builds them
		/// again with the walls that have loaded since
		/// </summary>
		/// <param name="probe">The point on the walkway probed around</param>
		/// <param name="agent">The agent the viking walks as</param>
		/// <param name="firstMissAt">When the first look found none with the navmesh built, in Time.time seconds, or
		/// below 0 for none yet - set on that first look, and cleared while a tile there was never built</param>
		/// <returns>Why</returns>
		internal static Miss JudgeMissAt(Vector3 probe, Pathfinding.AgentType agent, ref float firstMissAt)
		{
			bool neverBuilt = (NavmeshPoints.TilesNotBuilt(probe, LookReach, agent) > 0);
			bool firstLook = (firstMissAt < 0f);
			if (neverBuilt)
			{
				firstMissAt = -1f;
			}
			else if (firstLook)
			{
				firstMissAt = Time.time;
			}
			bool builtSince = (!neverBuilt && !firstLook && NavmeshPoints.TilesBuiltSince(probe, LookReach, firstMissAt, agent));
			return(JudgeMiss(neverBuilt, firstLook, builtSince, VillageRespawn.ZoneSettled(probe)));
		}

		/// <summary>
		/// How near a navmesh tile's edge the end of a spot's own patch of navmesh has to lie to count as ending there,
		/// in meters (see WhyNoWayUp)
		/// </summary>
		internal const float TileEdgeReach = 0.5f;

		/// <summary>
		/// Finds which navmesh tile a point lies in, the way the game's Pathfinding numbers them - each tile centered on
		/// a multiple of its size
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="size">How wide a tile is, in meters</param>
		/// <returns>The tile's column and row, across x and z</returns>
		internal static Vector2Int TileOf(Vector3 point, float size)
		{
			return(new Vector2Int(Mathf.FloorToInt((point.x + size / 2f) / size), Mathf.FloorToInt((point.z + size / 2f) / size)));
		}

		/// <summary>
		/// Works out how far a point lies from the nearest edge of the navmesh tile it's in, seen from above - where the
		/// game joins one tile's navmesh to the next only at the heights its links were laid at
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="size">How wide a tile is, in meters</param>
		/// <returns>The distance, in meters</returns>
		internal static float TileEdgeDistance(Vector3 point, float size)
		{
			return(Mathf.Min(EdgeDistance(point.x, size), EdgeDistance(point.z, size)));
		}

		/// <summary>
		/// Works out how far a coordinate lies from the nearest tile edge along its axis, the edges standing half a tile
		/// off each multiple of the tile's size
		/// </summary>
		/// <param name="at">The coordinate</param>
		/// <param name="size">How wide a tile is, in meters</param>
		/// <returns>The distance, in meters</returns>
		private static float EdgeDistance(float at, float size)
		{
			float into = Mathf.Repeat(at + size / 2f, size);
			return(Mathf.Min(into, size - into));
		}

		/// <summary>
		/// Names why a Watch viking found no way up to its spot, for the log and its count - it found no path, it found a
		/// whole path but stood within reach of every corner, roofs cut its way and it would have one walking them, an
		/// area it leaves out other than roofs cuts its way and the spot's own patch of navmesh reaches it walking every
		/// area, or the spot's own patch ends at a tile's edge or somewhere else
		/// </summary>
		/// <param name="found">True when its path search found a way, whole or not</param>
		/// <param name="whole">True when a whole path leads there with the areas it leaves out left out</param>
		/// <param name="wholeWithRoofs">True when a whole path leads there walking the roofs too</param>
		/// <param name="patchWhole">True when the spot's own patch of navmesh reaches the viking, walking every
		/// area</param>
		/// <param name="edgeDistance">How far the end of the spot's own patch of navmesh lies from a tile's edge, in
		/// meters</param>
		/// <returns>The why</returns>
		internal static string WhyNoWayUp(bool found, bool whole, bool wholeWithRoofs, bool patchWhole, float edgeDistance)
		{
			if (!found)
			{
				return("no path");
			}
			if (whole)
			{
				return("a whole path, every corner within reach");
			}
			if (wholeWithRoofs)
			{
				return("partial, roofs cut it");
			}
			if (patchWhole)
			{
				return("partial, an area it leaves out cuts it");
			}
			if (edgeDistance <= TileEdgeReach)
			{
				return("partial, the spot's patch ends at a tile edge");
			}
			return("partial, the spot's patch ends elsewhere");
		}

		/// <summary>
		/// Names a navmesh area for the "Way up:" line - the mod's own areas by what they hold, and any other by its
		/// number
		/// </summary>
		/// <param name="area">The area's number</param>
		/// <returns>Its name</returns>
		internal static string AreaName(int area)
		{
			switch (area)
			{
				case NavmeshRoofs.RoofArea:
					return("roof");
				case NavmeshRoofs.FireArea:
					return("fire");
				case DangerousGround.LavaArea:
					return("lava");
				case DangerousGround.SeaArea:
					return("boiling sea");
				case CityMoat.MoatArea:
					return("moat");
				case HarborEdge.WaterArea:
					return("harbor water");
				case StakeSafety.StakeArea:
					return("stakes");
				case LadderLinks.LadderArea:
					return("ladder");
				case JumpLinks.JumpArea:
					return("jump");
				default:
					return("area " + area);
			}
		}

		/// <summary>
		/// Finds the first navmesh area among a point's areas that a viking's paths leave out
		/// </summary>
		/// <param name="areas">The point's areas, as a navmesh area mask</param>
		/// <param name="walked">The areas the viking's paths walk, as a navmesh area mask</param>
		/// <returns>The area's number, or -1 when the point is in none left out</returns>
		internal static int LeftOutArea(int areas, int walked)
		{
			int left = areas & ~walked;
			for (int area = 0; area < 32; area++)
			{
				if ((left & (1 << area)) != 0)
				{
					return(area);
				}
			}
			return(-1);
		}
	}
}
