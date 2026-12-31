using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Kriona.Ground;
using Kriona.Vikings;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Makes roofs costly to walk on in the navmesh, so creatures go around a house rather than over it when they can,
	/// and the flames of fires far more so, so they go around a fire rather than through it
	/// </summary>
	/// <remarks>
	/// Each tile's roof colliders are built into a navmesh area of their own with a high cost. Roofs stay walkable, so a
	/// creature still climbs one when that's the only way to its target - except a village's PC viking out of a fight,
	/// whose AI leaves the roof area out altogether (see StartAvoiding and VikingCore.AvoidsRoofs). Every agent but the fish walks any area, and
	/// the fish's areas leave this one out, but a creature that can't walk has its sources built as not walkable, which
	/// is left alone
	/// </remarks>
	internal static class NavmeshRoofs
	{
		/// <summary>
		/// The navmesh area roofs are built into, after the game's Default, Not Walkable, Jump and Water areas
		/// </summary>
		public const int RoofArea = 4;

		/// <summary>
		/// What a meter of roof costs to walk compared to a meter of open ground - below the game's water, which costs
		/// 100
		/// </summary>
		private const float RoofCost = 30f;

		/// <summary>
		/// How far past the low edge and the ends of a roof that comes down to the ground the ground is built into the
		/// roof area, in meters - so a path around it keeps a step clear of its edge rather than running along it, where
		/// the game's AI, cutting the path's corners by up to a meter, would walk up onto it
		/// </summary>
		private const float RoofEdgeMargin = 1f;

		/// <summary>
		/// How far above the ground under it a roof's low edge can be and still count as coming down to the ground, and
		/// how far below and above the edge and the ground the strip around it reaches, in meters
		/// </summary>
		private const float RoofEdgeGround = 0.5f;
		private const float RoofEdgeReach = 0.5f;

		/// <summary>
		/// How much a roof piece rises from its lowest corner to its highest to count as sloped, and how far apart, seen
		/// from above, its low and high corners have to be for its low side to be found, in meters
		/// </summary>
		private const float RoofEdgeMinRise = 0.25f;
		private const float RoofEdgeMinRun = 0.25f;

		/// <summary>
		/// The text in the prefab name of a piece that's a wall under a roof's slope, like a gable, rather than the roof
		/// itself - left without a strip, since a doorway can stand right beside one
		/// </summary>
		private const string WallName = "wall";

		/// <summary>
		/// The navmesh area the ground in a fire's flames is built into, what a meter of it costs to walk compared to a
		/// meter of open ground, how far past the flames it reaches and how far above and below the fire, in meters - so
		/// other creatures' paths go around a fire, and a viking's leave it out (see VikingCore.AvoidedAreas), even where
		/// a hearth is set in the floor with its top flush with it. A viking feeds a fire or cooks over it from past it
		/// (see FireSafety.StandOff). Only a fire whose flames burn is built in - a wall torch or standing torch hurts
		/// no one, and the floor or stairs it's mounted over stay open
		/// </summary>
		public const int FireArea = 5;
		private const float FireCost = 500f;
		internal const float FireMargin = 0.5f;
		private const float FireHeight = 4f;

		/// <summary>
		/// How far from where it stands any fire's area can reach across the ground, in meters - the bonfire's flames
		/// reach 1.8m and its area FireMargin past them, with room to spare for bigger fires - so the fires too far from a
		/// navmesh tile to reach into it are passed over before their components are looked up (see MarkFires)
		/// </summary>
		private const float MaxFlameReach = 5f;

		/// <summary>
		/// The area the game builds walkable sources into
		/// </summary>
		private const int DefaultArea = 0;

		/// <summary>
		/// The text in the prefab name of every roof piece
		/// </summary>
		private const string RoofName = "roof";

		/// <summary>
		/// Whether each piece collider seen so far is part of a roof, held as Roof or NotRoof
		/// </summary>
		private static readonly ConditionalWeakTable<Collider, object> roofColliders = new ConditionalWeakTable<Collider, object>();
		private static readonly object Roof = new object();
		private static readonly object NotRoof = new object();

		/// <summary>
		/// The layer building pieces are on, looked up on first use
		/// </summary>
		private static int pieceLayer = -1;

		/// <summary>
		/// Whether the roof area's cost has been set
		/// </summary>
		private static bool costSet;
		private static bool fireCostSet;

		/// <summary>
		/// The agents a viking walks as (see VikingCore.UpdatePathing), and their area masks while areas are
		/// left out of them, to put back after
		/// </summary>
		internal static readonly Pathfinding.AgentType[] VikingAgents = new[] { Pathfinding.AgentType.Humanoid, Pathfinding.AgentType.HumanoidAvoidWater };
		private static readonly int[] savedMasks = new int[VikingAgents.Length];
		private static bool avoiding;

		/// <summary>
		/// How far below a point the ground is looked for when checking whether it's a roof, in meters
		/// </summary>
		private const float GroundCheck = 1.5f;

		/// <summary>
		/// How far from a point the navmesh it stands on is looked for when finding its area, in meters
		/// </summary>
		private const float AreaUnderReach = 0.5f;

		/// <summary>
		/// The layers of what can be stood on
		/// </summary>
		private static int groundMask;

		/// <summary>
		/// Leaves navmesh areas out of the paths, valid spots and path checks of every humanoid walking as a viking does,
		/// and lets others in, until StopAvoiding - for a viking's AI update, so it keeps off the lava, the boiling sea
		/// (see DangerousGround) and fires' flames and, in a village while it's out of a fight, off roofs, rather than only preferring
		/// to, and climbs the ladders no other humanoid does (see LadderLinks)
		/// </summary>
		/// <remarks>
		/// The game keeps one area mask for each kind of agent, so it's changed just while the viking's AI runs and put
		/// back after, the same way a viking's ranged weapon is tuned for its AI
		/// </remarks>
		/// <param name="areas">The areas left out, as a navmesh area mask</param>
		/// <param name="added">The areas let in, as a navmesh area mask</param>
		public static void StartAvoiding(int areas, int added)
		{
			if (avoiding || Pathfinding.instance == null)
			{
				return;
			}
			for (int i = 0; i < VikingAgents.Length; i++)
			{
				Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(VikingAgents[i]);
				if (settings != null)
				{
					savedMasks[i] = settings.m_areaMask;
					settings.m_areaMask = (savedMasks[i] | added) & ~areas;
				}
			}
			avoiding = true;
		}

		/// <summary>
		/// Finds which of some navmesh areas a creature walking as an agent stands in - the area of the nearest navmesh
		/// within AreaUnderReach of a point, among them
		/// </summary>
		/// <param name="point">Where the creature stands</param>
		/// <param name="agent">The agent it walks as</param>
		/// <param name="areas">The areas looked for, as a navmesh area mask</param>
		/// <returns>The area it stands in, as a navmesh area mask, or 0 when it stands in none of them</returns>
		public static int AreasUnder(Vector3 point, Pathfinding.AgentType agent, int areas)
		{
			if (Pathfinding.instance == null)
			{
				return(0);
			}
			Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(agent);
			if (settings == null)
			{
				return(0);
			}
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = areas };
			if (!NavMesh.SamplePosition(point, out NavMeshHit hit, AreaUnderReach, filter))
			{
				return(0);
			}
			return(hit.mask & areas);
		}

		/// <summary>
		/// Checks whether something standing at a point can reach into a navmesh tile across the ground - whether the
		/// point lies within reach of the tile's bounds, seen from above - so an area it marks is built into a tile past
		/// the one it stands in when it reaches across the edge between them
		/// </summary>
		/// <param name="tile">The tile's bounds, in the world</param>
		/// <param name="point">Where it stands</param>
		/// <param name="reach">How far from the point it reaches across the ground, in meters</param>
		/// <returns>True when it can</returns>
		internal static bool Reaches(Bounds tile, Vector3 point, float reach)
		{
			Vector3 min = tile.min;
			Vector3 max = tile.max;
			return(point.x >= min.x - reach && point.x <= max.x + reach && point.z >= min.z - reach && point.z <= max.z + reach);
		}

		/// <summary>
		/// Puts the areas back in the humanoids' paths after StartAvoiding
		/// </summary>
		public static void StopAvoiding()
		{
			if (!avoiding)
			{
				return;
			}
			avoiding = false;
			if (Pathfinding.instance == null)
			{
				return;
			}
			for (int i = 0; i < VikingAgents.Length; i++)
			{
				Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(VikingAgents[i]);
				if (settings != null)
				{
					settings.m_areaMask = savedMasks[i];
				}
			}
		}

		/// <summary>
		/// Checks whether what's under a point is a roof
		/// </summary>
		/// <param name="point">The point, at or a little above where something stands</param>
		/// <returns>True when the first thing below it is part of a roof</returns>
		public static bool OnRoof(Vector3 point)
		{
			return(RoofUnder(point) != null);
		}

		/// <summary>
		/// Finds the roof piece under a point (see OnRoof)
		/// </summary>
		/// <param name="point">The point, at or a little above where something stands</param>
		/// <returns>The roof piece, or null when the first thing below the point isn't part of a roof</returns>
		public static WearNTear RoofUnder(Vector3 point)
		{
			if (groundMask == 0)
			{
				groundMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
			}
			if (!Physics.Raycast(point + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, GroundCheck, groundMask, QueryTriggerInteraction.Ignore))
			{
				return(null);
			}
			if (pieceLayer < 0)
			{
				pieceLayer = LayerMask.NameToLayer("piece");
			}
			if (hit.collider == null || hit.collider.gameObject.layer != pieceLayer || !IsRoof(hit.collider))
			{
				return(null);
			}
			return(hit.collider.GetComponentInParent<WearNTear>());
		}

		/// <summary>
		/// Builds a navmesh tile from its sources the way the game does, with the stake walls' gates left out for the
		/// Vikings (see WallGatePaths), the roof colliders among them moved into the roof area, the edges of roofs' outer
		/// corners too low to walk under blocked (see LowEaves) and the pieces to sit on in a village kept a body's width
		/// clear of (see ChairBlockers), and hashes the sources it builds (see NavmeshSources)
		/// </summary>
		/// <param name="data">The tile's navmesh data</param>
		/// <param name="buildSettings">The agent's build settings</param>
		/// <param name="sources">The tile's sources</param>
		/// <param name="localBounds">The tile's bounds, around its data's position</param>
		/// <returns>The build in progress</returns>
		public static AsyncOperation UpdateNavMeshDataAsync(NavMeshData data, NavMeshBuildSettings buildSettings, List<NavMeshBuildSource> sources, Bounds localBounds)
		{
			try
			{
				WallGatePaths.LeaveOut(sources, buildSettings.agentTypeID);
			}
			catch (Exception error)
			{
				Plugin.Log.LogWarning("Couldn't let the Vikings' paths through the stake walls' gates in a navmesh tile: " + error);
			}
			try
			{
				MarkRoofs(sources);
			}
			catch (Exception error)
			{
				Plugin.Log.LogWarning("Couldn't mark the roofs in a navmesh tile: " + error);
			}
			try
			{
				LowEaves.AddAll(sources, buildSettings.agentTypeID);
			}
			catch (Exception error)
			{
				Plugin.Log.LogWarning("Couldn't keep the paths out from under the low roof corners in a navmesh tile: " + error);
			}
			try
			{
				FireBlockers.FitAll(sources);
			}
			catch (Exception error)
			{
				Plugin.Log.LogWarning("Couldn't fit the fires' path blockers to their flames in a navmesh tile: " + error);
			}
			try
			{
				ChairBlockers.AddAll(sources, new Bounds(data.position + localBounds.center, localBounds.size));
			}
			catch (Exception error)
			{
				Plugin.Log.LogWarning("Couldn't keep the navmesh clear of the seats in a navmesh tile: " + error);
			}
			try
			{
				MarkFires(sources, new Bounds(data.position + localBounds.center, localBounds.size));
			}
			catch (Exception error)
			{
				Plugin.Log.LogWarning("Couldn't mark the fires in a navmesh tile: " + error);
			}
			try
			{
				DangerousGround.Mark(sources, new Bounds(data.position + localBounds.center, localBounds.size));
			}
			catch (Exception error)
			{
				Plugin.Log.LogWarning("Couldn't mark the lava and boiling sea in a navmesh tile: " + error);
			}
			try
			{
				CityMoat.Mark(sources, new Bounds(data.position + localBounds.center, localBounds.size));
				HarborEdge.Mark(sources, new Bounds(data.position + localBounds.center, localBounds.size));
				StakeSafety.Mark(sources, new Bounds(data.position + localBounds.center, localBounds.size));
			}
			catch (Exception error)
			{
				Plugin.Log.LogWarning("Couldn't mark the city moats, harbors' water and stakes in a navmesh tile: " + error);
			}
			try
			{
				NavmeshSources.Note(sources, buildSettings.agentTypeID);
			}
			catch (Exception error)
			{
				Plugin.Log.LogWarning("Couldn't hash the sources of a navmesh tile: " + error);
			}
			return(NavMeshBuilder.UpdateNavMeshDataAsync(data, buildSettings, sources, localBounds));
		}

		/// <summary>
		/// Works out how far the fire area around a fire reaches from its middle, across the ground - FireMargin past its
		/// flames
		/// </summary>
		/// <param name="flames">How far the fire's burning flames reach from its middle, in meters, or 0 when it has
		/// none</param>
		/// <param name="half">Set to how far the area reaches, in meters, or 0 when it gets none</param>
		/// <returns>False for a fire with no flames that burn, which gets no area</returns>
		internal static bool FlameBox(float flames, out float half)
		{
			half = 0f;
			if (flames <= 0f)
			{
				return(false);
			}
			half = flames + FireMargin;
			return(true);
		}

		/// <summary>
		/// Puts the ground in the flames of each fire whose area reaches into a tile into the fire area, setting the area's
		/// cost the first time - leaving out the tiles of a creature that can't walk, which have no walkable sources, and
		/// the fires whose flames burn no one (see FlameBox). A fire standing past the tile's edge is marked when its area
		/// reaches across it (see Reaches), and the tile's build keeps only the part of its area inside the tile
		/// </summary>
		/// <param name="sources">The tile's sources</param>
		/// <param name="bounds">The tile's bounds, in the world</param>
		private static void MarkFires(List<NavMeshBuildSource> sources, Bounds bounds)
		{
			if (ZNetScene.instance == null || !sources.Exists((NavMeshBuildSource source) => source.area == DefaultArea))
			{
				return;
			}
			if (!fireCostSet)
			{
				NavMesh.SetAreaCost(FireArea, FireCost);
				fireCostSet = true;
			}
			List<NavMeshBuildSource> fires = new List<NavMeshBuildSource>();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				ZNetView view = instance.Value;
				if (view == null || !Reaches(bounds, instance.Key.GetPosition(), MaxFlameReach))
				{
					continue;
				}
				Fireplace fire = view.GetComponent<Fireplace>();
				if (fire == null)
				{
					continue;
				}
				if (!FlameBox(FireSafety.AreaReach(fire, EffectArea.Type.Burning), out float size) || !Reaches(bounds, instance.Key.GetPosition(), size))
				{
					continue;
				}
				NavMeshBuildSource box = new NavMeshBuildSource();
				box.shape = NavMeshBuildSourceShape.ModifierBox;
				box.transform = Matrix4x4.TRS(fire.transform.position, Quaternion.identity, Vector3.one);
				box.size = new Vector3(size * 2f, FireHeight, size * 2f);
				box.area = FireArea;
				fires.Add(box);
			}
			sources.AddRange(fires);
		}

		/// <summary>
		/// Moves each walkable source that's a roof's collider into the roof area, with the ground in a strip around
		/// the low edge of a roof that comes down to the ground (see EdgeStrip), setting the area's cost the first time
		/// </summary>
		/// <remarks>
		/// The navmesh only keeps its edge a creature's width from what can't be walked, not from another area, so
		/// without the strip a path around a roof that comes down to the ground runs right along the foot of its slope
		/// </remarks>
		/// <param name="sources">The tile's sources</param>
		private static void MarkRoofs(List<NavMeshBuildSource> sources)
		{
			if (!costSet)
			{
				NavMesh.SetAreaCost(RoofArea, RoofCost);
				costSet = true;
			}
			if (pieceLayer < 0)
			{
				pieceLayer = LayerMask.NameToLayer("piece");
			}
			List<NavMeshBuildSource> strips = new List<NavMeshBuildSource>();
			for (int i = 0; i < sources.Count; i++)
			{
				NavMeshBuildSource source = sources[i];
				if (source.area == DefaultArea && source.component is Collider collider && collider != null && collider.gameObject.layer == pieceLayer && IsRoof(collider))
				{
					source.area = RoofArea;
					sources[i] = source;
					if (EdgeStrip(collider, out NavMeshBuildSource strip))
					{
						strips.Add(strip);
					}
				}
			}
			sources.AddRange(strips);
		}

		/// <summary>
		/// Makes a box that builds the ground around a roof piece's low edge into the roof area, when the piece comes
		/// down to the ground (see EdgeBox) - leaving out walls under a roof's slope, like a gable
		/// </summary>
		/// <remarks>
		/// A box like this takes over the area of what's walkable inside it, and where two overlap the higher area wins,
		/// so the flames of a fire, lava and the boiling sea stay their own areas inside one
		/// </remarks>
		/// <param name="collider">The roof piece's collider</param>
		/// <param name="strip">Set to the box</param>
		/// <returns>True when the piece comes down to the ground</returns>
		private static bool EdgeStrip(Collider collider, out NavMeshBuildSource strip)
		{
			strip = new NavMeshBuildSource();
			WearNTear piece = collider.GetComponentInParent<WearNTear>();
			if (piece == null || ZoneSystem.instance == null || Utils.GetPrefabName(piece.gameObject).IndexOf(WallName, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return(false);
			}
			Vector3[] corners = Corners(collider);
			Vector3 lowest = corners[0];
			foreach (Vector3 corner in corners)
			{
				if (corner.y < lowest.y)
				{
					lowest = corner;
				}
			}
			if (!ZoneSystem.instance.GetGroundHeight(lowest, out float ground))
			{
				return(false);
			}
			Vector3 forward = piece.transform.forward;
			forward.y = 0f;
			if (!EdgeBox(corners, forward, ground, RoofEdgeMargin, out Vector3 center, out Vector3 size))
			{
				return(false);
			}
			strip.shape = NavMeshBuildSourceShape.ModifierBox;
			strip.transform = Matrix4x4.TRS(center, Quaternion.LookRotation(forward.normalized, Vector3.up), Vector3.one);
			strip.size = size;
			strip.area = RoofArea;
			return(true);
		}

		/// <summary>
		/// Gets the corners of the box a collider fills, in the world - its own box for a box or mesh collider, or else
		/// its bounds in the world
		/// </summary>
		/// <param name="collider">The collider</param>
		/// <returns>The eight corners</returns>
		internal static Vector3[] Corners(Collider collider)
		{
			Bounds local;
			Transform frame = collider.transform;
			if (collider is BoxCollider box)
			{
				local = new Bounds(box.center, box.size);
			}
			else if (collider is MeshCollider mesh && mesh.sharedMesh != null)
			{
				local = mesh.sharedMesh.bounds;
			}
			else
			{
				local = collider.bounds;
				frame = null;
			}
			Vector3[] corners = new Vector3[8];
			for (int i = 0; i < 8; i++)
			{
				Vector3 corner = new Vector3((((i & 1) == 0) ? local.min.x : local.max.x), (((i & 2) == 0) ? local.min.y : local.max.y), (((i & 4) == 0) ? local.min.z : local.max.z));
				corners[i] = ((frame != null) ? frame.TransformPoint(corner) : corner);
			}
			return(corners);
		}

		/// <summary>
		/// Works out the box around a sloped roof piece's low edge that comes down to the ground - turned with the
		/// piece, reaching a margin out past its low edge and both its ends but no further up than its upper edge, and
		/// from just below to just above both the edge and the ground there, so it takes in the ground beside the edge
		/// and not a floor under the roof higher up
		/// </summary>
		/// <param name="corners">The corners of the box the piece's collider fills, in the world</param>
		/// <param name="forward">The way the piece faces, which only its direction seen from above is taken from</param>
		/// <param name="ground">The height of the ground under the piece's lowest corner</param>
		/// <param name="margin">How far past the low edge and the ends the box reaches, in meters</param>
		/// <param name="center">Set to the box's middle, in the world</param>
		/// <param name="size">Set to the box's size, across the piece, up and along the way it faces</param>
		/// <returns>False when the piece isn't sloped or its low edge is too far above the ground</returns>
		internal static bool EdgeBox(Vector3[] corners, Vector3 forward, float ground, float margin, out Vector3 center, out Vector3 size)
		{
			center = Vector3.zero;
			size = Vector3.zero;
			forward.y = 0f;
			if (corners == null || corners.Length == 0 || forward.sqrMagnitude < 0.0001f)
			{
				return(false);
			}
			forward.Normalize();
			Vector3 right = Vector3.Cross(Vector3.up, forward);
			float minY = float.MaxValue;
			float maxY = float.MinValue;
			float minRight = float.MaxValue;
			float maxRight = float.MinValue;
			float minForward = float.MaxValue;
			float maxForward = float.MinValue;
			foreach (Vector3 corner in corners)
			{
				minY = Mathf.Min(minY, corner.y);
				maxY = Mathf.Max(maxY, corner.y);
				float across = Vector3.Dot(corner, right);
				float along = Vector3.Dot(corner, forward);
				minRight = Mathf.Min(minRight, across);
				maxRight = Mathf.Max(maxRight, across);
				minForward = Mathf.Min(minForward, along);
				maxForward = Mathf.Max(maxForward, along);
			}
			float rise = maxY - minY;
			if (rise < RoofEdgeMinRise || minY > ground + RoofEdgeGround)
			{
				return(false);
			}
			// The low side is the one its lowest corners lie toward from its highest, seen from above
			float band = rise / 4f;
			Vector2 low = Vector2.zero;
			Vector2 high = Vector2.zero;
			int lows = 0;
			int highs = 0;
			foreach (Vector3 corner in corners)
			{
				Vector2 flat = new Vector2(Vector3.Dot(corner, right), Vector3.Dot(corner, forward));
				if (corner.y <= minY + band)
				{
					low += flat;
					lows++;
				}
				if (corner.y >= maxY - band)
				{
					high += flat;
					highs++;
				}
			}
			Vector2 downhill = low / lows - high / highs;
			if (Mathf.Max(Mathf.Abs(downhill.x), Mathf.Abs(downhill.y)) < RoofEdgeMinRun)
			{
				return(false);
			}
			if (Mathf.Abs(downhill.y) >= Mathf.Abs(downhill.x))
			{
				minRight -= margin;
				maxRight += margin;
				if (downhill.y < 0f)
				{
					minForward -= margin;
				}
				else
				{
					maxForward += margin;
				}
			}
			else
			{
				minForward -= margin;
				maxForward += margin;
				if (downhill.x < 0f)
				{
					minRight -= margin;
				}
				else
				{
					maxRight += margin;
				}
			}
			float bottom = Mathf.Min(minY, ground) - RoofEdgeReach;
			float top = Mathf.Max(minY, ground) + RoofEdgeReach;
			center = right * ((minRight + maxRight) / 2f) + Vector3.up * ((bottom + top) / 2f) + forward * ((minForward + maxForward) / 2f);
			size = new Vector3(maxRight - minRight, top - bottom, maxForward - minForward);
			return(true);
		}

		/// <summary>
		/// Checks whether a collider belongs to a roof building piece, remembering the answer
		/// </summary>
		/// <param name="collider">A collider on the piece layer</param>
		/// <returns>True when its piece's prefab name has roof in it</returns>
		public static bool IsRoof(Collider collider)
		{
			if (roofColliders.TryGetValue(collider, out object known))
			{
				return(known == Roof);
			}
			WearNTear piece = collider.GetComponentInParent<WearNTear>();
			bool roof = (piece != null && Utils.GetPrefabName(piece.gameObject).IndexOf(RoofName, StringComparison.OrdinalIgnoreCase) >= 0);
			roofColliders.Add(collider, (roof ? Roof : NotRoof));
			return(roof);
		}
	}
}
