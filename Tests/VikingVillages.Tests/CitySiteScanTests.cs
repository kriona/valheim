using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the scan of a world for city spots (see CitySiteScan)
	/// </summary>
	public class CitySiteScanTests
	{
		/// <summary>
		/// Checks that the grid keeps to a circle around the world's middle, its spots the gap apart
		/// </summary>
		[Fact]
		public void GridKeepsToTheCircle()
		{
			List<Vector2> grid = CitySiteScan.Grid(100f, 200f);
			Assert.Contains(new Vector2(0f, 0f), grid);
			Assert.Contains(new Vector2(200f, 0f), grid);
			Assert.Contains(new Vector2(100f, 100f), grid);
			Assert.DoesNotContain(new Vector2(200f, 100f), grid);
			Assert.Equal(13, grid.Count);
		}

		/// <summary>
		/// Checks that the spread takes each spot that keeps the gap from those taken before it, in order
		/// </summary>
		[Fact]
		public void SpreadKeepsTheGap()
		{
			List<Vector2> sites = new List<Vector2> { new Vector2(0f, 0f), new Vector2(1000f, 0f), new Vector2(1600f, 0f), new Vector2(3200f, 0f), new Vector2(0f, 1500f) };
			Assert.Equal(4, CitySiteScan.Spread(sites, 1500f));
			Assert.Equal(0, CitySiteScan.Spread(new List<Vector2>(), 1500f));
		}

		/// <summary>
		/// Checks that a spot fits only within both limits, and never one turned down whatever the limits
		/// </summary>
		[Fact]
		public void FitsWithinBothLimits()
		{
			CitySiteScan.Measure flat = new CitySiteScan.Measure { WalledRise = 5f, SiteRise = 9f };
			Assert.True(CitySiteScan.Fits(flat, 6f, 10f));
			Assert.False(CitySiteScan.Fits(flat, 4f, 10f));
			Assert.False(CitySiteScan.Fits(flat, 6f, 8f));
			Assert.True(CitySiteScan.Fits(new CitySiteScan.Measure { WalledRise = 6f, SiteRise = 10f }, 6f, 10f));
			Assert.False(CitySiteScan.Fits(new CitySiteScan.Measure { Failed = "its ground reaches into the water" }, 12f, 20f));
		}
	}
}
