using System.Collections.Generic;
using System.Linq;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of a Sailing ship's Vikings hold torches at night, reading them back from the ship, and how it turns
	/// around what's in its way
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

		/// <summary>
		/// Checks that a ship with its way clear sails straight on, without looking around
		/// </summary>
		[Fact]
		public void ClearWaySailsStraight()
		{
			int looks = 0;
			float turn = SailingRules.PickTurn(30f, (float angle) => { looks++; return(0f); }, 30f, 1, out float clear);
			Assert.Equal(0f, turn);
			Assert.Equal(30f, clear);
			Assert.Equal(0, looks);
		}

		/// <summary>
		/// Checks that a ship turns as little as gets it clear, trying the side it last turned to first
		/// </summary>
		[Fact]
		public void TurnsAsLittleAsClearsTheWay()
		{
			Assert.Equal(20f, SailingRules.PickTurn(5f, (float angle) => 30f, 30f, 1, out _));
			Assert.Equal(-20f, SailingRules.PickTurn(5f, (float angle) => 30f, 30f, -1, out _));
			// Only the left is clear past 40 degrees
			float turn = SailingRules.PickTurn(5f, (float angle) => ((angle <= -40f) ? 30f : 5f), 30f, 1, out float clear);
			Assert.Equal(-40f, turn);
			Assert.Equal(30f, clear);
		}

		/// <summary>
		/// Checks that a ship with no way clear takes the one it can sail farthest along
		/// </summary>
		[Fact]
		public void BoxedInTakesTheFarthestWay()
		{
			float turn = SailingRules.PickTurn(2f, (float angle) => ((angle == 80f) ? 12f : 4f), 30f, -1, out float clear);
			Assert.Equal(80f, turn);
			Assert.Equal(12f, clear);
			Assert.Equal(0f, SailingRules.PickTurn(6f, (float angle) => 3f, 30f, 1, out clear));
			Assert.Equal(6f, clear);
		}
	}
}
