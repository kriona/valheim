using UnityEngine;

namespace LightColor
{
	/// <summary>
	/// Takes the mod's colors off everything in the world when it's turned off, and puts them back on what's already
	/// loaded when it's turned on, the way its patches add them as things load
	/// </summary>
	internal static class TintSwitch
	{
		/// <summary>
		/// Gives the pieces, item stands and players already loaded their tints, which apply the colors stored on them
		/// </summary>
		public static void AddAll()
		{
			foreach (Piece piece in Object.FindObjectsByType<Piece>(FindObjectsSortMode.None))
			{
				PieceAwakePatch.AddTint(piece);
			}
			foreach (ItemStand stand in Object.FindObjectsByType<ItemStand>(FindObjectsSortMode.None))
			{
				if (stand.m_visualItem != null)
				{
					ItemStandSetVisualItemPatch.TintShownItem(stand);
				}
			}
			foreach (VisEquipment equipment in Object.FindObjectsByType<VisEquipment>(FindObjectsSortMode.None))
			{
				if (equipment.m_isPlayer && equipment.GetComponent<HelmetTint>() == null)
				{
					equipment.gameObject.AddComponent<HelmetTint>().Init(equipment);
				}
			}
		}

		/// <summary>
		/// Puts back the game's own colors on every light, glow, sign, helmet, portal frame and teleport swirl the mod
		/// colored, and removes what it added to them
		/// </summary>
		public static void RemoveAll()
		{
			foreach (LightTint tint in Object.FindObjectsByType<LightTint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
			{
				tint.Remove();
			}
			foreach (HelmetTint tint in Object.FindObjectsByType<HelmetTint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
			{
				tint.Remove();
			}
			foreach (TeleportWorld portal in Object.FindObjectsByType<TeleportWorld>(FindObjectsInactive.Include, FindObjectsSortMode.None))
			{
				TeleportWorldUpdatePatch.ResetGlowTexture(portal);
			}
			TeleportSwirl.Remove();
			ShieldDomeRenderPatch.ReleaseBuffers();
		}
	}
}
