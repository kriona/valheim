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
		/// Checks that a viking reaches as far from its eyes as a player, 5 meters, and no farther
		/// </summary>
		/// <param name="eyeDistance">How far the thing's nearest point is from the eyes, in meters</param>
		/// <param name="expected">Whether it's within reach</param>
		[Theory]
		[InlineData(1.4f, true)]
		[InlineData(4.9f, true)]
		[InlineData(5f, true)]
		[InlineData(5.1f, false)]
		public void ReachesAsFarAsAPlayer(float eyeDistance, bool expected)
		{
			Assert.Equal(expected, VillageLife.WithinInteractReach(eyeDistance));
		}

		/// <summary>
		/// Checks that something whose position lies past the reach of a viking's eyes and the most its nearest point
		/// lies from that is ruled out without a ray, and anything nearer isn't
		/// </summary>
		/// <param name="eyeToPosition">How far its position is from the eyes, in meters</param>
		/// <param name="expected">Whether it may be within reach</param>
		[Theory]
		[InlineData(1f, true)]
		[InlineData(9f, true)]
		[InlineData(9.1f, false)]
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
			Vector3 foot = new Vector3(0f, 0.4f, 4.8f);
			Vector3 middle = foot + new Vector3(0f, 0f, 1.5f);
			Assert.True(VillageLife.WithinInteractReach(Vector3.Distance(eye, foot)));
			Assert.True(VillageLife.MayReach(Vector3.Distance(eye, middle)));
		}

		/// <summary>
		/// Checks that a viking where the Farmhouse's vikings stopped by its chest bank, which a player opens from there,
		/// has the top chest's near face within reach of its eyes and the chest within the 4 meters of its feet a chest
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
		/// Checks that a chest stays usable within 4 meters of the viking's feet and not past them
		/// </summary>
		/// <param name="feetDistance">How far the chest stands from the viking's feet, in meters</param>
		/// <param name="expected">Whether it's near enough</param>
		[Theory]
		[InlineData(2.2f, true)]
		[InlineData(4f, true)]
		[InlineData(4.1f, false)]
		public void ChestStaysOpenWithinFourMeters(float feetDistance, bool expected)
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
		/// Checks that a roof piece 6m above a viking's eyes at the spot it walked to, past the 5m it reaches on its way,
		/// is still reached there when the ray to it is clear, and not when a floor stands well short of it
		/// </summary>
		[Fact]
		public void RoofHighAboveTheSpotIsReachedThroughAClearRay()
		{
			float toRoof = 6f;
			Assert.False(VillageLife.WithinInteractReach(toRoof));
			VillageLife.ReachHit[] kinds = { VillageLife.ReachHit.Thing };
			Assert.True(VillageLife.PointRayReaches(0, kinds, new float[] { 5.9f }, toRoof));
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
		/// Checks that the side aim lies straight out from the eyes, at the height of the collider's middle
		/// </summary>
		[Fact]
		public void SideTargetIsLevelWithTheMiddle()
		{
			Vector3 target = VillageLife.SideTarget(new Vector3(4050.6f, 46.2f, 4738f), new Vector3(4051.6f, 45.06f, 4739.3f));
			Assert.Equal(4050.6f, target.x, 4);
			Assert.Equal(45.06f, target.y, 4);
			Assert.Equal(4738f, target.z, 4);
		}

		/// <summary>
		/// Checks that where the Smith stopped by the Plains Smithy's black metal chest under a shelf and another chest,
		/// the ray to the chest's middle passes over the shelf's front edge, and the ray to the middle of the chest's
		/// side facing it passes under it
		/// </summary>
		[Fact]
		public void SideAimPassesUnderTheShelfOverAChest()
		{
			Vector3 eye = new Vector3(4050.6f, 44.6f + 1.6f, 4738f);
			Vector3 middle = new Vector3(4051.6f, 45.06f, 4739.3f);
			const float shelfFront = 4738.61f;
			const float shelfBottom = 45.45f;
			// The chest's collider is 1.68m wide and 1.24m deep at its middle's height
			Vector3 target = VillageLife.SideTarget(eye, middle);
			Vector3 side = new Vector3(Mathf.Clamp(target.x, middle.x - 0.84f, middle.x + 0.84f), target.y, middle.z - 0.62f);
			Assert.True(HeightAt(eye, middle, shelfFront) > shelfBottom);
			Assert.True(HeightAt(eye, side, shelfFront) < shelfBottom);
		}

		/// <summary>
		/// Finds how high a ray between two points is where it crosses a line of z
		/// </summary>
		/// <param name="from">Where the ray starts</param>
		/// <param name="to">Where it ends</param>
		/// <param name="z">The z it crosses</param>
		/// <returns>The height there</returns>
		private static float HeightAt(Vector3 from, Vector3 to, float z)
		{
			float along = (z - from.z) / (to.z - from.z);
			return(from.y + (to.y - from.y) * along);
		}
	}
}
