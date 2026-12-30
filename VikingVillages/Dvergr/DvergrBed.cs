using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The bed in the game's Dvergr bed, which is only a prop without one, so the PC and NPC Dvergr can sleep in it (see
	/// PCDvergr.SleepsIn) - Dvergr Build Pieces' Dvergr bed is placed as the same prop. No player can claim it or sleep
	/// in it
	/// </summary>
	/// <remarks>
	/// It's on the prop's prefab while the mod is off too, when it shows and does nothing. The game finds what a player
	/// looks at and uses through Hoverable and Interactable, so listing both again has it use the methods here rather
	/// than Bed's own, which aren't virtual
	/// </remarks>
	internal class DvergrBed : Bed, Hoverable, Interactable
	{
		/// <summary>
		/// The game's Dvergr bed
		/// </summary>
		internal const string PropPrefab = "dvergrprops_bed";

		/// <summary>
		/// How high above the prop's origin a Dvergr lies, in meters - 0.04 over the top of its collider
		/// </summary>
		internal const float LieHeight = 0.44f;

		/// <summary>
		/// The name of the point a Dvergr lies at, which the game's beds have too
		/// </summary>
		private const string PointName = "spawnpoint";

		/// <summary>
		/// What a player is told on trying to use one in a village
		/// </summary>
		private const string Refusal = "This bed is for the Dvergr";

		/// <summary>
		/// Puts the bed on the prop's prefab, unless another mod has given it one
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		public static void Register(ZNetScene scene)
		{
			GameObject prop = scene.GetPrefab(PropPrefab);
			if (prop != null && prop.GetComponent<Bed>() == null)
			{
				prop.AddComponent<DvergrBed>();
			}
		}

		/// <summary>
		/// Makes the point a Dvergr lies at before the bed sets itself up
		/// </summary>
		private new void Awake()
		{
			if (m_spawnPoint == null)
			{
				m_spawnPoint = new GameObject(PointName).transform;
				m_spawnPoint.SetParent(transform, false);
				m_spawnPoint.localPosition = new Vector3(0f, LieHeight, 0f);
			}
			base.Awake();
		}

		/// <summary>
		/// Names a village's bed after the Dvergr who sleeps in it (see BedHoverPatch.NameOf), and marks one a player built
		/// that isn't sheltered enough to bring the village a Dvergr
		/// </summary>
		/// <returns>The name, or nothing away from a village</returns>
		public new string GetHoverText()
		{
			Village village = NearVillage();
			if (village == null)
			{
				return("");
			}
			ZDO zdo = m_nview.GetZDO();
			bool brings = (zdo.GetLong(ZDOVars.s_creator, 0L) != 0L && !village.IsCity());
			return(BedHoverPatch.NameOf(VillageBeds.Holder(zdo, village), "Dvergr") + ((brings && !BedHoverPatch.Sheltered(this, zdo.m_uid)) ? " (not sheltered)" : ""));
		}

		/// <summary>
		/// Tells a player using a village's bed who it's for
		/// </summary>
		/// <param name="human">Who's using it</param>
		/// <param name="repeat">Whether the key is held down</param>
		/// <param name="alt">Whether the alternate use key is held</param>
		/// <returns>False, as it's never used</returns>
		public new bool Interact(Humanoid human, bool repeat, bool alt)
		{
			if (!repeat && NearVillage() != null)
			{
				human.Message(MessageHud.MessageType.Center, Refusal);
			}
			return(false);
		}

		/// <summary>
		/// Finds the village the bed is in, or near enough to for a player's to bring it a Dvergr (see VillageBeds.GrowReach)
		/// </summary>
		/// <returns>The village, or null when there's none or the mod is off</returns>
		private Village NearVillage()
		{
			if (!ModSwitch.IsOn || m_nview == null || !m_nview.IsValid())
			{
				return(null);
			}
			Village village = Village.Find(transform.position);
			return((village != null && village.DistanceOutside(transform.position) <= VillageBeds.GrowReach) ? village : null);
		}
	}
}
