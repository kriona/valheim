using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how far a raid that reaches a city grows to cover it (see CityRaidArea)
	/// </summary>
	public class CityRaidAreaTests
	{
		/// <summary>
		/// A city's ground 300 by 200 meters around its middle, at 1000, 0, 500 in the world
		/// </summary>
		private static readonly CityLayout.Box Site = CityLayout.Box.Of(new Vector2(-150f, -100f), new Vector2(150f, 100f));
		private static readonly Vector3 Origin = new Vector3(1000f, 30f, 500f);

		/// <summary>
		/// Checks that the farthest corner is found from inside and outside the box
		/// </summary>
		[Fact]
		public void FindsTheFarthestCorner()
		{
			Assert.Equal(new Vector2(150f, 100f).magnitude, CityRaidArea.Farthest(Site, Vector2.zero), 3);
			Assert.Equal(new Vector2(250f, 200f).magnitude, CityRaidArea.Farthest(Site, new Vector2(100f, 100f)), 3);
			Assert.Equal(new Vector2(350f, 100f).magnitude, CityRaidArea.Farthest(Site, new Vector2(200f, 0f)), 3);
		}

		/// <summary>
		/// Checks that a raid on the city's plaza grows out to the ground's corners
		/// </summary>
		[Fact]
		public void GrowsARaidOnThePlaza()
		{
			Assert.Equal(new Vector2(150f, 100f).magnitude, CityRaidArea.Grown(Site, Origin, Origin, 96f), 3);
		}

		/// <summary>
		/// Checks that a raid just reaching the ground's edge from outside grows over all of it
		/// </summary>
		[Fact]
		public void GrowsARaidReachingTheEdge()
		{
			Vector3 middle = Origin + new Vector3(240f, 0f, 0f);
			Assert.Equal(new Vector2(390f, 100f).magnitude, CityRaidArea.Grown(Site, Origin, middle, 96f), 3);
		}

		/// <summary>
		/// Checks that a raid falling short of the ground keeps its range
		/// </summary>
		[Fact]
		public void KeepsARaidThatFallsShort()
		{
			Vector3 middle = Origin + new Vector3(250f, 0f, 0f);
			Assert.Equal(96f, CityRaidArea.Grown(Site, Origin, middle, 96f));
		}

		/// <summary>
		/// Checks that a raid already covering the ground keeps its range
		/// </summary>
		[Fact]
		public void KeepsARaidAlreadyCoveringIt()
		{
			Assert.Equal(500f, CityRaidArea.Grown(Site, Origin, Origin, 500f));
		}
	}
}
