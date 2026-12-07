using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests who sits where in the Jarl's house while a Dvergr envoy's mages keep with the Jarl
	/// </summary>
	public class EnvoySeatingTests
	{
		/// <summary>
		/// Makes a seat
		/// </summary>
		/// <param name="x">Where it is across the house</param>
		/// <param name="z">Where it is along the house</param>
		/// <param name="facingZ">1 facing along the house, -1 facing back</param>
		/// <param name="throne">Whether it's a throne</param>
		/// <returns>The seat</returns>
		private static EnvoySeating.Seat Seat(float x, float z, float facingZ, bool throne)
		{
			return(new EnvoySeating.Seat { At = new Vector2(x, z), Facing = new Vector2(0f, facingZ), Throne = throne });
		}

		/// <summary>
		/// Lists the Plains Jarl's house's seats - a throne with a chair each side, facing three chairs across the hall
		/// </summary>
		/// <returns>The seats, in the order they're listed in</returns>
		private static List<EnvoySeating.Seat> PlainsHall()
		{
			return(new List<EnvoySeating.Seat>
			{
				Seat(6.10f, 6.38f, 1f, false),
				Seat(6.35f, 9.45f, -1f, false),
				Seat(7.95f, 6.25f, 1f, true),
				Seat(7.91f, 9.40f, -1f, false),
				Seat(9.55f, 9.38f, -1f, false),
				Seat(9.85f, 6.53f, 1f, false)
			});
		}

		[Fact]
		public void SeatsTheHallAroundTheThrone()
		{
			int[] plan = EnvoySeating.Assign(PlainsHall(), new Vector2(8f, 8f));
			Assert.Equal(2, plan[(int)EnvoySeating.Guest.Jarl]);
			Assert.Equal(3, plan[(int)EnvoySeating.Guest.Ambassador]);
			Assert.Equal(1, plan[(int)EnvoySeating.Guest.Second]);
			Assert.Equal(0, plan[(int)EnvoySeating.Guest.Spouse]);
		}

		[Fact]
		public void TheJarlTakesTheSeatNearestTheMiddleWithoutAThrone()
		{
			List<EnvoySeating.Seat> seats = new List<EnvoySeating.Seat>
			{
				Seat(0f, 0f, 1f, false),
				Seat(5f, 0f, 1f, false),
				Seat(5f, 3f, -1f, false)
			};
			int[] plan = EnvoySeating.Assign(seats, new Vector2(5f, 1f));
			Assert.Equal(1, plan[(int)EnvoySeating.Guest.Jarl]);
			Assert.Equal(2, plan[(int)EnvoySeating.Guest.Ambassador]);
			Assert.Equal(0, plan[(int)EnvoySeating.Guest.Second]);
			Assert.Equal(-1, plan[(int)EnvoySeating.Guest.Spouse]);
		}

		[Fact]
		public void NoSeatsLeavesEveryoneStanding()
		{
			int[] plan = EnvoySeating.Assign(new List<EnvoySeating.Seat>(), Vector2.zero);
			Assert.All(plan, (int seat) => Assert.Equal(-1, seat));
		}
	}
}
