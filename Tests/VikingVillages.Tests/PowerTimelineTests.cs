using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the forsaken powers a group out of every player's reach uses - work sped up by a power whose knowers take
	/// turns, powers used through a stretch and who uses which, and what's noted of it
	/// </summary>
	public class PowerTimelineTests
	{
		/// <summary>
		/// Makes a group of vikings, each ready at once
		/// </summary>
		/// <param name="known">The powers each knows, one bit for each</param>
		/// <returns>The timeline</returns>
		private static PowerTimeline Group(params int[] known)
		{
			List<PowerTimeline.User> users = new List<PowerTimeline.User>();
			foreach (int powers in known)
			{
				users.Add(new PowerTimeline.User { Known = powers, Ready = 0f });
			}
			return(new PowerTimeline(users));
		}

		/// <summary>
		/// Gets a power's bit
		/// </summary>
		/// <param name="power">The power, by index in VikingPowers.Names</param>
		/// <returns>The bit</returns>
		private static int Bit(int power)
		{
			return(1 << power);
		}

		/// <summary>
		/// Checks that work goes at its usual pace when no one knows the power that speeds it up
		/// </summary>
		[Fact]
		public void WorkTakesAsLongWithNoOneWhoKnowsThePower()
		{
			PowerTimeline timeline = Group(Bit(VikingPowers.Elder));
			Assert.Equal(600f, timeline.Stretch(VikingPowers.Moder, 0f, 600f, 1.1f), 3);
			Assert.Empty(timeline.Uses);
		}

		/// <summary>
		/// Checks that one use speeds work up only while it lasts, and starts its user's cooldown
		/// </summary>
		[Fact]
		public void OneUseSpeedsUpAsMuchAsItLasts()
		{
			PowerTimeline timeline = Group(Bit(VikingPowers.Moder));
			// 300 s under the power cover 330 s of road, and the other 270 s go at the usual pace
			Assert.Equal(570f, timeline.Stretch(VikingPowers.Moder, 0f, 600f, 1.1f), 3);
			Assert.Single(timeline.Uses);
			Assert.Equal(PowerTimeline.Cooldown, timeline.Users[0].Ready, 3);
			Assert.Equal(PowerTimeline.Lasts, timeline.Until(VikingPowers.Moder), 3);
		}

		/// <summary>
		/// Checks that four who know a power, taking turns, keep it on the group as long as their cooldowns last
		/// </summary>
		[Fact]
		public void FourWhoKnowItKeepItUpTheWholeWay()
		{
			int moder = Bit(VikingPowers.Moder);
			PowerTimeline timeline = Group(moder, moder, moder, moder);
			Assert.Equal(1200f, timeline.Stretch(VikingPowers.Moder, 0f, 1320f, 1.1f), 3);
			Assert.Equal(4, timeline.Uses.Count);
		}

		/// <summary>
		/// Checks that one whose cooldown hasn't ended uses the power as soon as it does
		/// </summary>
		[Fact]
		public void OneCoolingDownUsesItOnceItsReady()
		{
			PowerTimeline timeline = new PowerTimeline(new List<PowerTimeline.User> { new PowerTimeline.User { Known = Bit(VikingPowers.Moder), Ready = 100f } });
			Assert.Equal(470f, timeline.Stretch(VikingPowers.Moder, 0f, 500f, 1.1f), 3);
			Assert.Equal(100f, timeline.Uses[0].At, 3);
		}

		/// <summary>
		/// Checks that a use from a fight that hasn't run out speeds up the road after it, without another use
		/// </summary>
		[Fact]
		public void AUseFromBeforeKeepsSpeedingItUp()
		{
			PowerTimeline timeline = Group(Bit(VikingPowers.Moder));
			timeline.UseThrough(new List<int> { VikingPowers.Moder }, 0f, 100f);
			// The 200 s left of the use from the fight cover 220 s of the road home
			Assert.Equal(200f, timeline.Stretch(VikingPowers.Moder, 100f, 220f, 1.1f), 3);
			Assert.Single(timeline.Uses);
		}

		/// <summary>
		/// Checks that one who knows two powers wanted uses the most wanted, leaving the other unused
		/// </summary>
		[Fact]
		public void OneWhoKnowsTwoPowersUsesTheMostWanted()
		{
			PowerTimeline timeline = Group(Bit(VikingPowers.Queen) | Bit(VikingPowers.Elder));
			float[] shares = timeline.UseThrough(new List<int> { VikingPowers.Queen, VikingPowers.Elder }, 0f, 600f);
			Assert.Equal(0.5f, shares[0], 3);
			Assert.Equal(0f, shares[1], 3);
		}

		/// <summary>
		/// Checks that a power two know is used by the one who knows fewer of the others wanted, so both get used
		/// </summary>
		[Fact]
		public void TheOneWhoKnowsFewerOthersTakesAPowerBothKnow()
		{
			PowerTimeline timeline = Group(Bit(VikingPowers.Queen) | Bit(VikingPowers.Elder), Bit(VikingPowers.Elder));
			float[] shares = timeline.UseThrough(new List<int> { VikingPowers.Elder, VikingPowers.Queen }, 0f, 300f);
			Assert.Equal(1f, shares[0], 3);
			Assert.Equal(1f, shares[1], 3);
			Assert.Equal(1, timeline.Uses.Find((PowerTimeline.Use use) => use.Power == VikingPowers.Elder).User);
		}

		/// <summary>
		/// Checks that those who know a power take turns through a stretch longer than it lasts, leaving a gap once all
		/// are cooling down
		/// </summary>
		[Fact]
		public void KnowersTakeTurnsThroughALongStretch()
		{
			int elder = Bit(VikingPowers.Elder);
			PowerTimeline timeline = Group(elder, elder);
			float[] shares = timeline.UseThrough(new List<int> { VikingPowers.Elder }, 0f, 900f);
			// Two uses back to back, then neither is ready again until 1200 s
			Assert.Equal(600f / 900f, shares[0], 3);
			List<KeyValuePair<float, float>> windows = timeline.Windows(VikingPowers.Elder, 0f, 900f);
			Assert.Equal(new KeyValuePair<float, float>(0f, 300f), windows[0]);
			Assert.Equal(new KeyValuePair<float, float>(300f, 600f), windows[1]);
		}

		/// <summary>
		/// Checks that every power used is noted as one the group was under
		/// </summary>
		[Fact]
		public void FeltHoldsEveryPowerUsed()
		{
			PowerTimeline timeline = Group(Bit(VikingPowers.Elder), Bit(VikingPowers.Moder));
			timeline.UseThrough(new List<int> { VikingPowers.Elder }, 0f, 100f);
			timeline.Stretch(VikingPowers.Moder, 100f, 300f, 1.1f);
			Assert.Equal(Bit(VikingPowers.Elder) | Bit(VikingPowers.Moder), timeline.Felt());
		}
	}
}
