using System;
using System.Collections.Generic;
using UnityEngine;

namespace BuildWater
{
	/// <summary>
	/// A placed water piece - water held in by what's around it, which drains away and is gone once anything leaves it
	/// open (see WaterSeal). Its water is the game's own, through the WaterVolumes on its children, so players swim and
	/// get wet in it and things float in it as in the hot tub. Water stacked on water shows only the top's surface, and
	/// every piece under it reports the top's level, so a player in two of them gets one level. Each piece shows its
	/// sides where no water is beside it, so water seen through a gap or a window has sides
	/// </summary>
	/// <remarks>
	/// The piece's owner looks for openings now and then, sooner when a water piece near it comes or goes, and at once
	/// when any other build piece near it is broken or taken down or a door near it swings open, but only once
	/// everything around it has loaded, and not while the player who placed it holds a building tool with build costs
	/// turned off, so they can fill an area before it runs. A piece that drains marks the time it started in its ZDO, so
	/// every player sees its water sink, and its owner destroys it once it's empty. A piece draining no longer holds in
	/// the pieces beside it, so the drain spreads through a pool from the opening. When a wall cuts across a piece and
	/// only part of it is held in, the owner marks the cells of the rest in its ZDO instead (see RemovedKey), and every
	/// player shows and swims in only the cells kept
	/// </remarks>
	internal class WaterBlock : MonoBehaviour
	{
		/// <summary>
		/// The piece's shape (see WaterShape), the renderer of its surface and the game's water volumes it's made of,
		/// set on the prefab
		/// </summary>
		public int m_shape;
		public MeshRenderer m_surface;
		public MeshFilter m_sides;
		public WaterVolume[] m_volumes;

		/// <summary>
		/// The ZDO key of when the piece started draining, in ZNet's time's ticks, which never changes since the world's
		/// ZDOs hold it
		/// </summary>
		internal static readonly int DrainKey = "kriona.BuildWater.drainStart".GetStableHashCode();

		/// <summary>
		/// The key on each player's own ZDO saying whether they have build costs turned off, which only an admin can
		/// do, so every player knows whether the builder's hammer holds the water - it never changes, since other
		/// players' copies of the mod read it
		/// </summary>
		internal static readonly int NoCostKey = "kriona.BuildWater.noCost".GetStableHashCode();

		/// <summary>
		/// The ZDO key of which of the piece's cells (see WaterGrid) are left out, poking out past what holds the rest in,
		/// one bit a cell, which its owner works out and every player shows - it never changes, since the world's ZDOs
		/// hold it
		/// </summary>
		internal static readonly int RemovedKey = "kriona.BuildWater.removed".GetStableHashCode();

		/// <summary>
		/// How often the owner looks for openings, how much later than that it may be so pieces don't all look at once,
		/// how soon it looks after a water piece near it comes or goes, how soon after any other build piece near it is
		/// broken or taken down - once that piece's colliders are gone - how soon after a door near it starts to open -
		/// once it has swung out of the doorway - and how long a piece waits after loading, all in seconds
		/// </summary>
		private const float CheckSeconds = 4f;
		private const float CheckJitter = 1f;
		private const float WakeSeconds = 0.4f;
		private const float PieceGoneSeconds = 0.1f;
		private const float DoorSwingSeconds = 1.2f;
		private const float SettleSeconds = 2f;

		/// <summary>
		/// How far from a build piece's middle water is woken when the piece is gone or the door opens, in meters - past
		/// the reach of the game's largest walls and gates
		/// </summary>
		private const float PieceReach = 3f;

		/// <summary>
		/// How long a piece takes to drain, in seconds
		/// </summary>
		private const float DrainSeconds = 1.5f;

		/// <summary>
		/// The most pieces that look for openings in one frame
		/// </summary>
		private const int ChecksPerFrame = 3;

		/// <summary>
		/// How far past a piece a point still counts as in it, so neighbors meet, and how far above its top another piece
		/// is looked for when finding whether it's covered, in meters
		/// </summary>
		private const float Slack = 0.02f;
		private const float CoverProbe = 0.05f;

