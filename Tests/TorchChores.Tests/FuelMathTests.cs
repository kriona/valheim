using TorchChores.Fuel;
using Xunit;

namespace TorchChores.Tests
{
	/// <summary>
	/// Tests how much fuel fits in a fire
	/// </summary>
	public class FuelMathTests
	{
		[Fact]
		public void EmptyFireTakesItsMostFuel()
		{
			Assert.Equal(4, FuelMath.Space(0f, 4f));
		}

		[Fact]
		public void FullFireTakesNothing()
		{
			Assert.Equal(0, FuelMath.Space(4f, 4f));
		}

		[Fact]
		public void OnlyWholePiecesThatFitAreTaken()
		{
			Assert.Equal(1, FuelMath.Space(2.3f, 4f));
			Assert.Equal(0, FuelMath.Space(3.01f, 4f));
		}

		[Fact]
		public void WholePiecesBurnedAreTakenAgain()
		{
			Assert.Equal(2, FuelMath.Space(2f, 4f));
		}

		[Fact]
		public void NoPieceOverflowsAFireThatHoldsPartPieces()
		{
			Assert.Equal(2, FuelMath.Space(0f, 2.5f));
			Assert.Equal(0, FuelMath.Space(2f, 2.5f));
		}

		[Fact]
		public void NegativeFuelCountsAsEmpty()
		{
			Assert.Equal(4, FuelMath.Space(-1f, 4f));
		}
	}
}
