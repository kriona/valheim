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
			if (!LocalBounds(cart.transform, out Bounds bounds))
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
		/// Works out what an object's solid colliders take up, in its own space
		/// </summary>
		/// <param name="root">The object</param>
		/// <param name="bounds">Set to what they take up, around the object's origin as it's turned</param>
		/// <returns>False when it has no solid colliders</returns>
		internal static bool LocalBounds(Transform root, out Bounds bounds)
		{
			bounds = new Bounds();
			bool found = false;
			foreach (Collider collider in root.GetComponentsInChildren<Collider>())
			{
				if (collider.isTrigger || !collider.enabled)
				{
					continue;
				}
				Bounds world = collider.bounds;
				for (int corner = 0; corner < 8; corner++)
				{
					Vector3 point = new Vector3(((corner & 1) != 0) ? world.max.x : world.min.x, ((corner & 2) != 0) ? world.max.y : world.min.y, ((corner & 4) != 0) ? world.max.z : world.min.z);
					Vector3 local = root.InverseTransformPoint(point);
					if (found)
					{
						bounds.Encapsulate(local);
					}
					else
					{
						bounds = new Bounds(local, Vector3.zero);
						found = true;
					}
				}
			}
			return(found);
		}
	}
}
