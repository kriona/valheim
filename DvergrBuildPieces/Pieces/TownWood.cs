using System;
using System.Collections.Generic;
using Kriona.Icons;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Shows the Dvergr Town walls, poles, beams and roof crosses in the boards, band and post of the Dvergr towns' own
	/// wall and pole (see TownShapes) on the game's wood pieces they're placed as
	/// </summary>
	internal static class TownWood
	{
		/// <summary>
		/// The Dvergr towns' wall and pole, and the parts of each of their looks, near and far
		/// </summary>
		internal const string WallPrefab = "piece_dvergr_wood_wall";
		private const string PolePrefab = "piece_dvergr_pole";
		private static readonly string[] WallParts = { "High", "Low" };
		private static readonly string[] PoleWoodParts = { "wood_high", "wood_low" };
		private static readonly string[] PoleMetalParts = { "deco_high", "deco_low" };

		/// <summary>
		/// How high the middles of the wall and pole are from their origins, in meters
		/// </summary>
		private const float WallMiddle = -0.75f;
		private const float PoleMiddle = -1f;

		/// <summary>
		/// How thick the walls' colliders are made where they have boards, as thick as the towns' wall's, and where an angled
		/// wall has its diagonal and on roof crosses, and how thick a game piece's collider is, at least, when it's a
		/// diagonal's or a cross', in meters
		/// </summary>
		internal const float WallThickness = 0.5f;
		private const float DiagonalThickness = 0.76f;
		private const float DiagonalAtLeast = 0.35f;

		/// <summary>
		/// The rows of the towns' wall's icon the half wall's is made of, from the top - the first one and the one after the
		/// last of its boards' tops, its band and its boards' bottoms
		/// </summary>
		internal static readonly Vector2Int[] HalfIconRows = { new Vector2Int(4, 10), new Vector2Int(18, 31), new Vector2Int(50, 61) };

		/// <summary>
		/// The color the band is drawn in on an icon, since there's nothing for metal to reflect there
		/// </summary>
		private static readonly Color IconMetal = new Color(0.3f, 0.24f, 0.19f);

		/// <summary>
		/// The new, worn and broken looks of the wall and pole, each near and far, with the wood's and metal's material of
		/// each look, or null when they couldn't be read, how thick the wall's snow is drawn, and the icons' metal
		/// </summary>
		private static TownShapes.Source[][] sources;
		private static Material[][] materials;
		private static float snowScale;
		private static Material iconMetal;

		/// <summary>
		/// The shapes' meshes, by the shape, the look and the place of the part that shows it, shared by every piece that
		/// does
		/// </summary>
		private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

		/// <summary>
		/// Reads the wall and pole the first time
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		public static void Find(ZNetScene scene)
		{
			if (sources != null)
			{
				return;
			}
			GameObject wall = scene.GetPrefab(WallPrefab);
			GameObject pole = scene.GetPrefab(PolePrefab);
			WearNTear wallWear = ((wall != null) ? wall.GetComponent<WearNTear>() : null);
			WearNTear poleWear = ((pole != null) ? pole.GetComponent<WearNTear>() : null);
			if (wallWear == null || poleWear == null)
			{
				Plugin.Log.LogWarning("The Dvergr Town walls and beams look like the Dvergr wood ones - " + WallPrefab + " or " + PolePrefab + " is missing");
				return;
			}
			GameObject[] wallLooks = Looks(wallWear);
			GameObject[] poleLooks = Looks(poleWear);
			TownShapes.Source[][] read = new TownShapes.Source[wallLooks.Length][];
			Material[][] found = new Material[wallLooks.Length][];
			for (int look = 0; look < wallLooks.Length; look++)
			{
				read[look] = new TownShapes.Source[WallParts.Length];
				found[look] = new Material[2];
				for (int detail = 0; detail < WallParts.Length; detail++)
				{
					TownShapes.Soup wallSoup = new TownShapes.Soup();
					TownShapes.Soup poleSoup = new TownShapes.Soup();
					if (!Read(wall.transform, wallLooks[look], WallParts[detail], WallMiddle, wallSoup, found[look]) || !Read(pole.transform, poleLooks[look], PoleWoodParts[detail], PoleMiddle, poleSoup, null) || !Read(pole.transform, poleLooks[look], PoleMetalParts[detail], PoleMiddle, poleSoup, null))
					{
						Plugin.Log.LogWarning("The Dvergr Town walls and beams look like the Dvergr wood ones - part of " + WallPrefab + " or " + PolePrefab + " couldn't be read");
						return;
					}
					read[look][detail] = new TownShapes.Source(wallSoup, poleSoup, look == wallLooks.Length - 1);
				}
				if (found[look][0] == null || found[look][1] == null)
				{
					Plugin.Log.LogWarning("The Dvergr Town walls and beams look like the Dvergr wood ones - " + WallPrefab + " has no wood or metal");
					return;
				}
			}
			snowScale = ((wallWear.m_snow != null) ? wallWear.m_snow.transform.localScale.z : 0f);
			iconMetal = GateBands.MakeFlat(found[0][1], IconMetal);
			iconMetal.mainTexture = Texture2D.whiteTexture;
			materials = found;
			sources = read;
		}

		/// <summary>
		/// Shows a shape on one of the game's pieces, with a wall's colliders and snow as thick as the towns' wall's
		/// </summary>
		/// <param name="gameObject">The piece</param>
		/// <param name="shape">The shape</param>
		/// <param name="changes">Gets what was changed, or null to keep none</param>
		/// <returns>False when the towns' wall and pole couldn't be read or the piece isn't built as expected, leaving it
		/// unchanged</returns>
		public static bool Shape(GameObject gameObject, TownShapes.Shape shape, CurvedWall.Changes changes)
		{
			if (!Show(gameObject, shape.Name, shape.Make, changes))
			{
				return(false);
			}
			WearNTear wear = gameObject.GetComponent<WearNTear>();
			if (shape.Thick)
			{
				ThickenColliders(gameObject, changes);
			}
			if (shape.FlatTop && wear.m_snow != null && snowScale > 0f)
			{
				Transform snow = wear.m_snow.transform;
				changes?.Scaled.Add(new KeyValuePair<Transform, Vector3>(snow, snow.localScale));
				snow.localScale = new Vector3(snow.localScale.x, snow.localScale.y, snowScale);
			}
			wear.m_colliders = null;
			CurvedWall.RefreshRenderers(gameObject);
			return(true);
		}

		/// <summary>
		/// Shows a curved wall on one of the game's walls, leaving its colliders and snow to CurvedWall.Shape
		/// </summary>
		/// <param name="gameObject">The wall</param>
		/// <param name="part">What it shows</param>
		/// <param name="halves">Where each half shown sits in the wall's space</param>
		/// <param name="mirrors">Which half each is, +1 for the first and -1 for the second</param>
		/// <param name="box">The wall's collider, whose height and middle the curved wall has</param>
		/// <param name="changes">Gets what was changed, or null to keep none</param>
		/// <returns>False when it couldn't be shown, leaving the wall unchanged</returns>
		public static bool ShapeCurved(GameObject gameObject, CurvedWall.Part part, List<CurveLayout.Pose> halves, List<int> mirrors, BoxCollider box, CurvedWall.Changes changes)
		{
			float height = box.size.y;
			float middle = box.center.y;
			string name = "curved " + part.Arc.Angle + " " + part.Side + " " + (part.Whole ? 0 : part.Mirror) + " " + height;
			return(Show(gameObject, name, source => TownShapes.Curved(source, part.Arc, part.Side, halves, mirrors, height, middle), changes));
		}

		/// <summary>
		/// Draws a piece's icon from its model, with its band in a flat color
		/// </summary>
		/// <param name="piece">The piece's copy</param>
		/// <param name="like">The icon it replaces</param>
		/// <param name="turn">How the piece is turned (see IconRender.Make)</param>
		/// <param name="least">How many meters the icon shows at least</param>
		/// <returns>The icon, or null when it couldn't be drawn</returns>
		public static Sprite DrawIcon(GameObject piece, Sprite like, Quaternion turn, float least)
		{
			List<DvergrSkin.Swapped> before = new List<DvergrSkin.Swapped>();
			foreach (MeshRenderer renderer in piece.GetComponentsInChildren<MeshRenderer>(true))
			{
				Material[] shown = renderer.sharedMaterials;
				if (materials != null && shown.Length == 2 && shown[1] == materials[0][1])
				{
					before.Add(new DvergrSkin.Swapped { Renderer = renderer, Materials = shown });
					renderer.sharedMaterials = new[] { shown[0], iconMetal };
				}
			}
			Sprite icon = IconRender.Make(piece, like, turn, least);
			DvergrSkin.Restore(before);
			return(icon);
		}

		/// <summary>
		/// Makes the half wall's icon from the towns' wall's
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <returns>The icon, or null when the half wall doesn't show its shape or it couldn't be made</returns>
		public static Sprite MakeHalfIcon(ZNetScene scene)
		{
			GameObject wall = scene.GetPrefab(WallPrefab);
			Piece piece = ((wall != null) ? wall.GetComponent<Piece>() : null);
			return((sources != null && piece != null) ? IconReskin.MakeShortened(piece.m_icon, HalfIconRows) : null);
		}

		/// <summary>
		/// Lists a piece's looks
		/// </summary>
		/// <param name="wear">The piece's wear</param>
		/// <returns>Its new, worn and broken looks, any of which may be the same or null</returns>
		private static GameObject[] Looks(WearNTear wear)
		{
			return(new[] { wear.m_new, wear.m_worn, wear.m_broken });
		}

		/// <summary>
		/// Shows a shape in place of the wood of each of a piece's looks - near and far in the first renderer the look has
		/// for each, which stays in its LOD group, with the look's other wood hidden - and the near one kept far off (see
		/// FarDetail)
		/// </summary>
		/// <param name="gameObject">The piece</param>
		/// <param name="name">The shape's name, which no other shape has</param>
		/// <param name="make">Makes the shape from a look of the towns' wall and pole</param>
		/// <param name="changes">Gets what was changed, or null to keep none</param>
		/// <returns>False when the towns' wall and pole couldn't be read or a look has no wood, leaving the piece
		/// unchanged</returns>
		private static bool Show(GameObject gameObject, string name, Func<TownShapes.Source, TownShapes.Soup> make, CurvedWall.Changes changes)
		{
			WearNTear wear = gameObject.GetComponent<WearNTear>();
			if (sources == null || wear == null)
			{
				return(false);
			}
			HashSet<Renderer> far = new HashSet<Renderer>();
			foreach (LODGroup group in gameObject.GetComponentsInChildren<LODGroup>(true))
			{
				LOD[] lods = group.GetLODs();
				for (int i = 1; i < lods.Length; i++)
				{
					far.UnionWith(lods[i].renderers);
				}
			}
			GameObject[] looks = Looks(wear);
			List<MeshRenderer>[] wood = new List<MeshRenderer>[looks.Length];
			for (int i = 0; i < looks.Length; i++)
			{
				// A beam's broken look can be its worn one, which is shaped once
				if (looks[i] == null || Array.IndexOf(looks, looks[i]) < i)
				{
					continue;
				}
				wood[i] = new List<MeshRenderer>();
				foreach (MeshRenderer renderer in looks[i].GetComponentsInChildren<MeshRenderer>(true))
				{
					if (renderer.enabled && renderer.GetComponent<MeshFilter>() != null && CurvedWall.IsActiveUnder(renderer.transform, looks[i].transform) && DvergrSkin.IsWood(renderer.sharedMaterials))
					{
						wood[i].Add(renderer);
					}
				}
				if (!wood[i].Exists(renderer => !far.Contains(renderer)))
				{
					return(false);
				}
			}
			for (int i = 0; i < looks.Length; i++)
			{
				if (wood[i] == null)
				{
					continue;
				}
				bool[] shown = new bool[WallParts.Length];
				foreach (MeshRenderer renderer in wood[i])
				{
					int detail = (far.Contains(renderer) ? 1 : 0);
					if (shown[detail])
					{
						renderer.enabled = false;
						changes?.Swapped.Add(new DvergrSkin.Swapped { Renderer = renderer, Hidden = true });
						continue;
					}
					shown[detail] = true;
					MeshFilter filter = renderer.GetComponent<MeshFilter>();
					Mesh mesh = MeshFor(gameObject.transform, renderer.transform, name, i, detail, make);
					changes?.Swapped.Add(new DvergrSkin.Swapped { Renderer = renderer, Materials = renderer.sharedMaterials, Filter = filter, Mesh = filter.sharedMesh });
					filter.sharedMesh = mesh;
					renderer.sharedMaterials = ((mesh.subMeshCount > 1) ? materials[i] : new[] { materials[i][0] });
				}
			}
			FarDetail.Keep(gameObject, changes?.Swapped);
			return(true);
		}

		/// <summary>
		/// Gets a shape's mesh for a part of a piece, in the part's own space, making it the first time
		/// </summary>
		/// <param name="root">The piece</param>
		/// <param name="part">The part</param>
		/// <param name="name">The shape's name</param>
		/// <param name="look">The look</param>
		/// <param name="detail">0 for near and 1 for far</param>
		/// <param name="make">Makes the shape</param>
		/// <returns>The mesh, its wood and then its metal, when it has any</returns>
		private static Mesh MeshFor(Transform root, Transform part, string name, int look, int detail, Func<TownShapes.Source, TownShapes.Soup> make)
		{
			Matrix4x4 toRoot = root.worldToLocalMatrix * part.localToWorldMatrix;
			string key = name + " " + look + " " + detail + " " + CurvedFloor.MatrixKey(toRoot);
			if (meshes.TryGetValue(key, out Mesh mesh) && mesh != null)
			{
				return(mesh);
			}
			TownShapes.Soup soup = make(sources[look][detail]);
			mesh = MakeMesh("dvergr_town_" + name, soup.Wood, soup.Metal, toRoot, false);
			meshes[key] = mesh;
			return(mesh);
		}

		/// <summary>
		/// Makes a mesh for a part of a piece, in the part's own space, from triangles in the piece's
		/// </summary>
		/// <param name="name">The mesh's name</param>
		/// <param name="first">The triangles of its first material, three corners each</param>
		/// <param name="second">The triangles of its second, or none for a mesh of one material</param>
		/// <param name="toRoot">Where the part sits in the piece</param>
		/// <param name="colored">Whether the corners' colors are kept</param>
		/// <returns>The mesh</returns>
		internal static Mesh MakeMesh(string name, List<MeshSlice.Vertex> first, List<MeshSlice.Vertex> second, Matrix4x4 toRoot, bool colored)
		{
			Matrix4x4 fromRoot = toRoot.inverse;
			// Normals move by the inverse transpose, which for the move from the piece is the transpose of the move to it
			Matrix4x4 normalsFromRoot = toRoot.transpose;
			List<MeshSlice.Vertex> all = new List<MeshSlice.Vertex>(first);
			all.AddRange(second);
			Mesh mesh = new Mesh();
			mesh.name = name;
			mesh.indexFormat = ((all.Count > 65535) ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16);
			mesh.SetVertices(all.ConvertAll((MeshSlice.Vertex vertex) => fromRoot.MultiplyPoint3x4(vertex.Position)));
			mesh.SetNormals(all.ConvertAll((MeshSlice.Vertex vertex) => normalsFromRoot.MultiplyVector(vertex.Normal).normalized));
			mesh.SetUVs(0, all.ConvertAll((MeshSlice.Vertex vertex) => vertex.Uv));
			if (colored)
			{
				mesh.SetColors(all.ConvertAll((MeshSlice.Vertex vertex) => vertex.Color));
			}
			mesh.subMeshCount = ((second.Count > 0) ? 2 : 1);
			mesh.SetTriangles(Numbers(0, first.Count), 0);
			if (second.Count > 0)
			{
				mesh.SetTriangles(Numbers(first.Count, second.Count), 1);
			}
			mesh.RecalculateBounds();
			mesh.RecalculateTangents();
			return(mesh);
		}

		/// <summary>
		/// Lists numbers in order
		/// </summary>
		/// <param name="first">The first</param>
		/// <param name="count">How many</param>
		/// <returns>The numbers</returns>
		private static int[] Numbers(int first, int count)
		{
			int[] numbers = new int[count];
			for (int i = 0; i < count; i++)
			{
				numbers[i] = first + i;
			}
			return(numbers);
		}

		/// <summary>
		/// Swaps each of a wall's or roof cross' colliders for one as thick as the towns' wall, or as an angled wall's
		/// diagonal
		/// </summary>
		/// <param name="gameObject">The wall or roof cross</param>
		/// <param name="changes">Gets the colliders added and turned off, or null to keep none</param>
		private static void ThickenColliders(GameObject gameObject, CurvedWall.Changes changes)
		{
			Transform root = gameObject.transform;
			foreach (BoxCollider box in gameObject.GetComponentsInChildren<BoxCollider>(true))
			{
				if (!box.enabled || box.isTrigger || !CurvedWall.IsActiveUnder(box.transform, root))
				{
					continue;
				}
				int axis = 0;
				float most = 0f;
				for (int i = 0; i < 3; i++)
				{
					Vector3 way = Vector3.zero;
					way[i] = 1f;
					float along = Mathf.Abs(root.InverseTransformDirection(box.transform.TransformDirection(way)).z);
					if (along > most)
					{
						axis = i;
						most = along;
					}
				}
				float scale = Mathf.Abs(CurvedWall.ScaleUnder(box.transform, root)[axis]);
				Vector3 size = box.size;
				size[axis] = ((size[axis] * scale > DiagonalAtLeast) ? DiagonalThickness : WallThickness) / scale;
				GameObject holder = new GameObject("town wall collider");
				holder.layer = box.gameObject.layer;
				holder.transform.SetParent(box.transform, false);
				BoxCollider added = holder.AddComponent<BoxCollider>();
				added.center = box.center;
				added.size = size;
				changes?.Added.Add(holder);
				box.enabled = false;
				changes?.Disabled.Add(box);
			}
		}

		/// <summary>
		/// Reads a part of a look of the towns' wall or pole
		/// </summary>
		/// <param name="root">The wall or pole</param>
		/// <param name="look">The look</param>
		/// <param name="name">The part's name</param>
		/// <param name="middle">How high the middle of the wall or pole is from its origin</param>
		/// <param name="soup">Gets the part's triangles, from that middle</param>
		/// <param name="found">Set to the wood's material and the metal's, or null to leave them out</param>
		/// <returns>False when the part is missing or its mesh couldn't be read</returns>
		private static bool Read(Transform root, GameObject look, string name, float middle, TownShapes.Soup soup, Material[] found)
		{
			Transform part = ((look != null) ? look.transform.Find(name) : null);
			MeshFilter filter = ((part != null) ? part.GetComponent<MeshFilter>() : null);
			MeshRenderer renderer = ((part != null) ? part.GetComponent<MeshRenderer>() : null);
			MeshReader.Read read = ((filter != null && filter.sharedMesh != null && renderer != null) ? CurvedFloor.ReadMesh(filter.sharedMesh) : null);
			Material[] shown = ((renderer != null) ? renderer.sharedMaterials : null);
			if (read == null || read.Normals == null || read.Uvs == null || read.Normals.Length != read.Positions.Length || read.Uvs.Length != read.Positions.Length || shown.Length < read.Parts.Length)
			{
				return(false);
			}
			Matrix4x4 move = root.worldToLocalMatrix * part.localToWorldMatrix;
			Matrix4x4 normalMove = move.inverse.transpose;
			for (int sub = 0; sub < read.Parts.Length; sub++)
			{
				bool wood = DvergrSkin.IsWood(new[] { shown[sub] });
				if (found != null)
				{
					found[wood ? 0 : 1] = shown[sub];
				}
				foreach (int index in read.Parts[sub])
				{
					(wood ? soup.Wood : soup.Metal).Add(new MeshSlice.Vertex
					{
						Position = move.MultiplyPoint3x4(read.Positions[index]) - new Vector3(0f, middle, 0f),
						Normal = normalMove.MultiplyVector(read.Normals[index]).normalized,
						Uv = read.Uvs[index]
					});
				}
			}
			return(true);
		}
	}
}
