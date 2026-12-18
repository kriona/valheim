using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the crafting station a viking works at in use on every client, the way the game keeps a station in use
	/// while a player works at it (see Player.UpdateStations) - its in-use object shown, like the forge's fire, and its
	/// extensions' connection effects playing - read from the crafting int the viking's ZSyncAnimation syncs (see
	/// VikingPoses.CraftingInt), so it shows on clients that don't own the viking too
	/// </summary>
	internal class VikingStationUse : MonoBehaviour
	{
		/// <summary>
		/// What ZSyncAnimation adds to an animator parameter's hash for the ZDO key it syncs the parameter in, and the
		/// key the crafting int is synced in
		/// </summary>
		private const int AnimationSalt = 438569;
		private static readonly int CraftingKey = AnimationSalt + ZSyncAnimation.GetHash(VikingPoses.CraftingInt);

		/// <summary>
		/// How far a station may be from a viking working at it, across the ground and up or down, in meters - a viking
		/// works within the station's own use distance of its middle (see VillageLife.AtStation)
		/// </summary>
		private const float StationReach = 2.5f;
		private const float StationHeight = 2f;

		private ZNetView nview;

		/// <summary>
		/// The station the viking is working at, and whether it has been looked for since the viking started working
		/// </summary>
		private CraftingStation station;
		private bool looked;

		/// <summary>
		/// Finds the viking's ZNetView, and leaves a dedicated server out, since it shows nothing
		/// </summary>
		private void Awake()
		{
			nview = GetComponent<ZNetView>();
			if (ZNet.instance != null && ZNet.instance.IsDedicated())
			{
				enabled = false;
			}
		}

		/// <summary>
		/// Keeps the station in use while the viking works at it, finding it once as the viking starts
		/// </summary>
		private void Update()
		{
			if (nview == null || !nview.IsValid() || nview.GetZDO().GetInt(CraftingKey) == 0)
			{
				station = null;
				looked = false;
				return;
			}
			if (!looked)
			{
				looked = true;
				station = NearestStation(transform.position);
			}
			if (station != null)
			{
				station.PokeInUse();
			}
		}

		/// <summary>
		/// Finds the nearest crafting station to a viking working at one, within StationReach across the ground and
		/// StationHeight up or down
		/// </summary>
		/// <param name="position">Where the viking stands</param>
		/// <returns>The station, or null when there's none that near</returns>
		private static CraftingStation NearestStation(Vector3 position)
		{
			CraftingStation nearest = null;
			float nearestDistance = StationReach;
			foreach (CraftingStation candidate in CraftingStation.m_allStations)
			{
				if (candidate == null || Mathf.Abs(candidate.transform.position.y - position.y) > StationHeight)
				{
					continue;
				}
				float distance = Utils.DistanceXZ(candidate.transform.position, position);
				if (distance <= nearestDistance)
				{
					nearest = candidate;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}
	}
}
