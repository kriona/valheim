using System.Collections.Generic;
using TorchChores.Fuel;
using Xunit;

namespace TorchChores.Tests
{
	/// <summary>
	/// Tests which bolts a ballista is filled with and which Smelters count as hot tubs
	/// </summary>
	public class FuelTargetTests
	{
		private static readonly List<string> kinds = new List<string> { "TurretBolt", "TurretBoltWood", "", "TurretBoltFlametal" };

		[Fact]
		public void LoadedBallistaTakesOnlyTheKindItHolds()
		{
			Assert.Equal(new[] { 1 }, BallistaTarget.BoltOrder(kinds, "TurretBoltWood", true));
		}

		[Fact]
		public void EmptyBallistaTakesTheKindItLastHeldFirst()
		{
			Assert.Equal(new[] { 3, 0, 1 }, BallistaTarget.BoltOrder(kinds, "TurretBoltFlametal", false));
		}

		[Fact]
		public void BallistaThatNeverHeldAnyTakesTheGamesOrder()
		{
			Assert.Equal(new[] { 0, 1, 3 }, BallistaTarget.BoltOrder(kinds, "", false));
		}

		[Fact]
		public void BallistaLoadedWithAnUnknownKindTakesNone()
		{
			Assert.Empty(BallistaTarget.BoltOrder(kinds, "ModdedBolt", true));
		}

		[Fact]
		public void OnlyASmelterThatMakesNothingIsAHotTub()
		{
			Assert.True(HotTubTarget.BurnsOnly(10, 0, 0));
			Assert.False(HotTubTarget.BurnsOnly(20, 10, 6));
			Assert.False(HotTubTarget.BurnsOnly(0, 25, 1));
			Assert.False(HotTubTarget.BurnsOnly(0, 0, 0));
		}
	}
}
