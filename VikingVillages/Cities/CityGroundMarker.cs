using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// One of a city's ground markers in the world, which shapes its zone's heightmap to the city's ground while it's
	/// in the world (see CityGround)
	/// </summary>
	internal class CityGroundMarker : MonoBehaviour
	{
		private ZNetView view;

		/// <summary>
		/// The marker's ZDO, or null once it has none
		/// </summary>
		public ZDO Zdo
		{
			get
			{
				return((view != null && view.IsValid()) ? view.GetZDO() : null);
			}
		}

		/// <summary>
		/// The ID of the marker's ZDO, kept after the game lets go of the ZDO as it unloads the marker, or ZDOID.None
		/// when it woke without one
		/// </summary>
		public ZDOID Id { get; private set; } = ZDOID.None;

		/// <summary>
		/// Notes the marker as loaded
		/// </summary>
		private void Awake()
		{
			view = GetComponent<ZNetView>();
			ZDO zdo = Zdo;
			if (zdo != null)
			{
				Id = zdo.m_uid;
			}
			CityGround.Add(this);
		}

		/// <summary>
		/// Forgets the marker as it's unloaded or taken out of the world
		/// </summary>
		private void OnDestroy()
		{
			CityGround.Remove(this);
		}
	}
}
