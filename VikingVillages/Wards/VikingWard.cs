using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A Viking ward - the game's ward to look at, always lit, that keeps no one out of anything: players, Vikings and
	/// Dvergr do what they would without it. It flashes with the ward's flash and sound when an enemy damages anything
	/// within its radius that a ward would flash for (see OnObjectDamaged), and the world around it runs while a player
	/// reaches it (see WardSimulation)
	/// </summary>
	/// <remarks>
	/// Its prefab is the game's ward with the ward's own PrivateArea taken off and this in its place, so none of the
	/// game's checks for wards, or the mod's, ever find it. It drops nothing when it's taken down or destroyed. The
	/// harbors' wards are a second prefab, the same but for the dark marble of the game's Dvergr wards
	/// </remarks>
	internal class VikingWard : MonoBehaviour, Hoverable
	{
		/// <summary>
		/// The prefab, the one that looks like a Dvergr ward, their display name, the game's ward they're built from, and
		/// the game's Dvergr ward the second takes its look from
		/// </summary>
		public const string PrefabName = "VikingWard";
		public const string DvergrPrefabName = "VikingWardDvergr";
		public const string DisplayName = "Viking Ward";
		private const string SourcePrefab = "guard_stone";
		internal const string DvergrSourcePrefab = "dverger_guardstone";

		/// <summary>
		/// The RPC that plays its flash on every client
		/// </summary>
		private const string FlashRpc = "VikingWardFlash";

		/// <summary>
		/// The least time between two of its flashes, in seconds - as often as the game's ward flashes
		/// </summary>
		private const float FlashInterval = 1f;

		/// <summary>
		/// How long its area's circle shows after the player last looked at it, in seconds - as long as the game's ward's
		/// </summary>
		private const float MarkerSeconds = 0.5f;

		/// <summary>
		/// What it takes from the game's ward - its radius, the glow shown while it's on, the circle shown around its
		/// area, the flash, the model lit while it's on, and how far above it its hover text sits
		/// </summary>
		public float m_radius = 32f;
		public GameObject m_enabledEffect;
		public CircleProjector m_areaMarker;
		public EffectList m_flashEffect = new EffectList();
		public MeshRenderer m_model;
		public float m_hoverOffset;

		/// <summary>
		/// Every Viking ward loaded here
		/// </summary>
		private static readonly List<VikingWard> all = new List<VikingWard>();

		/// <summary>
		/// The prefabs built so far, by name, and the inactive object they're kept under
		/// </summary>
		private static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
		private static GameObject prefabHolder;

		private ZNetView view;

		/// <summary>
		/// When it next may flash, by Time.time
		/// </summary>
		private float nextFlash;

		/// <summary>
		/// Checks whether a prefab is a Viking ward's, in either look
		/// </summary>
		/// <param name="prefabName">The prefab's name</param>
		/// <returns>True when it is</returns>
		public static bool IsWard(string prefabName)
		{
			return(prefabName == PrefabName || prefabName == DvergrPrefabName);
		}

		/// <summary>
		/// Gets the Viking ward a blueprint's ward is built as - one that looks like a Dvergr ward in a harbor's blueprint,
		/// or in any for the game's Dvergr ward, and the usual one for any other ward
		/// </summary>
		/// <param name="prefabName">The blueprint's piece's prefab name</param>
		/// <param name="city">The folder of the kind of city the blueprint is for, like Mistlands, or null for none</param>
		/// <returns>The Viking ward's prefab name, or the piece's own when it isn't a ward</returns>
		internal static string PrefabFor(string prefabName, string city)
		{
			if (prefabName == DvergrSourcePrefab || prefabName == DvergrPrefabName)
			{
				return(DvergrPrefabName);
			}
			if (prefabName != SourcePrefab && prefabName != PrefabName)
			{
				return(prefabName);
			}
			return(string.Equals(city, CityKind.Harbor.Folder, System.StringComparison.OrdinalIgnoreCase) ? DvergrPrefabName : PrefabName);
		}

		/// <summary>
		/// Adds the wards' prefabs to a world's prefabs, building them the first time, with their wards kept out of the
		/// world while the mod is turned off (see HiddenPrefabs)
		/// </summary>
		/// <param name="scene">The world's ZNetScene, as it wakes</param>
		public static void Register(ZNetScene scene)
		{
			Register(scene, PrefabName);
			Register(scene, DvergrPrefabName);
		}

		/// <summary>
		/// Adds one of the wards' prefabs to a world's prefabs
		/// </summary>
		/// <param name="scene">The world's ZNetScene, as it wakes</param>
		/// <param name="prefabName">PrefabName or DvergrPrefabName</param>
		private static void Register(ZNetScene scene, string prefabName)
		{
			int hash = prefabName.GetStableHashCode();
			if (scene.m_namedPrefabs.ContainsKey(hash))
			{
				return;
			}
			GameObject built = BuildPrefab(scene, prefabName);
			if (built == null)
			{
				Plugin.Log.LogWarning("Couldn't build " + prefabName + " - the " + SourcePrefab + " prefab is missing");
				return;
			}
			scene.m_prefabs.Add(built);
			scene.m_namedPrefabs.Add(hash, built);
			HiddenPrefabs.Hide(Plugin.PluginGuid, prefabName);
		}

		/// <summary>
		/// Gives a ward the look of the game's Dvergr ward, whose model is the same as the game's ward's but for its
		/// materials. It keeps its own look when the Dvergr ward is missing
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="ward">The ward</param>
		private static void LookDvergr(ZNetScene scene, VikingWard ward)
		{
			GameObject source = scene.GetPrefab(DvergrSourcePrefab);
			PrivateArea area = ((source != null) ? source.GetComponent<PrivateArea>() : null);
			if (area == null || area.m_model == null || ward.m_model == null)
			{
				Plugin.Log.LogWarning("Couldn't make " + DvergrPrefabName + " look like a Dvergr ward - the " + DvergrSourcePrefab + " prefab is missing");
				return;
			}
			ward.m_model.sharedMaterials = area.m_model.sharedMaterials;
		}

		/// <summary>
		/// Builds a ward from the game's, taking off its PrivateArea and putting this in its place, with what it shows
		/// taken from it, and leaving out what it costs so it drops nothing
		/// </summary>
		/// <remarks>
		/// The copy sits under an inactive object, so none of its parts wake while it's changed, and it's kept across
		/// worlds
		/// </remarks>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="prefabName">PrefabName or DvergrPrefabName</param>
		/// <returns>The prefab, or null when the game's ward is missing</returns>
		private static GameObject BuildPrefab(ZNetScene scene, string prefabName)
		{
			if (prefabs.TryGetValue(prefabName, out GameObject prefab) && prefab != null)
			{
				return(prefab);
			}
			GameObject source = scene.GetPrefab(SourcePrefab);
			if (source == null || source.GetComponent<PrivateArea>() == null)
			{
				return(null);
			}
			if (prefabHolder == null)
			{
				prefabHolder = new GameObject("VikingVillages Viking ward");
				prefabHolder.SetActive(false);
				Object.DontDestroyOnLoad(prefabHolder);
			}
			GameObject built = Object.Instantiate(source, prefabHolder.transform, false);
			built.name = prefabName;
			PrivateArea area = built.GetComponent<PrivateArea>();
			VikingWard ward = built.AddComponent<VikingWard>();
			ward.m_radius = area.m_radius;
			ward.m_enabledEffect = area.m_enabledEffect;
			ward.m_areaMarker = area.m_areaMarker;
			ward.m_flashEffect = area.m_flashEffect;
			ward.m_model = area.m_model;
			ward.m_hoverOffset = area.m_hoverOffset;
			if (area.m_inRangeEffect != null)
			{
				area.m_inRangeEffect.SetActive(false);
			}
			Object.DestroyImmediate(area);
			Piece piece = built.GetComponent<Piece>();
			if (piece != null)
			{
				piece.m_name = DisplayName;
				piece.m_resources = new Piece.Requirement[0];
			}
			if (prefabName == DvergrPrefabName)
			{
				LookDvergr(scene, ward);
			}
			prefabs[prefabName] = built;
			return(built);
		}

		/// <summary>
		/// Sets the ward up as it loads - lit, its circle hidden, and listening for its flash
		/// </summary>
		private void Awake()
		{
			view = GetComponent<ZNetView>();
			if (view == null || !view.IsValid())
			{
				return;
			}
			if (m_areaMarker != null)
			{
				m_areaMarker.m_radius = m_radius;
				m_areaMarker.gameObject.SetActive(false);
			}
			if (m_enabledEffect != null)
			{
				m_enabledEffect.SetActive(true);
			}
			if (m_model != null)
			{
				foreach (Material material in m_model.materials)
				{
					material.EnableKeyword("_EMISSION");
				}
			}
			view.Register(FlashRpc, RPC_Flash);
			all.Add(this);
			WardSimulation.Noted(transform.position);
		}

		/// <summary>
		/// Forgets the ward as it unloads
		/// </summary>
		private void OnDestroy()
		{
			all.Remove(this);
		}

		/// <summary>
		/// Gets where every Viking ward loaded here stands
		/// </summary>
		/// <returns>Their positions</returns>
		public static List<Vector3> LoadedPositions()
		{
			List<Vector3> positions = new List<Vector3>();
			foreach (VikingWard ward in all)
			{
				if (ward != null)
				{
					positions.Add(ward.transform.position);
				}
			}
			return(positions);
		}

		/// <summary>
		/// Flashes every Viking ward loaded here whose radius reaches where something was damaged, when an enemy damaged
		/// it (see IsEnemy) - the game's call for a ward to flash, on the client that owns what was damaged
		/// </summary>
		/// <param name="point">Where it was damaged</param>
		/// <param name="attacker">Who damaged it</param>
		public static void OnObjectDamaged(Vector3 point, Character attacker)
		{
			if (!IsEnemy(attacker))
			{
				return;
			}
			foreach (VikingWard ward in all)
			{
				if (ward != null && ward.Covers(point))
				{
					ward.Flash();
				}
			}
		}

		/// <summary>
		/// Checks whether whoever damaged something is an enemy of the players - by the game's own rule, against the local
		/// player, or while there's none, anything that isn't a player, tamed or on the players' or Dvergr's side, as the
		/// Vikings are
		/// </summary>
		/// <param name="attacker">Who damaged it</param>
		/// <returns>True when it's an enemy</returns>
		private static bool IsEnemy(Character attacker)
		{
			if (attacker == null || attacker.IsPlayer())
			{
				return(false);
			}
			if (Player.m_localPlayer != null)
			{
				return(BaseAI.IsEnemy(attacker, Player.m_localPlayer));
			}
			Character.Faction faction = attacker.GetFaction();
			return(!attacker.IsTamed() && faction != Character.Faction.Players && faction != Character.Faction.Dverger);
		}

		/// <summary>
		/// Checks whether the ward's radius reaches a point, seen from above, the way the game's ward's does
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it does</returns>
		public bool Covers(Vector3 point)
		{
			return(Utils.DistanceXZ(transform.position, point) < m_radius);
		}

		/// <summary>
		/// Has every client play the ward's flash, at most once every FlashInterval seconds
		/// </summary>
		private void Flash()
		{
			if (view == null || !view.IsValid() || Time.time < nextFlash)
			{
				return;
			}
			nextFlash = Time.time + FlashInterval;
			view.InvokeRPC(ZNetView.Everybody, FlashRpc);
		}

		/// <summary>
		/// Plays the ward's flash and its sound here
		/// </summary>
		/// <param name="sender">Who sent it</param>
		private void RPC_Flash(long sender)
		{
			m_flashEffect.Create(transform.position, Quaternion.identity);
		}

		/// <summary>
		/// Gets what the ward's hover text says - its name, and in debug mode what it runs (see WardDebug) and the key
		/// that copies it (see DebugCopy) - showing its area's circle while it's looked at
		/// </summary>
		/// <returns>The text</returns>
		public string GetHoverText()
		{
			ShowAreaMarker();
			if (!Player.m_debugMode)
			{
				return(DisplayName);
			}
			return(DisplayName + "\n" + DebugText.Gray(WardDebug.Describe(transform.position)) + DebugCopy.HoverLine());
		}

		/// <summary>
		/// Gets the ward's name
		/// </summary>
		/// <returns>The name</returns>
		public string GetHoverName()
		{
			return(DisplayName);
		}

		/// <summary>
		/// Gets how far above the ward its hover text sits, the same as the game's ward's
		/// </summary>
		/// <returns>The offset</returns>
		public float GetHoverOffset()
		{
			return(m_hoverOffset);
		}

		/// <summary>
		/// Shows the circle around the ward's area for MarkerSeconds
		/// </summary>
		private void ShowAreaMarker()
		{
			if (m_areaMarker == null)
			{
				return;
			}
			m_areaMarker.gameObject.SetActive(true);
			CancelInvoke(nameof(HideAreaMarker));
			Invoke(nameof(HideAreaMarker), MarkerSeconds);
		}

		/// <summary>
		/// Hides the circle around the ward's area
		/// </summary>
		private void HideAreaMarker()
		{
			if (m_areaMarker != null)
			{
				m_areaMarker.gameObject.SetActive(false);
			}
		}
	}
}
