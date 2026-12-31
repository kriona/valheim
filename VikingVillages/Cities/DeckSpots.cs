using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Spots noted on the pieces of a harbor's decks under them, so every client finds one for as long as its piece stands
	/// - those to fish from (see FishingSpots), and a Valkyrie Roost's perches and landing spot (see HarborPerches)
	/// </summary>
	internal static class DeckSpots
	{
		/// <summary>
		/// A spot - where to stand, and which way to face there
		/// </summary>
		internal struct Spot
		{
			public Vector3 Stand;
			public Vector3 Way;
		}

		/// <summary>
		/// The ZDO keys a kind of spot is noted by - where to stand, and which way to face
		/// </summary>
		internal class Kind
		{
			public readonly int StandKey;
			public readonly int WayKey;

			/// <summary>
			/// Names a kind of spot's keys
			/// </summary>
			/// <param name="name">What the keys start with, after the mod's own start</param>
			public Kind(string name)
			{
				StandKey = ("kriona.VikingVillages." + name + "Stand").GetStableHashCode();
				WayKey = ("kriona.VikingVillages." + name + "Way").GetStableHashCode();
			}
		}

		/// <summary>
		/// Notes a spot on the piece of the deck under it
		/// </summary>
		/// <param name="kind">What kind of spot it is</param>
		/// <param name="stand">Where to stand</param>
		/// <param name="way">Which way to face, not zero</param>
		/// <returns>False when there's no piece under it</returns>
		internal static bool Note(Kind kind, Vector3 stand, Vector3 way)
		{
			if (!Physics.Raycast(stand + Vector3.up, Vector3.down, out RaycastHit hit, 2f, LayerMask.GetMask("piece"), QueryTriggerInteraction.Ignore))
			{
				return(false);
			}
			ZNetView view = hit.collider.GetComponentInParent<ZNetView>();
			if (view == null || !view.IsValid())
			{
				return(false);
			}
			view.ClaimOwnership();
			stand.y = hit.point.y;
			view.GetZDO().Set(kind.StandKey, stand);
			view.GetZDO().Set(kind.WayKey, way);
			return(true);
		}

		/// <summary>
		/// Lists the spots of a kind noted around a point
		/// </summary>
		/// <param name="kind">The kind</param>
		/// <param name="from">The point</param>
		/// <param name="reach">How far off they can be, in meters</param>
		/// <returns>The spots, nearest first</returns>
		internal static List<Spot> Near(Kind kind, Vector3 from, float reach)
		{
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(from, reach, zdos);
			List<Spot> spots = new List<Spot>();
			foreach (ZDO zdo in zdos)
			{
				Vector3 way = zdo.GetVec3(kind.WayKey, Vector3.zero);
				Vector3 stand = zdo.GetVec3(kind.StandKey, Vector3.zero);
				if (way != Vector3.zero && Utils.DistanceXZ(stand, from) <= reach)
				{
					spots.Add(new Spot { Stand = stand, Way = way });
				}
			}
			spots.Sort((Spot a, Spot b) => Utils.DistanceXZ(a.Stand, from).CompareTo(Utils.DistanceXZ(b.Stand, from)));
			return(spots);
		}
	}
}
