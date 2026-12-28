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
	/// then on it's a village like any other, set up as one whose paths are laid and houses furnished.
	///
	/// A layout's anchor, from vv_spawncity's layout option, is built the same way but is never a village - it gets
	/// no vikings, its hub portals lead nowhere and its gates stay as they're built
	/// </remarks>
	internal static class CityAnchor
	{
		/// <summary>
		/// The anchor's prefab, and the prefab of a layout's anchor
		/// </summary>
		public const string PrefabName = "VikingCity";
		public static readonly int AnchorHash = PrefabName.GetStableHashCode();
		public const string LayoutPrefabName = "VikingCityLayout";
		public static readonly int LayoutHash = LayoutPrefabName.GetStableHashCode();

		/// <summary>
		/// On the anchor, the seed every random pick of the city's layout comes from, so it's laid out the same however
		/// many times it's worked out
		/// </summary>
		public static readonly int SeedKey = "kriona.VikingVillages.citySeed".GetStableHashCode();

		/// <summary>
		/// On the anchor, which designs the city is built from (see CityPicks), picked as it's saved
		/// </summary>
		public static readonly int DesignsKey = "kriona.VikingVillages.cityDesigns".GetStableHashCode();

		/// <summary>
		/// On the anchor, how far the city may reach past the usual size, in whole meters (see CitySize), unset for a
		/// city of the usual size
		/// </summary>
		public static readonly int RoomKey = "kriona.VikingVillages.cityRoom".GetStableHashCode();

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
		/// On the anchor, that its ground has been cleared and its ground markers left, so its ground is leveled from
		/// there on however many frames that takes (see CityBuilder), and that its farms have been built
		/// </summary>
		public static readonly int MarkedKey = "kriona.VikingVillages.cityMarked".GetStableHashCode();
		public static readonly int FarmsBuiltKey = "kriona.VikingVillages.cityFarmsBuilt".GetStableHashCode();

		/// <summary>
		/// On the anchor, that a player bought its map, so it's built in the background before anyone gets there (see
		/// CitySetupQueue)
		/// </summary>
		public static readonly int WantedKey = "kriona.VikingVillages.cityWanted".GetStableHashCode();

		/// <summary>
		/// On the anchor, the city's color scheme, an index into CityColors.Schemes, picked as the anchor is saved
		/// </summary>
		public static readonly int ColorKey = "kriona.VikingVillages.cityColor".GetStableHashCode();

		/// <summary>
		/// On the anchor, how many of its first vikings are NPC vikings, picked as it's built - the Jarl among them half
		/// the time, and always in Arendelle (see ArendelleFolk)
		/// </summary>
		public static readonly int NPCsKey = "kriona.VikingVillages.cityNPCs".GetStableHashCode();

		/// <summary>
		/// On the anchor, the professions other mods had added as it was saved (see AddedProfessions.Write), which the city
		/// has places for from then on, unset with none
		/// </summary>
		public static readonly int ProfessionsKey = "kriona.VikingVillages.cityProfessions".GetStableHashCode();

		private static GameObject prefab;
		private static GameObject layoutPrefab;
		private static GameObject prefabHolder;

		/// <summary>
		/// Adds the anchor's prefab and the layout's to a world's prefabs, building them the first time, with their
		/// anchors kept out of the world while the mod is turned off (see HiddenPrefabs)
		/// </summary>
		/// <param name="scene">The world's ZNetScene, as it wakes</param>
		public static void Register(ZNetScene scene)
		{
			if (!scene.m_namedPrefabs.ContainsKey(AnchorHash))
			{
				prefab = Add(scene, prefab, PrefabName, AnchorHash);
			}
			if (!scene.m_namedPrefabs.ContainsKey(LayoutHash))
			{
				layoutPrefab = Add(scene, layoutPrefab, LayoutPrefabName, LayoutHash);
			}
		}

		/// <summary>
		/// Adds an anchor's prefab to a world's prefabs, building it the first time, and keeps its anchors out of the
		/// world while the mod is turned off
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="built">The prefab, or null when it hasn't been built yet</param>
		/// <param name="name">Its name</param>
		/// <param name="hash">Its name's hash</param>
		/// <returns>The prefab</returns>
		private static GameObject Add(ZNetScene scene, GameObject built, string name, int hash)
		{
			built = (built ?? BuildPrefab(name));
			scene.m_prefabs.Add(built);
			scene.m_namedPrefabs.Add(hash, built);
			HiddenPrefabs.Hide(Plugin.PluginGuid, name);
			return(built);
		}

		/// <summary>
		/// Builds an anchor - an empty object kept with the world, with nothing to see or bump into
		/// </summary>
		/// <remarks>
		/// It sits under an inactive object, so its network view doesn't wake while it's set up, and it's kept across
		/// worlds
		/// </remarks>
		/// <param name="name">The prefab's name</param>
		/// <returns>The prefab</returns>
		private static GameObject BuildPrefab(string name)
		{
			if (prefabHolder == null)
			{
				prefabHolder = new GameObject("VikingVillages city anchor");
				prefabHolder.SetActive(false);
				Object.DontDestroyOnLoad(prefabHolder);
			}
			GameObject anchor = new GameObject(name);
			anchor.transform.SetParent(prefabHolder.transform, false);
			ZNetView view = anchor.AddComponent<ZNetView>();
			view.m_persistent = true;
			view.m_type = ZDO.ObjectType.Default;
			return(anchor);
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
		/// Checks whether a prefab is the anchor of a city's layout, built without becoming a village
		/// </summary>
		/// <param name="hash">The prefab's hash</param>
		/// <returns>True when it is</returns>
		public static bool IsLayout(int hash)
		{
			return(hash == LayoutHash);
		}

		/// <summary>
		/// Saves an anchor for a city at a spot, without showing it, the way a zone's objects are saved as it's
		/// generated out of sight, with a color scheme picked for its kind (see CityColors.PickNew) and the professions
		/// other mods add
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="spot">Where the city's plaza stands, on the ground</param>
		/// <param name="seed">The seed its layout comes from</param>
		/// <param name="size">How far the city may reach, which its spot was picked for</param>
		/// <param name="layout">True for a layout's anchor, built without becoming a village</param>
		/// <returns>The anchor's ZDO, or null when its prefab is missing</returns>
		public static ZDO Save(CityKind city, Vector3 spot, int seed, CitySize size, bool layout = false)
		{
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(layout ? LayoutHash : AnchorHash) : null);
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
				zdo.Set(DesignsKey, CityBuilder.Fitting(city, seed, CityDesigns.Pick(city, seed), spot, size));
				size.Note(zdo);
				zdo.Set(ColorKey, CityColors.PickNew(city, zdo));
				city.Note(zdo);
				if (AddedProfessions.All.Professions.Count > 0)
				{
					zdo.Set(ProfessionsKey, AddedProfessions.All.Write());
				}
			}
			Object.Destroy(instance);
			return(zdo);
		}
	}
}
