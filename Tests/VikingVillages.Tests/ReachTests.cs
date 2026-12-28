using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a viking's reach to something it uses is decided - how far from its eyes and feet it reaches, which hit
	/// of its ray counts, when a ray to a point to build at is clear, and where the rays aim
	/// </summary>
	public class ReachTests
	{
		/// <summary>
		/// Checks that a viking reaches something to use as far from its eyes as a player, 3.5 meters, and no farther
		/// </summary>
		/// <param name="eyeDistance">How far the thing's nearest point is from the eyes, in meters</param>
		/// <param name="expected">Whether it's within reach</param>
		[Theory]
		[InlineData(1.4f, true)]
		[InlineData(3.4f, true)]
		[InlineData(3.5f, true)]
		[InlineData(3.6f, false)]
		public void ReachesThingsAsFarAsAPlayer(float eyeDistance, bool expected)
		{
			Assert.Equal(expected, VillageLife.WithinInteractReach(eyeDistance));
		}

		/// <summary>
		/// Checks that a viking swings its hammer as far from its eyes as a player, 8 meters, and no farther
		/// </summary>
		/// <param name="eyeDistance">How far the point is from the eyes, in meters</param>
		/// <param name="expected">Whether it's within reach</param>
		[Theory]
		[InlineData(5.1f, true)]
		[InlineData(8f, true)]
		[InlineData(8.1f, false)]
		public void SwingsAsFarAsAPlayer(float eyeDistance, bool expected)
		{
			Assert.Equal(expected, VillageLife.WithinHammerReach(eyeDistance));
		}

		/// <summary>
		/// Checks that something whose position lies past the reach of a viking's eyes and the most its nearest point
		/// lies from that is ruled out without a ray, and anything nearer isn't
		/// </summary>
		/// <param name="eyeToPosition">How far its position is from the eyes, in meters</param>
		/// <param name="expected">Whether it may be within reach</param>
		[Theory]
		[InlineData(1f, true)]
		[InlineData(7.5f, true)]
		[InlineData(7.6f, false)]
		[InlineData(40f, false)]
		public void FarThingsAreRuledOutByPosition(float eyeToPosition, bool expected)
		{
			Assert.Equal(expected, VillageLife.MayReach(eyeToPosition));
		}

		/// <summary>
		/// Checks that a bed's foot within reach of a viking's eyes isn't ruled out by the bed's position, which lies at
		/// its middle, half the bed's length farther off
		/// </summary>
		[Fact]
		public void BedFootInReachIsNotRuledOut()
		{
			Vector3 eye = new Vector3(0f, 1.6f, 0f);
			Vector3 foot = new Vector3(0f, 0.4f, 3.2f);
			Vector3 middle = foot + new Vector3(0f, 0f, 1.5f);
			Assert.True(VillageLife.WithinInteractReach(Vector3.Distance(eye, foot)));
			Assert.True(VillageLife.MayReach(Vector3.Distance(eye, middle)));
		}

		/// <summary>
		/// Checks that a viking who steps on to the farthest spot it uses a chest on the floor from, 2.5 meters off, has
		/// the chest within reach of its eyes once its step ends 0.2 meters short of the spot, and not where its walk
		/// stopped a meter short of it
		/// </summary>
		[Fact]
		public void SteppingOnBringsAFarChestInReach()
		{
			float eyeHeight = 1.6f;
			float stopped = 2.5f + 1f;
			float stepped = 2.5f + 0.2f;
			Assert.False(VillageLife.WithinInteractReach(Mathf.Sqrt(stopped * stopped + eyeHeight * eyeHeight)));
			Assert.True(VillageLife.WithinInteractReach(Mathf.Sqrt(stepped * stepped + eyeHeight * eyeHeight)));
		}

		/// <summary>
		/// Checks that a viking where the Farmhouse's vikings stopped by its chest bank, which a player opens from there,
		/// has the top chest's near face within reach of its eyes and the chest within the 5 meters of its feet a chest
		/// stays open within
		/// </summary>
		[Fact]
		public void ReachesTheFarmhouseChestBankFromWhereItStops()
		{
			Vector3 feet = new Vector3(-1489.3f, 53f, 3741f);
			Vector3 eye = feet + new Vector3(0f, 1.6f, 0f);
			Vector3 chest = new Vector3(-1487.7f, 54.1f, 3742f);
			Vector3 nearFace = new Vector3(-1488.07f, 54.6f, 3741.65f);
			Assert.True(VillageLife.WithinInteractReach(Vector3.Distance(eye, nearFace)));
			Assert.True(VillageLife.WithinChestClose(Vector3.Distance(feet, chest)));
		}

		/// <summary>
		/// Checks that a chest stays usable within 5 meters of the viking's feet and not past them
		/// </summary>
		/// <param name="feetDistance">How far the chest stands from the viking's feet, in meters</param>
		/// <param name="expected">Whether it's near enough</param>
		[Theory]
		[InlineData(2.2f, true)]
		[InlineData(5f, true)]
		[InlineData(5.1f, false)]
		public void ChestStaysOpenWithinFiveMeters(float feetDistance, bool expected)
		{
			Assert.Equal(expected, VillageLife.WithinChestClose(feetDistance));
		}

		/// <summary>
		/// Checks that the first hit that counts is the nearest that isn't skipped, whatever order the hits come in
		/// </summary>
		[Fact]
		public void FirstHitIsTheNearestThatCounts()
		{
			float[] distances = { 2f, 0.4f, 1.2f };
			VillageLife.ReachHit[] kinds = { VillageLife.ReachHit.Thing, VillageLife.ReachHit.Skip, VillageLife.ReachHit.Blocker };
			Assert.Equal(2, VillageLife.FirstHit(distances, kinds, 3));
		}

		/// <summary>
		/// Checks that the thing counts as the first hit when only skipped hits - the viking itself or another thing's
		/// trigger - lie before it
		/// </summary>
		[Fact]
		public void SkippedHitsDontBlockTheThing()
		{
			float[] distances = { 0.2f, 1.9f, 0.8f };
			VillageLife.ReachHit[] kinds = { VillageLife.ReachHit.Skip, VillageLife.ReachHit.Thing, VillageLife.ReachHit.Skip };
			Assert.Equal(1, VillageLife.FirstHit(distances, kinds, 3));
		}

		/// <summary>
		/// Checks that a ray with no hits, or only skipped ones, has no first hit
		/// </summary>
		[Fact]
		public void NoHitThatCountsGivesNone()
		{
			float[] distances = { 0.3f, 0f };
			VillageLife.ReachHit[] kinds = { VillageLife.ReachHit.Skip, VillageLife.ReachHit.Blocker };
			Assert.Equal(-1, VillageLife.FirstHit(distances, kinds, 1));
			Assert.Equal(-1, VillageLife.FirstHit(distances, kinds, 0));
		}

		/// <summary>
		/// Checks that a viking reaches past garlands and banners, the comfort groups of the pieces that only hang there
		/// for show, and not past a wall, which has no comfort group, or furniture
		/// </summary>
		/// <param name="group">The piece's comfort group</param>
		/// <param name="expected">Whether the viking reaches past it</param>
		[Theory]
		[InlineData(Piece.ComfortGroup.Garland, true)]
		[InlineData(Piece.ComfortGroup.Banner, true)]
		[InlineData(Piece.ComfortGroup.None, false)]
		[InlineData(Piece.ComfortGroup.Fire, false)]
		[InlineData(Piece.ComfortGroup.Chair, false)]
		[InlineData(Piece.ComfortGroup.Table, false)]
		[InlineData(Piece.ComfortGroup.Carpet, false)]
		[InlineData(Piece.ComfortGroup.Display, false)]
		[InlineData(Piece.ComfortGroup.Lantern, false)]
		public void ReachesPastHangingDecorations(Piece.ComfortGroup group, bool expected)
		{
			Assert.Equal(expected, VillageLife.HangsForShow(group));
		}

		/// <summary>
		/// Checks that a ray to a point to build at is clear with nothing in the way, or only something within half a
		/// meter of the point, like the floor under it, and not with something farther short of it
		/// </summary>
		/// <param name="firstHit">How far along the ray the first hit lies, in meters</param>
		/// <param name="toPoint">How far the point is from the eyes, in meters</param>
		/// <param name="expected">Whether the ray is clear</param>
		[Theory]
		[InlineData(float.MaxValue, 4f, true)]
		[InlineData(3.6f, 4f, true)]
		[InlineData(3.5f, 4f, true)]
		[InlineData(2f, 4f, false)]
		public void PointIsClearUnlessSomethingStandsWellShortOfIt(float firstHit, float toPoint, bool expected)
		{
			Assert.Equal(expected, VillageLife.ClearToPoint(firstHit, toPoint));
		}

		/// <summary>
		/// Checks that a buried point is raised to the ground's surface, and one on the ground or above it left as it is
		/// </summary>
		/// <param name="height">The point's height, in meters</param>
		/// <param name="ground">The ground's height there, in meters</param>
		/// <param name="expected">The height of the point the reach is checked to, in meters</param>
		[Theory]
		[InlineData(61.8f, 62.18f, 62.18f)]
		[InlineData(62f, 62f, 62f)]
		[InlineData(65f, 62f, 65f)]
		public void BuriedPointIsRaisedToTheGround(float height, float ground, float expected)
		{
			Vector3 raised = VillageLife.OutOfGround(new Vector3(3f, height, 4f), ground);
			Assert.Equal(new Vector3(3f, expected, 4f), raised);
		}

		/// <summary>
		/// Checks that a viking uphill of a stake wall's base 0.38m under a slope is blocked by the ground on the way to the
		/// base itself, and reaches the ground's surface over it
		/// </summary>
		[Fact]
		public void BuriedBaseOnASlopeIsReachedAtTheSurface()
		{
			Vector3 eye = new Vector3(2.19f, 64.9f, 0f);
			Vector3 wallBase = new Vector3(0f, 61.8f, 0f);
			float ground = 62.18f;
			float slope = 0.42f;
			// How far along the ray to the base it meets the sloping ground, from how high each end is over the slope
			float eyeOver = eye.y - (ground + slope * eye.x);
			float baseUnder = ground - wallBase.y;
			float toBase = Vector3.Distance(eye, wallBase);
			float hit = toBase * eyeOver / (eyeOver + baseUnder);
			Assert.False(VillageLife.ClearToPoint(hit, toBase));
			float toSurface = Vector3.Distance(eye, VillageLife.OutOfGround(wallBase, ground));
			Assert.True(VillageLife.ClearToPoint(toSurface, toSurface));
		}

		/// <summary>
		/// Checks that a ray to a point on a thing, like the far side of a thick piece to repair, reaches it when the
		/// thing's own near face is the first hit, however far short of the point that is
		/// </summary>
		[Fact]
		public void PointOnAThingIsReachedThroughTheThingItself()
		{
			float[] distances = { 2.2f };
			VillageLife.ReachHit[] kinds = { VillageLife.ReachHit.Thing };
			Assert.True(VillageLife.PointRayReaches(0, kinds, distances, 3.4f));
		}

		/// <summary>
		/// Checks that a ray to a point is blocked by a wall well short of it, but not by the floor just short of it, and
		/// that a ray meeting nothing reaches it
		/// </summary>
		[Fact]
		public void PointIsBlockedOnlyBySomethingWellShortOfIt()
		{
			VillageLife.ReachHit[] kinds = { VillageLife.ReachHit.Blocker };
			Assert.False(VillageLife.PointRayReaches(0, kinds, new float[] { 1.5f }, 3.4f));
			Assert.True(VillageLife.PointRayReaches(0, kinds, new float[] { 3.1f }, 3.4f));
			Assert.True(VillageLife.PointRayReaches(-1, kinds, new float[] { 1.5f }, 3.4f));
		}

		/// <summary>
		/// Checks that a roof piece 9m above a viking's eyes at the spot it walked to, past the 8m it reaches on its way,
		/// is still reached there when the ray to it is clear, and not when a floor stands well short of it
		/// </summary>
		[Fact]
		public void RoofHighAboveTheSpotIsReachedThroughAClearRay()
		{
			float toRoof = 9f;
			Assert.False(VillageLife.WithinHammerReach(toRoof));
			VillageLife.ReachHit[] kinds = { VillageLife.ReachHit.Thing };
			Assert.True(VillageLife.PointRayReaches(0, kinds, new float[] { 8.9f }, toRoof));
			Assert.True(VillageLife.PointRayReaches(-1, kinds, new float[] { 0f }, toRoof));
			VillageLife.ReachHit[] floor = { VillageLife.ReachHit.Blocker };
			Assert.False(VillageLife.PointRayReaches(0, floor, new float[] { 2.5f }, toRoof));
		}

		/// <summary>
		/// Checks that the ray aims a little in from the nearest point, toward the collider's middle
		/// </summary>
		[Fact]
		public void AimsALittleInFromTheNearestPoint()
		{
			Vector3 aim = VillageLife.AimPoint(new Vector3(1f, 2f, 3f), new Vector3(1f, 2f, 4f), 0.05f);
			Assert.Equal(1f, aim.x, 4);
			Assert.Equal(2f, aim.y, 4);
			Assert.Equal(3.05f, aim.z, 4);
		}

		/// <summary>
		/// Checks that the aim never moves past the collider's middle
		/// </summary>
		[Fact]
		public void AimStopsAtTheMiddle()
		{
			Vector3 middle = new Vector3(1f, 2f, 3.02f);
			Vector3 aim = VillageLife.AimPoint(new Vector3(1f, 2f, 3f), middle, 0.05f);
			Assert.Equal(middle.z, aim.z, 4);
		}

		/// <summary>
		/// Checks that a viking in front of a chest and off toward one end has the chest's front facing it first and the
		/// end second, whatever the height of its eyes
		/// </summary>
		[Fact]
		public void FacingSidesPutTheFrontFirstThenTheEnd()
		{
			int count = VillageLife.FacingSides(Vector3.right, Vector3.forward, new Vector3(1f, 1.34f, 1.18f), out Vector3 first, out Vector3 second);
			Assert.Equal(2, count);
			AssertSame(Vector3.forward, first);
			AssertSame(Vector3.right, second);
		}

		/// <summary>
		/// Checks that a viking straight in front of a chest has only its front facing it
		/// </summary>
		[Fact]
		public void FacingSidesFromStraightInFrontAreTheFrontAlone()
		{
			int count = VillageLife.FacingSides(Vector3.right, Vector3.forward, new Vector3(0f, 1.3f, 1.1f), out Vector3 first, out Vector3 _);
			Assert.Equal(1, count);
			AssertSame(Vector3.forward, first);
		}

		/// <summary>
		/// Checks that the sides facing a viking follow the way the collider is turned - its back and its right, for a
		/// collider turned a quarter to the right with the viking mostly behind it
		/// </summary>
		[Fact]
		public void FacingSidesFollowTheCollidersTurn()
		{
			int count = VillageLife.FacingSides(Vector3.back, Vector3.right, new Vector3(-1.2f, 0.5f, -0.3f), out Vector3 first, out Vector3 second);
			Assert.Equal(2, count);
			AssertSame(Vector3.left, first);
			AssertSame(Vector3.back, second);
		}

		/// <summary>
		/// Checks that where the vikings stopped by the Plains Smithy's lower black metal chest - 1m toward its end and
		/// 1.2m out from its middle, past the end of the alcove it stands in - the ray to the middle of its front passes
		/// between the alcove's half walls and under the shelf the upper chest stands on, while the ray to the corner of
		/// its front nearest them meets the end of a half wall. Measured from the lower chest's middle along its length,
		/// its base and out its front, with the game's eyes 1.808m above the feet
		/// </summary>
		[Fact]
		public void SmithyChestFrontMiddleIsSeenPastTheAlcovesWall()
		{
			Vector3 eye = new Vector3(1f, 1.808f, 1.2f);
			Vector3 middle = new Vector3(0.002f, 0.464f, 0.02f);
			const float alcoveFront = 0.694f;
			const float wallInside = 0.88f;
			const float shelfBottom = 0.893f;
			int count = VillageLife.FacingSides(Vector3.right, Vector3.forward, eye - middle, out Vector3 first, out Vector3 _);
			Assert.Equal(2, count);
			AssertSame(Vector3.forward, first);
			Vector3 frontMiddle = VillageLife.AimPoint(new Vector3(0.002f, 0.464f, 0.613f), middle, VillageLife.AimInset);
			Vector3 past = PointAt(eye, frontMiddle, alcoveFront);
			Assert.True(Mathf.Abs(past.x) < wallInside);
			Assert.True(past.y < shelfBottom);
			Vector3 corner = new Vector3(0.887f, 0.333f, 0.614f);
			Assert.True(PointAt(eye, corner, alcoveFront).x >= wallInside);
		}

		/// <summary>
		/// Checks that the log names what each later ray of a reach check met, in the order they're cast
		/// </summary>
		[Fact]
		public void LaterRaysNoteNamesEachRaysBlocker()
		{
			string note = VillageLife.LaterRaysNote("the upper chest", "the half wall", "the other half wall");
			Assert.Equal(", the ray to its middle the upper chest, to its facing side's middle the half wall, to its other facing side's middle the other half wall", note);
		}

		/// <summary>
		/// Checks that the log leaves out the later rays that weren't cast
		/// </summary>
		[Fact]
		public void LaterRaysNoteLeavesOutRaysNotCast()
		{
			Assert.Equal("", VillageLife.LaterRaysNote(null, null, null));
			Assert.Equal(", to its facing side's middle the half wall", VillageLife.LaterRaysNote(null, "the half wall", null));
		}

		/// <summary>
		/// Checks that a side found is the one expected
		/// </summary>
		/// <param name="expected">The side expected</param>
		/// <param name="actual">The side found</param>
		private static void AssertSame(Vector3 expected, Vector3 actual)
		{
			Assert.Equal(expected.x, actual.x, 4);
			Assert.Equal(expected.y, actual.y, 4);
			Assert.Equal(expected.z, actual.z, 4);
		}

		/// <summary>
		/// Finds where a ray between two points crosses a line of z
		/// </summary>
		/// <param name="from">Where the ray starts</param>
		/// <param name="to">Where it ends</param>
		/// <param name="z">The z it crosses</param>
		/// <returns>The point there</returns>
		private static Vector3 PointAt(Vector3 from, Vector3 to, float z)
		{
			float along = (z - from.z) / (to.z - from.z);
			return(from + (to - from) * along);
		}
	}
}
