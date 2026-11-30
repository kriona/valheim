using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Kriona.Shared
{
	/// <summary>
	/// Keeps the objects of the prefabs a mod adds out of the world while the mod is off, without losing them - their
	/// ZDOs stay in the save, and they appear again where they were once the mod is turned back on
	/// </summary>
	/// <remarks>
	/// A prefab can't just be left out of ZNetScene, since a server destroys every ZDO whose prefab it can't find. So
	/// the prefab stays registered, and while the mod is off its ZDOs are taken out of the lists ZNetScene.Update
	/// creates and keeps objects from, with any object already made destroyed without its ZDO - RemoveObjects would
	/// destroy the ZDO of one that isn't persistent. They also don't count as valid prefabs while hidden, or
	/// ZNetScene.IsAreaReady would wait forever for them to be made. The patches are applied by hand the first time a
	/// prefab is hidden, so a mod that hides nothing never patches ZNetScene
	/// </remarks>
	internal static class HiddenPrefabs
	{
		/// <summary>
		/// The hashes of the prefabs kept out of the world while the mod is off
		/// </summary>
		private static readonly HashSet<int> prefabs = new HashSet<int>();

		private static Harmony harmony;

		/// <summary>
		/// Keeps a prefab's objects out of the world while the mod is off
		/// </summary>
		/// <param name="guid">The plugin's GUID, naming the patches</param>
		/// <param name="prefabName">The prefab's name</param>
		public static void Hide(string guid, string prefabName)
		{
			prefabs.Add(prefabName.GetStableHashCode());
			if (harmony != null)
			{
				return;
			}
			harmony = new Harmony(guid + ".hidden");
			harmony.Patch(AccessTools.Method(typeof(ZNetScene), nameof(ZNetScene.CreateObjects)), new HarmonyMethod(typeof(HiddenPrefabs), nameof(CreateObjectsPrefix)));
			harmony.Patch(AccessTools.Method(typeof(ZNetScene), nameof(ZNetScene.IsPrefabZDOValid)), null, new HarmonyMethod(typeof(HiddenPrefabs), nameof(IsPrefabZDOValidPostfix)));
		}

		/// <summary>
		/// Removes the patches, when the plugin unloads
		/// </summary>
		public static void Stop()
		{
			harmony?.UnpatchSelf();
		}

		/// <summary>
		/// Whether a ZDO is kept out of the world right now
		/// </summary>
		/// <param name="zdo">The ZDO</param>
		/// <returns>True while the mod is off for a ZDO of one of its prefabs</returns>
		private static bool IsHidden(ZDO zdo)
		{
			return(!ModSwitch.IsOn && prefabs.Contains(zdo.GetPrefab()));
		}

		/// <summary>
		/// Takes the hidden ZDOs out of the lists ZNetScene creates and keeps objects from, destroying the objects of
		/// any that are in the world without destroying their ZDOs
		/// </summary>
		/// <param name="__instance">The scene</param>
		/// <param name="currentNearObjects">The ZDOs near the player</param>
		/// <param name="currentDistantObjects">The distant ZDOs loaded further out</param>
		private static void CreateObjectsPrefix(ZNetScene __instance, List<ZDO> currentNearObjects, List<ZDO> currentDistantObjects)
		{
			if (ModSwitch.IsOn || prefabs.Count == 0)
			{
				return;
			}
			RemoveHidden(__instance, currentNearObjects);
			RemoveHidden(__instance, currentDistantObjects);
		}

		/// <summary>
		/// Takes the hidden ZDOs out of a list, destroying each one's object when it has one, the way
		/// ZNetScene.RemoveObjects does but keeping the ZDO
		/// </summary>
		/// <param name="scene">The scene</param>
		/// <param name="zdos">The list</param>
		private static void RemoveHidden(ZNetScene scene, List<ZDO> zdos)
		{
			for (int i = zdos.Count - 1; i >= 0; i--)
			{
				ZDO zdo = zdos[i];
				if (!IsHidden(zdo))
				{
					continue;
				}
				zdos.RemoveAt(i);
				if (scene.m_instances.TryGetValue(zdo, out ZNetView view))
				{
					scene.m_instances.Remove(zdo);
					if (view != null)
					{
						view.ResetZDO();
						Object.Destroy(view.gameObject);
					}
				}
			}
		}

		/// <summary>
		/// Treats a hidden ZDO as having no prefab, so ZNetScene.IsAreaReady doesn't wait for it to be made
		/// </summary>
		/// <param name="zdo">The ZDO being checked</param>
		/// <param name="__result">Whether its prefab is valid</param>
		private static void IsPrefabZDOValidPostfix(ZDO zdo, ref bool __result)
		{
			if (__result && IsHidden(zdo))
			{
				__result = false;
			}
		}
	}
}
