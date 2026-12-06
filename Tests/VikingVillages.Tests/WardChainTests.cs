using System.Collections.Generic;
using Kriona.Areas;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which Viking wards a player reaches, each extending the area their game runs
	/// </summary>
	public class WardChainTests
	{
		/// <summary>
		/// The area around a player or ward in these tests - within 100 meters of it
		/// </summary>
		/// <param name="from">The player or ward</param>
		/// <param name="point">The point</param>
		/// <returns>True when the point is in its area</returns>
		private static bool Within100(Vector3 from, Vector3 point)
		{
			return(Vector3.Distance(from, point) < 100f);
		}

		/// <summary>
		/// Finds the wards reached from the world's middle, at most 300 meters out
		/// </summary>
		/// <param name="wards">Where the wards are</param>
		/// <returns>Where the wards reached are</returns>
		private static List<Vector3> Reached(params Vector3[] wards)
		{
			return(AreaChain.Reached(Vector3.zero, new List<Vector3>(wards), 300f, Within100));
		}

		[Fact]
		public void NoWardsReachNothing()
		{
			Assert.Empty(Reached());
		}

		[Fact]
		public void AWardInThePlayersAreaIsReached()
		{
			Assert.Equal(new List<Vector3> { new Vector3(80f, 0f, 0f) }, Reached(new Vector3(80f, 0f, 0f)));
		}

		[Fact]
		public void AWardOutOfEveryAreaIsntReached()
		{
			Assert.Empty(Reached(new Vector3(150f, 0f, 0f)));
		}

		[Fact]
		public void WardsReachTheWardsInTheirAreas()
		{
			// The second is only in the first's area, and the third only in the second's
			List<Vector3> reached = Reached(new Vector3(240f, 0f, 0f), new Vector3(160f, 0f, 0f), new Vector3(80f, 0f, 0f));
			Assert.Equal(new List<Vector3> { new Vector3(80f, 0f, 0f), new Vector3(160f, 0f, 0f), new Vector3(240f, 0f, 0f) }, reached);
		}

		[Fact]
		public void AChainStopsAtTheMostReach()
		{
			// The fourth is past 300 meters, so it isn't reached, and neither is the fifth, only in its area
			List<Vector3> reached = Reached(new Vector3(80f, 0f, 0f), new Vector3(160f, 0f, 0f), new Vector3(240f, 0f, 0f), new Vector3(320f, 0f, 0f), new Vector3(320f, 0f, 80f));
			Assert.Equal(3, reached.Count);
			Assert.DoesNotContain(new Vector3(320f, 0f, 0f), reached);
		}

		[Fact]
		public void HeightDoesntCountTowardTheMostReach()
		{
			List<Vector3> wards = new List<Vector3> { new Vector3(0f, 500f, 0f) };
			Assert.Single(AreaChain.Reached(Vector3.zero, wards, 300f, (Vector3 from, Vector3 point) => true));
		}

		[Fact]
		public void AGroupIsReachedWhole()
		{
			// The second is out of every area, but in the first's group, and the third is in the second's area
			List<Vector3> wards = new List<Vector3> { new Vector3(80f, 0f, 0f), new Vector3(250f, 0f, 0f), new Vector3(290f, 0f, 0f) };
			List<int> groups = new List<int> { 0, 0, -1 };
			List<Vector3> reached = AreaChain.Reached(Vector3.zero, wards, 300f, Within100, groups);
			Assert.Equal(wards, reached);
		}

		[Fact]
		public void AnUnreachedGroupStaysOut()
		{
			// The first is reached alone, and the group of the other two is out of every area
			List<Vector3> wards = new List<Vector3> { new Vector3(80f, 0f, 0f), new Vector3(200f, 0f, 0f), new Vector3(250f, 0f, 0f) };
			List<int> groups = new List<int> { -1, 3, 3 };
			Assert.Equal(new List<Vector3> { new Vector3(80f, 0f, 0f) }, AreaChain.Reached(Vector3.zero, wards, 300f, Within100, groups));
		}

		[Fact]
		public void OnlyTheGroupsReachedAreNoted()
		{
			// The first is reached alone, the second brings its group, and the group of the last is out of every area
			List<Vector3> wards = new List<Vector3> { new Vector3(80f, 0f, 0f), new Vector3(-80f, 0f, 0f), new Vector3(-250f, 0f, 0f), new Vector3(250f, 0f, 0f) };
			List<int> groups = new List<int> { -1, 1, 1, 2 };
			HashSet<int> groupsReached = new HashSet<int>();
			AreaChain.Reached(Vector3.zero, wards, 300f, Within100, groups, groupsReached);
			Assert.Equal(new HashSet<int> { 1 }, groupsReached);
		}

		/// <summary>
		/// Checks that the wards of a group started with are reached wherever they are, first, and reach the wards in
		/// their areas, with the group noted
		/// </summary>
		[Fact]
		public void StartGroupsAreReachedFirst()
		{
			List<Vector3> wards = new List<Vector3> { new Vector3(80f, 0f, 0f), new Vector3(250f, 0f, 0f), new Vector3(330f, 0f, 0f) };
			List<int> groups = new List<int> { -1, 3, -1 };
			HashSet<int> groupsReached = new HashSet<int>();
			List<Vector3> reached = AreaChain.Reached(Vector3.zero, wards, 400f, Within100, groups, groupsReached, new HashSet<int> { 3 });
			// The player's area is looked through before the start group's
			Assert.Equal(new List<Vector3> { new Vector3(250f, 0f, 0f), new Vector3(80f, 0f, 0f), new Vector3(330f, 0f, 0f) }, reached);
			Assert.Equal(new HashSet<int> { 3 }, groupsReached);
		}

		[Fact]
		public void ListsAreTheSameOnlyInTheSameOrder()
		{
			List<Vector3> a = new List<Vector3> { Vector3.zero, Vector3.one };
			Assert.True(AreaChain.Same(a, new List<Vector3> { Vector3.zero, Vector3.one }));
			Assert.False(AreaChain.Same(a, new List<Vector3> { Vector3.one, Vector3.zero }));
			Assert.False(AreaChain.Same(a, new List<Vector3> { Vector3.zero }));
		}
	}
}
