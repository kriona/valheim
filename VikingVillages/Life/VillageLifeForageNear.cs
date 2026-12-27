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
		private static readonly Dictionary<ZDOID, NearPickables> forageNear = new Dictionary<ZDOID, NearPickables>();

		/// <summary>
		/// The pickables around a village as last listed, and every pickable looked at for its lists so far, so how far
		/// outside the village each stands is kept from one list to the next
		/// </summary>
		private class NearPickables
		{
			public readonly ForageGroups<NearPickable> Groups = new ForageGroups<NearPickable>();
			public readonly Dictionary<Pickable, NearPickable> Known = new Dictionary<Pickable, NearPickable>();
		}

		/// <summary>
		/// A pickable around a village, the prefab name of what it gives, whether that's something the vikings gather (see
		/// ForageFood), and how far outside the village it stands (see OutsideOf), with where it stood and the village's
		/// zones when that was worked out - null zones before it has been
		/// </summary>
		private class NearPickable
		{
			public Pickable Pickable;
			public string Gives;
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
			if (!forageNear.TryGetValue(id, out NearPickables around))
			{
				around = new NearPickables();
				forageNear[id] = around;
			}
			if (!around.Groups.Outdated(Time.time, maxAge))
			{
				return(around.Groups);
			}
			long start = PerfLog.Start();
			List<Pickable> loaded = LoadedObjects.Pickables.Loaded();
			if (around.Known.Count > loaded.Count * 2 + KnownPickablesSpare)
			{
				around.Known.Clear();
			}
			around.Groups.Restart(Time.time);
			foreach (Pickable pickable in loaded)
			{
				if (!around.Known.TryGetValue(pickable, out NearPickable near))
				{
					near = new NearPickable { Pickable = pickable, Gives = PrefabNames.Of(pickable.m_itemPrefab) };
					around.Known[pickable] = near;
				}
				if (near.Gives == null)
				{
					continue;
				}
				Vector3 at = pickable.transform.position;
				if (village.WellPast(at, ForageReach) || OutsideOf(village, near, at) > ForageReach)
				{
					continue;
				}
				near.Gathered = (ForageFood(pickable) != null);
				around.Groups.Add(near.Gives, near);
			}
			PerfLog.End(PerfLog.FindGroup, "listing what's around to forage", start);
			return(around.Groups);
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
			return(OutsideOf(village, near, near.Pickable.transform.position));
		}

		/// <summary>
		/// Gets how far outside a village a pickable stands (see the OutsideOf above), given where it stands now
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="near">The pickable</param>
		/// <param name="at">Where it stands</param>
		/// <returns>The distance past the village's edge, or 0 inside it</returns>
		private static float OutsideOf(Village village, NearPickable near, Vector3 at)
		{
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
		/// Forgets the pickables listed around each village, as the world is left or the mod is turned off
		/// </summary>
		public static void ForgetForage()
		{
			forageNear.Clear();
		}

		/// <summary>
		/// Forgets the pickables listed around a village, as it unloads
		/// </summary>
		/// <param name="village">The village's ZDO</param>
		public static void ForgetForage(ZDOID village)
		{
			forageNear.Remove(village);
		}
	}
}
