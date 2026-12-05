using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a raid from coming for a player in or near a city on the day it celebrates (see CityCelebration.Holiday),
	/// leaving their spot out of those the game picks a raid's spot from
	/// </summary>
	[HarmonyPatch(typeof(RandEventSystem), nameof(RandEventSystem.GetValidEventPoints))]
	public static class CityHolidayRaidPatch
	{
		/// <summary>
		/// Drops the spots within a raid's reach of a celebrating city's walls
		/// </summary>
		/// <param name="ev">The raid</param>
		/// <param name="__result">The spots a raid can come for</param>
		private static void Postfix(RandomEvent ev, List<Vector3> __result)
		{
			if (__result == null || __result.Count == 0 || ZDOMan.instance == null)
			{
				return;
			}
			List<ZDO> anchors = new List<ZDO>();
			int index = 0;
			while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(CityAnchor.PrefabName, anchors, ref index))
			{
			}
			foreach (ZDO anchor in anchors)
			{
				if (!CityCelebration.HolidayAt(anchor))
				{
					continue;
				}
				CityPlan plan = CityBuilder.PlanOf(anchor);
				if (plan == null)
				{
					continue;
				}
				Vector3 at = anchor.GetPosition();
				CityLayout.Box reach = plan.Walls.Line.Grow(ev.m_eventRange);
				int before = __result.Count;
				__result.RemoveAll((Vector3 point) => reach.Contains(new Vector2(point.x - at.x, point.z - at.z)));
				if (__result.Count < before)
				{
					Plugin.Log.LogInfo("City: no " + ev.m_name + " raid near a city celebrating today");
				}
			}
		}
	}
}
