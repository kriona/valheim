using System;
using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests reading the ground's height for a dock's search, over made-up zones, every third one not loaded
	/// </summary>
	public class GroundHeightsTests
	{
		/// <summary>
		/// How many steps across a zone's heightmap is, and the height its heights count from
		/// </summary>
		private const int Width = 64;
		private const float Base = 3f;

		/// <summary>
		/// What a height at the edge of a zone reads as, to tell it from the others
		/// </summary>
		private const float Edge = -1000f;

		/// <summary>
		/// Gets the made-up height of a heightmap's point, different at every one
		/// </summary>
		/// <param name="x">The point's x, a whole number of meters</param>
		/// <param name="z">The point's z, a whole number of meters</param>
		/// <returns>The height</returns>
		private static float PointHeight(int x, int z)
		{
			return(x * 0.5f + z * 0.001f);
		}

		/// <summary>
		/// Gets the made-up height of the world's plan, unlike any heightmap's
		/// </summary>
		/// <param name="x">The point's x</param>
		/// <param name="z">The point's z</param>
		/// <returns>The height</returns>
		private static float PlanHeight(float x, float z)
		{
			return(5000f + x - z);
		}

		/// <summary>
		/// Makes the heightmap of the zone a point is in
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The heightmap, or null for a zone that isn't loaded</returns>
		private static GroundHeights.Tile MakeTile(Vector3 point)
		{
			int zoneX = (int)Math.Floor((point.x + 32f) / 64f);
			int zoneZ = (int)Math.Floor((point.z + 32f) / 64f);
			if (((zoneX + zoneZ) % 3 + 3) % 3 == 0)
			{
				return(null);
			}
			List<float> heights = new List<float>();
			for (int j = 0; j <= Width; j++)
			{
				for (int i = 0; i <= Width; i++)
				{
					heights.Add(PointHeight(zoneX * 64 + i - 32, zoneZ * 64 + j - 32));
				}
			}
			return(new GroundHeights.Tile { Position = new Vector3(zoneX * 64f, Base, zoneZ * 64f), Width = Width, Scale = 1f, Heights = heights });
		}

		/// <summary>
		/// Checks that a height is its nearest point's where a heightmap is loaded and the world's plan's where none is,
		/// in every zone and back again, each zone's heightmap looked for once
		/// </summary>
		[Fact]
		public void ReadsEachZonesOwnGround()
		{
			int looked = 0;
			GroundHeights heights = new GroundHeights((Vector3 point) =>
			{
				looked++;
				return(MakeTile(point));
			}, PlanHeight, (float x, float z) => Edge);
			int unloaded = 0;
			int reads = 0;
			for (float x = -95.3f; x < 95f; x += 3.7f)
			{
				for (float z = -95.3f; z < 95f; z += 3.7f)
				{
					bool loaded = (MakeTile(new Vector3(x, 0f, z)) != null);
					float expected = (loaded ? PointHeight((int)Math.Floor(x + 0.5f), (int)Math.Floor(z + 0.5f)) + Base : PlanHeight(x, z));
					Assert.Equal(expected, heights.Height(x, z), 3);
					reads++;
					unloaded += (loaded ? 0 : 1);
				}
			}
			Assert.Equal(9, looked);
			Assert.Equal(reads, heights.Reads);
			Assert.Equal(unloaded, heights.UnloadedReads);
		}

		/// <summary>
		/// Checks that a height at the edge of a zone, on two heightmaps at once, is read the way the game reads it
		/// </summary>
		[Fact]
		public void ReadsAZonesEdgeTheGamesWay()
		{
			GroundHeights heights = new GroundHeights(MakeTile, PlanHeight, (float x, float z) => Edge);
			Assert.Equal(Edge, heights.Height(32f, 5f));
			Assert.Equal(Edge, heights.Height(70f, -32f));
			Assert.NotEqual(Edge, heights.Height(31.9f, 5f));
		}

		/// <summary>
		/// Checks that a zone that loads between frames is read from its heightmap on the next
		/// </summary>
		[Fact]
		public void TakesUpAZoneThatLoadsBetweenFrames()
		{
			bool loaded = false;
			GroundHeights heights = new GroundHeights((Vector3 point) => (loaded ? MakeTile(new Vector3(64f, 0f, 0f)) : null), PlanHeight, (float x, float z) => Edge);
			Assert.Equal(PlanHeight(70f, 5f), heights.Height(70f, 5f));
			loaded = true;
			heights.StartFrame();
			Assert.Equal(PointHeight(70, 5) + Base, heights.Height(70f, 5f), 3);
		}
	}
}
