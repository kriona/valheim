using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Has the navmesh the Vikings walk on around a piece of a city's gates built again as soon as the piece has moved
	/// (see NavmeshPoints.RebuildNext), rather than when the game next gets to its tiles, which in a city can be half a
	/// minute later. Until then a Viking's path goes by the gates as they were, so one heading in through gates just
	/// opened finds no way across the drawbridge and stands at its end, and one heading out through gates just closed
	/// walks into them. Each client builds its own navmesh, so each notes the pieces it sees move (see
	/// CityGateNavmeshPatch)
	/// </summary>
	internal static class CityGateNavmesh
	{
		/// <summary>
		/// How long after a piece starts moving its navmesh is built again at the soonest, and at the latest when its
		/// animation hasn't settled by then, in seconds - the soonest gives its animator an update to start moving it, as
		/// until then it still looks settled
		/// </summary>
		internal const float SettleMin = 0.5f;
		internal const float SettleCap = 10f;

		/// <summary>
		/// The gate pieces that have moved and not had the navmesh around them built again, with when each started
		/// moving, by Time.time, and those due or gone this update
		/// </summary>
		private static readonly Dictionary<Door, float> moved = new Dictionary<Door, float>();
		private static readonly List<Door> due = new List<Door>();
		private static readonly List<Door> gone = new List<Door>();

		/// <summary>
		/// Notes that a piece of a city's gates started moving, so the navmesh around it is built again once it settles
		/// </summary>
		/// <param name="door">The piece</param>
		public static void Moved(Door door)
		{
			moved[door] = Time.time;
		}

		/// <summary>
		/// Checks whether a piece of a city's gates has started moving and not settled yet
		/// </summary>
		/// <param name="door">The piece</param>
		/// <returns>True when it has</returns>
		internal static bool Moving(Door door)
		{
			return(moved.ContainsKey(door));
		}

		/// <summary>
		/// Has the navmesh of each agent the Vikings walk as built again next around each piece that's settled since it
		/// started moving, or moved SettleCap ago (see Due), writing to the log how many - call it every frame
		/// </summary>
		public static void Update()
		{
			if (moved.Count == 0)
			{
				return;
			}
			float now = Time.time;
			due.Clear();
			gone.Clear();
			foreach (KeyValuePair<Door, float> each in moved)
			{
				if (each.Key == null)
				{
					gone.Add(each.Key);
				}
				else if (Due(Settled(each.Key), each.Value, now))
				{
					due.Add(each.Key);
				}
			}
			foreach (Door door in gone)
			{
				moved.Remove(door);
			}
			if (due.Count == 0)
			{
				return;
			}
			int tiles = 0;
			float soonest = float.MaxValue;
			float latest = 0f;
			foreach (Door door in due)
			{
				foreach (Pathfinding.AgentType agent in NavmeshRoofs.VikingAgents)
				{
					tiles += NavmeshPoints.RebuildNext(door.transform.position, CityGates.QuestTileReach, agent);
				}
				float took = now - moved[door];
				soonest = Mathf.Min(soonest, took);
				latest = Mathf.Max(latest, took);
				moved.Remove(door);
			}
			TestLog.Count("City", "Gate pieces settled, the navmesh around them built again next", due.Count);
			if (TestLog.On || Player.m_debugMode)
			{
				string others = ((due.Count > 1) ? " and " + (due.Count - 1) + " others" : "");
				Plugin.Log.LogInfo("City: the gate piece at " + Coords.Of(due[0].transform.position, "F1") + others + " settled " + soonest.ToString("F1") + "s" + ((latest - soonest >= 0.1f) ? " to " + latest.ToString("F1") + "s" : "") + " after starting to move, so " + tiles + " navmesh tiles around them are built again next");
			}
		}

		/// <summary>
		/// Checks whether a gate piece's animation has settled - its animator not changing state and done playing the
		/// one it's in. One with no animator counts as settled
		/// </summary>
		/// <param name="door">The piece</param>
		/// <returns>True when it has</returns>
		private static bool Settled(Door door)
		{
			Animator animator = door.m_animator;
			if (animator == null)
			{
				return(true);
			}
			return(!animator.IsInTransition(0) && animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f);
		}

		/// <summary>
		/// Works out whether the navmesh around a gate piece that moved is built again now - SettleMin after it started
		/// moving at the soonest, once its animation has settled, or SettleCap after it started moving whether or not
		/// </summary>
		/// <param name="settled">Whether its animation has settled (see Settled)</param>
		/// <param name="movedAt">When it started moving, in seconds</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>True when it is</returns>
		internal static bool Due(bool settled, float movedAt, float now)
		{
			float since = now - movedAt;
			return(since >= SettleMin && (settled || since >= SettleCap));
		}

		/// <summary>
		/// Forgets the pieces that moved, as the world is left or the mod is turned off
		/// </summary>
		public static void Forget()
		{
			moved.Clear();
		}
	}
}
