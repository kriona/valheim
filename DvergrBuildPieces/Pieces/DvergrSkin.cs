using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DvergrBuildPieces
{
	/// <summary>
	/// A game piece dressed as a Dvergr piece - its wood's materials swapped for the Dvergr's, its meshes for copies
	/// with planks laid along them (see PlankMapping), with the Dvergr piece's name and cost, which it drops when it's
	/// taken down - and what it was before, to put back as the mod is turned off (see DvergrPieces)
	/// </summary>
	internal class DvergrSkin : MonoBehaviour
	{
		/// <summary>
		/// The shader of the game's building pieces - every material on it in a wood piece is its wood, and the rest is
		/// its snow
		/// </summary>
		private const string PieceShader = "Custom/Piece";

		/// <summary>
		/// A renderer that was dressed - its materials and mesh before, or whether it was hidden for a Dvergr model's parts
		/// - or an LOD group with its levels before (see FarDetail)
		/// </summary>
		internal class Swapped
		{
			public MeshRenderer Renderer;
			public Material[] Materials;
			public MeshFilter Filter;
			public Mesh Mesh;
			public bool Hidden;
			public LODGroup Group;
			public LOD[] Lods;
		}

		/// <summary>
		/// Every dressed piece loaded here
		/// </summary>
		public static readonly HashSet<DvergrSkin> All = new HashSet<DvergrSkin>();

		/// <summary>
		/// Where the plank lies in the Dvergr material's texture, set once the material is made
		/// </summary>
		public static PlankMapping.Area Plank;

		/// <summary>
		/// The copies of the game's meshes with planks laid along them, by the mesh and the scale it's drawn at, shared by
		/// every piece that draws it
		/// </summary>
		private static readonly Dictionary<string, Mesh> plankMeshes = new Dictionary<string, Mesh>();

		/// <summary>
		/// The game's meshes that couldn't be read, by their instance id, so they're tried only once
		/// </summary>
		private static readonly HashSet<int> unreadable = new HashSet<int>();

		/// <summary>
		/// How many of the game's meshes have had planks laid along them
		/// </summary>
		public static int PlankMeshCount
		{
			get
			{
				return(plankMeshes.Count);
			}
		}

		/// <summary>
		/// The renderers dressed, the Dvergr model's parts added, what shaping it as a curved wall changed, the piece's name
		/// and cost before, and the name its door shows before when it's a door
		/// </summary>
		private readonly List<Swapped> swapped = new List<Swapped>();
		private readonly List<GameObject> added = new List<GameObject>();
		private CurvedWall.Changes curveChanges;
		private string oldName;
		private Piece.Requirement[] oldResources;
		private string oldDoorName;

		/// <summary>
		/// Dresses the piece it's on - as half of a curved wall when it's one, in the Dvergr model's own parts when it has
		/// one, cut along the curve when it's a curved floor, in its worn look's wood when it's weathered, or its own parts
		/// in the Dvergr material, in full detail far off (see FarDetail)
		/// </summary>
		/// <param name="material">The Dvergr material its wood takes, or null for a curved wall or floor that keeps the
		/// game's wood</param>
		/// <param name="model">The Dvergr piece whose parts it shows (see Remodel), or null to keep its own</param>
		/// <param name="weathered">Whether its new look shows its worn look's wood (see Weather)</param>
		/// <param name="curve">The half of a curved wall it shows (see CurvedWall), or null when it's not one</param>
		/// <param name="floorSide">For a curved floor, +1 for the convex floor and -1 for the concave floor (see
		/// CurvedFloor), and 0 for any other piece</param>
		/// <param name="floorTurned">Whether a curved floor's planks are turned to run across the other way</param>
		/// <param name="name">The Dvergr piece's name</param>
		/// <param name="resources">The Dvergr piece's cost</param>
		public void Dress(Material material, GameObject model, bool weathered, CurvedWall.Part curve, int floorSide, bool floorTurned, string name, Piece.Requirement[] resources)
		{
			CurvedWall.Changes changes = new CurvedWall.Changes();
			if (curve != null && CurvedWall.Shape(gameObject, curve, material, changes))
			{
				curveChanges = changes;
			}
			else if (model != null || floorSide != 0)
			{
				if (model != null)
				{
					Remodel(gameObject, model, swapped, added);
				}
				else if (material != null)
				{
					Swap(gameObject, material, swapped);
					FarDetail.Keep(gameObject, swapped);
				}
				if (floorSide != 0 && CurvedFloor.Cut(gameObject, floorSide, floorTurned, changes))
				{
					curveChanges = changes;
				}
			}
			else if (weathered)
			{
				Weather(gameObject, swapped);
			}
			else
			{
				Swap(gameObject, material, swapped);
				FarDetail.Keep(gameObject, swapped);
			}
			Piece piece = GetComponent<Piece>();
			if (piece != null)
			{
				oldName = piece.m_name;
				oldResources = piece.m_resources;
				piece.m_name = name;
				piece.m_resources = resources;
			}
			oldDoorName = Rename(gameObject, name);
			All.Add(this);
		}

		/// <summary>
		/// Gives a piece's door the name its hover text shows, when it's a door
		/// </summary>
		/// <param name="gameObject">The piece</param>
		/// <param name="name">The name</param>
		/// <returns>The door's name before, or null when it's not a door</returns>
		public static string Rename(GameObject gameObject, string name)
		{
			Door door = gameObject.GetComponent<Door>();
			if (door == null)
			{
				return(null);
			}
			string before = door.m_name;
			door.m_name = name;
			return(before);
		}

		/// <summary>
		/// Puts the piece back as the game made it and takes this off it, finding its meshes again for pushing out (see
		/// PieceDepth.Reshaped)
		/// </summary>
		public void Undress()
		{
			PieceDepth.Reshaping(gameObject);
			// A curved floor is cut from the meshes laid with planks, so the cut is undone first
			if (curveChanges != null)
			{
				Restore(curveChanges.Swapped);
			}
			Restore(swapped);
			RemoveParts(added);
			if (curveChanges != null)
			{
				RemoveParts(curveChanges.Added);
				CurvedWall.Unshape(gameObject, curveChanges);
				curveChanges = null;
			}
			Piece piece = GetComponent<Piece>();
			if (piece != null && oldResources != null)
			{
				piece.m_name = oldName;
				piece.m_resources = oldResources;
			}
			if (oldDoorName != null)
			{
				Rename(gameObject, oldDoorName);
			}
			All.Remove(this);
			Destroy(this);
			PieceDepth.Reshaped(gameObject);
		}

		/// <summary>
		/// Puts back each renderer dressed - shown again when it was hidden, with its materials and mesh before - and each
		/// LOD group's levels
		/// </summary>
		/// <param name="entries">The renderers dressed, emptied</param>
		private static void Restore(List<Swapped> entries)
		{
			foreach (Swapped entry in entries)
			{
				if (entry.Group != null && entry.Lods != null)
				{
					entry.Group.SetLODs(entry.Lods);
				}
				if (entry.Renderer != null)
				{
					if (entry.Hidden)
					{
						entry.Renderer.enabled = true;
					}
					else
					{
						entry.Renderer.sharedMaterials = entry.Materials;
					}
				}
				if (entry.Filter != null && entry.Mesh != null)
				{
					entry.Filter.sharedMesh = entry.Mesh;
				}
			}
			entries.Clear();
		}

		/// <summary>
		/// Removes the parts added to a piece - taken off it first, so the colliders its support is worked out from no
		/// longer include theirs before they're gone at the end of the frame
		/// </summary>
		/// <param name="parts">The parts added, emptied</param>
		private static void RemoveParts(List<GameObject> parts)
		{
			foreach (GameObject part in parts)
			{
				if (part != null)
				{
					part.SetActive(false);
					part.transform.SetParent(null, false);
					Destroy(part);
				}
			}
			parts.Clear();
		}

		/// <summary>
		/// Forgets the piece as it's unloaded
		/// </summary>
		private void OnDestroy()
		{
			All.Remove(this);
		}

		/// <summary>
		/// Swaps every wood material in a piece's renderers for another, and the mesh of each such renderer for a copy with
		/// planks laid along it where the mesh can be read - its inactive parts included, what it shows worn and broken
		/// and the fragments it breaks into
		/// </summary>
		/// <param name="gameObject">The piece</param>
		/// <param name="material">The material its wood takes</param>
		/// <param name="before">Gets each swapped renderer with its materials and mesh before, or null to keep none</param>
		public static void Swap(GameObject gameObject, Material material, List<Swapped> before)
		{
			Swap(gameObject, gameObject.transform, Vector3.one, material, before);
		}

		/// <summary>
		/// Swaps every wood material in a part of a piece's renderers for another, and the mesh of each such renderer for a
		/// copy with planks laid along it at the scale it's drawn at in the piece - for a part like a beam's look, whose
		/// own transform stretches its mesh to the beam's length
		/// </summary>
		/// <param name="gameObject">The part</param>
		/// <param name="root">The piece</param>
		/// <param name="stretch">How many times longer than drawn each mesh is along each of its axes where it's shown,
		/// for a mesh shown stretched (see CurvedBeam)</param>
		/// <param name="material">The material its wood takes</param>
		/// <param name="before">Gets each swapped renderer with its materials and mesh before, or null to keep none</param>
		public static void Swap(GameObject gameObject, Transform root, Vector3 stretch, Material material, List<Swapped> before)
		{
			foreach (MeshRenderer renderer in gameObject.GetComponentsInChildren<MeshRenderer>(true))
			{
				Material[] materials = renderer.sharedMaterials;
				Material[] changed = null;
				for (int i = 0; i < materials.Length; i++)
				{
					if (materials[i] != null && materials[i].shader != null && materials[i].shader.name == PieceShader)
					{
						if (changed == null)
						{
							changed = (Material[])materials.Clone();
						}
						changed[i] = material;
					}
				}
				if (changed == null)
				{
					continue;
				}
				MeshFilter filter = renderer.GetComponent<MeshFilter>();
				Mesh mesh = ((filter != null) ? filter.sharedMesh : null);
				before?.Add(new Swapped { Renderer = renderer, Materials = materials, Filter = filter, Mesh = mesh });
				renderer.sharedMaterials = changed;
				Mesh planks = PlankMesh(mesh, Vector3.Scale(ScaleUnder(renderer.transform, root), stretch));
				if (planks != null)
				{
					filter.sharedMesh = planks;
				}
			}
		}

		/// <summary>
		/// Shows a Dvergr piece's own parts on a game piece built the same way, like the Dvergr wood floor on the wood
		/// floor 2x2 - for each of the game piece's looks, new, worn and broken, its wood is hidden and the Dvergr piece's
		/// parts for that look are added beside it, where they sit in the Dvergr piece
		/// </summary>
		/// <param name="gameObject">The game piece</param>
		/// <param name="model">The Dvergr piece</param>
		/// <param name="before">Gets each hidden renderer, or null to keep none</param>
		/// <param name="parts">Gets each part added, or null to keep none</param>
		public static void Remodel(GameObject gameObject, GameObject model, List<Swapped> before, List<GameObject> parts)
		{
			WearNTear wear = gameObject.GetComponent<WearNTear>();
			WearNTear modelWear = model.GetComponent<WearNTear>();
			if (wear == null || modelWear == null)
			{
				return;
			}
			RemodelLook(wear.m_new, modelWear.m_new, before, parts);
			RemodelLook(wear.m_worn, modelWear.m_worn, before, parts);
			RemodelLook(wear.m_broken, modelWear.m_broken, before, parts);
		}

		/// <summary>
		/// Gives a game piece's new look its worn look's materials - the Dvergr towns' corner stair is the Dvergr spiral
		/// staircase in its worn wood - each renderer of the new look taking those of the renderer at the same place in
		/// the worn look
		/// </summary>
		/// <param name="gameObject">The game piece</param>
		/// <param name="before">Gets each changed renderer with its materials before, or null to keep none</param>
		public static void Weather(GameObject gameObject, List<Swapped> before)
		{
			WearNTear wear = gameObject.GetComponent<WearNTear>();
			if (wear == null || wear.m_new == null || wear.m_worn == null)
			{
				return;
			}
			Transform newLook = wear.m_new.transform;
			foreach (MeshRenderer renderer in newLook.GetComponentsInChildren<MeshRenderer>(true))
			{
				Transform worn = wear.m_worn.transform.Find(PathUnder(renderer.transform, newLook));
				MeshRenderer wornRenderer = ((worn != null) ? worn.GetComponent<MeshRenderer>() : null);
				if (wornRenderer == null)
				{
					continue;
				}
				before?.Add(new Swapped { Renderer = renderer, Materials = renderer.sharedMaterials });
				renderer.sharedMaterials = wornRenderer.sharedMaterials;
			}
		}

		/// <summary>
		/// The path from a transform down to one of its children, as Transform.Find takes it
		/// </summary>
		/// <param name="part">The child</param>
		/// <param name="root">The transform it's under</param>
		/// <returns>The names of the transforms from below the root down to the child, joined by /</returns>
		private static string PathUnder(Transform part, Transform root)
		{
			string path = part.name;
			for (Transform parent = part.parent; parent != null && parent != root; parent = parent.parent)
			{
				path = parent.name + "/" + path;
			}
			return(path);
		}

		/// <summary>
		/// Hides the wood of one of a game piece's looks and adds the Dvergr piece's parts for it - those it shows, each
		/// with a renderer
		/// </summary>
		/// <param name="look">The game piece's look</param>
		/// <param name="modelLook">The Dvergr piece's look</param>
		/// <param name="before">Gets each hidden renderer, or null to keep none</param>
		/// <param name="parts">Gets each part added, or null to keep none</param>
		private static void RemodelLook(GameObject look, GameObject modelLook, List<Swapped> before, List<GameObject> parts)
		{
			if (look == null || modelLook == null)
			{
				return;
			}
			foreach (MeshRenderer renderer in look.GetComponentsInChildren<MeshRenderer>(true))
			{
				if (!renderer.enabled || !IsWood(renderer.sharedMaterials))
				{
					continue;
				}
				renderer.enabled = false;
				before?.Add(new Swapped { Renderer = renderer, Hidden = true });
			}
			foreach (Transform child in modelLook.transform)
			{
				if (!child.gameObject.activeSelf || child.GetComponent<MeshRenderer>() == null)
				{
					continue;
				}
				GameObject part = Object.Instantiate(child.gameObject, look.transform, false);
				part.name = child.name;
				parts?.Add(part);
			}
		}

		/// <summary>
		/// Whether any of a renderer's materials is wood - on the game's building piece shader
		/// </summary>
		/// <param name="materials">The renderer's materials</param>
		/// <returns>True when it draws wood</returns>
		internal static bool IsWood(Material[] materials)
		{
			foreach (Material material in materials)
			{
				if (material != null && material.shader != null && material.shader.name == PieceShader)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Gets the copy of a mesh with planks laid along it at a scale, making it the first time
		/// </summary>
		/// <param name="mesh">The game's mesh</param>
		/// <param name="scale">The scale it's drawn at</param>
		/// <returns>The copy, or null when there's no plank to lay or the mesh can't be read</returns>
		private static Mesh PlankMesh(Mesh mesh, Vector3 scale)
		{
			if (Plank == null || mesh == null || unreadable.Contains(mesh.GetInstanceID()))
			{
				return(null);
			}
			string key = mesh.GetInstanceID() + " " + scale.x.ToString("F3") + " " + scale.y.ToString("F3") + " " + scale.z.ToString("F3");
			if (plankMeshes.TryGetValue(key, out Mesh made) && made != null)
			{
				return(made);
			}
			Mesh copy = (mesh.isReadable ? CopyReadable(mesh, scale) : CopyFromCard(mesh, scale));
			if (copy == null)
			{
				unreadable.Add(mesh.GetInstanceID());
				return(null);
			}
			copy.RecalculateTangents();
			plankMeshes[key] = copy;
			return(copy);
		}

		/// <summary>
		/// Copies a mesh the game can read, with planks laid along it
		/// </summary>
		/// <param name="mesh">The game's mesh</param>
		/// <param name="scale">The scale it's drawn at</param>
		/// <returns>The copy, or null when it has no vertices or normals</returns>
		private static Mesh CopyReadable(Mesh mesh, Vector3 scale)
		{
			Vector3[] vertices = mesh.vertices;
			Vector3[] normals = mesh.normals;
			if (vertices.Length == 0 || normals.Length != vertices.Length)
			{
				return(null);
			}
			Mesh copy = Object.Instantiate(mesh);
			copy.name = mesh.name + "_planks";
			copy.uv = PlankMapping.Map(vertices, normals, mesh.triangles, scale, Plank);
			return(copy);
		}

		/// <summary>
		/// Builds a copy of a mesh the game keeps only on the graphics card, read back from there (see MeshReader), with
		/// planks laid along it
		/// </summary>
		/// <param name="mesh">The game's mesh</param>
		/// <param name="scale">The scale it's drawn at</param>
		/// <returns>The copy, or null when it couldn't be read</returns>
		private static Mesh CopyFromCard(Mesh mesh, Vector3 scale)
		{
			MeshReader.Read read = MeshReader.From(mesh);
			if (read == null)
			{
				return(null);
			}
			List<int> all = new List<int>();
			foreach (int[] part in read.Parts)
			{
				all.AddRange(part);
			}
			Mesh copy = new Mesh();
			copy.name = mesh.name + "_planks";
			copy.indexFormat = ((read.Positions.Length > 65535) ? IndexFormat.UInt32 : IndexFormat.UInt16);
			copy.vertices = read.Positions;
			copy.normals = read.Normals;
			if (read.Colors != null)
			{
				copy.colors32 = read.Colors;
			}
			copy.uv = PlankMapping.Map(read.Positions, read.Normals, all.ToArray(), scale, Plank);
			copy.subMeshCount = read.Parts.Length;
			for (int part = 0; part < read.Parts.Length; part++)
			{
				copy.SetTriangles(read.Parts[part], part, false);
			}
			copy.bounds = mesh.bounds;
			return(copy);
		}

		/// <summary>
		/// Works out the scale a part of a piece is drawn at within the piece - its own and its parents' up to the piece
		/// </summary>
		/// <param name="part">The part</param>
		/// <param name="root">The piece</param>
		/// <returns>The scale</returns>
		private static Vector3 ScaleUnder(Transform part, Transform root)
		{
			Vector3 scale = Vector3.one;
			for (Transform at = part; at != null && at != root; at = at.parent)
			{
				scale = Vector3.Scale(scale, at.localScale);
			}
			return(scale);
		}
	}
}
