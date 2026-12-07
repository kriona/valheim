using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the tally of why the planned farms and spots looked at for a portal's village were turned down, how the
	/// log describes it, and the spot it keeps to fall back on
	/// </summary>
	public class PortalSiteTallyTests
	{
		/// <summary>
		/// Checks that a tally with nothing turned down names only how many were looked at
		/// </summary>
		[Fact]
		public void DescribesNothingTurnedDown()
		{
			PortalSiteTally tally = new PortalSiteTally();
			Assert.Equal("of 0 planned farms", tally.Describe("planned farms"));
		}

		/// <summary>
		/// Checks that only the reasons that turned something down are listed, in the order of the checks rather than
		/// the order they were counted in
		/// </summary>
		[Fact]
		public void ListsOnlyTheReasonsUsedInTheirOrder()
		{
			PortalSiteTally tally = new PortalSiteTally();
			tally.Tried = 6;
			tally.Add(PortalSiteTally.Reason.BehindPortal);
			tally.Add(PortalSiteTally.Reason.Placed);
			tally.Add(PortalSiteTally.Reason.Placed);
			tally.Add(PortalSiteTally.Reason.LeftAbandoned);
			tally.Add(PortalSiteTally.Reason.Biome);
			Assert.Equal("of 6 planned farms: 1 left abandoned, 2 placed, 1 in another biome, 1 behind a portal already", tally.Describe("planned farms"));
		}

		/// <summary>
		/// Checks that spots turned down as too uneven are counted with the flattest of them and the most allowed
		/// </summary>
		[Fact]
		public void GivesTheFlattestUnevenSpot()
		{
			PortalSiteTally tally = new PortalSiteTally();
			tally.Tried = 2000;
			tally.Add(PortalSiteTally.Reason.ZoneHasLocation);
			tally.AddUneven(7.25f, 4f);
			tally.AddUneven(5.31f, 4f);
			tally.AddUneven(9f, 4f);
			tally.Add(PortalSiteTally.Reason.NotClear);
			Assert.Equal(3, tally.Count(PortalSiteTally.Reason.TerrainDelta));
			Assert.Equal("of 2000 spots on open ground: 1 in a zone with a location, 3 too uneven (the flattest 5.3m, 4.0m allowed), 1 near something built or another location", tally.Describe("spots on open ground"));
		}

		/// <summary>
		/// Checks that a tally with no spot offered has none to fall back on
		/// </summary>
		[Fact]
		public void HasNoFallbackAtFirst()
		{
			PortalSiteTally tally = new PortalSiteTally();
			Assert.False(tally.HasFallback);
			Assert.True(tally.BeatsFallback(8f, 8f));
		}

		/// <summary>
		/// Checks that the flattest spot offered within the looser limit is kept, and one over it never is
		/// </summary>
		[Fact]
		public void KeepsTheFlattestFallbackWithinTheLimit()
		{
			PortalSiteTally tally = new PortalSiteTally();
			tally.Offer(new Vector3(1f, 0f, 1f), 9.2f, 8f);
			Assert.False(tally.HasFallback);
			tally.Offer(new Vector3(2f, 0f, 2f), 6.5f, 8f);
			tally.Offer(new Vector3(3f, 0f, 3f), 4.8f, 8f);
			tally.Offer(new Vector3(4f, 0f, 4f), 7f, 8f);
			Assert.True(tally.HasFallback);
			Assert.Equal(new Vector3(3f, 0f, 3f), tally.Fallback);
			Assert.Equal(4.8f, tally.FallbackDelta);
			Assert.False(tally.BeatsFallback(5f, 8f));
			Assert.True(tally.BeatsFallback(4.5f, 8f));
		}

		/// <summary>
		/// Checks that a spot offered to fall back on leaves the counts and the log's words as they are
		/// </summary>
		[Fact]
		public void FallbackLeavesTheDescriptionAlone()
		{
			PortalSiteTally tally = new PortalSiteTally();
			tally.Tried = 2;
			tally.AddUneven(4.8f, 4f);
			tally.Offer(new Vector3(3f, 0f, 3f), 4.8f, 8f);
			tally.AddUneven(9.2f, 4f);
			Assert.Equal(2, tally.Count(PortalSiteTally.Reason.TerrainDelta));
			Assert.Equal("of 2 spots: 2 too uneven (the flattest 4.8m, 4.0m allowed)", tally.Describe("spots"));
		}

		/// <summary>
		/// Checks that spots too near the world's edge are listed before the zone checks, the first of the checks a
		/// spot's zone goes through
		/// </summary>
		[Fact]
		public void ListsTheWorldsEdgeFirst()
		{
			PortalSiteTally tally = new PortalSiteTally();
			tally.Tried = 3;
			tally.Add(PortalSiteTally.Reason.ZoneGenerated);
			tally.Add(PortalSiteTally.Reason.Biome);
			tally.Add(PortalSiteTally.Reason.WorldEdge);
			Assert.Equal("of 3 spots where no one has been: 1 too near the world's edge, 1 in a zone already generated, 1 in another biome", tally.Describe("spots where no one has been"));
		}

		/// <summary>
		/// Checks that every reason has words for the log, so none shows up blank
		/// </summary>
		[Fact]
		public void NamesEveryReason()
		{
			foreach (PortalSiteTally.Reason reason in System.Enum.GetValues(typeof(PortalSiteTally.Reason)))
			{
				if (reason == PortalSiteTally.Reason.None)
				{
					continue;
				}
				PortalSiteTally tally = new PortalSiteTally();
				tally.Add(reason);
				Assert.DoesNotMatch(": 1 $", tally.Describe("spots"));
				Assert.DoesNotMatch(@": 1 \(", tally.Describe("spots"));
			}
		}
	}
}
