using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out the ground's height as the game builds it, before the zone there has loaded - in a zone whose corners lie
	/// in different biomes, the heights each of them gives the ground are blended across it, as HeightmapBuilder.Build
	/// does, so a shore isn't always where WorldGenerator.GetHeight has it
	/// </summary>
	internal class HarborGround
	{
		/// <summary>
		/// How far a zone reaches from its middle, in meters
		/// </summary>
		private const float HalfZone = 32f;

		private readonly Func<float, float, Heightmap.Biome> biome;
		private readonly Func<Heightmap.Biome, float, float, float> height;

		/// <summary>
		/// The biomes at the corners of each zone looked at, by its place among the zones - low x and z, high x, high z,
		/// and high both
		/// </summary>
		private readonly Dictionary<Vector2Int, Heightmap.Biome[]> corners = new Dictionary<Vector2Int, Heightmap.Biome[]>();

		/// <summary>
		/// Makes it for a world
		/// </summary>
		/// <param name="biome">Gives the biome at a point, by its x and z</param>
		/// <param name="height">Gives the height a biome gives the ground at a point, by its x and z</param>
		internal HarborGround(Func<float, float, Heightmap.Biome> biome, Func<Heightmap.Biome, float, float, float> height)
		{
			this.biome = biome;
			this.height = height;
		}

		/// <summary>
		/// Works out the ground's height at a point
		/// </summary>
		/// <param name="x">The point's x</param>
		/// <param name="z">Its z</param>
		/// <returns>The height</returns>
		internal float Height(float x, float z)
		{
			Vector2Int zone = new Vector2Int(Mathf.FloorToInt((x + HalfZone) / (HalfZone * 2f)), Mathf.FloorToInt((z + HalfZone) / (HalfZone * 2f)));
			float west = zone.x * HalfZone * 2f - HalfZone;
			float south = zone.y * HalfZone * 2f - HalfZone;
			if (!corners.TryGetValue(zone, out Heightmap.Biome[] at))
			{
				float east = west + HalfZone * 2f;
				float north = south + HalfZone * 2f;
				at = new[] { biome(west, south), biome(east, south), biome(west, north), biome(east, north) };
				corners[zone] = at;
			}
			if (at[0] == at[1] && at[0] == at[2] && at[0] == at[3])
			{
				return(height(at[0], x, z));
			}
			float across = Mathf.SmoothStep(0f, 1f, (x - west) / (HalfZone * 2f));
			float along = Mathf.SmoothStep(0f, 1f, (z - south) / (HalfZone * 2f));
			return(Mathf.Lerp(Mathf.Lerp(height(at[0], x, z), height(at[1], x, z), across), Mathf.Lerp(height(at[2], x, z), height(at[3], x, z), across), along));
		}
	}
}
