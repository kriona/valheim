using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a city is laid out - its buildings along the roads, the walls around them, and how the wall piece, gate
	/// and tower designs meet the walls' line
	/// </summary>
	public class CityLayoutTests
	{
		/// <summary>
		/// Makes a random pick that's the same each run
		/// </summary>
		/// <param name="seed">The seed</param>
		/// <returns>The pick, from 0 up to but not including the number given</returns>
		internal static System.Func<int, int> Seeded(int seed)
		{
			System.Random random = new System.Random(seed);
			return((int count) => random.Next(count));
		}

		/// <summary>
		/// Reads one of the Plains city's designs from the DLL
		/// </summary>
		/// <param name="name">Its file name, without the extension</param>
		/// <returns>The design</returns>
		internal static VillageBlueprints.Design Design(string name)
		{
			foreach (string resource in VillageBlueprints.ResourceNames(VillageBlueprints.CitiesFolder))
			{
				if (resource.Replace('\\', '/').EndsWith("/" + CityKind.Plains.Folder + "/" + name + ".blueprint"))
				{
					return(VillageBlueprints.Parse(resource, VillageBlueprints.ReadResource(resource)));
				}
			}
			throw new System.Exception("No city design " + name);
		}

		/// <summary>
		/// Reads one of the city's designs from the DLL with its ground markers taken out, the way the game measures it
		/// </summary>
		/// <param name="name">Its file name, without the extension</param>
		/// <returns>The design</returns>
		internal static VillageBlueprints.Design Marked(string name)
		{
			VillageBlueprints.Design design = Design(name);
			CityDesigns.TakeGroundMarkers(design);
			return(design);
		}

		/// <summary>
		/// Makes the buildings of a city of a few sizes
		/// </summary>
		/// <returns>The buildings</returns>
		private static List<CityLayout.Building> Buildings()
		{
			List<CityLayout.Building> buildings = new List<CityLayout.Building>();
			buildings.Add(new CityLayout.Building { Name = "Bakery", Half = new Vector2(9.5f, 7f), Door = new Vector2(0f, -1f) });
			buildings.Add(new CityLayout.Building { Name = "Cookhouse", Half = new Vector2(8f, 8.5f), Door = new Vector2(1f, 0f) });
			buildings.Add(new CityLayout.Building { Name = "Jarl", Half = new Vector2(9f, 8f) });
			buildings.Add(new CityLayout.Building { Name = "Storage", Half = new Vector2(9f, 8f), Door = new Vector2(-1f, 0f) });
			buildings.Add(new CityLayout.Building { Name = "Hub", Half = new Vector2(6f, 5f) });
			buildings.Add(new CityLayout.Building { Name = "Tavern", Half = new Vector2(12f, 9f), Kind = CityLayout.Kind.Tavern });
			buildings.Add(new CityLayout.Building { Name = "Tavern", Half = new Vector2(12f, 9f), Kind = CityLayout.Kind.Tavern });
			buildings.Add(new CityLayout.Building { Name = "Barracks", Half = new Vector2(14f, 9f), Kind = CityLayout.Kind.Barracks });
			return(buildings);
		}

		/// <summary>
		/// Checks that a direction turned by a yaw faces the way Unity turns it, and the yaw to face a direction
		/// </summary>
		[Fact]
		public void TurnsLikeUnity()
		{
			Vector2 east = CityLayout.Turn(new Vector2(0f, 1f), 90f);
			Assert.Equal(1f, east.x, 3);
			Assert.Equal(0f, east.y, 3);
			Assert.Equal(90f, CityLayout.YawToFace(new Vector2(0f, 1f), new Vector2(1f, 0f)));
			Assert.Equal(180f, CityLayout.YawToFace(new Vector2(0f, 1f), new Vector2(0f, -1f)));
			Assert.Equal(270f, CityLayout.YawToFace(new Vector2(0f, 1f), new Vector2(-1f, 0f)));
			Assert.Equal(0f, CityLayout.YawToFace(new Vector2(1f, 0f), new Vector2(1f, 0f)));
		}

		/// <summary>
		/// Checks how far a point is from a box - none inside it or on its edge, straight out past a side, and to the
		/// nearest corner past a corner
		/// </summary>
		/// <param name="x">The point across</param>
		/// <param name="y">The point deep</param>
		/// <param name="distance">How far it should be</param>
		[Theory]
		[InlineData(0f, 0f, 0f)]
		[InlineData(10f, -5f, 0f)]
		[InlineData(15f, 0f, 5f)]
		[InlineData(0f, -9f, 4f)]
		[InlineData(13f, 9f, 5f)]
		[InlineData(-13f, -9f, 5f)]
		public void MeasuresDistanceToABox(float x, float y, float distance)
		{
			CityLayout.Box box = CityLayout.Box.Of(new Vector2(-10f, -5f), new Vector2(10f, 5f));
			Assert.Equal(distance, box.DistanceTo(new Vector2(x, y)), 4);
		}

		/// <summary>
		/// Checks that with every side rated the same, the gates are never on the same side, every pair of sides comes
		/// up first, and a city has a gate on all 4 sides
		/// </summary>
		[Fact]
		public void GatesOnDifferentSides()
		{
			HashSet<int> pairs = new HashSet<int>();
			System.Func<int, int> pick = Seeded(3);
			for (int i = 0; i < 200; i++)
			{
				List<int> gates = CityLayout.PickGates(pick, null);
				Assert.Equal(gates.Count, new HashSet<int>(gates).Count);
				Assert.Equal(CityLayout.MostGates, gates.Count);
				pairs.Add(Mathf.Min(gates[0], gates[1]) * 4 + Mathf.Max(gates[0], gates[1]));
			}
			Assert.Equal(6, pairs.Count);
		}

		/// <summary>
		/// Checks that the gates take the best rated sides - open ones before steep ones before those in the water - and
		/// that the first two, which get the farms, are always the best
		/// </summary>
		/// <param name="north">The north side's rating</param>
		/// <param name="east">The east side's</param>
		/// <param name="south">The south side's</param>
		/// <param name="west">The west side's</param>
		[Theory]
		[InlineData(CityGateSides.Open, CityGateSides.Water, CityGateSides.Steep, CityGateSides.Water)]
		[InlineData(CityGateSides.Water, CityGateSides.Steep, CityGateSides.Open, CityGateSides.Open)]
		[InlineData(CityGateSides.Steep, CityGateSides.Steep, CityGateSides.Water, CityGateSides.Open)]
		[InlineData(CityGateSides.Steeper, CityGateSides.NoFarm, CityGateSides.Steep, CityGateSides.Water)]
		public void GatesTakeTheBestSides(int north, int east, int south, int west)
		{
			int[] ratings = { north, east, south, west };
			System.Func<int, int> pick = Seeded(11);
			for (int i = 0; i < 100; i++)
			{
				List<int> gates = CityLayout.PickGates(pick, ratings);
				for (int g = 1; g < gates.Count; g++)
				{
					Assert.True(ratings[gates[g - 1]] >= ratings[gates[g]], "a gate on a worse side comes first");
				}
				// No side left without a gate is better than one with
				int worstGate = ratings[gates[gates.Count - 1]];
				for (int side = 0; side < 4; side++)
				{
					if (!gates.Contains(side))
					{
						Assert.True(ratings[side] <= worstGate, CityLayout.SideNames[side] + " is better than a side with a gate");
					}
				}
			}
		}

		/// <summary>
		/// Checks that the gates past the first two go on every open side and only there - none with fewer than 3 open,
		/// 3 with 3 open, and 4 with all open
		/// </summary>
		/// <param name="north">The north side's rating</param>
		/// <param name="east">The east side's</param>
		/// <param name="south">The south side's</param>
		/// <param name="west">The west side's</param>
		/// <param name="count">How many gates the city has</param>
		[Theory]
		[InlineData(CityGateSides.Open, CityGateSides.Water, CityGateSides.Steep, CityGateSides.Water, 2)]
		[InlineData(CityGateSides.Open, CityGateSides.Steeper, CityGateSides.Open, CityGateSides.Steeper, 2)]
		[InlineData(CityGateSides.Open, CityGateSides.Steeper, CityGateSides.Open, CityGateSides.Open, 3)]
		[InlineData(CityGateSides.Open, CityGateSides.Open, CityGateSides.Water, CityGateSides.Open, 3)]
		[InlineData(CityGateSides.Open, CityGateSides.Open, CityGateSides.Open, CityGateSides.Open, 4)]
		public void ExtraGatesOnEveryOpenSide(int north, int east, int south, int west, int count)
		{
			int[] ratings = { north, east, south, west };
			System.Func<int, int> pick = Seeded(5);
			for (int i = 0; i < 200; i++)
			{
				List<int> gates = CityLayout.PickGates(pick, ratings);
				Assert.Equal(count, gates.Count);
				for (int g = CityLayout.GateCount; g < gates.Count; g++)
				{
					Assert.Equal(CityGateSides.Open, ratings[gates[g]]);
				}
			}
		}

		/// <summary>
		/// Checks that given which sides have a way out, the gates past the first two go on every side with one and only
		/// there, however the side is rated for a farm, while the first two still take the best rated sides
		/// </summary>
		/// <param name="wayNorth">Whether the north side has a way out</param>
		/// <param name="wayEast">Whether the east side has one</param>
		/// <param name="waySouth">Whether the south side has one</param>
		/// <param name="wayWest">Whether the west side has one</param>
		/// <param name="count">How many gates the city has</param>
		[Theory]
		[InlineData(true, true, true, true, 4)]
		[InlineData(true, true, true, false, 3)]
		[InlineData(true, true, false, true, 3)]
		[InlineData(true, true, false, false, 2)]
		[InlineData(false, false, false, false, 2)]
		public void ExtraGatesOnEverySideWithAWayOut(bool wayNorth, bool wayEast, bool waySouth, bool wayWest, int count)
		{
			int[] ratings = { CityGateSides.Open, CityGateSides.Open, CityGateSides.NoFarm, CityGateSides.Steeper };
			bool[] ways = { wayNorth, wayEast, waySouth, wayWest };
			System.Func<int, int> pick = Seeded(9);
			for (int i = 0; i < 200; i++)
			{
				List<int> gates = CityLayout.PickGates(pick, ratings, ways);
				Assert.Equal(count, gates.Count);
				Assert.Equal(new HashSet<int> { 0, 1 }, new HashSet<int>(gates.GetRange(0, CityLayout.GateCount)));
				for (int g = CityLayout.GateCount; g < gates.Count; g++)
				{
					Assert.True(ways[gates[g]], CityLayout.SideNames[gates[g]] + " has no way out but got a gate");
				}
			}
		}

		/// <summary>
		/// Checks that every building is laid out clear of the plaza, the roads and each other, with its doors toward
		/// the road it stands by, and that the first tavern takes a corner by the plaza
		/// </summary>
		/// <param name="seed">The random seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(7)]
		[InlineData(42)]
		public void BuildingsClearOfRoadsAndEachOther(int seed)
		{
			List<CityLayout.Building> buildings = Buildings();
			CityLayout.Plan plan = CityLayout.Lay(new Vector2(14f, 14f), buildings, Seeded(seed));
			Assert.Empty(plan.Unplaced);
			Assert.Equal(buildings.Count, plan.Buildings.Count);
			for (int i = 0; i < plan.Buildings.Count; i++)
			{
				CityLayout.Placed placed = plan.Buildings[i];
				Assert.False(placed.Box.Overlaps(plan.PlazaRoad));
				foreach (CityLayout.Road road in plan.Roads)
				{
					Assert.False(placed.Box.Overlaps(road.Box.Grow(CityLayout.Gap - 0.01f)), placed.Building.Name + " is on a road");
				}
				for (int j = i + 1; j < plan.Buildings.Count; j++)
				{
					Assert.False(placed.Box.Overlaps(plan.Buildings[j].Box.Grow(CityLayout.Gap - 0.01f)), placed.Building.Name + " crowds " + plan.Buildings[j].Building.Name);
				}
				// Its doors turned toward the side it faces
				Vector2 door = CityLayout.Turn(placed.Building.Door, placed.Yaw);
				Assert.True(Vector2.Dot(door, CityLayout.Sides[placed.Facing]) > 0.99f, placed.Building.Name + " doesn't face its road");
				Assert.True(plan.Inside.Contains(placed.Box));
			}
			Assert.True(plan.Buildings.Find((CityLayout.Placed placed) => placed.Building.Kind == CityLayout.Kind.Tavern).AtCorner);
		}

		/// <summary>
		/// Checks that the corners by the plaza fill before any plot farther out along a road
		/// </summary>
		[Fact]
		public void CornersFirst()
		{
			List<CityLayout.Building> buildings = new List<CityLayout.Building>();
			for (int i = 0; i < 4; i++)
			{
				buildings.Add(new CityLayout.Building { Name = "House " + i, Half = new Vector2(6f, 6f) });
			}
			CityLayout.Plan plan = CityLayout.Lay(new Vector2(14f, 14f), buildings, Seeded(5));
			foreach (CityLayout.Placed placed in plan.Buildings)
			{
				Assert.True(placed.AtCorner);
			}
		}

		/// <summary>
		/// Checks that the second tavern and the barracks take a corner by the plaza on the first and second gates'
		/// roads
		/// </summary>
		/// <param name="seed">The random seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(7)]
		[InlineData(42)]
		public void GateBuildingsByThePlaza(int seed)
		{
			CityLayout.Plan plan = CityLayout.Lay(new Vector2(14f, 14f), Buildings(), Seeded(seed));
			// The first tavern is laid out first, then the second and the barracks
			CityLayout.Placed tavern = plan.Buildings[1];
			CityLayout.Placed barracks = plan.Buildings[2];
			Assert.Equal(CityLayout.Kind.Tavern, tavern.Building.Kind);
			Assert.Equal(CityLayout.Kind.Barracks, barracks.Building.Kind);
			Assert.True(tavern.AtCorner);
			Assert.True(barracks.AtCorner);
			CityLayout.Road roadA = plan.Roads.Find((CityLayout.Road road) => road.Side == plan.GateA);
			CityLayout.Road roadB = plan.Roads.Find((CityLayout.Road road) => road.Side == plan.GateB);
			Assert.True(tavern.Box.Overlaps(roadA.Box.Grow(CityLayout.Gap + 0.01f)));
			Assert.True(barracks.Box.Overlaps(roadB.Box.Grow(CityLayout.Gap + 0.01f)));
		}

		/// <summary>
		/// Checks that every building's front faces a way in - a road or lane Gap out from it, or the city's edge, where
		/// the walls' ring road runs - and that each lane has a building beside it on its far side from the plaza
		/// </summary>
		/// <param name="seed">The random seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(7)]
		[InlineData(42)]
		public void EveryFrontFacesAWay(int seed)
		{
			AssertFrontsFaceAWay(CityLayout.Lay(new Vector2(14f, 14f), Buildings(), Seeded(seed)));
		}

		/// <summary>
		/// Checks that a city with more buildings than its roads' first two rows hold lays lanes, with every building's
		/// front still facing a way in
		/// </summary>
		/// <param name="seed">The random seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(7)]
		public void LanesForManyBuildings(int seed)
		{
			List<CityLayout.Building> buildings = Buildings();
			for (int i = 0; i < 40; i++)
			{
				buildings.Add(new CityLayout.Building { Name = "House " + i, Half = new Vector2(5f, 5f) });
			}
			CityLayout.Plan plan = CityLayout.LaySmallest(new Vector2(14f, 14f), buildings, Seeded(seed));
			Assert.Empty(plan.Unplaced);
			Assert.Contains(plan.Roads, (CityLayout.Road road) => road.Lane);
			AssertFrontsFaceAWay(plan);
		}

		/// <summary>
		/// Checks that the Player House stands farther from the barracks than any house the size of it, which it can
		/// always trade plots with, still clear of the other buildings and facing a way in
		/// </summary>
		/// <param name="seed">The random seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(7)]
		[InlineData(42)]
		public void PlayerHouseFarFromTheBarracks(int seed)
		{
			List<CityLayout.Building> buildings = Buildings();
			for (int i = 0; i < 20; i++)
			{
				buildings.Add(new CityLayout.Building { Name = "House " + i, Half = new Vector2(5f, 5f) });
			}
			buildings.Add(new CityLayout.Building { Name = "Player_House", Half = new Vector2(5f, 5f), Kind = CityLayout.Kind.PlayerHouse });
			CityLayout.Plan plan = CityLayout.Lay(new Vector2(14f, 14f), buildings, Seeded(seed));
			Assert.Empty(plan.Unplaced);
			CityLayout.Placed barracks = plan.Buildings.Find((CityLayout.Placed placed) => placed.Building.Kind == CityLayout.Kind.Barracks);
			CityLayout.Placed house = plan.Buildings.Find((CityLayout.Placed placed) => placed.Building.Kind == CityLayout.Kind.PlayerHouse);
			float away = Vector2.Distance(house.Center, barracks.Center);
			foreach (CityLayout.Placed placed in plan.Buildings)
			{
				if (placed.Building.Name.StartsWith("House "))
				{
					Assert.True(Vector2.Distance(placed.Center, barracks.Center) <= away + 0.01f, placed.Building.Name + " is farther from the barracks");
				}
			}
			for (int i = 0; i < plan.Buildings.Count; i++)
			{
				for (int j = i + 1; j < plan.Buildings.Count; j++)
				{
					Assert.False(plan.Buildings[i].Box.Overlaps(plan.Buildings[j].Box.Grow(CityLayout.Gap - 0.01f)), plan.Buildings[i].Building.Name + " crowds " + plan.Buildings[j].Building.Name);
				}
			}
			AssertFrontsFaceAWay(plan);
		}

		/// <summary>
		/// Checks that the Cookhouse and the Bakery are laid out with no more than a road or lane and the gaps beside it
		/// between them, still clear of the other buildings and facing a way in
		/// </summary>
		/// <param name="seed">The random seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(7)]
		[InlineData(42)]
		[InlineData(99)]
		public void KitchensSideBySide(int seed)
		{
			List<CityLayout.Building> buildings = Buildings();
			for (int i = 0; i < 20; i++)
			{
				buildings.Add(new CityLayout.Building { Name = "House " + i, Half = new Vector2(5f + (i % 3) * 2f, 5f + (i % 2) * 2f) });
			}
			CityLayout.Plan plan = CityLayout.Lay(new Vector2(14f, 14f), buildings, Seeded(seed));
			Assert.Empty(plan.Unplaced);
			CityLayout.Placed bakery = plan.Buildings.Find((CityLayout.Placed placed) => placed.Building.Name == CityLayout.BakeryName);
			CityLayout.Placed cookhouse = plan.Buildings.Find((CityLayout.Placed placed) => placed.Building.Name == CityLayout.CookhouseName);
			Assert.True(CityLayout.Apart(bakery.Box, cookhouse.Box) <= CityLayout.GateRoadWidth + 2f * CityLayout.Gap + 0.01f, "The kitchens are " + CityLayout.Apart(bakery.Box, cookhouse.Box) + "m apart");
			for (int i = 0; i < plan.Buildings.Count; i++)
			{
				for (int j = i + 1; j < plan.Buildings.Count; j++)
				{
					Assert.False(plan.Buildings[i].Box.Overlaps(plan.Buildings[j].Box.Grow(CityLayout.Gap - 0.01f)), plan.Buildings[i].Building.Name + " crowds " + plan.Buildings[j].Building.Name);
				}
			}
			AssertFrontsFaceAWay(plan);
		}

		/// <summary>
		/// Checks that a building's beehives' side turns with it
		/// </summary>
		[Fact]
		public void HiveSideTurnsWithTheBuilding()
		{
			CityLayout.Building brewery = new CityLayout.Building { Name = "Brewery", Half = new Vector2(9f, 10f), Hives = new Vector2(-0.3f, -0.95f) };
			Assert.Equal(2, CityLayout.HiveSide(new CityLayout.Placed { Building = brewery, Yaw = 0f }));
			Assert.Equal(3, CityLayout.HiveSide(new CityLayout.Placed { Building = brewery, Yaw = 90f }));
			Assert.Equal(0, CityLayout.HiveSide(new CityLayout.Placed { Building = brewery, Yaw = 180f }));
			Assert.Equal(1, CityLayout.HiveSide(new CityLayout.Placed { Building = brewery, Yaw = 270f }));
		}

		/// <summary>
		/// Checks the open ground on a building's beehives' side - out to the nearest building in line with it there,
		/// leaving out one beside it, or with none, out to the city's edge and across the walls' ring road
		/// </summary>
		[Fact]
		public void MeasuresOpenGroundByTheHives()
		{
			CityLayout.Box plazaRoad = CityLayout.Box.Of(new Vector2(-10f, -10f), new Vector2(10f, 10f));
			CityLayout.Building brewery = new CityLayout.Building { Name = "Brewery", Half = new Vector2(5f, 5f), Hives = new Vector2(0f, -1f) };
			CityLayout.Placed hives = new CityLayout.Placed { Building = brewery, Center = new Vector2(0f, -20f), Box = CityLayout.Box.Of(new Vector2(-5f, -25f), new Vector2(5f, -15f)) };
			CityLayout.Placed beside = new CityLayout.Placed { Building = new CityLayout.Building { Name = "Beside" }, Box = CityLayout.Box.Of(new Vector2(6f, -40f), new Vector2(16f, -15f)) };
			List<CityLayout.Placed> buildings = new List<CityLayout.Placed> { hives, beside };
			// The edge is where the building beside it reaches, 15 meters past the hives' side, and the ring road lies past it
			Assert.Equal(15f + CityLayout.Gap + CityWalls.RingRoadWidth, CityLayout.OpenGround(plazaRoad, buildings, hives), 3);
			CityLayout.Placed behind = new CityLayout.Placed { Building = new CityLayout.Building { Name = "Behind" }, Box = CityLayout.Box.Of(new Vector2(-8f, -38f), new Vector2(2f, -31f)) };
			buildings.Add(behind);
			Assert.Equal(6f, CityLayout.OpenGround(plazaRoad, buildings, hives), 3);
			buildings.Remove(beside);
			buildings.Remove(behind);
			Assert.Equal(CityLayout.Gap + CityWalls.RingRoadWidth, CityLayout.OpenGround(plazaRoad, buildings, hives), 3);
		}

		/// <summary>
		/// Checks that a building with beehives on one side trades plots for more open ground there, never less than it
		/// had where it was laid out, with every building still placed, clear of each other and facing a way in
		/// </summary>
		/// <param name="seed">The random seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(7)]
		[InlineData(42)]
		[InlineData(99)]
		public void HivesGetOpenGround(int seed)
		{
			CityLayout.Plan without = CityLayout.Lay(new Vector2(14f, 14f), HiveCity(false), Seeded(seed));
			CityLayout.Plan with = CityLayout.Lay(new Vector2(14f, 14f), HiveCity(true), Seeded(seed));
			Assert.Empty(with.Unplaced);
			CityLayout.Placed before = without.Buildings.Find((CityLayout.Placed placed) => placed.Building.Name == "Brewery");
			before.Building.Hives = new Vector2(0f, -1f);
			CityLayout.Placed after = with.Buildings.Find((CityLayout.Placed placed) => placed.Building.Name == "Brewery");
			float openBefore = CityLayout.OpenGround(without.PlazaRoad, without.Buildings, before);
			float openAfter = CityLayout.OpenGround(with.PlazaRoad, with.Buildings, after);
			Assert.True(openAfter >= openBefore - 0.01f, "The hives' open ground went from " + openBefore + "m to " + openAfter + "m");
			Assert.Equal(without.Buildings.Count, with.Buildings.Count);
			for (int i = 0; i < with.Buildings.Count; i++)
			{
				for (int j = i + 1; j < with.Buildings.Count; j++)
				{
					Assert.False(with.Buildings[i].Box.Overlaps(with.Buildings[j].Box.Grow(CityLayout.Gap - 0.01f)), with.Buildings[i].Building.Name + " crowds " + with.Buildings[j].Building.Name);
				}
			}
			AssertFrontsFaceAWay(with);
		}

		/// <summary>
		/// Checks that over several layouts, the beehives' trade for open ground moves the building with them at least
		/// once, so the trade isn't left out
		/// </summary>
		[Fact]
		public void HivesTradePlotsSometimes()
		{
			int moved = 0;
			foreach (int seed in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 })
			{
				CityLayout.Plan without = CityLayout.Lay(new Vector2(14f, 14f), HiveCity(false), Seeded(seed));
				CityLayout.Plan with = CityLayout.Lay(new Vector2(14f, 14f), HiveCity(true), Seeded(seed));
				Vector2 before = without.Buildings.Find((CityLayout.Placed placed) => placed.Building.Name == "Brewery").Center;
				Vector2 after = with.Buildings.Find((CityLayout.Placed placed) => placed.Building.Name == "Brewery").Center;
				if (Vector2.Distance(before, after) > 0.01f)
				{
					moved++;
				}
			}
			Assert.True(moved > 0, "The Brewery never moved for its hives");
		}

		/// <summary>
		/// Makes the buildings of a city with a Brewery-sized building among houses of a few sizes
		/// </summary>
		/// <param name="hives">Whether the Brewery has its beehives at its back, or none on one side</param>
		/// <returns>The buildings</returns>
		private static List<CityLayout.Building> HiveCity(bool hives)
		{
			List<CityLayout.Building> buildings = Buildings();
			buildings.Add(new CityLayout.Building { Name = "Brewery", Half = new Vector2(9f, 10f), Hives = (hives ? new Vector2(0f, -1f) : Vector2.zero) });
			for (int i = 0; i < 20; i++)
			{
				buildings.Add(new CityLayout.Building { Name = "House " + i, Half = new Vector2(7f + (i % 3) * 2f, 7f + (i % 2) * 2f) });
			}
			return(buildings);
		}

		/// <summary>
		/// Checks the ground between two boxes - none when they touch, along one axis when they're side by side, and
		/// corner to corner when they're apart on both
		/// </summary>
		[Fact]
		public void MeasuresGroundBetweenBoxes()
		{
			CityLayout.Box a = CityLayout.Box.Of(new Vector2(0f, 0f), new Vector2(2f, 2f));
			Assert.Equal(0f, CityLayout.Apart(a, CityLayout.Box.Of(new Vector2(2f, 0f), new Vector2(4f, 2f))), 3);
			Assert.Equal(3f, CityLayout.Apart(a, CityLayout.Box.Of(new Vector2(5f, 1f), new Vector2(6f, 4f))), 3);
			Assert.Equal(5f, CityLayout.Apart(a, CityLayout.Box.Of(new Vector2(-6f, -7f), new Vector2(-3f, -4f))), 3);
		}

		/// <summary>
		/// Checks that the second kitchen moves to just after the first, leaving the others in their order
		/// </summary>
		[Fact]
		public void KitchensLaidOutInTurn()
		{
			List<CityLayout.Building> buildings = new List<CityLayout.Building>();
			foreach (string name in new[] { "Jarl", "Cookhouse", "Hub", "Storage", "Bakery", "Shop" })
			{
				buildings.Add(new CityLayout.Building { Name = name });
			}
			CityLayout.KitchensInTurn(buildings);
			Assert.Equal(new[] { "Jarl", "Cookhouse", "Bakery", "Hub", "Storage", "Shop" }, buildings.ConvertAll((CityLayout.Building building) => building.Name));
			List<CityLayout.Building> one = new List<CityLayout.Building> { new CityLayout.Building { Name = "Hub" }, new CityLayout.Building { Name = "Bakery" } };
			CityLayout.KitchensInTurn(one);
			Assert.Equal("Bakery", one[1].Name);
		}

		/// <summary>
		/// Checks that every building's front faces a way in - a road or lane Gap out from it, or the city's edge, where
		/// the walls' ring road runs - and that each lane has a building beside it on its far side from the plaza
		/// </summary>
		/// <param name="plan">The layout</param>
		private static void AssertFrontsFaceAWay(CityLayout.Plan plan)
		{
			foreach (CityLayout.Placed placed in plan.Buildings)
			{
				Vector2 facing = CityLayout.Sides[placed.Facing];
				Vector2 front = placed.Center + facing * (CityLayout.Reach(CityLayout.Box.Around(Vector2.zero, placed.Box.Max - placed.Center), placed.Facing) + CityLayout.Gap + 0.5f);
				bool onRoad = plan.Roads.Exists((CityLayout.Road road) => road.Box.Contains(front));
				Assert.True(onRoad || !plan.Inside.Contains(front), placed.Building.Name + " faces no way in");
			}
			foreach (CityLayout.Road lane in plan.Roads.FindAll((CityLayout.Road road) => road.Lane))
			{
				Vector2 middle = lane.Box.Center;
				Vector2 outward = ((lane.Box.Max.y - lane.Box.Min.y > lane.Box.Max.x - lane.Box.Min.x) ? new Vector2(Mathf.Sign(middle.x), 0f) : new Vector2(0f, Mathf.Sign(middle.y)));
				Assert.Contains(plan.Buildings, (CityLayout.Placed placed) => placed.Box.Overlaps(lane.Box.Grow(CityLayout.Gap + 0.01f)) && Vector2.Dot(placed.Center - middle, outward) > 0f);
			}
		}

		/// <summary>
		/// Checks that the layout kept out of several tries reaches no farther from the plaza than the first try, which
		/// takes the same picks a single layout does
		/// </summary>
		/// <param name="seed">The random seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(7)]
		[InlineData(42)]
		public void KeepsTheSmallest(int seed)
		{
			CityLayout.Plan first = CityLayout.Lay(new Vector2(14f, 14f), Buildings(), Seeded(seed));
			CityLayout.Plan smallest = CityLayout.LaySmallest(new Vector2(14f, 14f), Buildings(), Seeded(seed));
			Assert.Empty(smallest.Unplaced);
			Assert.True(CityLayout.Farthest(smallest.Inside) <= CityLayout.Farthest(first.Inside) + 0.001f);
		}

		/// <summary>
		/// Checks how deep a row of buildings is, by the deepest from its doors back, and how long the gates' roads'
		/// buildings are along their road, leaving out the first tavern and the other buildings
		/// </summary>
		[Fact]
		public void MeasuresRows()
		{
			List<CityLayout.Building> buildings = new List<CityLayout.Building>();
			buildings.Add(new CityLayout.Building { Name = "Side door", Half = new Vector2(11f, 3f), Door = new Vector2(1f, 0f) });
			buildings.Add(new CityLayout.Building { Name = "Front door", Half = new Vector2(10f, 7f), Door = new Vector2(0f, 1f) });
			buildings.Add(new CityLayout.Building { Name = "Tavern", Half = new Vector2(20f, 4f), Door = new Vector2(0f, 1f), Kind = CityLayout.Kind.Tavern });
			buildings.Add(new CityLayout.Building { Name = "Tavern", Half = new Vector2(12f, 4f), Door = new Vector2(0f, 1f), Kind = CityLayout.Kind.Tavern });
			buildings.Add(new CityLayout.Building { Name = "Barracks", Half = new Vector2(4f, 9f), Door = new Vector2(1f, 0f), Kind = CityLayout.Kind.Barracks });
			Assert.Equal(22f, CityLayout.RowDepth(buildings));
			Assert.Equal(24f, CityLayout.GateRoadLength(buildings));
			Assert.Equal(new[] { "Side door", "Front door" }, CityLayout.Wherever(buildings, true).ConvertAll((CityLayout.Building building) => building.Name));
			Assert.Equal(new[] { "Tavern", "Tavern", "Barracks" }, CityLayout.Wherever(buildings, false).ConvertAll((CityLayout.Building building) => building.Name));
		}

		/// <summary>
		/// Checks that the lanes nearest the roads they run alongside are spaced for two rows of the buildings going
		/// wherever there's room, and kept past the taverns and the barracks when those are deeper
		/// </summary>
		/// <param name="depth">How deep a row of the buildings going wherever there's room is</param>
		/// <param name="firstDepth">How deep the deepest tavern or barracks is</param>
		/// <param name="nearest">How far the nearest lane's edge should be from the plaza's middle</param>
		[Theory]
		[InlineData(10f, 15f, 26f)]
		[InlineData(5f, 30f, 35f)]
		public void LanesClearTheTavernsAndBarracks(float depth, float firstDepth, float nearest)
		{
			CityLayout.Plan plan = new CityLayout.Plan();
			plan.Plaza = CityLayout.Box.Around(Vector2.zero, new Vector2(14f, 14f));
			plan.PlazaRoad = plan.Plaza.Grow(CityLayout.PlazaRoadWidth);
			plan.Gates = new List<int> { 0, 2 };
			List<CityLayout.Road> lanes = CityLayout.Lanes(plan, 0, depth, firstDepth, 0f);
			float east = lanes.FindAll((CityLayout.Road lane) => lane.Box.Center.x > 0f).Min((CityLayout.Road lane) => lane.Box.Min.x);
			float west = lanes.FindAll((CityLayout.Road lane) => lane.Box.Center.x < 0f).Max((CityLayout.Road lane) => lane.Box.Max.x);
			Assert.Equal(nearest, east, 3);
			Assert.Equal(-nearest, west, 3);
		}

		/// <summary>
		/// Checks how the wall piece meets the walls' line - 4 meters long, its inside across the line, reaching out as
		/// far as its walkway
		/// </summary>
		[Fact]
		public void MeasuresWallPiece()
		{
			VillageBlueprints.Design design = Marked("Wall_Segment");
			Assert.True(CityParts.MeasureWall(design.Parts, out CityWalls.Piece piece));
			Assert.Equal(4f, piece.Pitch, 2);
			Assert.Equal(1f, Mathf.Abs(piece.Along.x), 2);
			Assert.Equal(1f, Mathf.Abs(piece.Inside.y), 2);
			Assert.InRange(piece.InsideReach, 3f, 4f);
		}

		/// <summary>
		/// Checks how the gate meets the walls' line - its opening between its doors, its inside away from its
		/// drawbridge, its walls running 6 meters either way, and its drawbridge 1.25 meters out past the line
		/// </summary>
		[Fact]
		public void MeasuresGate()
		{
			VillageBlueprints.Design design = Marked("Gate");
			Assert.True(CityParts.MeasureGate(design.Parts, (VillageBlueprints.Part part) => part.Prefab == "darkwood_gate", out CityWalls.Piece piece));
			Assert.Equal(1f, Mathf.Abs(piece.Along.x), 2);
			Assert.Equal(1f, piece.Inside.y, 2);
			Assert.Equal(-6f, piece.SpanMin, 2);
			Assert.Equal(6f, piece.SpanMax, 2);
			Assert.Equal(1.25f, piece.BridgeReach, 2);
		}

		/// <summary>
		/// Checks how the wall piece with stairs meets the walls' line - 12 meters long, its inside the side its stairs
		/// are on, and its stairs climbing toward the design's east
		/// </summary>
		[Fact]
		public void MeasuresStairs()
		{
			VillageBlueprints.Design design = Marked("Wall_Stairs");
			Assert.True(CityParts.MeasureStairs(design.Parts, out CityWalls.Piece piece));
			Assert.Equal(12f, piece.Pitch, 2);
			Assert.Equal(1f, Mathf.Abs(piece.Along.x), 2);
			Assert.Equal(1f, piece.Inside.y, 2);
			Assert.Equal(1f, piece.Along.x * piece.Rise, 2);
			Assert.False(CityParts.MeasureStairs(Marked("Wall_Segment").Parts, out _));
		}

		/// <summary>
		/// Checks that mirroring a wall piece with stairs mirrors which way along the walls they climb once it's turned
		/// to face into the city
		/// </summary>
		[Fact]
		public void MirroredStairsClimbTheOtherWay()
		{
			Assert.True(CityParts.MeasureStairs(Marked("Wall_Stairs").Parts, out CityWalls.Piece stairs));
			for (int side = 0; side < 4; side++)
			{
				CityWalls.Opening before = CityWalls.StairsAt(side, -18f, -6f, -1f, stairs);
				CityWalls.Opening after = CityWalls.StairsAt(side, 6f, 18f, 1f, stairs);
				Assert.NotEqual(before.Mirrored, after.Mirrored);
				Assert.Equal(-1f, Climb(before, side, stairs), 2);
				Assert.Equal(1f, Climb(after, side, stairs), 2);
			}
		}

		/// <summary>
		/// Works out which way along its side stairs laid out there climb
		/// </summary>
		/// <param name="opening">The stairs</param>
		/// <param name="side">The side, an index into CityLayout.Sides</param>
		/// <param name="stairs">How the wall piece with stairs meets the line, as drawn</param>
		/// <returns>1 along CityWalls.AxisOf, -1 against it</returns>
		private static float Climb(CityWalls.Opening opening, int side, CityWalls.Piece stairs)
		{
			CityWalls.Piece built = (opening.Mirrored ? stairs.Mirrored() : stairs);
			Vector2 inside = CityLayout.Turn(built.Inside, opening.Yaw);
			Assert.True(Vector2.Dot(inside, CityLayout.Sides[side]) < -0.99f);
			return(Mathf.Sign(Vector2.Dot(CityLayout.Turn(built.Along, opening.Yaw), CityWalls.AxisOf(side)) * built.Rise));
		}

		/// <summary>
		/// Checks how the tower meets the walls' line - two arms of 9 meters at right angles
		/// </summary>
		[Fact]
		public void MeasuresTower()
		{
			VillageBlueprints.Design design = Marked("Tower");
			Assert.True(CityParts.MeasureTower(design.Parts, out CityWalls.Piece piece));
			Assert.Equal(9f, piece.Arm, 2);
			Assert.Equal(0f, Vector2.Dot(piece.ArmA, piece.ArmB), 2);
		}

		/// <summary>
		/// Checks that a tower whose own outer faces are double walls, with more pairs than its arms, still meets the
		/// line at its arms - the corner where the walls leaving it to the design's edges cross, not the outer faces'
		/// </summary>
		[Fact]
		public void MeasuresTowerByItsArmsPastDoubleFaces()
		{
			List<VillageBlueprints.Part> parts = new List<VillageBlueprints.Part>();
			// Outer faces, 8 meters long on x = 3 and z = 3, and arms 4 meters long on x = 6 and z = 6 out to the edge at 15
			foreach (float along in new[] { 5f, 9f })
			{
				AddPair(parts, new Vector2(along, 3f), true);
				AddPair(parts, new Vector2(3f, along), false);
			}
			AddPair(parts, new Vector2(13f, 6f), true);
			AddPair(parts, new Vector2(6f, 13f), false);
			Assert.True(CityParts.MeasureTower(parts, out CityWalls.Piece piece));
			Assert.Equal(6f, piece.Anchor.x, 2);
			Assert.Equal(6f, piece.Anchor.y, 2);
			Assert.Equal(9f, piece.Arm, 2);
			Assert.True(piece.Inside.x > 0f && piece.Inside.y > 0f);
		}

		/// <summary>
		/// Adds a double wall's two stones, a meter apart, around a point
		/// </summary>
		/// <param name="parts">The design's pieces, added to</param>
		/// <param name="middle">The point between the stones, seen from above</param>
		/// <param name="alongX">True for a wall running along x, false for one along z</param>
		private static void AddPair(List<VillageBlueprints.Part> parts, Vector2 middle, bool alongX)
		{
			Quaternion rotation = (alongX ? Quaternion.identity : new Quaternion(0f, 0.7071068f, 0f, 0.7071068f));
			Vector3 across = (alongX ? new Vector3(0f, 0f, 0.5f) : new Vector3(0.5f, 0f, 0f));
			Vector3 at = new Vector3(middle.x, 0f, middle.y);
			parts.Add(new VillageBlueprints.Part { Prefab = CityParts.WallStone, Position = at - across, Rotation = rotation });
			parts.Add(new VillageBlueprints.Part { Prefab = CityParts.WallStone, Position = at + across, Rotation = rotation });
		}

		/// <summary>
		/// Checks that the walls go around the buildings with room for the ring road, with a tower at each corner, each
		/// gate on its road, and every stretch between them filled with whole wall pieces
		/// </summary>
		/// <param name="seed">The random seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(7)]
		[InlineData(42)]
		[InlineData(99)]
		public void WallsFillWithWholePieces(int seed)
		{
			Assert.True(CityParts.MeasureWall(Marked("Wall_Segment").Parts, out CityWalls.Piece wall));
			Assert.True(CityParts.MeasureGate(Marked("Gate").Parts, (VillageBlueprints.Part part) => part.Prefab == "darkwood_gate", out CityWalls.Piece gate));
			Assert.True(CityParts.MeasureTower(Marked("Tower").Parts, out CityWalls.Piece tower));
			CityLayout.Plan layout = CityLayout.Lay(new Vector2(14f, 14f), Buildings(), Seeded(seed));
			CityWalls.Plan walls = CityWalls.Lay(layout, wall, gate, tower);
			Assert.False(walls.Overlapped);
			Assert.True(walls.RingInner.Contains(layout.Inside));
			Assert.Equal(4, walls.Pieces.FindAll((CityWalls.Placed placed) => placed.Kind == CityWalls.Kind.Tower).Count);
			Assert.Equal(layout.Gates.Count, walls.Pieces.FindAll((CityWalls.Placed placed) => placed.Kind == CityWalls.Kind.Gate).Count);
			Assert.Equal(layout.Gates.Count, walls.Gates.Length);
			// Each gate's opening on the middle of its road
			for (int i = 0; i < layout.Gates.Count; i++)
			{
				Assert.Equal(0f, Vector2.Dot(walls.Gates[i], CityWalls.AxisOf(layout.Gates[i])), 3);
			}
			// The gate's opening lands where its design's opening is
			foreach (CityWalls.Placed placed in walls.Pieces.FindAll((CityWalls.Placed placed) => placed.Kind == CityWalls.Kind.Gate))
			{
				Vector2 opening = placed.Position + CityLayout.Turn(gate.Anchor, placed.Yaw);
				Vector2 expected = CityLayout.Sides[placed.Side] * CityLayout.Reach(walls.Line, placed.Side);
				Assert.Equal(expected.x, opening.x, 2);
				Assert.Equal(expected.y, opening.y, 2);
				Vector2 inside = CityLayout.Turn(gate.Inside, placed.Yaw);
				Assert.True(Vector2.Dot(inside, CityLayout.Sides[placed.Side]) < -0.99f);
			}
			// Each tower's corner on a corner of the line
			foreach (CityWalls.Placed placed in walls.Pieces.FindAll((CityWalls.Placed placed) => placed.Kind == CityWalls.Kind.Tower))
			{
				Vector2 corner = placed.Position + CityLayout.Turn(tower.Anchor, placed.Yaw);
				Assert.True(Mathf.Abs(Mathf.Abs(corner.x - walls.Line.Center.x) * 2f - (walls.Line.Max.x - walls.Line.Min.x)) < 0.01f);
				Assert.True(Mathf.Abs(Mathf.Abs(corner.y - walls.Line.Center.y) * 2f - (walls.Line.Max.y - walls.Line.Min.y)) < 0.01f);
			}
			// The roads run on to the ring road, and those to a gate through it to its drawbridge
			foreach (CityLayout.Road road in walls.Roads)
			{
				if (road.Side >= 0)
				{
					float expected = (road.Gate ? CityLayout.Reach(walls.Line, road.Side) + gate.BridgeReach : CityLayout.Reach(walls.RingInner, road.Side));
					Assert.Equal(expected, CityLayout.Reach(road.Box, road.Side), 2);
				}
			}
		}

		/// <summary>
		/// Checks that walls with stairs have stairs on either side of each gate and one beside where the gate would be
		/// on each side without one, each facing into the city, on the line and climbing away from the gate's spot, with
		/// the walls still filling with whole pieces
		/// </summary>
		/// <param name="seed">The random seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(7)]
		[InlineData(42)]
		[InlineData(99)]
		public void WallsHaveStairsByEachGate(int seed)
		{
			Assert.True(CityParts.MeasureWall(Marked("Wall_Segment").Parts, out CityWalls.Piece wall));
			Assert.True(CityParts.MeasureGate(Marked("Gate").Parts, (VillageBlueprints.Part part) => part.Prefab == "darkwood_gate", out CityWalls.Piece gate));
			Assert.True(CityParts.MeasureTower(Marked("Tower").Parts, out CityWalls.Piece tower));
			Assert.True(CityParts.MeasureStairs(Marked("Wall_Stairs").Parts, out CityWalls.Piece stairs));
			CityLayout.Plan layout = CityLayout.Lay(new Vector2(14f, 14f), Buildings(), Seeded(seed));
			System.Random random = new System.Random(seed);
			bool[] high = new bool[4];
			for (int side = 0; side < 4; side++)
			{
				high[side] = (random.Next(2) == 1);
			}
			CityWalls.Plan walls = CityWalls.Lay(layout, wall, gate, tower, stairs, high);
			Assert.False(walls.Overlapped);
			Assert.True(walls.RingInner.Contains(layout.Inside));
			for (int side = 0; side < 4; side++)
			{
				List<CityWalls.Placed> flight = walls.Pieces.FindAll((CityWalls.Placed placed) => placed.Kind == CityWalls.Kind.Stairs && placed.Side == side);
				Assert.Equal(layout.Gates.Contains(side) ? 2 : 1, flight.Count);
				foreach (CityWalls.Placed placed in flight)
				{
					CityWalls.Piece built = (placed.Mirrored ? stairs.Mirrored() : stairs);
					Vector2 middle = placed.Position + CityLayout.Turn(built.Anchor, placed.Yaw);
					Vector2 axis = CityWalls.AxisOf(side);
					float along = Vector2.Dot(middle, axis);
					Assert.Equal(CityLayout.Reach(walls.Line, side), Vector2.Dot(middle, CityLayout.Sides[side]), 2);
					Assert.Equal(12f, Mathf.Abs(along), 2);
					Assert.True(Vector2.Dot(CityLayout.Turn(built.Inside, placed.Yaw), CityLayout.Sides[side]) < -0.99f);
					float climb = Vector2.Dot(CityLayout.Turn(built.Along, placed.Yaw), axis) * built.Rise;
					Assert.True(climb * along > 0f);
					if (!layout.Gates.Contains(side))
					{
						Assert.Equal(high[side], along > 0f);
					}
				}
			}
		}

		/// <summary>
		/// Checks that a stretch of wall fills with whole pieces when it can, and with overlapping ones when it can't
		/// </summary>
		[Fact]
		public void FillsStretches()
		{
			List<float> whole = CityWalls.Fill(0f, 12f, 4f, out bool overlapped);
			Assert.False(overlapped);
			Assert.Equal(new List<float> { 2f, 6f, 10f }, whole);
			List<float> spread = CityWalls.Fill(0f, 10f, 4f, out overlapped);
			Assert.True(overlapped);
			Assert.Equal(3, spread.Count);
			Assert.Empty(CityWalls.Fill(5f, 5f, 4f, out overlapped));
		}
	}
}
