using System.Collections.Generic;
using UnityEngine;
using Vertex = DvergrBuildPieces.MeshSlice.Vertex;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Shows the Dvergr roofs on the game's shingle roofs they're placed as - their wood in the Dvergr floor's planks under
	/// the slabs of the game's grausten roof in black marble (see RoofShapes)
	/// </summary>
	internal static class DvergrRoof
	{
		/// <summary>
		/// The game's grausten roof and the name of its slabs' material
		/// </summary>
		private const string SlabPrefab = "piece_grausten_roof_45";
		private const string SlabMaterial = "Grausten_RoofSlab_mat";

		/// <summary>
		/// The game's black marble tile and its materials - new, worn, and the one its fragments move in, which keeps the
		/// marble still on them
		/// </summary>
		private const string MarblePrefab = "blackmarble_tile_floor_2x2";
		private const string MarbleMaterial = "blackmarble";
		private const string WornMarbleMaterial = "blackmarble_worn";
		private const string MovingMarbleMaterial = "blackmarble_movable";

		/// <summary>
		/// The slabs in rows (see RoofShapes.Rows), whole and broken, or null when they couldn't be read, and the black
		/// marble's materials
		/// </summary>
		private static List<Vertex>[] slabs;
		private static List<Vertex>[] brokenSlabs;
		private static Material marble;
		private static Material wornMarble;
		private static Material movingMarble;

		/// <summary>
		/// The roofs' meshes, by the game's mesh, its place in the piece and the slabs laid over it, shared by every roof
		/// that shows them
		/// </summary>
		private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

		/// <summary>
		/// Reads the slabs and finds the black marble the first time
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		public static void Find(ZNetScene scene)
		{
			if (slabs != null)
			{
				return;
			}
			marble = DvergrPieces.FindMaterial(scene, MarblePrefab, MarbleMaterial);
			wornMarble = (DvergrPieces.FindMaterial(scene, MarblePrefab, WornMarbleMaterial) ?? marble);
			movingMarble = (DvergrPieces.FindMaterial(scene, MarblePrefab, MovingMarbleMaterial) ?? marble);
			GameObject roof = scene.GetPrefab(SlabPrefab);
			WearNTear wear = ((roof != null) ? roof.GetComponent<WearNTear>() : null);
			List<Vertex>[] whole = ((wear != null) ? ReadSlabs(roof.transform, wear.m_new) : null);
			if (marble == null || whole == null)
			{
				Plugin.Log.LogWarning("The Dvergr roofs are all wood - " + SlabPrefab + "'s slabs or " + MarblePrefab + "'s marble couldn't be read");
				return;
			}
			brokenSlabs = (ReadSlabs(roof.transform, wear.m_broken) ?? whole);
			slabs = whole;
		}

		/// <summary>
		/// Shows a Dvergr roof on one of the game's shingle roofs - each of its looks, near and far, and the fragments it
		/// breaks into, whose shingles turn to black marble
		/// </summary>
		/// <param name="gameObject">The shingle roof</param>
		/// <param name="roof">The roof</param>
		/// <param name="planks">The material its wood takes</param>
		/// <param name="before">Gets each renderer changed with its materials and mesh before, or null to keep none</param>
		/// <returns>False when the slabs or the roof couldn't be read, leaving it unchanged</returns>
		public static bool Shape(GameObject gameObject, RoofShapes.Roof roof, Material planks, List<DvergrSkin.Swapped> before)
		{
			WearNTear wear = gameObject.GetComponent<WearNTear>();
			if (slabs == null || wear == null)
			{
				return(false);
			}
			List<KeyValuePair<MeshRenderer, Mesh>> made = new List<KeyValuePair<MeshRenderer, Mesh>>();
			List<Material> stones = new List<Material>();
			foreach (MeshRenderer renderer in gameObject.GetComponentsInChildren<MeshRenderer>(true))
			{
				MeshFilter filter = renderer.GetComponent<MeshFilter>();
				if (filter == null || filter.sharedMesh == null || !DvergrSkin.IsWood(renderer.sharedMaterials))
				{
					continue;
				}
				bool broken = IsUnder(renderer, wear.m_broken);
				bool whole = (IsUnder(renderer, wear.m_new) || IsUnder(renderer, wear.m_worn));
				Mesh mesh = MeshFor(gameObject.transform, renderer.transform, filter.sharedMesh, ((broken || whole) ? roof : null), broken);
				if (mesh == null)
				{
					return(false);
				}
				made.Add(new KeyValuePair<MeshRenderer, Mesh>(renderer, mesh));
				stones.Add(IsUnder(renderer, wear.m_new) ? marble : ((broken || whole) ? wornMarble : movingMarble));
			}
			for (int i = 0; i < made.Count; i++)
			{
				MeshRenderer renderer = made[i].Key;
				MeshFilter filter = renderer.GetComponent<MeshFilter>();
				before?.Add(new DvergrSkin.Swapped { Renderer = renderer, Materials = renderer.sharedMaterials, Filter = filter, Mesh = filter.sharedMesh });
				filter.sharedMesh = made[i].Value;
				renderer.sharedMaterials = ((made[i].Value.subMeshCount > 1) ? new[] { planks, stones[i] } : new[] { planks });
			}
			return(made.Count > 0);
		}

		/// <summary>
		/// Checks whether a renderer is part of a look
		/// </summary>
		/// <param name="renderer">The renderer</param>
		/// <param name="look">The look, or null</param>
		/// <returns>True when it is</returns>
		private static bool IsUnder(MeshRenderer renderer, GameObject look)
		{
			return(look != null && renderer.transform.IsChildOf(look.transform));
		}

		/// <summary>
		/// Gets the mesh shown in place of one of a shingle roof's, in the same space, making it the first time
		/// </summary>
		/// <param name="root">The shingle roof</param>
		/// <param name="part">The part that shows the mesh</param>
		/// <param name="mesh">The game's mesh</param>
		/// <param name="roof">The roof whose slabs are laid over its wood, or null for a fragment, which keeps its shingles</param>
		/// <param name="broken">Whether the slabs are the broken ones</param>
		/// <returns>The mesh, its wood and then its marble, when it has any, or null when the game's couldn't be read</returns>
		private static Mesh MeshFor(Transform root, Transform part, Mesh mesh, RoofShapes.Roof roof, bool broken)
		{
			Matrix4x4 toRoot = root.worldToLocalMatrix * part.localToWorldMatrix;
			string key = mesh.GetInstanceID() + " " + ((roof != null) ? (roof.Form + " " + roof.Rise + " " + roof.Bottom) : "fragment") + " " + broken + " " + CurvedFloor.MatrixKey(toRoot);
			if (meshes.TryGetValue(key, out Mesh made) && made != null)
			{
				return(made);
			}
			Vertex[] corners = ReadCorners(mesh, toRoot, out int[][] parts);
			if (corners == null)
			{
				return(null);
			}
			List<int> triangles = new List<int>();
			foreach (int[] indexes in parts)
			{
				triangles.AddRange(indexes);
			}
			List<Vertex> wood = new List<Vertex>();
			List<Vertex> stone = new List<Vertex>();
			RoofShapes.Split(corners, triangles, DvergrSkin.Plank, roof, wood, stone);
			if (roof != null)
			{
				stone = RoofShapes.Slabs((broken ? brokenSlabs : slabs), roof);
			}
			made = TownWood.MakeMesh("dvergr_roof_" + mesh.name, wood, stone, toRoot, true);
			meshes[key] = made;
			return(made);
		}

		/// <summary>
		/// Reads the slabs of a look of the grausten roof
		/// </summary>
		/// <param name="root">The grausten roof</param>
		/// <param name="look">The look</param>
		/// <returns>The slabs in rows, or null when they couldn't be read</returns>
		private static List<Vertex>[] ReadSlabs(Transform root, GameObject look)
		{
			if (look == null)
			{
				return(null);
			}
			// The look's far mesh has the slabs too, so only one of its meshes is read, the near one when it's named as in the game
			Transform near = null;
			foreach (MeshFilter filter in look.GetComponentsInChildren<MeshFilter>(true))
			{
				if (near == null || filter.name == "default")
				{
					near = filter.transform;
				}
			}
			MeshRenderer renderer = ((near != null) ? near.GetComponent<MeshRenderer>() : null);
			Mesh mesh = ((near != null) ? near.GetComponent<MeshFilter>().sharedMesh : null);
			if (renderer == null || mesh == null)
			{
				return(null);
			}
			Vertex[] corners = ReadCorners(mesh, root.worldToLocalMatrix * near.localToWorldMatrix, out int[][] parts);
			if (corners == null)
			{
				return(null);
			}
			Material[] materials = renderer.sharedMaterials;
			List<Vertex> read = new List<Vertex>();
			for (int i = 0; i < parts.Length && i < materials.Length; i++)
			{
				if (materials[i] != null && materials[i].name == SlabMaterial)
				{
					foreach (int index in parts[i])
					{
						read.Add(corners[index]);
					}
				}
			}
			return((read.Count > 0) ? RoofShapes.Rows(read) : null);
		}

		/// <summary>
		/// Reads a mesh's corners
		/// </summary>
		/// <param name="mesh">The mesh</param>
		/// <param name="move">Where the mesh sits in the piece</param>
		/// <param name="parts">Set to the triangles of each of its parts</param>
		/// <returns>The corners, in the piece's space, or null when the mesh couldn't be read</returns>
		private static Vertex[] ReadCorners(Mesh mesh, Matrix4x4 move, out int[][] parts)
		{
			MeshReader.Read read = CurvedFloor.ReadMesh(mesh);
			parts = read?.Parts;
			if (read == null || read.Normals == null || read.Uvs == null || read.Normals.Length != read.Positions.Length || read.Uvs.Length != read.Positions.Length)
			{
				return(null);
			}
			bool colored = (read.Colors != null && read.Colors.Length == read.Positions.Length);
			Matrix4x4 normalMove = move.inverse.transpose;
			Vertex[] corners = new Vertex[read.Positions.Length];
			for (int i = 0; i < corners.Length; i++)
			{
				corners[i] = new Vertex
				{
					Position = move.MultiplyPoint3x4(read.Positions[i]),
					Normal = normalMove.MultiplyVector(read.Normals[i]).normalized,
					Uv = read.Uvs[i],
					Color = (colored ? read.Colors[i] : new Color32(255, 255, 255, 255))
				};
			}
			return(corners);
		}
	}
}
