using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Hides the haze around a Dvergr mage's staff while it's slung on the Dvergr's back (see DvergrSheathe), where it
	/// would fog and glare over the streets it walks - an ice staff's blue smoke, and the glow around a fire, support or
	/// healing staff's head - and brings it back once the staff is drawn. The staff's own light and its glowing head
	/// stay as they are
	/// </summary>
	/// <remarks>
	/// A mage wears its staff the way armor is worn rather than holding it as its weapon, so it's found among what the
	/// Dvergr wears. The haze's renderers are turned off, which hides the trail the ice staff's smoke has already left
	/// as well
	/// </remarks>
	internal class DvergrStaffHaze
	{
		/// <summary>
		/// The start of the names of the particle systems hidden on each staff, by the staff's prefab hash, as the
		/// Dvergr's equipment notes what it wears - the ice staff's smoke, and the glow of the rest
		/// </summary>
		private static readonly Dictionary<int, string> HazeByStaff = new Dictionary<int, string>
		{
			{ "DvergerStaffIce".GetStableHashCode(), "smoke" },
			{ "DvergerStaffFire".GetStableHashCode(), "flare" },
			{ "DvergerStaffSupport".GetStableHashCode(), "flare" },
			{ "DvergerStaffHeal".GetStableHashCode(), "flare" }
		};

		/// <summary>
		/// The renderers of the haze that's hidden
		/// </summary>
		private readonly List<Renderer> hidden = new List<Renderer>();

		/// <summary>
		/// Hides the haze of the staff a Dvergr wears, when it wears one with haze
		/// </summary>
		/// <param name="vis">The Dvergr's equipment, or null</param>
		public void Hide(VisEquipment vis)
		{
			Show();
			List<GameObject> staff = FindStaff(vis, out string prefix);
			if (staff == null)
			{
				return;
			}
			foreach (GameObject part in staff)
			{
				if (part == null)
				{
					continue;
				}
				foreach (ParticleSystemRenderer renderer in part.GetComponentsInChildren<ParticleSystemRenderer>(true))
				{
					if (renderer.enabled && renderer.name.StartsWith(prefix))
					{
						renderer.enabled = false;
						hidden.Add(renderer);
					}
				}
			}
		}

		/// <summary>
		/// Shows the hidden haze again, when its staff is still there
		/// </summary>
		public void Show()
		{
			foreach (Renderer renderer in hidden)
			{
				if (renderer != null)
				{
					renderer.enabled = true;
				}
			}
			hidden.Clear();
		}

		/// <summary>
		/// Finds what a Dvergr shows of a staff with haze, in whichever slot it wears it
		/// </summary>
		/// <param name="vis">The Dvergr's equipment, or null</param>
		/// <param name="prefix">The start of the names of the staff's haze, or null</param>
		/// <returns>The staff's shown parts, or null when it doesn't wear one</returns>
		private static List<GameObject> FindStaff(VisEquipment vis, out string prefix)
		{
			prefix = null;
			if (vis == null)
			{
				return(null);
			}
			int[] hashes = { vis.m_currentChestItemHash, vis.m_currentLegItemHash, vis.m_currentShoulderItemHash, vis.m_currentUtilityItemHash, vis.m_currentTrinketItemHash };
			List<GameObject>[] shown = { vis.m_chestItemInstances, vis.m_legItemInstances, vis.m_shoulderItemInstances, vis.m_utilityItemInstances, vis.m_trinketItemInstances };
			for (int i = 0; i < hashes.Length; i++)
			{
				if (shown[i] != null && HazeByStaff.TryGetValue(hashes[i], out prefix))
				{
					return(shown[i]);
				}
			}
			prefix = null;
			return(null);
		}
	}
}
