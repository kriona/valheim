using UnityEngine;

namespace BuildWater
{
	/// <summary>
	/// Lets a player placing a water piece aim at the water already built, so the new piece lands on its top and snaps
	/// to its corners, stacking for deeper water - the game's aim passes through water, whose colliders are triggers on
	/// the water volumes' layer
	/// </summary>
	internal static class WaterAim
	{
		/// <summary>
		/// How far the aim reaches, as far as the game's, and the most water colliders it looks through
		/// </summary>
		private const float AimDistance = 50f;
		private const int MostHits = 16;

		/// <summary>
		/// The water volumes' layer, and what the aim found
		/// </summary>
		private static int mask;
		private static readonly RaycastHit[] hits = new RaycastHit[MostHits];

		/// <summary>
		/// Moves where a player placing a water piece aims to the water piece they look at, when it's nearer than what
		/// the game's aim found and within their reach, following Player.PieceRayTest
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="found">Whether the game's aim found somewhere to place, set to true when water is found</param>
		/// <param name="point">Where the game's aim landed, set to where the water is met</param>
		/// <param name="normal">The way the surface there faces, set to the water's side's</param>
		/// <param name="piece">The piece the game's aim met, set to the water piece</param>
		/// <param name="heightmap">The ground the game's aim met, set to null on water</param>
		/// <param name="waterSurface">The sea the game's aim met, set to null on water</param>
		public static void Aim(Player player, ref bool found, ref Vector3 point, ref Vector3 normal, ref Piece piece, ref Heightmap heightmap, ref Collider waterSurface)
		{
			if (player.m_buildPieces == null || !WaterPieces.IsWater(player.m_buildPieces.GetSelectedPiece()) || GameCamera.instance == null)
			{
				return;
			}
			if (mask == 0)
			{
				mask = LayerMask.GetMask("WaterVolume");
			}
			Transform eye = GameCamera.instance.transform;
			int count = Physics.RaycastNonAlloc(eye.position, eye.forward, hits, AimDistance, mask, QueryTriggerInteraction.Collide);
			float nearest = (found ? Vector3.Distance(eye.position, point) : float.MaxValue);
			bool aimed = false;
			for (int i = 0; i < count; i++)
			{
				RaycastHit hit = hits[i];
				if (hit.distance >= nearest || Vector3.Distance(player.m_eye.position, hit.point) >= player.m_maxPlaceDistance)
				{
					continue;
				}
				WaterBlock block = hit.collider.GetComponentInParent<WaterBlock>();
				if (block == null || !block.Live)
				{
					continue;
				}
				nearest = hit.distance;
				point = OnTop(player, block, hit);
				normal = hit.normal;
				piece = block.GetComponent<Piece>();
				aimed = true;
			}
			if (aimed)
			{
				heightmap = null;
				waterSurface = null;
				found = true;
			}
		}

		/// <summary>
		/// Where a water piece aimed at a water piece's top goes - lined up with the piece below, square to it, so their
		/// sides meet the same walls (see WaterShapes.StackOffset). The game snaps a piece into line only when one of its
		/// corners is near one below, which a piece's middle, where it's placed, seldom is
		/// </summary>
		/// <param name="player">The player placing it</param>
		/// <param name="below">The water piece aimed at</param>
		/// <param name="hit">Where the aim met it</param>
		/// <returns>Where the new piece's middle goes, or where the aim met the piece when it's not its top, or the new
		/// piece is turned other than square to it</returns>
		private static Vector3 OnTop(Player player, WaterBlock below, RaycastHit hit)
		{
			Transform under = below.transform;
			Piece selected = player.m_buildPieces.GetSelectedPiece();
			WaterBlock above = ((selected != null) ? selected.GetComponent<WaterBlock>() : null);
			if (above == null || Vector3.Dot(hit.normal, under.up) < 0.7f)
			{
				return(hit.point);
			}
			float turn = Mathf.Repeat((player.m_placeRotationDegrees * player.m_placeRotation) - under.eulerAngles.y, 90f);
			if (turn > 1f && turn < 89f)
			{
				return(hit.point);
			}
			Vector3 local = under.InverseTransformPoint(hit.point);
			float halfBelow = WaterShapes.HalfSize(below.Shape);
			float halfAbove = WaterShapes.HalfSize((WaterShape)above.m_shape);
			Vector3 middle = new Vector3(WaterShapes.StackOffset(local.x, halfBelow, halfAbove), WaterShapes.Height, WaterShapes.StackOffset(local.z, halfBelow, halfAbove));
			return(under.TransformPoint(middle));
		}
	}
}
