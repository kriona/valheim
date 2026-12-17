using System.Collections.Generic;
using System.Globalization;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.Rendering;

namespace VikingVillages
{
	/// <summary>
	/// The vv_navmesh console command - draws the navmesh the vikings walk on around the player as lines, for
	/// seeing where they can go: green where it joins the spot the player stands on, yellow where it doesn't, blue for
	/// the links the mod makes up ladders (see LadderLinks), which the vikings climb, and pink for the way across the
	/// edges between the game's navmesh tiles, which it joins only by links laid along them. It follows the player,
	/// drawing again as they move or every FollowRefresh seconds, each look done a few milliseconds a frame (see
	/// NavmeshScan), or draws once where they stand. While it's shown, interacting with a beehive draws its cover rays
	/// (see HiveRays)
	/// </summary>
	internal static class NavmeshView
	{
		/// <summary>
		/// The command's name, the word that has it draw once where the player stands, the word that has it work out
		/// the way to where they look (see NavmeshPathCheck), and the word that has it list the floors joined along the
		/// nearest tile edge (see NavmeshEdgeCheck)
		/// </summary>
		private const string Command = "vv_navmesh";
		private const string OnceWord = "once";
		private const string PathWord = "path";
		private const string EdgeWord = "edge";

		/// <summary>
		/// How far out from the player the navmesh is drawn by default and at most, in meters
		/// </summary>
		private const float DefaultRadius = 12f;
		private const float MostRadius = 32f;

		/// <summary>
		/// How far from a ladder link's end the navmesh is looked for, in meters
		/// </summary>
		private const float LadderNavmeshReach = 1.5f;

		/// <summary>
		/// While following the player, how far they move before it's drawn again, in meters, how long before it's
		/// drawn again while they don't, in seconds, and how long a frame it looks for, in milliseconds
		/// </summary>
		private const float FollowMove = 1f;
		private const float FollowRefresh = 3f;
		private const double FrameBudget = 2.0;

		/// <summary>
		/// How high above the navmesh the lines are drawn, so the ground doesn't hide them, and how far out each arm of
		/// the cross at a point with no links reaches, in meters
		/// </summary>
		private const float Lift = 0.08f;
		private const float CrossArm = 0.15f;

		/// <summary>
		/// The lines' colors - joined to where the player stands, not joined, a ladder's link and a link across a tile
		/// edge
		/// </summary>
		private static readonly Color Joined = new Color(0.2f, 1f, 0.2f);
		private static readonly Color Apart = new Color(1f, 0.8f, 0.1f);
		private static readonly Color Ladder = new Color(0.3f, 0.6f, 1f);
		private static readonly Color Seam = new Color(1f, 0.3f, 1f);

		/// <summary>
		/// The drawing while it's shown, with its mesh and material
		/// </summary>
		private static GameObject view;
		private static Mesh mesh;
		private static Material material;

		/// <summary>
		/// While following the player - how far out it draws, in meters, the look under way (null between them), and
		/// where and when the last look started, by Time.time
		/// </summary>
		private static bool following;
		private static float followRadius;
		private static NavmeshScan scan;
		private static Vector3 lookedAt;
		private static float lookedTime;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[once|path|edge] [meters] -draws the navmesh the vikings walk on within that many meters of you (" + DefaultRadius.ToString("F0") + " by default, at most " + MostRadius.ToString("F0") + "), drawn again as you move: green where it joins where you stand, yellow where it doesn't, blue the ladders' links, pink the way across the navmesh tiles' edges - once draws it just where you stand, path draws the way a viking would take to where you look and says why it stops short, edge lists the floors joined along the nearest tile edge, and with nothing given it takes it all away when it's shown. While it's shown, interacting with a beehive draws the rays that decide whether its bees are happy", Run, isCheat: true);
		}

