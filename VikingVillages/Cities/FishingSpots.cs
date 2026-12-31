using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The spots at a harbor's deck edges its Fishers fish from, each noted on the piece of the deck it's on, so every
	/// client finds it for as long as the piece stands
	/// </summary>
	internal static class FishingSpots
	{
		/// <summary>
		/// What a sign at a fishing spot reads
		/// </summary>
		internal const string SignText = "Fishing";

		/// <summary>
		/// On a piece of a deck, where a Fisher stands and which way they fish
		/// </summary>
		private static readonly int StandKey = "kriona.VikingVillages.fishingStand".GetStableHashCode();
		private static readonly int WayKey = "kriona.VikingVillages.fishingWay".GetStableHashCode();

		/// <summary>
		/// How far in from the deck's edge a Fisher stands, and how far out from there their float comes down, in meters
		/// </summary>
		internal const float Inset = 0.6f;
		internal const float CastOut = 8f;

		/// <summary>
		/// How far apart the spots picked along the decks are at least, in meters, how many are picked at most, and how far
		/// over the deck the line passes, in meters
		/// </summary>
		private const float Apart = 12f;
		private const int Most = 6;
		private const float LineAbove = 1.5f;

		/// <summary>
		/// A spot to fish from
		/// </summary>
		internal struct Spot
		{
			public Vector3 Stand;
			public Vector3 Way;

			/// <summary>
			/// Where the float comes down, on the water
			/// </summary>
			public Vector3 Landing
			{
				get
				{
					Vector3 landing = Stand + Way * CastOut;
					landing.y = ZoneSystem.instance.m_waterLevel;
					return(landing);
				}
			}
		}

		/// <summary>
		/// Checks whether a sign marks a fishing spot
		/// </summary>
		/// <param name="text">The sign's text</param>
		/// <returns>True when it does</returns>
		internal static bool IsSign(string text)
		{
			return(string.Equals(text.Trim(), SignText, System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Notes a spot on the piece of the deck under it
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>False when there's no piece under it</returns>
		internal static bool Note(Spot spot)
		{
			if (!Physics.Raycast(spot.Stand + Vector3.up, Vector3.down, out RaycastHit hit, 2f, LayerMask.GetMask("piece"), QueryTriggerInteraction.Ignore))
			{
				return(false);
			}
			ZNetView view = hit.collider.GetComponentInParent<ZNetView>();
			if (view == null || !view.IsValid())
			{
				return(false);
			}
			view.ClaimOwnership();
			spot.Stand.y = hit.point.y;
			view.GetZDO().Set(StandKey, spot.Stand);
			view.GetZDO().Set(WayKey, spot.Way);
			return(true);
		}

		/// <summary>
		/// Lists the spots noted around a point
		/// </summary>
		/// <param name="from">The point</param>
		/// <param name="reach">How far off they can be, in meters</param>
		/// <returns>The spots, nearest first</returns>
		internal static List<Spot> Near(Vector3 from, float reach)
		{
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(from, reach, zdos);
			List<Spot> spots = new List<Spot>();
			foreach (ZDO zdo in zdos)
			{
				Vector3 way = zdo.GetVec3(WayKey, Vector3.zero);
				Vector3 stand = zdo.GetVec3(StandKey, Vector3.zero);
				if (way != Vector3.zero && Utils.DistanceXZ(stand, from) <= reach)
				{
					spots.Add(new Spot { Stand = stand, Way = way });
				}
			}
			spots.Sort((Spot a, Spot b) => Utils.DistanceXZ(a.Stand, from).CompareTo(Utils.DistanceXZ(b.Stand, from)));
			return(spots);
		}

		/// <summary>
		/// Picks spots along the edges of the decks around a point, for a harbor whose blueprints mark none - with open
		/// water in front of them and nothing in the line's way, like a moored boat
		/// </summary>
		/// <param name="from">The point</param>
		/// <param name="reach">How far off they can be, in meters</param>
		/// <returns>The spots, nearest first</returns>
		internal static List<Spot> Along(Vector3 from, float reach)
		{
			List<Spot> spots = new List<Spot>();
			foreach (HarborEdge.JumpSpot edge in HarborEdge.JumpSpots(from, reach))
			{
				Vector3 way = edge.Landing - edge.Stand;
				way.y = 0f;
				Spot spot = new Spot { Stand = edge.Stand, Way = way.normalized };
				if (spots.Exists((Spot other) => Utils.DistanceXZ(other.Stand, spot.Stand) < Apart) || !HarborEdge.OverWater(spot.Landing + Vector3.up * HarborDeck.DeckAbove) || Physics.Linecast(spot.Stand + Vector3.up * LineAbove, spot.Landing, JumpArc.SolidMask(), QueryTriggerInteraction.Ignore))
				{
					continue;
				}
				spots.Add(spot);
				if (spots.Count >= Most)
				{
					break;
				}
			}
			return(spots);
		}
	}
}
