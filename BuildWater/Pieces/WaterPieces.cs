using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.Rendering;

namespace BuildWater
{
	/// <summary>
	/// The water pieces - prefabs of their own in ZNetScene, so blueprints can copy them, built from the game's hot
	/// tub's water: its water volume and the material of its surface. They're on the hammer while the mod is on, but
	/// disabled, so the game lists them only for a player with build costs turned off, as an admin can with nocost (see
	/// HideWithoutNoCost)
	/// </summary>
	internal static class WaterPieces
	{
		/// <summary>
		/// A water piece - its shape, prefab name, the name the build menu shows, and its prefab once built
		/// </summary>
		internal class Kind
		{
			public WaterShape Shape;
			public string PrefabName;
			public string DisplayName;
			public GameObject Prefab;
		}

		/// <summary>
		/// The pieces, in the order the hammer lists them. Their prefab names never change, since the world's ZDOs and
		/// players' blueprints hold them
		/// </summary>
		private static readonly Kind[] kinds = new Kind[]
		{
			new Kind { Shape = WaterShape.Square1, PrefabName = "BuildWater1x1", DisplayName = "Water 1x1" },
			new Kind { Shape = WaterShape.Square2, PrefabName = "BuildWater2x2", DisplayName = "Water 2x2" },
			new Kind { Shape = WaterShape.Convex, PrefabName = "BuildWater2x2Convex", DisplayName = "Water 2x2 (Convex)" },
			new Kind { Shape = WaterShape.Concave, PrefabName = "BuildWater2x2Concave", DisplayName = "Water 2x2 (Concave)" }
		};

		/// <summary>
		/// What every piece's prefab name starts with, which also finds copies other mods make of them, like a
		/// blueprint mod's plans
		/// </summary>
		private const string NamePrefix = "BuildWater";

		/// <summary>
		/// The description the build menu shows
		/// </summary>
		private const string Description = "Water held in by walls, floors or the ground on every side and underneath. It drains away where it's left open, once you put away your hammer";

		/// <summary>
		/// The game's prefabs the pieces take from - the hot tub, the splash the hot tub makes, the piece whose icon sets
		/// the icons' size, and the tool that builds them
		/// </summary>
		private const string HotTubPrefab = "piece_bathtub";
		private const string SplashPrefab = "vfx_watersplash_bathtub";
		private const string IconSizePrefab = "wood_floor";

		/// <summary>
		/// The hot tub's material, used by its splashes, that the pieces' sides are made from
		/// </summary>
		private const string SideMaterialName = "pixel_lit";
		private const string HammerPrefab = "Hammer";

		/// <summary>
		/// How many straight stretches the curve is cut into for the colliders of the concave piece, which takes a water
		/// volume for each
		/// </summary>
		private const int ConcaveColliderSegments = 6;

		/// <summary>
		/// Where the prefabs sit, inactive and kept across worlds, and the hammer's list of pieces
		/// </summary>
		private static GameObject prefabHolder;
		private static PieceTable hammer;

		/// <summary>
		/// The hammer's list of pieces, or null before a world has loaded or when the hammer is missing
		/// </summary>
		internal static PieceTable Hammer => hammer;

		/// <summary>
		/// What's taken from the hot tub's water to build a piece
		/// </summary>
		private class HotTubWater
		{
			public Material Material;
			public Material SideMaterial;
			public int VolumeLayer;
			public int SurfaceLayer;
			public float ForceDepth;
			public bool UseGlobalWind;
			public Sprite Icon;
		}

		/// <summary>
		/// Adds the pieces' prefabs to a world's prefabs, building them the first time, with their water kept out of the
		/// world while the mod is turned off (see HiddenPrefabs), and puts them on the hammer while the mod is on
		/// </summary>
		/// <param name="scene">The world's ZNetScene, as it wakes</param>
		public static void Register(ZNetScene scene)
		{
			HotTubWater water = null;
			foreach (Kind kind in kinds)
			{
				if (kind.Prefab == null)
				{
					water = (water ?? FindHotTubWater(scene));
					if (water == null)
					{
						Plugin.Log.LogWarning("Couldn't make the water pieces - the " + HotTubPrefab + " prefab or its water is missing");
						return;
					}
					kind.Prefab = Build(scene, kind, water);
				}
				int hash = kind.PrefabName.GetStableHashCode();
				if (!scene.m_namedPrefabs.ContainsKey(hash))
				{
					scene.m_prefabs.Add(kind.Prefab);
					scene.m_namedPrefabs.Add(hash, kind.Prefab);
				}
				HiddenPrefabs.Hide(Plugin.PluginGuid, kind.PrefabName);
			}
			hammer = FindHammer(scene);
			if (ModSwitch.IsOn)
			{
				AddToHammer();
			}
		}

