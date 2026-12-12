using System.Collections.Generic;
using Kriona.Areas;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the village a player is in is picked, how far around it everything is run, and which zones around a
	/// player count as loaded
	/// </summary>
	public class VillageSimulationTests
	{
		/// <summary>
		/// Checks that a player in no village's circle is in none
		/// </summary>
		[Fact]
		public void PickCircleFindsNoneOutside()
		{
			List<KeyValuePair<Vector3, float>> circles = new List<KeyValuePair<Vector3, float>>
			{
				new KeyValuePair<Vector3, float>(new Vector3(0f, 0f, 0f), 50f)
			};
			Assert.Equal(-1, VillageSimulation.PickCircle(circles, new Vector3(60f, 0f, 0f)));
			Assert.Equal(-1, VillageSimulation.PickCircle(new List<KeyValuePair<Vector3, float>>(), Vector3.zero));
		}

		/// <summary>
		/// Checks that a player on a village's edge is in it, leaving out height
		/// </summary>
		[Fact]
		public void PickCircleCountsTheEdgeAndIgnoresHeight()
		{
			List<KeyValuePair<Vector3, float>> circles = new List<KeyValuePair<Vector3, float>>
			{
				new KeyValuePair<Vector3, float>(new Vector3(0f, 0f, 0f), 50f)
			};
			Assert.Equal(0, VillageSimulation.PickCircle(circles, new Vector3(30f, 200f, 40f)));
		}

		/// <summary>
		/// Checks that a player in two villages' circles is in the one whose middle is nearer
		/// </summary>
		[Fact]
		public void PickCirclePrefersTheNearerMiddle()
		{
			List<KeyValuePair<Vector3, float>> circles = new List<KeyValuePair<Vector3, float>>
			{
				new KeyValuePair<Vector3, float>(new Vector3(0f, 0f, 0f), 100f),
				new KeyValuePair<Vector3, float>(new Vector3(120f, 0f, 0f), 100f)
			};
			Assert.Equal(1, VillageSimulation.PickCircle(circles, new Vector3(70f, 0f, 0f)));
			Assert.Equal(0, VillageSimulation.PickCircle(circles, new Vector3(50f, 0f, 0f)));
		}

		/// <summary>
		/// Checks that the last Meadows run's frozen vikings fall within the village's radius and margin - the village's
		/// circle reached 101m from (-358, -483)
		/// </summary>
		[Fact]
		public void InReachCoversTheFrozenOutposts()
		{
			Vector3 middle = new Vector3(-358f, 51f, -483f);
			float reach = 101f + VillageSimulation.CoverMargin;
			Assert.True(VillageSimulation.InReach(middle, reach, new Vector3(-418f, 43f, -503f)));
			Assert.True(VillageSimulation.InReach(middle, reach, new Vector3(-372f, 57f, -413f)));
			Assert.False(VillageSimulation.InReach(middle, reach, new Vector3(-358f, 51f, -283f)));
		}

		/// <summary>
		/// Checks that zones count as within a distance of another either way along the ground, up to it and not past it
		/// </summary>
		[Fact]
		public void ZonesWithinCountsEitherWay()
		{
			Vector2s center = new Vector2s(-5, -8);
			Assert.True(AreaCircles.ZonesWithin(center, new Vector2s(-5, -8), 2));
			Assert.True(AreaCircles.ZonesWithin(center, new Vector2s(-7, -6), 2));
			Assert.True(AreaCircles.ZonesWithin(center, new Vector2s(-3, -10), 2));
			Assert.False(AreaCircles.ZonesWithin(center, new Vector2s(-8, -8), 2));
			Assert.False(AreaCircles.ZonesWithin(center, new Vector2s(-5, -5), 2));
		}

		/// <summary>
		/// Checks that a point counts as in an area's zones only in a zone it lists, and not inside a circle left out of
		/// it
		/// </summary>
		[Fact]
		public void InZonesTakesListedZonesOutsideExcludedCircles()
		{
			HashSet<Vector2s> zones = new HashSet<Vector2s> { new Vector2s(0, 0), new Vector2s(1, 0) };
			List<KeyValuePair<Vector3, float>> excluded = new List<KeyValuePair<Vector3, float>>
			{
				new KeyValuePair<Vector3, float>(new Vector3(64f, 0f, 0f), 10f)
			};
			Assert.True(AreaCircles.InZones(zones, excluded, new Vector2s(0, 0), new Vector3(5f, 0f, 5f)));
			Assert.True(AreaCircles.InZones(zones, excluded, new Vector2s(1, 0), new Vector3(85f, 0f, 0f)));
			Assert.False(AreaCircles.InZones(zones, excluded, new Vector2s(1, 0), new Vector3(66f, 0f, 3f)));
			Assert.False(AreaCircles.InZones(zones, excluded, new Vector2s(0, 1), new Vector3(5f, 0f, 70f)));
		}

		/// <summary>
		/// Checks that the Meadows-8 run's frozen goblin stood where only the zones a city's wards load could cover it - in
		/// a zone touching the city's 160m circle but out of the circle itself, 3 zones from the player's zone, beyond
		/// the 2 loaded around them, and within the cover of the village around (-3098, 3248), 142m to its edge
		/// </summary>
		[Fact]
		public void FrozenGoblinNeedsTheCityZones()
		{
			Vector3 anchor = new Vector3(-3100f, 35f, 3250f);
			Vector3 goblin = new Vector3(-3067f, 35f, 3093f);
			Vector2s goblinZone = new Vector2s(-48, 48);
			List<KeyValuePair<Vector3, float>> city = new List<KeyValuePair<Vector3, float>>
			{
				new KeyValuePair<Vector3, float>(anchor, 160f)
			};
			Assert.Contains(goblinZone, AreaCircles.ZonesTouching(anchor, 160f, 64f));
			Assert.False(AreaCircles.InAny(city, goblin));
			Assert.False(AreaCircles.ZonesWithin(new Vector2s(-48, 51), goblinZone, 2));
			Assert.True(VillageSimulation.InReach(new Vector3(-3098f, 37f, 3248f), 142f + VillageSimulation.CoverMargin, goblin));
			HashSet<Vector2s> zones = new HashSet<Vector2s>(AreaCircles.ZonesTouching(anchor, 160f, 64f));
			Assert.True(AreaCircles.InZones(zones, new List<KeyValuePair<Vector3, float>>(), goblinZone, goblin));
		}
	}
}