		/// <summary>
		/// How far apart the points are that find whether a piece's top is covered, and the most length of each stretch of
		/// its sides that shows or doesn't, in meters
		/// </summary>
		private const float CoverSpacing = 0.25f;
		private const float SideSpacing = 0.25f;

		/// <summary>
		/// The size of the cells pieces are filed in, by where they reach, in meters
		/// </summary>
		private const float CellSize = 1f;

		/// <summary>
		/// Every water piece loaded, and the same filed by each cell they reach into
		/// </summary>
		private static readonly List<WaterBlock> all = new List<WaterBlock>();
		private static readonly Dictionary<long, List<WaterBlock>> cells = new Dictionary<long, List<WaterBlock>>();

		/// <summary>
		/// Where the next frame starts going through the pieces, so each gets its turn to look for openings
		/// </summary>
		private static int start;

		/// <summary>
		/// The points that find whether a shape's top is covered, made the first time they're asked for
		/// </summary>
		private static readonly Dictionary<WaterShape, List<Vector2>> coverSamples = new Dictionary<WaterShape, List<Vector2>>();

		/// <summary>
		/// The stretches of each shape's sides that show or don't, made the first time they're asked for
		/// </summary>
		private static readonly Dictionary<WaterShape, List<EdgeSample>> sideStretches = new Dictionary<WaterShape, List<EdgeSample>>();

		private ZNetView view;
		private Piece piece;
		private WaterShape shape;

		/// <summary>
		/// Whether it's a placed piece with a ZDO, rather than the placement ghost or the prefab
		/// </summary>
		private bool live;

		/// <summary>
		/// When it loaded and when it next looks for openings, by Time.time
		/// </summary>
		private float born;
		private float nextCheck;

		/// <summary>
		/// Whether what's above it may have changed, so its level and surface are worked out again
		/// </summary>
		private bool coverDirty = true;

		/// <summary>
		/// The level of the water's top it reports, in world space
		/// </summary>
		private float level;

		/// <summary>
		/// When it started draining, in ZNet's time's ticks, or 0 while it isn't
		/// </summary>
		private long drainStart;

		/// <summary>
		/// The box it fills in world space, and the cells it's filed in
		/// </summary>
		private Bounds bounds;
		private readonly List<long> filed = new List<long>();

		/// <summary>
		/// The piece's own mesh of the sides it shows, made the first time any shows, and which stretches of its sides
		/// show - those with no water beside them
		/// </summary>
		private Mesh sidesMesh;
		private bool[] shownSides;

		/// <summary>
		/// Which of the piece's cells are left out, or null when none is, as last read from its ZDO, and the ZDO's
		/// data revision then
		/// </summary>
		private bool[] removed;
		private byte[] removedBytes = new byte[0];
		private uint readRevision = uint.MaxValue;

		/// <summary>
		/// The prefab's surface, shown while no cell is left out, the piece's own surface and water volumes holding
		/// only the cells kept while some are, and the water volumes in use
		/// </summary>
		private Mesh wholeSurface;
		private Mesh keptSurface;
		private readonly List<GameObject> keptVolumes = new List<GameObject>();
		private readonly List<WaterVolume> volumes = new List<WaterVolume>();

		/// <summary>
		/// The piece's shape
		/// </summary>
		internal WaterShape Shape => shape;

		/// <summary>
		/// Whether it's a placed piece, rather than the placement ghost
		/// </summary>
		internal bool Live => live;

		/// <summary>
		/// The level of the water's top the piece reports, in world space - the top of the water stacked on it, when it's
		/// covered
		/// </summary>
		internal float Level => level;

		/// <summary>
		/// Whether any water piece is loaded, so what looks for built water can skip looking when none is
		/// </summary>
		internal static bool Any => all.Count > 0;

		/// <summary>
		/// Whether a point is under built water - in a piece that isn't draining, and below the level it reports
		/// </summary>
		/// <param name="point">The point, in world space</param>
		/// <returns>True when it is</returns>
		internal static bool UnderWater(Vector3 point)
		{
			if (all.Count == 0)
			{
				return(false);
			}
			WaterBlock block = FindAt(point, null);
			return(block != null && point.y < block.level);
		}

