using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VikingVillages
{
	/// <summary>
	/// Shows the local player a see-through, light blue copy of each piece of a nearby village waiting to be built back
	/// (see VillageRecords.Missing), its training dummies included (see VillageTraining.Missing), while they hold a
	/// building tool that can build it, and snaps their placement ghost onto one of the same piece when they aim at it or
	/// place it near where it stood, so the piece goes back exactly where it was - where the village takes it for its own
	/// again
	/// </summary>
	/// <remarks>
	/// The copies are drawn each frame (Graphics.DrawMesh) rather than put in the world, so there's nothing to take away
	/// once they're not wanted, and nothing the village's own checks could take for a standing piece. Each is drawn from
	/// the piece's own meshes and textures, with the crystal wall's see-through material (see SeeThrough)
	/// </remarks>
	internal static class RebuildGhosts
	{
		/// <summary>
		/// One mesh of a piece, as it's drawn - which part of the mesh, its see-through material, and where it sits in
		/// the piece
		/// </summary>
		private class Part
		{
			public Mesh Mesh;
			public int Submesh;
			public Material Material;
			public Matrix4x4 Local;
		}

		/// <summary>
		/// What's drawn for a prefab - its parts and the box around them, in the piece's own space
		/// </summary>
		private class Look
		{
			public readonly List<Part> Parts = new List<Part>();
			public Bounds Box;
			public bool HasBox;
		}

		/// <summary>
		/// A piece waiting to be built back that's shown - its record, the hash of the hammer's piece that builds it, how
		/// it's drawn, and where in the world
		/// </summary>
		private class Shown
		{
			public PieceRecord Record;
			public int Piece;
			public Look Look;
			public Matrix4x4 World;
		}

		/// <summary>
		/// How far past a village's edge the player can be and still be shown its pieces, in meters, and how often the
		/// pieces shown are looked up again, in seconds
		/// </summary>
		private const float ShowRange = 40f;
		private const float RefreshInterval = 1f;

		/// <summary>
		/// The tint of a copy - light blue, half see-through - and its light blue glow, which shows it as brightly in the
		/// dark as in daylight
		/// </summary>
		private static readonly Color Tint = new Color(0.6f, 0.85f, 1f, 0.55f);
		private static readonly Color Glow = new Color(0.225f, 0.375f, 0.55f, 1f);

		/// <summary>
		/// The pieces shown, when they're next looked up, by Time.time, and the layer they're drawn on - the one the
		/// game's own placement ghost is on
		/// </summary>
		private static readonly List<Shown> shown = new List<Shown>();
		private static float nextRefresh;
		private static int ghostLayer = -1;

		/// <summary>
		/// How each of the hammer's pieces is drawn, by its name's hash, and the see-through copy of each material
		/// </summary>
		private static readonly Dictionary<int, Look> looks = new Dictionary<int, Look>();
		private static readonly Dictionary<Material, Material> seeThrough = new Dictionary<Material, Material>();

		/// <summary>
		/// The crystal wall, whose window is the game's own see-through material, the window once it's been looked for,
		/// and whether it has (see CrystalWindow)
		/// </summary>
		private const string CrystalWall = "crystal_wall_1x1";
		private static Material crystalWindow;
		private static bool crystalLooked;

		/// <summary>
		/// The main texture's shader property
		/// </summary>
		private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

		/// <summary>
		/// The piece the local player's placement ghost is snapped onto, by the frame it was, which isn't drawn then so
		/// the two don't flicker through each other
		/// </summary>
		private static Shown snappedTo;
		private static int snappedFrame = -1;

		/// <summary>
		/// How many pieces were last shown, for the debug log of what's shown as it changes
		/// </summary>
		private static int lastShownCount = -1;

		/// <summary>
		/// Looks up the pieces to show every RefreshInterval seconds while the local player holds a building tool, and
		/// draws them - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			Player player = Player.m_localPlayer;
			if (player == null || !player.InPlaceMode() || player.m_buildPieces == null || ZNetScene.instance == null)
			{
				shown.Clear();
				nextRefresh = 0f;
				lastShownCount = -1;
				return;
			}
			if (Time.time >= nextRefresh)
			{
				nextRefresh = Time.time + RefreshInterval;
				Refresh(player);
			}
			if (ghostLayer < 0)
			{
				ghostLayer = LayerMask.NameToLayer("ghost");
			}
			foreach (Shown piece in shown)
			{
				if (piece == snappedTo && Time.frameCount - snappedFrame <= 1)
				{
					continue;
				}
				foreach (Part part in piece.Look.Parts)
				{
					if (part.Mesh != null && part.Material != null)
					{
						Graphics.DrawMesh(part.Mesh, piece.World * part.Local, part.Material, ghostLayer, null, part.Submesh, null, ShadowCastingMode.Off, false);
					}
				}
			}
		}

		/// <summary>
		/// Looks up the pieces to show again on the next Update - as a piece is placed, so the one built back stops
		/// showing at once
		/// </summary>
		public static void RefreshSoon()
		{
			nextRefresh = 0f;
		}

		/// <summary>
		/// Forgets the pieces shown, as the world is left or the mod turned off
		/// </summary>
		public static void Forget()
		{
			shown.Clear();
			nextRefresh = 0f;
			snappedTo = null;
			lastShownCount = -1;
		}

		/// <summary>
		/// Lists the pieces waiting to be built back in the villages near the player that their building tool can build
		/// </summary>
		/// <param name="player">The local player</param>
		private static void Refresh(Player player)
		{
			shown.Clear();
			HashSet<int> buildable = new HashSet<int>();
			foreach (GameObject prefab in player.m_buildPieces.m_pieces)
			{
				if (prefab != null)
				{
					buildable.Add(prefab.name.GetStableHashCode());
				}
			}
			Vector3 at = player.transform.position;
			int missingCount = 0;
			List<string> notBuildable = new List<string>();
			List<string> nothingToDraw = new List<string>();
			foreach (Village village in Village.Loaded())
			{
				if (village == null || Utils.DistanceXZ(village.Middle, at) > village.Radius + ShowRange)
				{
					continue;
				}
				List<PieceRecord> missing = VillageRecords.Missing(village);
				missing.AddRange(VillageRecords.MissingInRuins(village));
				missing.AddRange(VillageTraining.Missing(village));
				missingCount += missing.Count;
				foreach (PieceRecord record in missing)
				{
					// The hammer places a curved wall's second half along with the first, whose copy shows the whole wall
					if (DvergrPiecesLink.IsSecondHalf(record.Prefab, record.Skin))
					{
						continue;
					}
					string name = VillageRecords.NameOf(record) ?? record.Prefab.ToString();
					int piece = name.GetStableHashCode();
					GameObject prefab = VillageBlueprints.PieceFor(name);
					if (prefab == null || !buildable.Contains(piece))
					{
						notBuildable.Add(name);
						continue;
					}
					Look look = LookOf(prefab);
					if (look.Parts.Count == 0)
					{
						nothingToDraw.Add(name);
						continue;
					}
					shown.Add(new Shown { Record = record, Piece = piece, Look = look, World = Matrix4x4.TRS(record.Position, record.Rotation, prefab.transform.localScale) });
				}
			}
			LogShown(missingCount, notBuildable, nothingToDraw);
		}

		/// <summary>
		/// Writes to the log in test or debug mode what's shown each time how many pieces are shown changes - how many
		/// are waiting to be built back near the player, how many are shown, and which are left out for the tool not
		/// building them or for having nothing to draw
		/// </summary>
		/// <param name="missing">How many pieces are waiting to be built back near the player</param>
		/// <param name="notBuildable">The prefabs left out as the tool doesn't build them</param>
		/// <param name="nothingToDraw">The prefabs left out with nothing to draw</param>
		private static void LogShown(int missing, List<string> notBuildable, List<string> nothingToDraw)
		{
			if (shown.Count == lastShownCount)
			{
				return;
			}
			lastShownCount = shown.Count;
			if (!TestLog.On && !Player.m_debugMode)
			{
				return;
			}
			int parts = 0;
			foreach (Shown piece in shown)
			{
				parts += piece.Look.Parts.Count;
			}
			Plugin.Log.LogInfo("Rebuild ghosts: " + missing + " pieces waiting to be built back near you, " + shown.Count + " shown with " + parts + " meshes, " + ((crystalWindow != null) ? "see-through" : "solid") + ((notBuildable.Count > 0) ? " - left out as your tool doesn't build them: " + string.Join(", ", notBuildable) : "") + ((nothingToDraw.Count > 0) ? " - left out with nothing to draw: " + string.Join(", ", nothingToDraw) : ""));
		}

		/// <summary>
		/// Snaps the local player's placement ghost onto a piece waiting to be built back that's the same as the one
		/// they're placing - the one their aim meets first, or else the one where the ghost came to stand nearest, within
		/// SnapReach - unless they hold the key that places a piece freely, the way the game leaves snapping out for it.
		/// Snapped, it can be placed there unless a ward, a place that forbids building or a player stands in the way
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="flashGuardStone">Whether a ward in the way flashes, as the game's own check has it</param>
		public static void Snap(Player player, bool flashGuardStone)
		{
			GameObject ghost = player.m_placementGhost;
			if (ghost == null || shown.Count == 0 || AltPlace(player))
			{
				return;
			}
			int prefab = ghost.name.GetStableHashCode();
			Shown target = Aimed(player, prefab);
			if (target == null && ghost.activeSelf)
			{
				float nearest = RebuildGhostRules.SnapReach;
				foreach (Shown piece in shown)
				{
					float distance = Vector3.Distance(piece.Record.Position, ghost.transform.position);
					if (piece.Piece == prefab && distance <= nearest)
					{
						target = piece;
						nearest = distance;
					}
				}
			}
			if (target == null)
			{
				return;
			}
			snappedTo = target;
			snappedFrame = Time.frameCount;
			ghost.SetActive(true);
			ghost.transform.SetPositionAndRotation(target.Record.Position, target.Record.Rotation);
			Player.PlacementStatus status = Player.PlacementStatus.Valid;
			if (Location.IsInsideNoBuildLocation(target.Record.Position))
			{
				status = Player.PlacementStatus.NoBuildZone;
			}
			else if (!PrivateArea.CheckAccess(target.Record.Position, 0f, flashGuardStone))
			{
				status = Player.PlacementStatus.PrivateZone;
			}
			else if (player.CheckPlacementGhostVSPlayers())
			{
				status = Player.PlacementStatus.BlockedbyPlayer;
			}
			player.m_placementStatus = status;
			player.SetPlacementGhostValid(status == Player.PlacementStatus.Valid);
		}

		/// <summary>
		/// Checks whether the local player's placement ghost was snapped onto a piece waiting to be built back this frame
		/// (see Snap)
		/// </summary>
		/// <returns>True when it was</returns>
		public static bool Snapped()
		{
			return(snappedTo != null && snappedFrame == Time.frameCount);
		}

		/// <summary>
		/// Finds the piece shown, of a prefab, that the player's aim meets first (see RebuildGhostRules.Aimed) - the
		/// camera's ray against the box around the piece, turned the way the piece faces
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="prefab">The prefab they're placing, by hash</param>
		/// <returns>The piece, or null when they aim at none</returns>
		private static Shown Aimed(Player player, int prefab)
		{
			if (GameCamera.instance == null || player.m_eye == null)
			{
				return(null);
			}
			Transform camera = GameCamera.instance.transform;
			Ray ray = new Ray(camera.position, camera.forward);
			bool solidHit = Physics.Raycast(ray, out RaycastHit hit, 50f, player.m_placeRayMask);
			Piece placing = player.m_placementGhost.GetComponent<Piece>();
			float reach = player.m_maxPlaceDistance + ((placing != null) ? placing.m_extraPlacementDistance : 0f);
			Shown best = null;
			float bestDistance = -1f;
			foreach (Shown piece in shown)
			{
				if (piece.Piece != prefab || !piece.Look.HasBox)
				{
					continue;
				}
				Matrix4x4 toLocal = piece.World.inverse;
				Ray local = new Ray(toLocal.MultiplyPoint3x4(ray.origin), toLocal.MultiplyVector(ray.direction));
				if (!piece.Look.Box.IntersectRay(local, out float along))
				{
					continue;
				}
				Vector3 meets = piece.World.MultiplyPoint3x4(local.GetPoint(Mathf.Max(0f, along)));
				float toCopy = Vector3.Distance(ray.origin, meets);
				if (RebuildGhostRules.Aimed(toCopy, solidHit, hit.distance, Vector3.Distance(player.m_eye.position, meets), reach) && RebuildGhostRules.Better(toCopy, bestDistance))
				{
					best = piece;
					bestDistance = toCopy;
				}
			}
			return(best);
		}

		/// <summary>
		/// Checks whether the player holds the key that places a piece freely, without snapping, as the game reads it
		/// (see Player.UpdatePlacementGhost)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>True when they do</returns>
		private static bool AltPlace(Player player)
		{
			if (ZInput.IsNonClassicFunctionality() && ZInput.IsGamepadActive())
			{
				return(player.m_altPlace);
			}
			return(ZInput.GetButton("AltPlace") || (ZInput.GetButton("JoyAltPlace") && !ZInput.GetButton("JoyRotate")));
		}

		/// <summary>
		/// Finds how a prefab is drawn, working it out the first time - each mesh it shows when newly built, leaving out
		/// its worn and broken looks, all but the nearest look of a part with several by distance, what's hidden in the
		/// prefab and snow, which the game lays on a piece itself
		/// </summary>
		/// <param name="root">The prefab</param>
		/// <returns>How it's drawn</returns>
		private static Look LookOf(GameObject root)
		{
			int hash = root.name.GetStableHashCode();
			if (looks.TryGetValue(hash, out Look found))
			{
				return(found);
			}
			found = new Look();
			looks[hash] = found;
			HashSet<Renderer> farther = new HashSet<Renderer>();
			foreach (LODGroup group in root.GetComponentsInChildren<LODGroup>(true))
			{
				LOD[] levels = group.GetLODs();
				for (int i = 1; i < levels.Length; i++)
				{
					farther.UnionWith(levels[i].renderers);
				}
				if (levels.Length > 0)
				{
					farther.ExceptWith(levels[0].renderers);
				}
			}
			WearNTear wear = root.GetComponent<WearNTear>();
			Matrix4x4 fromRoot = root.transform.worldToLocalMatrix;
			foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
			{
				Mesh mesh = MeshOf(renderer);
				if (mesh == null || farther.Contains(renderer) || !ShownInPrefab(renderer.transform, root.transform) || WornLook(renderer.transform, wear) || IsSnow(renderer))
				{
					continue;
				}
				Matrix4x4 local = fromRoot * renderer.transform.localToWorldMatrix;
				Material[] materials = renderer.sharedMaterials;
				for (int i = 0; i < materials.Length && i < mesh.subMeshCount; i++)
				{
					if (materials[i] != null)
					{
						found.Parts.Add(new Part { Mesh = mesh, Submesh = i, Material = SeeThrough(materials[i]), Local = local });
					}
				}
				Encapsulate(found, mesh.bounds, local);
			}
			return(found);
		}

		/// <summary>
		/// Gets the mesh a renderer draws - a still one's, or that of one moved by bones, like the training dummy's body,
		/// which is drawn in the pose it was modeled in
		/// </summary>
		/// <param name="renderer">The renderer</param>
		/// <returns>The mesh, or null for one that draws none, like a particle effect's</returns>
		private static Mesh MeshOf(Renderer renderer)
		{
			if (renderer is SkinnedMeshRenderer skinned)
			{
				return(skinned.sharedMesh);
			}
			MeshFilter filter = ((renderer is MeshRenderer) ? renderer.GetComponent<MeshFilter>() : null);
			return((filter != null) ? filter.sharedMesh : null);
		}

		/// <summary>
		/// Checks whether a part of a prefab shows as the prefab is - it and everything above it up to the prefab itself
		/// switched on
		/// </summary>
		/// <param name="part">The part</param>
		/// <param name="root">The prefab</param>
		/// <returns>True when it does</returns>
		private static bool ShownInPrefab(Transform part, Transform root)
		{
			for (Transform at = part; at != null && at != root; at = at.parent)
			{
				if (!at.gameObject.activeSelf)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a part of a piece belongs to the look it takes on as it wears down or breaks, rather than its
		/// new one
		/// </summary>
		/// <param name="part">The part</param>
		/// <param name="wear">The piece's wear, or null</param>
		/// <returns>True when it does</returns>
		private static bool WornLook(Transform part, WearNTear wear)
		{
			if (wear == null)
			{
				return(false);
			}
			foreach (GameObject look in new GameObject[] { wear.m_worn, wear.m_broken })
			{
				if (look != null && look != wear.m_new && part.IsChildOf(look.transform))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a renderer draws the snow the game lays on a piece
		/// </summary>
		/// <param name="renderer">The renderer</param>
		/// <returns>True when it does</returns>
		private static bool IsSnow(Renderer renderer)
		{
			foreach (Material material in renderer.sharedMaterials)
			{
				if (material != null && material.shader != null && material.shader.name.Contains("Snow"))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Widens the box around a prefab's parts to take in one more mesh
		/// </summary>
		/// <param name="look">How the prefab is drawn</param>
		/// <param name="bounds">The mesh's box, in its own space</param>
		/// <param name="local">Where the mesh sits in the prefab</param>
		private static void Encapsulate(Look look, Bounds bounds, Matrix4x4 local)
		{
			Vector3 min = bounds.min;
			Vector3 max = bounds.max;
			for (int corner = 0; corner < 8; corner++)
			{
				Vector3 point = new Vector3(((corner & 1) != 0) ? max.x : min.x, ((corner & 2) != 0) ? max.y : min.y, ((corner & 4) != 0) ? max.z : min.z);
				point = local.MultiplyPoint3x4(point);
				if (!look.HasBox)
				{
					look.Box = new Bounds(point, Vector3.zero);
					look.HasBox = true;
				}
				else
				{
					look.Box.Encapsulate(point);
				}
			}
		}

		/// <summary>
		/// Finds the see-through copy of a material, making it the first time - a copy of the crystal wall's window
		/// (see CrystalWindow), the game's own see-through material, with the piece's texture on it, tinted light blue,
		/// dull rather than shiny and glowing light blue, so it shows as brightly in the dark as in daylight. The piece
		/// shaders have no see-through mode, so it's the crystal's shader. Without the crystal wall, it's the piece's own
		/// material tinted light blue and glowing, solid, the way the game tints a placement ghost it can't place
		/// </summary>
		/// <param name="material">The piece's material</param>
		/// <returns>The copy</returns>
		private static Material SeeThrough(Material material)
		{
			if (seeThrough.TryGetValue(material, out Material copy))
			{
				return(copy);
			}
			Material crystal = CrystalWindow();
			if (crystal != null)
			{
				copy = new Material(crystal);
				if (material.HasProperty(MainTexId) && material.GetTexture(MainTexId) != null)
				{
					copy.SetTexture(MainTexId, material.GetTexture(MainTexId));
					copy.SetTextureScale(MainTexId, material.GetTextureScale(MainTexId));
					copy.SetTextureOffset(MainTexId, material.GetTextureOffset(MainTexId));
				}
				copy.SetFloat("_Metallic", 0f);
				copy.SetFloat("_Glossiness", 0.2f);
				// The crystal's window doesn't glow, so its glow is switched on
				copy.EnableKeyword("_EMISSION");
			}
			else
			{
				copy = new Material(material);
			}
			copy.name = material.name + " (rebuild ghost)";
			copy.SetColor("_Color", Tint);
			copy.SetColor("_EmissionColor", Glow);
			seeThrough[material] = copy;
			return(copy);
		}

		/// <summary>
		/// Finds the material of the crystal wall's window, the game's own see-through material - Unity's Standard
		/// shader faded - looking for it once
		/// </summary>
		/// <returns>The material, or null when the game has no crystal wall</returns>
		private static Material CrystalWindow()
		{
			if (crystalLooked)
			{
				return(crystalWindow);
			}
			crystalLooked = true;
			GameObject wall = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(CrystalWall) : null);
			if (wall != null)
			{
				foreach (Renderer renderer in wall.GetComponentsInChildren<Renderer>(true))
				{
					foreach (Material material in renderer.sharedMaterials)
					{
						if (material != null && material.shader != null && material.shader.name == "Standard" && material.IsKeywordEnabled("_ALPHABLEND_ON"))
						{
							crystalWindow = material;
							return(crystalWindow);
						}
					}
				}
			}
			Plugin.Log.LogWarning("Rebuild ghosts: found no see-through window on " + CrystalWall + ", so the pieces waiting to be built back show solid light blue");
			return(null);
		}
	}
}
