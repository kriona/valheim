using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's vikings in the plaza on the evening of the Harvest Festival (see CityFestival) - each standing at a spot
	/// of its own about the plaza's fire and mingling, the Jarl giving a speech beside the fire while everyone holds up
	/// their Tankard and drinks to its toast, then setting off the fireworks in the fire (see CelebrateJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The nearest a viking stands to the plaza's fire, and how far past the plaza's edge, onto the road around it,
		/// its spot can be, in meters
		/// </summary>
		private const float CelebrateFireClear = 5f;
		private const float CelebratePastPlaza = 2f;

		/// <summary>
		/// How near its spot a viking stands, in meters, and the least and most it stays at a spot before mingling on,
		/// in seconds - a game hour, the whole evening in the plaza, being 75 seconds
		/// </summary>
		private const float CelebrateReach = 1f;
		private const float MingleMin = 10f;
		private const float MingleMax = 20f;

		/// <summary>
		/// How many spots a viking tries before it settles for one CelebrateFireClear out from the fire toward it
		/// </summary>
		private const int CelebrateSpotTries = 12;

		/// <summary>
		/// How far from the fire the Jarl gives the speech, and how near it they stand to set off the fireworks, in meters
		/// </summary>
		private const float SpeechFromFire = 4f;
		private const float FireworksReach = 3f;

		/// <summary>
		/// How near the plaza's fire the Jarl has to be for the crowd to face them and hold up their Tankards through the
		/// speech, in meters
		/// </summary>
		private const float PlazaJarlReach = 12f;

		/// <summary>
		/// The seconds between the fireworks the Jarl sets off, and how likely one of the crowd is to call out as it
		/// drinks to the toast
		/// </summary>
		private const float FireworkGap = 2f;
		private const float CrowdToastChance = 0.3f;

		/// <summary>
		/// The emote a viking drinks to the toast with
		/// </summary>
		private const string ToastEmote = "toast";

		/// <summary>
		/// Finds a city viking's place in the plaza while its schedule has it celebrating
		/// </summary>
		/// <returns>The job, or null when it isn't celebrating, or its city has no plan</returns>
		private Job FindCelebrateWork()
		{
			if (CityActivity() != CitySchedule.Activity.Celebrate || CityBuilder.PlanOf(village.Zdo) == null)
			{
				return(null);
			}
			return(new CelebrateJob(this));
		}

		/// <summary>
		/// Finds the viking's city's Jarl in the plaza, loaded on this client whichever client runs them - within
		/// PlazaJarlReach of the plaza's fire
		/// </summary>
		/// <param name="fire">Where the plaza's fire burns</param>
		/// <returns>The Jarl's life, or null when they aren't there</returns>
		private VillageLife PlazaJarl(Vector3 fire)
		{
			foreach (VillageLife other in All)
			{
				if (other != null && other != this && other.nview != null && other.nview.IsValid() && !other.humanoid.IsDead() && CityProfessions.Of(other.nview.GetZDO()) == CityProfessions.Profession.Jarl && Utils.DistanceXZ(other.transform.position, fire) <= PlazaJarlReach)
				{
					return(other);
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds where the plaza's fire burns - the village's own fire, or else the plaza's middle
		/// </summary>
		/// <returns>The spot</returns>
		private Vector3 PlazaFireSpot()
		{
			Fireplace fire = village.Fire();
			if (fire != null)
			{
				return(fire.transform.position);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			return(new Vector3(anchor.x, village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y), anchor.z));
		}

		/// <summary>
		/// Picks a spot in the plaza to celebrate at - anywhere on it or the road around it, CelebrateFireClear from the
		/// fire
		/// </summary>
		/// <returns>The spot</returns>
		private Vector3 CelebrateSpot()
		{
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector3 fire = PlazaFireSpot();
			CityLayout.Box plaza = plan.Layout.Plaza.Grow(CelebratePastPlaza);
			for (int i = 0; i < CelebrateSpotTries; i++)
			{
				Vector2 local = new Vector2(Random.Range(plaza.Min.x, plaza.Max.x), Random.Range(plaza.Min.y, plaza.Max.y));
				Vector3 spot = new Vector3(anchor.x + local.x, level, anchor.z + local.y);
				if (Utils.DistanceXZ(spot, fire) >= CelebrateFireClear)
				{
					return(spot);
				}
			}
			return(fire + AwayFromFire(fire) * CelebrateFireClear);
		}

		/// <summary>
		/// Works out the way from the plaza's fire to the viking, flat
		/// </summary>
		/// <param name="fire">Where the fire burns</param>
		/// <returns>The way, a unit vector</returns>
		private Vector3 AwayFromFire(Vector3 fire)
		{
			Vector3 away = transform.position - fire;
			away.y = 0f;
			return((away.sqrMagnitude < 0.01f) ? Vector3.forward : away.normalized);
		}

		/// <summary>
		/// Holds up the viking's Tankard, or its Horn of Celebration, in its hand
		/// </summary>
		private void RaiseTankard()
		{
			ItemDrop.ItemData tankard = ((viking != null) ? viking.OwnTankard() : null);
			if (tankard != null && !humanoid.IsItemEquiped(tankard))
			{
				humanoid.EquipItem(tankard, false);
			}
		}

		/// <summary>
		/// Puts the viking's Tankard back at its belt when it's holding it
		/// </summary>
		private void LowerTankard()
		{
			ItemDrop.ItemData tankard = ((viking != null) ? viking.OwnTankard() : null);
			if (tankard != null && humanoid.IsItemEquiped(tankard))
			{
				humanoid.UnequipItem(tankard, false);
			}
		}

		/// <summary>
		/// Picks the Jarl's line of the speech - the opening, the harvest, thanks or a prayer, and the toast
		/// </summary>
		/// <param name="line">The line's index (see CityFestival.SpeechLineAt)</param>
		/// <param name="lowOnFood">Whether the city is low on food</param>
		/// <returns>The line</returns>
		private string SpeechLine(int line, bool lowOnFood)
		{
			switch (line)
			{
				case 0:
					return(LineMemory.ChooseFor(humanoid, FestivalSpeech.JarlOpening));
				case 1:
					return(LineMemory.ChooseFor(humanoid, (lowOnFood ? FestivalSpeech.JarlLowHarvest : FestivalSpeech.JarlGoodHarvest)));
				case 2:
					return(LineMemory.ChooseFor(humanoid, (lowOnFood ? FestivalSpeech.JarlPrayer : FestivalSpeech.JarlThanks)));
				default:
					return(LineMemory.ChooseFor(humanoid, FestivalSpeech.JarlToast));
			}
		}

		/// <summary>
		/// Celebrating in the plaza - walking to a spot about the fire, standing there facing it, and mingling on to
		/// another spot after a while, until its schedule has it doing something else. Through the Jarl's speech everyone
		/// stays put holding up their Tankard, facing the Jarl, and drinks to the toast; the Jarl gives it from a spot
		/// beside the fire and keeps to it, then at FireworksHour walks up to the fire and sets off the fireworks they
		/// carry one at a time, mingling after
		/// </summary>
		private class CelebrateJob : Job
		{
			private bool jarl;
			private bool lowOnFood;
			private Vector3 spot;
			private bool settled;
			private float mingleAt;
			private int saidLine = -1;
			private bool toasted;
			private bool fireworksCalled;
			private bool fireworksRefused;
			private float nextFirework;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			public CelebrateJob(VillageLife owner) : base(owner)
			{
			}

			/// <summary>
			/// Picks its first spot - for the Jarl before the speech is over, the spot to give it from
			/// </summary>
			public override void Begin()
			{
				jarl = life.IsCityJarl();
				if (jarl && Hour() < CityFestival.SpeechEndHour)
				{
					Vector3 fire = life.PlazaFireSpot();
					spot = fire + life.AwayFromFire(fire) * SpeechFromFire;
					lowOnFood = (CityFood.Of(life.village, VillageChests(life.village)) != CityFood.Level.Enough);
				}
				else
				{
					spot = life.CelebrateSpot();
				}
				Plugin.Log.LogInfo("City: " + life.LogName() + " goes to the plaza to celebrate");
				TestLog.Count("City celebrations", "went to the plaza");
			}

			/// <summary>
			/// Lowers its Tankard when it's still holding it up
			/// </summary>
			public override void End()
			{
				life.LowerTankard();
			}

			/// <summary>
			/// Gets the hour of the game's day
			/// </summary>
			/// <returns>The hour, 0 to 24</returns>
			private static float Hour()
			{
				return(EnvMan.instance.GetDayFraction() * 24f);
			}

			/// <summary>
			/// Walks to its spot, then stands there - through the speech holding up its Tankard, and otherwise facing the
			/// fire until it's time to mingle on - with the Jarl giving the speech and setting off the fireworks
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once its schedule has it doing something else</returns>
			public override bool Tick(float dt)
			{
				if (life.CityActivity() != CitySchedule.Activity.Celebrate)
				{
					return(true);
				}
				float hour = Hour();
				if (jarl && !fireworksRefused && CityFestival.FireworksDue(hour) && life.HeldFireworks().Count > 0)
				{
					SetOffFireworks(dt);
					return(false);
				}
				if (!settled)
				{
					life.LowerTankard();
					if (Utils.DistanceXZ(life.transform.position, spot) > CelebrateReach)
					{
						life.Go(dt, spot, CelebrateReach * 0.8f, false);
						if (!life.moveFailed)
						{
							return(false);
						}
						life.moveFailed = false;
					}
					settled = true;
					mingleAt = Time.time + Random.Range(MingleMin, MingleMax);
				}
				life.ai.StopMoving();
				int line = CityFestival.SpeechLineAt(hour);
				Vector3 fire = life.PlazaFireSpot();
				VillageLife speaker = (jarl ? life : ((line >= 0) ? life.PlazaJarl(fire) : null));
				if (speaker == null)
				{
					line = -1;
				}
				if (jarl)
				{
					life.Face(life.transform.position + life.AwayFromFire(fire));
				}
				else
				{
					life.Face((line >= 0) ? speaker.transform.position : fire);
				}
				if (line < 0)
				{
					life.LowerTankard();
					// The Jarl keeps to their spot beside the fire until the fireworks
					if ((!jarl || hour >= CityFestival.FireworksHour) && Time.time >= mingleAt)
					{
						spot = life.CelebrateSpot();
						settled = false;
					}
					return(false);
				}
				life.RaiseTankard();
				if (jarl && line != saidLine)
				{
					saidLine = line;
					VikingSpeech.SayFirst(life.humanoid, life.SpeechLine(line, lowOnFood), VikingSpeech.TalkTime, VikingSpeech.CallCull);
					Plugin.Log.LogInfo("City: " + life.LogName() + " gives line " + (line + 1) + " of the festival's speech");
					TestLog.Count("City celebrations", "speech lines");
				}
				if (CityFestival.Toasting(hour) && !toasted)
				{
					toasted = true;
					VikingPoses.Emote(life.humanoid, ToastEmote);
					if (!jarl && Random.value < CrowdToastChance)
					{
						VikingSpeech.Say(life.humanoid, LineMemory.ChooseFor(life.humanoid, FestivalSpeech.CrowdToast), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
					}
				}
				return(false);
			}

			/// <summary>
			/// Has the Jarl walk up to the plaza's fire and set off the fireworks they carry one at a time, FireworkGap
			/// seconds apart, calling out as the first goes up - while the fire burns
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			private void SetOffFireworks(float dt)
			{
				life.LowerTankard();
				Fireplace fire = life.village.Fire();
				if (fire == null || !fire.IsBurning())
				{
					life.ai.StopMoving();
					return;
				}
				if (Utils.DistanceXZ(life.transform.position, fire.transform.position) > FireworksReach)
				{
					life.Go(dt, fire.transform.position, FireworksReach * 0.8f, false);
					if (!life.moveFailed)
					{
						return;
					}
					life.moveFailed = false;
				}
				life.Face(fire.transform.position);
				if (Time.time < nextFirework)
				{
					return;
				}
				nextFirework = Time.time + FireworkGap;
				if (!fireworksCalled)
				{
					fireworksCalled = true;
					VikingSpeech.SayFirst(life.humanoid, LineMemory.ChooseFor(life.humanoid, FestivalSpeech.JarlFireworks), VikingSpeech.TalkTime, VikingSpeech.CallCull);
				}
				VikingPoses.Interact(life.humanoid);
				if (!life.SetOffFirework(fire))
				{
					// The rest are put back after the festival
					fireworksRefused = true;
					Plugin.Log.LogInfo("City: " + life.LogName() + " has no fireworks the plaza's fire takes");
				}
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Celebrate in the plaza" + (settled ? "" : ", on the way"));
			}
		}
	}
}
