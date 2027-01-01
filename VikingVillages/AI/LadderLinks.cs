using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Joins the floors at the foot and head of each run of wooden stepladders, Fuling stepladders and grausten steep
	/// stairs (see LadderRuns) with a navmesh link, so a viking's paths go up and down them, which the navmesh itself
	/// doesn't - their steps are too high and they're too narrow. A viking walks the link up by walking into the ladder,
	/// which lifts it from step to step the way it does a player (see AutoJumpLedge), and down by stepping off its head
	/// </summary>
	/// <remarks>
	/// The links are in a navmesh area of their own, which the humanoids' area masks leave out, so the other creatures
	/// that walk as humanoids - greydwarfs, skeletons, draugr - don't start climbing into bases. A viking's AI lets it
	/// back in while it runs (see NavmeshRoofs.StartAvoiding). Each client links the ladders it has loaded, for the
	/// vikings it runs
	/// </remarks>
	internal static class LadderLinks
	{
		/// <summary>
		/// The navmesh area the links are in, after those the game and the rest of the mod use, and as a mask
		/// </summary>
		public const int LadderArea = 10;
		public const int AreaMask = 1 << LadderArea;

		/// <summary>
		/// Where a ladder's foot and head are on its piece
		/// </summary>
		private class Shape
		{
			public Vector3 Foot;
			public Vector3 Head;
		}

		/// <summary>
		/// The ladders, by their pieces' names - each climbs 2 meters over 2 meters toward the piece's back
		/// </summary>
		private static readonly Dictionary<string, Shape> Shapes = new Dictionary<string, Shape>
		{
			{ "$piece_woodstepladder", new Shape { Foot = new Vector3(0f, 0f, 1f), Head = new Vector3(0f, 2f, -1f) } },
			{ "$piece_grausten_stoneladder", new Shape { Foot = new Vector3(0f, 0f, 0.75f), Head = new Vector3(0f, 2f, -1.25f) } }
		};

		/// <summary>
		/// The ladders no player builds, by their prefabs' hashes, since they have no Piece to name them - the stepladder
		/// in the towers of Fuling camps, shaped like the wooden one
		/// </summary>
		private static readonly Dictionary<int, Shape> PrefabShapes = new Dictionary<int, Shape>
		{
			{ "goblin_stepladder".GetStableHashCode(), Shapes["$piece_woodstepladder"] }
		};

		/// <summary>
		/// How often the loaded pieces are looked through for ladders, in seconds
		/// </summary>
		private const float ScanInterval = 2f;

		/// <summary>
		/// How far a ladder's foot or head can move and still be the same ladder, in meters
		/// </summary>
		private const float SameSpot = 0.05f;

		/// <summary>
		/// How far above the spot out from a run's foot or past its head the floor is looked for from, and how far down,
		/// in meters
		/// </summary>
		private const float FloorAbove = 1f;
		private const float FloorDrop = 2f;

		/// <summary>
		/// How far a link's end has to move for it to count as another link, in meters, and how many linked runs have the
		/// floor at their foot checked in a look (see FootMoved)
		/// </summary>
		private const float EndMoved = 0.3f;
		private const int FootChecks = 16;

		/// <summary>
		/// How far under a run's foot and over its head the log's note of what's there looks, in meters (see FootNote)
		/// </summary>
		private const float NoteReach = 4f;

		/// <summary>
		/// The room a viking's body needs on the floor past a run's head - how wide it is to either side, how high, and
		/// how high a thing on the floor it steps over, in meters, as the humanoids' navmesh has them (see HasRoom)
		/// </summary>
		private const float RoomRadius = 0.4f;
		private const float RoomHeight = 1.8f;
		private const float RoomStep = 0.3f;

		/// <summary>
		/// The ladders found in the last look, sorted by where their feet are, and the links made for them, each with its
		/// foot at the floor below and its head at the floor above
		/// </summary>
		private static List<LadderRuns.Ladder> ladders = new List<LadderRuns.Ladder>();
		private static readonly List<LadderRuns.Ladder> links = new List<LadderRuns.Ladder>();
		private static readonly List<NavMeshLinkInstance> instances = new List<NavMeshLinkInstance>();

		/// <summary>
		/// What became of a run in the last look, for LadderReport to describe - the run, how many of the
		/// ladders found make it up, the floors found out from its foot and past its head, how far its foot is sunk under
		/// the floor it comes up out of (see FootFloor), how many links the game took for it, one for each agent a viking
		/// walks as, and why it was left unlinked, or null when it wasn't
		/// </summary>
		internal class RunNote
		{
			public LadderRuns.Ladder Run;
			public int Ladders;
			public Vector3 Below;
			public Vector3 Above;
			public float Sunk;
			public int Made;
			public string Why;
		}

		/// <summary>
		/// What became of each run in the last look
		/// </summary>
		private static readonly List<RunNote> notes = new List<RunNote>();

		/// <summary>
		/// The game's pathfinding the links were made in and its humanoids' area masks set for, and when the pieces are
		/// next looked through
		/// </summary>
		private static Pathfinding linkedIn;
		private static float nextScan;

		/// <summary>
		/// The layers of what can be stood on, looked up on first use, what a look down through them hit, and the run whose
		/// foot is checked next (see FootMoved)
		/// </summary>
		private static int floorMask;
		private static readonly RaycastHit[] surfaces = new RaycastHit[32];
		private static int nextFootCheck;

		/// <summary>
		/// Leaves the links' area out of the humanoids' area masks once the game's pathfinding is up, and every
		/// ScanInterval seconds looks through the loaded pieces for ladders, making the links again when they changed, a
		/// run left unlinked has both its floors now (see FloorBuilt) or the floor at a linked run's foot changed (see
		/// FootMoved)
		/// </summary>
		public static void Update()
		{
			Pathfinding pathfinding = Pathfinding.instance;
			if (pathfinding != linkedIn)
			{
				RemoveAll();
				if (pathfinding == null)
				{
					return;
				}
				linkedIn = pathfinding;
				foreach (Pathfinding.AgentType agent in NavmeshRoofs.VikingAgents)
				{
					Pathfinding.AgentSettings settings = pathfinding.GetSettings(agent);
					if (settings != null)
					{
						settings.m_areaMask &= ~AreaMask;
					}
				}
			}
			if (Time.time < nextScan)
			{
				return;
			}
			nextScan = Time.time + ScanInterval;
			List<LadderRuns.Ladder> found = Find();
			if (!Same(found, ladders))
			{
				ladders = found;
				Link(pathfinding);
			}
			else if (FloorBuilt())
			{
				TestLog.Count("Ladder links made again", "a floor built at an unlinked run's ends");
				Link(pathfinding);
			}
			else if (FootMoved())
			{
				TestLog.Count("Ladder links made again", "the floor at a linked run's foot changed");
				Link(pathfinding);
			}
		}

		/// <summary>
		/// Checks whether the floor at a linked run's foot is gone or stands at another height than its link starts at, as
		/// when a boardwalk is built or the ground raised over the foot - looking at up to FootChecks of the runs, and on
		/// from there the next time
		/// </summary>
		/// <returns>True when one's has changed</returns>
		private static bool FootMoved()
		{
			int checks = Mathf.Min(FootChecks, notes.Count);
			for (int i = 0; i < checks; i++)
			{
				nextFootCheck = (nextFootCheck + 1) % notes.Count;
				RunNote note = notes[nextFootCheck];
				if (note.Why != null)
				{
					continue;
				}
				if (!FootFloor(note.Run, out Vector3 below, out float _) || Mathf.Abs(below.y - note.Below.y) > EndMoved)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a run left unlinked in the last look for want of a floor now has one out from its foot and past
		/// its head - a floor built after its ladders, like the upper floor of a city building whose pieces go up over
		/// many frames, which leaves the ladders found the same
		/// </summary>
		/// <returns>True when one does</returns>
		private static bool FloorBuilt()
		{
			foreach (RunNote note in notes)
			{
				if (note.Why == null)
				{
					continue;
				}
				if (HeadFloor(note.Run, out Vector3 _) && FootFloor(note.Run, out Vector3 _, out float _))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the ladders among the loaded pieces, leaving out the ghosts of pieces being placed, and among the parts of
		/// the world's own buildings (see PrefabShapes)
		/// </summary>
		/// <returns>The ladders, sorted by where their feet are</returns>
		private static List<LadderRuns.Ladder> Find()
		{
			List<LadderRuns.Ladder> found = new List<LadderRuns.Ladder>();
			foreach (Piece piece in Piece.s_allPieces)
			{
				if (piece == null || piece.m_name == null || !Shapes.TryGetValue(piece.m_name, out Shape shape) || piece.m_nview == null || !piece.m_nview.IsValid())
				{
					continue;
				}
				found.Add(Standing(piece.transform, shape));
			}
			foreach (WearNTear part in WearNTear.s_allInstances)
			{
				ZNetView view = ((part != null) ? part.m_nview : null);
				if (view == null || !view.IsValid() || !PrefabShapes.TryGetValue(view.GetZDO().GetPrefab(), out Shape shape))
				{
					continue;
				}
				found.Add(Standing(part.transform, shape));
			}
			found.Sort((LadderRuns.Ladder a, LadderRuns.Ladder b) => (a.Foot.x != b.Foot.x) ? a.Foot.x.CompareTo(b.Foot.x) : ((a.Foot.z != b.Foot.z) ? a.Foot.z.CompareTo(b.Foot.z) : a.Foot.y.CompareTo(b.Foot.y)));
			return(found);
		}

		/// <summary>
		/// Gets where a ladder's foot and head are in the world
		/// </summary>
		/// <param name="ladder">The ladder's transform</param>
		/// <param name="shape">Where its foot and head are on it</param>
		/// <returns>The ladder</returns>
		private static LadderRuns.Ladder Standing(Transform ladder, Shape shape)
		{
			return(new LadderRuns.Ladder { Foot = ladder.TransformPoint(shape.Foot), Head = ladder.TransformPoint(shape.Head) });
		}

		/// <summary>
		/// Checks whether two looks found the same ladders
		/// </summary>
		/// <param name="a">One look's ladders, sorted</param>
		/// <param name="b">The other's, sorted the same way</param>
		/// <returns>True when they're the same, in the same spots</returns>
		private static bool Same(List<LadderRuns.Ladder> a, List<LadderRuns.Ladder> b)
		{
			if (a.Count != b.Count)
			{
				return(false);
			}
			for (int i = 0; i < a.Count; i++)
			{
				if (Vector3.Distance(a[i].Foot, b[i].Foot) > SameSpot || Vector3.Distance(a[i].Head, b[i].Head) > SameSpot)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Makes the links again for the ladders found - one for each run with a floor out from its foot and past its
		/// head, for each agent a viking walks as - and has the jumps near the links that changed looked for again (see
		/// JumpLinks.LookAgainNear). Writes to the log how many it made, the height each run with its foot sunk under a
		/// floor starts at, and where each run it left unlinked stands, which of its ends found no floor and what's there
		/// </summary>
		/// <param name="pathfinding">The game's pathfinding</param>
		private static void Link(Pathfinding pathfinding)
		{
			bool logged = (TestLog.On || Player.m_debugMode);
			List<LadderRuns.Ladder> before = new List<LadderRuns.Ladder>(links);
			RemoveLinks();
			List<LadderRuns.Ladder> runs = LadderRuns.Join(ladders);
			List<string> unlinked = new List<string>();
			List<string> sunk = new List<string>();
			foreach (LadderRuns.Ladder run in runs)
			{
				RunNote note = new RunNote { Run = run, Ladders = ladders.FindAll((LadderRuns.Ladder ladder) => LadderRuns.CarriesOn(run, ladder)).Count };
				notes.Add(note);
				bool hasBelow = FootFloor(run, out note.Below, out note.Sunk);
				bool hasAbove = HeadFloor(run, out note.Above);
				if (!hasBelow || !hasAbove)
				{
					note.Why = ((!hasBelow && !hasAbove) ? "no floor out from its foot or past its head" : (!hasBelow ? "no floor out from its foot" : "no floor past its head"));
					if (logged)
					{
						unlinked.Add("the run from " + Coords.Of(run.Foot, "F1") + " up to " + Coords.Of(run.Head, "F1") + ", " + note.Why + (!hasBelow ? " - " + FootNote(run) : ""));
					}
					continue;
				}
				links.Add(new LadderRuns.Ladder { Foot = note.Below, Head = note.Above });
				if (note.Sunk > 0f && logged)
				{
					sunk.Add("the run from " + Coords.Of(run.Foot, "F1") + " from " + note.Below.y.ToString("F1") + "m, " + note.Sunk.ToString("F1") + "m over its foot");
				}
				foreach (Pathfinding.AgentType agent in NavmeshRoofs.VikingAgents)
				{
					Pathfinding.AgentSettings settings = pathfinding.GetSettings(agent);
					if (settings == null)
					{
						continue;
					}
					NavMeshLinkInstance instance = NavMesh.AddLink(new NavMeshLinkData { startPosition = note.Below, endPosition = note.Above, width = 0f, costModifier = -1f, bidirectional = true, agentTypeID = settings.m_build.agentTypeID, area = LadderArea });
					if (NavMesh.IsLinkValid(instance))
					{
						instances.Add(instance);
						note.Made++;
					}
				}
			}
			JumpLinks.LookAgainNear(LadderRuns.ChangedEnds(before, links, EndMoved));
			if (logged)
			{
				Plugin.Log.LogInfo("Ladder: linked " + links.Count + " runs of the " + ladders.Count + " ladders loaded for the vikings to climb" + ((sunk.Count > 0) ? ", " + sunk.Count + " of them from the floor their foot is sunk into" : "") + ((unlinked.Count > 0) ? ", leaving " + unlinked.Count + " with no floor out from their foot or past their head" : "") + ((unlinked.Count > 0) ? " - unlinked: " + string.Join(" | ", unlinked) : "") + ((sunk.Count > 0) ? " - sunk: " + string.Join(" | ", sunk) : ""));
			}
		}

		/// <summary>
		/// Describes for the log what's out from a run's foot where no floor was found - the height of the ground there,
		/// and of the nearest surfaces over the foot and under it, from NoteReach over the run's head to NoteReach under
		/// its foot
		/// </summary>
		/// <param name="run">The run</param>
		/// <returns>The words, like "the ground there at 30.6m, the wood_floor 1.4m over its foot, nothing under it"</returns>
		private static string FootNote(LadderRuns.Ladder run)
		{
			Vector3 from = LadderRuns.Below(run);
			from.y = run.Head.y + NoteReach;
			string ground = ((ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(from, out float height)) ? "the ground there at " + height.ToString("F1") + "m" : "no ground loaded there");
			int count = Physics.RaycastNonAlloc(from, Vector3.down, surfaces, from.y - run.Foot.y + NoteReach, FloorMask(), QueryTriggerInteraction.Ignore);
			string over = "nothing over its foot";
			string under = "nothing under it";
			float overBy = float.MaxValue;
			float underBy = float.MaxValue;
			for (int i = 0; i < count; i++)
			{
				float by = surfaces[i].point.y - run.Foot.y;
				if (by > 0f && by < overBy)
				{
					overBy = by;
					over = "the " + SurfaceName(surfaces[i].collider) + " " + by.ToString("F1") + "m over its foot";
				}
				else if (by <= 0f && -by < underBy)
				{
					underBy = -by;
					under = "the " + SurfaceName(surfaces[i].collider) + " " + underBy.ToString("F1") + "m under it";
				}
			}
			return(ground + ", " + over + ", " + under);
		}

		/// <summary>
		/// Names what a surface belongs to, for the log
		/// </summary>
		/// <param name="collider">The surface's collider</param>
		/// <returns>The name of its piece's prefab, or "ground"</returns>
		private static string SurfaceName(Collider collider)
		{
			if (collider.GetComponentInParent<Heightmap>() != null)
			{
				return("ground");
			}
			ZNetView view = collider.GetComponentInParent<ZNetView>();
			return(Utils.GetPrefabName((view != null) ? view.gameObject : collider.gameObject));
		}

		/// <summary>
		/// Finds the floor a run's way up starts on, out from its foot (see LadderRuns.Below) - and for a run whose foot
		/// is sunk under a floor, like grausten steep stairs set into a stone floor or stepladders with a boardwalk or
		/// raised ground over their foot, the floor in front of where its steps come up out of it (see
		/// LadderRuns.SunkUnder), so the link starts on the floor rather than under it
		/// </summary>
		/// <param name="run">The run</param>
		/// <param name="floor">Set to where the way up starts on the floor</param>
		/// <param name="sunk">Set to how far the run's foot is sunk under that floor, in meters, or 0 when it isn't</param>
		/// <returns>False when there's no floor out from its foot</returns>
		private static bool FootFloor(LadderRuns.Ladder run, out Vector3 floor, out float sunk)
		{
			if (LadderRuns.SunkUnder(run, (Vector3 from) => SurfaceUnder(from, run.Foot.y), out floor))
			{
				sunk = floor.y - run.Foot.y;
				return(true);
			}
			sunk = 0f;
			return(Floor(LadderRuns.Below(run), out floor));
		}

		/// <summary>
		/// Gets the height of the highest surface under a point that isn't a ladder's - a ladder's steps stand well above
		/// its line, so one could pass for the floor in front of them
		/// </summary>
		/// <param name="from">The point</param>
		/// <param name="lowest">The lowest it looks</param>
		/// <returns>The height, or negative infinity when there's none down to the lowest</returns>
		private static float SurfaceUnder(Vector3 from, float lowest)
		{
			float highest = float.NegativeInfinity;
			if (from.y <= lowest)
			{
				return(highest);
			}
			int count = Physics.RaycastNonAlloc(from, Vector3.down, surfaces, from.y - lowest, FloorMask(), QueryTriggerInteraction.Ignore);
			for (int i = 0; i < count; i++)
			{
				if (surfaces[i].point.y > highest && !IsLadder(surfaces[i].collider))
				{
					highest = surfaces[i].point.y;
				}
			}
			return(highest);
		}

		/// <summary>
		/// Checks whether a collider is part of a ladder (see Shapes and PrefabShapes)
		/// </summary>
		/// <param name="collider">The collider</param>
		/// <returns>True when it is</returns>
		private static bool IsLadder(Collider collider)
		{
			Piece piece = collider.GetComponentInParent<Piece>();
			if (piece != null && piece.m_name != null && Shapes.ContainsKey(piece.m_name))
			{
				return(true);
			}
			ZNetView view = collider.GetComponentInParent<ZNetView>();
			return(view != null && view.IsValid() && PrefabShapes.ContainsKey(view.GetZDO().GetPrefab()));
		}

		/// <summary>
		/// Gets the layers of what can be stood on
		/// </summary>
		/// <returns>The layer mask</returns>
		private static int FloorMask()
		{
			if (floorMask == 0)
			{
				floorMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
			return(floorMask);
		}

		/// <summary>
		/// Finds the floor a run's way up ends on, past its head where a body has room (see LadderRuns.AboveWithRoom)
		/// </summary>
		/// <param name="run">The run</param>
		/// <param name="floor">Set to where the way up ends on the floor</param>
		/// <returns>False when there's no floor past its head</returns>
		private static bool HeadFloor(LadderRuns.Ladder run, out Vector3 floor)
		{
			Vector3 above = LadderRuns.AboveWithRoom(run, HasRoom);
			return(Floor(above, out floor));
		}

		/// <summary>
		/// Checks whether a spot by a ladder has a floor under it with room for a viking's body on it, so the navmesh
		/// reaches it
		/// </summary>
		/// <param name="spot">The spot, about at the floor's height</param>
		/// <returns>True when it does</returns>
		private static bool HasRoom(Vector3 spot)
		{
			if (!Floor(spot, out Vector3 floor))
			{
				return(false);
			}
			Vector3 low = floor + Vector3.up * (RoomStep + RoomRadius);
			Vector3 high = floor + Vector3.up * (RoomHeight - RoomRadius);
			return(!Physics.CheckCapsule(low, high, RoomRadius, FloorMask(), QueryTriggerInteraction.Ignore));
		}

		/// <summary>
		/// Finds the floor under a spot by a ladder, looking down from FloorAbove above it
		/// </summary>
		/// <param name="spot">The spot, about at the floor's height</param>
		/// <param name="floor">Set to where the floor is</param>
		/// <returns>False when there's none from where it looks down to FloorDrop - FloorAbove below the spot</returns>
		private static bool Floor(Vector3 spot, out Vector3 floor)
		{
			floor = spot;
			if (!Physics.Raycast(spot + Vector3.up * FloorAbove, Vector3.down, out RaycastHit hit, FloorDrop, FloorMask(), QueryTriggerInteraction.Ignore))
			{
				return(false);
			}
			floor = hit.point;
			return(true);
		}

		/// <summary>
		/// Gets the links made for the ladders in the last look, for Kriona Dev Tools to draw (see Link.LadderEnds)
		/// </summary>
		/// <returns>The links, each with its foot at the floor below and its head at the floor above</returns>
		public static IReadOnlyList<LadderRuns.Ladder> Links()
		{
			return(links);
		}

		/// <summary>
		/// Gets what became of each run in the last look, for LadderReport to describe
		/// </summary>
		/// <returns>The runs' notes</returns>
		internal static IReadOnlyList<RunNote> Notes()
		{
			return(notes);
		}

		/// <summary>
		/// The runs of the last look's notes, for NearestRunEnd to look through
		/// </summary>
		private static readonly List<LadderRuns.Ladder> noteRuns = new List<LadderRuns.Ladder>();

		/// <summary>
		/// Finds the run of the last look, linked or not, whose foot or head is nearest a point within a reach of it (see
		/// LadderRuns.NearestEnd), for the log
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="reach">How far from the point an end can be, in meters</param>
		/// <param name="head">Set to true when the nearest end is the run's head, and false when it's its foot</param>
		/// <param name="distance">Set to how far the end is from the point, in meters</param>
		/// <returns>The run's note, or null when no run's end is within reach</returns>
		internal static RunNote NearestRunEnd(Vector3 point, float reach, out bool head, out float distance)
		{
			noteRuns.Clear();
			foreach (RunNote note in notes)
			{
				noteRuns.Add(note.Run);
			}
			int index = LadderRuns.NearestEnd(noteRuns, point, reach, out head, out distance);
			return(((index < 0) ? null : notes[index]));
		}

		/// <summary>
		/// Gets how many ladders the last look found loaded
		/// </summary>
		/// <returns>How many</returns>
		internal static int LoadedCount()
		{
			return(ladders.Count);
		}

		/// <summary>
		/// Checks whether a viking stands on the steps of one of the linked runs, off the floors at its ends (see
		/// LadderRuns.OnRungs)
		/// </summary>
		/// <param name="point">Where it stands</param>
		/// <param name="link">Set to the run's link, its foot at the floor below and its head at the floor above</param>
		/// <returns>True when it's climbing one</returns>
		public static bool OnLadder(Vector3 point, out LadderRuns.Ladder link)
		{
			foreach (LadderRuns.Ladder each in links)
			{
				if (LadderRuns.OnRungs(each, point))
				{
					link = each;
					return(true);
				}
			}
			link = default(LadderRuns.Ladder);
			return(false);
		}

		/// <summary>
		/// Checks whether a viking stands on the steps of one of the linked runs or hops over them (see
		/// LadderRuns.OverRungs)
		/// </summary>
		/// <param name="point">Where it stands</param>
		/// <param name="link">Set to the run's link, its foot at the floor below and its head at the floor above</param>
		/// <returns>True when it's climbing one</returns>
		public static bool OverLadder(Vector3 point, out LadderRuns.Ladder link)
		{
			foreach (LadderRuns.Ladder each in links)
			{
				if (LadderRuns.OverRungs(each, point))
				{
					link = each;
					return(true);
				}
			}
			link = default(LadderRuns.Ladder);
			return(false);
		}

		/// <summary>
		/// Gets how many corners at the start of a viking's path its bend around fires leaves where they are (see
		/// FireSafety.BendPath) - the end of the run it's on the rungs of, when that's its path's first corner, since it
		/// climbs there along the run before walking on, and a corner moved or put before it would leave its path
		/// searched again from the run's end every update without getting anywhere (see LadderClimbPathPatch)
		/// </summary>
		/// <param name="feet">Where the viking stands</param>
		/// <param name="path">The corners of the path it found</param>
		/// <returns>1 when the run's end is kept, otherwise 0</returns>
		public static int CornersKept(Vector3 feet, List<Vector3> path)
		{
			if (path.Count == 0 || !OnLadder(feet, out LadderRuns.Ladder link) || !LadderRuns.HeadsForEnd(link, path[0]))
			{
				return(0);
			}
			return(1);
		}

		/// <summary>
		/// Finds the linked run a viking stands at the head of with its path going down it (see
		/// LadderRuns.HeldAtHeadGoingDown)
		/// </summary>
		/// <param name="feet">Where the viking stands</param>
		/// <param name="path">The corners of the path it's following</param>
		/// <param name="link">Set to the run's link, its foot at the floor below and its head at the floor above</param>
		/// <returns>True when there's one</returns>
		public static bool HeldAtHeadGoingDown(Vector3 feet, List<Vector3> path, out LadderRuns.Ladder link)
		{
			foreach (LadderRuns.Ladder each in links)
			{
				if (LadderRuns.HeldAtHeadGoingDown(each, feet, path))
				{
					link = each;
					return(true);
				}
			}
			link = default(LadderRuns.Ladder);
			return(false);
		}

		/// <summary>
		/// Checks whether a viking whose path goes up a linked run next has already passed the run's foot (see
		/// LadderRuns.PastFoot)
		/// </summary>
		/// <param name="feet">Where the viking stands</param>
		/// <param name="path">The corners of the path it's following</param>
		/// <returns>True when the path's first corner is the foot of a run it's past the foot of</returns>
		public static bool PastFoot(Vector3 feet, List<Vector3> path)
		{
			if (path.Count < 2)
			{
				return(false);
			}
			foreach (LadderRuns.Ladder each in links)
			{
				if (LadderRuns.PastFoot(each, feet, path[0], path[1]))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a viking at one end of a linked run, with its path going to the other next, is lined up to walk
		/// onto its ladders (see LadderRuns.LinedUp)
		/// </summary>
		/// <param name="feet">Where the viking stands, near its path's next corner seen from above</param>
		/// <param name="corner">Its path's next corner</param>
		/// <param name="after">The corner after that</param>
		/// <returns>True when the corners are a run's two ends and it's lined up with that run</returns>
		public static bool LinedUp(Vector3 feet, Vector3 corner, Vector3 after)
		{
			foreach (LadderRuns.Ladder each in links)
			{
				if (LadderRuns.LinedUp(each, feet, corner, after))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// How far from where it stands the game looks for the navmesh to start a creature's path from, one after another
		/// until it finds some, in meters (see Pathfinding.SnapToNavMesh)
		/// </summary>
		private static readonly float[] SnapRanges = { 1.5f, 3f, 6f, 12f };

		/// <summary>
		/// How often a viking finding its way from the same run's end toward the same spot again and again has it
		/// written to the log, in seconds, and how near the spot has to stay to be the same, in meters
		/// </summary>
		private const float PathLogInterval = 5f;
		private const float PathLogSameSpot = 1f;

		/// <summary>
		/// What a viking's last "Ladder path:" line was about - the run's end and the spot - when it was written, and how
		/// many searches from that end toward that spot it has made since
		/// </summary>
		private class PathLogNote
		{
			public Vector3 End = Vector3.positiveInfinity;
			public Vector3 Target = Vector3.positiveInfinity;
			public float At = float.NegativeInfinity;
			public int Since;
		}

		/// <summary>
		/// Each viking's last "Ladder path:" line, forgotten with its AI
		/// </summary>
		private static readonly ConditionalWeakTable<BaseAI, PathLogNote> pathLogNotes = new ConditionalWeakTable<BaseAI, PathLogNote>();

		/// <summary>
		/// Finds the way for a viking on a run's rungs to a spot from the run's end toward it (see FindFromRunEnd)
		/// rather than from where it stands - which the game would start from the nearest navmesh, often the floor at the
		/// run's foot or one beside the run, across a rail it can't step over - with that end first, so the viking climbs
		/// there along the run before walking on. Sets the AI's search the way the game's own does, and writes to the log
		/// where the game would have started it
		/// </summary>
		/// <param name="ai">The viking's AI</param>
		/// <param name="link">The run's link, its foot at the floor below and its head at the floor above</param>
		/// <param name="target">The spot</param>
		/// <returns>True when it found a way</returns>
		public static bool PathFromRunEnd(BaseAI ai, LadderRuns.Ladder link, Vector3 target)
		{
			ai.m_lastFindPathTarget = target;
			ai.m_lastFindPathTime = Time.time;
			bool found = FindFromRunEnd(link, target, ai.m_path, ai.m_pathAgentType, out Vector3 end);
			ai.m_lastFindPathResult = found;
			TestLog.Count("Ladder paths", (found ? "found from the end of the run a viking was on" : "not found from the end of the run a viking was on"));
			if (TestLog.On || Player.m_debugMode)
			{
				LogPathFromRunEnd(ai, link, end, target, found);
			}
			return(found);
		}

		/// <summary>
		/// The path from a run's other end, when the one from the end toward the spot turns back (see FindFromRunEnd)
		/// </summary>
		private static readonly List<Vector3> otherEndPath = new List<Vector3>();

		/// <summary>
		/// Finds the way from a run's end toward a spot (see LadderRuns.EndToward) into a path, with that end first, for a
		/// viking on or over the run's rungs to climb there along the run before walking on. When that way turns back
		/// along the run or one beside it (see LadderRuns.TurnsBack), like to a spot as high as the run's head but in
		/// another house, it's the way from the run's other end instead, as long as that one gets as near the spot without
		/// turning back itself
		/// </summary>
		/// <param name="link">The run's link, its foot at the floor below and its head at the floor above</param>
		/// <param name="target">The spot</param>
		/// <param name="path">Set to the path's corners</param>
		/// <param name="agent">The agent the viking walks as</param>
		/// <param name="end">Set to the run's end the way starts from</param>
		/// <returns>True when it found a way</returns>
		public static bool FindFromRunEnd(LadderRuns.Ladder link, Vector3 target, List<Vector3> path, Pathfinding.AgentType agent, out Vector3 end)
		{
			end = LadderRuns.EndToward(link, target);
			bool found = FindFromEnd(end, target, path, agent);
			bool fromHead = (end == link.Head);
			if (!found || !LadderRuns.TurnsBack(link, fromHead, path, links))
			{
				return(found);
			}
			Vector3 otherEnd = (fromHead ? link.Foot : link.Head);
			if (!FindFromEnd(otherEnd, target, otherEndPath, agent) || LadderRuns.TurnsBack(link, !fromHead, otherEndPath, links) || !LadderRuns.GetsAsNear(otherEndPath, path, target))
			{
				TestLog.Count("Ladder paths turning back at the run's end", "kept, with no better way from its other end");
				return(true);
			}
			TestLog.Count("Ladder paths turning back at the run's end", (fromHead ? "found from its foot instead" : "found from its head instead"));
			end = otherEnd;
			path.Clear();
			path.AddRange(otherEndPath);
			return(true);
		}

		/// <summary>
		/// Finds the way from a run's end to a spot into a path, with that end first
		/// </summary>
		/// <param name="end">The run's end</param>
		/// <param name="target">The spot</param>
		/// <param name="path">Set to the path's corners</param>
		/// <param name="agent">The agent the viking walks as</param>
		/// <returns>True when it found a way</returns>
		private static bool FindFromEnd(Vector3 end, Vector3 target, List<Vector3> path, Pathfinding.AgentType agent)
		{
			bool found = (Pathfinding.instance != null && Pathfinding.instance.GetPath(end, target, path, agent));
			if (found && (path.Count == 0 || Vector3.Distance(path[0], end) > LadderRuns.LinkEndReach))
			{
				path.Insert(0, end);
			}
			return(found);
		}

		/// <summary>
		/// Writes a "Ladder path:" line to the log for a viking's search from a run's end (see PathFromRunEnd) - at most
		/// every PathLogInterval seconds while it searches from the same end toward the same spot, telling how many times
		/// it searched since the last line
		/// </summary>
		/// <param name="ai">The viking's AI</param>
		/// <param name="link">The run's link, its foot at the floor below and its head at the floor above</param>
		/// <param name="end">The run's end it searched from</param>
		/// <param name="target">The spot</param>
		/// <param name="found">Whether it found a way</param>
		private static void LogPathFromRunEnd(BaseAI ai, LadderRuns.Ladder link, Vector3 end, Vector3 target, bool found)
		{
			PathLogNote note = pathLogNotes.GetOrCreateValue(ai);
			bool same = (note.End == end && Vector3.Distance(note.Target, target) < PathLogSameSpot);
			if (same && Time.time - note.At < PathLogInterval)
			{
				note.Since++;
				return;
			}
			string again = ((same && note.Since > 0) ? ", searched " + note.Since + " more times from there in the " + (Time.time - note.At).ToString("F0") + "s since its last line" : "");
			note.End = end;
			note.Target = target;
			note.At = Time.time;
			note.Since = 0;
			Vector3 feet = ai.transform.position;
			string head = ((end == link.Head) ? "head" : "foot");
			Plugin.Log.LogInfo("Ladder path: " + TestLog.Name(ai.m_character, "F1") + " on the rungs of the run from " + Coords.Of(link.Foot, "F1") + " to " + Coords.Of(link.Head, "F1") + " finds its way to " + Coords.Of(target, "F1") + " from the run's " + head + " at " + Coords.Of(end, "F1") + (found ? ", " + ai.m_path.Count + " corners" : ", finding none") + again + " - " + GameStartNote(ai, link, feet));
		}

		/// <summary>
		/// Describes for the log where the game would have started a viking's path from where it stands - the nearest
		/// navmesh within the first of SnapRanges that has any, and how far along the run and to its side that lies
		/// </summary>
		/// <param name="ai">The viking's AI</param>
		/// <param name="link">The run's link, its foot at the floor below and its head at the floor above</param>
		/// <param name="feet">Where the viking stands</param>
		/// <returns>The words, like "the game would have started it at (...), 1.3m to the run's side"</returns>
		private static string GameStartNote(BaseAI ai, LadderRuns.Ladder link, Vector3 feet)
		{
			Pathfinding.AgentSettings settings = ((Pathfinding.instance != null) ? Pathfinding.instance.GetSettings(ai.m_pathAgentType) : null);
			if (settings == null)
			{
				return("no navmesh to tell where the game would have started it");
			}
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = settings.m_areaMask };
			foreach (float range in SnapRanges)
			{
				if (NavMesh.SamplePosition(feet, out NavMeshHit hit, range, filter))
				{
					float along = LadderRuns.Along(link, hit.position, out float side);
					return("the game would have started it at " + Coords.Of(hit.position, "F1") + ", " + Vector3.Distance(feet, hit.position).ToString("F1") + "m from its feet, " + along.ToString("F1") + "m along the run's " + LadderRuns.Length(link).ToString("F1") + "m and " + side.ToString("F1") + "m to its side");
				}
			}
			return("the game would have found no navmesh within " + SnapRanges[SnapRanges.Length - 1].ToString("F0") + "m to start it from");
		}

		/// <summary>
		/// Finds the linked run nearest a point among those it's near (see LadderRuns.Near), for the log
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="reach">How far from a run's line it can be seen from above, and past its ends, in meters</param>
		/// <param name="rise">How far above or below its slope it can be, in meters</param>
		/// <param name="link">Set to the run's link, its foot at the floor below and its head at the floor above</param>
		/// <returns>True when it's near one</returns>
		public static bool NearLink(Vector3 point, float reach, float rise, out LadderRuns.Ladder link)
		{
			link = default(LadderRuns.Ladder);
			bool found = false;
			float best = float.MaxValue;
			foreach (LadderRuns.Ladder each in links)
			{
				if (!LadderRuns.Near(each, point, reach, rise))
				{
					continue;
				}
				LadderRuns.Along(each, point, out float side);
				if (side < best)
				{
					best = side;
					link = each;
					found = true;
				}
			}
			return(found);
		}

		/// <summary>
		/// Keeps the ends of the links in a path the game is cleaning up (see LadderRuns.KeepLinks)
		/// </summary>
		/// <param name="path">The path's corners</param>
		/// <param name="start">The corner it starts at</param>
		/// <param name="next">The corner it picked as the next to keep</param>
		/// <returns>The next corner to keep</returns>
		public static int KeepLinks(List<Vector3> path, int start, int next)
		{
			return((links.Count == 0) ? next : LadderRuns.KeepLinks(path, start, next, links));
		}

		/// <summary>
		/// Takes the links out of the navmesh
		/// </summary>
		private static void RemoveLinks()
		{
			foreach (NavMeshLinkInstance instance in instances)
			{
				NavMesh.RemoveLink(instance);
			}
			instances.Clear();
			links.Clear();
			notes.Clear();
		}

		/// <summary>
		/// Takes the links out and forgets the ladders found - as the world is left and the mod is turned off - so
		/// they're found and linked again once it's back
		/// </summary>
		public static void RemoveAll()
		{
			RemoveLinks();
			ladders = new List<LadderRuns.Ladder>();
			linkedIn = null;
			nextScan = 0f;
		}
	}
}
