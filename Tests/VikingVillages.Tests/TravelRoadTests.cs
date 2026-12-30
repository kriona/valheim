using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a viking's road - how long the rest of it takes on foot, by sea and through portals, and how it's written
	/// </summary>
	public class TravelRoadTests
	{
		/// <summary>
		/// Makes a road of 50 m on foot, 40 m by sea and 10 m on foot
		/// </summary>
		/// <returns>The road</returns>
		private static TravelRoad Mixed()
		{
			TravelRoad road = new TravelRoad();
			road.Add(Vector3.zero, false);
			road.Add(new Vector3(50f, 0f, 0f), false);
			road.Add(new Vector3(50f, 0f, 40f), true);
			road.Add(new Vector3(60f, 0f, 40f), false);
			return(road);
		}

		[Fact]
		public void OnlySeaLegsCountTowardSeaMeters()
		{
			Assert.Equal(40f, Mixed().SeaMeters(), 3);
			Assert.Equal(0f, new TravelRoad().SeaMeters());
		}

		[Fact]
		public void SecondsTakeEachLegAtItsSpeed()
		{
			TravelRoad road = Mixed();
			Assert.Equal(50f / TravelTime.Speed + 40f / 8f + 10f / TravelTime.Speed, road.TotalSeconds(8f), 3);
			// From 20 m along the first leg
			Assert.Equal(30f / TravelTime.Speed + 40f / 8f + 10f / TravelTime.Speed, road.Seconds(1, new Vector3(20f, 3f, 0f), 8f), 3);
			Assert.Equal(0f, road.Seconds(4, Vector3.zero, 8f), 3);
		}

		[Fact]
		public void MetersCountEveryLegAlike()
		{
			Assert.Equal(100f, Mixed().Meters(0, Vector3.zero), 3);
			Assert.Equal(50f, Mixed().Meters(2, new Vector3(50f, 0f, 0f)), 3);
		}

		[Fact]
		public void TheFirstWaypointIsNeverASeaLeg()
		{
			TravelRoad road = new TravelRoad();
			road.Add(Vector3.zero, true);
			Assert.False(road.SeaLeg(0));
			Assert.True(Mixed().SeaLeg(2));
			Assert.False(Mixed().SeaLeg(3));
			Assert.False(Mixed().SeaLeg(9));
		}

		[Fact]
		public void ApproachIsTheWaypointBeforeTheEnd()
		{
			Assert.Equal(new Vector3(50f, 0f, 40f), Mixed().Approach());
			Assert.Equal(Vector3.zero, new TravelRoad().Approach());
		}

		[Fact]
		public void RoadSurvivesBeingWrittenAndRead()
		{
			TravelRoad road = Mixed();
			TravelRoad read = TravelRoad.Decode(road.Encode());
			Assert.Equal(road.Points, read.Points);
			Assert.Equal(road.Legs, read.Legs);
			Assert.Equal(0, TravelRoad.Decode(new byte[] { 1, 2 }).Count);
			Assert.Equal(0, TravelRoad.Decode(null).Count);
			Assert.Equal(0, TravelRoad.Decode(new byte[0]).Count);
		}

		/// <summary>
		/// Makes a road of 20 m on foot to a portal, through it to a spot 5000 m away, and 30 m on foot from there
		/// </summary>
		/// <returns>The road</returns>
		private static TravelRoad ThroughPortal()
		{
			TravelRoad road = new TravelRoad();
			road.Add(Vector3.zero, TravelLeg.Foot);
			road.Add(new Vector3(20f, 0f, 0f), TravelLeg.Foot);
			road.Add(new Vector3(5020f, 0f, 0f), TravelLeg.Portal);
			road.Add(new Vector3(5050f, 0f, 0f), TravelLeg.Foot);
			return(road);
		}

		[Fact]
		public void APortalTakesItsOwnTimeAndCoversNoGround()
		{
			TravelRoad road = ThroughPortal();
			Assert.Equal(20f / TravelTime.Speed + TravelTime.PortalSeconds + 30f / TravelTime.Speed, road.TotalSeconds(8f), 3);
			Assert.Equal(50f, road.Meters(0, Vector3.zero), 3);
			// Standing at the portal, about to step in
			Assert.Equal(TravelTime.PortalSeconds + 30f / TravelTime.Speed, road.Seconds(2, new Vector3(20f, 0f, 0f), 8f), 3);
			Assert.Equal(30f, road.Meters(2, new Vector3(20f, 0f, 0f)), 3);
		}

		[Fact]
		public void PortalLegsAreToldApart()
		{
			TravelRoad road = ThroughPortal();
			Assert.True(road.PortalLeg(2));
			Assert.False(road.PortalLeg(1));
			Assert.False(road.SeaLeg(2));
			Assert.Equal(1, road.PortalCount());
			Assert.Equal(0, Mixed().PortalCount());
			Assert.Equal(TravelLeg.Foot, road.LegTo(9));
		}

		[Fact]
		public void PortalRoadSurvivesBeingWrittenAndRead()
		{
			TravelRoad road = ThroughPortal();
			TravelRoad read = TravelRoad.Decode(road.Encode());
			Assert.Equal(road.Points, read.Points);
			Assert.Equal(road.Legs, read.Legs);
		}

		/// <summary>
		/// Makes a road of 100 m on foot out of the Mistlands, 100 m on foot half in them, 200 m on foot in them and 80 m
		/// by sea along them
		/// </summary>
		/// <param name="hooks">Whether every viking on it has a grappling hook</param>
		/// <returns>The road</returns>
		private static TravelRoad IntoTheMist(bool hooks)
		{
			TravelRoad road = new TravelRoad { Hooks = hooks };
			road.Add(Vector3.zero, TravelLeg.Foot);
			road.Add(new Vector3(100f, 0f, 0f), TravelLeg.Foot);
			road.Add(new Vector3(200f, 0f, 0f), TravelLeg.Foot, 0.5f);
			road.Add(new Vector3(400f, 0f, 0f), TravelLeg.Foot, 1f);
			road.Add(new Vector3(480f, 0f, 0f), TravelLeg.Sea, 1f);
			return(road);
		}

		/// <summary>
		/// Checks that the Mistlands slow a road only for as much of it as is on foot there, and less with hooks, which
		/// save what TravelTime.HookSeconds says
		/// </summary>
		[Fact]
		public void TheMistlandsSlowARoadOnFoot()
		{
			TravelRoad road = IntoTheMist(false);
			Assert.Equal(250f, road.MistMeters(), 3);
			Assert.Equal((150f + 250f * TravelTime.MistPace) / TravelTime.Speed + 80f / 8f, road.TotalSeconds(8f), 3);
			TravelRoad hooked = IntoTheMist(true);
			Assert.Equal((150f + 250f * TravelTime.HookPace) / TravelTime.Speed + 80f / 8f, hooked.TotalSeconds(8f), 3);
			Assert.Equal(TravelTime.HookSeconds(250f), road.TotalSeconds(8f) - hooked.TotalSeconds(8f), 3);
		}

		[Fact]
		public void MistlandsRoadSurvivesBeingWrittenAndRead()
		{
			TravelRoad road = IntoTheMist(true);
			TravelRoad read = TravelRoad.Decode(road.Encode());
			Assert.True(read.Hooks);
			Assert.Equal(road.Mist, read.Mist);
			Assert.Equal(road.TotalSeconds(8f), read.TotalSeconds(8f), 3);
		}
	}
}
