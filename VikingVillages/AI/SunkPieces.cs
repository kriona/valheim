using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Finds the building piece a creature's feet are sunk into - a piece whose collider a small ball just above its
	/// feet touches, with that collider's own top straight above its feet more than Depth over them - and works out
	/// whether one sunk into it is lifted back onto its top (see VillageLife.LiftOutOfPiece)
	/// </summary>
	/// <remarks>
	/// Each piece the ball touches is measured from its own collider, so a carpet or rug lying on a floor's top, which a
	/// line down from above meets first, doesn't hide the floor its feet are inside, and a piece over its head, like a
	/// stair it walks under, isn't touched by the ball
	/// </remarks>
	internal static class SunkPieces
	{
		/// <summary>
		/// How far above a creature's feet the top of a piece they touch has to stand for them to count as sunk into it,
		/// in meters - more than a step onto a floor's edge
		/// </summary>
		public const float Depth = 0.3f;

		/// <summary>
		/// How far above its feet the top of the piece a creature is sunk into can stand for it to be lifted onto it, in
		/// meters - a floor's thickness and a little more, never a wall's height
		/// </summary>
		public const float LiftMax = 1.5f;

		/// <summary>
		/// How far above or below a piece's top the navmesh's point a creature is lifted onto can stand, in meters
		/// </summary>
		public const float TopSlack = 0.5f;

		/// <summary>
		/// The radius of the ball looked around a creature's feet with, in meters, which sits its own width above them
		/// </summary>
		private const float Probe = 0.1f;

		/// <summary>
		/// How far above a creature's feet the line down to a piece's top starts, in meters
		/// </summary>
		private const float Look = 1.5f;

		/// <summary>
		/// The layers pieces are looked for on, and the colliders the ball touched
		/// </summary>
		private static int mask;
		private static readonly Collider[] touched = new Collider[16];

		/// <summary>
		/// Finds the piece a creature's feet are sunk into - of the pieces it's sunk into, the one with the lowest top,
		/// the first it would stand on - leaving out triggers and anything with a body of its own, like a boat or cart
		/// </summary>
		/// <param name="feet">Where its feet are</param>
		/// <param name="piece">Given the piece's collider, or null when there's none</param>
		/// <param name="top">Given the height of the piece's top straight above its feet, or the feet's height</param>
		/// <returns>True when its feet are sunk into one</returns>
		internal static bool Find(Vector3 feet, out Collider piece, out float top)
		{
			piece = null;
			top = feet.y;
			if (mask == 0)
			{
				mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
			}
			int count = Physics.OverlapSphereNonAlloc(feet + Vector3.up * (Probe * 2f), Probe, touched, mask, QueryTriggerInteraction.Ignore);
			Ray down = new Ray(feet + Vector3.up * Look, Vector3.down);
			for (int i = 0; i < count; i++)
			{
				Collider collider = touched[i];
				if (collider == null || collider.isTrigger || collider.attachedRigidbody != null || collider.GetComponentInParent<Piece>() == null)
				{
					continue;
				}
				if (!collider.Raycast(down, out RaycastHit hit, Look) || !Sunk(feet.y, hit.point.y))
				{
					continue;
				}
				if (piece == null || hit.point.y < top)
				{
					piece = collider;
					top = hit.point.y;
				}
			}
			return(piece != null);
		}

		/// <summary>
		/// Checks whether a piece's top stands far enough above a creature's feet for them to count as sunk into it
		/// </summary>
		/// <param name="feet">The height of its feet</param>
		/// <param name="top">The height of the piece's top straight above them</param>
		/// <returns>True when it's more than Depth above them</returns>
		internal static bool Sunk(float feet, float top)
		{
			return(top - feet > Depth);
		}

		/// <summary>
		/// Checks whether a creature sunk into a piece is lifted onto its top - sunk into it, with its top no more than
		/// LiftMax above its feet
		/// </summary>
		/// <param name="feet">The height of its feet</param>
		/// <param name="top">The height of the piece's top straight above them</param>
		/// <returns>True when it is</returns>
		internal static bool Liftable(float feet, float top)
		{
			return(Sunk(feet, top) && top - feet <= LiftMax);
		}

		/// <summary>
		/// Checks whether a point found on the navmesh stands on a piece's top, within TopSlack of its height
		/// </summary>
		/// <param name="spot">The height of the point</param>
		/// <param name="top">The height of the piece's top</param>
		/// <returns>True when it does</returns>
		internal static bool OnTop(float spot, float top)
		{
			return(Mathf.Abs(spot - top) <= TopSlack);
		}
	}
}
