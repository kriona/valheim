using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A dvergr viking's picking up of gear lying near it that's better than its own, while it has nothing to fight
	/// </summary>
	internal partial class DvergrLife
	{
		/// <summary>
		/// How far off the viking notices gear, how near it has to be to pick it up, in meters, and how often it looks,
		/// how long it keeps walking to a piece, and how long it then leaves one it couldn't get to, in seconds
		/// </summary>
		private const float GearRange = 15f;
		private const float GearReach = 2f;
		private const float GearInterval = 3f;
		private const float GearWalkTime = 20f;
		private const float GearLeaveTime = 300f;

		/// <summary>
		/// How long gear has to have lain before the viking takes it, and how long when a player dropped it, in seconds
		/// </summary>
		internal const float DropSettle = 2f;
		internal const float PlayerDropSettle = 30f;

		/// <summary>
		/// The piece of gear the viking is walking to, or null, until when it keeps at it, and when it next looks for one,
		/// in Time.time seconds
		/// </summary>
		private ItemDrop gear;
		private float gearUntil;
		private float nextGearLook;

		/// <summary>
		/// The pieces the viking couldn't get to, and until when it leaves each, in Time.time seconds
		/// </summary>
		private readonly Dictionary<ZDOID, float> gearLeft = new Dictionary<ZDOID, float>();

		/// <summary>
		/// Has the viking walk to gear lying near it that's better than its own and take it up, while it has nothing to
		/// fight - but not one that came with a Dvergr envoy, a guest in the village it visits
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True while it walks to it, so the AI's own update is skipped</returns>
		public bool UpdateGear(float dt)
		{
			if (body == null || ai == null || viking == null || Envoy.Is(body) || ai.GetTargetCreature() != null || ai.IsAlerted() || body.IsAttached() || body.IsSwimming())
			{
				gear = null;
				return(false);
			}
			if (gear == null)
			{
				if (Time.time < nextGearLook)
				{
					return(false);
				}
				nextGearLook = Time.time + GearInterval;
				gear = FindGear();
				gearUntil = Time.time + GearWalkTime;
				if (gear == null)
				{
					return(false);
				}
				gear.RequestOwn();
			}
			if (!Takes(gear))
			{
				gear = null;
				return(false);
			}
			if (Vector3.Distance(gear.transform.position, transform.position) <= GearReach)
			{
				ai.StopMoving();
				if (gear.m_nview.IsOwner())
				{
					if (!viking.PickUpGear(gear))
					{
						LeaveGear();
					}
					gear = null;
					return(true);
				}
				// Its owner hands it over within a moment, or has gone
				if (!gear.m_nview.GetZDO().HasOwner())
				{
					gear.m_nview.ClaimOwnership();
				}
			}
			else if (ai.MoveTo(dt, gear.transform.position, 0f, false))
			{
				LeaveGear();
				return(false);
			}
			if (Time.time >= gearUntil)
			{
				LeaveGear();
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Gives up on the piece the viking is walking to, leaving it for GearLeaveTime
		/// </summary>
		private void LeaveGear()
		{
			gearLeft[gear.m_nview.GetZDO().m_uid] = Time.time + GearLeaveTime;
			gear = null;
		}

		/// <summary>
		/// Finds the nearest gear within GearRange that the viking takes (see Takes) and has a way to
		/// </summary>
		/// <returns>The gear, or null when there's none</returns>
		private ItemDrop FindGear()
		{
			ItemDrop nearest = null;
			float nearestDistance = GearRange;
			foreach (ItemDrop drop in ItemDrop.s_instances)
			{
				if (drop == null)
				{
					continue;
				}
				float distance = Vector3.Distance(drop.transform.position, transform.position);
				if (distance > nearestDistance || !Takes(drop) || (gearLeft.TryGetValue(drop.m_nview.GetZDO().m_uid, out float until) && Time.time < until))
				{
					continue;
				}
				nearest = drop;
				nearestDistance = distance;
			}
			return((nearest != null && ai.HavePath(nearest.transform.position)) ? nearest : null);
		}

		/// <summary>
		/// Checks whether the viking takes gear lying on the ground - better than its own (see VikingCore.WouldTakeUp),
		/// having lain long enough (see Settled), outside every village
		/// </summary>
		/// <param name="drop">The gear</param>
		/// <returns>True when it does</returns>
		private bool Takes(ItemDrop drop)
		{
			if (drop.m_nview == null || !drop.m_nview.IsValid() || drop.m_itemData == null || drop.IsPiece() || drop.InTar())
			{
				return(false);
			}
			if (!Settled((float)drop.GetTimeSinceSpawned(), !drop.m_autoPickup) || !viking.WouldTakeUp(drop.m_itemData))
			{
				return(false);
			}
			return(Village.Find(drop.transform.position) == null);
		}

		/// <summary>
		/// Checks whether something has lain on the ground long enough for a dvergr viking to take it - a while longer when
		/// a player dropped it, so what they just put down is left to them
		/// </summary>
		/// <param name="lain">How long it has lain, in seconds</param>
		/// <param name="fromPlayer">Whether a player dropped it</param>
		/// <returns>True when it has</returns>
		internal static bool Settled(float lain, bool fromPlayer)
		{
			return(lain >= (fromPlayer ? PlayerDropSettle : DropSettle));
		}
	}
}
