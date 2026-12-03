using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how much fuel a village's fires and lights burn in a game day, and how it's written in its debug summary
	/// </summary>
	public class VillageFuelUseTests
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
			Assert.Equal(600f, VillageFuelUse.PerDay(3f, Day));
			Assert.Equal(1.8f, VillageFuelUse.PerDay(1000f, Day), 3);
			Assert.Equal(400f, VillageFuelUse.PerDay(3f, 1200L));
			Assert.Equal(0f, VillageFuelUse.PerDay(0f, Day));
			Assert.Equal(0f, VillageFuelUse.PerDay(-5f, Day));
		}

		/// <summary>
		/// Checks that amounts below 10 are written to a tenth and the rest whole
		/// </summary>
		[Fact]
		public void AmountRoundsToATenthBelowTen()
		{
			Assert.Equal("3.6", VillageFuelUse.Amount(3.6f));
			Assert.Equal("2", VillageFuelUse.Amount(2f));
			Assert.Equal("10", VillageFuelUse.Amount(10f));
			Assert.Equal("1200", VillageFuelUse.Amount(1199.6f));
		}

		/// <summary>
		/// Checks that nothing is written for a village with nothing that burns fuel
		/// </summary>
		[Fact]
		public void NothingWithNoBurners()
		{
			Assert.Equal("", VillageFuelUse.Format(new List<VillageFuelUse.Burner>(), 0, Day));
		}

		/// <summary>
		/// Checks that each fuel's total adds up its burners, the largest first, with its prefabs counted most first
		/// and then by name
		/// </summary>
		[Fact]
		public void GroupsByFuelThenPrefab()
		{
			List<VillageFuelUse.Burner> burners = new List<VillageFuelUse.Burner>
			{
				new VillageFuelUse.Burner("Resin", "piece_groundtorch", 1000f),
				new VillageFuelUse.Burner("Wood", "piece_groundtorch_wood", 1800f),
				new VillageFuelUse.Burner("Wood", "bonfire", 180f),
				new VillageFuelUse.Burner("Wood", "piece_groundtorch_wood", 1800f),
				new VillageFuelUse.Burner("Resin", "piece_groundtorch", 1000f)
			};
			Assert.Equal("Fuel per game day: Wood 12 (piece_groundtorch_wood 2, bonfire 1), Resin 3.6 (piece_groundtorch 2)\n", VillageFuelUse.Format(burners, 0, Day));
		}

		/// <summary>
		/// Checks that lights switched off are counted, and that with only those it says none burn
		/// </summary>
		[Fact]
		public void CountsSwitchedOff()
		{
			Assert.Equal("Fuel per game day: none, 2 switched off\n", VillageFuelUse.Format(new List<VillageFuelUse.Burner>(), 2, Day));
			List<VillageFuelUse.Burner> burners = new List<VillageFuelUse.Burner> { new VillageFuelUse.Burner("Wood", "bonfire", 180f) };
			Assert.Equal("Fuel per game day: Wood 10 (bonfire 1), 1 switched off\n", VillageFuelUse.Format(burners, 1, Day));
		}
	}
}
