using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which pieces are lowered onto the ground when they're left floating, how far, and when the ground is too
	/// far down to lower one onto, where the corners its ground is found under lie, and how many stone blocks a column
	/// under a piece takes
	/// </summary>
	public class VillageSupportTests
	{
		/// <summary>
		/// Checks that fence sections and gates are fences, whatever their case, and other pieces aren't
		/// </summary>
		[Fact]
		public void FencesAreToldApart()
		{
			Assert.True(VillageSupport.IsFence("wood_fence"));
			Assert.True(VillageSupport.IsFence("stone_fence"));
			Assert.True(VillageSupport.IsFence("wood_fence_gate"));
			Assert.True(VillageSupport.IsFence("Wood_Fence"));
			Assert.False(VillageSupport.IsFence("wood_wall_half"));
			Assert.False(VillageSupport.IsFence("stone_wall_1x1"));
		}

		/// <summary>
		/// Checks that fence sections, gates and beehives settle onto the ground, whatever their case, and other pieces
		/// don't
		/// </summary>
		[Fact]
		public void FencesAndHivesSettleOnTheGround()
		{
			Assert.True(VillageSupport.SettlesOnGround("wood_fence"));
			Assert.True(VillageSupport.SettlesOnGround("wood_fence_gate"));
			Assert.True(VillageSupport.SettlesOnGround("piece_beehive"));
			Assert.True(VillageSupport.SettlesOnGround("Piece_Beehive"));
			Assert.False(VillageSupport.SettlesOnGround("wood_wall_half"));
			Assert.False(VillageSupport.SettlesOnGround("piece_chest_barrel"));
		}

		/// <summary>
		/// Checks that a section is lowered until its bottom meets the ground, a little into it
		/// </summary>
		[Fact]
		public void DropMeetsTheGround()
		{
			Assert.Equal(1.45f, VillageSupport.DropOnto(36.9f, 35.5f), 4);
			Assert.Equal(0.05f, VillageSupport.DropOnto(35.5f, 35.5f), 4);
		}

		/// <summary>
		/// Checks that a section whose bottom is in the ground isn't raised, which would lift it off where it was noted
		/// </summary>
		[Fact]
		public void NeverRaisesASection()
		{
			Assert.Equal(0f, VillageSupport.DropOnto(45.5f, 45.55f), 4);
			Assert.Equal(0f, VillageSupport.DropOnto(45.0f, 46.1f), 4);
		}

		/// <summary>
		/// Checks that only wall torches are raised out of the ground, whatever the case of their name
		/// </summary>
		[Fact]
		public void WallTorchesRiseOutOfTheGround()
		{
			Assert.True(VillageSupport.RisesOutOfGround("piece_walltorch"));
			Assert.True(VillageSupport.RisesOutOfGround("Piece_WallTorch"));
			Assert.False(VillageSupport.RisesOutOfGround("piece_groundtorch_wood"));
			Assert.False(VillageSupport.RisesOutOfGround("wood_fence"));
		}

		/// <summary>
		/// Checks that a wall torch is raised until its bottom stands at the ground, and one standing at it or above isn't
		/// moved
		/// </summary>
		[Fact]
		public void TorchRisesToTheGround()
		{
			Assert.Equal(0.8f, VillageSupport.RaiseOnto(34.7f, 35.5f), 4);
			Assert.Equal(0f, VillageSupport.RaiseOnto(35.5f, 35.5f), 4);
			Assert.Equal(0f, VillageSupport.RaiseOnto(36.2f, 35.5f), 4);
		}

		/// <summary>
		/// Checks that a section is lowered up to 2 meters, and not past that
		/// </summary>
		[Fact]
		public void LowersUpToTwoMeters()
		{
			Assert.True(VillageSupport.Lowers(0.05f));
			Assert.True(VillageSupport.Lowers(1.45f));
			Assert.True(VillageSupport.Lowers(2f));
			Assert.False(VillageSupport.Lowers(2.01f));
		}

		/// <summary>
		/// Checks that a box's bottom corners are its own, turned with it - a fence section turned a quarter turn has its
		/// length along the other side
		/// </summary>
		[Fact]
		public void BottomCornersTurnWithTheBox()
		{
			Vector3 center = new Vector3(10f, 1f, 10f);
			Vector3 size = new Vector3(2f, 1f, 0.2f);
			AssertCorners(new[] { new Vector3(9f, 0.5f, 9.9f), new Vector3(9f, 0.5f, 10.1f), new Vector3(11f, 0.5f, 9.9f), new Vector3(11f, 0.5f, 10.1f) }, VillageSupport.BottomCorners(center, size, Quaternion.identity));
			AssertCorners(new[] { new Vector3(9.9f, 0.5f, 11f), new Vector3(10.1f, 0.5f, 11f), new Vector3(9.9f, 0.5f, 9f), new Vector3(10.1f, 0.5f, 9f) }, VillageSupport.BottomCorners(center, size, Yaw(90f)));
		}

		/// <summary>
		/// Checks that a 2 meter fence section turned 38 degrees, like the Black Forest pen's, has its corners no farther
		/// from its middle than half its diagonal, where the corners of the square around it reach farther out
		/// </summary>
		[Fact]
		public void TurnedCornersStayOnTheFence()
		{
			Vector3 center = new Vector3(0f, 0.5f, 0f);
			Vector3 size = new Vector3(2f, 1f, 0.2f);
			float reach = new Vector2(1f, 0.1f).magnitude + 0.001f;
			foreach (Vector3 corner in VillageSupport.BottomCorners(center, size, Yaw(38f)))
			{
				Assert.True(new Vector2(corner.x, corner.z).magnitude <= reach, "corner at " + corner.x + ", " + corner.z);
				Assert.Equal(0f, corner.y, 4);
			}
		}

		/// <summary>
		/// Makes a turn about the up axis without the engine, which tests can't call
		/// </summary>
		/// <param name="degrees">How far it turns, in degrees</param>
		/// <returns>The turn</returns>
		private static Quaternion Yaw(float degrees)
		{
			float half = degrees * Mathf.Deg2Rad * 0.5f;
			return(new Quaternion(0f, Mathf.Sin(half), 0f, Mathf.Cos(half)));
		}

		/// <summary>
		/// Checks that corners are where they're expected, in the same order, to the millimeter
		/// </summary>
		/// <param name="expected">The corners expected</param>
		/// <param name="actual">The corners found</param>
		private static void AssertCorners(Vector3[] expected, Vector3[] actual)
		{
			Assert.Equal(expected.Length, actual.Length);
			for (int i = 0; i < expected.Length; i++)
			{
				Assert.Equal(expected[i].x, actual[i].x, 3);
				Assert.Equal(expected[i].y, actual[i].y, 3);
				Assert.Equal(expected[i].z, actual[i].z, 3);
			}
		}

		/// <summary>
		/// Checks that a piece whose bottom is already in the ground gets no column, like the house piece 0.25 meters
		/// into the ground that got a block wholly under it
		/// </summary>
		[Fact]
		public void NoColumnUnderAPieceInTheGround()
		{
			Assert.Equal(0, VillageSupport.ColumnBlocks(47.2f, 47.45f));
			Assert.Equal(0, VillageSupport.ColumnBlocks(10f, 10.5f));
		}

		/// <summary>
		/// Checks that a column stops at the block reaching into the ground, with no block wholly under it
		/// </summary>
		[Fact]
		public void ColumnStopsAtTheGround()
		{
			Assert.Equal(1, VillageSupport.ColumnBlocks(10.05f, 10f));
			Assert.Equal(1, VillageSupport.ColumnBlocks(10.75f, 10f));
			Assert.Equal(2, VillageSupport.ColumnBlocks(10.95f, 10f));
			Assert.Equal(4, VillageSupport.ColumnBlocks(13.5f, 10f));
		}

		/// <summary>
		/// Checks that no column is stacked when the ground is more than 4 meters down
		/// </summary>
		[Fact]
		public void NoColumnOverGroundTooFarDown()
		{
			Assert.Equal(0, VillageSupport.ColumnBlocks(14.5f, 10f));
		}

		/// <summary>
		/// Checks over a range of heights that a column's lowest block reaches into the ground with its top within the
		/// 0.15 meters past it the game looks for the ground, so the ground holds it up
		/// </summary>
		[Fact]
		public void LowestBlockTouchesTheGround()
		{
			const float ground = 10f;
			for (int step = -50; step <= 400; step++)
			{
				float bottom = ground + step * 0.01f + 0.005f;
				int blocks = VillageSupport.ColumnBlocks(bottom, ground);
				if (blocks == 0)
				{
					Assert.True(bottom < ground || bottom - ground > 4f, "no column under a bottom at " + bottom);
					continue;
				}
				float lowestTop = bottom - (blocks - 1);
				Assert.True(lowestTop > ground - 0.15f, "lowest block's top at " + lowestTop + " under a bottom at " + bottom);
				Assert.True(lowestTop - 1f <= ground, "lowest block's bottom at " + (lowestTop - 1f) + " under a bottom at " + bottom);
			}
		}
	}
}
