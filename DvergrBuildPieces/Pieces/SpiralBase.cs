using System;
using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Shapes the game's spiral staircase as a spiral staircase base, climbed from two sides (see SpiralBaseLayout) -
	/// each look's mesh and its snow cut and laid out, the metal band taken off the spiral and kept along the straight
	/// flight, solid steps added between the spiral and the flight, its collider swapped for one of its new shape, and a
	/// snap point added at the straight flight's bottom step
	/// </summary>
	/// <remarks>
	/// Without the mod it's the game's spiral staircase. Each look shows its most detailed mesh at every distance, and
	/// the collider is the new look's - the game's less detailed mesh and its collider have no wood under the band, so
	/// they'd show a gap in the spiral's steps once the band is gone
	/// </remarks>
	internal static class SpiralBase
	{
		/// <summary>
		/// The name of the collider added in place of the staircase's own
		/// </summary>
		private const string ColliderName = "spiral base collider";

		/// <summary>
		/// The tag Piece.GetSnapPoints looks for on a piece's direct children, and the name the snap point added at the
		/// straight flight's bottom step shows, like the spiral's bottom step's
		/// </summary>
		private const string SnapPointTag = "snappoint";
		private const string SnapPointName = "$hud_snappoint_bottom $hud_snappoint_edge";

		/// <summary>
		/// How nearly straight up a corner's normal points for its face to count as a step's top, whose wood the steps
		/// between the spiral and the flight show, and how near its height is to a step's, in meters, to count as that
		/// step's
		/// </summary>
		private const float UpFacing = 0.9f;
		private const float SameHeight = 0.01f;

		/// <summary>
		/// How near two places are, in meters, to count as the same, and the least area of the bottom step's top a face
		/// is drawn for, in square meters
		/// </summary>
		private const float SamePlace = 0.0001f;
		private const float SmallestArea = 0.000001f;

		/// <summary>
		/// The shaped copies of the game's meshes, by the mesh, where it sits in the staircase, which of its parts are
		/// the band and whether the steps between the spiral and the flight are added, shared by every staircase that
		/// shows them
		/// </summary>
		private static readonly Dictionary<string, Mesh> shapedMeshes = new Dictionary<string, Mesh>();

		/// <summary>
		/// A corner of a cut triangle - where it is and which way its face looks in the staircase's space (see
		/// SpiralBaseLayout), its place in the texture and its color
		/// </summary>
		private struct Corner
		{
			public Vector3 Position;
			public Vector3 Normal;
			public Vector2 Uv;
			public Color Color;
		}

		/// <summary>
		/// The wood of a step - where it starts across the grain in the texture (see SpiralBaseLayout.WoodUv), from the
		/// spiral's step at its height so each step shows its own piece of the texture, and the color of its corners
		/// </summary>
		private struct Wood
		{
			public float Start;
			public Color Color;
		}

		/// <summary>
		/// Where a cut opens one of the staircase's treads - the edge it was cut along and the corners of what's kept that
		/// lie on it, which the cap closing it is drawn through
		/// </summary>
		private class Opening
		{
			public FloorCut.Edge Edge;
			public List<Vector3> Points = new List<Vector3>();
		}

		/// <summary>
		/// Shapes a spiral staircase as a base
		/// </summary>
		/// <param name="gameObject">The game's spiral staircase</param>
		/// <param name="hand">+1 for the left staircase, -1 for the right</param>
		/// <param name="changes">Gets what was changed, or null to keep none</param>
		/// <returns>False when its new look couldn't be shaped, changing nothing</returns>
		public static bool Shape(GameObject gameObject, int hand, CurvedWall.Changes changes)
		{
			WearNTear wear = gameObject.GetComponent<WearNTear>();
			if (wear == null || wear.m_new == null)
			{
				return(false);
			}
			Transform root = gameObject.transform;
			MeshRenderer main = Detailed(wear.m_new);
			Mesh collision = ((main != null) ? ShapedLook(root, main, hand) : null);
			if (collision == null)
			{
				return(false);
			}
			ShapeLook(root, wear.m_new, main, collision, hand, changes);
			foreach (GameObject look in new[] { wear.m_worn, wear.m_broken })
			{
				MeshRenderer detailed = ((look != null) ? Detailed(look) : null);
				Mesh shaped = ((detailed != null) ? ShapedLook(root, detailed, hand) : null);
				if (shaped != null)
				{
					ShapeLook(root, look, detailed, shaped, hand, changes);
				}
			}
			if (wear.m_snow != null)
			{
				ShapeSnow(root, wear.m_snow, hand, changes);
			}
			SwapColliders(gameObject, main.transform, collision, changes);
			AddSnapPoint(root, hand, changes);
			wear.m_colliders = null;
			CurvedWall.RefreshRenderers(gameObject);
			return(true);
		}

		/// <summary>
		/// Finds a look's most detailed mesh - the one with the most vertices of those it shows
		/// </summary>
		/// <param name="look">The look</param>
		/// <returns>Its renderer, or null when it shows none</returns>
		private static MeshRenderer Detailed(GameObject look)
		{
			MeshRenderer found = null;
			int most = 0;
			foreach (MeshRenderer renderer in look.GetComponentsInChildren<MeshRenderer>(true))
			{
				MeshFilter filter = renderer.GetComponent<MeshFilter>();
				if (!renderer.enabled || !CurvedWall.IsActiveUnder(renderer.transform, look.transform) || filter == null || filter.sharedMesh == null)
				{
					continue;
				}
				if (filter.sharedMesh.vertexCount > most)
				{
					most = filter.sharedMesh.vertexCount;
					found = renderer;
				}
			}
			return(found);
		}

		/// <summary>
		/// Shapes a look's most detailed mesh, with the steps between the spiral and the flight added
		/// </summary>
		/// <param name="root">The staircase</param>
		/// <param name="renderer">The look's most detailed renderer</param>
		/// <param name="hand">+1 for the left staircase, -1 for the right</param>
		/// <returns>The shaped mesh, or null when it couldn't be read</returns>
		private static Mesh ShapedLook(Transform root, MeshRenderer renderer, int hand)
		{
			Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
			return(Shaped(mesh, ToStair(root, renderer.transform, hand), BandParts(renderer.sharedMaterials, mesh.subMeshCount), true));
		}

		/// <summary>
		/// Gives each of a look's renderers drawn where its most detailed one is that renderer's shaped mesh, so its less
		/// detailed ones show it too
		/// </summary>
		/// <param name="root">The staircase</param>
		/// <param name="look">The look</param>
		/// <param name="main">Its most detailed renderer</param>
		/// <param name="shaped">The shaped mesh</param>
		/// <param name="hand">+1 for the left staircase, -1 for the right</param>
		/// <param name="changes">Gets each mesh before, or null to keep none</param>
		private static void ShapeLook(Transform root, GameObject look, MeshRenderer main, Mesh shaped, int hand, CurvedWall.Changes changes)
		{
			string place = CurvedFloor.MatrixKey(ToStair(root, main.transform, hand));
			foreach (MeshRenderer renderer in look.GetComponentsInChildren<MeshRenderer>(true))
			{
				MeshFilter filter = renderer.GetComponent<MeshFilter>();
				if (filter == null || filter.sharedMesh == null || CurvedFloor.MatrixKey(ToStair(root, renderer.transform, hand)) != place)
				{
					continue;
				}
				changes?.Swapped.Add(new DvergrSkin.Swapped { Filter = filter, Mesh = filter.sharedMesh });
				filter.sharedMesh = shaped;
			}
		}

		/// <summary>
		/// Shapes the staircase's snow, giving its renderer bounds that hold it
		/// </summary>
		/// <param name="root">The staircase</param>
		/// <param name="snow">The snow's renderer</param>
		/// <param name="hand">+1 for the left staircase, -1 for the right</param>
		/// <param name="changes">Gets the snow's mesh before, or null to keep none</param>
		private static void ShapeSnow(Transform root, MeshRenderer snow, int hand, CurvedWall.Changes changes)
		{
			MeshFilter filter = snow.GetComponent<MeshFilter>();
			Mesh mesh = ((filter != null) ? filter.sharedMesh : null);
			if (mesh == null)
			{
				return;
			}
			Mesh shaped = Shaped(mesh, ToStair(root, snow.transform, hand), new bool[mesh.subMeshCount], false);
			if (shaped == null)
			{
				return;
			}
			changes?.Swapped.Add(new DvergrSkin.Swapped { Filter = filter, Mesh = mesh });
			filter.sharedMesh = shaped;
			CurvedWall.FitSnowBounds(snow);
		}

		/// <summary>
		/// Turns off the staircase's mesh colliders and adds one of its new look's shaped mesh, where that mesh is drawn,
		/// on the colliders' layer
		/// </summary>
		/// <param name="gameObject">The staircase</param>
		/// <param name="place">Where the new look's shaped mesh is drawn</param>
		/// <param name="shaped">The new look's shaped mesh</param>
		/// <param name="changes">Gets the colliders turned off and the one added, or null to keep none</param>
		private static void SwapColliders(GameObject gameObject, Transform place, Mesh shaped, CurvedWall.Changes changes)
		{
			Transform root = gameObject.transform;
			int layer = gameObject.layer;
			PhysicsMaterial material = null;
			bool found = false;
			foreach (MeshCollider collider in gameObject.GetComponentsInChildren<MeshCollider>(true))
			{
				if (collider.isTrigger || !collider.enabled || collider.gameObject.name == ColliderName)
				{
					continue;
				}
				if (!found)
				{
					layer = collider.gameObject.layer;
					material = collider.sharedMaterial;
					found = true;
				}
				collider.enabled = false;
				changes?.Disabled.Add(collider);
			}
			GameObject holder = new GameObject(ColliderName);
			holder.layer = layer;
			holder.transform.SetParent(root, false);
			holder.transform.SetPositionAndRotation(place.position, place.rotation);
			Vector3 scale = place.lossyScale;
			Vector3 rootScale = root.lossyScale;
			holder.transform.localScale = new Vector3(scale.x / rootScale.x, scale.y / rootScale.y, scale.z / rootScale.z);
			MeshCollider added = holder.AddComponent<MeshCollider>();
			added.sharedMesh = shaped;
			added.sharedMaterial = material;
			changes?.Added.Add(holder);
		}

		/// <summary>
		/// Adds a snap point at the outer end of the straight flight's bottom step
		/// </summary>
		/// <param name="root">The staircase</param>
		/// <param name="hand">+1 for the left staircase, -1 for the right</param>
		/// <param name="changes">Gets the snap point, or null to keep none</param>
		private static void AddSnapPoint(Transform root, int hand, CurvedWall.Changes changes)
		{
			GameObject point = new GameObject(SnapPointName);
			point.tag = SnapPointTag;
			point.transform.SetParent(root, false);
			Vector3 edge = SpiralBaseLayout.BottomEdge;
			point.transform.localPosition = new Vector3(hand * edge.x, edge.y, edge.z);
			changes?.Added.Add(point);
		}

		/// <summary>
		/// Where a part of the staircase sits in the left staircase's space (see SpiralBaseLayout) - the right staircase
		/// mirrored across x
		/// </summary>
		/// <param name="root">The staircase</param>
		/// <param name="part">The part</param>
		/// <param name="hand">+1 for the left staircase, -1 for the right</param>
		/// <returns>Moves points from the part's space into the staircase's</returns>
		private static Matrix4x4 ToStair(Transform root, Transform part, int hand)
		{
			return(Matrix4x4.Scale(new Vector3(hand, 1f, 1f)) * root.worldToLocalMatrix * part.localToWorldMatrix);
		}

		/// <summary>
		/// Which of a renderer's mesh's parts are the metal band - drawn in a material other than wood
		/// </summary>
		/// <param name="materials">The renderer's materials</param>
		/// <param name="count">How many parts its mesh has</param>
		/// <returns>Whether each part is the band</returns>
		private static bool[] BandParts(Material[] materials, int count)
		{
			bool[] band = new bool[count];
			for (int i = 0; i < count && i < materials.Length; i++)
			{
				band[i] = (materials[i] != null && !DvergrSkin.IsWood(new[] { materials[i] }));
			}
			return(band);
		}

		/// <summary>
		/// Gets the shaped copy of a mesh, making it the first time
		/// </summary>
		/// <param name="mesh">The game's mesh</param>
		/// <param name="toStair">Where it sits in the staircase's space</param>
		/// <param name="band">Which of its parts are the metal band</param>
		/// <param name="look">Whether it's a look's mesh rather than the snow's (see Build)</param>
		/// <returns>The shaped copy, or null when the mesh couldn't be read or nothing of it is kept</returns>
		private static Mesh Shaped(Mesh mesh, Matrix4x4 toStair, bool[] band, bool look)
		{
			System.Text.StringBuilder key = new System.Text.StringBuilder();
			key.Append(mesh.GetInstanceID()).Append('|').Append(look).Append('|');
			foreach (bool part in band)
			{
				key.Append(part ? 'b' : 'w');
			}
			key.Append('|').Append(CurvedFloor.MatrixKey(toStair));
			string name = key.ToString();
			if (shapedMeshes.TryGetValue(name, out Mesh shaped) && shaped != null)
			{
				return(shaped);
			}
			MeshReader.Read read = CurvedFloor.ReadMesh(mesh);
			shaped = ((read != null) ? Build(mesh.name + "_spiralbase", read, toStair, band, look) : null);
			if (shaped == null)
			{
				Plugin.Log.LogWarning("Couldn't shape the mesh " + mesh.name + " as a spiral staircase base - it keeps the spiral staircase's look");
				return(null);
			}
			shapedMeshes[name] = shaped;
			return(shaped);
		}

		/// <summary>
		/// Makes the shaped copy of a mesh - the spiral's wood cut to what the spiral keeps, the steps and the band cut into
		/// wedges, laid out straight and cut along the flight's edge, and for a look the steps between the two added and
		/// each tread closed where it's cut open (see AddCap). A look's wood laid out straight takes the texture again (see
		/// SpiralBaseLayout.WoodUv), since laying it out squeezes the wood toward the steps' outer ends
		/// </summary>
		/// <param name="name">The copy's name</param>
		/// <param name="read">What was read of the mesh</param>
		/// <param name="toStair">Where it sits in the staircase's space</param>
		/// <param name="band">Which of its parts are the metal band</param>
		/// <param name="look">Whether it's a look's mesh rather than the snow's</param>
		/// <returns>The copy, or null when nothing of it is kept</returns>
		private static Mesh Build(string name, MeshReader.Read read, Matrix4x4 toStair, bool[] band, bool look)
		{
			Corner[] corners = InStair(read, toStair);
			List<FloorCut.Edge[]> spiral = SpiralBaseLayout.SpiralPieces(false);
			List<FloorCut.Edge[]> spiralBottom = SpiralBaseLayout.SpiralPieces(true);
			List<FloorCut.Edge[]> wedges = SpiralBaseLayout.Wedges();
			FloorCut.Edge flightEdge = SpiralBaseLayout.FlightEdge();
			Func<Corner, Vector2> at = (Corner corner) => new Vector2(corner.Position.x, corner.Position.z);
			Wood[] woods = (look ? StepWoods(corners) : null);
			int[] treads = ((woods != null) ? Treads(corners, read.Parts) : null);
			Dictionary<string, Opening> openings = new Dictionary<string, Opening>();
			List<Corner> kept = new List<Corner>();
			List<List<int>> triangles = new List<List<int>>();
			for (int sub = 0; sub < read.Parts.Length; sub++)
			{
				int[] indices = read.Parts[sub];
				bool isWood = (sub >= band.Length || !band[sub]);
				List<int> subTriangles = new List<int>();
				for (int t = 0; t + 2 < indices.Length; t += 3)
				{
					List<Corner> triangle = new List<Corner> { corners[indices[t]], corners[indices[t + 1]], corners[indices[t + 2]] };
					float top = Mathf.Max(triangle[0].Position.y, Mathf.Max(triangle[1].Position.y, triangle[2].Position.y));
					bool bottomStep = InBottomStep(triangle, top);
					if (isWood)
					{
						List<FloorCut.Edge[]> pieces = (bottomStep ? spiralBottom : spiral);
						for (int p = 0; p < pieces.Count; p++)
						{
							List<Corner> inPiece = InWedge(triangle, pieces[p], at);
							if (inPiece == null)
							{
								continue;
							}
							AddFan(inPiece, kept, subTriangles);
							if (treads != null)
							{
								for (int e = 0; e < pieces[p].Length; e++)
								{
									if (!Shared(pieces, p, pieces[p][e]))
									{
										NoteOpening(openings, treads[indices[t]] + (bottomStep ? "|b" : "|s") + p + "|" + e, pieces[p][e], inPiece);
									}
								}
							}
						}
					}
					if (woods != null && isWood && bottomStep)
					{
						continue;
					}
					int step = SpiralBaseLayout.StepAt(top);
					foreach (FloorCut.Edge[] wedge in wedges)
					{
						List<Corner> piece = InWedge(triangle, wedge, at);
						if (piece == null)
						{
							continue;
						}
						List<Corner> laid = FloorCut.Clip(piece.ConvertAll(Straighten), flightEdge, at, Between, null);
						if (woods != null && isWood)
						{
							Retexture(laid, step, woods[step].Start);
							if (laid.Count >= 3)
							{
								NoteOpening(openings, treads[indices[t]] + "|f", flightEdge, laid);
							}
						}
						AddFan(laid, kept, subTriangles);
					}
				}
				triangles.Add(subTriangles);
			}
			int wood = Array.IndexOf(band, false);
			if (woods != null && wood >= 0 && wood < triangles.Count)
			{
				AddSteps(woods, toStair.determinant < 0f, kept, triangles[wood]);
				foreach (Opening opening in openings.Values)
				{
					AddCap(opening, woods, toStair.determinant < 0f, kept, triangles[wood]);
				}
			}
			if (kept.Count == 0)
			{
				return(null);
			}
			return(MakeMesh(name, kept, triangles, toStair, read.Uvs != null && read.Uvs.Length > 0, read.Colors != null && read.Colors.Length > 0, read.Tangents != null && read.Tangents.Length > 0));
		}

		/// <summary>
		/// Which tread each corner of a mesh is part of - each tread a closed piece of its own, made of the triangles that
		/// share corners, counting corners in the same place as one
		/// </summary>
		/// <param name="corners">The mesh's corners</param>
		/// <param name="parts">Its triangles, by submesh</param>
		/// <returns>A number for each corner's tread, the same for every corner of one tread</returns>
		private static int[] Treads(Corner[] corners, int[][] parts)
		{
			int[] parent = new int[corners.Length];
			Dictionary<Vector3Int, int> places = new Dictionary<Vector3Int, int>();
			for (int i = 0; i < corners.Length; i++)
			{
				parent[i] = i;
				Vector3Int place = Vector3Int.RoundToInt(corners[i].Position / SamePlace);
				if (places.TryGetValue(place, out int same))
				{
					Join(parent, i, same);
				}
				else
				{
					places[place] = i;
				}
			}
			foreach (int[] indices in parts)
			{
				for (int t = 0; t + 2 < indices.Length; t += 3)
				{
					Join(parent, indices[t], indices[t + 1]);
					Join(parent, indices[t], indices[t + 2]);
				}
			}
			int[] treads = new int[corners.Length];
			for (int i = 0; i < corners.Length; i++)
			{
				treads[i] = Root(parent, i);
			}
			return(treads);
		}

		/// <summary>
		/// Puts two corners in the same tread
		/// </summary>
		/// <param name="parent">Each corner's parent in its tread, changed in place</param>
		/// <param name="a">One corner</param>
		/// <param name="b">The other</param>
		private static void Join(int[] parent, int a, int b)
		{
			int rootA = Root(parent, a);
			int rootB = Root(parent, b);
			if (rootA != rootB)
			{
				parent[rootA] = rootB;
			}
		}

		/// <summary>
		/// The corner a tread is known by, shortening the way to it as it goes
		/// </summary>
		/// <param name="parent">Each corner's parent in its tread, changed in place</param>
		/// <param name="corner">A corner of the tread</param>
		/// <returns>The corner the tread is known by</returns>
		private static int Root(int[] parent, int corner)
		{
			while (parent[corner] != corner)
			{
				parent[corner] = parent[parent[corner]];
				corner = parent[corner];
			}
			return(corner);
		}

		/// <summary>
		/// Whether another of the spiral's pieces keeps what's on the other side of one of a piece's edges, so a tread cut
		/// along it goes on there rather than being opened
		/// </summary>
		/// <param name="pieces">The spiral's pieces</param>
		/// <param name="piece">The piece the edge is one of</param>
		/// <param name="edge">The edge</param>
		/// <returns>True when another piece has the same edge facing the other way</returns>
		private static bool Shared(List<FloorCut.Edge[]> pieces, int piece, FloorCut.Edge edge)
		{
			for (int p = 0; p < pieces.Count; p++)
			{
				if (p == piece)
				{
					continue;
				}
				foreach (FloorCut.Edge other in pieces[p])
				{
					if ((other.Normal + edge.Normal).sqrMagnitude < SamePlace && Mathf.Abs(other.Offset + edge.Offset) < SamePlace)
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Notes the corners of a piece of a tread that lie on an edge it was cut along, for the cap closing the tread there
		/// (see AddCap)
		/// </summary>
		/// <param name="openings">The openings found so far, by tread and edge, added to</param>
		/// <param name="key">The tread and the edge</param>
		/// <param name="edge">The edge</param>
		/// <param name="piece">The piece's corners</param>
		private static void NoteOpening(Dictionary<string, Opening> openings, string key, FloorCut.Edge edge, List<Corner> piece)
		{
			Opening opening = null;
			foreach (Corner corner in piece)
			{
				if (Mathf.Abs(Vector2.Dot(edge.Normal, new Vector2(corner.Position.x, corner.Position.z)) - edge.Offset) > SamePlace)
				{
					continue;
				}
				if (opening == null && !openings.TryGetValue(key, out opening))
				{
					opening = new Opening { Edge = edge };
					openings[key] = opening;
				}
				opening.Points.Add(corner.Position);
			}
		}

		/// <summary>
		/// Closes where a cut opens a tread with a flat cap across it, upright along the edge it was cut along, facing away
		/// from what's kept, in the wood of the step at its top
		/// </summary>
		/// <param name="opening">The opening</param>
		/// <param name="woods">Each step's wood</param>
		/// <param name="flip">Whether the staircase's space is the mesh's mirrored, which turns faces the other way</param>
		/// <param name="kept">The shaped mesh's corners, added to</param>
		/// <param name="triangles">The shaped mesh's wood triangles, added to</param>
		private static void AddCap(Opening opening, Wood[] woods, bool flip, List<Corner> kept, List<int> triangles)
		{
			Vector2 along = new Vector2(-opening.Edge.Normal.y, opening.Edge.Normal.x);
			List<Vector2> flat = opening.Points.ConvertAll((Vector3 point) => new Vector2(Vector2.Dot(along, new Vector2(point.x, point.z)), point.y));
			List<int> hull = SpiralBaseLayout.Hull(flat);
			if (hull.Count < 3 || Mathf.Abs(FloorCut.Area(hull.ConvertAll((int index) => flat[index]))) < SmallestArea)
			{
				return;
			}
			float top = float.MinValue;
			foreach (Vector3 point in opening.Points)
			{
				top = Mathf.Max(top, point.y);
			}
			int step = SpiralBaseLayout.StepAt(top);
			Wood wood = woods[step];
			Vector3 normal = new Vector3(-opening.Edge.Normal.x, 0f, -opening.Edge.Normal.y);
			List<Corner> cap = hull.ConvertAll((int index) => new Corner
			{
				Position = opening.Points[index],
				Normal = normal,
				Uv = SpiralBaseLayout.WoodUv(opening.Points[index], normal, step, wood.Start),
				Color = wood.Color
			});
			AddFace(cap, flip, kept, triangles);
		}

		/// <summary>
		/// Moves what was read of a mesh into the staircase's space
		/// </summary>
		/// <param name="read">What was read</param>
		/// <param name="toStair">Where the mesh sits in the staircase's space</param>
		/// <returns>Its corners</returns>
		private static Corner[] InStair(MeshReader.Read read, Matrix4x4 toStair)
		{
			Matrix4x4 normalToStair = toStair.inverse.transpose;
			Vector3[] normals = read.Normals ?? new Vector3[0];
			Vector2[] uvs = read.Uvs ?? new Vector2[0];
			Color32[] colors = read.Colors ?? new Color32[0];
			Corner[] corners = new Corner[read.Positions.Length];
			for (int i = 0; i < corners.Length; i++)
			{
				corners[i] = new Corner
				{
					Position = toStair.MultiplyPoint3x4(read.Positions[i]),
					Normal = ((i < normals.Length) ? normalToStair.MultiplyVector(normals[i]).normalized : Vector3.up),
					Uv = ((i < uvs.Length) ? uvs[i] : Vector2.zero),
					Color = ((i < colors.Length) ? (Color)colors[i] : Color.white)
				};
			}
			return(corners);
		}

		/// <summary>
		/// Cuts a convex polygon to a wedge around the pole, leaving it alone when it's wholly outside one of the wedge's
		/// edges
		/// </summary>
		/// <param name="polygon">The polygon's corners in order</param>
		/// <param name="wedge">The wedge's edges</param>
		/// <param name="at">Where a corner is on the ground</param>
		/// <returns>What's in the wedge, or null when nothing is</returns>
		private static List<Corner> InWedge(List<Corner> polygon, FloorCut.Edge[] wedge, Func<Corner, Vector2> at)
		{
			foreach (FloorCut.Edge edge in wedge)
			{
				if (polygon.TrueForAll((Corner corner) => Vector2.Dot(edge.Normal, at(corner)) < edge.Offset))
				{
					return(null);
				}
			}
			List<Corner> piece = polygon;
			foreach (FloorCut.Edge edge in wedge)
			{
				piece = FloorCut.Clip(piece, edge, at, Between, null);
				if (piece.Count < 3)
				{
					return(null);
				}
			}
			return(piece);
		}

		/// <summary>
		/// Lays a corner out straight (see SpiralBaseLayout.Straighten)
		/// </summary>
		/// <param name="corner">The corner on the spiral</param>
		/// <returns>The corner on the straight flight</returns>
		private static Corner Straighten(Corner corner)
		{
			return(new Corner
			{
				Position = SpiralBaseLayout.Straighten(corner.Position),
				Normal = SpiralBaseLayout.StraightenNormal(corner.Position, corner.Normal),
				Uv = corner.Uv,
				Color = corner.Color
			});
		}

		/// <summary>
		/// Whether a triangle of the wood is part of the spiral's bottom step, which the new bottom step takes the place
		/// of on the flight and outside the square - wholly no higher than its top, and not the next step's underside
		/// resting on it, which faces down from higher than halfway up the bottom step
		/// </summary>
		/// <param name="triangle">The triangle's corners</param>
		/// <param name="top">The height of its highest corner</param>
		/// <returns>True when it's part of the bottom step</returns>
		private static bool InBottomStep(List<Corner> triangle, float top)
		{
			float height = SpiralBaseLayout.Height(0);
			if (top > height + SameHeight)
			{
				return(false);
			}
			float bottom = Mathf.Min(triangle[0].Position.y, Mathf.Min(triangle[1].Position.y, triangle[2].Position.y));
			float up = (triangle[0].Normal.y + triangle[1].Normal.y + triangle[2].Normal.y) / 3f;
			return(!(up < 0f && bottom > height * 0.5f));
		}

		/// <summary>
		/// Gives the corners of a piece of the flight's wood their place in the texture (see SpiralBaseLayout.WoodUv)
		/// </summary>
		/// <param name="piece">The piece's corners, laid out, changed in place</param>
		/// <param name="step">The step it's part of, from 0 at the bottom</param>
		/// <param name="start">Where the step's wood starts across the grain</param>
		private static void Retexture(List<Corner> piece, int step, float start)
		{
			if (piece.Count < 3)
			{
				return;
			}
			Vector3 facing = Vector3.zero;
			for (int i = 1; i + 1 < piece.Count; i++)
			{
				facing += Vector3.Cross(piece[i].Position - piece[0].Position, piece[i + 1].Position - piece[0].Position);
			}
			if (facing.sqrMagnitude < 1e-12f)
			{
				facing = piece[0].Normal;
			}
			for (int i = 0; i < piece.Count; i++)
			{
				Corner corner = piece[i];
				corner.Uv = SpiralBaseLayout.WoodUv(corner.Position, facing, step, start);
				piece[i] = corner;
			}
		}

		/// <summary>
		/// Adds the steps between the spiral and the flight - each a solid block from the ground up to its top, with a
		/// riser up from the step below at its front, in its wood - and the bottom step (see AddBottomStep)
		/// </summary>
		/// <param name="woods">Each step's wood</param>
		/// <param name="flip">Whether the staircase's space is the mesh's mirrored, which turns faces the other way</param>
		/// <param name="kept">The shaped mesh's corners, added to</param>
		/// <param name="triangles">The shaped mesh's wood triangles, added to</param>
		private static void AddSteps(Wood[] woods, bool flip, List<Corner> kept, List<int> triangles)
		{
			AddBottomStep(woods, flip, kept, triangles);
			for (int step = 1; step < SpiralBaseLayout.Steps; step++)
			{
				List<Vector2> outline = SpiralBaseLayout.Step(step);
				if (outline.Count < 3)
				{
					continue;
				}
				float height = SpiralBaseLayout.Height(step);
				Wood wood = woods[step];
				Vector2 middle = Vector2.zero;
				foreach (Vector2 point in outline)
				{
					middle += point / outline.Count;
				}
				List<Corner> top = outline.ConvertAll((Vector2 point) => new Corner
				{
					Position = new Vector3(point.x, height, point.y),
					Normal = Vector3.up,
					Uv = SpiralBaseLayout.WoodUv(new Vector3(point.x, height, point.y), Vector3.up, step, wood.Start),
					Color = wood.Color
				});
				AddFace(top, flip, kept, triangles);
				for (int i = 0; i < outline.Count; i++)
				{
					Vector2 from = outline[i];
					Vector2 to = outline[(i + 1) % outline.Count];
					if (SpiralBaseLayout.OnFront(step + 1, from) && SpiralBaseLayout.OnFront(step + 1, to))
					{
						continue;
					}
					bool front = SpiralBaseLayout.OnFront(step, from) && SpiralBaseLayout.OnFront(step, to);
					float bottom = (front ? SpiralBaseLayout.LowestTop(step - 1) : 0f);
					AddSide(from, to, bottom, height, height, Outward(from, to, middle), step, wood, flip, kept, triangles);
				}
			}
		}

		/// <summary>
		/// Adds the bottom step - a solid block from the ground up, across the square in front of the spiral and out
		/// across the flight, its top in boards with grooves between them like the Dvergr wood floor, and the side of the
		/// spiral's bottom step along the square's side. It's lower than the spiral's bottom step, so the flight's next
		/// step's front and outer end are carried down to it, closing the space under that step
		/// </summary>
		/// <param name="woods">Each step's wood</param>
		/// <param name="flip">Whether the staircase's space is the mesh's mirrored, which turns faces the other way</param>
		/// <param name="kept">The shaped mesh's corners, added to</param>
		/// <param name="triangles">The shaped mesh's wood triangles, added to</param>
		private static void AddBottomStep(Wood[] woods, bool flip, List<Corner> kept, List<int> triangles)
		{
			Wood wood = woods[0];
			float spiralBottom = SpiralBaseLayout.Height(0);
			List<Vector2> nextFront = SpiralBaseLayout.FlightFront(1);
			for (int i = 0; i + 1 < nextFront.Count; i++)
			{
				Vector3 normal = Outward(nextFront[i], nextFront[i + 1], nextFront[i] + Vector2.down);
				AddSide(nextFront[i], nextFront[i + 1], SpiralBaseLayout.LowestTop(0), spiralBottom, spiralBottom, normal, 1, woods[1], flip, kept, triangles);
			}
			List<Vector2> flightPart = SpiralBaseLayout.BottomFlight();
			Vector2 outerEnd = nextFront[nextFront.Count - 1];
			AddSide(new Vector2(outerEnd.x, flightPart[3].y), outerEnd, SpiralBaseLayout.BottomHeight, spiralBottom, spiralBottom, Vector3.left, 1, woods[1], flip, kept, triangles);
			List<float> bends = SpiralBaseLayout.BottomBends();
			foreach (List<Vector2> outline in new[] { SpiralBaseLayout.Step(0), flightPart })
			{
				if (outline.Count < 3)
				{
					continue;
				}
				for (int strip = 0; strip <= bends.Count; strip++)
				{
					float least = ((strip == 0) ? -2f * SpiralBaseLayout.Run : bends[strip - 1]);
					float most = ((strip == bends.Count) ? 2f * SpiralBaseLayout.Run : bends[strip]);
					List<Vector2> piece = FloorCut.Clip(outline, new FloorCut.Edge { Normal = new Vector2(1f, 0f), Offset = least }, (Vector2 point) => point, Vector2.Lerp, null);
					if (piece.Count >= 3)
					{
						piece = FloorCut.Clip(piece, new FloorCut.Edge { Normal = new Vector2(-1f, 0f), Offset = -most }, (Vector2 point) => point, Vector2.Lerp, null);
					}
					if (piece.Count < 3 || Mathf.Abs(FloorCut.Area(piece)) < SmallestArea)
					{
						continue;
					}
					float across = 0f;
					foreach (Vector2 point in piece)
					{
						across += point.x / piece.Count;
					}
					Vector3 normal = SpiralBaseLayout.BottomNormal(across);
					AddFace(piece.ConvertAll((Vector2 point) =>
					{
						Vector3 position = new Vector3(point.x, SpiralBaseLayout.BottomTop(point.x), point.y);
						return(new Corner { Position = position, Normal = normal, Uv = SpiralBaseLayout.BoardUv(position, across), Color = wood.Color });
					}), flip, kept, triangles);
				}
				Vector2 middle = Vector2.zero;
				foreach (Vector2 point in outline)
				{
					middle += point / outline.Count;
				}
				for (int i = 0; i < outline.Count; i++)
				{
					Vector2 from = outline[i];
					Vector2 to = outline[(i + 1) % outline.Count];
					bool underNext = (SpiralBaseLayout.OnFront(1, from) && SpiralBaseLayout.OnFront(1, to));
					bool betweenParts = (Mathf.Abs(from.x + SpiralBaseLayout.Inner) < SamePlace && Mathf.Abs(to.x + SpiralBaseLayout.Inner) < SamePlace);
					if (!underNext && !betweenParts)
					{
						AddBottomSide(from, to, bends, Outward(from, to, middle), wood, flip, kept, triangles);
					}
				}
			}
			Vector2[] side = SpiralBaseLayout.BottomSide();
			AddSide(side[0], side[1], 0f, spiralBottom, spiralBottom, Vector3.right, 0, wood, flip, kept, triangles);
		}

		/// <summary>
		/// Adds an upright side of the bottom step from the ground up to its top, in pieces between the places its top
		/// bends so the side's top follows the grooves
		/// </summary>
		/// <param name="from">One end of the side, seen from above</param>
		/// <param name="to">Its other end</param>
		/// <param name="bends">The places along x where the bottom step's top bends</param>
		/// <param name="normal">Which way the side faces</param>
		/// <param name="wood">The bottom step's wood</param>
		/// <param name="flip">Whether the staircase's space is the mesh's mirrored, which turns faces the other way</param>
		/// <param name="kept">The shaped mesh's corners, added to</param>
		/// <param name="triangles">The shaped mesh's wood triangles, added to</param>
		private static void AddBottomSide(Vector2 from, Vector2 to, List<float> bends, Vector3 normal, Wood wood, bool flip, List<Corner> kept, List<int> triangles)
		{
			List<float> cuts = new List<float> { 0f, 1f };
			foreach (float bend in bends)
			{
				float t = ((Mathf.Abs(to.x - from.x) > SamePlace) ? (bend - from.x) / (to.x - from.x) : -1f);
				if (t > 0f && t < 1f)
				{
					cuts.Add(t);
				}
			}
			cuts.Sort();
			for (int i = 0; i + 1 < cuts.Count; i++)
			{
				Vector2 start = Vector2.Lerp(from, to, cuts[i]);
				Vector2 end = Vector2.Lerp(from, to, cuts[i + 1]);
				AddSide(start, end, 0f, SpiralBaseLayout.BottomTop(start.x), SpiralBaseLayout.BottomTop(end.x), normal, 0, wood, flip, kept, triangles);
			}
		}

		/// <summary>
		/// Which way a side of a step's top faces, away from its middle
		/// </summary>
		/// <param name="from">One end of the side, seen from above</param>
		/// <param name="to">Its other end</param>
		/// <param name="middle">The middle of the step's top</param>
		/// <returns>The way, flat</returns>
		private static Vector3 Outward(Vector2 from, Vector2 to, Vector2 middle)
		{
			Vector2 outward = new Vector2(to.y - from.y, from.x - to.x).normalized;
			if (Vector2.Dot(outward, from - middle) < 0f)
			{
				outward = -outward;
			}
			return(new Vector3(outward.x, 0f, outward.y));
		}

		/// <summary>
		/// Adds an upright side of a step, from a line on the ground up between two heights
		/// </summary>
		/// <param name="from">One end of the line, seen from above</param>
		/// <param name="to">Its other end</param>
		/// <param name="bottom">The side's bottom, in meters</param>
		/// <param name="topFrom">Its top at the line's first end, in meters</param>
		/// <param name="topTo">Its top at the other end, in meters</param>
		/// <param name="normal">Which way it faces</param>
		/// <param name="step">The step it's part of, from 0 at the bottom</param>
		/// <param name="wood">The step's wood</param>
		/// <param name="flip">Whether the staircase's space is the mesh's mirrored, which turns faces the other way</param>
		/// <param name="kept">The shaped mesh's corners, added to</param>
		/// <param name="triangles">The shaped mesh's wood triangles, added to</param>
		private static void AddSide(Vector2 from, Vector2 to, float bottom, float topFrom, float topTo, Vector3 normal, int step, Wood wood, bool flip, List<Corner> kept, List<int> triangles)
		{
			List<Corner> side = new List<Vector3>
			{
				new Vector3(from.x, bottom, from.y),
				new Vector3(to.x, bottom, to.y),
				new Vector3(to.x, topTo, to.y),
				new Vector3(from.x, topFrom, from.y)
			}.ConvertAll((Vector3 position) => new Corner
			{
				Position = position,
				Normal = normal,
				Uv = SpiralBaseLayout.WoodUv(position, normal, step, wood.Start),
				Color = wood.Color
			});
			AddFace(side, flip, kept, triangles);
		}

		/// <summary>
		/// Adds a flat convex polygon to a mesh as a fan of triangles from its first corner, wound to face the way its
		/// corners' normal points
		/// </summary>
		/// <param name="polygon">The polygon's corners in order</param>
		/// <param name="flip">Whether the staircase's space is the mesh's mirrored, which turns faces the other way</param>
		/// <param name="corners">The mesh's corners, added to</param>
		/// <param name="triangles">The mesh's triangles, added to</param>
		private static void AddFace(List<Corner> polygon, bool flip, List<Corner> corners, List<int> triangles)
		{
			Vector3 a = polygon[0].Position;
			Vector3 facing = Vector3.zero;
			for (int i = 1; i + 1 < polygon.Count; i++)
			{
				facing += Vector3.Cross(polygon[i].Position - a, polygon[i + 1].Position - a);
			}
			// Front faces wind clockwise seen from the way they face, and a mirrored mesh's faces wind the other way
			bool reverse = ((Vector3.Dot(facing, polygon[0].Normal) < 0f) != flip);
			int first = corners.Count;
			corners.AddRange(polygon);
			for (int i = 1; i + 1 < polygon.Count; i++)
			{
				triangles.Add(first);
				triangles.Add(first + (reverse ? i + 1 : i));
				triangles.Add(first + (reverse ? i : i + 1));
			}
		}

		/// <summary>
		/// Each step's wood, from the spiral's step at its height - starting across the grain where that step's top does,
		/// short of SpiralBaseLayout.LastWoodStart, in the color of its top's outermost corner. A step with no top facing
		/// up at its height starts at SpiralBaseLayout.WoodStart, in white
		/// </summary>
		/// <param name="corners">The mesh's corners</param>
		/// <returns>The wood, by step from 0 at the bottom</returns>
		private static Wood[] StepWoods(Corner[] corners)
		{
			Wood[] woods = new Wood[SpiralBaseLayout.Steps];
			for (int step = 0; step < woods.Length; step++)
			{
				float height = SpiralBaseLayout.Height(step);
				float start = float.MaxValue;
				Color color = Color.white;
				float farthest = float.MinValue;
				foreach (Corner corner in corners)
				{
					if (corner.Normal.y <= UpFacing || Mathf.Abs(corner.Position.y - height) > SameHeight)
					{
						continue;
					}
					start = Mathf.Min(start, corner.Uv.y);
					float radius = new Vector2(corner.Position.x, corner.Position.z).magnitude;
					if (radius > farthest)
					{
						farthest = radius;
						color = corner.Color;
					}
				}
				start = ((start == float.MaxValue) ? SpiralBaseLayout.WoodStart : start);
				woods[step] = new Wood { Start = Mathf.Clamp(start, SpiralBaseLayout.WoodStart, SpiralBaseLayout.LastWoodStart), Color = color };
			}
			return(woods);
		}

		/// <summary>
		/// Adds a convex polygon to a mesh as a fan of triangles from its first corner
		/// </summary>
		/// <param name="polygon">The polygon's corners, in the order of the triangle it was cut from</param>
		/// <param name="corners">The mesh's corners, added to</param>
		/// <param name="triangles">The mesh's triangles, added to</param>
		private static void AddFan(List<Corner> polygon, List<Corner> corners, List<int> triangles)
		{
			if (polygon.Count < 3)
			{
				return;
			}
			int first = corners.Count;
			corners.AddRange(polygon);
			for (int i = 1; i + 1 < polygon.Count; i++)
			{
				triangles.Add(first);
				triangles.Add(first + i);
				triangles.Add(first + i + 1);
			}
		}

		/// <summary>
		/// A corner part of the way from one corner to another
		/// </summary>
		/// <param name="from">The first corner</param>
		/// <param name="to">The second corner</param>
		/// <param name="t">How far, from 0 to 1</param>
		/// <returns>The corner</returns>
		private static Corner Between(Corner from, Corner to, float t)
		{
			return(new Corner
			{
				Position = Vector3.Lerp(from.Position, to.Position, t),
				Normal = Vector3.Lerp(from.Normal, to.Normal, t).normalized,
				Uv = Vector2.Lerp(from.Uv, to.Uv, t),
				Color = Color.Lerp(from.Color, to.Color, t)
			});
		}

		/// <summary>
		/// Makes a mesh from corners in the staircase's space and triangles, moved back into the space of the mesh it was
		/// shaped from, with the channels that mesh had
		/// </summary>
		/// <param name="name">The mesh's name</param>
		/// <param name="corners">Its corners</param>
		/// <param name="triangles">Its triangles, by submesh</param>
		/// <param name="toStair">Where the mesh it was shaped from sits in the staircase's space</param>
		/// <param name="uvs">Whether it has texture coordinates</param>
		/// <param name="colors">Whether it has colors</param>
		/// <param name="tangents">Whether it has tangents</param>
		/// <returns>The mesh</returns>
		private static Mesh MakeMesh(string name, List<Corner> corners, List<List<int>> triangles, Matrix4x4 toStair, bool uvs, bool colors, bool tangents)
		{
			Matrix4x4 fromStair = toStair.inverse;
			Matrix4x4 normalFromStair = toStair.transpose;
			Mesh mesh = new Mesh();
			mesh.name = name;
			if (corners.Count > 65535)
			{
				mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
			}
			mesh.SetVertices(corners.ConvertAll((Corner corner) => fromStair.MultiplyPoint3x4(corner.Position)));
			mesh.SetNormals(corners.ConvertAll((Corner corner) => normalFromStair.MultiplyVector(corner.Normal).normalized));
			if (uvs)
			{
				mesh.SetUVs(0, corners.ConvertAll((Corner corner) => corner.Uv));
			}
			if (colors)
			{
				mesh.SetColors(corners.ConvertAll((Corner corner) => corner.Color));
			}
			mesh.subMeshCount = triangles.Count;
			for (int sub = 0; sub < triangles.Count; sub++)
			{
				mesh.SetTriangles(triangles[sub], sub);
			}
			if (tangents && uvs)
			{
				mesh.RecalculateTangents();
			}
			mesh.RecalculateBounds();
			return(mesh);
		}
	}
}