		/// <summary>
		/// The top of the piece itself, in world space
		/// </summary>
		private float Top => transform.position.y + WaterShapes.Height;

		/// <summary>
		/// Files a placed piece with the others and has the pieces around it look at it soon
		/// </summary>
		private void Awake()
		{
			view = GetComponent<ZNetView>();
			piece = GetComponent<Piece>();
			shape = (WaterShape)m_shape;
			level = Top;
			if (m_volumes != null)
			{
				volumes.AddRange(m_volumes);
			}
			MeshFilter surfaceFilter = ((m_surface != null) ? m_surface.GetComponent<MeshFilter>() : null);
			wholeSurface = ((surfaceFilter != null) ? surfaceFilter.sharedMesh : null);
			if (view == null || view.GetZDO() == null)
			{
				return;
			}
			live = true;
			born = Time.time;
			nextCheck = born + SettleSeconds + UnityEngine.Random.Range(0f, CheckJitter);
			bounds = WorldBounds();
			File();
			WakeNear(bounds);
		}

		/// <summary>
		/// Takes the piece out of the others' files and has the pieces around it look again soon
		/// </summary>
		private void OnDestroy()
		{
			if (!live)
			{
				return;
			}
			live = false;
			Unfile();
			WakeNear(bounds);
			if (sidesMesh != null)
			{
				Destroy(sidesMesh);
			}
			DropKept();
		}

		/// <summary>
		/// Runs every loaded piece for a frame - showing its level and draining it, and having a few of those due look
		/// for openings
		/// </summary>
		public static void Step()
		{
			ShareNoCost();
			if (all.Count == 0)
			{
				return;
			}
			float now = Time.time;
			int checks = 0;
			int count = all.Count;
			start = start % count;
			for (int i = 0; i < count && i < all.Count; i++)
			{
				WaterBlock block = all[(start + i) % all.Count];
				if (block != null && block.Tick(now, checks < ChecksPerFrame))
				{
					checks++;
				}
			}
			start++;
		}

		/// <summary>
		/// Runs the piece for a frame
		/// </summary>
		/// <param name="now">Time.time</param>
		/// <param name="mayCheck">Whether it may look for openings this frame when it's due</param>
		/// <returns>True when it looked for openings</returns>
		private bool Tick(float now, bool mayCheck)
		{
			if (view == null || !view.IsValid())
			{
				return(false);
			}
			ZDO zdo = view.GetZDO();
			if (zdo.DataRevision != readRevision)
			{
				readRevision = zdo.DataRevision;
				ReadRemoved(zdo);
			}
			long drain = zdo.GetLong(DrainKey, 0L);
			if (drain != drainStart)
			{
				bool started = (drainStart == 0L);
				drainStart = drain;
				if (started)
				{
					WakeNear(bounds);
				}
			}
			if (drainStart != 0L)
			{
				Drain();
				return(false);
			}
			if (coverDirty)
			{
				coverDirty = false;
				Recover();
			}
			if (!mayCheck || now < nextCheck)
			{
				return(false);
			}
			nextCheck = now + CheckSeconds + UnityEngine.Random.Range(0f, CheckJitter);
			Recover();
			if (!MayCheck())
			{
				return(true);
			}
			if (!WaterSeal.Sealed(this, out bool[] cut, out Vector3 opening, out Vector3 outward))
			{
				Plugin.Log.LogInfo(piece.m_name + " at " + transform.position.ToString("F2") + " drains through an opening at " + opening.ToString("F2") + ", facing " + outward.ToString("F2"));
				zdo.Set(DrainKey, ZNet.instance.GetTime().Ticks);
				return(true);
			}
			byte[] bytes = WaterGrid.Pack(cut);
			if (!WaterGrid.SameBytes(bytes, removedBytes))
			{
				zdo.Set(RemovedKey, bytes);
			}
			return(true);
		}

		/// <summary>
		/// Whether this player looks for the piece's openings now - as its owner, on a client, once it's settled, while
		/// the player who placed it isn't holding a building tool and once everything around it has loaded
		/// </summary>
		/// <returns>True when it does</returns>
		private bool MayCheck()
		{
			if (!view.IsOwner() || ZNet.instance == null || ZNet.instance.IsDedicated() || Time.time - born < SettleSeconds)
			{
				return(false);
			}
			return(!CreatorBuilding() && AreaReady());
		}

