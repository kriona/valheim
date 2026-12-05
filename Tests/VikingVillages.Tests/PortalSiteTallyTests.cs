namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the tally of why the planned farms and spots looked at for a portal's village were turned down, and how the
	/// log describes it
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
