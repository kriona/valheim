using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Holding a viking in place - facing a spot, sitting or lying attached to a chair or bed, and the hammer or prop
	/// it holds while it works
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Stops the viking and turns it to face a point
		/// </summary>
		/// <param name="point">The point</param>
		private void Face(Vector3 point)
		{
			ai.StopMoving();
			Vector3 look = point;
			look.y = humanoid.m_eye.position.y;
			ai.LookAt(look);
		}

		/// <summary>
		/// Lays the viking on a bed or sits it on a chair, ignoring the piece's colliders while it's there
		/// </summary>
		/// <param name="point">Where it lies or sits</param>
		/// <param name="piece">The bed or chair</param>
		private void Attach(Transform point, GameObject piece)
		{
			Detach();
			attachPoint = point;
			inBed = (piece.GetComponent<Bed>() != null);
			bedFrom = transform.position;
			attachColliders = piece.GetComponentsInChildren<Collider>();
			foreach (Collider collider in attachColliders)
			{
				Physics.IgnoreCollision(humanoid.m_collider, collider, true);
			}
			humanoid.m_body.useGravity = false;
			body.SetSeated(true);
			HoldAttached();
		}

		/// <summary>
		/// Gets the viking off the bed or chair it's on - onto the floor beside a bed (see BedSideSpot) or beside a chair
		/// (see ChairStand) when there's room, and otherwise a little above where it was
		/// </summary>
		private void Detach()
		{
			if (attachPoint == null && attachColliders == null)
			{
				return;
			}
			if (inBed && BedSideSpot(out Vector3 bedSide, out bool onNavmesh))
			{
				TestLog.Count("Getting out of bed, by where the viking stands", (onNavmesh ? "beside the bed" : "beside the bed, off the navmesh"));
				if (!onNavmesh && (TestLog.On || Player.m_debugMode))
				{
					Plugin.Log.LogInfo("Bed: " + TestLog.Label(humanoid) + " gets out of bed at " + Coords.Of(attachPoint.position, "F1") + " onto the floor at " + Coords.Of(bedSide, "F1") + ", off the navmesh, as no side with room is on it - it lay down from " + Coords.Of(bedFrom, "F1"));
				}
				DetachTo(bedSide);
				return;
			}
			if (inBed)
			{
				TestLog.Count("Getting out of bed, by where the viking stands", "on the bed, with no room beside it");
			}
			if (!inBed && ChairStand.IsChair(attachPoint) && ChairStand.FindSpot(attachPoint, humanoid.m_collider, out Vector3 beside))
			{
				DetachTo(beside);
				return;
			}
			DetachTo((attachPoint != null) ? attachPoint.position + Vector3.up * 0.5f : transform.position);
		}

		/// <summary>
		/// Finds where the viking getting out of its bed stands - on the floor the bed stands on, at one of the points
		/// beside its solid colliders' bounds (see BedSides.Points), the side it lay down from first (see bedFrom), with
		/// room for its body (see ChairStand.StandsAt) and in sight of the bed's middle, so it never stands past a wall
		/// the bed is against - the first of them on the navmesh at the floor's height, and otherwise the first with room
		/// (see BedSides.Pick)
		/// </summary>
		/// <param name="spot">Set to where its feet go</param>
		/// <param name="onNavmesh">Set to whether the spot is on the navmesh (see BedSides.NearNavmesh)</param>
		/// <returns>False when the bed is gone or no side has room</returns>
		private bool BedSideSpot(out Vector3 spot, out bool onNavmesh)
		{
			spot = Vector3.zero;
			onNavmesh = false;
			Bed bed = ((attachPoint != null) ? attachPoint.GetComponentInParent<Bed>() : null);
			if (bed == null || attachColliders == null)
			{
				return(false);
			}
			bool any = false;
			Bounds bounds = new Bounds(bed.transform.position, Vector3.zero);
			foreach (Collider collider in attachColliders)
			{
				if (collider == null || collider.isTrigger || !collider.enabled)
				{
					continue;
				}
				if (!any)
				{
					bounds = collider.bounds;
					any = true;
				}
				else
				{
					bounds.Encapsulate(collider.bounds);
				}
			}
			if (!any)
			{
				return(false);
			}
			float floor = bed.transform.position.y;
			Vector3 middle = new Vector3(bounds.center.x, floor, bounds.center.z);
			List<Vector3> roomy = new List<Vector3>();
			List<bool> nearNavmesh = new List<bool>();
			foreach (Vector3 point in BedSides.Points(bounds.center, bounds.extents, floor, bedFrom))
			{
				if (!ChairStand.StandsAt(point, floor, humanoid.m_collider, out Vector3 standing) || !VikingDoors.InSight(middle, standing, null))
				{
					continue;
				}
				bool found = NavmeshPoints.FindValidPoint(out Vector3 navmesh, standing, BedSides.NavmeshSnap, ai.m_pathAgentType);
				bool near = BedSides.NearNavmesh(found, navmesh.y - standing.y);
				roomy.Add(standing);
				nearNavmesh.Add(near);
				// The sides after the first on the navmesh aren't needed
				if (near)
				{
					break;
				}
			}
			int pick = BedSides.Pick(nearNavmesh);
			if (pick < 0)
			{
				return(false);
			}
			spot = roomy[pick];
			onNavmesh = nearNavmesh[pick];
			return(true);
		}

		/// <summary>
		/// Gets the viking off the bed or chair it's on, standing at a spot - moving on with what it sat on when that
		/// moves, like a ship, and otherwise still, measuring any fall from there - and puts its collider back where it
		/// meets the floor and the ground
		/// </summary>
		/// <param name="standing">Where it stands</param>
		private void DetachTo(Vector3 standing)
		{
			if (attachPoint == null && attachColliders == null)
			{
				return;
			}
			Rigidbody carrier = ((attachPoint != null) ? attachPoint.GetComponentInParent<Rigidbody>() : null);
			Vector3 velocity = ((carrier != null) ? carrier.GetPointVelocity(standing) : Vector3.zero);
			if (attachColliders != null)
			{
				foreach (Collider collider in attachColliders)
				{
					if (collider != null && humanoid.m_collider != null)
					{
						Physics.IgnoreCollision(humanoid.m_collider, collider, false);
					}
				}
			}
			attachPoint = null;
			attachColliders = null;
			inBed = false;
			if (body != null)
			{
				body.SetSeated(false);
			}
			if (humanoid != null && humanoid.m_body != null)
			{
				humanoid.m_body.useGravity = true;
				humanoid.m_body.linearVelocity = velocity;
				humanoid.m_body.angularVelocity = Vector3.zero;
				humanoid.m_body.position = standing;
				transform.position = standing;
				// Any fall is measured from where it's put down, so a spot lower than the bed or seat isn't taken for a fall
				// from there (see LivingVikingBody.LandingHeight)
				humanoid.m_maxAirAltitude = standing.y;
				// The game keeps an attached character's collider on its character_net layer, which passes through
				// pieces and the ground, until its next character update (see Character.UpdateLayer) - the viking is put
				// back on the character layer at once, so it can't fall through the floor before that update runs
				Collider collider = humanoid.m_collider;
				if (collider != null && collider.gameObject.layer == Character.s_characterNetLayer && nview != null && nview.IsValid() && nview.IsOwner() && !humanoid.IsAttached())
				{
					collider.gameObject.layer = Character.s_characterLayer;
				}
			}
		}

		/// <summary>
		/// Holds the viking where it lies or sits, still - with its gravity off, which the game's own motion update turns
		/// back on every physics update, the way it does for a player sitting down - moving with what it sits on when that
		/// moves, like a ship, so it keeps up with it between physics updates rather than jumping after it (see
		/// Player.UpdateAttach). It faces the way its seat does, or a rider standing in a valkyrie's saddle to shoot faces
		/// what they shoot at (see standFacing)
		/// </summary>
		private void HoldAttached()
		{
			Quaternion turn = ((standFacing.sqrMagnitude > 0.0001f) ? Quaternion.LookRotation(standFacing, Vector3.up) : attachPoint.rotation);
			heldAt = attachPoint.position;
			transform.position = attachPoint.position;
			transform.rotation = turn;
			humanoid.m_body.position = attachPoint.position;
			humanoid.m_body.rotation = turn;
			humanoid.m_body.useGravity = false;
			Rigidbody carrier = attachPoint.GetComponentInParent<Rigidbody>();
			humanoid.m_body.linearVelocity = ((carrier != null) ? carrier.GetPointVelocity(attachPoint.position) : Vector3.zero);
			humanoid.m_body.angularVelocity = Vector3.zero;
			humanoid.m_maxAirAltitude = attachPoint.position.y;
			// Its seat's colliders are ignored, so it touches no ground - it's kept counted as on the ground, and still,
			// or its animation flips between falling, walking and sitting
			humanoid.m_lastGroundTouch = 0f;
			humanoid.m_currentVel = Vector3.zero;
			humanoid.SetMoveDir(Vector3.zero);
		}

		/// <summary>
		/// Holds the viking on the bed or chair it's on right after the game's motion update has moved it, so the physics
		/// that follows has nothing to move, and notes when the motion update last ran, for the log
		/// </summary>
		public void AfterMotion()
		{
			motionAt = Time.time;
			if (attachPoint != null && nview != null && nview.IsValid() && nview.IsOwner())
			{
				HoldAttached();
			}
		}

		/// <summary>
		/// Has the viking take out its own hammer (see OwnHammer), or else, for the work on the road that takes none of
		/// its own, a hammer to hold for show - or puts its own away and takes away whatever it holds for show
		/// </summary>
		/// <param name="hold">True to hold a hammer</param>
		private void HoldHammer(bool hold)
		{
			if (humanoid == null)
			{
				return;
			}
			ItemDrop.ItemData own = OwnHammer();
			if (hold)
			{
				if (own == null)
				{
					HoldProp(HammerPrefab);
					return;
				}
				if (GearHeld())
				{
					return;
				}
				DropProp();
				if (!humanoid.IsItemEquiped(own))
				{
					humanoid.EquipItem(own, false);
				}
				return;
			}
			if (own != null && humanoid.IsItemEquiped(own))
			{
				humanoid.UnequipItem(own, false);
			}
			DropProp();
		}

		/// <summary>
		/// Takes away whatever the viking holds for show
		/// </summary>
		private void DropProp()
		{
			Inventory inventory = humanoid.GetInventory();
			ItemDrop.ItemData prop = inventory.GetAllItems().Find((ItemDrop.ItemData item) => VikingItems.IsProp(item));
			if (prop == null)
			{
				return;
			}
			if (humanoid.IsItemEquiped(prop))
			{
				humanoid.UnequipItem(prop, false);
			}
			inventory.RemoveItem(prop);
		}

		/// <summary>
		/// Gives the viking something to hold for show while it works, like a hammer or an axe, in place of any other it
		/// holds - taken away again when its job ends (see HoldHammer)
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		private void HoldProp(string prefab)
		{
			if (humanoid == null || GearHeld())
			{
				return;
			}
			Inventory inventory = humanoid.GetInventory();
			ItemDrop.ItemData prop = inventory.GetAllItems().Find((ItemDrop.ItemData item) => VikingItems.IsProp(item));
			if (prop != null && (prop.m_dropPrefab == null || prop.m_dropPrefab.name != prefab))
			{
				HoldHammer(false);
				prop = null;
			}
			if (prop == null)
			{
				prop = inventory.AddItem(prefab, 1, 1, 0, 0L, "", false);
				if (prop == null)
				{
					return;
				}
				prop.m_customData[VikingItems.PropKey] = "1";
			}
			if (!humanoid.IsItemEquiped(prop))
			{
				humanoid.EquipItem(prop, false);
			}
		}
	}
}
