using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Reads the ground's height for a search that reads it very many times, like a dock's (see DockSearch) - the same
	/// heights VillageShoreBoat.GroundHeight gives, without looking through the loaded heightmaps for each one, by
	/// keeping which heightmap each zone's ground is on
	/// </summary>
	internal class GroundHeights
	{
		/// <summary>
		/// How wide a zone is, and how near its edge a point can be on its neighbor's heightmap too, in meters - there, the
		/// game picks between the two
		/// </summary>
		internal const float ZoneSize = 64f;
		internal const float EdgeMargin = 0.01f;

		/// <summary>
		/// The loaded heightmap a zone's ground is on, as its heights are read
		/// </summary>
		internal class Tile
		{
			/// <summary>
			/// Where its middle stands, at the height its own heights count from
			/// </summary>
			public Vector3 Position;

			/// <summary>
			/// How many steps across it is, and how far apart its points are, in meters
			/// </summary>
			public int Width;
			public float Scale;

			/// <summary>
			/// The height of each of its points, row by row
			/// </summary>
			public List<float> Heights;

			/// <summary>
			/// Gets the ground's height at a point on it - its nearest point's, like Heightmap.GetWorldHeight
			/// </summary>
			/// <param name="x">The point's x</param>
			/// <param name="z">The point's z</param>
			/// <returns>The height</returns>
			public float Height(float x, float z)
			{
				int i = Mathf.FloorToInt((x - Position.x) / Scale + 0.5f) + Width / 2;
				int j = Mathf.FloorToInt((z - Position.z) / Scale + 0.5f) + Width / 2;
				return((float)((double)Heights[j * (Width + 1) + i] + (double)Position.y));
			}
		}

		/// <summary>
		/// Finds the loaded heightmap a point is on, or null, reads the height where none is loaded, and reads it at the
		/// edge of a zone
		/// </summary>
		private readonly Func<Vector3, Tile> findTile;
		private readonly Func<float, float, float> unloaded;
		private readonly Func<float, float, float> atEdge;

		/// <summary>
		/// The heightmap of each zone read this frame, null for one with none loaded, and the last zone read
		/// </summary>
		private readonly Dictionary<Vector2Int, Tile> tiles = new Dictionary<Vector2Int, Tile>();
		private Vector2Int lastZone;
		private Tile lastTile;
		private bool hasLast;

		/// <summary>
		/// How many heights were read, and how many of them where no heightmap is loaded
		/// </summary>
		internal int Reads { get; private set; }
		internal int UnloadedReads { get; private set; }

		/// <summary>
		/// Makes a reader of the game's ground
		/// </summary>
		public GroundHeights() : this(FindTile, (float x, float z) => WorldGenerator.instance.GetHeight(x, z), VillageShoreBoat.GroundHeight)
		{
		}

		/// <summary>
		/// Makes a reader of some ground
		/// </summary>
		/// <param name="findTile">Finds the loaded heightmap a point is on, or null</param>
		/// <param name="unloaded">The ground's height at a point, by its x and z, where no heightmap is loaded</param>
		/// <param name="atEdge">The ground's height at a point, by its x and z, at the edge of a zone</param>
		internal GroundHeights(Func<Vector3, Tile> findTile, Func<float, float, float> unloaded, Func<float, float, float> atEdge)
		{
			this.findTile = findTile;
			this.unloaded = unloaded;
			this.atEdge = atEdge;
		}

		/// <summary>
		/// Forgets which heightmap each zone's ground is on - call it as each frame's reading starts, since zones load and
		/// unload between frames
		/// </summary>
		public void StartFrame()
		{
			tiles.Clear();
			lastTile = null;
			hasLast = false;
		}

		/// <summary>
		/// Gets the ground's height at a point (see VillageShoreBoat.GroundHeight)
		/// </summary>
		/// <param name="x">The point's x</param>
		/// <param name="z">The point's z</param>
		/// <returns>The height</returns>
		public float Height(float x, float z)
		{
			Reads++;
			Vector2Int zone = new Vector2Int(Mathf.FloorToInt((x + ZoneSize / 2f) / ZoneSize), Mathf.FloorToInt((z + ZoneSize / 2f) / ZoneSize));
			float inside = ZoneSize / 2f - EdgeMargin;
			if (Mathf.Abs(x - zone.x * ZoneSize) > inside || Mathf.Abs(z - zone.y * ZoneSize) > inside)
			{
				return(atEdge(x, z));
			}
			if (!hasLast || zone != lastZone)
			{
				if (!tiles.TryGetValue(zone, out lastTile))
				{
					lastTile = findTile(new Vector3(x, 0f, z));
					tiles[zone] = lastTile;
				}
				lastZone = zone;
				hasLast = true;
			}
			if (lastTile == null)
			{
				UnloadedReads++;
				return(unloaded(x, z));
			}
			return(lastTile.Height(x, z));
		}

		/// <summary>
		/// Finds the game's loaded heightmap a point is on
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The heightmap, or null when none is loaded there</returns>
		private static Tile FindTile(Vector3 point)
		{
			Heightmap heightmap = Heightmap.FindHeightmap(point);
			if (heightmap == null)
			{
				return(null);
			}
			return(new Tile { Position = heightmap.transform.position, Width = heightmap.m_width, Scale = heightmap.m_scale, Heights = heightmap.m_heights });
		}
	}
}