		/// <summary>
		/// Lowers the water as it drains, and destroys the piece once it's empty when this player owns it
		/// </summary>
		private void Drain()
		{
			double seconds = (ZNet.instance.GetTime() - new DateTime(drainStart)).TotalSeconds;
			float drained = Mathf.Clamp01((float)seconds / DrainSeconds);
			SetLevel(Top - (drained * WaterShapes.Height), drained < 1f);
			if (drained >= 1f && view.IsOwner())
			{
				ZNetScene.instance.Destroy(gameObject);
			}
		}

		/// <summary>
		/// Works out the piece's level, whether its surface shows and which of its sides show - under water all across
		/// its top, it reports the level of the water above and shows no surface of its own
		/// </summary>
		private void Recover()
		{
			ShowSides();
			if (Covered(out float above))
			{
				SetLevel(Mathf.Max(Top, above), false);
			}
			else
			{
				SetLevel(Top, true);
			}
		}

		/// <summary>
		/// Shows the stretches of the piece's sides with no water beside them, not draining, and hides the rest, laying
		/// its mesh of sides anew when that changes
		/// </summary>
		private void ShowSides()
		{
			if (m_sides == null)
			{
				return;
			}
			if (!sideStretches.TryGetValue(shape, out List<EdgeSample> stretches))
			{
				stretches = WaterShapes.EdgeSamples(shape, SideSpacing);
				sideStretches[shape] = stretches;
			}
			bool[] shown = new bool[stretches.Count];
			bool changed = (shownSides == null || shownSides.Length != shown.Length);
			for (int i = 0; i < stretches.Count; i++)
			{
				EdgeSample stretch = stretches[i];
				Vector3 outward = transform.TransformDirection(new Vector3(stretch.Normal.x, 0f, stretch.Normal.y));
				Vector3 beside = transform.TransformPoint(new Vector3(stretch.Point.x, WaterShapes.Height * 0.5f, stretch.Point.y)) + (outward * CoverProbe);
				shown[i] = (!CellRemoved(stretch.Point - (stretch.Normal * 0.001f)) && FindAt(beside, this) == null);
				changed = (changed || shownSides[i] != shown[i]);
			}
			if (!changed)
			{
				return;
			}
			shownSides = shown;
			if (sidesMesh == null)
			{
				sidesMesh = new Mesh();
				sidesMesh.name = "BuildWater sides";
				m_sides.sharedMesh = sidesMesh;
			}
			WaterMeshes.Sides(sidesMesh, stretches, shown);
		}

		/// <summary>
		/// Whether other pieces of water, not draining, cover the piece's top all across
		/// </summary>
		/// <param name="above">Set to the highest level those pieces report</param>
		/// <returns>True when they do</returns>
		private bool Covered(out float above)
		{
			above = float.MinValue;
			if (!coverSamples.TryGetValue(shape, out List<Vector2> samples))
			{
				samples = WaterShapes.AreaSamples(shape, CoverSpacing);
				coverSamples[shape] = samples;
			}
			foreach (Vector2 sample in samples)
			{
				WaterBlock over = FindAt(transform.TransformPoint(new Vector3(sample.x, WaterShapes.Height + CoverProbe, sample.y)), this);
				if (over == null)
				{
					return(false);
				}
				above = Mathf.Max(above, over.level);
			}
			return(samples.Count > 0);
		}

		/// <summary>
		/// Sets the level the piece reports and where its surface is drawn
		/// </summary>
		/// <param name="height">The level, in world space</param>
		/// <param name="showSurface">Whether its surface shows</param>
		private void SetLevel(float height, bool showSurface)
		{
			level = height;
			foreach (WaterVolume volume in volumes)
			{
				if (volume != null)
				{
					volume.m_surfaceOffset = height - volume.transform.position.y;
				}
			}
			if (m_surface != null)
			{
				m_surface.enabled = showSurface;
				Vector3 position = m_surface.transform.position;
				m_surface.transform.position = new Vector3(position.x, height, position.z);
			}
			if (m_sides != null)
			{
				// The sides reach the piece's own top at most, since the water above shows its own
				float filled = Mathf.Clamp01((height - transform.position.y) / WaterShapes.Height);
				m_sides.transform.localScale = new Vector3(1f, filled, 1f);
				MeshRenderer sides = m_sides.GetComponent<MeshRenderer>();
				if (sides != null)
				{
					sides.enabled = (filled > 0.001f);
				}
			}
		}

