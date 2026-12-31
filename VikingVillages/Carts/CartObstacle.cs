using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Has the vikings, and every other creature, find their way around a cart standing still, rather than walking into
	/// it - each cart, the vikings' and players' alike, cuts its shape out of the navmesh their paths are found on, the
	/// way a wall does, once it has stood still a moment
	/// </summary>
	/// <remarks>
	/// The game's navmesh is built from the ground and what's built on it, leaving out what moves, like a cart, so a
	/// path ran straight through one. A carving obstacle the size of the cart's colliders cuts it out again, widened by
	/// each creature's own size, which every creature's paths go around - only while the cart stands still, so one
	/// being pulled cuts nothing. A path ending at the cart, to load or hitch it, ends at the edge of the hole, where
	/// the game puts the end of a path that's off the navmesh
	/// </remarks>
	internal static class CartObstacle
	{
		/// <summary>
		/// How far a cart moves before it stops cutting its shape out, in meters, and how long it stands still before it
		/// cuts it out again, in seconds
		/// </summary>
		private const float MoveThreshold = 0.3f;
		private const float TimeToStationary = 1f;

		/// <summary>
		/// Gives a cart its carving obstacle, the size of its colliders, once - not a build ghost, which has no ZDO
		/// </summary>
		/// <param name="cart">The cart, as it wakes</param>
		public static void Add(Vagon cart)
		{
			if (cart == null || cart.m_nview == null || cart.m_nview.GetZDO() == null || cart.GetComponent<NavMeshObstacle>() != null)
			{
				return;
			}
			if (!LocalBounds(cart, out Bounds bounds))
			{
				return;
			}
			NavMeshObstacle obstacle = cart.gameObject.AddComponent<NavMeshObstacle>();
			obstacle.shape = NavMeshObstacleShape.Box;
			obstacle.center = bounds.center;
			obstacle.size = bounds.size;
			obstacle.carving = true;
			obstacle.carveOnlyStationary = true;
			obstacle.carvingMoveThreshold = MoveThreshold;
			obstacle.carvingTimeToStationary = TimeToStationary;
			added.RemoveAll((NavMeshObstacle each) => each == null);
			added.Add(obstacle);
		}

		/// <summary>
		/// The obstacles given to carts, so they can be taken away again
		/// </summary>
		private static readonly List<NavMeshObstacle> added = new List<NavMeshObstacle>();

		/// <summary>
		/// Gives every cart loaded its obstacle, for when the mod is turned on, as those that woke while it was off, or
		/// lost theirs as it was turned off, have none
		/// </summary>
		public static void AddToLoaded()
		{
			foreach (Vagon cart in new List<Vagon>(Vagon.m_instances))
			{
				Add(cart);
			}
		}

		/// <summary>
		/// Takes away every cart's obstacle, for when the mod is turned off, so creatures find their way as the game has
		/// them
		/// </summary>
		public static void RemoveAll()
		{
			foreach (NavMeshObstacle obstacle in added)
			{
				if (obstacle != null)
				{
					Object.Destroy(obstacle);
				}
			}
			added.Clear();
		}

		/// <summary>
		/// Works out what a cart's solid colliders take up, its shafts and wheels included, in its own space - the same
		/// however the cart is turned
		/// </summary>
		/// <param name="cart">The cart</param>
		/// <param name="bounds">Set to what they take up, around the cart's origin</param>
		/// <returns>False when it has no solid colliders</returns>
		private static bool LocalBounds(Vagon cart, out Bounds bounds)
		{
			return(Surround(PartsOf(cart), float.PositiveInfinity, out bounds));
		}

		/// <summary>
		/// Works out what a cart's bed takes up, in its own space - its solid colliders but the shafts, which its puller
		/// stands between (see IsShaft)
		/// </summary>
		/// <param name="cart">The cart</param>
		/// <param name="bounds">Set to what it takes up, around the cart's origin</param>
		/// <returns>False when it has no bed</returns>
		internal static bool BedBounds(Vagon cart, out Bounds bounds)
		{
			return(Surround(PartsOf(cart), cart.transform.InverseTransformPoint(cart.m_attachPoint.position).z, out bounds));
		}

		/// <summary>
		/// Gets the box around each of a cart's solid colliders, in the cart's own space
		/// </summary>
		/// <param name="cart">The cart</param>
		/// <returns>The boxes</returns>
		private static List<Bounds> PartsOf(Vagon cart)
		{
			List<Bounds> parts = new List<Bounds>();
			Matrix4x4 toCart = cart.transform.worldToLocalMatrix;
			foreach (Collider collider in cart.GetComponentsInChildren<Collider>())
			{
				if (collider.isTrigger || !collider.enabled)
				{
					continue;
				}
				// A kind of collider that can't be measured around itself takes up its box in the world, which holds all of it
				bool measured = VillageFurnishing.LocalBounds(collider, out Bounds local);
				parts.Add(measured ? Moved(local, toCart * collider.transform.localToWorldMatrix) : Moved(collider.bounds, toCart));
			}
			return(parts);
		}

		/// <summary>
		/// Gets the box that holds all of another, moved into another space
		/// </summary>
		/// <param name="box">The box</param>
		/// <param name="move">What moves a point into the other space</param>
		/// <returns>The box there</returns>
		internal static Bounds Moved(Bounds box, Matrix4x4 move)
		{
			Bounds moved = new Bounds(move.MultiplyPoint3x4(box.center), Vector3.zero);
			for (int corner = 0; corner < 8; corner++)
			{
				moved.Encapsulate(move.MultiplyPoint3x4(new Vector3(((corner & 1) != 0) ? box.max.x : box.min.x, ((corner & 2) != 0) ? box.max.y : box.min.y, ((corner & 4) != 0) ? box.max.z : box.min.z)));
			}
			return(moved);
		}

		/// <summary>
		/// Gets the box around a cart's parts, leaving out its shafts (see IsShaft)
		/// </summary>
		/// <param name="parts">The box around each part, in the cart's own space</param>
		/// <param name="handle">How far ahead of the cart's origin its handle is, in meters, or infinity to leave none
		/// out</param>
		/// <param name="bounds">Set to the box</param>
		/// <returns>False when there are no parts, or only shafts</returns>
		internal static bool Surround(List<Bounds> parts, float handle, out Bounds bounds)
		{
			bounds = new Bounds();
			bool found = false;
			foreach (Bounds part in parts)
			{
				if (IsShaft(part, handle))
				{
					continue;
				}
				if (found)
				{
					bounds.Encapsulate(part);
				}
				else
				{
					bounds = part;
					found = true;
				}
			}
			return(found);
		}

		/// <summary>
		/// Checks whether a part of a cart is a shaft - one that reaches as far ahead as the handle its puller holds
		/// </summary>
		/// <param name="part">The box around the part, in the cart's own space</param>
		/// <param name="handle">How far ahead of the cart's origin its handle is, in meters</param>
		/// <returns>True when it is</returns>
		private static bool IsShaft(Bounds part, float handle)
		{
			return(part.max.z >= handle);
		}
	}
}
