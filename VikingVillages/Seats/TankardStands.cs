using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The game's tankards that stand on item stands, which a seated viking within reach drinks from (see DrinkPose) -
	/// any item whose prefab's name starts with "Tankard", like the Tankard and the TankardOdin
	/// </summary>
	internal static class TankardStands
	{
		/// <summary>
		/// What an item's prefab's name starts with for it to be a tankard
		/// </summary>
		private const string TankardPrefix = "Tankard";

		/// <summary>
		/// How far a stand can be from a seated viking for it to reach the tankard - meters across, level, and meters
		/// below and above where the viking stands, which on a chair is the seat - and how far across it can be behind
		/// the viking's shoulders, for one at its side
		/// </summary>
		internal const float ReachAcross = 1.3f;
		internal const float ReachBelow = 0.2f;
		internal const float ReachAbove = 1.4f;
		internal const float ReachBehind = 0.3f;

		/// <summary>
		/// How far a stand can be from the spot a drink names, in meters, for it to be that drink's stand
		/// </summary>
		private const float SameSpot = 0.15f;

		/// <summary>
		/// Whether each item's prefab, by its name's hash, is a tankard, once it's been looked up
		/// </summary>
		private static readonly Dictionary<int, bool> tankards = new Dictionary<int, bool>();

		/// <summary>
		/// Checks whether a prefab's name is a tankard's
		/// </summary>
		/// <param name="prefab">The item's prefab's name</param>
		/// <returns>True when it is</returns>
		internal static bool IsTankardName(string prefab)
		{
			return(!string.IsNullOrEmpty(prefab) && prefab.StartsWith(TankardPrefix, StringComparison.Ordinal));
		}

		/// <summary>
		/// Checks whether a stand is within reach of a seated viking - up to ReachAcross across, level, from ReachBelow
		/// below it to ReachAbove above it, and no more than ReachBehind behind its shoulders
		/// </summary>
		/// <param name="viking">Where the viking is</param>
		/// <param name="forward">Which way it faces</param>
		/// <param name="up">Its up, of length 1</param>
		/// <param name="stand">Where the stand is</param>
		/// <param name="scale">How much the viking is scaled up</param>
		/// <returns>True when it is</returns>
		internal static bool InReach(Vector3 viking, Vector3 forward, Vector3 up, Vector3 stand, float scale)
		{
			Vector3 offset = stand - viking;
			float height = Vector3.Dot(offset, up);
			if (height < -ReachBelow * scale || height > ReachAbove * scale)
			{
				return(false);
			}
			Vector3 level = offset - up * height;
			if (level.magnitude > ReachAcross * scale)
			{
				return(false);
			}
			Vector3 ahead = forward - up * Vector3.Dot(forward, up);
			if (ahead.sqrMagnitude < 1e-6f)
			{
				return(true);
			}
			return(Vector3.Dot(level, ahead.normalized) >= -ReachBehind * scale);
		}

		/// <summary>
		/// Checks whether a stand shows a tankard on it on this client
		/// </summary>
		/// <param name="stand">The item stand</param>
		/// <returns>True when it does, with its tankard showing</returns>
		public static bool ShowsTankard(ItemStand stand)
		{
			if (stand == null || stand.m_visualHash == 0 || stand.m_visualItem == null || !stand.m_visualItem.activeSelf)
			{
				return(false);
			}
			return(IsTankard(stand.m_visualHash));
		}

		/// <summary>
		/// Checks whether an item, by its prefab's name's hash, is a tankard, looking it up once
		/// </summary>
		/// <param name="hash">The hash</param>
		/// <returns>True when it is</returns>
		private static bool IsTankard(int hash)
		{
			if (tankards.TryGetValue(hash, out bool known))
			{
				return(known);
			}
			GameObject prefab = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(hash) : null);
			if (prefab == null)
			{
				return(false);
			}
			bool tankard = IsTankardName(prefab.name);
			tankards[hash] = tankard;
			return(tankard);
		}

		/// <summary>
		/// Finds the nearest stand with a tankard within reach of a seated viking that no other viking is drinking from
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="taken">Whether another viking is drinking from the stand at a spot</param>
		/// <returns>The stand, or null when there's none</returns>
		public static ItemStand Find(Character viking, Func<Vector3, bool> taken)
		{
			Transform body = viking.transform;
			Vector3 at = body.position;
			float scale = body.lossyScale.y;
			ItemStand best = null;
			float bestDistance = float.MaxValue;
			foreach (ItemStand stand in LoadedObjects.ItemStands.Loaded())
			{
				Vector3 spot = stand.transform.position;
				if (!InReach(at, body.forward, body.up, spot, scale) || !ShowsTankard(stand) || taken(spot))
				{
					continue;
				}
				float distance = Vector3.Distance(at, spot);
				if (distance < bestDistance)
				{
					best = stand;
					bestDistance = distance;
				}
			}
			return(best);
		}

		/// <summary>
		/// Finds the stand at a spot a drink names
		/// </summary>
		/// <param name="spot">Where the stand is</param>
		/// <returns>The stand, or null when this client has none loaded there</returns>
		public static ItemStand At(Vector3 spot)
		{
			foreach (ItemStand stand in LoadedObjects.ItemStands.Loaded())
			{
				if (Vector3.Distance(stand.transform.position, spot) <= SameSpot)
				{
					return(stand);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether two spots are the same stand's
		/// </summary>
		/// <param name="a">One spot</param>
		/// <param name="b">The other</param>
		/// <returns>True when they are</returns>
		internal static bool SameStand(Vector3 a, Vector3 b)
		{
			return(Vector3.Distance(a, b) <= SameSpot);
		}
	}
}
