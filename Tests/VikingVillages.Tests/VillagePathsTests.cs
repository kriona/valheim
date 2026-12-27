using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a village's paths are planned - which houses they join, which of two neighboring villages lays the path
	/// between them, how its noted houses are read, where along a path it's painted, how many floors its bridges take
	/// and which ground around it is cleared of trees, bushes, rocks and logs
	/// </summary>
	public class VillagePathsTests
	{
		/// <summary>
		/// How far apart a path's painted spots are in the tests, in meters - the village's own
		/// </summary>
		private const float Spacing = 1.5f;

		/// <summary>
		/// Makes houses with their middles at some points
		/// </summary>
		/// <param name="middles">The houses' middles</param>
		/// <returns>The houses</returns>
		private static List<VillagePaths.House> Houses(params Vector3[] middles)
		{
			List<VillagePaths.House> houses = new List<VillagePaths.House>();
			foreach (Vector3 middle in middles)
			{
				houses.Add(new VillagePaths.House { Center = middle, HalfSize = 4f });
			}
			return(houses);
		}

		/// <summary>
		/// Checks whether some lines join every house to the first, one way or another
		/// </summary>
		/// <param name="edges">The lines, by the houses' indices</param>
		/// <param name="count">How many houses there are</param>
		/// <returns>True when they do</returns>
		private static bool ReachesAll(List<KeyValuePair<int, int>> edges, int count)
		{
			HashSet<int> reached = new HashSet<int> { 0 };
			bool grew = true;
			while (grew)
			{
				grew = false;
				foreach (KeyValuePair<int, int> edge in edges)
				{
					if (reached.Contains(edge.Key) != reached.Contains(edge.Value))
					{
						reached.Add(edge.Key);
						reached.Add(edge.Value);
						grew = true;
					}
				}
			}
			return(reached.Count == count);
		}

		/// <summary>
		/// Makes a straight path east along the ground, one point a meter
		/// </summary>
		/// <param name="heights">Each point's height, from west to east</param>
		/// <returns>The path</returns>
		private static List<Vector3> East(params float[] heights)
		{
			List<Vector3> path = new List<Vector3>();
			for (int i = 0; i < heights.Length; i++)
			{
				path.Add(new Vector3(i, heights[i], 0f));
			}
			return(path);
		}

		/// <summary>
		/// Checks that no houses, or a single house, need no paths
		/// </summary>
		[Fact]
		public void JoinsNoHousesOrOneWithNothing()
		{
			Assert.Empty(VillagePaths.SpanningTree(Houses()));
			Assert.Empty(VillagePaths.SpanningTree(Houses(new Vector3(3f, 0f, 3f))));
		}

		/// <summary>
		/// Checks that three houses in a line are joined by the two short paths between neighbors, not the long one
		/// from end to end
		/// </summary>
		[Fact]
		public void JoinsHousesInALineToTheirNeighbors()
		{
			List<KeyValuePair<int, int>> edges = VillagePaths.SpanningTree(Houses(new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f), new Vector3(4f, 0f, 0f)));
			Assert.Equal(new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(0, 2), new KeyValuePair<int, int>(2, 1) }, edges);
		}

		/// <summary>
		/// Checks that four houses on a square's corners are joined by three of its sides, never across it
		/// </summary>
		[Fact]
		public void JoinsASquareAlongThreeSides()
		{
			List<VillagePaths.House> houses = Houses(new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f), new Vector3(10f, 0f, 10f), new Vector3(0f, 0f, 10f));
			List<KeyValuePair<int, int>> edges = VillagePaths.SpanningTree(houses);
			Assert.Equal(3, edges.Count);
			Assert.All(edges, (KeyValuePair<int, int> edge) => Assert.Equal(10f, Village.FlatDistance(houses[edge.Key].Center, houses[edge.Value].Center), 3));
			Assert.True(ReachesAll(edges, houses.Count));
		}

		/// <summary>
		/// Checks that how far apart houses are is measured across the ground, so a house high on a hill is still
		/// the nearest
		/// </summary>
		[Fact]
		public void MeasuresAcrossTheGround()
		{
			List<KeyValuePair<int, int>> edges = VillagePaths.SpanningTree(Houses(new Vector3(0f, 0f, 0f), new Vector3(5f, 100f, 0f), new Vector3(8f, 0f, 0f)));
			Assert.Equal(new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(0, 1), new KeyValuePair<int, int>(1, 2) }, edges);
		}

		/// <summary>
		/// Checks that many houses are all joined, by one fewer path than there are houses, each house reached once
		/// </summary>
		[Fact]
		public void JoinsEveryHouseOnce()
		{
			List<Vector3> middles = new List<Vector3>();
			for (int i = 0; i < 12; i++)
			{
				middles.Add(new Vector3((i * 7) % 31, 0f, (i * 13) % 17));
			}
			List<VillagePaths.House> houses = Houses(middles.ToArray());
			List<KeyValuePair<int, int>> edges = VillagePaths.SpanningTree(houses);
			Assert.Equal(houses.Count - 1, edges.Count);
			Assert.True(ReachesAll(edges, houses.Count));
			HashSet<int> reached = new HashSet<int>();
			foreach (KeyValuePair<int, int> edge in edges)
			{
				Assert.NotEqual(0, edge.Value);
				Assert.True(reached.Add(edge.Value), "House " + edge.Value + " reached twice");
			}
		}

		/// <summary>
		/// Checks that a house whose middle isn't a number is left out rather than joined by a path to no house
		/// </summary>
		[Fact]
		public void LeavesOutAHouseWithNoMiddle()
		{
			List<KeyValuePair<int, int>> edges = VillagePaths.SpanningTree(Houses(new Vector3(0f, 0f, 0f), new Vector3(float.NaN, 0f, 0f), new Vector3(5f, 0f, 0f)));
			Assert.Equal(new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(0, 2) }, edges);
			Assert.Empty(VillagePaths.SpanningTree(Houses(new Vector3(float.NaN, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(5f, 0f, 0f))));
		}

		/// <summary>
		/// Checks which of two villages comes first - the one farther west, or when they're within half a meter east
		/// to west, the one farther south
		/// </summary>
		/// <param name="farmX">The first village's place east</param>
		/// <param name="farmZ">Its place north</param>
		/// <param name="otherX">The other village's place east</param>
		/// <param name="otherZ">Its place north</param>
		/// <param name="expected">Whether the first comes first</param>
		[Theory]
		[InlineData(0f, 0f, 10f, 0f, true)]
		[InlineData(10f, 0f, 0f, 0f, false)]
		[InlineData(0f, 100f, 10f, -100f, true)]
		[InlineData(0.4f, 0f, 0f, 5f, true)]
		[InlineData(0f, 5f, 0.4f, 0f, false)]
		[InlineData(0.5f, 0f, 0f, 5f, true)]
		[InlineData(0.6f, 0f, 0f, 5f, false)]
		[InlineData(3f, 7f, 3f, 7f, false)]
		public void PutsTheWesternVillageFirst(float farmX, float farmZ, float otherX, float otherZ, bool expected)
		{
			Assert.Equal(expected, VillagePaths.ComesFirst(new Vector3(farmX, 0f, farmZ), new Vector3(otherX, 0f, otherZ)));
		}

		/// <summary>
		/// Checks that two villages never both come first, so the path between them is laid once, and one always does
		/// unless they're within half a meter east to west at the same place north
		/// </summary>
		[Fact]
		public void PutsOneOfTwoVillagesFirst()
		{
			Vector3 farm = new Vector3(100f, 30f, 200f);
			float[] eastOffsets = new[] { -2f, -0.6f, -0.5f, -0.3f, 0f, 0.3f, 0.5f, 0.6f, 2f };
			float[] northOffsets = new[] { -3f, 0f, 3f };
			foreach (float dx in eastOffsets)
			{
				foreach (float dz in northOffsets)
				{
					Vector3 other = farm + new Vector3(dx, 5f, dz);
					bool first = VillagePaths.ComesFirst(farm, other);
					bool second = VillagePaths.ComesFirst(other, farm);
					Assert.False(first && second, "Both come first at " + dx + ", " + dz);
					if (Mathf.Abs(dx) > 0.5f || dz != 0f)
					{
						Assert.True(first || second, "Neither comes first at " + dx + ", " + dz);
					}
				}
			}
		}

		/// <summary>
		/// Checks that nothing noted reads as no houses, rather than failing
		/// </summary>
		[Fact]
		public void ReadsNoHousesFromNothing()
		{
			Assert.Empty(VillagePaths.ReadHouses(null));
			Assert.Empty(VillagePaths.ReadHouses(new byte[0]));
			Assert.Empty(VillagePaths.ReadHouses(new byte[] { 1, 0, 0 }));
		}

		/// <summary>
		/// Checks that what's noted for a village a player started, with no farmhouses, reads as no houses
		/// </summary>
		[Fact]
		public void ReadsAFoundedVillageAsNoHouses()
		{
			Assert.Empty(VillagePaths.ReadHouses(Village.WriteHouses(new List<VillagePaths.House>())));
			ZPackage pkg = new ZPackage();
			pkg.Write(0);
			Assert.Empty(VillagePaths.ReadHouses(pkg.GetArray()));
		}

		/// <summary>
		/// Checks that houses written by hand - a count, then each one's middle, half size, half its width and depth and
		/// which way it's turned - read back in order, with their doors not found yet
		/// </summary>
		[Fact]
		public void ReadsNotedHouses()
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(2);
			pkg.Write(new Vector3(1f, 2f, 3f));
			pkg.Write(4f);
			pkg.Write(3f);
			pkg.Write(4f);
			pkg.Write(30f);
			pkg.Write(new Vector3(-5f, 0f, 7.5f));
			pkg.Write(6.5f);
			pkg.Write(0f);
			pkg.Write(0f);
			pkg.Write(0f);
			List<VillagePaths.House> houses = VillagePaths.ReadHouses(pkg.GetArray());
			Assert.Equal(2, houses.Count);
			Assert.Equal(new Vector3(1f, 2f, 3f), houses[0].Center);
			Assert.Equal(4f, houses[0].HalfSize);
			Assert.Equal(new Vector2(3f, 4f), houses[0].Half);
			Assert.Equal(30f, houses[0].Yaw);
			Assert.Equal(new Vector3(-5f, 0f, 7.5f), houses[1].Center);
			Assert.Equal(6.5f, houses[1].HalfSize);
			Assert.Equal(Vector2.zero, houses[1].Half);
			Assert.Null(houses[0].Doors);
		}

		/// <summary>
		/// Writes a house by hand the way Village.WriteHouses does
		/// </summary>
		/// <param name="pkg">The package to write it to</param>
		/// <param name="center">Its middle</param>
		/// <param name="halfSize">Its half size</param>
		private static void WriteHouse(ZPackage pkg, Vector3 center, float halfSize)
		{
			pkg.Write(center);
			pkg.Write(halfSize);
			pkg.Write(halfSize);
			pkg.Write(halfSize);
			pkg.Write(0f);
		}

		/// <summary>
		/// Checks that a list cut short reads only the houses fully written, and a count below zero none
		/// </summary>
		[Fact]
		public void ReadsOnlyTheHousesFullyWritten()
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(3);
			WriteHouse(pkg, new Vector3(1f, 2f, 3f), 4f);
			pkg.Write(new Vector3(9f, 9f, 9f));
			pkg.Write(4f);
			List<VillagePaths.House> houses = VillagePaths.ReadHouses(pkg.GetArray());
			Assert.Single(houses);
			Assert.Equal(new Vector3(1f, 2f, 3f), houses[0].Center);
			ZPackage negative = new ZPackage();
			negative.Write(-1);
			WriteHouse(negative, new Vector3(1f, 2f, 3f), 4f);
			Assert.Empty(VillagePaths.ReadHouses(negative.GetArray()));
		}

		/// <summary>
		/// Checks that an empty path is painted nowhere, and a path of one point at it
		/// </summary>
		[Fact]
		public void PaintsAShortPathAtItsPoints()
		{
			Assert.Empty(VillagePaths.PaintSteps(new List<Vector3>(), Spacing, 0f));
			Assert.Equal(new List<int> { 0 }, VillagePaths.PaintSteps(East(1f), Spacing, 0f));
		}

		/// <summary>
		/// Checks that a path is painted at its first point, then each point at least the spacing on from the last
		/// painted, and at its last point however near the one before
		/// </summary>
		[Fact]
		public void PaintsAPathSpacingApart()
		{
			Assert.Equal(new List<int> { 0, 2, 4, 6 }, VillagePaths.PaintSteps(East(1f, 1f, 1f, 1f, 1f, 1f, 1f), Spacing, 0f));
			Assert.Equal(new List<int> { 0, 2, 4, 5 }, VillagePaths.PaintSteps(East(1f, 1f, 1f, 1f, 1f, 1f), Spacing, 0f));
		}

		/// <summary>
		/// Checks that the spacing counts uneven steps along the path, and only across the ground, so a climb adds
		/// nothing to it
		/// </summary>
		[Fact]
		public void SpacesPaintAcrossTheGround()
		{
			List<Vector3> uneven = new List<Vector3> { new Vector3(0f, 1f, 0f), new Vector3(0.5f, 1f, 0f), new Vector3(1f, 1f, 0f), new Vector3(1.6f, 1f, 0f), new Vector3(3f, 1f, 0f) };
			Assert.Equal(new List<int> { 0, 3, 4 }, VillagePaths.PaintSteps(uneven, Spacing, 0f));
			Assert.Equal(new List<int> { 0, 2, 3 }, VillagePaths.PaintSteps(East(1f, 5f, 1f, 1f), Spacing, 0f));
		}

		/// <summary>
		/// Checks that the points under water are left unpainted, the distance across them still counting, so the
		/// first point out of the water is painted - and a last point under water isn't
		/// </summary>
		[Fact]
		public void LeavesTheWaterUnpainted()
		{
			Assert.Equal(new List<int> { 0, 4, 6 }, VillagePaths.PaintSteps(East(1f, 1f, -1f, -1f, 1f, 1f, 1f), Spacing, 0f));
			Assert.Equal(new List<int> { 0, 2 }, VillagePaths.PaintSteps(East(1f, 1f, 1f, -1f), Spacing, 0f));
			Assert.Equal(new List<int> { 2, 4 }, VillagePaths.PaintSteps(East(-1f, -1f, 1f, 1f, 1f), Spacing, 0f));
			Assert.Empty(VillagePaths.PaintSteps(East(-1f, -1f), Spacing, 0f));
		}

		/// <summary>
		/// Checks that a path is painted along each stretch between two points out of the water, leaving out every
		/// stretch with an end in the water, and that a lone point out of the water is painted where it stands
		/// </summary>
		[Fact]
		public void PaintsTheDryStretches()
		{
			List<KeyValuePair<Vector2, Vector2>> stretches = VillagePaths.DryStretches(East(1f, 1f, -1f, 1f, 1f, 1f), 0f);
			Assert.Equal(new List<float> { 0f, 3f, 4f }, stretches.ConvertAll((KeyValuePair<Vector2, Vector2> stretch) => stretch.Key.x));
			Assert.All(stretches, (KeyValuePair<Vector2, Vector2> stretch) => Assert.Equal(stretch.Key.x + 1f, stretch.Value.x));
			Assert.Single(VillagePaths.DryStretches(East(1f), 0f));
			Assert.Empty(VillagePaths.DryStretches(East(-1f), 0f));
			Assert.Empty(VillagePaths.DryStretches(new List<Vector3>(), 0f));
		}

		/// <summary>
		/// Checks how many floors a bridge is laid of - none when it's too short to build, at least one on each bank,
		/// and one more for each 1.9 meters it reaches
		/// </summary>
		/// <param name="length">How far the bridge reaches, in meters</param>
		/// <param name="expected">The floors</param>
		[Theory]
		[InlineData(0f, 0)]
		[InlineData(0.05f, 0)]
		[InlineData(0.1f, 2)]
		[InlineData(1.9f, 2)]
		[InlineData(2f, 3)]
		[InlineData(3.8f, 3)]
		[InlineData(3.9f, 4)]
		[InlineData(14f, 9)]
		public void LaysABridgeOfFloors(float length, int expected)
		{
			Assert.Equal(expected, VillagePaths.BridgeFloors(length));
		}

		/// <summary>
		/// Checks how many floors out from the bank each building material holds up, by the game's support values - 4
		/// of wood, 2 of grausten's ashstone and none of plain stone
		/// </summary>
		/// <param name="maxSupport">The material's most support</param>
		/// <param name="minSupport">Its least</param>
		/// <param name="horizontalLoss">Its loss for every meter out</param>
		/// <param name="expected">The floors held up</param>
		[Theory]
		[InlineData(100f, 10f, 0.2f, 4)]
		[InlineData(2000f, 100f, 1f / 3f, 2)]
		[InlineData(1000f, 100f, 1f, 0)]
		[InlineData(1500f, 20f, 0f, 100)]
		public void HoldsUpFloorsOutFromTheBank(float maxSupport, float minSupport, float horizontalLoss, int expected)
		{
			Assert.Equal(expected, VillagePaths.FloorsHeldOut(maxSupport, minSupport, horizontalLoss));
		}

		/// <summary>
		/// Checks that a wood bridge spans BridgeSpanMax, one whose floors hold up fewer spans less, and one whose floors
		/// hold up none can't be built
		/// </summary>
		[Fact]
		public void SpansWhatTheFloorsHoldUp()
		{
			Assert.Equal(VillagePaths.BridgeSpanMax, VillagePaths.BridgeSpan(4), 3);
			Assert.Equal(6.4f, VillagePaths.BridgeSpan(2), 3);
			Assert.True(VillagePaths.BridgeSpan(0) < 0.1f);
		}

		/// <summary>
		/// Checks that only the Ashlands' and the Deep North's villages build their bridges of grausten
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <param name="expected">Whether its bridges are grausten</param>
		[Theory]
		[InlineData(Heightmap.Biome.AshLands, true)]
		[InlineData(Heightmap.Biome.DeepNorth, true)]
		[InlineData(Heightmap.Biome.Meadows, false)]
		[InlineData(Heightmap.Biome.Mountain, false)]
		[InlineData(Heightmap.Biome.Mistlands, false)]
		[InlineData(Heightmap.Biome.None, false)]
		public void BuildsStoneBridgesInTheHardestBiomes(Heightmap.Biome biome, bool expected)
		{
			Assert.Equal(expected, VillagePaths.UsesStoneBridges(biome));
		}

		/// <summary>
		/// Checks that a longer bridge never takes fewer floors
		/// </summary>
		[Fact]
		public void LaysMoreFloorsForLongerBridges()
		{
			int last = 0;
			for (float length = 0f; length <= 30f; length += 0.05f)
			{
				int floors = VillagePaths.BridgeFloors(length);
				Assert.True(floors >= last, "Fewer floors at " + length);
				last = floors;
			}
		}

		/// <summary>
		/// Checks that the ground within the farm's clearing radius of its middle is cleared, measured level
		/// </summary>
		[Fact]
		public void ClearsWithinTheFarmsRadius()
		{
			List<VillagePaths.House> houses = Houses();
			Assert.True(VillagePaths.InClearing(new Vector3(30f, 20f, 40f), Vector3.zero, 50f, houses));
			Assert.False(VillagePaths.InClearing(new Vector3(30f, 0f, 41f), Vector3.zero, 50f, houses));
		}

		/// <summary>
		/// Checks that the ground inside a house standing past the farm's clearing radius, like one just outside its
		/// fence, is cleared too, out to the house's half size
		/// </summary>
		[Fact]
		public void ClearsInsideAHousePastTheFarmsRadius()
		{
			List<VillagePaths.House> houses = Houses(new Vector3(0f, 0f, 53f));
			Assert.True(VillagePaths.InClearing(new Vector3(2f, 0f, 56f), Vector3.zero, 50f, houses));
			Assert.False(VillagePaths.InClearing(new Vector3(0f, 0f, 58f), Vector3.zero, 50f, houses));
		}

		/// <summary>
		/// Checks that a wild pickable in a field or in its fence is cleared whichever way the field is turned, and one
		/// past its leveled ground is left
		/// </summary>
		/// <param name="yaw">Which way the field is turned, in degrees</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(30f)]
		[InlineData(90f)]
		public void ClearsPickablesOnAFieldsGround(float yaw)
		{
			Vector3 center = new Vector3(20f, 5f, -10f);
			Vector2 half = FarmPlots.FenceHalf(2);
			List<VillagePaths.House> leveled = new List<VillagePaths.House> { FarmFields.LeveledGround(center, yaw, half) };
			Assert.True(VillagePaths.ClearsPickable(center, leveled, false));
			Assert.True(VillagePaths.ClearsPickable(center + FarmPlots.Turn(new Vector3(half.x + 0.4f, 0f, 1f), yaw), leveled, false));
			Assert.True(VillagePaths.ClearsPickable(center + FarmPlots.Turn(new Vector3(1f, 0f, half.y + 0.4f), yaw), leveled, false));
			Assert.False(VillagePaths.ClearsPickable(center + FarmPlots.Turn(new Vector3(half.x + FarmFields.LevelReach + 0.1f, 0f, 1f), yaw), leveled, false));
			Assert.False(VillagePaths.ClearsPickable(center + FarmPlots.Turn(new Vector3(1f, 0f, half.y + FarmFields.LevelReach + 0.1f), yaw), leveled, false));
		}

		/// <summary>
		/// Checks that a pickable a player or a mod built is left on a field's ground, and that a village with no fields,
		/// pens or windmill clears none
		/// </summary>
		[Fact]
		public void LeavesBuiltPickablesAndThoseOffTheFields()
		{
			List<VillagePaths.House> leveled = new List<VillagePaths.House> { FarmFields.LeveledGround(Vector3.zero, 0f, FarmPlots.FenceHalf(1)) };
			Assert.False(VillagePaths.ClearsPickable(Vector3.zero, leveled, true));
			Assert.False(VillagePaths.ClearsPickable(Vector3.zero, new List<VillagePaths.House>(), false));
		}

		/// <summary>
		/// Checks that the box painted across a building's inside holds its walls whether it's turned or not, so every
		/// spot inside them is painted
		/// </summary>
		[Fact]
		public void PaintsAcrossABuildingsInside()
		{
			VillagePaths.House square = new VillagePaths.House { Center = new Vector3(10f, 5f, -3f), HalfSize = 4.5f, Half = new Vector2(4.5f, 3f), Yaw = 0f };
			VillagePaths.FootprintBox(square, out Vector2 low, out Vector2 high);
			Assert.Equal(5.5f, low.x, 3);
			Assert.Equal(-6f, low.y, 3);
			Assert.Equal(14.5f, high.x, 3);
			Assert.Equal(0f, high.y, 3);
			// Turned 45 degrees, its corners reach out to half its diagonal across both ways
			VillagePaths.House turned = new VillagePaths.House { Center = Vector3.zero, HalfSize = 4.5f, Half = new Vector2(4.5f, 3f), Yaw = 45f };
			VillagePaths.FootprintBox(turned, out low, out high);
			float reach = (4.5f + 3f) / Mathf.Sqrt(2f);
			Assert.Equal(reach, high.x, 3);
			Assert.Equal(reach, high.y, 3);
			Assert.Equal(-reach, low.x, 3);
			Assert.Equal(-reach, low.y, 3);
		}
	}
}
