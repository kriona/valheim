using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Runs metal bands like the Dvergr spiral staircase's along the Dvergr gates' post, cross beams and end beam, on the
	/// front and the back - bronze on the Dvergr Town Gate and light teal on the Dvergr Wood Gate, like the bands of the
	/// spiral staircases in their wood
	/// </summary>
	/// <remarks>
	/// The door's bands sit under its mesh, so they swing with it. The post's sit under its new and worn looks, so a
	/// worn post shows the staircase's worn metal
	/// </remarks>
	internal static class GateBands
	{
		/// <summary>
		/// The staircase the metal is from, and its metal new and worn
		/// </summary>
		private const string MetalPrefab = "piece_dvergr_spiralstair";
		private const string MetalName = "dvergr_metal_furnmiture";
		private const string WornMetalName = "dvergr_metal_furnmiture_worn";

		/// <summary>
		/// The game's chest that's the Large Dvergr Chest
		/// </summary>
		internal const string ChestPrefab = "TreasureChest_dvergrtown";

		/// <summary>
		/// The Dvergr Wood Gate's teal, the color of the dark spiral staircase's band. It's painted on, since the shader
		/// lays the staircase's own patina only in patches on upright faces, which most of a gate's are, whatever its
		/// texture, and shaded by the metal's marks (see MetalMarks) around this color
		/// </summary>
		private static readonly Color Teal = new Color(0.4f, 0.59f, 0.54f);

		/// <summary>
		/// Where the gate's prefab has the door's mesh, and the name each band's object gets
		/// </summary>
		private const string DoorMesh = "door/plank (1)";
		private const string BandName = "metal band";

		/// <summary>
		/// A band's shape in meters, narrowed from the staircase's to fit the gate's beams - its width, how wide the raised
		/// rim along each edge is, how far the rims and the plate between them stand out from the wood, how far the band
		/// reaches into the wood, whose edges are rounded, and how many flat faces a rim's curve is made of
		/// </summary>
		internal const float Width = 0.16f;
		internal const float RimWidth = 0.04f;
		internal const float RimHeight = 0.02f;
		internal const float PlateHeight = 0.006f;
		internal const float Sunk = 0.005f;
		private const int RimFaces = 8;

		/// <summary>
		/// How much of the metal's texture a meter of the staircase's band takes
		/// </summary>
		private const float UvPerMeter = 0.261f;

		/// <summary>
		/// The bronze's color in the icons, which are drawn without the surroundings it reflects in game - the near black
		/// brown it has in the game's own icons
		/// </summary>
		private static readonly Color IconMetal = new Color(0.5f, 0.38f, 0.3f);

		/// <summary>
		/// A band - where its middle starts and ends on the wood's face, and which way the face looks
		/// </summary>
		internal struct Strip
		{
			public Vector3 From;
			public Vector3 To;
			public Vector3 Out;
		}

		/// <summary>
		/// The vertices and triangles of a mesh being built, the rims' apart from the plates' between them
		/// </summary>
		internal class Shape
		{
			public readonly List<Vector3> Positions = new List<Vector3>();
			public readonly List<Vector3> Normals = new List<Vector3>();
			public readonly List<Vector2> Uvs = new List<Vector2>();
			public readonly List<int> Rims = new List<int>();
			public readonly List<int> Plates = new List<int>();
		}

		/// <summary>
		/// The metal a gate's bands take, new, worn and in its icon - each the rims' and then the plates'
		/// </summary>
		internal class Metals
		{
			public Material[] New;
			public Material[] Worn;
			public Material[] Icon;
		}

		/// <summary>
		/// The Dvergr Wood Gate's metal and the Dvergr Town Gate's, null when missing, and the door's and the post's bands,
		/// shared by every gate
		/// </summary>
		private static Metals dark;
		private static Metals town;
		private static Mesh doorBands;
		private static Mesh postBands;

		/// <summary>
		/// The Dvergr Wood Gate's teal, the rims' and then the darker one between them, or null when its metal is missing
		/// </summary>
		public static Material[] PaintedTeal => dark?.New;

		/// <summary>
		/// The Large Dvergr Chest's metal, whole and in the pieces it breaks into, which the teal is painted over (see
		/// PaintChest)
		/// </summary>
		private static readonly List<Material> chestMetals = new List<Material>();

		/// <summary>
		/// Finds the staircase's metal and makes each gate's from it, and the bands, the first time
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		public static void Find(ZNetScene scene)
		{
			if (doorBands != null)
			{
				return;
			}
			Material metal = DvergrPieces.FindMaterial(scene, MetalPrefab, MetalName);
			if (metal != null)
			{
				Material worn = DvergrPieces.FindMaterial(scene, MetalPrefab, WornMetalName);
				Material still = SpiralMetal.Still(metal);
				Material wornStill = ((worn != null) ? SpiralMetal.Still(worn) : still);
				Material icon = MakeFlat(still, IconMetal);
				town = new Metals { New = new[] { still, still }, Worn = new[] { wornStill, wornStill }, Icon = new[] { icon, icon } };
				Texture2D marks = MetalMarks.Make(metal, "dvergr_teal_marks", (byte)(MetalMarks.Darkest * 255f), 255, out float average);
				Material teal = MakeFlat(still, new Color(Teal.r / average, Teal.g / average, Teal.b / average));
				teal.name = "dvergr_gate_teal";
				teal.mainTexture = marks;
				Material[] painted = new[] { teal, InnerMetal.Darker(teal) };
				dark = new Metals { New = painted, Worn = painted, Icon = painted };
			}
			else
			{
				Plugin.Log.LogWarning("The Dvergr gates get no metal bands - " + MetalPrefab + " has no " + MetalName);
			}
			foreach (string name in new[] { WornMetalName, MetalName })
			{
				Material chestMetal = DvergrPieces.FindMaterial(scene, ChestPrefab, name);
				if (chestMetal != null)
				{
					chestMetals.Add(chestMetal);
				}
				else
				{
					Plugin.Log.LogWarning("Some of the Large Dvergr Chest's metal keeps the gaps in its teal - " + ChestPrefab + " has no " + name);
				}
			}
			doorBands = MakeMesh("dvergr_gate_door_bands", DoorStrips());
			postBands = MakeMesh("dvergr_gate_post_bands", PostStrips());
		}

		/// <summary>
		/// Paints the Large Dvergr Chest's metal the Dvergr Wood Gate's teal, darker between its rims, since the game's
		/// patina leaves black gaps on its upright faces
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="before">Gets each changed renderer with its materials and mesh before, or null to keep none</param>
		public static void PaintChest(GameObject chest, List<DvergrSkin.Swapped> before)
		{
			if (dark == null)
			{
				return;
			}
			foreach (Material metal in chestMetals)
			{
				InnerMetal.Recolor(chest, metal, dark.New[0], dark.New[1], before);
			}
		}

		/// <summary>
		/// Copies a metal in a flat color, reflecting nothing
		/// </summary>
		/// <param name="metal">The metal</param>
		/// <param name="color">The color</param>
		/// <returns>The copy</returns>
		internal static Material MakeFlat(Material metal, Color color)
		{
			Material flat = new Material(metal);
			flat.SetFloat("_Metallic", 0f);
			flat.SetFloat("_MetalGloss", 0f);
			flat.SetFloat("_MossAlpha", 0f);
			flat.SetColor("_Color", color);
			return(flat);
		}

		/// <summary>
		/// The metal a piece's bands take
		/// </summary>
		/// <param name="kind">The piece</param>
		/// <returns>The metal, or null when it has no bands or their metal is missing</returns>
		public static Metals MetalsOf(DvergrPieces.Kind kind)
		{
			if (!kind.Bands)
			{
				return(null);
			}
			return(kind.Town ? town : dark);
		}

		/// <summary>
		/// Adds the bands to one of the game's wood gates, hidden from far off along with the rest of the gate
		/// </summary>
		/// <param name="gate">The gate</param>
		/// <param name="metals">Their metal</param>
		/// <param name="changes">Gets what was changed, or null to keep none</param>
		/// <returns>True when any band was added</returns>
		public static bool Add(GameObject gate, Metals metals, CurvedWall.Changes changes)
		{
			List<Renderer> added = new List<Renderer>();
			AddBands(gate.transform.Find(DoorMesh), doorBands, metals.New, added, changes);
			WearNTear wear = gate.GetComponent<WearNTear>();
			if (wear != null)
			{
				AddBands(((wear.m_new != null) ? wear.m_new.transform : null), postBands, metals.New, added, changes);
				if (wear.m_worn != wear.m_new)
				{
					AddBands(((wear.m_worn != null) ? wear.m_worn.transform : null), postBands, metals.Worn, added, changes);
				}
				if (wear.m_broken != wear.m_new && wear.m_broken != wear.m_worn)
				{
					AddBands(((wear.m_broken != null) ? wear.m_broken.transform : null), postBands, metals.Worn, added, changes);
				}
			}
			if (added.Count == 0)
			{
				return(false);
			}
			LODGroup group = gate.GetComponent<LODGroup>();
			if (group != null && group.lodCount > 0)
			{
				LOD[] before = group.GetLODs();
				LOD[] lods = (LOD[])before.Clone();
				List<Renderer> shown = new List<Renderer>(lods[0].renderers);
				shown.AddRange(added);
				lods[0].renderers = shown.ToArray();
				changes?.Swapped.Add(new DvergrSkin.Swapped { Group = group, Lods = before });
				group.SetLODs(lods);
			}
			CurvedWall.RefreshRenderers(gate);
			return(true);
		}

		/// <summary>
		/// Draws a gate's icon from its model, with its bands in their metal's flat color for the icon
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="gate">The gate's copy, with its bands</param>
		/// <param name="metals">Their metal, or null when it has none</param>
		/// <returns>The icon, or null when the gate has no bands or it couldn't be drawn</returns>
		public static Sprite DrawIcon(ZNetScene scene, GameObject gate, Metals metals)
		{
			if (metals == null)
			{
				return(null);
			}
			List<DvergrSkin.Swapped> before = new List<DvergrSkin.Swapped>();
			foreach (MeshRenderer renderer in gate.GetComponentsInChildren<MeshRenderer>(true))
			{
				if (renderer.name == BandName)
				{
					before.Add(new DvergrSkin.Swapped { Renderer = renderer, Materials = renderer.sharedMaterials });
					renderer.sharedMaterials = metals.Icon;
				}
			}
			Sprite icon = DvergrProps.DrawIcon(scene, gate, false);
			DvergrSkin.Restore(before);
			return(icon);
		}

		/// <summary>
		/// Adds bands under a part of a gate, on the layer of the wood they're on
		/// </summary>
		/// <param name="parent">The part, or null when the gate has none</param>
		/// <param name="bands">The bands' mesh</param>
		/// <param name="metal">The rims' metal and the plates'</param>
		/// <param name="added">Gets their renderer</param>
		/// <param name="changes">Gets their object, or null to keep none</param>
		private static void AddBands(Transform parent, Mesh bands, Material[] metal, List<Renderer> added, CurvedWall.Changes changes)
		{
			if (parent == null)
			{
				return;
			}
			MeshRenderer wood = parent.GetComponentInChildren<MeshRenderer>(true);
			GameObject holder = new GameObject(BandName);
			holder.layer = ((wood != null) ? wood.gameObject.layer : parent.gameObject.layer);
			holder.transform.SetParent(parent, false);
			holder.AddComponent<MeshFilter>().sharedMesh = bands;
			MeshRenderer renderer = holder.AddComponent<MeshRenderer>();
			renderer.sharedMaterials = metal;
			added.Add(renderer);
			changes?.Added.Add(holder);
		}

		/// <summary>
		/// Lists the door's bands, in its mesh's space - along the end beam, and along each cross beam from under the end
		/// beam's band to inside the post
		/// </summary>
		/// <returns>The bands</returns>
		internal static List<Strip> DoorStrips()
		{
			List<Strip> strips = new List<Strip>();
			foreach (float side in new[] { 1f, -1f })
			{
				Vector3 face = new Vector3(0f, 0f, side);
				strips.Add(new Strip { From = new Vector3(-1.554f, -0.99f, 0.09f * side), To = new Vector3(-1.554f, 1.99f, 0.09f * side), Out = face });
				foreach (float height in new[] { -0.901f, 0.485f, 1.874f })
				{
					strips.Add(new Strip { From = new Vector3(-1.5f, height, 0.085f * side), To = new Vector3(0.02f, height, 0.085f * side), Out = face });
				}
			}
			return(strips);
		}

		/// <summary>
		/// Lists the post's bands, in the gate's space
		/// </summary>
		/// <returns>The bands</returns>
		internal static List<Strip> PostStrips()
		{
			List<Strip> strips = new List<Strip>();
			foreach (float side in new[] { 1f, -1f })
			{
				strips.Add(new Strip { From = new Vector3(0.85f, -0.99f, 0.25f * side), To = new Vector3(0.85f, 1.99f, 0.25f * side), Out = new Vector3(0f, 0f, side) });
			}
			return(strips);
		}

		/// <summary>
		/// Makes a mesh of bands
		/// </summary>
		/// <param name="name">Its name</param>
		/// <param name="strips">The bands</param>
		/// <returns>The mesh</returns>
		private static Mesh MakeMesh(string name, List<Strip> strips)
		{
			Shape shape = Build(strips);
			Mesh mesh = new Mesh();
			mesh.name = name;
			mesh.SetVertices(shape.Positions);
			mesh.SetNormals(shape.Normals);
			mesh.SetUVs(0, shape.Uvs);
			mesh.subMeshCount = 2;
			mesh.SetTriangles(shape.Rims, 0);
			mesh.SetTriangles(shape.Plates, 1);
			mesh.RecalculateBounds();
			mesh.RecalculateTangents();
			return(mesh);
		}

		/// <summary>
		/// Builds bands, each a plate with a rounded rim along both edges, closed at its ends and open where it meets the
		/// wood
		/// </summary>
		/// <param name="strips">The bands</param>
		/// <returns>Their vertices and triangles</returns>
		internal static Shape Build(List<Strip> strips)
		{
			// Half of a band's outline, from its edge to its middle, and which way it faces at each point - how far across
			// and how far out from the wood. The rim is half an ellipse, up to where it comes down to the plate
			float edge = Width * 0.5f;
			float half = RimWidth * 0.5f;
			List<Vector2> outline = new List<Vector2> { new Vector2(-edge, -Sunk) };
			List<Vector2> facing = new List<Vector2> { new Vector2(-1f, 0f) };
			float end = Mathf.PI - Mathf.Asin(PlateHeight / RimHeight);
			for (int i = 0; i <= RimFaces; i++)
			{
				float angle = end * i / RimFaces;
				outline.Add(new Vector2(half - edge - half * Mathf.Cos(angle), RimHeight * Mathf.Sin(angle)));
				facing.Add(new Vector2(-Mathf.Cos(angle) / half, Mathf.Sin(angle) / RimHeight).normalized);
			}
			int plate = outline.Count - 1;
			for (int i = plate; i >= 0; i--)
			{
				outline.Add(new Vector2(-outline[i].x, outline[i].y));
				facing.Add(new Vector2(-facing[i].x, facing[i].y));
			}
			Shape shape = new Shape();
			foreach (Strip strip in strips)
			{
				Vector3 along = (strip.To - strip.From).normalized;
				Vector3 across = Vector3.Cross(along, strip.Out);
				for (int i = 0; i + 1 < outline.Count; i++)
				{
					Vector2 a = outline[i];
					Vector2 b = outline[i + 1];
					Vector3 left = across * a.x + strip.Out * a.y;
					Vector3 right = across * b.x + strip.Out * b.y;
					Vector3 leftNormal = ((i == plate) ? strip.Out : (across * facing[i].x + strip.Out * facing[i].y));
					Vector3 rightNormal = ((i == plate) ? strip.Out : (across * facing[i + 1].x + strip.Out * facing[i + 1].y));
					List<int> triangles = ((i == plate) ? shape.Plates : shape.Rims);
					AddQuad(shape, triangles, new[] { strip.From + left, strip.From + right, strip.To + right, strip.To + left }, leftNormal, rightNormal, along);
					if (b.x - a.x > 0.0001f)
					{
						Vector3 leftFoot = across * a.x - strip.Out * Sunk;
						Vector3 rightFoot = across * b.x - strip.Out * Sunk;
						AddQuad(shape, triangles, new[] { strip.From + leftFoot, strip.From + rightFoot, strip.From + right, strip.From + left }, -along, -along, across);
						AddQuad(shape, triangles, new[] { strip.To + leftFoot, strip.To + rightFoot, strip.To + right, strip.To + left }, along, along, across);
					}
				}
			}
			return(shape);
		}

		/// <summary>
		/// Adds a flat four-sided face, wound to show from the side it faces
		/// </summary>
		/// <param name="shape">The mesh being built</param>
		/// <param name="triangles">The triangles it's added to</param>
		/// <param name="corners">Its corners, in order around it - left, right, right and left</param>
		/// <param name="left">The way its left corners are lit from, which on a curve differs from its right corners'</param>
		/// <param name="right">The way its right corners are lit from</param>
		/// <param name="along">The way the texture runs along it</param>
		private static void AddQuad(Shape shape, List<int> triangles, Vector3[] corners, Vector3 left, Vector3 right, Vector3 along)
		{
			int first = shape.Positions.Count;
			Vector3 normal = (left + right).normalized;
			Vector3 across = Vector3.Cross(normal, along);
			for (int i = 0; i < corners.Length; i++)
			{
				shape.Positions.Add(corners[i]);
				shape.Normals.Add((i == 0 || i == 3) ? left : right);
				shape.Uvs.Add(new Vector2(Vector3.Dot(corners[i], along), Vector3.Dot(corners[i], across)) * UvPerMeter);
			}
			bool facing = (Vector3.Dot(Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]), normal) > 0f);
			int second = (facing ? 1 : 3);
			int fourth = (facing ? 3 : 1);
			triangles.AddRange(new[] { first, first + second, first + 2, first, first + 2, first + fourth });
		}
	}
}