		/// <summary>
		/// Runs the command, writing what it says to the log as well (see NavmeshConsoleLogPatch), since the console's
		/// text can't be copied
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Logging = true;
			try
			{
				Answer(args);
			}
			finally
			{
				Logging = false;
			}
		}

		/// <summary>
		/// Whether the command is running, so what it says goes to the log too
		/// </summary>
		internal static bool Logging { get; private set; }

		/// <summary>
		/// Does what the command line asks
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Answer(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZNet.instance == null || Pathfinding.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			if (args.Args.Length > 1 && args.Args[1].ToLowerInvariant() == PathWord)
			{
				NavmeshPathCheck.Run(args.Context);
				args.Context.AddString(DescribeLadders(player.transform.position, DefaultRadius));
				return;
			}
			if (args.Args.Length > 1 && args.Args[1].ToLowerInvariant() == EdgeWord)
			{
				NavmeshEdgeCheck.Run(args.Context);
				return;
			}
			int first = 1;
			bool follow = !(args.Args.Length > first && args.Args[first].ToLowerInvariant() == OnceWord);
			if (!follow)
			{
				first++;
			}
			bool given = (args.Args.Length > first);
			if (follow && !given && (following || view != null || NavmeshPathCheck.Shown))
			{
				Stop();
				args.Context.AddString("Took the navmesh away");
				return;
			}
			float radius = DefaultRadius;
			if (given && (!float.TryParse(args.Args[first], NumberStyles.Float, CultureInfo.InvariantCulture, out radius) || radius <= 0f))
			{
				args.Context.AddString("The meters have to be a number above 0, like " + DefaultRadius.ToString("F0"));
				return;
			}
			radius = Mathf.Min(radius, MostRadius);
			Stop();
			if (follow)
			{
				following = true;
				followRadius = radius;
				args.Context.AddString("Following you with the navmesh within " + radius.ToString("F0") + " meters, drawn again as you move " + FollowMove.ToString("F0") + " meter or every " + FollowRefresh.ToString("F0") + " seconds - the first drawing takes a moment, longer the farther it reaches. " + Command + " takes it away");
				args.Context.AddString(DescribeTiles(player.transform.position, radius, Pathfinding.instance.m_tileSize));
				args.Context.AddString(DescribeLadders(player.transform.position, radius));
				return;
			}
			NavmeshScan once = new NavmeshScan(player.transform.position, radius);
			once.Work(double.MaxValue);
			Draw(once);
			int joinedCount = 0;
			foreach (bool each in once.Joined)
			{
				joinedCount += (each ? 1 : 0);
			}
			args.Context.AddString("Drew the navmesh within " + radius.ToString("F0") + " meters of you, as " + once.Grid.Points.Count + " points, " + joinedCount + " of them joined to where you stand" + ((once.Start < 0) ? " - you don't stand on the navmesh, so none are" : "") + ", and " + once.Ladders + " ladder links, in " + once.Milliseconds + "ms");
			if (!once.AllBuilt)
			{
				args.Context.AddString("Some of its navmesh tiles weren't built yet - run it again in a moment for them");
			}
			args.Context.AddString(DescribeTiles(once.At, radius, Pathfinding.instance.m_tileSize));
			args.Context.AddString(DescribeLadders(once.At, radius));
		}

		/// <summary>
		/// While following the player, starts a look when they've moved FollowMove from where the last one started or
		/// FollowRefresh seconds have passed since, carries it on for FrameBudget a frame, and draws it once it's done -
		/// stopping once the world is left
		/// </summary>
		public static void Update()
		{
			if (!following)
			{
				return;
			}
			if (ZNet.instance == null || Pathfinding.instance == null)
			{
				Stop();
				return;
			}
			Player player = Player.m_localPlayer;
			if (scan == null)
			{
				if (player == null)
				{
					return;
				}
				Vector3 at = player.transform.position;
				if (view != null && Vector3.Distance(at, lookedAt) < FollowMove && Time.time - lookedTime < FollowRefresh)
				{
					return;
				}
				NavmeshScan.Forget(false);
				scan = new NavmeshScan(at, followRadius);
				lookedAt = at;
				lookedTime = Time.time;
			}
			if (scan.Work(FrameBudget))
			{
				Draw(scan);
				scan = null;
			}
		}

		/// <summary>
		/// Checks whether the navmesh is shown - following the player or drawn once where they stood
		/// </summary>
		/// <returns>True when it is</returns>
		internal static bool Shown()
		{
			return(following || view != null);
		}

		/// <summary>
		/// Stops following the player, takes the drawing away, with a beehive's cover rays (see HiveRays), and forgets
		/// the columns searched - when the command is given again, the world is left or the mod is turned off
		/// </summary>
		public static void Stop()
		{
			following = false;
			scan = null;
			NavmeshScan.Forget(true);
			RemoveDrawing();
			NavmeshPathCheck.Remove();
			HiveRays.Remove();
		}

		/// <summary>
		/// Takes the drawing away with its mesh and material, also when the world it was in has unloaded the drawing
		/// already
		/// </summary>
		private static void RemoveDrawing()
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

		/// <summary>
		/// Describes the ladder runs within a radius of a spot, for the console (see LadderLinks.Notes) - each run's ends
		/// and how many ladders make it up, and either where its link's ends were set down, how far its foot is sunk under
		/// the floor it comes up out of, and how near the humanoids' navmesh is to each end, which the link has to meet to
		/// join it, or why it was left unlinked
		/// </summary>
		/// <param name="at">The spot</param>
		/// <param name="radius">How far out from it to look, in meters</param>
		/// <returns>The description</returns>
		internal static string DescribeLadders(Vector3 at, float radius)
		{
			Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(Pathfinding.AgentType.Humanoid);
			List<string> runs = new List<string>();
			foreach (LadderLinks.RunNote note in LadderLinks.Notes())
			{
				if (Utils.DistanceXZ(note.Run.Foot, at) > radius && Utils.DistanceXZ(note.Run.Head, at) > radius)
				{
					continue;
				}
				string run = "the run of " + note.Ladders + " from " + Coords.Of(note.Run.Foot, "F1") + " up to " + Coords.Of(note.Run.Head, "F1");
				if (note.Why != null)
				{
					runs.Add(run + " is unlinked, with " + note.Why + " - looked for at " + Coords.Of(note.Below, "F1") + " and " + Coords.Of(note.Above, "F1"));
					continue;
				}
				string sunk = ((note.Sunk > 0f) ? ", its foot sunk " + note.Sunk.ToString("F1") + "m under the floor at " + note.Below.y.ToString("F1") + ", so it starts where its steps come up out of it" : "");
				runs.Add(run + " is linked from " + Coords.Of(note.Below, "F1") + " to " + Coords.Of(note.Above, "F1") + sunk + ", " + note.Made + " of " + NavmeshRoofs.VikingAgents.Length + " links taken - its foot " + MeetsNavmesh(note.Below, settings) + ", its head " + MeetsNavmesh(note.Above, settings));
			}
			if (runs.Count == 0)
			{
				return("Ladders: no runs within " + radius.ToString("F0") + " meters, of the " + LadderLinks.LoadedCount() + " ladders loaded");
			}
			return("Ladders, of the " + LadderLinks.LoadedCount() + " loaded: " + string.Join(" | ", runs));
		}

		/// <summary>
		/// Says how near the navmesh is to a ladder link's end
		/// </summary>
		/// <param name="end">The end</param>
		/// <param name="settings">The agent whose navmesh it's looked for on</param>
		/// <returns>The description</returns>
		private static string MeetsNavmesh(Vector3 end, Pathfinding.AgentSettings settings)
		{
			UnityEngine.AI.NavMeshQueryFilter filter = new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = UnityEngine.AI.NavMesh.AllAreas };
			if (!UnityEngine.AI.NavMesh.SamplePosition(end, out UnityEngine.AI.NavMeshHit hit, LadderNavmeshReach, filter))
			{
				return("has no navmesh within " + LadderNavmeshReach.ToString("F1") + "m");
			}
			return("has the navmesh " + Utils.DistanceXZ(hit.position, end).ToString("F1") + "m across and " + (hit.position.y - end.y).ToString("+0.0;-0.0") + "m up from it, at " + Coords.Of(hit.position, "F1"));
		}

		/// <summary>
		/// Describes the navmesh tiles within a radius of a spot, for the console - where the edges between them lie,
		/// which the game joins only by the links it lays along them, and how each tile's build stands
		/// </summary>
		/// <param name="at">The spot</param>
		/// <param name="radius">How far out from it to look, in meters</param>
		/// <param name="tileSize">How wide a tile is, in meters</param>
		/// <returns>The description</returns>
		private static string DescribeTiles(Vector3 at, float radius, float tileSize)
		{
			List<float> alongX = NavmeshGrid.TileEdges(at.x - radius, at.x + radius, tileSize);
			List<float> alongZ = NavmeshGrid.TileEdges(at.z - radius, at.z + radius, tileSize);
			List<string> edges = new List<string>();
			foreach (float x in alongX)
			{
				edges.Add("x " + x.ToString("F0") + " (" + (x - at.x).ToString("+0.0;-0.0") + "m from you)");
			}
			foreach (float z in alongZ)
			{
				edges.Add("z " + z.ToString("F0") + " (" + (z - at.z).ToString("+0.0;-0.0") + "m from you)");
			}
			string text = ((edges.Count > 0) ? ("Navmesh tile edges at " + string.Join(", ", edges)) : "No navmesh tile edges in reach");
			for (int x = NavmeshPoints.TileIndex(at.x - radius, tileSize); x <= NavmeshPoints.TileIndex(at.x + radius, tileSize); x++)
			{
				for (int z = NavmeshPoints.TileIndex(at.z - radius, tileSize); z <= NavmeshPoints.TileIndex(at.z + radius, tileSize); z++)
				{
					text += "\n  Tile (" + x + ", " + z + "), from x " + (x * tileSize - tileSize / 2f).ToString("F0") + " and z " + (z * tileSize - tileSize / 2f).ToString("F0") + ": " + NavmeshPoints.DescribeTile(new Vector2Int(x, z), Pathfinding.AgentType.Humanoid);
				}
			}
			return(text);
		}

		/// <summary>
		/// Draws a finished look's links as lines a little above the navmesh, in one mesh, in place of what was drawn
		/// before - green or yellow by whether they join where the player stands, blue for a ladder's, pink for one
		/// across a tile edge - with a small cross at each point that has no links
		/// </summary>
		/// <param name="done">The look</param>
		private static void Draw(NavmeshScan done)
		{
			NavmeshGrid grid = done.Grid;
			List<Vector3> vertices = new List<Vector3>();
			List<Color> colors = new List<Color>();
			Vector3 lift = Vector3.up * Lift;
			for (int i = 0; i < grid.Links.Count; i++)
			{
				Vector2Int link = grid.Links[i];
				Color color = ((i >= done.FirstLadder) ? Ladder : (done.Seams.Contains(i) ? Seam : (done.Joined[link.x] ? Joined : Apart)));
				AddLine(vertices, colors, grid.Points[link.x] + lift, grid.Points[link.y] + lift, color);
			}
			int[] counts = grid.LinkCounts();
			for (int i = 0; i < grid.Points.Count; i++)
			{
				if (counts[i] > 0)
				{
					continue;
				}
				Vector3 point = grid.Points[i] + lift;
				Color color = (done.Joined[i] ? Joined : Apart);
				AddLine(vertices, colors, point - Vector3.right * CrossArm, point + Vector3.right * CrossArm, color);
				AddLine(vertices, colors, point - Vector3.forward * CrossArm, point + Vector3.forward * CrossArm, color);
			}
			int[] indices = new int[vertices.Count];
			for (int i = 0; i < indices.Length; i++)
			{
				indices[i] = i;
			}
			if (view == null)
			{
				RemoveDrawing();
				mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
				material = LineMaterial();
				view = new GameObject(Command);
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
		/// Adds a line from one point to another in a color to the lines being drawn
		/// </summary>
		/// <param name="vertices">The lines' ends, two to a line, added to</param>
		/// <param name="colors">Each end's color, added to</param>
		/// <param name="from">Where the line starts</param>
		/// <param name="to">Where it ends</param>
		/// <param name="color">Its color</param>
		private static void AddLine(List<Vector3> vertices, List<Color> colors, Vector3 from, Vector3 to, Color color)
		{
			vertices.Add(from);
			vertices.Add(to);
			colors.Add(color);
			colors.Add(color);
		}

		/// <summary>
		/// Makes the material the lines are drawn with - Unity's own for colored lines, lit by nothing and drawn in each
		/// end's color, hidden behind what stands in front of it
		/// </summary>
		/// <returns>The material</returns>
		internal static Material LineMaterial()
		{
			Shader shader = (Shader.Find("Hidden/Internal-Colored") ?? Shader.Find("Sprites/Default"));
			Material made = new Material(shader);
			made.SetInt("_ZWrite", 0);
			made.SetInt("_Cull", (int)CullMode.Off);
			made.SetInt("_ZTest", (int)CompareFunction.LessEqual);
			return(made);
		}
	}
}
