using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The pickables around each village, listed once for all its vikings to look through for something to forage (see
	/// FindForage)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How old a village's list of the pickables around it may be when a viking looks for something to forage, in
		/// seconds - one that has just loaded is noticed that much later at most
		/// </summary>
		private const float ForageNearTime = 10f;

		/// <summary>
		/// The pickables around each village, by its ZDO (see ForageNear)
		/// </summary>
		private static readonly Dictionary<ZDOID, ForageGroups<NearPickable>> forageNear = new Dictionary<ZDOID, ForageGroups<NearPickable>>();

		/// <summary>
		/// A pickable around a village, whether it gives something the vikings gather (see ForageFood), and how far
		/// outside the village it stands (see OutsideOf), with where it stood and the village's zones when that was
		/// worked out
		/// </summary>
		private class NearPickable
		{
			public Pickable Pickable;
			public bool Gathered;
			public float Outside;
			public Vector3 At;
			public List<Village.Zone> Zones;
		}

		/// <summary>
		/// Gives the pickables loaded within ForageReach of a village, by what they give, listing them again once they
		/// were listed maxAge seconds ago or longer. Some may have been picked or destroyed since, so each is checked
		/// before it's used (see StillThere)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="maxAge">How old the list may be, in seconds</param>
		/// <returns>The pickables, not to be changed</returns>
		private static ForageGroups<NearPickable> ForageNear(Village village, float maxAge)
		{
			ZDOID id = village.Zdo.m_uid;
			if (!forageNear.TryGetValue(id, out ForageGroups<NearPickable> near))
			{
				near = new ForageGroups<NearPickable>();
				forageNear[id] = near;
			}
			if (!near.Outdated(Time.time, maxAge))
			{
				return(near);
			}
			long start = PerfLog.Start();
			near.Restart(Time.time);
			foreach (Pickable pickable in LoadedObjects.Pickables.Loaded())
			{
				string gives = PrefabNames.Of(pickable.m_itemPrefab);
				if (gives == null)
				{
					continue;
				}
				Vector3 at = pickable.transform.position;
				if (village.Within(at, ForageReach))
				{
					near.Add(gives, new NearPickable { Pickable = pickable, Gathered = (ForageFood(pickable) != null), Outside = village.DistanceOutside(at), At = at, Zones = village.Zones });
				}
			}
			PerfLog.End(PerfLog.FindGroup, "listing what's around to forage", start);
			return(near);
		}

		/// <summary>
		/// Checks whether a listed pickable is still loaded and can be picked now
		/// </summary>
		/// <param name="near">The pickable</param>
		/// <returns>True when it can</returns>
		private static bool StillThere(NearPickable near)
		{
			Pickable pickable = near.Pickable;
			return(pickable != null && pickable.m_nview != null && pickable.m_nview.IsValid() && pickable.CanBePicked());
		}

		/// <summary>
		/// Gets how far outside a village a listed pickable still loaded stands, worked out again only when it has moved
		/// or the village's zones have changed, since a village can have many zones to go through
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="near">The pickable</param>
		/// <returns>The distance past the village's edge, or 0 inside it</returns>
		private static float OutsideOf(Village village, NearPickable near)
		{
			Vector3 at = near.Pickable.transform.position;
			if (at != near.At || !ReferenceEquals(near.Zones, village.Zones))
			{
				near.At = at;
				near.Zones = village.Zones;
				near.Outside = village.DistanceOutside(at);
			}
			return(near.Outside);
		}

		/// <summary>
		/// Checks whether something that can be picked now lies within ForageReach of a village - from a list no older
		/// than LoadedListTime, since a village goes on a quest for flint or stone when it seems to have none around, as
		/// it would while the world around it is still loading
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="gives">The prefab name of what picking it gives</param>
		/// <param name="counts">Which pickables count, or null for all of them</param>
		/// <returns>True when it does</returns>
		private static bool LiesNear(Village village, string gives, System.Predicate<Pickable> counts)
		{
			foreach (KeyValuePair<string, List<NearPickable>> group in ForageNear(village, LoadedListTime).For(gives, null))
			{
				foreach (NearPickable near in group.Value)
				{
					if (StillThere(near) && OutsideOf(village, near) <= ForageReach && (counts == null || counts(near.Pickable)))
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Forgets the pickables listed around each village, as the world is left
		/// </summary>
		public static void ForgetForage()
		{
			forageNear.Clear();
		}
	}
}
