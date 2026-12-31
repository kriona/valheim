using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A harbor's moored boat that a Viking takes out to someone in the water and back to its berth (see
	/// VillageLife.UpdateHarbor) - which boats can be taken, their way between the pillars, and what's noted on them
	/// </summary>
	internal static class HarborBoat
	{
		/// <summary>
		/// On a ship, until when it's being used to fetch someone out of the water, in ZNet time ticks, renewed while it
		/// is, and the berth it was taken from - where its middle lay and which way it faced - until it's back there
		/// </summary>
		private static readonly int WorkingKey = "kriona.VikingVillages.harborBoatWorking".GetStableHashCode();
		private static readonly int BerthKey = "kriona.VikingVillages.harborBoatBerth".GetStableHashCode();
		private static readonly int FacingKey = "kriona.VikingVillages.harborBoatFacing".GetStableHashCode();

		/// <summary>
		/// How long a ship counts as being used after it was last renewed, in seconds
		/// </summary>
		private const float WorkingTime = 5f;

		/// <summary>
		/// How a ship's way is looked for - the side of a square and how many squares are looked at, how much room is kept
		/// on either side, how near its berth it squeezes by with less, as a share of its half beam, and how high over the
		/// water its mast counts as reaching at most, with distances in meters
		/// </summary>
		private const float Step = 1.5f;
		private const int MostSquares = 3000;
		private const float SideRoom = 0.6f;
		private const float BerthReach = 8f;
		private const float BerthShare = 0.7f;
		private const float HighestMast = 12f;

		/// <summary>
		/// The layers of what a ship can bump into, looked up on first use
		/// </summary>
		private static int blockMask;

		/// <summary>
		/// Checks whether a ship is being used to fetch someone, on any client
		/// </summary>
		/// <param name="ship">The ship, or null</param>
		/// <returns>True when it is</returns>
		internal static bool Working(Ship ship)
		{
			ZDO zdo = ZdoOf(ship);
			return(zdo != null && zdo.GetLong(WorkingKey, 0L) > NetTime.Now());
		}

		/// <summary>
		/// Checks whether a Viking can take a ship to fetch someone - the harbor's own rather than a player's, with no
		/// player on board, no crew and no one else using it
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <returns>True when they can</returns>
		internal static bool Usable(Ship ship)
		{
			if (ZdoOf(ship) == null || VikingBoat.Of(ship) != null || !VikingVehicles.IsVikingShip(ship) || ship.m_players.Count > 0 || Working(ship))
			{
				return(false);
			}
			Transform helm = HelmOf(ship);
			return(helm != null && !VillageLife.VikingOn(helm.position));
		}

		/// <summary>
		/// Gets where a ship is steered from
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <returns>The point, or null when it has none</returns>
		internal static Transform HelmOf(Ship ship)
		{
			return((ship.m_shipControlls != null) ? ship.m_shipControlls.m_attachPoint : null);
		}

		/// <summary>
		/// Takes a ship over for this client and renews that it's being used, noting the berth it lies in the first time
		/// </summary>
		/// <param name="ship">The ship</param>
		internal static void Use(Ship ship)
		{
			ZDO zdo = ZdoOf(ship);
			if (zdo == null)
			{
				return;
			}
			if (!ship.m_nview.IsOwner())
			{
				ship.m_nview.ClaimOwnership();
			}
			if (!Berth(ship, out Vector3 _, out Vector3 _))
			{
				// One lying at its home goes back there exactly, however it drifted meanwhile
				if (!BoatHomes.HomeOf(zdo, out Vector3 spot, out Vector3 facing) || Utils.DistanceXZ(spot, ship.transform.position) > BoatHomes.HomeReach)
				{
					spot = ship.transform.position;
					facing = ship.transform.forward;
				}
				facing.y = 0f;
				zdo.Set(BerthKey, spot);
				zdo.Set(FacingKey, facing.normalized);
			}
			// Set again only once half of it has gone, so the ZDO isn't sent on every update
			if (zdo.GetLong(WorkingKey, 0L) < NetTime.Now() + NetTime.Ticks(WorkingTime / 2f))
			{
				zdo.Set(WorkingKey, NetTime.Now() + NetTime.Ticks(WorkingTime));
			}
		}

		/// <summary>
		/// Lets go of a ship
		/// </summary>
		/// <param name="ship">The ship, or null</param>
		/// <param name="berthed">Whether it's back in its berth</param>
		internal static void LetGo(Ship ship, bool berthed)
		{
			ZDO zdo = ZdoOf(ship);
			if (zdo == null || !ship.m_nview.IsOwner())
			{
				return;
			}
			zdo.Set(WorkingKey, 0L);
			if (berthed)
			{
				zdo.Set(BerthKey, Vector3.zero);
			}
		}

		/// <summary>
		/// Gets the berth a ship was taken from
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <param name="berth">Set to where its middle lay</param>
		/// <param name="facing">Set to which way it faced</param>
		/// <returns>False when it hasn't left one</returns>
		internal static bool Berth(Ship ship, out Vector3 berth, out Vector3 facing)
		{
			ZDO zdo = ZdoOf(ship);
			berth = ((zdo != null) ? zdo.GetVec3(BerthKey, Vector3.zero) : Vector3.zero);
			facing = ((zdo != null) ? zdo.GetVec3(FacingKey, Vector3.forward) : Vector3.forward);
			return(berth != Vector3.zero);
		}

		/// <summary>
		/// Finds a ship's way over the harbor's water
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <param name="from">Where the way starts</param>
		/// <param name="to">Where it goes</param>
		/// <param name="reach">How near that it has to come, in meters</param>
		/// <returns>The points it turns at, from start to end, or null when there's no way</returns>
		internal static List<Vector3> FindRoute(Ship ship, Vector3 from, Vector3 to, float reach)
		{
			if (blockMask == 0)
			{
				blockMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
			float water = ZoneSystem.instance.m_waterLevel;
			string prefab = Utils.GetPrefabName(ship.gameObject);
			VillageDocks.HalfSize(prefab, out float halfBeam, out float _);
			float floor = water - VillageShoreBoat.Draft(prefab);
			float top = MastTop(ship, water);
			Vector3 berth = (Berth(ship, out Vector3 noted, out Vector3 _) ? noted : ship.transform.position);
			Collider[] hits = new Collider[16];
			bool Clear(Vector2 at)
			{
				Vector3 point = new Vector3(at.x, water, at.y);
				if (!CalmWater.Near(point, 0f) || !Heightmap.GetHeight(point, out float ground) || ground > floor)
				{
					return(false);
				}
				// Its berth lies right beside a deck, so it has less room there
				float radius = ((Utils.DistanceXZ(point, berth) <= BerthReach) ? halfBeam * BerthShare : halfBeam + SideRoom);
				Vector3 high = new Vector3(at.x, Mathf.Max(point.y, water + top - radius), at.y);
				int count = Physics.OverlapCapsuleNonAlloc(point, high, radius, hits, blockMask, QueryTriggerInteraction.Ignore);
				for (int i = 0; i < count; i++)
				{
					if (hits[i].GetComponentInParent<Ship>() != ship)
					{
						return(false);
					}
				}
				return(true);
			}
			List<Vector2> way = HarborRoute.Find(new Vector2(from.x, from.z), new Vector2(to.x, to.z), reach, Step, MostSquares, Clear);
			return((way != null) ? way.ConvertAll((Vector2 point) => new Vector3(point.x, water, point.y)) : null);
		}

		/// <summary>
		/// Finds how high over the water a ship reaches, so it isn't sent under a deck its mast wouldn't clear
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <param name="water">The water's height</param>
		/// <returns>How high, in meters, HighestMast at most</returns>
		private static float MastTop(Ship ship, float water)
		{
			float top = 0f;
			foreach (Collider collider in ship.GetComponentsInChildren<Collider>())
			{
				if (!collider.isTrigger && collider.GetComponentInParent<Character>() == null)
				{
					top = Mathf.Max(top, collider.bounds.max.y - water);
				}
			}
			return(Mathf.Min(top, HighestMast));
		}

		/// <summary>
		/// Gets a ship's ZDO
		/// </summary>
		/// <param name="ship">The ship, or null</param>
		/// <returns>Its ZDO, or null when it has none</returns>
		private static ZDO ZdoOf(Ship ship)
		{
			return((ship != null && ship.m_nview != null && ship.m_nview.IsValid()) ? ship.m_nview.GetZDO() : null);
		}
	}
}
