using UnityEngine;

namespace BuildWater
{
	/// <summary>
	/// Lets a player with build costs turned off take down a water piece with the hammer, as the game takes down a
	/// piece with no WearNTear - the game's own aim passes through water, whose colliders are triggers on the water
	/// volumes' layer
	/// </summary>
	/// <remarks>
	/// The hammer hovers over the water piece aimed at, as over any other piece, since the game plays the hammer's
	/// effect at the piece it hovers over once one is taken down
	/// </remarks>
	internal static class WaterRemoval
	{
		/// <summary>
		/// How far the aim reaches, as far as the game's
		/// </summary>
		private const float AimDistance = 50f;

		/// <summary>
		/// The game's layers for taking down pieces, with the water volumes' layer
		/// </summary>
		private static int mask;

		/// <summary>
		/// What the aim met, kept between calls - the most colliders it looks through
		/// </summary>
		private static readonly RaycastHit[] hits = new RaycastHit[32];

		/// <summary>
		/// Has the hammer hover over the water piece the player aims at, when they have build costs turned off, following
		/// Player.UpdateWearNTearHover
		/// </summary>
		/// <param name="player">The player</param>
		public static void Hover(Player player)
		{
			WaterBlock block = Aimed(player);
			if (block != null)
			{
				player.m_hoveringPiece = block.GetComponent<Piece>();
			}
		}

		/// <summary>
		/// Takes down the water piece the player aims at, when they have build costs turned off, following
		/// Player.RemovePiece
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="removed">Set to whether the piece was taken down</param>
		/// <returns>True when they aimed at a water piece, so the game takes down nothing else</returns>
		public static bool TryRemove(Player player, out bool removed)
		{
			removed = false;
			WaterBlock block = Aimed(player);
			if (block == null)
			{
				return(false);
			}
			Vector3 position = block.transform.position;
			if (!PrivateArea.CheckAccess(position))
			{
				player.Message(MessageHud.MessageType.Center, "$msg_privatezone");
				return(true);
			}
			ZNetView view = block.GetComponent<ZNetView>();
			Piece piece = block.GetComponent<Piece>();
			if (view == null || !view.IsValid())
			{
				return(true);
			}
			view.ClaimOwnership();
			if (piece != null)
			{
				piece.m_placeEffect.Create(position, block.transform.rotation, null, 1f, -1);
			}
			player.m_removeEffects.Create(position, Quaternion.identity, null, 1f, -1);
			ZNetScene.instance.Destroy(block.gameObject);
			ItemDrop.ItemData rightItem = player.GetRightItem();
			if (rightItem != null)
			{
				player.FaceLookDirection();
				player.m_zanim.SetTrigger(rightItem.m_shared.m_attack.m_attackAnimation);
			}
			removed = true;
			return(true);
		}

		/// <summary>
		/// Finds the water piece a player with build costs turned off aims at - when it's nearer than anything else the
		/// hammer would take down, and within their reach
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The piece, or null when they don't aim at water or have build costs on</returns>
		private static WaterBlock Aimed(Player player)
		{
			if (!player.NoCostCheat() || GameCamera.instance == null || ZNetScene.instance == null)
			{
				return(null);
			}
			if (mask == 0)
			{
				mask = player.m_removeRayMask | LayerMask.GetMask("WaterVolume");
			}
			Transform eye = GameCamera.instance.transform;
			int count = Physics.RaycastNonAlloc(eye.position, eye.forward, hits, AimDistance, mask, QueryTriggerInteraction.Collide);
			// Other things' triggers, like a fire's or a bed's, are looked through, as the game's own aim does
			float solid = float.MaxValue;
			float nearest = float.MaxValue;
			WaterBlock found = null;
			for (int i = 0; i < count; i++)
			{
				RaycastHit hit = hits[i];
				WaterBlock block = hit.collider.GetComponentInParent<WaterBlock>();
				if (block != null && block.Live && hit.collider.isTrigger)
				{
					if (hit.distance < nearest)
					{
						nearest = hit.distance;
						found = block;
					}
				}
				else if (!hit.collider.isTrigger)
				{
					solid = Mathf.Min(solid, hit.distance);
				}
			}
			if (found == null || nearest > solid || Vector3.Distance(eye.position + (eye.forward * nearest), player.m_eye.position) >= player.m_maxPlaceDistance)
			{
				return(null);
			}
			return(found);
		}
	}
}
