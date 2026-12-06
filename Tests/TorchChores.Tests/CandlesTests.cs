using TorchChores.Fuel;
using Xunit;

namespace TorchChores.Tests
{
	/// <summary>
	/// Tests which fires count as candles that Refill Candles lets a player refill
	/// </summary>
	public class CandlesTests
	{
		[Fact]
		public void ResinCandleIsCandle()
		{
			Assert.True(Candles.IsLocked(true, true, false, false, true));
		}

		[Fact]
		public void RefillableFireIsNotCandle()
		{
			Assert.False(Candles.IsLocked(true, true, true, false, true));
		}

		[Fact]
		public void FireThatCantBeTurnedOffIsNotCandle()
		{
			Assert.False(Candles.IsLocked(true, false, false, false, true));
		}

		[Fact]
		public void FireWithoutFuelIsNotCandle()
		{
			Assert.False(Candles.IsLocked(true, true, false, true, true));
			Assert.False(Candles.IsLocked(true, true, false, false, false));
		}

		[Fact]
		public void WorldFireIsNotCandle()
		{
			Assert.False(Candles.IsLocked(false, true, false, false, true));
		}
	}
}
