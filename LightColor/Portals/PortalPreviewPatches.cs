using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace LightColor
{
	/// <summary>
	/// Hooks into PortalPreview, when it is installed, so the colors around a portal count as a change to its
	/// surroundings
	/// </summary>
	/// <remarks>
	/// PortalPreview captures a portal's surroundings again when it notices they changed, going by a fingerprint of
	/// the prefabs, positions and rotations of the objects around it - a color stored on an object leaves that the
	/// same, so its views would keep showing the colors they were captured with. Its classes are internal and it may
	/// not be installed, so its method is found by name and patched by hand rather than through attributes
	/// </remarks>
	internal static class PortalPreviewPatches
	{
		public const string PortalPreviewGuid = "ru.ivest.portalpreview";

		/// <summary>
		/// Patches PortalPreview's fingerprint of a portal's surroundings, logging a warning when its method can't be
		/// found or patched, so a PortalPreview update that changes it leaves the rest of the plugin working
		/// </summary>
		/// <param name="harmony">The plugin's Harmony instance for PortalPreview</param>
		public static void Apply(Harmony harmony)
		{
			if (!Chainloader.PluginInfos.ContainsKey(PortalPreviewGuid))
			{
				return;
			}
			bool patched;
			try
			{
				patched = PortalSceneMeasurePatch.Apply(harmony);
			}
			catch (System.Exception exception)
			{
				Debug.LogWarning("[" + Plugin.PluginName + "] " + exception.Message);
				patched = false;
			}
			if (!patched)
			{
				Debug.LogWarning("[" + Plugin.PluginName + "] Couldn't hook into PortalPreview, so its portal views won't update when colors change");
			}
		}
	}

	/// <summary>
	/// Mixes the colors stored on the objects around a portal into PortalPreview's fingerprint of its surroundings,
	/// which it keeps with each capture and measures again as the player leaves through the portal
	/// </summary>
	internal static class PortalSceneMeasurePatch
	{
		private static readonly List<ZDO> found = new List<ZDO>();

		/// <summary>
		/// Patches PortalSceneChanges.Measure
		/// </summary>
		/// <param name="harmony">The plugin's Harmony instance for PortalPreview</param>
		/// <returns>Whether the method was found and patched</returns>
		public static bool Apply(Harmony harmony)
		{
			MethodInfo method = AccessTools.Method("PortalPreview.PortalSceneChanges:Measure", new System.Type[] { typeof(Vector3), typeof(float) });
			if (method == null || method.ReturnType != typeof(ulong?))
			{
				return(false);
			}
			harmony.Patch(method, postfix: new HarmonyMethod(typeof(PortalSceneMeasurePatch), nameof(Postfix)));
			return(true);
		}

		/// <summary>
		/// Mixes in the colors of the saved objects within the radius, found the way PortalPreview finds the objects
		/// it measures, leaving the fingerprint as it is when none of them has a color
		/// </summary>
		/// <param name="center">The portal's position</param>
		/// <param name="radius">How far around the portal is measured</param>
		/// <param name="__result">The fingerprint, or null when it couldn't be measured</param>
		private static void Postfix(Vector3 center, float radius, ref ulong? __result)
		{
			if (!__result.HasValue || ZDOMan.instance == null)
			{
				return;
			}
			found.Clear();
			int sectors = Mathf.Max(1, Mathf.CeilToInt(radius / ZoneSystem.c_ZoneSize));
			ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(center), new SimulationDistance(sectors, 0, false), found);
			float range = radius * radius;
			ColorFingerprint colors = new ColorFingerprint();
			foreach (ZDO zdo in found)
			{
				if (zdo == null || !zdo.Persistent || (zdo.GetPosition() - center).sqrMagnitude > range)
				{
					continue;
				}
				string text = zdo.GetString(LightTint.ColorHash);
				if (text.Length > 0)
				{
					colors.Add(zdo.m_uid.UserID, zdo.m_uid.ID, text);
				}
			}
			found.Clear();
			__result = colors.MixInto(__result.Value);
		}
	}
}
