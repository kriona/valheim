using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests renting a tavern's beds - when a night's rent runs out, and what a player's character keeps to give their
	/// spawn point back (see CityInn)
	/// </summary>
	public class CityInnTests
	{
		/// <summary>
		/// The length of a game day the tests use, in seconds
		/// </summary>
		private const long Day = 1800L;

		/// <summary>
		/// Checks that a rent runs to the start of the next morning - from the evening or noon to the morning after, and
		/// from before dawn to that dawn, the way the game's sleep skips to it
		/// </summary>
		/// <param name="dayFraction">How far through day 10 the rent is paid</param>
		/// <param name="morningDay">The day whose morning it runs to</param>
		[Theory]
		[InlineData(0.9, 11)]
		[InlineData(0.5, 11)]
		[InlineData(0.15, 11)]
		[InlineData(0.1, 10)]
		[InlineData(0.0, 10)]
		public void RentsUntilTheNextMorning(double dayFraction, long morningDay)
		{
			double now = 10 * Day + dayFraction * Day;
			long morning = (long)System.Math.Ceiling(morningDay * Day + Day * CityInn.MorningShare);
			Assert.Equal(morning, CityInn.RentUntil(now, Day));
		}

		/// <summary>
		/// Checks that a bed is rented only to someone, and only until the rent runs out
		/// </summary>
		[Fact]
		public void RentedOnlyUntilItRunsOut()
		{
			Assert.True(CityInn.RentedAt(42L, 1000L, 999.5));
			Assert.False(CityInn.RentedAt(42L, 1000L, 1000.0));
			Assert.False(CityInn.RentedAt(0L, 1000L, 10.0));
		}

		/// <summary>
		/// Checks that what a player's character keeps of a rent reads back whole, with or without a spawn point to give
		/// back, and that text that isn't one doesn't read
		/// </summary>
		[Fact]
		public void RentReadsBackWhole()
		{
			Vector3 bed = new Vector3(1234.5678f, 31.25f, -987.125f);
			Vector3 spawn = new Vector3(-5.5f, 0.1f, 7f);
			Assert.True(CityInn.ReadRent(CityInn.WriteRent(bed, 123456L, true, spawn), out Vector3 readBed, out long until, out bool had, out Vector3 readSpawn));
			Assert.Equal(bed, readBed);
			Assert.Equal(123456L, until);
			Assert.True(had);
			Assert.Equal(spawn, readSpawn);
			Assert.True(CityInn.ReadRent(CityInn.WriteRent(bed, 5L, false, Vector3.zero), out Vector3 _, out long _, out bool none, out Vector3 _));
			Assert.False(none);
			Assert.False(CityInn.ReadRent("", out Vector3 _, out long _, out bool _, out Vector3 _));
			Assert.False(CityInn.ReadRent("1,2|3|1|4,5,6", out Vector3 _, out long _, out bool _, out Vector3 _));
			Assert.False(CityInn.ReadRent(null, out Vector3 _, out long _, out bool _, out Vector3 _));
		}
	}
}