		/// <summary>
		/// Puts on this player's own ZDO whether they have build costs turned off, when it changed (see NoCostKey)
		/// </summary>
		private static void ShareNoCost()
		{
			Player player = Player.m_localPlayer;
			ZDO zdo = ((player != null && player.m_nview != null) ? player.m_nview.GetZDO() : null);
			if (zdo == null || !player.m_nview.IsOwner())
			{
				return;
			}
			bool noCost = player.NoCostCheat();
			if (zdo.GetBool(NoCostKey) != noCost)
			{
				zdo.Set(NoCostKey, noCost);
			}
		}

		/// <summary>
		/// Whether the player who placed the piece is here, has build costs turned off as only an admin can, and holds a
		/// building tool, like the hammer or a blueprint tool - read from their ZDO, so it's known for every player
		/// </summary>
		/// <returns>True when they are</returns>
		private bool CreatorBuilding()
		{
			long creator = piece.GetCreator();
			if (creator == 0L || ObjectDB.instance == null)
			{
				return(false);
			}
			foreach (Player player in Player.GetAllPlayers())
			{
				if (player == null || player.GetPlayerID() != creator)
				{
					continue;
				}
				ZDO zdo = ((player.m_nview != null) ? player.m_nview.GetZDO() : null);
				if (zdo == null || !zdo.GetBool(NoCostKey))
				{
					return(false);
				}
				int item = zdo.GetInt(ZDOVars.s_rightItem);
				GameObject prefab = ((item != 0) ? ObjectDB.instance.GetItemPrefab(item) : null);
				ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
				return(drop != null && drop.m_itemData.m_shared.m_buildPieces != null);
			}
			return(false);
		}

		/// <summary>
		/// Whether everything around the piece has loaded - its zone and every zone beside it are inside the area this
		/// player keeps loaded, and every object in them has been made - so nothing that holds it in is still missing
		/// </summary>
		/// <returns>True when it has</returns>
		private bool AreaReady()
		{
			Vector3 position = transform.position;
			Vector2s zone = ZoneSystem.GetZone(position);
			Vector3 reference = ZNet.instance.GetReferencePosition();
			for (int x = -1; x <= 1; x++)
			{
				for (int z = -1; z <= 1; z++)
				{
					Vector3 center = ZoneSystem.GetZonePos(new Vector2s(zone.x + x, zone.y + z));
					if (!ZNetScene.InActiveArea(center, reference))
					{
						return(false);
					}
				}
			}
			return(ZNetScene.instance.IsAreaReady(position));
		}

		/// <summary>
		/// The box the piece fills, in world space
		/// </summary>
		/// <returns>The box</returns>
		private Bounds WorldBounds()
		{
			float half = WaterShapes.HalfSize(shape);
			Bounds box = new Bounds(transform.position, Vector3.zero);
			for (int x = -1; x <= 1; x += 2)
			{
				for (int z = -1; z <= 1; z += 2)
				{
					box.Encapsulate(transform.TransformPoint(new Vector3(x * half, 0f, z * half)));
					box.Encapsulate(transform.TransformPoint(new Vector3(x * half, WaterShapes.Height, z * half)));
				}
			}
			return(box);
		}

		/// <summary>
		/// Whether a point is in the piece, or within Slack of it
		/// </summary>
		/// <param name="point">The point, in world space</param>
		/// <returns>True when it is</returns>
		private bool Holds(Vector3 point)
		{
			Vector3 local = transform.InverseTransformPoint(point);
			if (local.y < -Slack || local.y > WaterShapes.Height + Slack)
			{
				return(false);
			}
			Vector2 flat = new Vector2(local.x, local.z);
			return(WaterShapes.Contains(shape, flat, Slack) && !CellRemoved(flat));
		}

