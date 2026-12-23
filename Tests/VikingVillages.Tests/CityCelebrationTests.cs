using Activity = VikingVillages.CitySchedule.Activity;
using Stage = VikingVillages.CityCelebration.Stage;
using Step = VikingVillages.CityCelebration.Step;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a city's celebrations move from stage to stage, and when one can be prepared
	/// </summary>
	public class CityCelebrationTests
	{
		/// <summary>
		/// Checks that a Harvest Festival comes the day after its preparation began, only once every viking is home and
		/// before noon, then cleans up the next day and ends the day after that
		/// </summary>
		[Fact]
		public void HarvestFestivalRunsItsCourse()
		{
			Assert.Equal(Stage.PrepareHarvest, CityCelebration.Next(Stage.PrepareHarvest, 10, 10, 8f, 0, true).Stage);
			Assert.Equal(Stage.PrepareHarvest, CityCelebration.Next(Stage.PrepareHarvest, 10, 11, 8f, 0, false).Stage);
			Assert.Equal(Stage.PrepareHarvest, CityCelebration.Next(Stage.PrepareHarvest, 10, 11, 13f, 0, true).Stage);
			Step festival = CityCelebration.Next(Stage.PrepareHarvest, 10, 12, 8f, 0, true);
			Assert.Equal(Stage.Harvest, festival.Stage);
			Assert.Equal(12, festival.Day);
			Assert.Equal(Stage.Harvest, CityCelebration.Next(Stage.Harvest, 12, 12, 23f, 0, true).Stage);
			Step cleanUp = CityCelebration.Next(Stage.Harvest, 12, 13, 0.1f, 0, true);
			Assert.Equal(Stage.CleanUp, cleanUp.Stage);
			Assert.Equal(13, cleanUp.Day);
			Assert.Equal(Stage.CleanUp, CityCelebration.Next(Stage.CleanUp, 13, 13, 20f, 0, true).Stage);
			Assert.Equal(Stage.None, CityCelebration.Next(Stage.CleanUp, 13, 14, 1f, 0, true).Stage);
		}

		/// <summary>
		/// Checks that 2 deaths call a Harvest Festival off, with the Clean Up Celebration waiting for the next day, and
		/// that 1 doesn't
		/// </summary>
		[Fact]
		public void DeathsCallTheFestivalOff()
		{
			Assert.Equal(Stage.PrepareHarvest, CityCelebration.Next(Stage.PrepareHarvest, 10, 10, 15f, 1, true).Stage);
			Step calledOff = CityCelebration.Next(Stage.PrepareHarvest, 10, 10, 15f, 2, true);
			Assert.Equal(Stage.CleanUp, calledOff.Stage);
			Assert.Equal(11, calledOff.Day);
			Assert.Equal(Stage.None, CityCelebration.Current(calledOff.Stage, calledOff.Day, 10));
			Assert.Equal(Stage.CleanUp, CityCelebration.Current(calledOff.Stage, calledOff.Day, 11));
			Step festivalOff = CityCelebration.Next(Stage.Harvest, 12, 12, 21f, 2, true);
			Assert.Equal(Stage.CleanUp, festivalOff.Stage);
			Assert.Equal(13, festivalOff.Day);
		}

		/// <summary>
		/// Checks that deaths call a wedding off until the next day, with no Clean Up Celebration, and that a wedding
		/// held cleans up the next day
		/// </summary>
		[Fact]
		public void DeathsCallTheWeddingOff()
		{
			Assert.Equal(Stage.None, CityCelebration.Next(Stage.PrepareWedding, 10, 10, 15f, 2, true).Stage);
			Assert.Equal(Stage.None, CityCelebration.Next(Stage.Wedding, 11, 11, 17f, 2, true).Stage);
			Assert.Equal(Stage.Wedding, CityCelebration.Next(Stage.PrepareWedding, 10, 11, 9f, 0, true).Stage);
			Step cleanUp = CityCelebration.Next(Stage.Wedding, 11, 12, 1f, 0, true);
			Assert.Equal(Stage.CleanUp, cleanUp.Stage);
			Assert.Equal(12, cleanUp.Day);
		}

		/// <summary>
		/// Checks that a city prepares for a Harvest Festival only once it has waited 6 days, with no celebration on, the
		/// food for it and the coins for its show - 10 fireworks and a finale of 2 more and a thunderstone, or 5 and the
		/// finale when it's low on food
		/// </summary>
		[Fact]
		public void PreparesWhenReady()
		{
			Assert.False(CityCelebration.Settled(-1, 30));
			Assert.False(CityCelebration.Settled(10, 15));
			Assert.True(CityCelebration.Settled(10, 16));
			Assert.True(CityCelebration.CanPrepareHarvest(Stage.None, true, true, false, 770));
			Assert.False(CityCelebration.CanPrepareHarvest(Stage.None, true, true, false, 769));
			Assert.True(CityCelebration.CanPrepareHarvest(Stage.None, true, true, true, 470));
			Assert.False(CityCelebration.CanPrepareHarvest(Stage.None, true, true, true, 469));
			Assert.False(CityCelebration.CanPrepareHarvest(Stage.None, true, false, true, 1000));
			Assert.False(CityCelebration.CanPrepareHarvest(Stage.None, false, true, false, 1000));
			Assert.False(CityCelebration.CanPrepareHarvest(Stage.CleanUp, true, true, false, 1000));
		}

		/// <summary>
		/// Checks that a city's guests are in the plaza from 21:00 to 22:00 on the Harvest Festival's day and from 17:00
		/// to 18:20 on a wedding's, in a tavern after, and keep their own evening on any other day
		/// </summary>
		/// <param name="stage">The celebration's stage, as a number</param>
		/// <param name="hour">The hour of the day</param>
		/// <param name="expected">What the guest does, as a number</param>
		[Theory]
		[InlineData((int)Stage.None, 17.5f, (int)Activity.Free)]
		[InlineData((int)Stage.None, 21.5f, (int)Activity.Tavern)]
		[InlineData((int)Stage.CleanUp, 21.5f, (int)Activity.Tavern)]
		[InlineData((int)Stage.Harvest, 17.5f, (int)Activity.Free)]
		[InlineData((int)Stage.Harvest, 20.9f, (int)Activity.Tavern)]
		[InlineData((int)Stage.Harvest, 21f, (int)Activity.Celebrate)]
		[InlineData((int)Stage.Harvest, 21.9f, (int)Activity.Celebrate)]
		[InlineData((int)Stage.Harvest, 22.1f, (int)Activity.Tavern)]
		[InlineData((int)Stage.Harvest, 23f, (int)Activity.Sleep)]
		[InlineData((int)Stage.Wedding, 16.9f, (int)Activity.Free)]
		[InlineData((int)Stage.Wedding, 17f, (int)Activity.Celebrate)]
		[InlineData((int)Stage.Wedding, 18.3f, (int)Activity.Celebrate)]
		[InlineData((int)Stage.Wedding, 18.5f, (int)Activity.Tavern)]
		[InlineData((int)Stage.Wedding, 23f, (int)Activity.Sleep)]
		public void GuestsJoinThePlaza(int stage, float hour, int expected)
		{
			Assert.Equal((Activity)expected, CityCelebration.GuestAt((Stage)stage, hour, true));
		}

		/// <summary>
		/// Checks that a wedding is prepared once the couple have been engaged 3 days and the city has the coins for its
		/// show - 5 fireworks and a finale of 2 more and a thunderstone - with nothing else on and nothing ended or called
		/// off today
		/// </summary>
		[Fact]
		public void PreparesAWeddingWhenReady()
		{
			Assert.True(CityCelebration.CanPrepareWedding(Stage.None, 7, 10, 7, 470));
			Assert.False(CityCelebration.CanPrepareWedding(Stage.None, 7, 10, 8, 470));
			Assert.False(CityCelebration.CanPrepareWedding(Stage.None, 7, 10, 7, 469));
			Assert.False(CityCelebration.CanPrepareWedding(Stage.None, 10, 10, 2, 300));
			Assert.False(CityCelebration.CanPrepareWedding(Stage.PrepareHarvest, 7, 10, 2, 1000));
		}
	}
}
