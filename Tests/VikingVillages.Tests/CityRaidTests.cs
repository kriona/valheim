using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where a city's PC Vikings stand through a raid (see CityRaid)
	/// </summary>
	public class CityRaidTests
	{
		/// <summary>
		/// A walls' line 100 by 80 meters around the city's middle, with gates in the middle of its north and east sides
		/// </summary>
		private static readonly CityLayout.Box Line = CityLayout.Box.Of(new Vector2(-50f, -40f), new Vector2(50f, 40f));
		private static readonly Vector2[] Gates = { new Vector2(0f, 40f), new Vector2(50f, 0f) };

		/// <summary>
		/// Checks that the archers go to the side facing the raid, across from it, and keep clear of the towers
		/// </summary>
		[Fact]
		public void PutsArchersOnTheRaidsSide()
		{
			Vector2 across = CityRaid.WallPoint(Line, new Vector2(10f, 120f), 0f);
			Assert.Equal(new Vector2(10f, 40f), across);
			Vector2 shifted = CityRaid.WallPoint(Line, new Vector2(10f, 120f), 5f);
			Assert.Equal(new Vector2(15f, 40f), shifted);
			Vector2 corner = CityRaid.WallPoint(Line, new Vector2(-200f, -45f), 0f);
			Assert.Equal(-50f, corner.x, 3);
			Assert.Equal(-40f + CityRaid.CornerClear, corner.y, 3);
			Assert.Equal(3, CityRaid.SideFacing(Line, new Vector2(-200f, -45f)));
		}

		/// <summary>
		/// Checks that those holding the gate go to the one nearest the raid, standing inside it
		/// </summary>
		[Fact]
		public void HoldsTheNearestGate()
		{
			Assert.Equal(1, CityRaid.NearestGate(Gates, new Vector2(150f, 20f)));
			Assert.Equal(0, CityRaid.NearestGate(Gates, new Vector2(-10f, 150f)));
			Assert.Equal(-1, CityRaid.NearestGate(new Vector2[0], Vector2.zero));
			Vector2 east = CityRaid.GatePoint(Line, Gates[1], 0f);
			Assert.Equal(50f - CityRaid.GateIn, east.x, 3);
			Assert.Equal(0f, east.y, 3);
		}

		/// <summary>
		/// Checks that the city's Vikings go out only once every archer has run out of arrows, the gates open for them
		/// only through a raid, and they head straight out past the moat
		/// </summary>
		[Fact]
		public void GoesOutOnceEveryArcherIsOut()
		{
			Assert.True(CityRaid.AllOutOfArrows(4, 4));
			Assert.False(CityRaid.AllOutOfArrows(4, 3));
			Assert.False(CityRaid.AllOutOfArrows(0, 0));
			Assert.True(CityGates.ShouldBeOpen(false, true, false, false, true));
			Assert.False(CityGates.ShouldBeOpen(false, false, false, false, true));
			Vector2 outside = CityRaid.SallyPoint(Line, Gates[0], 8.5f);
			Assert.Equal(0f, outside.x, 3);
			Assert.Equal(40f + 8.5f + CityRaid.SallyPast, outside.y, 3);
		}

		/// <summary>
		/// Checks that a spot up on the walls or a tower jutting out counts as on the walls, and one on the ground or up
		/// on a building well inside them doesn't
		/// </summary>
		[Fact]
		public void FindsWhoIsOnTheWalls()
		{
			Assert.True(CityRaid.OnWalls(Line, 3f, 6f, new Vector2(10f, 40f), 4.5f));
			Assert.True(CityRaid.OnWalls(Line, 3f, 6f, new Vector2(52f, 42f), 4.5f));
			Assert.False(CityRaid.OnWalls(Line, 3f, 6f, new Vector2(10f, 40f), 0f));
			Assert.False(CityRaid.OnWalls(Line, 3f, 6f, new Vector2(10f, 20f), 4.5f));
			Assert.False(CityRaid.OnWalls(Line, 3f, 6f, new Vector2(10f, 46f), 4.5f));
		}

		/// <summary>
		/// Checks that a Viking's place in the spread stays within it
		/// </summary>
		[Fact]
		public void SpreadsWithinTheWidth()
		{
			Assert.Equal(-5f, CityRaid.Shift(0, 10f), 3);
			Assert.Equal(5f, CityRaid.Shift(0xFFFF, 10f), 3);
			Assert.InRange(CityRaid.Shift(12345678, 10f), -5f, 5f);
		}

		/// <summary>
		/// Checks that a Dvergr envoy's support mages hold the gate and the rest go up on the walls, and that every one of
		/// them guards a house against fliers
		/// </summary>
		[Fact]
		public void PlacesTheDvergrEnvoy()
		{
			Assert.Equal(CityRaid.EnvoyPlace.Gate, CityRaid.PlaceOfEnvoy(true, false));
			Assert.Equal(CityRaid.EnvoyPlace.Walls, CityRaid.PlaceOfEnvoy(false, false));
			Assert.Equal(CityRaid.EnvoyPlace.House, CityRaid.PlaceOfEnvoy(true, true));
			Assert.Equal(CityRaid.EnvoyPlace.House, CityRaid.PlaceOfEnvoy(false, true));
		}
	}
}