		/// <summary>
		/// Whether the cell a point is in is left out, poking out past what holds the rest of the piece in
		/// </summary>
		/// <param name="point">The point, on the piece's ground plane</param>
		/// <returns>True when it is</returns>
		private bool CellRemoved(Vector2 point)
		{
			if (removed == null)
			{
				return(false);
			}
			int cell = WaterGrid.For(shape).Nearest(point);
			return(cell >= 0 && cell < removed.Length && removed[cell]);
		}

		/// <summary>
		/// Reads which cells are left out from the piece's ZDO and, when that changed, shows only the cells kept and lets
		/// players swim only in them, and has the pieces around it look again
		/// </summary>
		/// <param name="zdo">The piece's ZDO</param>
		private void ReadRemoved(ZDO zdo)
		{
			byte[] bytes = zdo.GetByteArray(RemovedKey) ?? new byte[0];
			if (WaterGrid.SameBytes(bytes, removedBytes))
			{
				return;
			}
			removedBytes = bytes;
			WaterGrid grid = WaterGrid.For(shape);
			removed = WaterGrid.Unpack(bytes, grid.Count);
			ShowKept(grid);
			coverDirty = true;
			WakeNear(bounds);
		}

		/// <summary>
		/// Shows the whole piece while no cell is left out, or else a surface and water volumes of the cells kept,
		/// disabling the prefab's water volumes
		/// </summary>
		/// <param name="grid">The piece's grid</param>
		private void ShowKept(WaterGrid grid)
		{
			DropKept();
			volumes.Clear();
			bool whole = (removed == null);
			if (m_volumes != null)
			{
				foreach (WaterVolume volume in m_volumes)
				{
					if (volume != null)
					{
						volume.gameObject.SetActive(whole);
						if (whole)
						{
							volumes.Add(volume);
						}
					}
				}
			}
			MeshFilter surfaceFilter = ((m_surface != null) ? m_surface.GetComponent<MeshFilter>() : null);
			if (whole)
			{
				if (surfaceFilter != null)
				{
					surfaceFilter.sharedMesh = wholeSurface;
				}
				return;
			}
			bool[] kept = new bool[grid.Count];
			for (int i = 0; i < grid.Count; i++)
			{
				kept[i] = !removed[i];
			}
			if (surfaceFilter != null)
			{
				keptSurface = WaterMeshes.Surface(grid, kept);
				surfaceFilter.sharedMesh = keptSurface;
			}
			WaterVolume template = ((m_volumes != null && m_volumes.Length > 0) ? m_volumes[0] : null);
			if (template == null)
			{
				return;
			}
			foreach (Rect rectangle in grid.Cover(kept))
			{
				GameObject copy = Instantiate(template.gameObject, transform);
				copy.name = "kept water volume";
				copy.transform.localPosition = template.transform.localPosition;
				copy.transform.localRotation = template.transform.localRotation;
				MeshCollider collider = copy.GetComponent<MeshCollider>();
				if (collider != null)
				{
					collider.sharedMesh = WaterMeshes.Prism(new List<Vector2>
					{
						new Vector2(rectangle.xMin, rectangle.yMin),
						new Vector2(rectangle.xMax, rectangle.yMin),
						new Vector2(rectangle.xMax, rectangle.yMax),
						new Vector2(rectangle.xMin, rectangle.yMax)
					});
				}
				copy.SetActive(true);
				keptVolumes.Add(copy);
				WaterVolume volume = copy.GetComponent<WaterVolume>();
				if (volume != null)
				{
					volumes.Add(volume);
				}
			}
		}

		/// <summary>
		/// Destroys the piece's own surface and water volumes of the cells kept, with their meshes
		/// </summary>
		private void DropKept()
		{
			if (keptSurface != null)
			{
				Destroy(keptSurface);
				keptSurface = null;
			}
			foreach (GameObject copy in keptVolumes)
			{
				if (copy == null)
				{
					continue;
				}
				MeshCollider collider = copy.GetComponent<MeshCollider>();
				if (collider != null && collider.sharedMesh != null)
				{
					Destroy(collider.sharedMesh);
				}
				Destroy(copy);
			}
			keptVolumes.Clear();
		}

