using Kriona.Vikings;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests catching a city up for the time no player reached it (see CityCatchUp)
	/// </summary>
	public class CityCatchUpTests
	{
		/// <summary>
		/// Checks that a city is caught up once it was gone a game hour, and never with no time noted for its stop
		/// </summary>
		[Fact]
		public void CatchesUpAfterAGameHour()
		{
			long from = NetTime.Ticks(5000f);
			Assert.False(CityCatchUp.Due(from, from + NetTime.Ticks(CityCatchUp.CatchUpAfter - 1f)));
			Assert.True(CityCatchUp.Due(from, from + NetTime.Ticks(CityCatchUp.CatchUpAfter)));
			Assert.True(CityCatchUp.Due(from, from + NetTime.Ticks(3f * 1800f)));
			Assert.False(CityCatchUp.Due(0L, NetTime.Ticks(9000f)));
		}

		/// <summary>
		/// Checks that a viking loading soon after its city was caught up starts where its schedule has it, and one
		/// loading long after, or with no mark, doesn't
		/// </summary>
		[Fact]
		public void StartsOnlyFreshVikings()
		{
			long at = NetTime.Ticks(8000f);
			Assert.True(CityCatchUp.Fresh(at, at));
			Assert.True(CityCatchUp.Fresh(at, at + NetTime.Ticks(CityCatchUp.FreshFor)));
			Assert.False(CityCatchUp.Fresh(at, at + NetTime.Ticks(CityCatchUp.FreshFor + 1f)));
			Assert.False(CityCatchUp.Fresh(at, at - NetTime.Ticks(1f)));
			Assert.False(CityCatchUp.Fresh(0L, at));
		}

		/// <summary>
		/// Checks that the time an object last ran at moves on by how long its city was gone, never past now, and that a
		/// time the game reads as unset is left as it is
		/// </summary>
		[Fact]
		public void ShiftsTimesByTheGap()
		{
			long now = NetTime.Ticks(10000f);
			long gone = NetTime.Ticks(3000f);
			long stamp = NetTime.Ticks(6900f);
			Assert.Equal(stamp + gone, CityCatchUp.Shifted(stamp, gone, now));
			Assert.Equal(now, CityCatchUp.Shifted(NetTime.Ticks(7010f), gone, now));
			Assert.Equal(0L, CityCatchUp.Shifted(0L, gone, now));
		}
	}
}
