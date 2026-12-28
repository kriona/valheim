using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The tombstones PC and NPC vikings leave when they die (see VikingCore.DropGrave) - how long one has stood, and
	/// when it goes, the way the items it holds would go from the ground
	/// </summary>
	internal static class VikingGraves
	{
		/// <summary>
		/// How near a player keeps an item on the ground from going, and how high a player's base has to be for an item
		/// in it to stay, in meters, as ItemDrop.TimedDestruction and ItemDrop.IsInsideBase have them
		/// </summary>
		private const float PlayerNear = 25f;
		private const float BaseMinHeight = 28f;

		/// <summary>
		/// Works out how long a viking's tombstone has stood, from its time of death
		/// </summary>
		/// <param name="view">The tombstone</param>
		/// <returns>How long, in seconds</returns>
		public static double Standing(ZNetView view)
		{
			System.DateTime died = new System.DateTime(view.GetZDO().GetLong(ZDOVars.s_timeOfDeath, 0L));
			return((ZNet.instance.GetTime() - died).TotalSeconds);
		}

		/// <summary>
		/// Checks whether a viking's tombstone is stuck in tar, as ItemDrop.InTar checks an item
		/// </summary>
		/// <param name="view">The tombstone</param>
		/// <returns>True when it is</returns>
		public static bool InTar(ZNetView view)
		{
			Floating floating = view.GetComponent<Floating>();
			return(floating != null && floating.IsInTar());
		}

		/// <summary>
		/// Checks whether a viking's tombstone goes now, following ItemDrop.TimedDestruction for an item on the ground
		/// </summary>
		/// <param name="view">The tombstone</param>
		/// <returns>True when it goes</returns>
		public static bool TimedOut(ZNetView view)
		{
			Vector3 position = view.transform.position;
			bool inBase = (position.y > BaseMinHeight && EffectArea.IsPointInsideArea(position, EffectArea.Type.PlayerBase) != null);
			return(Expires(Standing(view), inBase, Player.IsPlayerInRange(position, PlayerNear), InTar(view)));
		}

		/// <summary>
		/// Works out whether a viking's tombstone goes - once it has stood as long as an item on the ground lasts, out of
		/// a player's base, with no player near and not stuck in tar
		/// </summary>
		/// <param name="standing">How long it has stood, in seconds</param>
		/// <param name="inBase">Whether it stands in a player's base high enough to keep it</param>
		/// <param name="playerNear">Whether a player is within PlayerNear of it</param>
		/// <param name="inTar">Whether it's stuck in tar</param>
		/// <returns>True when it goes</returns>
		internal static bool Expires(double standing, bool inBase, bool playerNear, bool inTar)
		{
			return(standing >= ItemDrop.c_AutoDestroyTimeout && !inBase && !playerNear && !inTar);
		}

		/// <summary>
		/// Destroys every loaded viking's tombstone this client owns, with what's in it, as the game's removedrops command
		/// destroys the items on the ground - players' tombstones stay
		/// </summary>
		/// <returns>How many it destroyed</returns>
		public static int RemoveAll()
		{
			int removed = 0;
			foreach (TombStone grave in Object.FindObjectsByType<TombStone>(FindObjectsSortMode.None))
			{
				ZNetView view = grave.m_nview;
				if (view != null && view.IsValid() && view.IsOwner() && view.GetZDO().GetBool(VikingCore.GraveKey))
				{
					view.Destroy();
					removed++;
				}
			}
			return(removed);
		}
	}
}