		/// <summary>
		/// Finds what the pieces take from the hot tub's water
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <returns>It, or null when the hot tub or its water is missing</returns>
		private static HotTubWater FindHotTubWater(ZNetScene scene)
		{
			GameObject tub = scene.GetPrefab(HotTubPrefab);
			WaterVolume volume = ((tub != null) ? tub.GetComponentInChildren<WaterVolume>(true) : null);
			if (volume == null || volume.m_waterSurface == null || volume.m_waterSurface.sharedMaterial == null)
			{
				return(null);
			}
			Piece piece = tub.GetComponent<Piece>();
			return(new HotTubWater
			{
				Material = volume.m_waterSurface.sharedMaterial,
				SideMaterial = SideMaterial(tub, volume.m_waterSurface.sharedMaterial),
				VolumeLayer = volume.gameObject.layer,
				SurfaceLayer = volume.m_waterSurface.gameObject.layer,
				ForceDepth = volume.m_forceDepth,
				UseGlobalWind = volume.m_useGlobalWind,
				Icon = ((piece != null) ? piece.m_icon : null)
			});
		}

		/// <summary>
		/// Makes the material a piece's sides show - a copy of the lit, see-through material of the hot tub's splashes,
		/// colored by the sides' mesh (see WaterMeshes.Sides), since the water's own material is made to lie flat and
		/// shows only streaks standing up
		/// </summary>
		/// <param name="tub">The hot tub's prefab</param>
		/// <param name="fallback">The material used when the splashes' is missing</param>
		/// <returns>The material</returns>
		private static Material SideMaterial(GameObject tub, Material fallback)
		{
			foreach (Renderer renderer in tub.GetComponentsInChildren<Renderer>(true))
			{
				Material splash = renderer.sharedMaterial;
				if (splash != null && splash.name == SideMaterialName)
				{
					Material material = new Material(splash);
					material.name = "BuildWater sides";
					material.SetColor("_TintColor", Color.white);
					material.SetColor("_Color", Color.white);
					return(material);
				}
			}
			Plugin.Log.LogWarning("Couldn't find the " + SideMaterialName + " material on the " + HotTubPrefab + " prefab - water's sides show the water's own");
			return(fallback);
		}

