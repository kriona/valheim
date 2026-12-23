using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which seats a viking picks to sit facing or beside others, who a seated viking can talk with, and how it
	/// turns toward them
	/// </summary>
	public class SeatTalkTests
	{
		/// <summary>
		/// A seat at the origin facing north
		/// </summary>
		private static readonly Vector3 Here = Vector3.zero;
		private static readonly Vector3 North = Vector3.forward;

		/// <summary>
		/// Checks that the bearing is to the right for a spot on the right and to the left for one on the left
		/// </summary>
		[Fact]
		public void BearingIsRightPositive()
		{
			Assert.Equal(90f, SeatTalk.Bearing(Here, North, new Vector3(1f, 0f, 0f)), 3);
			Assert.Equal(-90f, SeatTalk.Bearing(Here, North, new Vector3(-1f, 0f, 0f)), 3);
			Assert.Equal(0f, SeatTalk.Bearing(Here, North, new Vector3(0f, 5f, 2f)), 3);
		}

		/// <summary>
		/// Checks that a seated viking talks with someone across the table or right beside it, but not someone far down
		/// the bench or behind it
		/// </summary>
		[Fact]
		public void TalksOnlyInFrontOrBeside()
		{
			Assert.True(SeatTalk.CanTalkTo(Here, North, new Vector3(0f, 0f, 1.4f)));
			Assert.True(SeatTalk.CanTalkTo(Here, North, new Vector3(0.7f, 0f, 1.4f)));
			Assert.True(SeatTalk.CanTalkTo(Here, North, new Vector3(0.7f, 0f, 0f)));
			Assert.False(SeatTalk.CanTalkTo(Here, North, new Vector3(2.5f, 0f, 0f)));
			Assert.False(SeatTalk.CanTalkTo(Here, North, new Vector3(0f, 0f, -1f)));
			Assert.False(SeatTalk.CanTalkTo(Here, North, new Vector3(0f, 0f, 5f)));
		}

		/// <summary>
		/// Checks that two seats facing each other over a table are across from each other, and two facing the same way
		/// are not
		/// </summary>
		[Fact]
		public void FindsSeatsAcrossATable()
		{
			Vector3 across = new Vector3(0.3f, 0f, 1.5f);
			Assert.True(SeatTalk.Across(Here, North, across, Vector3.back));
			Assert.False(SeatTalk.Across(Here, North, across, North));
			Assert.False(SeatTalk.Across(Here, North, new Vector3(0f, 0f, 4f), Vector3.back));
		}

		/// <summary>
		/// Checks that two seats side by side facing the same way are beside each other, and not ones facing each other
		/// or in a row one behind the other
		/// </summary>
		[Fact]
		public void FindsSeatsSideBySide()
		{
			Assert.True(SeatTalk.Beside(Here, North, new Vector3(0.7f, 0f, 0f), North));
			Assert.False(SeatTalk.Beside(Here, North, new Vector3(0.7f, 0f, 0f), Vector3.back));
			Assert.False(SeatTalk.Beside(Here, North, new Vector3(0f, 0f, 1f), North));
		}

		/// <summary>
		/// Checks that a seat across from someone scores above one beside someone, which scores above an empty table
		/// </summary>
		[Fact]
		public void PrefersAcrossThenBeside()
		{
			List<Vector3> taken = new List<Vector3> { new Vector3(0f, 0f, 1.5f) };
			List<Vector3> facing = new List<Vector3> { Vector3.back };
			int across = SeatTalk.Score(Here, North, taken, facing);
			int beside = SeatTalk.Score(new Vector3(0.7f, 0f, 1.5f), Vector3.back, taken, facing);
			int alone = SeatTalk.Score(new Vector3(10f, 0f, 0f), North, taken, facing);
			Assert.True(across > beside);
			Assert.True(beside > alone);
			Assert.Equal(0, alone);
		}

		/// <summary>
		/// Checks that the chest takes a share of a turn up to its most, the head the rest up to its most, and a small
		/// turn is shared without either reaching its most
		/// </summary>
		[Fact]
		public void SplitsTurnBetweenChestAndHead()
		{
			SeatTalk.SplitTurn(90f, out float chest, out float head);
			Assert.Equal(SeatTalk.ChestMax, chest, 3);
			Assert.Equal(SeatTalk.HeadMax, head, 3);
			SeatTalk.SplitTurn(-20f, out chest, out head);
			Assert.Equal(-20f * SeatTalk.ChestShare, chest, 3);
			Assert.Equal(-20f, chest + head, 3);
		}

		/// <summary>
		/// Checks that the turn toward someone stops at its most for someone behind
		/// </summary>
		[Fact]
		public void TurnStopsAtItsMost()
		{
			Assert.Equal(SeatTalk.TurnMax, SeatTalk.TurnTo(Here, North, new Vector3(0.1f, 0f, -1f)), 3);
		}
	}
}
