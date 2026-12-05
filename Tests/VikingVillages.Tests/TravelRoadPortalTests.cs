using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests finding the portal a road starts through and the time up to it (see TravelRoad.StartPortal)
	/// </summary>
	public class TravelRoadPortalTests
	{
		/// <summary>
		/// Checks that a road walking to a portal starts through it, the waypoint before standing in front of it
		/// </summary>
		[Fact]
		public void FindsAPortalWalkedTo()
		{
			TravelRoad road = new TravelRoad();
			road.Add(new Vector3(0f, 0f, 0f), TravelLeg.Foot);
			road.Add(new Vector3(10f, 0f, 0f), TravelLeg.Foot);
			road.Add(new Vector3(500f, 0f, 500f), TravelLeg.Portal);
			road.Add(new Vector3(600f, 0f, 500f), TravelLeg.Foot);
			Assert.Equal(2, road.StartPortal());
			Assert.Equal(new Vector3(10f, 0f, 0f), road.Points[road.StartPortal() - 1]);
			Assert.Equal(TravelTime.Seconds(10f) + TravelTime.PortalSeconds, road.SecondsTo(2, 5f), 3);
		}

		/// <summary>
		/// Checks that a road taking to the sea before a portal, or going through none, starts through no portal
		/// </summary>
		[Fact]
		public void LeavesOutRoadsNotStartingThroughOne()
		{
			TravelRoad sea = new TravelRoad();
			sea.Add(new Vector3(0f, 0f, 0f), TravelLeg.Foot);
			sea.Add(new Vector3(100f, 0f, 0f), TravelLeg.Sea);
			sea.Add(new Vector3(900f, 0f, 0f), TravelLeg.Portal);
			Assert.Equal(-1, sea.StartPortal());
			TravelRoad foot = new TravelRoad();
			foot.Add(new Vector3(0f, 0f, 0f), TravelLeg.Foot);
			foot.Add(new Vector3(100f, 0f, 0f), TravelLeg.Foot);
			Assert.Equal(-1, foot.StartPortal());
			Assert.Equal(-1, new TravelRoad().StartPortal());
		}
	}
}
