using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the 4-day rotation of a city's fields (see CityFields)
	/// </summary>
	public class CityFieldsTests
	{
		/// <summary>
		/// Checks that a field's rows split into 4 quarters as evenly as they go
		/// </summary>
		[Fact]
		public void SplitsRowsIntoQuarters()
		{
			Assert.Equal(0, CityFields.QuarterOfRow(0, 20));
			Assert.Equal(0, CityFields.QuarterOfRow(4, 20));
			Assert.Equal(1, CityFields.QuarterOfRow(5, 20));
			Assert.Equal(3, CityFields.QuarterOfRow(19, 20));
			Assert.Equal(3, CityFields.QuarterOfRow(18, 19));
			Assert.Equal(0, CityFields.QuarterOfRow(0, 1));
		}

		/// <summary>
		/// Checks that the last quarter is ready the day the crops are planted and each before it on the days after,
		/// and that each quarter's crops start as old as its turn needs, the last grown already
		/// </summary>
		[Fact]
		public void RotatesQuarters()
		{
			Assert.Equal(3, CityFields.ReadyQuarter(10, 10));
			Assert.Equal(2, CityFields.ReadyQuarter(11, 10));
			Assert.Equal(1, CityFields.ReadyQuarter(12, 10));
			Assert.Equal(0, CityFields.ReadyQuarter(13, 10));
			Assert.Equal(3, CityFields.ReadyQuarter(14, 10));
			Assert.Equal(0f, CityFields.StartAge(0));
			Assert.Equal(CityFields.RotationStep * 2f, CityFields.StartAge(2));
			Assert.False(CityFields.GrownAtStart(0));
			Assert.False(CityFields.GrownAtStart(2));
			Assert.True(CityFields.GrownAtStart(3));
		}

		/// <summary>
		/// Checks that a quarter's crops are planted as long ago as its age on an old world, and never before the start of
		/// the game's clock on a young one, where the game would throw turning the time into a DateTime
		/// </summary>
		[Fact]
		public void PlantsNoEarlierThanTheClock()
		{
			// Day 1 07:19, as a new world's city is built
			long young = NetTime.Ticks(2349f);
			Assert.Equal(young, CityFields.PlantedAt(young, 0));
			Assert.Equal(young - NetTime.Ticks(CityFields.RotationStep), CityFields.PlantedAt(young, 1));
			Assert.Equal(1L, CityFields.PlantedAt(young, 2));
			// Day 20
			long old = NetTime.Ticks(20f * 1800f);
			Assert.Equal(old - NetTime.Ticks(CityFields.RotationStep * 2f), CityFields.PlantedAt(old, 2));
		}

		/// <summary>
		/// Checks which quarter of a turned field a point is in, by its row, and that a point outside is in none
		/// </summary>
		[Fact]
		public void FindsQuarterOfPoint()
		{
			CityFarms.FieldRecord field = new CityFarms.FieldRecord { Center = new Vector3(100f, 0f, 50f), Yaw = 90f, Columns = 4, Rows = 8, Spacing = 1f };
			// Row 0 sits 3.5m back from the middle along the field's own z, which a quarter turn points along -x
			Vector2 back = CityLayout.Turn(new Vector2(0f, -3.5f), 90f);
			Assert.Equal(0, CityFields.QuarterOf(field, new Vector3(100f + back.x, 0f, 50f + back.y)));
			Vector2 front = CityLayout.Turn(new Vector2(0f, 3.5f), 90f);
			Assert.Equal(3, CityFields.QuarterOf(field, new Vector3(100f + front.x, 0f, 50f + front.y)));
			Assert.Equal(-1, CityFields.QuarterOf(field, new Vector3(130f, 0f, 50f)));
		}

		/// <summary>
		/// Checks that a viking keeping to today's quarter works only the ready quarter, but for barley beside it harvested
		/// while the city is low on food
		/// </summary>
		[Fact]
		public void WorksReadyQuarter()
		{
			Assert.True(CityFields.WorkedToday(2, 2, false, "Onion", false, false));
			Assert.False(CityFields.WorkedToday(1, 2, true, "Onion", true, false));
			Assert.True(CityFields.WorkedToday(1, 2, true, "Barley", true, false));
			Assert.True(CityFields.WorkedToday(3, 0, true, "Barley", true, false));
			Assert.False(CityFields.WorkedToday(2, 0, true, "Barley", true, false));
			Assert.False(CityFields.WorkedToday(1, 2, false, "Barley", true, false));
			Assert.False(CityFields.WorkedToday(1, 2, true, "Barley", false, false));
		}

		/// <summary>
		/// Checks that a spot with nothing growing is planted in any quarter, while a harvest still keeps to today's
		/// </summary>
		[Fact]
		public void PlantsAnyQuarterButHarvestsToday()
		{
			Assert.True(CityFields.WorkedToday(1, 2, false, "Onion", false, true));
			Assert.True(CityFields.WorkedToday(2, 2, false, "Onion", false, true));
			Assert.False(CityFields.WorkedToday(0, 2, true, "Onion", false, true));
			Assert.False(CityFields.WorkedToday(2, 0, true, "Barley", true, true));
			Assert.True(CityFields.WorkedToday(1, 2, true, "Barley", true, true));
		}

		/// <summary>
		/// Checks that a quarter's spots are its rows' share of the field, each lying in that quarter, turned with the
		/// field
		/// </summary>
		[Fact]
		public void LaysOutQuarterSpots()
		{
			CityFarms.FieldRecord field = new CityFarms.FieldRecord { Center = new Vector3(100f, 20f, 50f), Yaw = 90f, Columns = 4, Rows = 10, Spacing = 1.5f };
			Assert.Equal(12, CityFields.SpotsIn(field, 0).Count);
			Assert.Equal(8, CityFields.SpotsIn(field, 1).Count);
			for (int quarter = 0; quarter < CityFields.Quarters; quarter++)
			{
				foreach (Vector3 spot in CityFields.SpotsIn(field, quarter))
				{
					Assert.Equal(quarter, CityFields.QuarterOf(field, spot));
					Assert.Equal(20f, spot.y);
				}
			}
		}

		/// <summary>
		/// Checks that the spots the vikings plant in a quarter are where the city plants it, with the field's crop, the
		/// quarters together covering the whole field, and one in four growing seeds only for a crop grown from seeds
		/// </summary>
		[Fact]
		public void PlantsQuarterSpots()
		{
			CityFarms.FieldRecord field = new CityFarms.FieldRecord { Center = new Vector3(100f, 20f, 50f), Yaw = 90f, Crop = "Onion", Columns = 4, Rows = 10, Spacing = 1.5f };
			int total = 0;
			for (int quarter = 0; quarter < CityFields.Quarters; quarter++)
			{
				List<FarmPlots.Spot> spots = CityFields.PlantSpots(field, quarter, true);
				List<Vector3> laid = CityFields.SpotsIn(field, quarter);
				Assert.Equal(laid.Count, spots.Count);
				for (int i = 0; i < spots.Count; i++)
				{
					Assert.Equal(laid[i], spots[i].Position);
					Assert.Equal("Onion", spots[i].Crop);
				}
				Assert.DoesNotContain(CityFields.PlantSpots(field, quarter, false), (FarmPlots.Spot spot) => spot.Seed);
				total += spots.Count;
			}
			Assert.Equal(field.Columns * field.Rows, total);
			// The first quarter holds rows 0-2, and a spot grows seeds where (column + row * 2) % 4 is 0
			List<FarmPlots.Spot> first = CityFields.PlantSpots(field, 0, true);
			bool[] seeds = { true, false, false, false, false, false, true, false, true, false, false, false };
			for (int i = 0; i < seeds.Length; i++)
			{
				Assert.Equal(seeds[i], first[i].Seed);
			}
		}

		/// <summary>
		/// Makes two fields of different crops, for the tests of a city's spots by quarter
		/// </summary>
		/// <returns>The fields</returns>
		private static List<CityFarms.FieldRecord> TwoFields()
		{
			return(new List<CityFarms.FieldRecord>
			{
				new CityFarms.FieldRecord { Center = new Vector3(100f, 20f, 50f), Yaw = 90f, Crop = "Onion", Columns = 4, Rows = 10, Spacing = 1.5f },
				new CityFarms.FieldRecord { Center = new Vector3(-40f, 22f, 10f), Yaw = 30f, Crop = "Barley", Columns = 5, Rows = 8, Spacing = 1f }
			});
		}

		/// <summary>
		/// Checks that a city's spots by quarter are each field's spots in that quarter, a field at a time, with seeds
		/// only for a crop grown from seeds
		/// </summary>
		[Fact]
		public void ListsSpotsByQuarter()
		{
			List<CityFarms.FieldRecord> fields = TwoFields();
			List<FarmPlots.Spot>[] byQuarter = CityFields.SpotsByQuarter(fields, (string crop) => crop == "Onion");
			Assert.Equal(CityFields.Quarters, byQuarter.Length);
			for (int quarter = 0; quarter < CityFields.Quarters; quarter++)
			{
				List<FarmPlots.Spot> expected = CityFields.PlantSpots(fields[0], quarter, true);
				expected.AddRange(CityFields.PlantSpots(fields[1], quarter, false));
				Assert.Equal(expected, byQuarter[quarter]);
			}
		}

		/// <summary>
		/// Checks that a look through a city's spots takes today's quarter first, then each other quarter once
		/// </summary>
		[Fact]
		public void ScansTodaysQuarterFirst()
		{
			for (int ready = 0; ready < CityFields.Quarters; ready++)
			{
				List<int> order = new List<int>();
				for (int step = 0; step < CityFields.Quarters; step++)
				{
					order.Add(CityFields.ScanQuarter(step, ready));
				}
				Assert.Equal(ready, order[0]);
				order.Sort();
				Assert.Equal(new List<int> { 0, 1, 2, 3 }, order);
			}
		}

		/// <summary>
		/// Checks that a look through a city's spots goes through each spot once over its steps, today's quarter first
		/// and noted as today's, never more spots in a step than it's given, and the other quarters only when it takes
		/// them in
		/// </summary>
		/// <param name="others">Whether the look takes in the quarters outside today's</param>
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void StepsThroughSpots(bool others)
		{
			List<FarmPlots.Spot>[] byQuarter = CityFields.SpotsByQuarter(TwoFields(), (string crop) => false);
			int ready = 2;
			CityFields.ScanCursor cursor = new CityFields.ScanCursor();
			List<FarmPlots.Spot> seen = new List<FarmPlots.Spot>();
			int todayCount = 0;
			bool done = false;
			int steps = 0;
			while (!done)
			{
				int before = seen.Count;
				done = CityFields.StepScan(byQuarter, ready, others, cursor, 7, (FarmPlots.Spot spot, bool today) =>
				{
					if (today)
					{
						Assert.Equal(todayCount, seen.Count);
						todayCount++;
					}
					seen.Add(spot);
				});
				Assert.True(seen.Count - before <= 7);
				steps++;
				Assert.True(steps < 1000);
			}
			Assert.Equal(byQuarter[ready], seen.GetRange(0, todayCount));
			List<FarmPlots.Spot> expected = new List<FarmPlots.Spot>(byQuarter[ready]);
			if (others)
			{
				for (int step = 1; step < CityFields.Quarters; step++)
				{
					expected.AddRange(byQuarter[CityFields.ScanQuarter(step, ready)]);
				}
			}
			Assert.Equal(expected, seen);
		}

		/// <summary>
		/// Checks that a look given room for every spot goes through them all in one step
		/// </summary>
		[Fact]
		public void StepsThroughAllAtOnce()
		{
			List<FarmPlots.Spot>[] byQuarter = CityFields.SpotsByQuarter(TwoFields(), (string crop) => false);
			int count = 0;
			Assert.True(CityFields.StepScan(byQuarter, 0, true, new CityFields.ScanCursor(), int.MaxValue, (FarmPlots.Spot spot, bool today) => count++));
			Assert.Equal(4 * 10 + 5 * 8, count);
		}

		/// <summary>
		/// Checks that a spot counts as empty with no crop within reach of it, seen from above
		/// </summary>
		[Fact]
		public void CountsEmptySpots()
		{
			List<Vector3> spots = new List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(2f, 0f, 0f), new Vector3(4f, 0f, 0f) };
			List<Vector3> crops = new List<Vector3> { new Vector3(0.2f, 5f, 0f), new Vector3(4f, 0f, 0.8f) };
			Assert.Equal(2, CityFields.EmptySpots(spots, crops, 0.5f));
			Assert.Equal(1, CityFields.EmptySpots(spots, crops, 1f));
			Assert.Equal(3, CityFields.EmptySpots(spots, new List<Vector3>(), 1f));
		}

		/// <summary>
		/// Checks that a city left with the day's quarter unfinished comes back to that quarter however many days it was
		/// gone, and one left with it finished goes on with the world's days
		/// </summary>
		[Fact]
		public void ComesBackToUnfinishedQuarter()
		{
			for (int gone = 1; gone <= 9; gone++)
			{
				int caught = CityFields.CaughtUpPlantedDay(10, 13, 13 + gone, true);
				Assert.Equal(CityFields.ReadyQuarter(13, 10), CityFields.ReadyQuarter(13 + gone, caught));
				Assert.InRange(caught - 10, 0, CityFields.Quarters - 1);
			}
			Assert.Equal(10, CityFields.CaughtUpPlantedDay(10, 13, 15, false));
			Assert.Equal(10, CityFields.CaughtUpPlantedDay(10, 13, 17, true));
		}

		/// <summary>
		/// Checks that a spot anywhere inside a field's fence - its middle or just inside a corner - gets a reach past
		/// its diagonal, so its fence stands in the way of every ray across it
		/// </summary>
		[Fact]
		public void FenceReachSpansTheField()
		{
			CityFarms.FieldRecord field = new CityFarms.FieldRecord { Center = new Vector3(100f, 30f, 50f), Yaw = 0f, Crop = "Onion", Columns = 4, Rows = 8, Spacing = 1f };
			Vector2 half = CityFields.FenceHalf(field);
			Assert.Equal(new Vector2(3f, 6f), half);
			float middle = CityFields.FenceReach(field, field.Center);
			float corner = CityFields.FenceReach(field, field.Center + new Vector3(half.x - 0.1f, 0f, -half.y + 0.1f));
			Assert.True(middle > 2f * half.magnitude);
			Assert.Equal(middle, corner);
		}

		/// <summary>
		/// Checks that the far corners of a city's full-size field lie farther from a gate in the middle of either side
		/// than a door's room reaches, while the field's fence reach still takes them in, so a spot there is in the
		/// gate's pen (see VikingDoors.FindPenRoomsPastReach)
		/// </summary>
		[Fact]
		public void FenceReachTakesInTheFarCornersFromTheGate()
		{
			CityFarms.FieldRecord field = new CityFarms.FieldRecord { Center = new Vector3(100f, 30f, 50f), Yaw = 0f, Crop = "Onion", Columns = 23, Rows = 23, Spacing = 1f };
			Vector2 half = CityFields.FenceHalf(field);
			Vector3 corner = field.Center + new Vector3(-half.x + 0.1f, 0f, half.y - 0.1f);
			float reach = CityFields.FenceReach(field, corner);
			Vector3[] gates = { field.Center + new Vector3(half.x, 0f, 0f), field.Center + new Vector3(0f, 0f, -half.y) };
			foreach (Vector3 gate in gates)
			{
				float distance = new Vector2(corner.x - gate.x, corner.z - gate.z).magnitude;
				Assert.True(distance > VikingDoors.RoomReach);
				Assert.True(distance <= reach);
			}
		}

		/// <summary>
		/// Checks that a spot outside a field's fence, or well above or below its ground, isn't in the field
		/// </summary>
		/// <param name="x">How far across the field the spot is from its middle, in meters</param>
		/// <param name="y">How far above its middle</param>
		/// <param name="z">How far along it</param>
		[Theory]
		[InlineData(3.2f, 0f, 0f)]
		[InlineData(0f, 0f, -6.2f)]
		[InlineData(0f, 2.5f, 0f)]
		[InlineData(0f, -2.5f, 0f)]
		public void FenceReachLeavesOutSpotsOutOfTheField(float x, float y, float z)
		{
			CityFarms.FieldRecord field = new CityFarms.FieldRecord { Center = new Vector3(100f, 30f, 50f), Yaw = 0f, Crop = "Onion", Columns = 4, Rows = 8, Spacing = 1f };
			Assert.Equal(0f, CityFields.FenceReach(field, field.Center + new Vector3(x, y, z)));
		}

		/// <summary>
		/// Checks that a field turned a quarter reaches along the world's x as far as it's long, and only as far across
		/// the world's z as it's wide
		/// </summary>
		[Fact]
		public void FenceReachFollowsTheFieldsTurn()
		{
			CityFarms.FieldRecord field = new CityFarms.FieldRecord { Center = new Vector3(100f, 30f, 50f), Yaw = 90f, Crop = "Onion", Columns = 4, Rows = 8, Spacing = 1f };
			Assert.True(CityFields.FenceReach(field, field.Center + new Vector3(5.9f, 0f, 0f)) > 0f);
			Assert.Equal(0f, CityFields.FenceReach(field, field.Center + new Vector3(0f, 0f, 5.9f)));
		}

		/// <summary>
		/// Checks that a crop standing near a spot of a field finds that spot, seed spots included, as PlantSpots lists
		/// them, and that a point outside the field finds none
		/// </summary>
		[Fact]
		public void FindsTheSpotACropStandsOn()
		{
			CityFarms.FieldRecord field = new CityFarms.FieldRecord { Center = new Vector3(100f, 20f, 50f), Yaw = 90f, Crop = "Onion", Columns = 4, Rows = 10, Spacing = 1.5f };
			for (int quarter = 0; quarter < CityFields.Quarters; quarter++)
			{
				foreach (FarmPlots.Spot spot in CityFields.PlantSpots(field, quarter, true))
				{
					Assert.True(CityFields.SpotAt(field, spot.Position + new Vector3(0.3f, 5f, -0.2f), true, out FarmPlots.Spot found));
					Assert.Equal(0f, Vector3.Distance(spot.Position, found.Position), 3);
					Assert.Equal(spot.Seed, found.Seed);
					Assert.Equal("Onion", found.Crop);
				}
			}
			Assert.False(CityFields.SpotAt(field, field.Center + new Vector3(20f, 0f, 0f), true, out FarmPlots.Spot _));
		}

		/// <summary>
		/// Checks that a field turned any way takes in its ground out to its corners, and none past its sides
		/// </summary>
		/// <param name="yaw">Which way the field is turned, in degrees</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(37f)]
		[InlineData(45f)]
		[InlineData(90f)]
		[InlineData(180f)]
		[InlineData(270f)]
		public void TakesInAFieldOutToItsCorners(float yaw)
		{
			CityFarms.FieldRecord field = new CityFarms.FieldRecord { Center = new Vector3(100f, 20f, 50f), Yaw = yaw, Crop = "Onion", Columns = 6, Rows = 10, Spacing = 1.5f };
			// 4.5m to each side and 7.5m to each end
			foreach (float side in new[] { -1f, 1f })
			{
				foreach (float end in new[] { -1f, 1f })
				{
					Vector3 corner = PointIn(field, 4.4f * side, 7.4f * end);
					Assert.Equal((end < 0f) ? 0 : 3, CityFields.QuarterOf(field, corner));
					Assert.True(CityFields.SpotAt(field, corner, true, out FarmPlots.Spot _));
				}
				Assert.Equal(-1, CityFields.QuarterOf(field, PointIn(field, 4.6f * side, 0f)));
				Assert.Equal(-1, CityFields.QuarterOf(field, PointIn(field, 0f, 7.6f * side)));
				Assert.False(CityFields.SpotAt(field, PointIn(field, 0f, 7.6f * side), true, out FarmPlots.Spot _));
			}
		}

		/// <summary>
		/// Checks that a ripe crop is harvested in the ready quarter of the field it's in, barley beside it too while the
		/// city is low on food, anywhere in the fields before a day is noted for them, and never outside them
		/// </summary>
		[Fact]
		public void HarvestsOnlyInTheFieldsReadyQuarter()
		{
			CityFarms.FieldRecord onions = new CityFarms.FieldRecord { Center = new Vector3(100f, 20f, 50f), Yaw = 90f, Crop = "Onion", Columns = 4, Rows = 8, Spacing = 1f };
			CityFarms.FieldRecord barley = new CityFarms.FieldRecord { Center = new Vector3(120f, 20f, 50f), Yaw = 270f, Crop = "Barley", Columns = 4, Rows = 8, Spacing = 1f };
			List<CityFarms.FieldRecord> fields = new List<CityFarms.FieldRecord> { onions, barley };
			foreach (CityFarms.FieldRecord field in fields)
			{
				Vector3 ready = PointIn(field, 0f, 3.5f);
				Vector3 beside = PointIn(field, 0f, 1.5f);
				Assert.Equal(field.Crop, CityFields.CropAt(fields, ready, out int readyQuarter));
				Assert.Equal(3, readyQuarter);
				Assert.Equal(field.Crop, CityFields.CropAt(fields, beside, out int besideQuarter));
				Assert.Equal(2, besideQuarter);
				Assert.True(CityFields.HarvestedToday(field.Crop, readyQuarter, 3, false));
				Assert.False(CityFields.HarvestedToday(field.Crop, besideQuarter, 3, false));
				Assert.Equal(field.Crop == "Barley", CityFields.HarvestedToday(field.Crop, besideQuarter, 3, true));
				Assert.True(CityFields.HarvestedToday(field.Crop, besideQuarter, -1, false));
			}
			Assert.Null(CityFields.CropAt(fields, new Vector3(110f, 20f, 50f), out int outside));
			Assert.Equal(-1, outside);
		}

		/// <summary>
		/// Gets a point in the world from where it is in a field
		/// </summary>
		/// <param name="field">The field</param>
		/// <param name="across">How far across the field from its middle, in meters</param>
		/// <param name="along">How far along it from its middle, in meters</param>
		/// <returns>The point</returns>
		private static Vector3 PointIn(CityFarms.FieldRecord field, float across, float along)
		{
			Vector2 turned = CityLayout.Turn(new Vector2(across, along), field.Yaw);
			return(field.Center + new Vector3(turned.x, 0f, turned.y));
		}
	}
}
