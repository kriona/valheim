using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Opens a city's gates and lowers its drawbridges at 6:00, and closes them at night once the last of its vikings
	/// is inside the walls (see CITIES.md's Gates) - on the client that owns the city's anchor, and only as what they
	/// should be changes, so a player opening or closing a gate between times is left to it
	/// </summary>
	internal static class CityGates
	{
		/// <summary>
		/// The gate's doors and its drawbridge
		/// </summary>
		internal static readonly string[] GatePrefabs = { "darkwood_gate", "piece_drawbridge" };

		/// <summary>
		/// Seconds between looks at the gates, and how near where the plan puts a gate's piece the built one has to be, in
		/// meters
		/// </summary>
		private const float CheckInterval = 5f;
		private const float PieceMatch = 0.5f;

		/// <summary>
		/// Whether each city's gates were last set open, by its anchor, and when the gates are next looked at
		/// </summary>
		private static readonly Dictionary<ZDOID, bool> setOpen = new Dictionary<ZDOID, bool>();
		private static float nextCheck;

		/// <summary>
		/// Forgets the gates as the world is left
		/// </summary>
		public static void Forget()
		{
			setOpen.Clear();
		}

		/// <summary>
		/// Works out whether a city's gates should be open - by day, from 6:00 until night falls, and at night while any of
		/// its vikings is still outside the walls
		/// </summary>
		/// <param name="day">Whether it's day</param>
		/// <param name="anyoneOut">Whether any of its vikings is outside the walls</param>
		/// <returns>True when they should</returns>
		internal static bool ShouldBeOpen(bool day, bool anyoneOut)
		{
			return(day || anyoneOut);
		}

		/// <summary>
		/// Opens or closes the gates of the built cities this client owns as they should be - call it from the plugin's
		/// Update
		/// </summary>
		public static void Update()
		{
			if (Time.time < nextCheck || ZNetScene.instance == null || EnvMan.instance == null)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				if (instance.Value != null && CityAnchor.IsAnchor(instance.Key.GetPrefab()) && instance.Value.IsOwner() && CityBuilder.IsBuilt(instance.Key))
				{
					Check(instance.Key);
				}
			}
		}

		/// <summary>
		/// Opens or closes a city's gates when what they should be has changed since they were last set
		/// </summary>
		/// <param name="zdo">The city's anchor's ZDO</param>
		private static void Check(ZDO zdo)
		{
			CityPlan plan = CityBuilder.PlanOf(zdo);
			Village village = Village.ForFarm(zdo.GetPosition());
			if (plan == null || village == null)
			{
				return;
			}
			Vector3 anchor = zdo.GetPosition();
			bool anyoneOut = false;
			if (EnvMan.IsNight())
			{
				List<ZDO> zdos = new List<ZDO>();
				VillageRespawn.ZdosNear(anchor, village.Radius + VillagePortals.FarmMatch, zdos);
				anyoneOut = zdos.Exists((ZDO other) => CityFolk.IsTownsfolk(other) && !plan.Walls.Line.Contains(new Vector2(other.GetPosition().x - anchor.x, other.GetPosition().z - anchor.z)));
			}
			bool open = ShouldBeOpen(!EnvMan.IsNight(), anyoneOut);
			if (setOpen.TryGetValue(zdo.m_uid, out bool was) && was == open)
			{
				return;
			}
			int moved = 0;
			foreach (CityPlan.Item item in plan.Items)
			{
				if (item.Kind != CityPlan.ItemKind.Piece || item.Building >= 0 || System.Array.IndexOf(GatePrefabs, item.Part.Prefab) < 0)
				{
					continue;
				}
				Door door = FindDoor(anchor + new Vector3(item.Position.x, 0f, item.Position.z));
				if (door == null)
				{
					// Not loaded yet - tried again next time
					return;
				}
				ZDO doorZdo = door.m_nview.GetZDO();
				int state = (open ? 1 : 0);
				if (doorZdo.GetInt(ZDOVars.s_state) != state)
				{
					if (!door.m_nview.IsOwner())
					{
						door.m_nview.ClaimOwnership();
					}
					doorZdo.Set(ZDOVars.s_state, state);
					moved++;
				}
			}
			setOpen[zdo.m_uid] = open;
			if (moved > 0)
			{
				Plugin.Log.LogInfo("City: " + (open ? "opened" : "closed") + " the gates of the city at " + anchor.ToString("F0"));
			}
		}

		/// <summary>
		/// Finds the built door standing at a spot
		/// </summary>
		/// <param name="spot">The spot, its height ignored</param>
		/// <returns>The door, or null when none is loaded there</returns>
		private static Door FindDoor(Vector3 spot)
		{
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				if (instance.Value == null || Utils.DistanceXZ(instance.Key.GetPosition(), spot) > PieceMatch)
				{
					continue;
				}
				Door door = instance.Value.GetComponent<Door>();
				if (door != null && door.m_nview != null && door.m_nview.IsValid())
				{
					return(door);
				}
			}
			return(null);
		}
	}
}
