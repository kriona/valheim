using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of a city's hub portals are still to be joined, when one the server found no village for is asked about
	/// again, and which portals' far ends the city's quests look around
	/// </summary>
	public class CityHubTests
	{
		/// <summary>
		/// Checks that every portal whose bit isn't set is listed, in order, and none past the hub's portals
		/// </summary>
		/// <param name="done">The bits of the portals joined</param>
		/// <param name="count">How many portals the hub has</param>
		/// <param name="expected">The portals still to be joined</param>
		[Theory]
		[InlineData(0, 4, new[] { 0, 1, 2, 3 })]
		[InlineData(0b0101, 4, new[] { 1, 3 })]
		[InlineData(0b1111, 4, new int[0])]
		[InlineData(0b0001, 2, new[] { 1 })]
		[InlineData(0, 0, new int[0])]
		public void ListsThePortalsNotJoined(int done, int count, int[] expected)
		{
			Assert.Equal(expected, CityHub.Unjoined(done, count));
		}

		/// <summary>
		/// Checks that a portal never turned down is asked about at once
		/// </summary>
		[Fact]
		public void AsksAtOnceBeforeAnyFailure()
		{
			Assert.True(CityHub.AsksAgain(0, 0f, 0f));
			Assert.True(CityHub.AsksAgain(0, 500f, 100f));
		}

		/// <summary>
		/// Checks that a portal the server found no village for waits until its retry time before it's asked about again
		/// </summary>
		[Fact]
		public void WaitsUntilTheRetryTime()
		{
			float due = 100f + CityHub.RetryDelay;
			Assert.False(CityHub.AsksAgain(1, due, 100f));
			Assert.False(CityHub.AsksAgain(1, due, due - 1f));
			Assert.True(CityHub.AsksAgain(1, due, due));
			Assert.True(CityHub.AsksAgain(CityHub.MaxTries - 1, due, due + 1f));
		}

		/// <summary>
		/// Checks that a portal is given up on once the server found no village for it MaxTries times
		/// </summary>
		[Fact]
		public void GivesUpAfterMaxTries()
		{
			Assert.False(CityHub.AsksAgain(CityHub.MaxTries, 0f, 10000f));
			Assert.False(CityHub.AsksAgain(CityHub.MaxTries + 1, 0f, 10000f));
		}

		/// <summary>
		/// Checks that quests look past the hub's portals first, then the nearest others, leaving out those leading back to
		/// the city or beside one picked already, up to MostFarEnds
		/// </summary>
		[Fact]
		public void PicksTheHubsFarEndsFirst()
		{
			List<TravelRoute.Portal> portals = new List<TravelRoute.Portal>
			{
				PortalTo(5f, 1000f),
				PortalTo(8f, 50f),
				PortalTo(40f, 2000f),
				PortalTo(20f, 2000f + CityHub.FarEndsApart / 2f)
			};
			List<Vector3> hub = new List<Vector3> { new Vector3(41f, 0f, 0f) };
			Assert.Equal(new[] { 2000f, 1000f }, CityHub.PickFarEnds(portals, hub, Vector3.zero).ConvertAll((CityHub.FarEnd end) => end.Exit.x));
			List<TravelRoute.Portal> many = new List<TravelRoute.Portal>();
			for (int i = 0; i < CityHub.MostFarEnds + 3; i++)
			{
				many.Add(PortalTo(i, 1000f * (i + 1)));
			}
			Assert.Equal(CityHub.MostFarEnds, CityHub.PickFarEnds(many, hub, Vector3.zero).Count);
		}

		/// <summary>
		/// Makes a portal along the x axis
		/// </summary>
		/// <param name="entry">The x of the spot in front of it</param>
		/// <param name="exit">The x of the spot it leads to</param>
		/// <returns>The portal</returns>
		private static TravelRoute.Portal PortalTo(float entry, float exit)
		{
			return(new TravelRoute.Portal { Entry = new Vector3(entry, 0f, 0f), Exit = new Vector3(exit, 0f, 0f) });
		}
	}
}
