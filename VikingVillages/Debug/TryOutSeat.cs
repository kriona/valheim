using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The seat or bed vv_trydvergr has a PC Dvergr sit or sleep on - a chair or bed, or one of the game's Dvergr props,
	/// which are only for show: their chair, stool and bed have no Chair or Bed on them, so each is given a point to sit
	/// or lie at
	/// </summary>
	internal class TryOutSeat
	{
		/// <summary>
		/// Where the viking sits or lies, and the piece it's on
		/// </summary>
		public Transform Point;
		public GameObject Piece;

		/// <summary>
		/// The name of the point given to a Dvergr prop
		/// </summary>
		private const string PointName = "vv_tryout_point";

		/// <summary>
		/// How far below the top of a seat the game's chairs have a player sit, and how far above the top of a bed they
		/// lie, in meters
		/// </summary>
		internal const float BelowSeat = 0.5f;
		internal const float AboveBed = 0.04f;

		/// <summary>
		/// The height of the Dvergr props' seats and bed, from their colliders, in meters
		/// </summary>
		private const float ChairTop = 0.375f;
		private const float StoolTop = 0.42f;
		private const float BedTop = 0.4f;

		/// <summary>
		/// The Dvergr props to sit on and to sleep in, each with where on it, from its origin. The chair's is far enough
		/// forward to clear its back
		/// </summary>
		internal static readonly Dictionary<string, Vector3> Seats = new Dictionary<string, Vector3>
		{
			{ "dvergrprops_chair", new Vector3(0f, ChairTop - BelowSeat, 0.05f) },
			{ "dvergrprops_stool", new Vector3(0f, StoolTop - BelowSeat, -0.05f) }
		};
		internal static readonly Dictionary<string, Vector3> Beds = new Dictionary<string, Vector3>
		{
			{ "dvergrprops_bed", new Vector3(0f, BedTop + AboveBed, 0f) }
		};

		/// <summary>
		/// Finds the seat or bed nearest a point, leaving out seats on ships
		/// </summary>
		/// <param name="sleep">Whether it's for sleeping, rather than sitting</param>
		/// <param name="at">The point</param>
		/// <param name="reach">How far it's looked for, in meters</param>
		/// <returns>The seat or bed, or null when there's none</returns>
		public static TryOutSeat Nearest(bool sleep, Vector3 at, float reach)
		{
			TryOutSeat best = null;
			float nearest = reach;
			if (sleep)
			{
				foreach (Bed bed in Object.FindObjectsByType<Bed>(FindObjectsSortMode.None))
				{
					Consider(bed.gameObject, bed.m_spawnPoint, at, ref nearest, ref best);
				}
			}
			else
			{
				foreach (Chair chair in Object.FindObjectsByType<Chair>(FindObjectsSortMode.None))
				{
					if (!chair.m_inShip)
					{
						Consider(chair.gameObject, chair.m_attachPoint, at, ref nearest, ref best);
					}
				}
			}
			Dictionary<string, Vector3> props = (sleep ? Beds : Seats);
			foreach (ZNetView view in Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None))
			{
				// One another mod made a seat or bed is found above
				if (!view.IsValid() || !props.TryGetValue(Utils.GetPrefabName(view.gameObject), out Vector3 spot) || view.GetComponentInChildren<Chair>() != null || view.GetComponentInChildren<Bed>() != null)
				{
					continue;
				}
				if (Vector3.Distance(view.transform.position, at) < nearest)
				{
					Consider(view.gameObject, PointOn(view.transform, spot), at, ref nearest, ref best);
				}
			}
			return(best);
		}

		/// <summary>
		/// Takes a seat or bed as the best when it's the nearest so far
		/// </summary>
		/// <param name="piece">The seat or bed</param>
		/// <param name="point">Where the viking sits or lies on it, or null when it has nowhere to</param>
		/// <param name="at">The point it's to be near</param>
		/// <param name="nearest">How far the best is, in meters, updated</param>
		/// <param name="best">The best so far, updated</param>
		private static void Consider(GameObject piece, Transform point, Vector3 at, ref float nearest, ref TryOutSeat best)
		{
			float distance = Vector3.Distance(piece.transform.position, at);
			if (point == null || distance >= nearest)
			{
				return;
			}
			nearest = distance;
			best = new TryOutSeat { Point = point, Piece = piece };
		}

		/// <summary>
		/// Finds the point to sit or lie at on a Dvergr prop, giving it one the first time
		/// </summary>
		/// <param name="prop">The prop</param>
		/// <param name="spot">Where the point is, from the prop's origin</param>
		/// <returns>The point</returns>
		private static Transform PointOn(Transform prop, Vector3 spot)
		{
			Transform point = prop.Find(PointName);
			if (point == null)
			{
				point = new GameObject(PointName).transform;
				point.SetParent(prop, false);
				point.localPosition = spot;
			}
			return(point);
		}
	}
}
