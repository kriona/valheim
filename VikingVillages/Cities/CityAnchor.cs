using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's anchor - an object with nothing to see, kept with the world where the city's plaza stands, which holds
	/// what's known about the city the way a farm's generator holds its village (see Village), and stands for the city
	/// everywhere a village's generator or anchor does
	/// </summary>
	/// <remarks>
	/// The server saves an anchor at each spot it picks for a city (see CitySites) without the city built yet. The client
	/// that owns it builds the city the first time all of its ground has loaded around them (see CityBuilder), and from
	/// then on it's a village like any other, set up as one whose paths are laid and houses furnished
	/// </remarks>
	internal static class CityAnchor
	{
		/// <summary>
		/// The anchor's prefab
		/// </summary>
		public const string PrefabName = "VikingCity";
		public static readonly int AnchorHash = PrefabName.GetStableHashCode();

		/// <summary>
		/// On the anchor, the seed every random pick of the city's layout comes from, so it's laid out the same however
		/// many times it's worked out
		/// </summary>
		public static readonly int SeedKey = "kriona.VikingVillages.citySeed".GetStableHashCode();

		/// <summary>
		/// On the anchor, how far building the city has got (see CityBuilder.Stage), and how many of the current stage's
		/// pieces are built, so a build cut short carries on where it stopped
		/// </summary>
		public static readonly int StageKey = "kriona.VikingVillages.cityStage".GetStableHashCode();
		public static readonly int BuiltCountKey = "kriona.VikingVillages.cityBuiltCount".GetStableHashCode();

		/// <summary>
		/// On the anchor, the height the city's ground is leveled to, once it's worked out
		/// </summary>
		public static readonly int LevelKey = "kriona.VikingVillages.cityLevel".GetStableHashCode();

		/// <summary>
		/// On the anchor, the city's color scheme, an index into CityColors.Schemes, picked as the anchor is saved
		/// </summary>
		public static readonly int ColorKey = "kriona.VikingVillages.cityColor".GetStableHashCode();

		/// <summary>
		/// On the anchor, how many of its first vikings are NPC vikings, picked as it's built - the Jarl among them half
		/// the time
		/// </summary>
		public static readonly int NPCsKey = "kriona.VikingVillages.cityNPCs".GetStableHashCode();

		private static GameObject prefab;
		private static GameObject prefabHolder;

		/// <summary>
		/// Adds the anchor's prefab to a world's prefabs, building it the first time, with its anchors kept out of the
		/// world while the mod is turned off (see HiddenPrefabs)
		/// </summary>
		/// <param name="scene">The world's ZNetScene, as it wakes</param>
		public static void Register(ZNetScene scene)
		{
			if (scene.m_namedPrefabs.ContainsKey(AnchorHash))
			{
				return;
			}
			GameObject built = BuildPrefab();
			scene.m_prefabs.Add(built);
			scene.m_namedPrefabs.Add(AnchorHash, built);
			HiddenPrefabs.Hide(Plugin.PluginGuid, PrefabName);
		}

		/// <summary>
		/// Builds the anchor - an empty object kept with the world, with nothing to see or bump into
		/// </summary>
		/// <remarks>
		/// It sits under an inactive object, so its network view doesn't wake while it's set up, and it's kept across
		/// worlds
		/// </remarks>
		/// <returns>The prefab</returns>
		private static GameObject BuildPrefab()
		{
			if (prefab != null)
			{
				return(prefab);
			}
			if (prefabHolder == null)
			{
				prefabHolder = new GameObject("VikingVillages city anchor");
				prefabHolder.SetActive(false);
				Object.DontDestroyOnLoad(prefabHolder);
			}
			GameObject anchor = new GameObject(PrefabName);
			anchor.transform.SetParent(prefabHolder.transform, false);
			ZNetView view = anchor.AddComponent<ZNetView>();
			view.m_persistent = true;
			view.m_type = ZDO.ObjectType.Default;
			prefab = anchor;
			return(prefab);
		}

		/// <summary>
		/// Checks whether a prefab is a city's anchor
		/// </summary>
		/// <param name="hash">The prefab's hash</param>
		/// <returns>True when it is</returns>
		public static bool IsAnchor(int hash)
		{
			return(hash == AnchorHash);
		}

		/// <summary>
		/// Saves an anchor for a city at a spot, without showing it, the way a zone's objects are saved as it's
		/// generated out of sight, with a color scheme no other city this game knows of has
		/// </summary>
		/// <param name="spot">Where the city's plaza stands, on the ground</param>
		/// <param name="seed">The seed its layout comes from</param>
		/// <returns>The anchor's ZDO, or null when its prefab is missing</returns>
		public static ZDO Save(Vector3 spot, int seed)
		{
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(AnchorHash) : null);
			if (found == null)
			{
				return(null);
			}
			GameObject instance;
			ZNetView.StartGhostInit();
			try
			{
				instance = Object.Instantiate(found, spot, Quaternion.identity);
			}
			finally
			{
				ZNetView.FinishGhostInit();
			}
			ZNetView view = instance.GetComponent<ZNetView>();
			ZDO zdo = ((view != null) ? view.GetZDO() : null);
			if (zdo != null)
			{
				zdo.Set(SeedKey, seed);
				zdo.Set(ColorKey, CityColors.PickNew());
			}
			Object.Destroy(instance);
			return(zdo);
		}
	}
}
