using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The wild beehives loaded on this client, whose bees sting anything within their reach - which PC vikings take
	/// out and other vikings keep out of (see VillageLife.FindWildHiveWork and VillageLife.UpdateStings)
	/// </summary>
	/// <remarks>
	/// The building pieces are looked through by their prefab once every RefreshInterval seconds, for every viking on
	/// this client
	/// </remarks>
	internal static class WildHives
	{
		/// <summary>
		/// The wild beehive's prefab
		/// </summary>
		internal const string Prefab = "Beehive";

		/// <summary>
		/// Seconds between looks through the building pieces
		/// </summary>
		private const float RefreshInterval = 2f;

		/// <summary>
		/// How far a hive's bees reach when it has no Aoe to say, in meters - the game's Aoe default
		/// </summary>
		private const float DefaultReach = 4f;

		private static readonly List<WearNTear> hives = new List<WearNTear>();
		private static int prefabHash;
		private static float nextRefresh;

		/// <summary>
		/// Lists the wild beehives loaded on this client
		/// </summary>
		/// <returns>The hives, each still loaded</returns>
		public static List<WearNTear> Loaded()
		{
			Refresh();
			hives.RemoveAll((WearNTear hive) => hive == null || hive.m_nview == null || !hive.m_nview.IsValid());
			return(hives);
		}

		/// <summary>
		/// Finds the middle of a hive, to aim at - the middle of its model's collider
		/// </summary>
		/// <param name="hive">The hive</param>
		/// <returns>The middle</returns>
		public static Vector3 Middle(WearNTear hive)
		{
			Collider collider = hive.GetComponentInChildren<Collider>();
			return((collider != null) ? collider.bounds.center : hive.transform.position);
		}

		/// <summary>
		/// Gets how far a hive's bees reach from it, by its Aoe
		/// </summary>
		/// <param name="hive">The hive</param>
		/// <returns>The reach, in meters</returns>
		public static float Reach(WearNTear hive)
		{
			Aoe aoe = hive.GetComponentInChildren<Aoe>();
			return((aoe != null) ? aoe.m_radius : DefaultReach);
		}

		/// <summary>
		/// Finds the wild beehive nearest a point whose bees reach within a margin of it
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="margin">How far past the bees' reach counts, in meters</param>
		/// <param name="hive">The hive</param>
		/// <returns>False when there's none</returns>
		public static bool Stinging(Vector3 point, float margin, out WearNTear hive)
		{
			hive = null;
			float nearest = float.MaxValue;
			foreach (WearNTear candidate in Loaded())
			{
				float distance = Vector3.Distance(candidate.transform.position, point);
				if (distance <= Reach(candidate) + margin && distance < nearest)
				{
					hive = candidate;
					nearest = distance;
				}
			}
			return(hive != null);
		}

		/// <summary>
		/// Checks whether nothing stands between an eye and a hive's middle but the hive itself
		/// </summary>
		/// <param name="eye">Where the eye is</param>
		/// <param name="hive">The hive</param>
		/// <returns>True when it's in sight</returns>
		public static bool InSight(Vector3 eye, WearNTear hive)
		{
			if (!Physics.Linecast(eye, Middle(hive), out RaycastHit hit, BaseAI.m_viewBlockMask, QueryTriggerInteraction.Ignore))
			{
				return(true);
			}
			return(hit.collider != null && hit.collider.GetComponentInParent<WearNTear>() == hive);
		}

		/// <summary>
		/// Looks through the loaded building pieces for wild beehives, every RefreshInterval seconds
		/// </summary>
		private static void Refresh()
		{
			if (Time.time < nextRefresh)
			{
				return;
			}
			long start = PerfLog.Start();
			nextRefresh = Time.time + RefreshInterval;
			if (prefabHash == 0)
			{
				prefabHash = Prefab.GetStableHashCode();
			}
			hives.Clear();
			foreach (WearNTear piece in WearNTear.s_allInstances)
			{
				ZNetView view = ((piece != null) ? piece.m_nview : null);
				if (view != null && view.IsValid() && view.GetZDO().GetPrefab() == prefabHash)
				{
					hives.Add(piece);
				}
			}
			PerfLog.End(PerfLog.FindGroup, "looking for wild beehives", start);
		}
	}
}
