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
		/// Checks that only the ready quarter is worked, but for barley beside it harvested while the city is low on food
		/// </summary>
		[Fact]
		public void WorksReadyQuarter()
		{
			Assert.True(CityFields.WorkedToday(2, 2, false, "Onion", false));
			Assert.False(CityFields.WorkedToday(1, 2, true, "Onion", true));
			Assert.True(CityFields.WorkedToday(1, 2, true, "Barley", true));
			Assert.True(CityFields.WorkedToday(3, 0, true, "Barley", true));
			Assert.False(CityFields.WorkedToday(2, 0, true, "Barley", true));
			Assert.False(CityFields.WorkedToday(1, 2, false, "Barley", true));
			Assert.False(CityFields.WorkedToday(1, 2, true, "Barley", false));
		}
	}
}
