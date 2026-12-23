using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a seated viking picks to do, which tankards are within its reach, which items are tankards, how a sip
	/// from one goes, and how a seated glance turns the head
	/// </summary>
	public class SeatIdlesTests
	{
		/// <summary>
		/// Checks that a seated viking never drinks with no tankard within reach
		/// </summary>
		[Fact]
		public void NoDrinkWithoutATankard()
		{
			for (int i = 0; i <= 100; i++)
			{
				Assert.NotEqual(SeatIdles.Idle.Drink, SeatIdles.Pick(i / 100f, false, false));
				Assert.NotEqual(SeatIdles.Idle.Drink, SeatIdles.Pick(i / 100f, false, true));
			}
		}

		/// <summary>
		/// Checks that a listening viking only sips or touches its hair
		/// </summary>
		[Fact]
		public void ListenerOnlySipsOrTouchesHair()
		{
			for (int i = 0; i <= 100; i++)
			{
				SeatIdles.Idle idle = SeatIdles.Pick(i / 100f, true, true);
				Assert.Contains(idle, new[] { SeatIdles.Idle.Drink, SeatIdles.Idle.TouchHair });
			}
		}

		/// <summary>
		/// Checks that a viking with a tankard within reach drinks more often than it does anything else, and does
		/// everything across the rolls
		/// </summary>
		[Fact]
		public void DrinkIsMostLikelyWithATankard()
		{
			int[] counts = new int[5];
			for (int i = 0; i < 1000; i++)
			{
				counts[(int)SeatIdles.Pick((i + 0.5f) / 1000f, true, false)]++;
			}
			for (int idle = 1; idle < counts.Length; idle++)
			{
				Assert.True(counts[idle] > 0);
				Assert.True(counts[(int)SeatIdles.Idle.Drink] > counts[idle]);
			}
		}

		/// <summary>
		/// Checks the tankards on the user's tables - 0.6 to 1.07 meters from the seat and 0.8 meters above it - are
		/// within reach, at the front or the side
		/// </summary>
		/// <param name="x">Meters to the side</param>
		/// <param name="y">Meters up</param>
		/// <param name="z">Meters ahead</param>
		[Theory]
		[InlineData(0f, 0.8f, 0.6f)]
		[InlineData(0.5f, 0.8f, 0.6f)]
		[InlineData(1.07f, 0.8f, 0f)]
		[InlineData(-0.9f, 0.3f, 0.3f)]
		[InlineData(0f, 0f, 1.2f)]
		public void TableTankardsAreInReach(float x, float y, float z)
		{
			Assert.True(TankardStands.InReach(Vector3.zero, Vector3.forward, Vector3.up, new Vector3(x, y, z), 1f));
		}

		/// <summary>
		/// Checks that tankards too far across, too high, too low or behind the viking are out of reach
		/// </summary>
		/// <param name="x">Meters to the side</param>
		/// <param name="y">Meters up</param>
		/// <param name="z">Meters ahead</param>
		[Theory]
		[InlineData(0f, 0.8f, 1.5f)]
		[InlineData(0f, 1.6f, 0.5f)]
		[InlineData(0f, -0.4f, 0.5f)]
		[InlineData(0f, 0.8f, -0.6f)]
		[InlineData(1f, 0.8f, -0.8f)]
		public void FarTankardsAreOutOfReach(float x, float y, float z)
		{
			Assert.False(TankardStands.InReach(Vector3.zero, Vector3.forward, Vector3.up, new Vector3(x, y, z), 1f));
		}

		/// <summary>
		/// Checks that a bigger viking reaches farther
		/// </summary>
		[Fact]
		public void ReachGrowsWithSize()
		{
			Vector3 stand = new Vector3(0f, 0.8f, 1.5f);
			Assert.False(TankardStands.InReach(Vector3.zero, Vector3.forward, Vector3.up, stand, 1f));
			Assert.True(TankardStands.InReach(Vector3.zero, Vector3.forward, Vector3.up, stand, 1.2f));
		}

		/// <summary>
		/// Checks which items' prefabs are tankards
		/// </summary>
		/// <param name="prefab">The prefab's name</param>
		/// <param name="tankard">Whether it's a tankard</param>
		[Theory]
		[InlineData("Tankard", true)]
		[InlineData("TankardOdin", true)]
		[InlineData("Tankard_dvergr", true)]
		[InlineData("MeadTasty", false)]
		[InlineData("tankard", false)]
		[InlineData("", false)]
		[InlineData(null, false)]
		public void TankardNames(string prefab, bool tankard)
		{
			Assert.Equal(tankard, TankardStands.IsTankardName(prefab));
		}

		/// <summary>
		/// Checks that a sip reaches out, takes the tankard, brings it to the mouth and tips it there, then sets it down
		/// and lets the arm go, in that order
		/// </summary>
		[Fact]
		public void SipGoesInOrder()
		{
			DrinkPose.Phase(0f, out float arm, out float toMouth, out float sip, out bool holding);
			Assert.Equal(0f, arm, 4);
			Assert.False(holding);
			DrinkPose.Phase(DrinkPose.ReachEnd - 0.01f, out arm, out toMouth, out sip, out holding);
			Assert.True(arm > 0.9f);
			Assert.Equal(0f, toMouth, 4);
			Assert.False(holding);
			DrinkPose.Phase(DrinkPose.ReachEnd + 0.01f, out arm, out toMouth, out sip, out holding);
			Assert.True(holding);
			Assert.Equal(0f, sip, 4);
			float middle = (DrinkPose.LiftEnd + DrinkPose.SipEnd) / 2f;
			DrinkPose.Phase(middle, out arm, out toMouth, out sip, out holding);
			Assert.Equal(1f, arm, 4);
			Assert.Equal(1f, toMouth, 4);
			Assert.Equal(1f, sip, 4);
			Assert.True(holding);
			DrinkPose.Phase(DrinkPose.LowerEnd + 0.01f, out arm, out toMouth, out sip, out holding);
			Assert.False(holding);
			Assert.Equal(0f, toMouth, 4);
			Assert.True(arm > 0f);
			DrinkPose.Phase(DrinkPose.Duration, out arm, out toMouth, out sip, out holding);
			Assert.Equal(0f, arm, 4);
		}

		/// <summary>
		/// Checks that the tankard is held up to the mouth only while it's held, so it never drinks from the stand
		/// </summary>
		[Fact]
		public void TankardAtTheMouthOnlyWhileHeld()
		{
			for (float time = 0f; time <= DrinkPose.Duration; time += 0.05f)
			{
				DrinkPose.Phase(time, out _, out float toMouth, out float sip, out bool holding);
				if (toMouth > 0f || sip > 0f)
				{
					Assert.True(holding);
				}
			}
		}

		/// <summary>
		/// Checks that the body leans in only for a far tankard, more the farther it is, up to its most
		/// </summary>
		[Fact]
		public void LeansInForFarTankards()
		{
			Assert.Equal(0f, DrinkPose.LeanFor(0.4f), 4);
			Assert.True(DrinkPose.LeanFor(1f) > DrinkPose.LeanFor(0.7f));
			Assert.Equal(DrinkPose.LeanFor(5f), DrinkPose.LeanFor(10f), 4);
		}

		/// <summary>
		/// Checks that a glance turns the head, holds and turns back, showing nothing outside it
		/// </summary>
		[Fact]
		public void GlanceTurnsHoldsAndTurnsBack()
		{
			Assert.Equal(0f, SeatGlance.Curve(0f, 1f), 4);
			Assert.Equal(1f, SeatGlance.Curve(SeatGlance.TurnIn + 0.5f, 1f), 4);
			Assert.Equal(0f, SeatGlance.Curve(SeatGlance.TurnIn + 1f + SeatGlance.TurnOut, 1f), 4);
		}

		/// <summary>
		/// Checks that a tankard's body and rim are found apart from its handle, which points toward the hand holding it
		/// </summary>
		[Fact]
		public void MeasuresTankardApartFromHandle()
		{
			List<Vector3> corners = new List<Vector3>();
			AddBox(corners, new Vector3(-0.05f, 0f, -0.05f), new Vector3(0.05f, 0.15f, 0.05f));
			AddBox(corners, new Vector3(0.05f, 0.03f, -0.01f), new Vector3(0.09f, 0.12f, 0.01f));
			DrinkPose.Measure(corners, Vector3.up, new Vector3(0.08f, 0.07f, 0f), out Vector3 center, out Vector3 top, out float radius, out Vector3 handle);
			Assert.Equal(0.05f, radius, 4);
			Assert.Equal(1f, handle.x, 4);
			Assert.Equal(0f, center.x, 4);
			Assert.Equal(0.075f, center.y, 4);
			Assert.Equal(0f, center.z, 4);
			Assert.Equal(0.15f, top.y, 4);
			Assert.Equal(0f, top.x, 4);
		}

		/// <summary>
		/// Checks that a direction along the normal falls back to another across it
		/// </summary>
		[Fact]
		public void AcrossFallsBackOffTheNormal()
		{
			Vector3 across = DrinkPose.Across(Vector3.up * 2f, Vector3.up, Vector3.right);
			Assert.Equal(1f, across.x, 4);
			Assert.Equal(0f, across.y, 4);
		}

		/// <summary>
		/// Adds a box's eight corners to a list
		/// </summary>
		/// <param name="corners">The list</param>
		/// <param name="min">The box's lowest corner</param>
		/// <param name="max">The box's highest corner</param>
		private static void AddBox(List<Vector3> corners, Vector3 min, Vector3 max)
		{
			for (int i = 0; i < 8; i++)
			{
				corners.Add(new Vector3(((i & 1) == 0) ? min.x : max.x, ((i & 2) == 0) ? min.y : max.y, ((i & 4) == 0) ? min.z : max.z));
			}
		}
	}
}
