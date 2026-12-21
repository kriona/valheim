using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the claims on tools vikings are on their way to take from a chest (see ToolClaims)
	/// </summary>
	[Collection("ToolClaims")]
	public class ToolClaimsTests
	{
		private static readonly ZDOID North = new ZDOID(1L, 1u);
		private static readonly ZDOID South = new ZDOID(1L, 2u);

		/// <summary>
		/// Checks that only other vikings' claims at work on the same tool in the same chest are counted, and that a
		/// viking's own claim never hides a tool from it
		/// </summary>
		[Fact]
		public void CountsOthersClaimsOnTheToolInTheChest()
		{
			ToolClaims.Clear();
			object alice = new object();
			object jane = new object();
			object runA = new object();
			object runB = new object();
			object runC = new object();
			ToolClaims.Set(runA, alice, North, VillageLife.CultivatorPrefab, 0f);
			ToolClaims.Set(runB, jane, North, VillageLife.CultivatorPrefab, 0f);
			ToolClaims.Set(runC, jane, South, VillageLife.ScythePrefab, 0f);
			Assert.Equal(1, ToolClaims.ClaimedByOthers(North, VillageLife.CultivatorPrefab, alice, AtWork, 1f));
			Assert.Equal(2, ToolClaims.ClaimedByOthers(North, VillageLife.CultivatorPrefab, new object(), AtWork, 1f));
			Assert.Equal(0, ToolClaims.ClaimedByOthers(North, VillageLife.ScythePrefab, alice, AtWork, 1f));
			Assert.Equal(1, ToolClaims.ClaimedByOthers(South, VillageLife.ScythePrefab, alice, AtWork, 1f));
			Assert.Equal(0, ToolClaims.ClaimedByOthers(South, VillageLife.ScythePrefab, jane, AtWork, 1f));
			ToolClaims.Clear();
		}

		/// <summary>
		/// Checks that a run moving to another chest moves its claim, and that a released claim counts no more
		/// </summary>
		[Fact]
		public void MovesAndReleasesAClaim()
		{
			ToolClaims.Clear();
			object jane = new object();
			object run = new object();
			ToolClaims.Set(run, jane, North, VillageLife.CultivatorPrefab, 0f);
			ToolClaims.Set(run, jane, South, VillageLife.CultivatorPrefab, 1f);
			Assert.Equal(0, ToolClaims.ClaimedByOthers(North, VillageLife.CultivatorPrefab, null, AtWork, 2f));
			Assert.Equal(1, ToolClaims.ClaimedByOthers(South, VillageLife.CultivatorPrefab, null, AtWork, 2f));
			ToolClaims.Release(run);
			Assert.Equal(0, ToolClaims.ClaimedByOthers(South, VillageLife.CultivatorPrefab, null, AtWork, 2f));
			ToolClaims.Release(run);
			ToolClaims.Clear();
		}

		/// <summary>
		/// Checks that a claim runs out ClaimTime seconds after it was made or last renewed, and holds only while the
		/// viking it's for is at work
		/// </summary>
		[Fact]
		public void AClaimRunsOutUnlessRenewedAndHeldAtWork()
		{
			ToolClaims.Clear();
			object jane = new object();
			object run = new object();
			ToolClaims.Set(run, jane, North, VillageLife.ScythePrefab, 0f);
			Assert.Equal(1, ToolClaims.ClaimedByOthers(North, VillageLife.ScythePrefab, null, AtWork, ToolClaims.ClaimTime - 1f));
			Assert.Equal(0, ToolClaims.ClaimedByOthers(North, VillageLife.ScythePrefab, null, AtWork, ToolClaims.ClaimTime));
			ToolClaims.Renew(run, ToolClaims.ClaimTime - 1f);
			Assert.Equal(1, ToolClaims.ClaimedByOthers(North, VillageLife.ScythePrefab, null, AtWork, ToolClaims.ClaimTime + 1f));
			Assert.Equal(0, ToolClaims.ClaimedByOthers(North, VillageLife.ScythePrefab, null, (object owner) => false, ToolClaims.ClaimTime + 1f));
			ToolClaims.Clear();
		}

		/// <summary>
		/// Checks how many of a tool are free to take - what the chest holds less others' claims, never under 0
		/// </summary>
		[Theory]
		[InlineData(3, 0, 3)]
		[InlineData(3, 1, 2)]
		[InlineData(1, 1, 0)]
		[InlineData(1, 2, 0)]
		[InlineData(0, 0, 0)]
		public void FreeIsWhatsLeftAfterClaims(int inChest, int claimedByOthers, int expected)
		{
			Assert.Equal(expected, ToolClaims.Free(inChest, claimedByOthers));
		}

		/// <summary>
		/// Treats every claimant as at work
		/// </summary>
		/// <param name="owner">The viking a claim is for</param>
		/// <returns>True</returns>
		private static bool AtWork(object owner)
		{
			return(true);
		}
	}
}