		/// <summary>
		/// Builds a piece's prefab - its surface, a place for the sides it shows where no water is beside it (see
		/// WaterBlock), its water volumes with a trigger collider of its shape each, its sides and bottom shown only on its
		/// placement ghost, and snap points at its corners, top and bottom, so it snaps to floors and to other water
		/// </summary>
		/// <remarks>
		/// The prefab sits under an inactive object, so none of its parts wake while it's built
		/// </remarks>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="kind">The piece</param>
		/// <param name="water">What's taken from the hot tub's water</param>
		/// <returns>The prefab</returns>
		private static GameObject Build(ZNetScene scene, Kind kind, HotTubWater water)
		{
			if (prefabHolder == null)
			{
				prefabHolder = new GameObject("BuildWater pieces");
				prefabHolder.SetActive(false);
				Object.DontDestroyOnLoad(prefabHolder);
			}
			GameObject root = new GameObject(kind.PrefabName);
			root.transform.SetParent(prefabHolder.transform, false);
			root.layer = LayerMask.NameToLayer("piece_nonsolid");
			ZNetView view = root.AddComponent<ZNetView>();
			view.m_persistent = true;

			GameObject surfaceObject = new GameObject("surface");
			surfaceObject.layer = water.SurfaceLayer;
			surfaceObject.transform.SetParent(root.transform, false);
			surfaceObject.transform.localPosition = new Vector3(0f, WaterShapes.Height, 0f);
			surfaceObject.AddComponent<MeshFilter>().sharedMesh = WaterMeshes.Surface(kind.Shape);
			MeshRenderer surface = surfaceObject.AddComponent<MeshRenderer>();
			surface.sharedMaterial = water.Material;
			surface.shadowCastingMode = ShadowCastingMode.Off;

			GameObject sidesObject = new GameObject("sides");
			sidesObject.layer = water.SurfaceLayer;
			sidesObject.transform.SetParent(root.transform, false);
			MeshFilter sides = sidesObject.AddComponent<MeshFilter>();
			MeshRenderer sidesRenderer = sidesObject.AddComponent<MeshRenderer>();
			sidesRenderer.sharedMaterial = water.SideMaterial;
			sidesRenderer.shadowCastingMode = ShadowCastingMode.Off;

			List<WaterVolume> volumes = new List<WaterVolume>();
			int segments = ((kind.Shape == WaterShape.Concave) ? ConcaveColliderSegments : WaterShapes.ArcSegments);
			foreach (List<Vector2> part in WaterShapes.ConvexParts(kind.Shape, segments))
			{
				GameObject volumeObject = new GameObject("water volume");
				volumeObject.layer = water.VolumeLayer;
				volumeObject.transform.SetParent(root.transform, false);
				MeshCollider collider = volumeObject.AddComponent<MeshCollider>();
				collider.sharedMesh = WaterMeshes.Prism(part);
				collider.convex = true;
				collider.isTrigger = true;
				WaterVolume volume = volumeObject.AddComponent<WaterVolume>();
				volume.m_waterSurface = surface;
				volume.m_forceDepth = water.ForceDepth;
				volume.m_useGlobalWind = water.UseGlobalWind;
				volume.m_surfaceOffset = WaterShapes.Height;
				volumes.Add(volume);
			}

			GameObject ghost = new GameObject("_GhostOnly");
			ghost.SetActive(false);
			ghost.transform.SetParent(root.transform, false);
			ghost.AddComponent<MeshFilter>().sharedMesh = WaterMeshes.Body(kind.Shape);
			MeshRenderer body = ghost.AddComponent<MeshRenderer>();
			body.sharedMaterial = water.SideMaterial;
			body.shadowCastingMode = ShadowCastingMode.Off;

			AddSnapPoints(root, WaterShapes.HalfSize(kind.Shape));

			Piece piece = root.AddComponent<Piece>();
			piece.m_name = kind.DisplayName;
			piece.m_description = Description;
			piece.m_icon = MakeIcon(scene, kind, water);
			piece.m_category = Piece.PieceCategory.Misc;
			piece.m_usage = Piece.UsageTagFlags.Building | Piece.UsageTagFlags.Misc;
			piece.m_enabled = false;
			piece.m_clipEverything = true;
			piece.m_canBeRemoved = true;
			piece.m_resources = new Piece.Requirement[0];
			piece.m_placeEffect = Splash(scene);

			WaterBlock block = root.AddComponent<WaterBlock>();
			block.m_shape = (int)kind.Shape;
			block.m_surface = surface;
			block.m_sides = sides;
			block.m_volumes = volumes.ToArray();
			return(root);
		}

		/// <summary>
		/// Gives a piece a snap point at each corner of its square, at its bottom and its top
		/// </summary>
		/// <param name="root">The piece</param>
		/// <param name="half">Half its square's width</param>
		private static void AddSnapPoints(GameObject root, float half)
		{
			foreach (float y in new[] { 0f, WaterShapes.Height })
			{
				for (int x = -1; x <= 1; x += 2)
				{
					for (int z = -1; z <= 1; z += 2)
					{
						GameObject point = new GameObject("_snappoint");
						point.tag = "snappoint";
						point.transform.SetParent(root.transform, false);
						point.transform.localPosition = new Vector3(x * half, y, z * half);
					}
				}
			}
		}

		/// <summary>
		/// Makes a piece's icon the size of the game's floor icon, or takes the hot tub's when there's no screen to make
		/// it for, like on a dedicated server
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="kind">The piece</param>
		/// <param name="water">What's taken from the hot tub's water</param>
		/// <returns>The icon</returns>
		private static Sprite MakeIcon(ZNetScene scene, Kind kind, HotTubWater water)
		{
			if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
			{
				return(water.Icon);
			}
			GameObject floor = scene.GetPrefab(IconSizePrefab);
			Piece floorPiece = ((floor != null) ? floor.GetComponent<Piece>() : null);
			return(WaterIcon.Make(kind.Shape, ((floorPiece != null) ? floorPiece.m_icon : water.Icon)));
		}

