using System.Collections.Generic;
using System.Linq;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of a Sailing ship's Vikings hold torches at night, and reading them back from the ship
	/// </summary>
	public class SailingShipTests
	{
		/// <summary>
		/// Checks that up to 4 Vikings hold torches, never more than half the crew
		/// </summary>
		/// <param name="crew">How many Vikings sail on the ship</param>
		/// <param name="expected">How many hold torches</param>
		[Theory]
		[InlineData(1, 0)]
		[InlineData(5, 2)]
		[InlineData(6, 3)]
		[InlineData(8, 4)]
		[InlineData(10, 4)]
		public void HoldsUpToFourNeverMoreThanHalf(int crew, int expected)
		{
			Assert.Equal(expected, SailingLaunch.TorchSeats(crew, 0.3f).Count);
		}

		/// <summary>
		/// Checks that the one at the helm never holds a torch, and that every seat picked is a different one on board
		/// </summary>
		[Fact]
		public void NeverTheHelm()
		{
			for (int i = 0; i <= 100; i++)
			{
				List<int> seats = SailingLaunch.TorchSeats(10, i / 100f);
				Assert.DoesNotContain(0, seats);
				Assert.All(seats, (int seat) => Assert.InRange(seat, 1, 9));
				Assert.Equal(seats.Count, seats.Distinct().Count());
			}
		}

		/// <summary>
		/// Checks that the same roll always picks the same seats, and that different rolls don't always pick the same
		/// </summary>
		[Fact]
		public void PicksBySeededRoll()
		{
			Assert.Equal(SailingLaunch.TorchSeats(9, 0.42f), SailingLaunch.TorchSeats(9, 0.42f));
			HashSet<string> picks = new HashSet<string>();
			for (int i = 0; i <= 20; i++)
			{
				picks.Add(string.Join(",", SailingLaunch.TorchSeats(9, i / 20f)));
			}
			Assert.True(picks.Count > 1);
		}

		/// <summary>
		/// Checks that the seats written to the ship read back as they were, skipping anything that isn't a seat
		/// </summary>
		[Fact]
		public void ReadsSeatsBack()
		{
			List<int> seats = SailingLaunch.TorchSeats(10, 0.7f);
			Assert.Equal(seats.ToHashSet(), SailingShip.TorchSeats(string.Join(",", seats)));
			Assert.Empty(SailingShip.TorchSeats(""));
			Assert.Equal(new HashSet<int> { 2, 5 }, SailingShip.TorchSeats("2,x,5"));
		}
	}
}
