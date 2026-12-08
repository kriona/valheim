using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Hides a Dvergr ice mage's staff's blue smoke while the Dvergr is inside a city's walls, where it would fog the
	/// streets around it, and brings it back once it's outside or the mod is off
	/// </summary>
	/// <remarks>
	/// The mage wears its staff the way armor is worn rather than holding it as its weapon, so it's found among what the
	/// Dvergr wears. Every client hides the smoke of the staff it shows, from where it sees the Dvergr standing. The
	/// smoke's renderers are turned off, which hides the trail it has already left as well
	/// </remarks>
	internal class DvergrStaffSmoke : MonoBehaviour
	{
		/// <summary>
		/// The ice staff's prefab
		/// </summary>
		private const string StaffPrefab = "DvergerStaffIce";

		/// <summary>
		/// The start of the name of each of the staff's smoke particle systems
		/// </summary>
		private const string SmokePrefix = "smoke";

		/// <summary>
		/// How often the Dvergr looks whether it's in a city, in seconds
		/// </summary>
		private const float PlaceCheck = 1f;

		/// <summary>
		/// The ice staff's prefab hash, as the Dvergr's equipment notes what it wears
		/// </summary>
		private static readonly int StaffHash = StaffPrefab.GetStableHashCode();

		/// <summary>
		/// The Dvergr's equipment
		/// </summary>
		private VisEquipment vis;

		/// <summary>
		/// What the Dvergr shows of the staff whose smoke is hidden, or null, and the hidden smoke
		/// </summary>
		private List<GameObject> hiddenStaff;
		private readonly List<Renderer> smoke = new List<Renderer>();

		/// <summary>
		/// When the Dvergr next looks whether it's in a city, in Time.time seconds
		/// </summary>
		private float nextCheck;

		/// <summary>
		/// Finds the Dvergr's equipment
		/// </summary>
		private void Awake()
		{
			vis = GetComponent<VisEquipment>();
		}

		/// <summary>
		/// Hides the smoke of the staff the Dvergr wears inside a city while the mod is on, and shows it anywhere else -
		/// and hides a new staff's in its turn, since one the Dvergr puts on again is shown afresh with its smoke
		/// </summary>
		private void Update()
		{
			if (Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + PlaceCheck;
			List<GameObject> staff = FindStaff();
			List<GameObject> wanted = ((staff != null && ModSwitch.IsOn && CityBounds.CityAround(transform.position) != null) ? staff : null);
			if (wanted == hiddenStaff)
			{
				return;
			}
			ShowSmoke();
			if (wanted != null)
			{
				HideSmoke(wanted);
			}
		}

		/// <summary>
		/// Finds what the Dvergr shows of the ice staff, in whichever slot it wears it
		/// </summary>
		/// <returns>The staff's shown parts, or null when it doesn't wear one</returns>
		private List<GameObject> FindStaff()
		{
			if (vis == null)
			{
				return(null);
			}
			int[] hashes = { vis.m_currentChestItemHash, vis.m_currentLegItemHash, vis.m_currentShoulderItemHash, vis.m_currentUtilityItemHash, vis.m_currentTrinketItemHash };
			List<GameObject>[] shown = { vis.m_chestItemInstances, vis.m_legItemInstances, vis.m_shoulderItemInstances, vis.m_utilityItemInstances, vis.m_trinketItemInstances };
			for (int i = 0; i < hashes.Length; i++)
			{
				if (hashes[i] == StaffHash && shown[i] != null)
				{
					return(shown[i]);
				}
			}
			return(null);
		}

		/// <summary>
		/// Hides a staff's smoke, noting which renderers it turned off
		/// </summary>
		/// <param name="staff">The staff's shown parts</param>
		private void HideSmoke(List<GameObject> staff)
		{
			hiddenStaff = staff;
			foreach (GameObject part in staff)
			{
				if (part == null)
				{
					continue;
				}
				foreach (ParticleSystemRenderer renderer in part.GetComponentsInChildren<ParticleSystemRenderer>(true))
				{
					if (renderer.enabled && renderer.name.StartsWith(SmokePrefix))
					{
						renderer.enabled = false;
						smoke.Add(renderer);
					}
				}
			}
		}

		/// <summary>
		/// Shows the hidden staff's smoke again, when it's still there
		/// </summary>
		private void ShowSmoke()
		{
			foreach (Renderer renderer in smoke)
			{
				if (renderer != null)
				{
					renderer.enabled = true;
				}
			}
			smoke.Clear();
			hiddenStaff = null;
		}

		/// <summary>
		/// Shows the staff's smoke again
		/// </summary>
		private void OnDestroy()
		{
			ShowSmoke();
		}
	}
}
