using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the search of a world for city spots - the grid it measures, which spots fit, the order they're taken in
	/// and how far apart (see CitySiteSearch and CitySites)
	/// </summary>
	public class CitySiteSearchTests
	{
		/// <summary>
		/// Checks that the grid keeps to a circle around the world's middle, its spots the gap apart
		/// </summary>
		[Fact]
		public void GridKeepsToTheCircle()
		{
			List<Vector2> grid = CitySiteSearch.Grid(100f, 200f);
			Assert.Contains(new Vector2(0f, 0f), grid);
			Assert.Contains(new Vector2(200f, 0f), grid);
			Assert.Contains(new Vector2(100f, 100f), grid);
			Assert.DoesNotContain(new Vector2(200f, 100f), grid);
			Assert.Equal(13, grid.Count);
		}

		/// <summary>
		/// Checks that spots are taken in order, each one that keeps the gap from those taken before it and that the rule
		/// allows, up to how many are wanted, keeping those taken before
		/// </summary>
		[Fact]
		public void PicksSpotsInOrderKeepingTheGap()
		{
			List<Vector2> spots = new List<Vector2> { new Vector2(0f, 0f), new Vector2(1000f, 0f), new Vector2(1600f, 0f), new Vector2(3200f, 0f), new Vector2(0f, 1500f) };
			List<Vector2> taken = new List<Vector2>();
			CitySites.Pick(spots, taken, null, int.MaxValue, 1500f);
			Assert.Equal(new List<Vector2> { new Vector2(0f, 0f), new Vector2(1600f, 0f), new Vector2(3200f, 0f), new Vector2(0f, 1500f) }, taken);
			taken = new List<Vector2>();
			CitySites.Pick(spots, taken, null, 2, 1500f);
			Assert.Equal(2, taken.Count);
			taken = new List<Vector2> { new Vector2(1600f, 0f) };
			CitySites.Pick(spots, taken, (Vector2 spot) => spot.y == 0f, 3, 1500f);
			Assert.Equal(new List<Vector2> { new Vector2(1600f, 0f), new Vector2(0f, 0f), new Vector2(3200f, 0f) }, taken);
		}

		/// <summary>
		/// Checks that a spot fits only within both limits, and never one turned down whatever the limits
		/// </summary>
		[Fact]
		public void FitsWithinBothLimits()
		{
			CitySites.Survey flat = new CitySites.Survey { WalledRise = 5f, SiteRise = 9f };
			Assert.True(CitySites.Fits(flat, 6f, 10f));
			Assert.False(CitySites.Fits(flat, 4f, 10f));
			Assert.False(CitySites.Fits(flat, 6f, 8f));
			Assert.True(CitySites.Fits(new CitySites.Survey { WalledRise = 6f, SiteRise = 10f }, 6f, 10f));
			Assert.False(CitySites.Fits(new CitySites.Survey { Failed = "its ground reaches into the water" }, 12f, 20f));
		}

		/// <summary>
		/// Checks that what's wrong with a spot names what turned it down and where, or the limit its ground rises and
		/// falls past, and nothing for one that fits the limits cities use
		/// </summary>
		[Fact]
		public void SaysWhatsWrong()
		{
			Assert.Equal("its ground reaches into the water at (5, 6)", CitySites.Problem(new CitySites.Survey { Failed = "its ground reaches into the water", At = "(5, 6)" }));
			Assert.Equal("fewer than 2 of its sides have Plains past them for a farm", CitySites.Problem(new CitySites.Survey { Failed = "fewer than 2 of its sides have Plains past them for a farm" }));
			Assert.StartsWith("the ground inside its walls rises and falls", CitySites.Problem(new CitySites.Survey { WalledRise = CitySites.WalledRise + 1f, SiteRise = 0f }));
			Assert.StartsWith("its ground rises and falls", CitySites.Problem(new CitySites.Survey { WalledRise = 0f, SiteRise = CitySites.SiteRise + 1f }));
			Assert.Null(CitySites.Problem(new CitySites.Survey { WalledRise = CitySites.WalledRise, SiteRise = CitySites.SiteRise }));
		}

		/// <summary>
		/// Checks that spots are ordered the flattest inside the walls first, then the flattest across all of the ground
		/// </summary>
		[Fact]
		public void OrdersTheFlattestFirst()
		{
			List<CitySites.Survey> surveys = new List<CitySites.Survey>
			{
				new CitySites.Survey { Spot = new Vector2(1f, 0f), WalledRise = 9f, SiteRise = 10f },
				new CitySites.Survey { Spot = new Vector2(2f, 0f), WalledRise = 4f, SiteRise = 30f },
				new CitySites.Survey { Spot = new Vector2(3f, 0f), WalledRise = 4f, SiteRise = 20f }
			};
			surveys.Sort(CitySiteSearch.Flatter);
			Assert.Equal(3f, surveys[0].Spot.x);
			Assert.Equal(2f, surveys[1].Spot.x);
			Assert.Equal(1f, surveys[2].Spot.x);
		}
	}
}
