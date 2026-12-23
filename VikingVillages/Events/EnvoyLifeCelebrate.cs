using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A Dvergr traveler, or one of a wandering trader's Dvergr, keeping a city's evening as its guest - in a tavern's
	/// chair (see RunTavernNight), and in the plaza for the Harvest Festival or a wedding, standing about and mingling
	/// with the crowd there the way a viking guest does (see VillageLife.CelebrateJob), with no cap or Tankard
	/// </summary>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// Its spot in the plaza, whether the celebration is a wedding, and the middle of the couple marrying, which it
		/// keeps clear of and faces
		/// </summary>
		private Vector3 celebrateSpot;
		private bool atWedding;
		private Vector3 celebrateCouple;

		/// <summary>
		/// Works out what it does now as a city's guest, with the city's celebration today (see CityCelebration.GuestAt)
		/// </summary>
		/// <returns>What it does</returns>
		private CitySchedule.Activity GuestActivity()
		{
			return(CityCelebration.GuestAt(CityCelebration.Of(village), EnvMan.instance.GetDayFraction() * 24f, true));
		}

		/// <summary>
		/// Checks whether it's to be in the plaza celebrating now - a city's guest, with no raid on and the city's plan
		/// there to find the plaza by
		/// </summary>
		/// <returns>True when it is</returns>
		private bool Celebrates()
		{
			return(IsTraveler() && village.IsCity() && EnvMan.instance != null && GuestActivity() == CitySchedule.Activity.Celebrate && !VillageRaids.On(village) && CityBuilder.PlanOf(village.Zdo) != null);
		}

		/// <summary>
		/// Checks whether it drops what it's doing for the plaza - standing about, strolling, petting an animal, sitting a
		/// while in a tavern, or standing at its stall or walking back to it
		/// </summary>
		/// <returns>True when it does</returns>
		private bool DropsForCelebration()
		{
			bool drops = (doing == Doing.Idle || doing == Doing.Stroll || doing == Doing.Pet || doing == Doing.TavernSit || doing == Doing.PartyStall || doing == Doing.PartyKeepBy);
			return(drops && Celebrates());
		}

		/// <summary>
		/// Starts it on a city's evening when it's time for it - the plaza for a celebration, or a tavern for the evening
		/// and night
		/// </summary>
		/// <returns>False when it's neither</returns>
		private bool ChooseGuestEvening()
		{
			if (Celebrates())
			{
				StartCelebrating();
				return(true);
			}
			CitySchedule.Activity activity = GuestActivity();
			if (activity == CitySchedule.Activity.Tavern || activity == CitySchedule.Activity.Sleep)
			{
				SetDoing(Doing.TavernNight);
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Starts it for the plaza, picking its first spot there
		/// </summary>
		private void StartCelebrating()
		{
			CityCelebration.Stage stage = CityCelebration.Of(village);
			atWedding = (stage == CityCelebration.Stage.Wedding);
			if (atWedding)
			{
				VillageLife.CeremonySpots(village, out Vector3 _, out celebrateCouple, out Vector3 _);
			}
			PickCelebrateSpot();
			Plugin.Log.LogInfo("City: " + LogName() + " goes to the plaza to celebrate, as a guest at the " + CityCelebration.Describe(stage));
			TestLog.Count("City celebrations", "went to the plaza for the " + CityCelebration.Describe(stage));
		}

		/// <summary>
		/// Picks a spot in the plaza and sets off for it (see VillageLife.CelebrateSpot)
		/// </summary>
		private void PickCelebrateSpot()
		{
			celebrateSpot = VillageLife.CelebrateSpot(village, transform.position, (atWedding ? (Vector3?)celebrateCouple : null));
			until = -1f;
			SetDoing(Doing.Celebrate);
		}

		/// <summary>
		/// Celebrates in the plaza - walking to its spot and standing there, mingling on to another after a while, until
		/// the celebration is over for it. It keeps still facing the Jarl through the festival's speech, and the couple
		/// through a wedding's ceremony, once it's at its spot
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunCelebrate(float dt)
		{
			if (!Celebrates())
			{
				SetDoing(Doing.Choose);
				return;
			}
			if (until < 0f)
			{
				if (!Walk(dt, celebrateSpot, VillageLife.CelebrateReach))
				{
					return;
				}
				until = Time.time + Random.Range(VillageLife.MingleMin, VillageLife.MingleMax);
			}
			float hour = EnvMan.instance.GetDayFraction() * 24f;
			Vector3 fire = VillageLife.PlazaFireSpot(village);
			bool still;
			if (atWedding)
			{
				still = (hour >= CityWedding.CeremonyHour && hour < CityWedding.FireworksHour);
				Face(celebrateCouple);
			}
			else
			{
				VillageLife jarl = ((CityFestival.SpeechLineAt(hour) >= 0) ? VillageLife.PlazaJarl(fire) : null);
				still = (jarl != null);
				Face((jarl != null) ? jarl.transform.position : fire);
			}
			if ((!still || walkFailed) && Time.time >= until)
			{
				PickCelebrateSpot();
			}
		}
	}
}
