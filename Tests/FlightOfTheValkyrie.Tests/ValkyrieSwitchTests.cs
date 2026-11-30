using Kriona.Shared;
using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests where someone is set down as the mod is turned off, and what Link answers while it's off
	/// </summary>
	public class ValkyrieSwitchTests
	{
		[Fact]
		public void SomeoneInTheAirIsSetDownJustAboveTheGround()
		{
			Assert.Equal(50.2f, ValkyrieSwitch.SetDownHeight(120f, 50f, 30f), 3);
		}

		[Fact]
		public void SomeoneOverDeepWaterIsSetDownOnItsSurface()
		{
			Assert.Equal(30.2f, ValkyrieSwitch.SetDownHeight(120f, 10f, 30f), 3);
		}

		[Fact]
		public void SomeoneOnTheGroundOrInTheWaterStaysWhereTheyAre()
		{
			Assert.Equal(50.1f, ValkyrieSwitch.SetDownHeight(50.1f, 50f, 30f), 3);
			Assert.Equal(29f, ValkyrieSwitch.SetDownHeight(29f, 10f, 30f), 3);
		}

		[Fact]
		public void AValkyrieRisesAsAFallenValkyrieOnlyWhileTheModIsOn()
		{
			Assert.Equal(ValkyrieCombat.FallenPrefab, Link.RisesAs(ValkyriePrefab.PrefabName));
			Assert.Null(Link.RisesAs("Greydwarf"));
			ModSwitch.Set(false);
			try
			{
				Assert.Null(Link.RisesAs(ValkyriePrefab.PrefabName));
				Assert.Equal("", Link.Name(null));
				Assert.False(Link.IsFlying(null));
			}
			finally
			{
				ModSwitch.Set(true);
			}
		}
	}
}
