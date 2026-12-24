using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace KrionaDevTools
{
	/// <summary>
	/// zz_navmesh path - works out the way a humanoid would take from where the player stands to the spot they look
	/// at, on the humanoids' navmesh with the game's own query filter for them and the links only Viking Villages' Vikings
	/// take, like those up ladders (see VikingNavmesh), draws it, and says why it stops short when it does: where it ends,
	/// where the navmesh ends past that toward the spot, how much room is above each, what stands in a humanoid's space
	/// there and whether they lie on the edge between two navmesh tiles
	/// </summary>
	internal static class NavmeshPathCheck
	{
		/// <summary>
		/// How far from the camera the spot looked at can be, how far from it the navmesh is looked for, and how far
		/// from the player, in meters
		/// </summary>
		private const float LookReach = 50f;
		private const float TargetReach = 1f;
		private const float StartReach = 2f;

		/// <summary>
		/// How far up the room above a point is looked for, in meters, and how far above the navmesh a humanoid's space
		/// starts, so the floor under it isn't counted
		/// </summary>
		private const float RoomReach = 3f;
		private const float FloorClear = 0.25f;

		/// <summary>
		/// How near a tile edge a point lies on it, in meters
		/// </summary>
		private const float OnEdge = 0.5f;

		/// <summary>
		/// How high above the navmesh the path is drawn, in meters, how tall the post at its target is, and its color
		/// </summary>
		private const float Lift = 0.15f;
		private const float PostHeight = 2f;
		private static readonly Color PathColor = Color.white;

		/// <summary>
		/// The drawing of the last path while it's shown, with its mesh and material
		/// </summary>
		private static GameObject view;
		private static Mesh mesh;
		private static Material material;

		/// <summary>
		/// Whether a path is drawn
		/// </summary>
		public static bool Shown => (view != null);

		/// <summary>
		/// Works out and draws the way from the player to the spot they look at, and says on the console how it goes
		/// </summary>
		/// <param name="context">The console</param>
		public static void Run(Terminal context)
		{
			Player player = Player.m_localPlayer;
			if (GameCamera.instance == null)
			{
				context.AddString("No camera to look from");
				return;
			}
			Transform camera = GameCamera.instance.transform;
			int layers = Pathfinding.instance.m_layers.value;
			if (!Physics.Raycast(camera.position, camera.forward, out RaycastHit look, LookReach, layers))
			{
				context.AddString("Look at the ground or a floor within " + LookReach.ToString("F0") + " meters");
				return;
			}
			Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(Pathfinding.AgentType.Humanoid);
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = settings.m_areaMask | VikingNavmesh.PathAreas() };
			float radius = settings.m_build.agentRadius;
			float height = settings.m_build.agentHeight;
			float tileSize = Pathfinding.instance.m_tileSize;
			if (!NavMesh.SamplePosition(look.point, out NavMeshHit target, TargetReach, filter))
			{
				Remove();
				context.AddString("No navmesh within " + TargetReach.ToString("F0") + " meter of where you look, at " + Coords.Of(look.point, "F1") + " on " + NameOf(look.collider) + " - " + DescribeSpot(look.point, layers, radius, height, tileSize));
				return;
			}
			if (!NavMesh.SamplePosition(player.transform.position, out NavMeshHit start, StartReach, filter))
			{
				context.AddString("You don't stand on the navmesh, so there's no way to work out from you");
				return;
			}
			NavMeshPath path = new NavMeshPath();
			NavMesh.CalculatePath(start.position, target.position, filter, path);
			Vector3[] corners = path.corners;
			string how = ((path.status == NavMeshPathStatus.PathComplete) ? "whole" : ((path.status == NavMeshPathStatus.PathPartial) ? "partial" : "none at all"));
			context.AddString("The way from you at " + Coords.Of(start.position, "F1") + " to where you look, at " + Coords.Of(target.position, "F1") + ": " + how + ", " + NavmeshPoints.PathLength(corners).ToString("F1") + "m long with " + corners.Length + " corners");
			context.AddString("Where you look: " + DescribeSpot(target.position, layers, radius, height, tileSize));
			if (path.status != NavMeshPathStatus.PathComplete && corners.Length > 0)
			{
				Vector3 end = corners[corners.Length - 1];
				float rise = target.position.y - end.y;
				context.AddString("It stops at " + Coords.Of(end, "F1") + ", " + Utils.DistanceXZ(end, target.position).ToString("F1") + "m short of it across and " + Mathf.Abs(rise).ToString("F1") + "m " + ((rise >= 0f) ? "below" : "above") + " it - " + DescribeSpot(end, layers, radius, height, tileSize));
				Vector3 toward = new Vector3(target.position.x, end.y, target.position.z);
				if (NavMesh.Raycast(end, toward, out NavMeshHit edge, filter))
				{
					Vector3 past = edge.position + (toward - end).normalized * radius;
					context.AddString("Toward it the navmesh ends at " + Coords.Of(edge.position, "F1") + " - just past it, " + DescribeSpot(past, layers, radius, height, tileSize));
				}
			}
			Draw(corners, target.position);
		}

		/// <summary>
		/// Describes a spot for the console - how much room there is above it, what stands in a humanoid's space there and
		/// whether it lies on the edge between two navmesh tiles
		/// </summary>
		/// <param name="point">The spot</param>
		/// <param name="layers">The layers the navmesh is built from</param>
		/// <param name="radius">How wide a humanoid is from its middle, in meters</param>
		/// <param name="height">How tall a humanoid is, in meters</param>
		/// <param name="tileSize">How wide a navmesh tile is, in meters</param>
		/// <returns>The description</returns>
		private static string DescribeSpot(Vector3 point, int layers, float radius, float height, float tileSize)
		{
			string text;
			if (Physics.Raycast(point + Vector3.up * 0.05f, Vector3.up, out RaycastHit above, RoomReach, layers))
			{
				text = above.distance.ToString("F2") + "m of room above it, under " + NameOf(above.collider) + ((above.distance < height) ? " - less than a humanoid's " + height.ToString("F1") + "m" : "");
			}
			else
			{
				text = "nothing above it for " + RoomReach.ToString("F0") + "m";
			}
			Collider[] inside = Physics.OverlapCapsule(point + Vector3.up * (FloorClear + radius), point + Vector3.up * (height - radius), radius, layers);
			List<string> names = new List<string>();
			foreach (Collider each in inside)
			{
				string name = NameOf(each);
				if (!names.Contains(name))
				{
					names.Add(name);
				}
			}
			text += ", " + ((names.Count > 0) ? ("in a humanoid's space there: " + string.Join(", ", names)) : "nothing in a humanoid's space there");
			List<string> edges = new List<string>();
			foreach (float x in NavmeshPoints.TileEdges(point.x - OnEdge, point.x + OnEdge, tileSize))
			{
				edges.Add("x " + x.ToString("F0"));
			}
			foreach (float z in NavmeshPoints.TileEdges(point.z - OnEdge, point.z + OnEdge, tileSize))
			{
				edges.Add("z " + z.ToString("F0"));
			}
			if (edges.Count > 0)
			{
				text += ", on the navmesh tile edge at " + string.Join(" and ", edges);
			}
			return(text);
		}

		/// <summary>
		/// Names what a collider belongs to - the building piece's prefab and where it stands, or else the collider's own
		/// object
		/// </summary>
		/// <param name="collider">The collider</param>
		/// <returns>The name</returns>
		private static string NameOf(Collider collider)
		{
			Piece piece = collider.GetComponentInParent<Piece>();
			if (piece != null)
			{
				return(Utils.GetPrefabName(piece.gameObject) + " at " + Coords.Of(piece.transform.position, "F1"));
			}
			return(collider.gameObject.name);
		}

		/// <summary>
		/// Draws a path as white lines a little above the navmesh, in place of the last one, with a post standing at the
		/// spot it was worked out to
		/// </summary>
		/// <param name="corners">The path's corners, in order</param>
		/// <param name="target">The spot</param>
		private static void Draw(Vector3[] corners, Vector3 target)
		{
			List<Vector3> vertices = new List<Vector3>();
			Vector3 lift = Vector3.up * Lift;
			for (int i = 1; i < corners.Length; i++)
			{
				vertices.Add(corners[i - 1] + lift);
				vertices.Add(corners[i] + lift);
			}
			vertices.Add(target);
			vertices.Add(target + Vector3.up * PostHeight);
			List<Color> colors = new List<Color>();
			int[] indices = new int[vertices.Count];
			for (int i = 0; i < indices.Length; i++)
			{
				indices[i] = i;
				colors.Add(PathColor);
			}
			if (view == null)
			{
				Remove();
				mesh = new Mesh();
				material = NavmeshView.LineMaterial();
				view = new GameObject("zz_navmesh path");
				view.AddComponent<MeshFilter>().sharedMesh = mesh;
				MeshRenderer renderer = view.AddComponent<MeshRenderer>();
				renderer.sharedMaterial = material;
				renderer.shadowCastingMode = ShadowCastingMode.Off;
				renderer.receiveShadows = false;
			}
			mesh.Clear();
			mesh.SetVertices(vertices);
			mesh.SetColors(colors);
			mesh.SetIndices(indices, MeshTopology.Lines, 0);
			mesh.RecalculateBounds();
		}

		/// <summary>
		/// Takes the drawn path away with its mesh and material, also when the world it was in has unloaded it already
		/// </summary>
		public static void Remove()
		{
			if (view != null)
			{
				Object.Destroy(view);
			}
			if (mesh != null)
			{
				Object.Destroy(mesh);
			}
			if (material != null)
			{
				Object.Destroy(material);
			}
			view = null;
			mesh = null;
			material = null;
		}
	}
}
