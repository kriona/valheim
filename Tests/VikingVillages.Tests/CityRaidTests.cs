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
			Assert.Equal(3, CityGates.ShouldBeOpen(2, false, true, 0, false, true));
			Assert.Equal(0, CityGates.ShouldBeOpen(2, false, false, 0, false, true));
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
		/// Checks that the gates are kept open for a Viking on the ground past the walls' line, but not for one up on a
		/// tower jutting out past it or one inside the walls
		/// </summary>
		[Fact]
		public void KeepsGatesOpenOnlyForThoseShutOut()
		{
			Assert.True(CityGates.ShutOut(Line, 3f, new Vector2(52f, 0f), 0f));
			Assert.True(CityGates.ShutOut(Line, 3f, new Vector2(10f, 60f), 0f));
			Assert.True(CityGates.ShutOut(Line, 3f, new Vector2(10f, 46f), 4.5f));
			Assert.False(CityGates.ShutOut(Line, 3f, new Vector2(51.6f, 41.6f), 5.1f));
			Assert.False(CityGates.ShutOut(Line, 3f, new Vector2(10f, 20f), 0f));
			Assert.False(CityGates.ShutOut(Line, 3f, new Vector2(10f, 20f), 4.5f));
			Assert.False(CityGates.ShutOut(Line, 3f, new Vector2(51.3f, 41.3f), 2.1f));
			Assert.True(CityGates.ShutOut(Line, 3f, new Vector2(51.3f, 41.3f), 0f));
			Assert.True(CityGates.ShutOut(Line, 3f, new Vector2(10f, 41.3f), 2.1f));
			Assert.True(CityGates.ShutOut(Line, 3f, new Vector2(50f, 44.5f), 2.1f));
		}

		/// <summary>
		/// Checks that a spot on a tower's lower floors where it juts out past a corner counts as in the tower, and one on
		/// the ground below it, along a side away from the corners, or past the moat's near bank doesn't
		/// </summary>
		[Fact]
		public void FindsWhoIsInATower()
		{
			Assert.True(CityGates.InTower(Line, 3f, new Vector2(51.3f, 41.3f), 2.1f));
			Assert.True(CityGates.InTower(Line, 3f, new Vector2(-51f, -38f), CityGates.TowerFloorRise));
			Assert.True(CityGates.InTower(Line, 3f, new Vector2(-50.5f, 40.5f), 5f));
			Assert.False(CityGates.InTower(Line, 3f, new Vector2(51.3f, 41.3f), 0.5f));
			Assert.False(CityGates.InTower(Line, 3f, new Vector2(51f, 40f - CityGates.TowerReach - 1f), 2.1f));
			Assert.False(CityGates.InTower(Line, 3f, new Vector2(0f, 41.3f), 2.1f));
			Assert.False(CityGates.InTower(Line, 3f, new Vector2(50f, 43.5f), 2.1f));
		}

		/// <summary>
		/// Checks that a gate's two Darkwood Gates, facing opposite ways, take opposite states so both swing into the
		/// city, the way a single door opened from outside does
		/// </summary>
		[Fact]
		public void SwingsBothGateWingsIn()
		{
			Vector3 anchor = Vector3.zero;
			Vector3 north = new Vector3(0f, 0f, 1f);
			Vector3 south = new Vector3(0f, 0f, -1f);
			Vector3 left = new Vector3(-1f, 0f, 40f);
			Vector3 right = new Vector3(1f, 0f, 40f);
			Assert.Equal(-1, CityGates.SwingInState(north, left, anchor));
			Assert.Equal(1, CityGates.SwingInState(south, right, anchor));
			Assert.Equal(DoorGeometry.OpenState(north, left, left + north * 2f), CityGates.SwingInState(north, left, anchor));
			Assert.Equal(1, CityGates.SwingInState(north, new Vector3(0f, 0f, -40f), anchor));
		}

		/// <summary>
		/// Checks that a Viking's place in the spread stays within it
		/// </summary>
		[Fact]
		public void SpreadsWithinTheWidth()
		{
			foreach (int hash in new[] { 0, 1, -1, 0xFFFF, 12345678, int.MinValue, int.MaxValue })
			{
				Assert.InRange(CityRaid.Shift(hash, 10f), -5f, 5f);
				Assert.InRange(CityRaid.Spread(hash), 0f, 1f);
				Assert.Equal(CityRaid.Shift(hash, 10f), CityRaid.Shift(hash, 10f));
			}
		}

		/// <summary>
		/// Checks that Vikings one client made together, whose ZDOs are numbered one after another under the same user,
		/// spread across the whole width rather than bunching up at one spot
		/// </summary>
		[Fact]
		public void SpreadsVikingsMadeTogether()
		{
			int user = 987654321098L.GetHashCode();
			int[] quarters = new int[4];
			float gaps = 0f;
			float last = 0f;
			for (uint id = 5000; id < 5100; id++)
			{
				// The way ZDOID.GetHashCode mixes its user and number
				float shift = CityRaid.Shift(user ^ id.GetHashCode(), CityRaid.GateSpread);
				quarters[Mathf.Min(3, (int)((shift / CityRaid.GateSpread + 0.5f) * 4f))]++;
				if (id > 5000)
				{
					gaps += Mathf.Abs(shift - last);
				}
				last = shift;
			}
			foreach (int count in quarters)
			{
				Assert.InRange(count, 10, 40);
			}
			Assert.True(gaps / 99f > 1.5f, "Neighbors stand " + (gaps / 99f).ToString("F2") + "m apart on average");
		}

		/// <summary>
		/// Checks that a Dvergr envoy's support mages hold the gate and the rest go up on the walls, and that every one of
		/// them clusters in the plaza against fliers
		/// </summary>
		[Fact]
		public void PlacesTheDvergrEnvoy()
		{
			Assert.Equal(CityRaid.EnvoyPlace.Gate, CityRaid.PlaceOfEnvoy(true, false));
			Assert.Equal(CityRaid.EnvoyPlace.Walls, CityRaid.PlaceOfEnvoy(false, false));
			Assert.Equal(CityRaid.EnvoyPlace.Plaza, CityRaid.PlaceOfEnvoy(true, true));
			Assert.Equal(CityRaid.EnvoyPlace.Plaza, CityRaid.PlaceOfEnvoy(false, true));
		}

		/// <summary>
		/// Checks that an envoy's rogues and mages are alert all through a raid on the city they visit, but not while they
		/// sit, in a village, or as a traveler or a trader's party
		/// </summary>
		[Fact]
		public void KeepsTheDvergrEnvoyAlert()
		{
			Assert.True(CityRaid.EnvoyAlert(true, false, false, true));
			Assert.False(CityRaid.EnvoyAlert(true, false, false, false));
			Assert.False(CityRaid.EnvoyAlert(true, false, true, true));
			Assert.False(CityRaid.EnvoyAlert(false, false, false, true));
			Assert.False(CityRaid.EnvoyAlert(true, true, false, true));
		}

		/// <summary>
		/// Checks that only a city's own Vikings eat what they carry through a raid, once they've noticed it and are up,
		/// and never in the middle of an attack
		/// </summary>
		/// <param name="city">Whether the village is a city</param>
		/// <param name="guest">Whether it's a traveler staying there</param>
		/// <param name="noticed">Whether it has noticed a raid</param>
		/// <param name="inBed">Whether it's in bed</param>
		/// <param name="attacking">Whether it's in the middle of an attack</param>
		/// <param name="expected">Whether it eats</param>
		[Theory]
		[InlineData(true, false, true, false, false, true)]
		[InlineData(false, false, true, false, false, false)]
		[InlineData(true, true, true, false, false, false)]
		[InlineData(true, false, false, false, false, false)]
		[InlineData(true, false, true, true, false, false)]
		[InlineData(true, false, true, false, true, false)]
		public void EatsCarriedFoodThroughARaid(bool city, bool guest, bool noticed, bool inBed, bool attacking, bool expected)
		{
			Assert.Equal(expected, CityRaid.EatsCarried(city, guest, noticed, inBed, attacking));
		}
	}
}
