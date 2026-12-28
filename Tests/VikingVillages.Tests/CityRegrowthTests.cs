using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a city's bushes grow back, how that's written down, and telling whether a tree or bush still stands
	/// </summary>
	public class CityRegrowthTests
	{
		private const float Day = 1800f;

		/// <summary>
		/// Checks that a bush takes from 1 to 2 of the game's days to grow back
		/// </summary>
		/// <param name="roll">The random number</param>
		/// <param name="days">How many days it takes</param>
		[Theory]
		[InlineData(0f, 1f)]
		[InlineData(0.5f, 1.5f)]
		[InlineData(1f, 2f)]
		public void BushesTakeADayOrTwo(float roll, float days)
		{
			Assert.Equal(NetTime.Ticks(days * Day), CityRegrowth.BushWait(roll, Day));
		}

		/// <summary>
		/// Checks that a bush found gone waits its time, keeps the time it was first given, and grows back once it's up
		/// </summary>
		[Fact]
		public void GrowsBackOnceItsTimeIsUp()
		{
			Dictionary<int, long> gone = new Dictionary<int, long>();
			Assert.False(CityRegrowth.Due(gone, 7, false, 1000, 500));
			Assert.Equal(1500, gone[7]);
			Assert.False(CityRegrowth.Due(gone, 7, false, 1499, 900));
			Assert.Equal(1500, gone[7]);
			Assert.True(CityRegrowth.Due(gone, 7, false, 1500, 900));
		}

		/// <summary>
		/// Checks that a bush that stands again is forgotten, so the next time it's cut down it waits its full time
		/// </summary>
		[Fact]
		public void ForgetsABushThatStands()
		{
			Dictionary<int, long> gone = new Dictionary<int, long> { { 7, 1500 } };
			Assert.False(CityRegrowth.Due(gone, 7, true, 2000, 500));
			Assert.Empty(gone);
		}

		/// <summary>
		/// Checks that the bushes that are gone read back as they were written
		/// </summary>
		[Fact]
		public void ReadsWhatItWrote()
		{
			Dictionary<int, long> gone = new Dictionary<int, long> { { 120, 638000000000000000 }, { 4, 12 } };
			Assert.Equal(gone, CityRegrowth.Read(CityRegrowth.Write(gone)));
			Assert.Equal("", CityRegrowth.Write(new Dictionary<int, long>()));
		}

		/// <summary>
		/// Checks that text it can't read is left out
		/// </summary>
		/// <param name="text">The text</param>
		/// <param name="count">How many bushes it reads</param>
		[Theory]
		[InlineData(null, 0)]
		[InlineData("", 0)]
		[InlineData("junk", 0)]
		[InlineData("3:x;5:20;:;6", 1)]
		public void LeavesOutWhatItCannotRead(string text, int count)
		{
			Assert.Equal(count, CityRegrowth.Read(text).Count);
		}

		/// <summary>
		/// Checks that only one of the prefabs asked for, near enough to the spot whatever its height, counts as standing
		/// there
		/// </summary>
		/// <param name="prefab">The prefab that stands</param>
		/// <param name="x">How far east of the spot it stands</param>
		/// <param name="y">How far above it</param>
		/// <param name="stands">Whether it counts</param>
		[Theory]
		[InlineData(1, 0f, 0f, true)]
		[InlineData(2, 0.4f, 3f, true)]
		[InlineData(1, 0.6f, 0f, false)]
		[InlineData(3, 0f, 0f, false)]
		public void TellsWhetherItStands(int prefab, float x, float y, bool stands)
		{
			Vector3 spot = new Vector3(10f, 30f, -5f);
			Dictionary<int, List<Vector3>> standing = new Dictionary<int, List<Vector3>> { { prefab, new List<Vector3> { spot + new Vector3(x, y, 0f) } } };
			Assert.Equal(stands, CityRegrowth.StandsAmong(standing, new List<int> { 1, 2 }, spot));
		}
	}
}
