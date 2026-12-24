using System.Collections.Generic;
using Loadstone.Wards;
using Xunit;

namespace Loadstone.Tests
{
	/// <summary>
	/// Tests the players a ward lets in once it takes in the players of the wards around it (see WardAccess.Merge)
	/// </summary>
	public class WardAccessTests
	{
		/// <summary>
		/// Makes a player as a ward lists them
		/// </summary>
		/// <param name="id">The player's ID</param>
		/// <param name="name">The player's name</param>
		/// <returns>The player, by ID and name</returns>
		private static KeyValuePair<long, string> Entry(long id, string name)
		{
			return(new KeyValuePair<long, string>(id, name));
		}

		/// <summary>
		/// Checks that the players of the wards around it are added after those the ward already lets in, each once,
		/// leaving out the builder and any without an ID
		/// </summary>
		[Fact]
		public void AddsEachNearbyPlayerOnceWithoutTheBuilder()
		{
			List<KeyValuePair<long, string>> permitted = new List<KeyValuePair<long, string>> { Entry(4L, "Sigrid") };
			List<KeyValuePair<long, string>> nearby = new List<KeyValuePair<long, string>> { Entry(2L, "Astrid"), Entry(1L, "Builder"), Entry(3L, "Bjorn"), Entry(0L, ""), Entry(2L, "Astrid"), Entry(4L, "Sigrid") };
			List<KeyValuePair<long, string>> merged = WardAccess.Merge(1L, permitted, nearby);
			Assert.Equal(new List<KeyValuePair<long, string>> { Entry(4L, "Sigrid"), Entry(2L, "Astrid"), Entry(3L, "Bjorn") }, merged);
		}

		/// <summary>
		/// Checks that a ward with no wards around it keeps letting in only those it already does
		/// </summary>
		[Fact]
		public void KeepsThePermittedWithNoWardsAround()
		{
			List<KeyValuePair<long, string>> permitted = new List<KeyValuePair<long, string>> { Entry(4L, "Sigrid") };
			Assert.Equal(permitted, WardAccess.Merge(1L, permitted, new List<KeyValuePair<long, string>>()));
		}
	}
}
