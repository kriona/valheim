using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules of a city's Viking bringing food to a player who respawned in its Player House (see
	/// CityRespawnAid)
	/// </summary>
	public class CityRespawnAidTests
	{
		/// <summary>
		/// Checks that the Jarl near the player brings it unless hosting an envoy, at a ceremony or asleep, whatever else
		/// it's doing
		/// </summary>
		[Fact]
		public void JarlBringsItUnlessBusy()
		{
			Assert.Equal(CityRespawnAid.Rank.Jarl, CityRespawnAid.RankOf(true, false, false, false, CitySchedule.Activity.Work, false, false, 10f));
			Assert.Equal(CityRespawnAid.Rank.Jarl, CityRespawnAid.RankOf(true, false, false, true, CitySchedule.Activity.Tavern, false, false, CityRespawnAid.JarlReach));
			Assert.Null(CityRespawnAid.RankOf(true, true, false, false, CitySchedule.Activity.Work, false, true, 10f));
			Assert.Null(CityRespawnAid.RankOf(true, false, true, false, CitySchedule.Activity.Free, false, true, 10f));
			Assert.Null(CityRespawnAid.RankOf(true, false, false, false, CitySchedule.Activity.Celebrate, false, true, 10f));
		}

		/// <summary>
		/// Checks that the Jarl farther than JarlReach from the player is ranked like any other Viking - a PC Jarl in its
		/// free time as one with free time, and otherwise not at all
		/// </summary>
		[Fact]
		public void FarJarlIsRankedLikeAnyone()
		{
			float far = CityRespawnAid.JarlReach + 1f;
			Assert.Equal(CityRespawnAid.Rank.FreeTime, CityRespawnAid.RankOf(true, false, false, false, CitySchedule.Activity.Free, false, true, far));
			Assert.Null(CityRespawnAid.RankOf(true, false, false, false, CitySchedule.Activity.Work, false, true, far));
			Assert.Null(CityRespawnAid.RankOf(true, false, false, false, CitySchedule.Activity.Free, false, false, far));
			Assert.Null(CityRespawnAid.RankOf(true, false, false, true, CitySchedule.Activity.Free, false, true, far));
		}

		/// <summary>
		/// Checks that a PC Viking brings it in its free time when it may leave what it's doing, and an NPC Viking never
		/// </summary>
		[Fact]
		public void PCVikingWithFreeTimeBringsIt()
		{
			Assert.Equal(CityRespawnAid.Rank.FreeTime, CityRespawnAid.RankOf(false, false, false, false, CitySchedule.Activity.Free, false, true, 10f));
			Assert.Equal(CityRespawnAid.Rank.FreeTime, CityRespawnAid.RankOf(false, false, false, false, CitySchedule.Activity.Free, false, true, 500f));
			Assert.Null(CityRespawnAid.RankOf(false, false, false, false, CitySchedule.Activity.Free, false, false, 10f));
			Assert.Null(CityRespawnAid.RankOf(false, false, false, true, CitySchedule.Activity.Free, false, true, 10f));
			Assert.Null(CityRespawnAid.RankOf(false, false, false, false, CitySchedule.Activity.Work, false, true, 10f));
			Assert.Null(CityRespawnAid.RankOf(false, false, false, false, CitySchedule.Activity.Tavern, false, true, 10f));
			Assert.Null(CityRespawnAid.RankOf(false, false, true, false, CitySchedule.Activity.Free, false, true, 10f));
		}

		/// <summary>
		/// Checks that only a Watch Viking patrolling the streets on its shift brings it among those at work
		/// </summary>
		[Fact]
		public void StreetPatrolBringsIt()
		{
			Assert.Equal(CityRespawnAid.Rank.StreetPatrol, CityRespawnAid.RankOf(false, false, false, false, CitySchedule.Activity.Work, true, true, 10f));
			Assert.Null(CityRespawnAid.RankOf(false, false, false, false, CitySchedule.Activity.Sleep, true, true, 10f));
			Assert.Null(CityRespawnAid.RankOf(false, false, false, false, null, true, true, 10f));
		}

		/// <summary>
		/// Checks that the Jarl is picked first, then a Viking with free time, then the street patrol, and the nearer of
		/// two alike
		/// </summary>
		[Fact]
		public void PicksByRankThenDistance()
		{
			Assert.True(CityRespawnAid.Before(CityRespawnAid.Rank.Jarl, 200f, CityRespawnAid.Rank.FreeTime, 5f));
			Assert.True(CityRespawnAid.Before(CityRespawnAid.Rank.FreeTime, 200f, CityRespawnAid.Rank.StreetPatrol, 5f));
			Assert.False(CityRespawnAid.Before(CityRespawnAid.Rank.StreetPatrol, 5f, CityRespawnAid.Rank.FreeTime, 200f));
			Assert.True(CityRespawnAid.Before(CityRespawnAid.Rank.FreeTime, 10f, CityRespawnAid.Rank.FreeTime, 20f));
			Assert.False(CityRespawnAid.Before(CityRespawnAid.Rank.FreeTime, 20f, CityRespawnAid.Rank.FreeTime, 10f));
		}

		/// <summary>
		/// Checks how many of an item a helper still fetches
		/// </summary>
		[Fact]
		public void FetchesWhatItsShortOf()
		{
			Assert.Equal(CityRespawnAid.Each, CityRespawnAid.Short(0));
			Assert.Equal(1, CityRespawnAid.Short(CityRespawnAid.Each - 1));
			Assert.Equal(0, CityRespawnAid.Short(CityRespawnAid.Each));
			Assert.Equal(0, CityRespawnAid.Short(9));
		}

		/// <summary>
		/// Checks that a helper gives what it fetched first, then its own, and never more than Each
		/// </summary>
		[Fact]
		public void GivesFetchedBeforeItsOwn()
		{
			CityRespawnAid.Split(2, 5, out int fromCarried, out int fromOwn);
			Assert.Equal(2, fromCarried);
			Assert.Equal(0, fromOwn);
			CityRespawnAid.Split(1, 5, out fromCarried, out fromOwn);
			Assert.Equal(1, fromCarried);
			Assert.Equal(1, fromOwn);
			CityRespawnAid.Split(0, 1, out fromCarried, out fromOwn);
			Assert.Equal(0, fromCarried);
			Assert.Equal(1, fromOwn);
			CityRespawnAid.Split(4, 0, out fromCarried, out fromOwn);
			Assert.Equal(CityRespawnAid.Each, fromCarried);
			Assert.Equal(0, fromOwn);
		}

		/// <summary>
		/// Checks that each of the five items is brought, two of each
		/// </summary>
		[Fact]
		public void BringsTwoOfEachItem()
		{
			Assert.Equal(2, CityRespawnAid.Each);
			Assert.Equal(new[] { "CookedLoxMeat", CityFood.CookedDeerMeat, "Bread", "MeadHealthMedium", "MeadStaminaMedium" }, CityRespawnAid.Items(CityFood.Diet.Deer));
			Assert.Equal(new[] { "CookedLoxMeat", "OnionSoup", "Bread", "MeadHealthMedium", "MeadStaminaMedium" }, CityRespawnAid.Items(CityFood.Diet.Feast));
			foreach (CityFood.Diet diet in new[] { CityFood.Diet.Mistlands, CityFood.Diet.MistlandsFeast })
			{
				Assert.Equal(new[] { CityFood.CookedSeekerMeat, CityFood.CookedHareMeat, CityFood.CookedFish, "MeadHealthMajor", "MeadStaminaMedium" }, CityRespawnAid.Items(diet));
			}
		}

		/// <summary>
		/// Checks that a game hour is a 24th of the day's length
		/// </summary>
		[Fact]
		public void GameHourIsADaysTwentyFourth()
		{
			Assert.Equal(75f, CityRespawnAid.HourSeconds(1800f), 3);
		}

		/// <summary>
		/// Checks that something thrown at the speed worked out lands where it's aimed after its flight
		/// </summary>
		[Fact]
		public void ThrowLandsWhereAimed()
		{
			Vector3 from = new Vector3(1f, 31.3f, 2f);
			Vector3 to = new Vector3(3f, 30.2f, -1f);
			float gravity = -9.81f;
			float time = 0.6f;
			Vector3 speed = CityRespawnAid.ThrowVelocity(from, to, gravity, time);
			Vector3 landed = from + speed * time + new Vector3(0f, 0.5f * gravity * time * time, 0f);
			Assert.Equal(to.x, landed.x, 3);
			Assert.Equal(to.y, landed.y, 3);
			Assert.Equal(to.z, landed.z, 3);
		}
	}
}
