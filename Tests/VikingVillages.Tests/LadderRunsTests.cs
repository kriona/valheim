using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the runs of ladders the vikings climb, where the way up each starts and ends, and how a path over one is
	/// kept whole
	/// </summary>
	public class LadderRunsTests
	{
		/// <summary>
		/// Makes a wooden stepladder standing at a spot, not turned - its foot a meter toward the north of the spot and
		/// its head 2 meters up, a meter to the south
		/// </summary>
		/// <param name="x">Where it stands, east</param>
		/// <param name="y">Where it stands, up</param>
		/// <param name="z">Where it stands, north</param>
		/// <returns>The ladder</returns>
		private static LadderRuns.Ladder Stepladder(float x, float y, float z)
		{
			return(new LadderRuns.Ladder { Foot = new Vector3(x, y, z + 1f), Head = new Vector3(x, y + 2f, z - 1f) });
		}

		/// <summary>
		/// Checks that two vectors are within a centimeter of each other
		/// </summary>
		/// <param name="expected">The vector expected</param>
		/// <param name="actual">The vector got</param>
		private static void Near(Vector3 expected, Vector3 actual)
		{
			Assert.True(Vector3.Distance(expected, actual) < 0.01f, "Expected " + expected + ", got " + actual);
		}

		/// <summary>
		/// Checks that the city tower's ladders, two side by side, each overlapping the one above it a meter up and a
		/// meter on, make a run on each side, from the lower one's foot to the upper one's head
		/// </summary>
		[Fact]
		public void JoinsOverlappingLadders()
		{
			List<LadderRuns.Ladder> ladders = new List<LadderRuns.Ladder> { Stepladder(3.5f, 4f, 7f), Stepladder(3.5f, 3f, 8f), Stepladder(4.5f, 3f, 8f), Stepladder(4.5f, 4f, 7f) };
			List<LadderRuns.Ladder> runs = LadderRuns.Join(ladders);
			Assert.Equal(2, runs.Count);
			LadderRuns.Ladder west = runs.Find((LadderRuns.Ladder run) => run.Foot.x < 4f);
			Near(new Vector3(3.5f, 3f, 9f), west.Foot);
			Near(new Vector3(3.5f, 6f, 6f), west.Head);
			LadderRuns.Ladder east = runs.Find((LadderRuns.Ladder run) => run.Foot.x > 4f);
			Near(new Vector3(4.5f, 3f, 9f), east.Foot);
			Near(new Vector3(4.5f, 6f, 6f), east.Head);
		}

		/// <summary>
		/// Checks that a ladder whose foot rests on another's head makes one run with it, while one straight above
		/// another, one turned another way and one off to the side make runs of their own
		/// </summary>
		[Fact]
		public void JoinsOnlyLaddersOnOneLine()
		{
			List<LadderRuns.Ladder> runs = LadderRuns.Join(new List<LadderRuns.Ladder> { Stepladder(0f, 0f, 0f), Stepladder(0f, 2f, -2f) });
			LadderRuns.Ladder run = Assert.Single(runs);
			Near(new Vector3(0f, 0f, 1f), run.Foot);
			Near(new Vector3(0f, 4f, -3f), run.Head);
			Assert.Equal(2, LadderRuns.Join(new List<LadderRuns.Ladder> { Stepladder(0f, 0f, 0f), Stepladder(0f, 2f, 0f) }).Count);
			LadderRuns.Ladder turned = new LadderRuns.Ladder { Foot = new Vector3(1f, 2f, -2f), Head = new Vector3(-1f, 4f, -2f) };
			Assert.Equal(2, LadderRuns.Join(new List<LadderRuns.Ladder> { Stepladder(0f, 0f, 0f), turned }).Count);
			Assert.Equal(2, LadderRuns.Join(new List<LadderRuns.Ladder> { Stepladder(0f, 0f, 0f), Stepladder(1f, 2f, -2f) }).Count);
			Assert.Equal(2, LadderRuns.Join(new List<LadderRuns.Ladder> { Stepladder(0f, 0f, 0f), Stepladder(0f, 3f, -3f) }).Count);
		}

		/// <summary>
		/// Checks that the four stepladders in a Fuling camp's tower, standing as they do in the game's room, make three
		/// runs - the lower two one flight up to the first floor, the third back the other way to the second, and the last
		/// up to the top
		/// </summary>
		[Fact]
		public void JoinsAFulingTowersFlights()
		{
			LadderRuns.Ladder third = new LadderRuns.Ladder { Foot = new Vector3(-0.44f, 3.65f, -0.96f), Head = new Vector3(-0.44f, 5.65f, 1.04f) };
			List<LadderRuns.Ladder> runs = LadderRuns.Join(new List<LadderRuns.Ladder> { Stepladder(0.59f, 5.65f, -0.79f), third, Stepladder(0.53f, -0.24f, 1.99f), Stepladder(0.53f, 1.76f, -0.01f) });
			Assert.Equal(3, runs.Count);
			runs.Sort((LadderRuns.Ladder a, LadderRuns.Ladder b) => a.Foot.y.CompareTo(b.Foot.y));
			Near(new Vector3(0.53f, -0.24f, 2.99f), runs[0].Foot);
			Near(new Vector3(0.53f, 3.76f, -1.01f), runs[0].Head);
			Near(third.Foot, runs[1].Foot);
			Near(third.Head, runs[1].Head);
			Near(new Vector3(0.59f, 7.65f, -1.79f), runs[2].Head);
		}

		/// <summary>
		/// Checks that the way up a run ends HeadClear past its head when there's room there, nearer the head when a wall
		/// stands close behind that, but no nearer than HeadClearLeast, and HeadClear past it when there's room nowhere
		/// </summary>
		[Fact]
		public void EndsTheWayUpWhereABodyHasRoom()
		{
			LadderRuns.Ladder run = Stepladder(0f, 0f, 0f);
			Near(LadderRuns.Above(run), LadderRuns.AboveWithRoom(run, (Vector3 spot) => true));
			Near(new Vector3(0f, 2f, -1.4f), LadderRuns.AboveWithRoom(run, (Vector3 spot) => spot.z > -1.45f));
			Near(new Vector3(0f, 2f, -1f - LadderRuns.HeadClearLeast), LadderRuns.AboveWithRoom(run, (Vector3 spot) => spot.z > -1.35f));
			Near(LadderRuns.Above(run), LadderRuns.AboveWithRoom(run, (Vector3 spot) => spot.z > -1.25f));
		}

		/// <summary>
		/// Checks that the way up a run starts out from its foot and ends past its head, along its heading
		/// </summary>
		[Fact]
		public void FindsTheWayUp()
		{
			LadderRuns.Ladder ladder = Stepladder(0f, 0f, 0f);
			Near(new Vector3(0f, 0f, 1f + LadderRuns.FootClear), LadderRuns.Below(ladder));
			Near(new Vector3(0f, 2f, -1f - LadderRuns.HeadClear), LadderRuns.Above(ladder));
		}

		/// <summary>
		/// Makes the link over a ladder - from the floor out from its foot to the floor past its head
		/// </summary>
		/// <param name="ladder">The ladder</param>
		/// <returns>The link</returns>
		private static LadderRuns.Ladder LinkOver(LadderRuns.Ladder ladder)
		{
			return(new LadderRuns.Ladder { Foot = LadderRuns.Below(ladder), Head = LadderRuns.Above(ladder) });
		}

		/// <summary>
		/// Checks that a viking part way up a ladder is on its steps, and one on the floor at its foot, beside it, on
		/// the floor past its head or well above it isn't
		/// </summary>
		[Fact]
		public void TellsAVikingOnALadder()
		{
			LadderRuns.Ladder link = LinkOver(Stepladder(0f, 0f, 0f));
			Assert.True(LadderRuns.OnRungs(link, new Vector3(0f, 1f, 0f)));
			Assert.True(LadderRuns.OnRungs(link, new Vector3(0.3f, 1.4f, -0.5f)));
			Assert.True(LadderRuns.OnRungs(link, new Vector3(0f, 1.9f, -0.95f)));
			Assert.False(LadderRuns.OnRungs(link, new Vector3(0f, 0f, 0.5f)));
			Assert.False(LadderRuns.OnRungs(link, new Vector3(0f, 0f, 1.3f)));
			Assert.False(LadderRuns.OnRungs(link, new Vector3(1f, 1f, 0f)));
			Assert.False(LadderRuns.OnRungs(link, new Vector3(0f, 2f, -1.3f)));
			Assert.False(LadderRuns.OnRungs(link, new Vector3(0f, 3f, 0f)));
		}

		/// <summary>
		/// Checks that a viking hopping up a ladder's steps, up to a meter and a half above their slope, is over them,
		/// as one on them is, while one on the floor at its foot, beside it, past its head or higher over it isn't
		/// </summary>
		[Fact]
		public void TellsAVikingHoppingOverALadder()
		{
			LadderRuns.Ladder link = LinkOver(Stepladder(0f, 0f, 0f));
			Assert.True(LadderRuns.OverRungs(link, new Vector3(0f, 1f, 0f)));
			Assert.False(LadderRuns.OnRungs(link, new Vector3(0f, 2f, 0f)));
			Assert.True(LadderRuns.OverRungs(link, new Vector3(0f, 2f, 0f)));
			Assert.True(LadderRuns.OverRungs(link, new Vector3(0.3f, 2.4f, 0f)));
			Assert.False(LadderRuns.OverRungs(link, new Vector3(0f, 2.6f, 0f)));
			Assert.False(LadderRuns.OverRungs(link, new Vector3(0f, 0f, 0.5f)));
			Assert.False(LadderRuns.OverRungs(link, new Vector3(1f, 2f, 0f)));
			Assert.False(LadderRuns.OverRungs(link, new Vector3(0f, 2.5f, -1.3f)));
			Assert.False(LadderRuns.OverRungs(link, new Vector3(0f, 0.3f, 0f)));
		}

		/// <summary>
		/// Checks that a viking on a ladder moves straight along it - up when it was moving toward its head at all, down
		/// when moving sideways or back - bent back toward its middle when off to one side, at the speed it was moving
		/// </summary>
		[Fact]
		public void SteersAlongTheLadder()
		{
			LadderRuns.Ladder link = LinkOver(Stepladder(0f, 0f, 0f));
			Vector3 middle = new Vector3(0f, 1f, 0f);
			Near(new Vector3(0f, 0f, -1f), LadderRuns.SteerAlong(link, middle, new Vector3(0f, 0f, -1f)));
			Near(new Vector3(0f, 0f, -1f), LadderRuns.SteerAlong(link, middle, new Vector3(0.9f, 0f, -0.1f).normalized));
			Near(new Vector3(0f, 0f, 1f), LadderRuns.SteerAlong(link, middle, new Vector3(1f, 0f, 0f)));
			Near(new Vector3(0f, 0f, 1f), LadderRuns.SteerAlong(link, middle, new Vector3(-0.5f, 0f, 0.5f).normalized));
			Near(new Vector3(0f, 0.3f, -2f), LadderRuns.SteerAlong(link, middle, new Vector3(0f, 0.3f, -2f)));
			Vector3 east = LadderRuns.SteerAlong(link, new Vector3(0.3f, 1f, 0f), new Vector3(1f, 0f, 0f));
			Assert.True(east.x < 0f && east.z > 0f, "Got " + east);
			Assert.Equal(1f, new Vector2(east.x, east.z).magnitude, 3);
			Vector3 west = LadderRuns.SteerAlong(link, new Vector3(-0.3f, 1f, 0f), new Vector3(0f, 0f, -1f));
			Assert.True(west.x > 0f && west.z < 0f, "Got " + west);
			Assert.Equal(Vector3.zero, LadderRuns.SteerAlong(link, middle, Vector3.zero));
		}

		/// <summary>
		/// Checks that cleaning up a path up a ladder and on, or down it, keeps both ends of the ladder's link, whatever
		/// the game would have left out
		/// </summary>
		[Fact]
		public void KeepsTheLinksEnds()
		{
			LadderRuns.Ladder link = new LadderRuns.Ladder { Foot = new Vector3(0f, 0f, 1.6f), Head = new Vector3(0f, 2f, -1.6f) };
			List<LadderRuns.Ladder> links = new List<LadderRuns.Ladder> { link };
			List<Vector3> up = new List<Vector3> { new Vector3(5f, 0f, 5f), new Vector3(0f, 0.1f, 1.6f), new Vector3(0.1f, 2f, -1.6f), new Vector3(0f, 2f, -5f) };
			Assert.Equal(1, LadderRuns.KeepLinks(up, 0, 3, links));
			Assert.Equal(2, LadderRuns.KeepLinks(up, 1, 3, links));
			Assert.Equal(3, LadderRuns.KeepLinks(up, 2, 3, links));
			Assert.Equal(1, LadderRuns.KeepLinks(up, 0, 1, links));
			List<Vector3> down = new List<Vector3> { new Vector3(0f, 2f, -5f), new Vector3(0f, 2f, -1.6f), new Vector3(0f, 0f, 1.6f), new Vector3(5f, 0f, 5f) };
			Assert.Equal(1, LadderRuns.KeepLinks(down, 0, 3, links));
			Assert.Equal(2, LadderRuns.KeepLinks(down, 1, 3, links));
			List<Vector3> elsewhere = new List<Vector3> { new Vector3(5f, 0f, 5f), new Vector3(9f, 0f, 9f), new Vector3(12f, 0f, 5f) };
			Assert.Equal(2, LadderRuns.KeepLinks(elsewhere, 0, 2, links));
		}

		/// <summary>
		/// The link in the PastFoot tests, like the one up a city tower's lower ladders - its foot at the origin and its
		/// head 2.1 meters up, 3.2 meters to the north, with the lowest step FootClear from the foot
		/// </summary>
		private static readonly LadderRuns.Ladder TowerLink = new LadderRuns.Ladder { Foot = Vector3.zero, Head = new Vector3(0f, 2.1f, 3.2f) };

		/// <summary>
		/// Checks that a viking on its way up a link is past its foot from the foot to the lowest step, on the floor or
		/// hopping, and not short of the foot, beside the ladders or under them, off to their side where it fell from them,
		/// or on a floor above or below
		/// </summary>
		/// <param name="x">Where the viking stands to the side of the link's middle, in meters</param>
		/// <param name="y">How far above the link's foot it stands, in meters</param>
		/// <param name="z">How far along the link it stands, in meters</param>
		/// <param name="expected">Whether it's past the foot</param>
		[Theory]
		[InlineData(0f, 0.1f, 0.5f, true)]
		[InlineData(0f, 0.5f, 0.5f, true)]
		[InlineData(0.1f, 0.9f, 0.59f, true)]
		[InlineData(0f, 0.1f, 0.65f, true)]
		[InlineData(0f, 0f, -0.6f, false)]
		[InlineData(0.9f, 0f, 0.5f, false)]
		[InlineData(-0.9f, 0f, 1.5f, false)]
		[InlineData(0f, 0f, 2f, false)]
		[InlineData(0f, 0f, 4f, false)]
		[InlineData(0f, 2.1f, 0.5f, false)]
		[InlineData(0f, -2.1f, 0.5f, false)]
		public void TellsAVikingPastALinksFoot(float x, float y, float z, bool expected)
		{
			Assert.Equal(expected, LadderRuns.PastFoot(TowerLink, new Vector3(x, y, z), new Vector3(0.1f, 0.1f, 0f), TowerLink.Head));
		}

		/// <summary>
		/// Checks that a viking between a link's foot and its lowest step isn't past the foot when its path goes down the
		/// link, on from the foot along the floor, or up the ladder beside it
		/// </summary>
		[Fact]
		public void KeepsTheFootOnAnyOtherWay()
		{
			Vector3 feet = new Vector3(0f, 0.1f, 0.5f);
			Vector3 beside = new Vector3(1f, 0f, 0f);
			Assert.True(LadderRuns.PastFoot(TowerLink, feet, TowerLink.Foot, TowerLink.Head));
			Assert.False(LadderRuns.PastFoot(TowerLink, feet, TowerLink.Head, TowerLink.Foot));
			Assert.False(LadderRuns.PastFoot(TowerLink, feet, TowerLink.Foot, new Vector3(0f, 0f, -5f)));
			Assert.False(LadderRuns.PastFoot(TowerLink, feet, TowerLink.Foot + beside, TowerLink.Head + beside));
			LadderRuns.Ladder next = new LadderRuns.Ladder { Foot = TowerLink.Foot + beside, Head = TowerLink.Head + beside };
			Assert.False(LadderRuns.PastFoot(next, feet, next.Foot, next.Head));
		}

		/// <summary>
		/// Checks that a viking at a link's head going down is lined up with the ladders near their middle, before the head
		/// or past it, and not off to a side, where its way down would lead off the ladders or into the rail, or on the
		/// floor under the head
		/// </summary>
		/// <param name="x">Where the viking stands to the side of the link's middle, in meters</param>
		/// <param name="y">How far above the link's head it stands, in meters</param>
		/// <param name="z">How far past the link's head it stands, in meters</param>
		/// <param name="expected">Whether it's lined up</param>
		[Theory]
		[InlineData(0f, 0f, 0f, true)]
		[InlineData(0.2f, 0f, 0.3f, true)]
		[InlineData(-0.3f, 0f, -0.2f, true)]
		[InlineData(0f, 0.5f, 0.45f, true)]
		[InlineData(0.45f, 0f, 0.1f, false)]
		[InlineData(-0.9f, 0f, 0f, false)]
		[InlineData(0f, -2.1f, 0f, false)]
		public void TellsAVikingLinedUpToGoDown(float x, float y, float z, bool expected)
		{
			Assert.Equal(expected, LadderRuns.LinedUp(TowerLink, TowerLink.Head + new Vector3(x, y, z), TowerLink.Head, TowerLink.Foot));
		}

		/// <summary>
		/// Checks that a viking at a link's foot going up can be lined up too, while one whose path leads anywhere but to
		/// the link's other end isn't, so it keeps to its corner
		/// </summary>
		[Fact]
		public void LinesUpOnlyWithALinksTwoEnds()
		{
			Vector3 past = TowerLink.Head + new Vector3(0f, 0f, 3f);
			Vector3 beside = new Vector3(1f, 0f, 0f);
			Assert.True(LadderRuns.LinedUp(TowerLink, new Vector3(0.2f, 0f, -0.3f), TowerLink.Foot, TowerLink.Head));
			Assert.False(LadderRuns.LinedUp(TowerLink, TowerLink.Head, TowerLink.Head, past));
			Assert.False(LadderRuns.LinedUp(TowerLink, past, past, TowerLink.Head));
			Assert.False(LadderRuns.LinedUp(TowerLink, TowerLink.Head, TowerLink.Head + beside, TowerLink.Foot + beside));
		}

		/// <summary>
		/// Checks that how far above a run's slope a point lies is measured from the slope's height at how far along it
		/// the point is, held to the run's ends
		/// </summary>
		[Fact]
		public void MeasuresHeightOffTheSlope()
		{
			LadderRuns.Ladder ladder = Stepladder(0f, 0f, 0f);
			Assert.Equal(0f, LadderRuns.HeightOffSlope(ladder, new Vector3(0f, 1f, 0f)), 3);
			Assert.Equal(0.5f, LadderRuns.HeightOffSlope(ladder, new Vector3(0.3f, 1.5f, 0f)), 3);
			Assert.Equal(-1f, LadderRuns.HeightOffSlope(ladder, new Vector3(0f, -1f, 3f)), 3);
			Assert.Equal(1f, LadderRuns.HeightOffSlope(ladder, new Vector3(0f, 3f, -3f)), 3);
		}

		/// <summary>
		/// Checks that a point is near a run within a reach of its line and past its ends, and a rise above or below its
		/// slope, and not beyond any of them
		/// </summary>
		[Fact]
		public void FindsPointsNearARun()
		{
			LadderRuns.Ladder ladder = Stepladder(0f, 0f, 0f);
			Assert.True(LadderRuns.Near(ladder, new Vector3(0.5f, 1.5f, 0f), 1f, 2f));
			Assert.True(LadderRuns.Near(ladder, new Vector3(0f, 0f, 1.9f), 1f, 2f));
			Assert.False(LadderRuns.Near(ladder, new Vector3(1.5f, 1f, 0f), 1f, 2f));
			Assert.False(LadderRuns.Near(ladder, new Vector3(0f, 0f, 2.5f), 1f, 2f));
			Assert.False(LadderRuns.Near(ladder, new Vector3(0f, 3.5f, 0f), 1f, 2f));
		}

		/// <summary>
		/// Checks that a run sunk into a floor, like the Jarl's grausten steep stairs, which climb 6 meters over 6 with
		/// their foot 1.5 meters under the stone floor, comes up out of it 1.5 meters along - held to its foot for a floor
		/// at or under the foot and to its head for one above it
		/// </summary>
		[Fact]
		public void FindsWhereARunComesUpOutOfTheFloor()
		{
			LadderRuns.Ladder run = new LadderRuns.Ladder { Foot = new Vector3(13f, 0f, 2.5f), Head = new Vector3(7f, 6f, 2.5f) };
			Near(new Vector3(11.5f, 1.5f, 2.5f), LadderRuns.OutOfFloor(run, 1.5f));
			Near(run.Foot, LadderRuns.OutOfFloor(run, 0f));
			Near(run.Foot, LadderRuns.OutOfFloor(run, -1f));
			Near(run.Head, LadderRuns.OutOfFloor(run, 8f));
		}

		/// <summary>
		/// Checks that the way up a run sunk into a floor starts on the floor, FootClear out from where its steps come up
		/// out of it, and that one standing on the floor starts where it always did
		/// </summary>
		[Fact]
		public void StartsTheWayUpInFrontOfASunkFoot()
		{
			LadderRuns.Ladder run = new LadderRuns.Ladder { Foot = new Vector3(13f, 0f, 2.5f), Head = new Vector3(7f, 6f, 2.5f) };
			Near(new Vector3(11.5f + LadderRuns.FootClear, 1.5f, 2.5f), LadderRuns.BelowOutOf(run, 1.5f));
			Near(LadderRuns.Below(run), LadderRuns.BelowOutOf(run, 0f));
			Near(LadderRuns.Below(run), LadderRuns.BelowOutOf(run, -0.5f));
		}

		/// <summary>
		/// Makes a look for the highest surface under a point over flat floors, each from one z to another
		/// </summary>
		/// <param name="floors">Each floor's height and the z it's from and to</param>
		/// <returns>The look</returns>
		private static System.Func<Vector3, float> Floors(params (float Height, float From, float To)[] floors)
		{
			return((Vector3 from) =>
			{
				float highest = float.NegativeInfinity;
				foreach ((float Height, float From, float To) floor in floors)
				{
					if (floor.Height <= from.y && from.z >= floor.From && from.z <= floor.To)
					{
						highest = Mathf.Max(highest, floor.Height);
					}
				}
				return(highest);
			});
		}

		/// <summary>
		/// Checks that the way up a house's ladders starts on the boardwalk 1.4 meters over their feet rather than on the
		/// ground under it, and on ground raised 1.5 meters over them, in front of where the steps come up
		/// </summary>
		[Fact]
		public void StartsOnTheFloorOverASunkFoot()
		{
			LadderRuns.Ladder run = Stepladder(0f, 29.1f, 0f);
			Assert.True(LadderRuns.SunkUnder(run, Floors((29f, -5f, 9f), (30.5f, -0.6f, 9f)), out Vector3 deck));
			Near(new Vector3(0f, 30.5f, -0.4f + LadderRuns.FootClear), deck);
			Assert.True(LadderRuns.SunkUnder(run, Floors((30.6f, -5f, 9f)), out Vector3 ground));
			Near(new Vector3(0f, 30.6f, -0.5f + LadderRuns.FootClear), ground);
		}

		/// <summary>
		/// Checks that the way up starts at the height of ground that slopes a little between the foot and where the steps
		/// come up out of it
		/// </summary>
		[Fact]
		public void StartsAtTheHeightInFrontOfTheSteps()
		{
			Assert.True(LadderRuns.SunkUnder(Stepladder(0f, 29f, 0f), Floors((30.2f, -5f, 1f), (30.4f, 1f, 9f)), out Vector3 floor));
			Assert.Equal(30.2f, floor.y, 3);
		}

		/// <summary>
		/// Checks that something over a run's foot that doesn't carry on to its steps, like a bench or the edge of a roof,
		/// is looked past to a boardwalk under it, and doesn't sink a run standing on the ground
		/// </summary>
		[Fact]
		public void LooksPastWhatStandsOverTheFoot()
		{
			LadderRuns.Ladder run = Stepladder(0f, 29.1f, 0f);
			Assert.True(LadderRuns.SunkUnder(run, Floors((29f, -5f, 9f), (30.5f, -0.6f, 9f), (30.9f, 1.3f, 2f)), out Vector3 deck));
			Assert.Equal(30.5f, deck.y, 3);
			Assert.False(LadderRuns.SunkUnder(run, Floors((29f, -5f, 9f), (29.6f, 1.3f, 2f)), out _));
		}

		/// <summary>
		/// Checks that a run isn't sunk when it stands on the floor, has none out from its foot, or the only floor over its
		/// foot is above its head
		/// </summary>
		[Fact]
		public void LeavesAnOrdinaryFootAlone()
		{
			LadderRuns.Ladder run = Stepladder(0f, 29f, 0f);
			Assert.False(LadderRuns.SunkUnder(run, Floors((29.1f, -5f, 9f)), out _));
			Assert.False(LadderRuns.SunkUnder(run, Floors(), out _));
			Assert.False(LadderRuns.SunkUnder(run, Floors((29f, -5f, 9f), (31.5f, -5f, 9f)), out _));
		}

		/// <summary>
		/// Checks that a viking on the deck a link starts on isn't on its ladders' steps, with the ladders' foot 1.1 meters
		/// under it
		/// </summary>
		[Fact]
		public void TellsAVikingOnTheDeckFromOneOnTheSteps()
		{
			LadderRuns.Ladder run = Stepladder(0f, 29.4f, 0f);
			Assert.True(LadderRuns.SunkUnder(run, Floors((29.4f, -5f, 9f), (30.5f, -0.6f, 9f)), out Vector3 deck));
			LadderRuns.Ladder link = new LadderRuns.Ladder { Foot = deck, Head = LadderRuns.Above(run) };
			for (float z = 1.5f; z > -0.2f; z -= 0.1f)
			{
				Assert.False(LadderRuns.OnRungs(link, new Vector3(0f, 30.6f, z)));
			}
			Assert.True(LadderRuns.OnRungs(link, new Vector3(0f, 31f, -0.6f)));
		}

		/// <summary>
		/// Checks that the ends of links added, taken away and moved are found, and none of those that stayed
		/// </summary>
		[Fact]
		public void FindsTheEndsOfChangedLinks()
		{
			LadderRuns.Ladder stays = Stepladder(0f, 0f, 0f);
			LadderRuns.Ladder before = Stepladder(5f, 0f, 0f);
			LadderRuns.Ladder after = new LadderRuns.Ladder { Foot = before.Foot + Vector3.up, Head = before.Head };
			Assert.Empty(LadderRuns.ChangedEnds(new List<LadderRuns.Ladder> { stays }, new List<LadderRuns.Ladder> { stays }, 0.3f));
			Assert.Equal(new List<Vector3> { stays.Foot, stays.Head }, LadderRuns.ChangedEnds(new List<LadderRuns.Ladder>(), new List<LadderRuns.Ladder> { stays }, 0.3f));
			Assert.Equal(new List<Vector3> { before.Foot, before.Head, after.Foot, after.Head }, LadderRuns.ChangedEnds(new List<LadderRuns.Ladder> { stays, before }, new List<LadderRuns.Ladder> { stays, after }, 0.3f));
		}

		/// <summary>
		/// Checks that the nearest run's end within reach is found - a foot or a head, of whichever run it belongs to - and
		/// that none is when every end is out of reach
		/// </summary>
		[Fact]
		public void FindsTheNearestRunEnd()
		{
			List<LadderRuns.Ladder> runs = new List<LadderRuns.Ladder>
			{
				new LadderRuns.Ladder { Foot = new Vector3(0f, 0f, 0f), Head = new Vector3(0f, 3f, 3f) },
				new LadderRuns.Ladder { Foot = new Vector3(10f, 0f, 0f), Head = new Vector3(10f, 3f, 3f) }
			};
			Assert.Equal(1, LadderRuns.NearestEnd(runs, new Vector3(10f, 3f, 4.5f), 2f, out bool head, out float distance));
			Assert.True(head);
			Assert.Equal(1.5f, distance, 3);
			Assert.Equal(0, LadderRuns.NearestEnd(runs, new Vector3(0.5f, 0f, -0.5f), 2f, out head, out distance));
			Assert.False(head);
			Assert.Equal(-1, LadderRuns.NearestEnd(runs, new Vector3(5f, 0f, 0f), 2f, out head, out distance));
			Assert.Equal(-1, LadderRuns.NearestEnd(new List<LadderRuns.Ladder>(), Vector3.zero, 2f, out head, out distance));
		}

		/// <summary>
		/// Checks that a viking near a link's head, with the link's foot among its path's next few corners, is held at
		/// the head going down - and not one whose path goes up the link, leads elsewhere, reaches the foot only past the
		/// corners looked through, or that stands too far from the head across or in height
		/// </summary>
		[Fact]
		public void FindsAVikingHeldAtAHeadGoingDown()
		{
			LadderRuns.Ladder link = new LadderRuns.Ladder { Foot = new Vector3(0f, 0f, 4f), Head = new Vector3(0f, 2f, 0f) };
			Vector3 feet = new Vector3(0.8f, 2.2f, -0.6f);
			List<Vector3> down = new List<Vector3> { new Vector3(0.2f, 2.1f, -0.2f), link.Head, link.Foot, new Vector3(0f, 0f, 9f) };
			Assert.True(LadderRuns.HeldAtHeadGoingDown(link, feet, down));
			Assert.True(LadderRuns.HeldAtHeadGoingDown(link, feet, new List<Vector3> { link.Foot + new Vector3(0.3f, 0f, 0f) }));
			Assert.False(LadderRuns.HeldAtHeadGoingDown(link, feet, new List<Vector3> { new Vector3(3f, 2f, -2f), new Vector3(6f, 2f, -2f) }));
			Assert.False(LadderRuns.HeldAtHeadGoingDown(link, feet, new List<Vector3> { new Vector3(1f, 2f, 0f), new Vector3(2f, 2f, 0f), new Vector3(3f, 2f, 0f), new Vector3(4f, 2f, 0f), link.Foot }));
			Assert.False(LadderRuns.HeldAtHeadGoingDown(link, new Vector3(0f, 2f, -2f), down));
			Assert.False(LadderRuns.HeldAtHeadGoingDown(link, new Vector3(0f, 3.5f, 0f), down));
			Assert.False(LadderRuns.HeldAtHeadGoingDown(link, link.Foot, new List<Vector3> { link.Foot, link.Head }));
			Assert.False(LadderRuns.HeldAtHeadGoingDown(link, feet, null));
		}

		/// <summary>
		/// Checks that a path's corner counts as heading for a link's end at either end and just inside the reach of one,
		/// and not past it or off to the run's side, like the floor beside a city house's stepladders across their rail
		/// </summary>
		[Fact]
		public void FindsCornersThatHeadForALinksEnd()
		{
			LadderRuns.Ladder link = new LadderRuns.Ladder { Foot = new Vector3(0f, 0f, 4f), Head = new Vector3(0f, 2f, 0f) };
			Assert.True(LadderRuns.HeadsForEnd(link, link.Head));
			Assert.True(LadderRuns.HeadsForEnd(link, link.Foot));
			Assert.True(LadderRuns.HeadsForEnd(link, link.Head + new Vector3(0.3f, 0.1f, 0.3f)));
			Assert.True(LadderRuns.HeadsForEnd(link, link.Foot + new Vector3(0f, 0f, 0.45f)));
			Assert.False(LadderRuns.HeadsForEnd(link, link.Head + new Vector3(0f, 0f, 0.6f)));
			Assert.False(LadderRuns.HeadsForEnd(link, new Vector3(1.3f, 2f, 0.6f)));
			Assert.False(LadderRuns.HeadsForEnd(link, new Vector3(0f, 1f, 2f)));
		}

		/// <summary>
		/// Checks that a viking on a link's ladders sets off for its head to get to a spot higher than the ladders' middle,
		/// at it or above it, and for its foot to get to one lower
		/// </summary>
		[Fact]
		public void SetsOffForTheEndTowardASpot()
		{
			LadderRuns.Ladder link = new LadderRuns.Ladder { Foot = new Vector3(0f, 1f, 4f), Head = new Vector3(0f, 5f, 0f) };
			Assert.Equal(link.Head, LadderRuns.EndToward(link, new Vector3(-5f, 5.1f, 3f)));
			Assert.Equal(link.Head, LadderRuns.EndToward(link, new Vector3(0f, 3f, 9f)));
			Assert.Equal(link.Head, LadderRuns.EndToward(link, new Vector3(2f, 12f, 0f)));
			Assert.Equal(link.Foot, LadderRuns.EndToward(link, new Vector3(0f, 2.9f, 0f)));
			Assert.Equal(link.Foot, LadderRuns.EndToward(link, new Vector3(8f, -3f, -8f)));
		}

		/// <summary>
		/// Checks that a spot on the deck a link starts on is toward its foot, and the floor of the house toward its head
		/// </summary>
		[Fact]
		public void SetsOffForTheFootToGetToTheDeck()
		{
			LadderRuns.Ladder link = new LadderRuns.Ladder { Foot = new Vector3(0f, 30.5f, 2f), Head = new Vector3(0f, 31.4f, 0f) };
			Assert.Equal(link.Foot, LadderRuns.EndToward(link, new Vector3(5f, 30.5f, 20f)));
			Assert.Equal(link.Head, LadderRuns.EndToward(link, new Vector3(0f, 31.4f, -4f)));
		}

		/// <summary>
		/// Checks that a path from a link's head turns back when it goes down the link or the one beside it, right away or
		/// after a few corners, and one from its foot when it goes up one
		/// </summary>
		[Fact]
		public void FindsAPathThatTurnsBack()
		{
			LadderRuns.Ladder link = LinkOver(Stepladder(0f, 0f, 0f));
			LadderRuns.Ladder beside = LinkOver(Stepladder(3f, 0f, 0f));
			List<LadderRuns.Ladder> links = new List<LadderRuns.Ladder> { link, beside };
			Vector3 away = new Vector3(0f, 2f, 20f);
			Assert.True(LadderRuns.TurnsBack(link, true, new List<Vector3> { link.Head, link.Foot, away }, links));
			Assert.True(LadderRuns.TurnsBack(link, true, new List<Vector3> { link.Head, new Vector3(1.5f, 2f, -2f), beside.Head, beside.Foot, away }, links));
			Assert.True(LadderRuns.TurnsBack(link, false, new List<Vector3> { link.Foot, beside.Foot, beside.Head, new Vector3(0f, 2f, -5f) }, links));
		}

		/// <summary>
		/// Checks that a path that goes on from a link's end doesn't turn back - into the house, down ladders on its other
		/// side or farther off, or on up the next flight - nor does one with a single corner
		/// </summary>
		[Fact]
		public void LeavesAPathThatGoesOn()
		{
			LadderRuns.Ladder link = LinkOver(Stepladder(0f, 0f, 0f));
			LadderRuns.Ladder otherSide = new LadderRuns.Ladder { Foot = new Vector3(0f, 0f, -3.9f), Head = new Vector3(0f, 2f, -2f) };
			LadderRuns.Ladder far = LinkOver(Stepladder(6f, 0f, 0f));
			LadderRuns.Ladder next = LinkOver(Stepladder(0f, 2f, -3.5f));
			List<LadderRuns.Ladder> links = new List<LadderRuns.Ladder> { link, otherSide, far, next };
			Assert.False(LadderRuns.TurnsBack(link, true, new List<Vector3> { link.Head, new Vector3(0f, 2f, -5f) }, links));
			Assert.False(LadderRuns.TurnsBack(link, true, new List<Vector3> { link.Head, otherSide.Head, otherSide.Foot }, links));
			Assert.False(LadderRuns.TurnsBack(link, true, new List<Vector3> { link.Head, far.Head, far.Foot }, links));
			Assert.False(LadderRuns.TurnsBack(link, true, new List<Vector3> { link.Head, next.Foot, next.Head }, links));
			Assert.False(LadderRuns.TurnsBack(link, true, new List<Vector3> { link.Head }, links));
			Assert.False(LadderRuns.TurnsBack(link, false, new List<Vector3> { link.Foot, new Vector3(0f, 0f, 9f) }, links));
		}

		/// <summary>
		/// Checks that a path that stops well short of a spot another gets to doesn't get as near it, and one that stops
		/// about as near does
		/// </summary>
		[Fact]
		public void ComparesHowNearPathsGet()
		{
			Vector3 target = new Vector3(10f, 0f, 0f);
			List<Vector3> there = new List<Vector3> { Vector3.zero, target };
			Assert.True(LadderRuns.GetsAsNear(there, there, target));
			Assert.True(LadderRuns.GetsAsNear(new List<Vector3> { new Vector3(9.7f, 0f, 0f) }, there, target));
			Assert.False(LadderRuns.GetsAsNear(new List<Vector3> { new Vector3(4f, 0f, 0f) }, there, target));
			Assert.False(LadderRuns.GetsAsNear(new List<Vector3>(), there, target));
			Assert.True(LadderRuns.GetsAsNear(there, new List<Vector3>(), target));
		}

		/// <summary>
		/// Checks that a move counts as pointing at a corner when it heads straight at it or nearly, seen from above
		/// whatever its height, and not when it's turned well off it, has no way across the ground or the corner is
		/// right under the mover
		/// </summary>
		[Fact]
		public void FindsMovesAtACorner()
		{
			Vector3 point = new Vector3(1f, 2f, 1f);
			Vector3 corner = new Vector3(1f, 2.5f, 4f);
			Assert.True(LadderRuns.MovesAt(point, new Vector3(0f, 0f, 1f), corner));
			Assert.True(LadderRuns.MovesAt(point, new Vector3(0.2f, 0.5f, 1f), corner));
			Assert.False(LadderRuns.MovesAt(point, new Vector3(0.5f, 0f, 1f), corner));
			Assert.False(LadderRuns.MovesAt(point, new Vector3(0f, 0f, -1f), corner));
			Assert.False(LadderRuns.MovesAt(point, new Vector3(0f, 1f, 0f), corner));
			Assert.False(LadderRuns.MovesAt(point, new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 1f)));
		}
	}
}