		/// <summary>
		/// The splash a piece makes as it's placed and taken down, the hot tub's
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <returns>The effect, empty when the splash is missing</returns>
		private static EffectList Splash(ZNetScene scene)
		{
			GameObject splash = scene.GetPrefab(SplashPrefab);
			EffectList effects = new EffectList();
			if (splash != null)
			{
				effects.m_effectPrefabs = new EffectList.EffectData[] { new EffectList.EffectData { m_prefab = splash } };
			}
			return(effects);
		}

		/// <summary>
		/// Finds the hammer's list of pieces
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <returns>The list, or null when the hammer is missing</returns>
		private static PieceTable FindHammer(ZNetScene scene)
		{
			GameObject item = scene.GetPrefab(HammerPrefab);
			ItemDrop drop = ((item != null) ? item.GetComponent<ItemDrop>() : null);
			if (drop == null)
			{
				Plugin.Log.LogWarning("Couldn't put the water pieces on the hammer - the " + HammerPrefab + " item is missing");
				return(null);
			}
			return(drop.m_itemData.m_shared.m_buildPieces);
		}

		/// <summary>
		/// Puts the pieces on the hammer, after the hot tub, or at the end when it's missing
		/// </summary>
		public static void AddToHammer()
		{
			if (hammer == null)
			{
				return;
			}
			int after = hammer.m_pieces.FindIndex(piece => piece != null && piece.name == HotTubPrefab);
			if (after < 0)
			{
				after = hammer.m_pieces.Count - 1;
			}
			foreach (Kind kind in kinds)
			{
				if (kind.Prefab == null)
				{
					continue;
				}
				int at = hammer.m_pieces.IndexOf(kind.Prefab);
				if (at >= 0)
				{
					after = Mathf.Max(after, at);
					continue;
				}
				after++;
				hammer.m_pieces.Insert(after, kind.Prefab);
			}
		}

		/// <summary>
		/// Takes the pieces off the hammer
		/// </summary>
		public static void RemoveFromHammer()
		{
			if (hammer == null)
			{
				return;
			}
			foreach (Kind kind in kinds)
			{
				if (kind.Prefab != null)
				{
					hammer.m_pieces.Remove(kind.Prefab);
				}
			}
		}

		/// <summary>
		/// Updates the local player's build menu when they hold the hammer
		/// </summary>
		public static void Refresh()
		{
			Player player = Player.m_localPlayer;
			if (player != null && player.m_buildPieces == hammer)
			{
				player.UpdateAvailablePiecesList();
			}
		}

		/// <summary>
		/// Takes the water pieces out of a build menu's lists unless the player has build costs turned off - the game
		/// lists a disabled piece for every player while the world has all pieces unlocked, too - or when the server
		/// doesn't run the mod, since it would delete the water (see ServerCheck)
		/// </summary>
		/// <param name="table">The tool's list of pieces, just updated</param>
		/// <param name="player">The player holding the tool</param>
		public static void HideWithoutNoCost(PieceTable table, Player player)
		{
			if (player != null && player.NoCostCheat() && ServerCheck.Active)
			{
				return;
			}
			table.m_enabledPieces.RemoveWhere(IsWater);
			table.m_availablePieces.RemoveWhere(IsWater);
			foreach (List<Piece> category in table.m_availablePiecesByCategory)
			{
				category.RemoveAll(IsWater);
			}
		}

		/// <summary>
		/// Whether a piece is one of the water pieces, or a copy of one
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True when it is</returns>
		internal static bool IsWater(Piece piece)
		{
			return(piece != null && IsWaterName(piece.name));
		}

		/// <summary>
		/// Whether a prefab's name is a water piece's, or a copy's
		/// </summary>
		/// <param name="name">The name</param>
		/// <returns>True when it is</returns>
		internal static bool IsWaterName(string name)
		{
			return(name != null && name.StartsWith(NamePrefix, System.StringComparison.Ordinal));
		}
	}
}
