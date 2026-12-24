using System.Collections.Generic;
using TorchChores.Fuel;
using Xunit;

namespace TorchChores.Tests
{
	/// <summary>
	/// Tests how much fuel a fuel chest's fires burn in a game day, which chest a fire takes its fuel from, and how
	/// it's written in the chest's hover text
	/// </summary>
	public class FuelUseTests
	{
		/// <summary>
		/// The game's day, in seconds
		/// </summary>
		private const long Day = 1800L;

		/// <summary>
		/// Checks that a fire burns a day's seconds over how long a unit lasts, and nothing when it never burns down
		/// </summary>
		[Fact]
		public void PerDayIsADayOverSecondsPerFuel()
		{
			Assert.Equal(600f, FuelUse.PerDay(3f, Day));
			Assert.Equal(1.8f, FuelUse.PerDay(1000f, Day), 3);
			Assert.Equal(400f, FuelUse.PerDay(3f, 1200L));
			Assert.Equal(0f, FuelUse.PerDay(0f, Day));
		}

		/// <summary>
		/// Checks that amounts below 10 are written to a tenth and the rest whole
		/// </summary>
		[Fact]
		public void AmountRoundsToATenthBelowTen()
		{
			Assert.Equal("3.6", FuelUse.Amount(3.6f));
			Assert.Equal("2", FuelUse.Amount(2f));
			Assert.Equal("10", FuelUse.Amount(10f));
			Assert.Equal("1200", FuelUse.Amount(1199.6f));
		}

		/// <summary>
		/// Checks that the line lists the most burned first, then by name, and is left out when nothing burns
		/// </summary>
		[Fact]
		public void FormatListsMostFirst()
		{
			Assert.Equal("", FuelUse.Format(new Dictionary<string, float>()));
			Dictionary<string, float> daily = new Dictionary<string, float> { { "Resin", 3.6f }, { "Wood", 10f }, { "Guck", 3.6f } };
			Assert.Equal("\nDaily: Wood x10, Guck x3.6, Resin x3.6", FuelUse.Format(daily));
		}

		/// <summary>
		/// Checks that a fire takes its fuel from the nearest chest in range holding it, passing over a nearer one
		/// without it
		/// </summary>
		[Fact]
		public void SupplierIsTheNearestHoldingTheFuel()
		{
			List<float> distances = new List<float> { 4f, 25f, 9f };
			List<bool> holding = new List<bool> { false, true, true };
			Assert.Equal(2, FuelUse.Supplier(distances, holding, float.PositiveInfinity));
		}

		/// <summary>
		/// Checks that with no chest in range holding the fuel, the fire counts for the nearest in range
		/// </summary>
		[Fact]
		public void SupplierFallsBackToTheNearest()
		{
			List<float> distances = new List<float> { 25f, 4f, 100f };
			List<bool> holding = new List<bool> { false, false, true };
			Assert.Equal(1, FuelUse.Supplier(distances, holding, 36f));
		}

		/// <summary>
		/// Checks that a fire with no fuel chest in range has none
		/// </summary>
		[Fact]
		public void NoSupplierOutOfRange()
		{
			Assert.Equal(-1, FuelUse.Supplier(new List<float> { 100f }, new List<bool> { true }, 36f));
			Assert.Equal(-1, FuelUse.Supplier(new List<float>(), new List<bool>(), float.PositiveInfinity));
		}
	}
}
