using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a boat sails between its berth in a harbor and open water (see HarborSail)
	/// </summary>
	public class HarborSailTests
	{
		/// <summary>
		/// How long a step of a sailed boat is, in seconds, and how fast its speed and its turning change, as
		/// VikingBoat.Push changes them
		/// </summary>
		private const float Tick = 0.02f;
		private const float Brake = 3f;
		private const float TurnBrake = 0.5f * Mathf.Rad2Deg;

		/// <summary>
		/// Gives the water a boat needs, out from the deck by x and along it either way by y, in meters
		/// </summary>
		/// <param name="text">A sign's text</param>
		/// <returns>The water, or null when it names no boat</returns>
		private static Vector2? Room(string text)
		{
			return((text == "Karve") ? new Vector2(9f, 5f) : ((text == "Longship") ? new Vector2(10f, 11.5f) : ((text == "Drakkar") ? new Vector2(16f, 18f) : (Vector2?)null)));
		}

		/// <summary>
		/// Plans how a berth's boat sails, as wide as the water it needs leaves it
		/// </summary>
		/// <param name="layout">The harbor</param>
		/// <param name="lanes">Its lanes</param>
		/// <param name="berth">The berth's number</param>
		/// <returns>The way, or null</returns>
		private static HarborSail Sail(HarborTryLayout layout, HarborLanes lanes, int berth)
		{
			HarborTryLayout.Berth at = layout.Berths[berth];
			Vector2 room = Room(at.Boat).Value;
			float halfBeam = (room.x - VillageDocks.Gap) / 2f;
			Vector3 middle = at.Edge + at.Outward * (VillageDocks.Gap + halfBeam);
			return(lanes.Sail(berth, new HarborSail.Pose { At = new Vector2(middle.x, middle.z), Yaw = HarborSail.YawOf(new Vector2(at.Bow.x, at.Bow.z)) }, new Vector2(at.Outward.x, at.Outward.z), halfBeam, room.y));
		}

		/// <summary>
		/// Sails a boat along a way, checking that it keeps to it
		/// </summary>
		/// <param name="way">The way</param>
		/// <param name="boat">Where the boat starts, changed to where it ends up</param>
		/// <returns>How long it took, in seconds</returns>
		private static float Follow(List<HarborSail.Pose> way, ref HarborSail.Pose boat)
		{
			int next = HarborSail.Nearest(way, boat);
			Vector2 speed = Vector2.zero;
			float spin = 0f;
			for (int i = 0; i < 50000; i++)
			{
				if (HarborSail.Follow(way, boat, ref next, out Vector2 velocity, out float turn))
				{
					return(i * Tick);
				}
				speed = Vector2.MoveTowards(speed, velocity, Brake * Tick);
				spin = Mathf.MoveTowards(spin, turn, TurnBrake * Tick);
				boat.At += speed * Tick;
				boat.Yaw += spin * Tick;
				HarborSail.Pose near = way[HarborSail.Nearest(way, boat)];
				Assert.True(Vector2.Distance(near.At, boat.At) < 1f, "off its way by " + Vector2.Distance(near.At, boat.At) + " m at place " + next + " of " + way.Count);
				Assert.True(Mathf.Abs(Mathf.DeltaAngle(near.Yaw, boat.Yaw)) < 15f, "facing " + Mathf.DeltaAngle(near.Yaw, boat.Yaw) + " degrees off at place " + next + " of " + way.Count);
			}
			Assert.Fail("never got past place " + next + " of " + way.Count);
			return(0f);
		}

		/// <summary>
		/// Checks that every boat of the harbor vv_tryharbor builds sails out of its berth and back in to it
		/// </summary>
		[Fact]
		public void EveryBoatSailsOutAndIn()
		{
			HarborTryLayout layout = HarborTryCommandTests.Harbor(out List<HarborPlot> _, out HarborBridges _);
			HarborLanes lanes = layout.Lanes(Room, (Vector3 spot) => true);
			layout.PointBows(lanes);
			Assert.Equal(13, layout.Berths.Count);
			for (int i = 0; i < layout.Berths.Count; i++)
			{
				HarborSail sail = Sail(layout, lanes, i);
				Assert.True(sail != null, "the " + layout.Berths[i].Boat + " of berth " + i + " has no room to sail");
				HarborSail.Pose home = sail.Poses[0];
				HarborSail.Pose boat = home;
				Assert.InRange(Follow(sail.Out(), ref boat), 1f, 240f);
				boat.Yaw += 180f;
				Assert.InRange(Follow(sail.In(), ref boat), 1f, 300f);
				Assert.InRange(Vector2.Distance(home.At, boat.At), 0f, 0.7f);
				Assert.InRange(Mathf.Abs(Mathf.DeltaAngle(home.Yaw, boat.Yaw)), 0f, 9f);
			}
		}

		/// <summary>
		/// Checks that a boat doesn't sail where only its middle has deep water, and that lanes ending in water that never
		/// reaches the sea are told apart
		/// </summary>
		[Fact]
		public void KeepsItsWholeHullOverDeepWaterThatReachesTheSea()
		{
			HarborTryLayout layout = HarborTryCommandTests.Harbor(out List<HarborPlot> _, out HarborBridges _);
			HarborLanes open = layout.Lanes(Room, (Vector3 spot) => true);
			Assert.True(open.EndAtSea((Vector2 at) => true));
			Assert.False(open.EndAtSea((Vector2 at) => false));
			layout.PointBows(open);
			HarborSail sail = Sail(layout, open, 0);
			Vector2 last = sail.Poses[sail.Poses.Count - 1].At;
			// A shoal beside the end of the lane, under the hull's side but not its middle
			HarborLanes shoal = layout.Lanes(Room, (Vector3 spot) => Mathf.Abs(spot.x - last.x) < 2f || Vector2.Distance(new Vector2(spot.x, spot.z), last) > 12f);
			HarborSail around = Sail(layout, shoal, 0);
			Assert.True(around == null || Vector2.Distance(around.Poses[around.Poses.Count - 1].At, last) > 2f);
		}

		/// <summary>
		/// Checks that a boat takes a corner of its lane with its bow and stern on it, and turns around at the nearest
		/// place with room for it
		/// </summary>
		[Fact]
		public void TakesCornersAndTurnsWhereThereIsRoom()
		{
			List<Vector2> lane = new List<Vector2> { Vector2.zero, new Vector2(0f, 40f), new Vector2(60f, 40f) };
			// Turning across the channel, its ends would touch the banks, up to 45 meters east
			bool Clear(HarborSail.Pose pose) => pose.At.x > 45f || Mathf.Abs(HarborSail.Forward(pose.Yaw).x) < 0.3f || pose.At.y > 28f && HarborSail.Forward(pose.Yaw).y > -0.3f && HarborSail.Forward(pose.Yaw).x > 0f;
			HarborSail sail = HarborSail.Plan(lane, new HarborSail.Pose { At = Vector2.zero, Yaw = 0f }, Vector2.right, 10f, Clear);
			Assert.NotNull(sail);
			Assert.All(sail.Poses, (HarborSail.Pose pose) => Assert.True(Clear(pose)));
			Assert.InRange(sail.Poses[sail.TurnAt].At.x, 45f, 47f);
			Assert.Contains(sail.Poses, (HarborSail.Pose pose) => pose.At.x > 1f && pose.At.y < 39f);
			HarborSail.Pose last = sail.Poses[sail.Poses.Count - 1];
			Assert.Equal(90f, last.Yaw, 1);
			List<HarborSail.Pose> way = sail.In();
			Assert.Equal(sail.Poses[0].At, way[way.Count - 1].At);
			Assert.Equal(0f, Mathf.DeltaAngle(sail.Poses[0].Yaw, way[way.Count - 1].Yaw), 2);
		}

		/// <summary>
		/// Checks that a boat with no room to leave its berth has no way
		/// </summary>
		[Fact]
		public void HasNoWayWithoutRoom()
		{
			List<Vector2> lane = new List<Vector2> { Vector2.zero, new Vector2(0f, 40f) };
			Assert.Null(HarborSail.Plan(lane, new HarborSail.Pose(), Vector2.right, 5f, (HarborSail.Pose pose) => pose.At.y < 20f || pose.At.y > 25f));
		}

		/// <summary>
		/// Checks that a way survives being written and read, and turned to where its harbor stands
		/// </summary>
		[Fact]
		public void SurvivesBeingWrittenAndPlaced()
		{
			HarborSail sail = HarborSail.Plan(new List<Vector2> { Vector2.zero, new Vector2(0f, 20f) }, new HarborSail.Pose { Yaw = 90f }, Vector2.up, 5f, (HarborSail.Pose pose) => true);
			HarborSail read = HarborSail.Decode(sail.Encode());
			Assert.Equal(sail.Poses, read.Poses);
			Assert.Equal(sail.TurnAt, read.TurnAt);
			Assert.Null(HarborSail.Decode(null));
			// A quarter turn to the right
			HarborSail placed = read.Placed(new Vector3(100f, 30f, 50f), new Quaternion(0f, Mathf.Sqrt(0.5f), 0f, Mathf.Sqrt(0.5f)));
			HarborSail.Pose last = placed.Poses[placed.Poses.Count - 1];
			Assert.Equal(120f, last.At.x, 2);
			Assert.Equal(50f, last.At.y, 2);
			Assert.Equal(0f, Mathf.DeltaAngle(90f, last.Yaw), 2);
			Assert.Equal(0f, Mathf.DeltaAngle(180f, placed.Poses[0].Yaw), 2);
		}

		/// <summary>
		/// Checks which ways two boats can't sail at once
		/// </summary>
		[Fact]
		public void KnowsWaysThatMeet()
		{
			HarborSail At(float x) => HarborSail.Plan(new List<Vector2> { new Vector2(x, 0f), new Vector2(x, 20f) }, new HarborSail.Pose { At = new Vector2(x, 0f) }, Vector2.right, 5f, (HarborSail.Pose pose) => true);
			Assert.True(At(0f).Meets(At(8f), 10f));
			Assert.False(At(0f).Meets(At(12f), 10f));
		}
	}
}
