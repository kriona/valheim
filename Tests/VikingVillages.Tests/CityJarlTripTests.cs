using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the note of what a city's Jarl is bringing to its buildings (see CityJarlTrip)
	/// </summary>
	public class CityJarlTripTests
	{
		/// <summary>
		/// Makes the deliveries of a trip to two chests
		/// </summary>
		/// <returns>The deliveries</returns>
		private static List<CityJarlTrip.Stop> Stops()
		{
			return(new List<CityJarlTrip.Stop>
			{
				new CityJarlTrip.Stop { At = new Vector3(10.5f, 32f, -4.25f), Item = "Bread", Count = 12 },
				new CityJarlTrip.Stop { At = new Vector3(40f, 31f, 8f), Item = "LoxPie", Count = 5 }
			});
		}

		/// <summary>
		/// Checks that a trip reads back as written
		/// </summary>
		[Fact]
		public void ReadsBackAsWritten()
		{
			CityJarlTrip.Trip read = CityJarlTrip.Read(CityJarlTrip.Write(new CityJarlTrip.Trip { Until = 1234L, Stops = Stops() }));
			Assert.Equal(1234L, read.Until);
			Assert.Equal(Stops(), read.Stops);
		}

		/// <summary>
		/// Checks that a trip with nothing left is written as no bytes, and that none, no bytes and broken bytes read as
		/// no deliveries
		/// </summary>
		[Fact]
		public void ReadsNothingFromNoneOrBrokenBytes()
		{
			Assert.Empty(CityJarlTrip.Write(new CityJarlTrip.Trip { Until = 1234L }));
			Assert.Empty(CityJarlTrip.Read(null).Stops);
			Assert.Empty(CityJarlTrip.Read(new byte[0]).Stops);
			byte[] whole = CityJarlTrip.Write(new CityJarlTrip.Trip { Until = 1234L, Stops = Stops() });
			byte[] cut = new byte[whole.Length - 6];
			System.Array.Copy(whole, cut, cut.Length);
			Assert.Empty(CityJarlTrip.Read(cut).Stops);
		}

		/// <summary>
		/// Checks that a note counts until it runs out
		/// </summary>
		/// <param name="now">The world time</param>
		/// <param name="count">How many deliveries count then</param>
		[Theory]
		[InlineData(100L, 2)]
		[InlineData(199L, 2)]
		[InlineData(200L, 0)]
		[InlineData(500L, 0)]
		public void RunsOut(long now, int count)
		{
			Assert.Equal(count, CityJarlTrip.Bringing(new CityJarlTrip.Trip { Until = 200L, Stops = Stops() }, now).Count);
		}

		/// <summary>
		/// Checks that an unchanged trip is written again only once its note is past half its time, run out or not
		/// </summary>
		/// <param name="now">The world time</param>
		/// <param name="expected">Whether it's written</param>
		[Theory]
		[InlineData(100L, false)]
		[InlineData(149L, false)]
		[InlineData(151L, true)]
		[InlineData(300L, true)]
		public void RenewsPastHalf(long now, bool expected)
		{
			Assert.Equal(expected, CityJarlTrip.Rewrites(new CityJarlTrip.Trip { Until = 200L, Stops = Stops() }, Stops(), now, 100L));
		}

		/// <summary>
		/// Checks that a trip is written at once as it starts, as a chest gets its delivery, as a count changes and as it
		/// ends, and that having no trip writes nothing while none is noted
		/// </summary>
		[Fact]
		public void WritesEachChangeAtOnce()
		{
			CityJarlTrip.Trip none = new CityJarlTrip.Trip();
			CityJarlTrip.Trip noted = new CityJarlTrip.Trip { Until = 200L, Stops = Stops() };
			List<CityJarlTrip.Stop> delivered = Stops();
			delivered.RemoveAt(0);
			List<CityJarlTrip.Stop> fewer = Stops();
			fewer[1] = new CityJarlTrip.Stop { At = fewer[1].At, Item = fewer[1].Item, Count = 4 };
			Assert.True(CityJarlTrip.Rewrites(none, Stops(), 100L, 100L));
			Assert.True(CityJarlTrip.Rewrites(noted, delivered, 100L, 100L));
			Assert.True(CityJarlTrip.Rewrites(noted, fewer, 100L, 100L));
			Assert.True(CityJarlTrip.Rewrites(noted, new List<CityJarlTrip.Stop>(), 100L, 100L));
			Assert.False(CityJarlTrip.Rewrites(none, new List<CityJarlTrip.Stop>(), 100L, 100L));
		}

		/// <summary>
		/// Checks that a remembered trip is over once another game cleared its note or noted another trip, and goes on
		/// while the note still holds any of its deliveries, even one that has run out
		/// </summary>
		[Fact]
		public void KnowsATripTakenOver()
		{
			CityJarlTrip.Trip noted = new CityJarlTrip.Trip { Until = 1L, Stops = Stops() };
			List<CityJarlTrip.Stop> left = Stops();
			left.RemoveAt(0);
			CityJarlTrip.Trip other = new CityJarlTrip.Trip { Until = 200L };
			other.Stops.Add(new CityJarlTrip.Stop { At = left[0].At, Item = "Bread", Count = 5 });
			Assert.False(CityJarlTrip.TakenOver(noted, left));
			Assert.True(CityJarlTrip.TakenOver(new CityJarlTrip.Trip(), left));
			Assert.True(CityJarlTrip.TakenOver(other, left));
			Assert.False(CityJarlTrip.TakenOver(other, new List<CityJarlTrip.Stop>()));
		}

		/// <summary>
		/// Checks that a delivery goes to the chest at its place and not to one beside it
		/// </summary>
		[Fact]
		public void FindsItsChestByPlace()
		{
			CityJarlTrip.Stop stop = Stops()[0];
			Assert.True(CityJarlTrip.GoesTo(stop, stop.At + new Vector3(0.01f, 0f, 0f)));
			Assert.False(CityJarlTrip.GoesTo(stop, stop.At + new Vector3(1f, 0f, 0f)));
		}
	}
}