		/// <summary>
		/// Finds a water piece a point is in, leaving out one piece and any draining
		/// </summary>
		/// <param name="point">The point, in world space</param>
		/// <param name="except">The piece left out, or null</param>
		/// <returns>The piece, or null when the point isn't in water</returns>
		internal static WaterBlock FindAt(Vector3 point, WaterBlock except)
		{
			if (!cells.TryGetValue(CellKey(Mathf.FloorToInt(point.x / CellSize), Mathf.FloorToInt(point.z / CellSize)), out List<WaterBlock> filed))
			{
				return(null);
			}
			foreach (WaterBlock block in filed)
			{
				if (block != except && block.drainStart == 0L && block.Holds(point))
				{
					return(block);
				}
			}
			return(null);
		}

		/// <summary>
		/// Has the water near a build piece that's gone look for openings at once, unless it's water itself or the
		/// placement ghost - those the piece held in drain unless the player who placed them still holds a building tool
		/// </summary>
		/// <param name="piece">The piece, as it's destroyed</param>
		public static void PieceGone(Piece piece)
		{
			if (all.Count == 0 || piece == null || WaterPieces.IsWater(piece) || Player.IsPlacementGhost(piece.gameObject))
			{
				return;
			}
			WakeNear(new Bounds(piece.transform.position, Vector3.one * (2f * PieceReach)), PieceGoneSeconds);
		}

		/// <summary>
		/// Has the water near a door that's opening look for openings once the door has swung out of the way, so it
		/// drains through the doorway unless the player who placed it still holds a building tool
		/// </summary>
		/// <param name="door">The door, as it starts to open</param>
		public static void DoorOpening(Door door)
		{
			if (all.Count == 0 || door == null)
			{
				return;
			}
			WakeNear(new Bounds(door.transform.position, Vector3.one * (2f * PieceReach)), DoorSwingSeconds);
		}

		/// <summary>
		/// Has the pieces near a box work out their level again and look for openings soon
		/// </summary>
		/// <param name="box">The box, in world space</param>
		/// <param name="delay">How soon they look, in seconds</param>
		private static void WakeNear(Bounds box, float delay = WakeSeconds)
		{
			box.Expand(1f);
			float soon = Time.time + delay;
			foreach (WaterBlock block in all)
			{
				if (block != null && block.bounds.Intersects(box))
				{
					block.coverDirty = true;
					block.nextCheck = Mathf.Min(block.nextCheck, soon);
				}
			}
		}

		/// <summary>
		/// Files the piece with the others, in every cell it reaches into
		/// </summary>
		private void File()
		{
			all.Add(this);
			int minX = Mathf.FloorToInt((bounds.min.x - Slack) / CellSize);
			int maxX = Mathf.FloorToInt((bounds.max.x + Slack) / CellSize);
			int minZ = Mathf.FloorToInt((bounds.min.z - Slack) / CellSize);
			int maxZ = Mathf.FloorToInt((bounds.max.z + Slack) / CellSize);
			for (int x = minX; x <= maxX; x++)
			{
				for (int z = minZ; z <= maxZ; z++)
				{
					long key = CellKey(x, z);
					if (!cells.TryGetValue(key, out List<WaterBlock> list))
					{
						list = new List<WaterBlock>();
						cells[key] = list;
					}
					list.Add(this);
					filed.Add(key);
				}
			}
		}

		/// <summary>
		/// Takes the piece out of the files
		/// </summary>
		private void Unfile()
		{
			all.Remove(this);
			foreach (long key in filed)
			{
				if (cells.TryGetValue(key, out List<WaterBlock> list))
				{
					list.Remove(this);
					if (list.Count == 0)
					{
						cells.Remove(key);
					}
				}
			}
			filed.Clear();
		}

		/// <summary>
		/// The key of a cell
		/// </summary>
		/// <param name="x">The cell's column along x</param>
		/// <param name="z">The cell's column along z</param>
		/// <returns>The key</returns>
		internal static long CellKey(int x, int z)
		{
			return(((long)x << 32) ^ (uint)z);
		}
	}
}
