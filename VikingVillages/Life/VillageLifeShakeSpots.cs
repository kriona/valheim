using Kriona.Ground;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Where two meeting to shake hands stand (see ForcedShake) - either side of a spot with room around it for their
	/// arms, rather than wherever they are, which may be a corner against a wall
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How far the meeting spot stays from the navmesh's edge, the way it runs round walls and posts, and how much
		/// farther apart its two sides are than the two stand to shake hands, so the one who leads steps in, in meters
		/// </summary>
		private const float ShakeRoom = 1f;
		private const float ShakeSpotSlack = 0.15f;

		/// <summary>
		/// How far from halfway between the two a meeting spot is looked for, in meters, looking further out a step at a
		/// time, in rings of points
		/// </summary>
		private const float ShakeMeetReach = 12f;
		private const float ShakeMeetStep = 1f;
		private const int ShakeMeetSides = 12;

		/// <summary>
		/// Finds where two meet to shake hands - the nearest spot to halfway between them with ShakeRoom around it, clear
		/// of fires and off the roofs, that both have a path to, out of any pen where there's one, or else in one - with
		/// each one's side of it ShakeSpotSlack farther from the other's than they stand to shake hands, along the way
		/// they face each other
		/// </summary>
		/// <param name="from">Where the viking going to shake hands stands</param>
		/// <param name="other">Where the one whose hand it shakes stands</param>
		/// <param name="apart">How far apart the two stand to shake hands, in meters (see HandshakePose.Apart)</param>
		/// <param name="ownSpot">The viking's side of the spot</param>
		/// <param name="otherSpot">Their side of it</param>
		/// <param name="where">What kind of spot was found, for the log</param>
		/// <returns>False when there's no spot with room around it, so they meet halfway</returns>
		internal static bool MeetingSpots(Vector3 from, Vector3 other, float apart, out Vector3 ownSpot, out Vector3 otherSpot, out string where)
		{
			float half = (apart + ShakeSpotSlack) * 0.5f;
			Vector3 middle = (from + other) * 0.5f;
			Vector3 across = other - from;
			across.y = 0f;
			across = ((across.sqrMagnitude > 0.0001f) ? across.normalized : Vector3.forward);
			bool roomy = true;
			Vector3 meet;
			if (RoomySpot(middle, from, other, true, out meet))
			{
				where = "out in the open";
			}
			else if (RoomySpot(middle, from, other, false, out meet))
			{
				where = "with room in the pen they're shut in";
			}
			else
			{
				roomy = false;
				where = "halfway between them";
				if (!NavmeshPoints.FindValidPoint(out meet, middle, ShakeMeetStep, Pathfinding.AgentType.Humanoid))
				{
					meet = middle;
				}
			}
			ownSpot = OnNavmesh(meet - across * half, meet, half);
			otherSpot = OnNavmesh(meet + across * half, meet, half);
			return(roomy);
		}

		/// <summary>
		/// Looks for the nearest spot to a point with ShakeRoom around it on the navmesh, off the roofs and clear of fires,
		/// that both of two have a path to, looking further out a ShakeMeetStep at a time up to ShakeMeetReach
		/// </summary>
		/// <param name="middle">The point</param>
		/// <param name="first">Where one of the two stands</param>
		/// <param name="second">Where the other stands</param>
		/// <param name="open">True to look only out of any pen</param>
		/// <param name="spot">The spot found</param>
		/// <returns>False when there's none</returns>
		private static bool RoomySpot(Vector3 middle, Vector3 first, Vector3 second, bool open, out Vector3 spot)
		{
			spot = middle;
			if (Pathfinding.instance == null)
			{
				return(false);
			}
			for (float step = 0f; step <= ShakeMeetReach; step += ShakeMeetStep)
			{
				int sides = ((step > 0f) ? ShakeMeetSides : 1);
				for (int i = 0; i < sides; i++)
				{
					Vector3 point = middle + Quaternion.Euler(0f, i * 360f / ShakeMeetSides, 0f) * Vector3.forward * step;
					if (!NavmeshPoints.FindValidPoint(out Vector3 valid, point, ShakeMeetStep, Pathfinding.AgentType.Humanoid))
					{
						continue;
					}
					if (EdgeRoom(valid) < ShakeRoom || NavmeshRoofs.OnRoof(valid) || Village.NearFlames(valid) || (open && Village.FencedIn(valid)))
					{
						continue;
					}
					if (Pathfinding.instance.HavePath(first, valid, Pathfinding.AgentType.Humanoid) && Pathfinding.instance.HavePath(second, valid, Pathfinding.AgentType.Humanoid))
					{
						spot = valid;
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds how far a spot on the navmesh is from its edge, the way the navmesh runs round walls, posts and tables
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>How far, in meters - infinite when there's no navmesh to check against</returns>
		private static float EdgeRoom(Vector3 point)
		{
			Pathfinding.AgentSettings settings = ((Pathfinding.instance != null) ? Pathfinding.instance.GetSettings(Pathfinding.AgentType.Humanoid) : null);
			if (settings == null)
			{
				return(float.MaxValue);
			}
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = settings.m_areaMask };
			if (!NavMesh.FindClosestEdge(point, out NavMeshHit edge, filter))
			{
				return(float.MaxValue);
			}
			return(edge.distance);
		}

		/// <summary>
		/// Puts a side of a meeting spot on the navmesh, or on the spot itself when it isn't
		/// </summary>
		/// <param name="side">The side</param>
		/// <param name="meet">The meeting spot</param>
		/// <param name="range">How far from the side to look for the navmesh, in meters</param>
		/// <returns>Where to stand</returns>
		private static Vector3 OnNavmesh(Vector3 side, Vector3 meet, float range)
		{
			return(NavmeshPoints.FindValidPoint(out Vector3 valid, side, range, Pathfinding.AgentType.Humanoid) ? valid : meet);
		}
	}
}
