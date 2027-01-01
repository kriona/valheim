using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Applies the game's terrain operations in batches, each zone's terrain saved once at the end of a batch rather than
	/// after every operation - the game writes out and compresses all of a zone's heights and paint each time (see
	/// TerrainComp.Save), which over the few hundred operations a village's paths, floors and fields are painted with
	/// adds up to hundreds of milliseconds in one frame. Outside a batch, an operation is placed the game's own way
	/// </summary>
	internal static class TerrainBatch
	{
		/// <summary>
		/// Where an operation in the batch was applied and how far it reached, for the grass there to grow again (see
		/// End)
		/// </summary>
		private struct Spot
		{
			public Vector3 Center;
			public float Radius;
		}

		/// <summary>
		/// How many batches are open, the operations applied without saving while any is
		/// </summary>
		private static int depth;

		/// <summary>
		/// The terrain compilers the open batch changed, in the order it first changed them, with whether every
		/// operation on each only painted
		/// </summary>
		private static readonly List<TerrainComp> changed = new List<TerrainComp>();
		private static readonly Dictionary<TerrainComp, bool> paintOnly = new Dictionary<TerrainComp, bool>();

		/// <summary>
		/// Where the open batch's operations were applied
		/// </summary>
		private static readonly List<Spot> spots = new List<Spot>();

		/// <summary>
		/// The heightmaps an operation reaches, reused for each
		/// </summary>
		private static readonly List<Heightmap> maps = new List<Heightmap>();

		/// <summary>
		/// Opens a batch, the terrain operations applied through Apply until its End saved together
		/// </summary>
		internal static void Begin()
		{
			depth++;
		}

		/// <summary>
		/// Applies a terrain operation at a spot, unturned - in a batch the way placing it does (see TerrainOp.Awake and
		/// TerrainComp.DoOperation), on every heightmap it reaches, leaving the saving, the rebuilding and the grass to
		/// End, and outside one, or for an operation with effects or something it spawns as it's placed, by placing it.
		/// In a batch, an operation that both levels and smooths only smooths the rim around what it levels (see
		/// ClearSmoothing)
		/// </summary>
		/// <param name="opObject">The operation's object, as ObjectDB keeps it</param>
		/// <param name="position">Where it's applied</param>
		internal static void Apply(GameObject opObject, Vector3 position)
		{
			TerrainOp op = opObject.GetComponent<TerrainOp>();
			if (depth == 0 || op == null || (op.m_onPlacedEffect != null && op.m_onPlacedEffect.HasEffects()) || op.m_spawnOnPlaced != null)
			{
				Object.Instantiate(opObject, position, Quaternion.identity);
				return;
			}
			if (TerrainOp.m_forceDisableTerrainOps)
			{
				return;
			}
			TerrainOp.Settings settings = op.m_settings;
			bool paints = (settings.m_paintCleared && !settings.m_level && !settings.m_raise && !settings.m_smooth);
			// An operation that turns is sent the way its object faces, forward when it's unturned, and any other no
			// direction (see TerrainComp.ApplyOperation)
			Vector3 rotation = (settings.m_rotation ? Vector3.forward : Vector3.zero);
			float radius = op.GetRadius();
			bool applied = false;
			maps.Clear();
			Heightmap.FindHeightmap(position, radius, maps);
			foreach (Heightmap map in maps)
			{
				TerrainComp terrain = map.GetAndCreateTerrainCompiler();
				if (terrain == null || terrain.m_nview == null || !terrain.m_nview.IsValid() || !terrain.m_initialized)
				{
					continue;
				}
				// Only the owner can save the change for everyone, as the village's ground is reshaped (see
				// VillagePaths.Reshape)
				if (!terrain.m_nview.IsOwner())
				{
					terrain.m_nview.ClaimOwnership();
				}
				// The game paints each cell starting from its color as the heightmap last drew it, unless the heightmap
				// is waiting to be rebuilt later in the frame, when it starts from the compiler's own paint (see
				// TerrainComp.PaintCleared). Nothing is rebuilt until the batch ends, so without the rebuild asked for
				// first, each operation would write the colors from before the batch back over the edge of its circle,
				// undoing the operations before it
				terrain.m_hmap.Poke(1, paints);
				terrain.InternalDoOperation(position, rotation, settings);
				if (settings.m_level && settings.m_smooth)
				{
					map.WorldToVertex(position, out int x, out int y);
					ClearSmoothing(terrain.m_smoothDelta, terrain.m_width + 1, x, y, settings.m_levelRadius / map.m_scale, settings.m_square);
				}
				if (paintOnly.TryGetValue(terrain, out bool before))
				{
					paintOnly[terrain] = (before && paints);
				}
				else
				{
					paintOnly[terrain] = paints;
					changed.Add(terrain);
				}
				applied = true;
			}
			if (applied)
			{
				spots.Add(new Spot { Center = position, Radius = radius });
			}
		}

		/// <summary>
		/// Takes the smoothing off the ground points an operation leveled, so they stand at the height it levels to, and
		/// keeps it on the rim around them. The game works out both the leveling and the smoothing from the ground as it
		/// was last built, so on a leveled point the smoothing would move the ground toward that height a second time,
		/// past it. Leveling takes in the smoothing a point had before, so all that's on it is the operation's own
		/// </summary>
		/// <param name="smoothing">How far smoothing moves each of the terrain's points, row by row</param>
		/// <param name="size">How many points a row has</param>
		/// <param name="x">The operation's middle along a row, which can be off the terrain</param>
		/// <param name="y">The row of its middle, which can be off the terrain</param>
		/// <param name="radius">How far it levels, in points</param>
		/// <param name="square">Whether it levels a square rather than a circle</param>
		internal static void ClearSmoothing(float[] smoothing, int size, int x, int y, float radius, bool square)
		{
			// The same points as TerrainComp.LevelTerrain
			int reach = Mathf.CeilToInt(radius);
			Vector2 middle = new Vector2(x, y);
			for (int row = Mathf.Max(0, y - reach); row <= Mathf.Min(size - 1, y + reach); row++)
			{
				for (int column = Mathf.Max(0, x - reach); column <= Mathf.Min(size - 1, x + reach); column++)
				{
					if (square || Vector2.Distance(middle, new Vector2(column, row)) <= radius)
					{
						smoothing[row * size + column] = 0f;
					}
				}
			}
		}

		/// <summary>
		/// Notes a terrain compiler whose paint was written directly, so it's saved and repainted with the batch's other
		/// changes as it ends - or at once outside a batch - and the grass grows again where it was painted
		/// </summary>
		/// <param name="terrain">The terrain compiler, owned by this client</param>
		/// <param name="center">The middle of the ground painted</param>
		/// <param name="radius">How far from it the painting reached, in meters</param>
		internal static void NotePainted(TerrainComp terrain, Vector3 center, float radius)
		{
			if (depth == 0)
			{
				terrain.Save(true);
				terrain.m_hmap.Poke(1, true);
				if (ClutterSystem.instance != null)
				{
					ClutterSystem.instance.ResetGrass(center, radius);
				}
				return;
			}
			if (!paintOnly.ContainsKey(terrain))
			{
				paintOnly[terrain] = true;
				changed.Add(terrain);
			}
			spots.Add(new Spot { Center = center, Radius = radius });
		}

		/// <summary>
		/// Closes a batch, and once none is open saves each terrain compiler it changed and rebuilds its heightmap,
		/// repainting it alone when every operation on it only painted, and grows the grass again where each operation was
		/// applied - what TerrainComp.DoOperation does after each operation, but with the heightmap rebuilt at once rather
		/// than at the end of the frame, since a village is furnished in the same frame its paths are laid, and its
		/// barrels and cart are fitted to the ground and its paint as they were last built
		/// </summary>
		internal static void End()
		{
			if (depth == 0)
			{
				return;
			}
			depth--;
			if (depth > 0)
			{
				return;
			}
			foreach (TerrainComp terrain in changed)
			{
				if (terrain == null || terrain.m_nview == null || !terrain.m_nview.IsValid() || terrain.m_hmap == null)
				{
					continue;
				}
				bool paints = paintOnly[terrain];
				terrain.Save(paints);
				terrain.m_hmap.Poke(0, paints);
			}
			if (ClutterSystem.instance != null)
			{
				foreach (Spot spot in spots)
				{
					ClutterSystem.instance.ResetGrass(spot.Center, spot.Radius);
				}
			}
			changed.Clear();
			paintOnly.Clear();
			spots.Clear();
		}
	}
}
