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
		/// A renderer that was dressed - its materials and mesh before, or whether it was hidden - or an LOD group with its levels before (see FarDetail)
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
		/// The renderers dressed, what shaping it as a curved wall or floor, a spiral staircase base or a Dvergr Town
		/// piece or adding a gate's metal bands changed, the piece's name and cost before, and the name its door shows before when it's a door
		/// </summary>
		private readonly List<Swapped> swapped = new List<Swapped>();
		private CurvedWall.Changes curveChanges;
		private string oldName;
		private Piece.Requirement[] oldResources;
		private string oldDoorName;

		/// <summary>
		/// The hit points it was given, how many times the game piece's they are or 0 when it keeps those, and the material
		/// that set its support strength before, or null when it keeps it
		/// </summary>
		private float givenHealth;
		private float healthScale;
		private WearNTear.MaterialType? oldSupport;

		/// <summary>
		/// Dresses the piece it's on - as half of a curved wall when it's one, cut along the curve when it's a curved floor,
		/// in its worn look's wood when it's weathered, shaped as a spiral staircase base when it's one, under black
		/// marble slabs when it's a roof, or its own parts in the Dvergr material, in full detail far off (see FarDetail) -
		/// a spiral staircase base shows its full detail at every distance already
		/// </summary>
		/// <param name="material">The Dvergr material its wood takes, or null for a curved wall or floor that keeps the
		/// game's wood</param>
		/// <param name="hexagonal">Whether it's the hexagonal gate, which has its own look (see HexagonalGate)</param>
		/// <param name="shipLadder">Whether it's a ship ladder (see ShipLadder)</param>
		/// <param name="weathered">Whether its new look shows its worn look's wood (see Weather)</param>
		/// <param name="spiralBase">For a spiral staircase base, +1 for the left and -1 for the right (see
		/// SpiralBase), and 0 for any other piece</param>
		/// <param name="curve">The half of a curved wall it shows (see CurvedWall), or null when it's not one</param>
		/// <param name="floorSide">For a curved floor, +1 for the convex floor and -1 for the concave floor (see
		/// CurvedFloor), and 0 for any other piece</param>
		/// <param name="floorTurned">Whether a curved floor's planks are turned to run across the other way</param>
		/// <param name="bands">The metal of the bands along its beams (see GateBands), or null when it has none</param>
		/// <param name="townShape">The shape it has as a Dvergr Town piece (see TownWood), or null to keep its own</param>
		/// <param name="roof">The roof it's shown as (see DvergrRoof), or null when it's not one</param>
		/// <param name="name">The Dvergr piece's name</param>
		/// <param name="resources">The Dvergr piece's cost</param>
		public void Dress(Material material, bool hexagonal, bool shipLadder, bool weathered, int spiralBase, CurvedWall.Part curve, int floorSide, bool floorTurned, GateBands.Metals bands, TownShapes.Shape townShape, RoofShapes.Roof roof, string name,Piece.Requirement[] resources)
		{
			CurvedWall.Changes changes = new CurvedWall.Changes();
			if (curve != null && CurvedWall.Shape(gameObject, curve, material, changes))
			{
				curveChanges = changes;
			}
			else if (floorSide != 0)
			{
				if (material != null)
				{
					Swap(gameObject, material, swapped);
					FarDetail.Keep(gameObject, swapped);
				}
				if (CurvedFloor.Cut(gameObject, floorSide, floorTurned, changes))
				{
					curveChanges = changes;
				}
			}
			else if (weathered || spiralBase != 0)
			{
				if (weathered)
				{
					Weather(gameObject, swapped);
				}
				if (spiralBase != 0 && SpiralBase.Shape(gameObject, spiralBase, changes))
				{
					curveChanges = changes;
				}
				else
				{
					FarDetail.Keep(gameObject, swapped);
				}
			}
			else if (hexagonal)
			{
				HexagonalGate.Dress(gameObject, swapped);
			}
			else if (shipLadder)
			{
				Swap(gameObject, material, swapped);
				ShipLadder.Shape(gameObject, name, changes);
				curveChanges = changes;
			}
			else if (roof != null && DvergrRoof.Shape(gameObject, roof, material, swapped))
			{
				FarDetail.Keep(gameObject, swapped);
			}
			else
			{
				Swap(gameObject, material, swapped);
				if (townShape != null && TownWood.Shape(gameObject, townShape, changes))
				{
					curveChanges = changes;
				}
				else
				{
					FarDetail.Keep(gameObject, swapped);
				}
				if (bands != null && GateBands.Add(gameObject, bands, changes))
				{
					curveChanges = changes;
				}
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
		/// Weathers the wood of the dressed piece's worn and broken looks (see WornWood)
		/// </summary>
		public void ShowWorn()
		{
			// What shaping the piece changed is put back first (see Undress), so this goes with it, or putting this back
			// after would leave the shaped parts in the Dvergr wood
			WornWood.Show(gameObject, ((curveChanges != null) ? curveChanges.Swapped : swapped));
		}

		/// <summary>
		/// Gives the piece its own hit points and support strength
		/// </summary>
		/// <remarks>
		/// The game adds the world level's share to a piece's hit points as it wakes, which may be before or after this, so
		/// they're scaled by how many times the game piece's they are, which comes out the same either way
		/// </remarks>
		/// <param name="gameHealth">The hit points of the game's prefab</param>
		/// <param name="health">The hit points it has in place of those, or 0 to keep them</param>
		/// <param name="support">The material that sets its support strength, or null to keep the game piece's</param>
		public void Strengthen(float gameHealth, float health, WearNTear.MaterialType? support)
		{
			WearNTear wear = GetComponent<WearNTear>();
			if (wear == null || (health <= 0f && support == null))
			{
				return;
			}
			if (health > 0f && gameHealth > 0f)
			{
				healthScale = health / gameHealth;
				wear.m_health *= healthScale;
				givenHealth = wear.m_health;
			}
			if (support != null)
			{
				oldSupport = wear.m_materialType;
				wear.m_materialType = support.Value;
			}
			RefreshWear(wear);
		}

		/// <summary>
		/// Puts back the hit points and support strength the piece had before, leaving hit points something else has set
		/// since
		/// </summary>
		private void Weaken()
		{
			WearNTear wear = GetComponent<WearNTear>();
			if (wear == null || (healthScale <= 0f && oldSupport == null))
			{
				return;
			}
			if (healthScale > 0f && wear.m_health == givenHealth)
			{
				wear.m_health /= healthScale;
			}
			if (oldSupport != null)
			{
				wear.m_materialType = oldSupport.Value;
			}
			healthScale = 0f;
			oldSupport = null;
			RefreshWear(wear);
		}

		/// <summary>
		/// Has a piece that has already woken work out how worn it is and its support again, starting from its full support
		/// as the game does when it wakes
		/// </summary>
		/// <param name="wear">The piece's wear</param>
		private static void RefreshWear(WearNTear wear)
		{
			if (wear.m_nview == null || !wear.m_nview.IsValid() || wear.m_health <= 0f)
			{
				return;
			}
			wear.m_healthPercentage = Mathf.Clamp01(wear.m_nview.GetZDO().GetFloat(ZDOVars.s_health, wear.m_health) / wear.m_health);
			wear.m_support = wear.GetMaxSupport();
			wear.ClearCachedSupport();
			wear.UpdateVisual(false);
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
			Weaken();
			All.Remove(this);
			Destroy(this);
			PieceDepth.Reshaped(gameObject);
		}

		/// <summary>
		/// Puts back each renderer dressed - shown again when it was hidden, with its materials and mesh before - and each
		/// LOD group's levels, the last changed first, so one changed twice ends as it was before both
		/// </summary>
		/// <param name="entries">The renderers dressed, emptied</param>
		internal static void Restore(List<Swapped> entries)
		{
			for (int i = entries.Count - 1; i >= 0; i--)
			{
				Swapped entry = entries[i];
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
		/// Swaps every wood material in a piece's renderers for another whose texture is laid out the same, keeping its
		/// meshes - its inactive parts included
		/// </summary>
		/// <param name="gameObject">The piece</param>
		/// <param name="material">The material its wood takes</param>
		/// <param name="replaces">The only material swapped, or null to swap every wood material</param>
		/// <param name="before">Gets each changed renderer with its materials before, or null to keep none</param>
		public static void Recolor(GameObject gameObject, Material material, Material replaces, List<Swapped> before)
		{
			foreach (MeshRenderer renderer in gameObject.GetComponentsInChildren<MeshRenderer>(true))
			{
				Material[] materials = renderer.sharedMaterials;
				Material[] changed = null;
				for (int i = 0; i < materials.Length; i++)
				{
					if ((replaces != null) ? (materials[i] == replaces) : IsWood(new[] { materials[i] }))
					{
						if (changed == null)
						{
							changed = (Material[])materials.Clone();
						}
						changed[i] = material;
					}
				}
				if (changed != null)
				{
					before?.Add(new Swapped { Renderer = renderer, Materials = materials });
					renderer.sharedMaterials = changed;
				}
			}
		}

		/// <summary>
		/// Gives a game piece's new look its worn look's materials - the Dvergr towns' corner stair is the Dvergr spiral
		/// staircase in its worn wood - each renderer of the new look taking those of the renderer at the same place in
		/// the worn look, and fills its metal's patina (see SpiralMetal)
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
			SpiralMetal.Fill(gameObject, before);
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
