using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's vikings in the plaza for a celebration (see CelebrateJob) - on the evening of the Harvest Festival (see
	/// CityFestival) each standing at a spot of its own about the plaza's fire and mingling, the Jarl giving a speech
	/// beside the fire while everyone holds up their Tankard and drinks to its toast, then setting off the fireworks in the
	/// fire; and on a wedding's day (see CityWedding) the Jarl at the maypole and the couple before them, facing each
	/// other, for the ceremony - the speech, the vows with everyone else's Tankards up, the Jarl naming them wed and their
	/// kiss - then the fireworks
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
		/// in seconds - a game hour being 75 seconds
		/// </summary>
		internal const float CelebrateReach = 1f;
		internal const float MingleMin = 10f;
		internal const float MingleMax = 20f;

		/// <summary>
		/// How many spots a viking tries before it settles for one CelebrateFireClear out from the fire toward it
		/// </summary>
		private const int CelebrateSpotTries = 12;

		/// <summary>
		/// How far from the fire the Jarl gives the festival's speech, and how near it they stand to set off the
		/// fireworks, in meters
		/// </summary>
		private const float SpeechFromFire = 4f;
		private const float FireworksReach = 3f;

		/// <summary>
		/// At a wedding, how far out from the maypole the Jarl stands, how far past the Jarl the couple stand, how far
		/// apart they stand, and how far from the couple the crowd keeps, in meters
		/// </summary>
		private const float JarlFromMaypole = 1.5f;
		private const float CoupleFromJarl = 2f;
		private const float CoupleApart = 1.4f;
		private const float CeremonyClear = 4f;

		/// <summary>
		/// How near each other the couple step in to kiss, in meters, and the most seconds they step in for, since their
		/// bodies may keep them farther apart - the kiss leans them in the rest of the way (see KissPose)
		/// </summary>
		private const float KissApart = 0.5f;
		private const float KissStepTime = 1.5f;

		/// <summary>
		/// How near the spot the Jarl speaks from they have to be for the crowd to face them and hold up their Tankards,
		/// in meters
		/// </summary>
		private const float PlazaJarlReach = 12f;

		/// <summary>
		/// The seconds between the fireworks the Jarl sets off, the seconds more they wait before the finale, and how likely
		/// one of the crowd is to call out as it drinks to the toast or cheers the kiss
		/// </summary>
		private const float FireworkGap = 2f;
		private const float FinaleWait = 4f;
		private const float CrowdToastChance = 0.3f;

		/// <summary>
		/// The emotes a viking drinks to the toast with, and cheers a wedding's kiss with
		/// </summary>
		private const string ToastEmote = "toast";
		private const string CheerEmote = "cheer";

		/// <summary>
		/// The maypole's prefab, which a wedding is held before
		/// </summary>
		private const string MaypolePrefab = "piece_maypole";

		/// <summary>
		/// What a viking does at a celebration in the plaza
		/// </summary>
		private enum CelebrateRole
		{
			Crowd,
			Jarl,
			Couple
		}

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
		/// Finds a city's Jarl near a spot, loaded on this client whichever client runs them - within PlazaJarlReach of it
		/// </summary>
		/// <param name="at">The spot the Jarl speaks from</param>
		/// <returns>The Jarl's life, or null when they aren't there</returns>
		internal static VillageLife PlazaJarl(Vector3 at)
		{
			foreach (VillageLife other in All)
			{
				if (other != null && other.nview != null && other.nview.IsValid() && !other.humanoid.IsDead() && CityProfessions.Of(other.nview.GetZDO()) == CityProfessions.Profession.Jarl && Utils.DistanceXZ(other.transform.position, at) <= PlazaJarlReach)
				{
					return(other);
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds where the plaza's fire burns - the village's own fire, or else the plaza's middle
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The spot</returns>
		internal static Vector3 PlazaFireSpot(Village village)
		{
			Fireplace fire = village.Fire();
			if (fire != null)
			{
				return(fire.transform.position);
			}
			return(PlazaMiddle(village));
		}

		/// <summary>
		/// Finds the plaza's middle, on the city's level ground
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The spot</returns>
		private static Vector3 PlazaMiddle(Village village)
		{
			Vector3 anchor = village.Zdo.GetPosition();
			return(new Vector3(anchor.x, village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y), anchor.z));
		}

		/// <summary>
		/// Finds the plaza's maypole, loaded on this client - or else the plaza's fire, which a wedding is held before in
		/// its place
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>Where it stands</returns>
		private static Vector3 MaypoleSpot(Village village)
		{
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			Vector3 anchor = village.Zdo.GetPosition();
			CityLayout.Box plaza = plan.Layout.Plaza.Grow(CelebratePastPlaza);
			int prefab = MaypolePrefab.GetStableHashCode();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				if (instance.Key == null || instance.Key.GetPrefab() != prefab || instance.Value == null)
				{
					continue;
				}
				Vector3 at = instance.Value.transform.position;
				if (plaza.Contains(new Vector2(at.x - anchor.x, at.z - anchor.z)))
				{
					return(at);
				}
			}
			return(PlazaFireSpot(village));
		}

		/// <summary>
		/// Works out where the wedding party stand - the Jarl out from the maypole toward the plaza's middle, or past the
		/// fire when the maypole stands there, and the couple's middle further out, the way they stand apart across it
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="jarl">Where the Jarl stands</param>
		/// <param name="couple">The couple's middle</param>
		/// <param name="across">The way the couple stand apart, flat</param>
		internal static void CeremonySpots(Village village, out Vector3 jarl, out Vector3 couple, out Vector3 across)
		{
			Vector3 maypole = MaypoleSpot(village);
			Vector3 outward = PlazaMiddle(village) - maypole;
			outward.y = 0f;
			if (outward.sqrMagnitude < 1f)
			{
				outward = Vector3.forward;
			}
			outward.Normalize();
			jarl = maypole + outward * JarlFromMaypole;
			couple = jarl + outward * CoupleFromJarl;
			across = new Vector3(-outward.z, 0f, outward.x);
		}

		/// <summary>
		/// Picks a spot in the plaza to celebrate at - anywhere on it or the road around it, CelebrateFireClear from the
		/// fire, and at a wedding CeremonyClear from the couple
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="from">Where the one celebrating is</param>
		/// <param name="clearOf">The couple's middle to keep clear of, or null</param>
		/// <returns>The spot</returns>
		internal static Vector3 CelebrateSpot(Village village, Vector3 from, Vector3? clearOf)
		{
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector3 fire = PlazaFireSpot(village);
			CityLayout.Box plaza = plan.Layout.Plaza.Grow(CelebratePastPlaza);
			for (int i = 0; i < CelebrateSpotTries; i++)
			{
				Vector2 local = new Vector2(Random.Range(plaza.Min.x, plaza.Max.x), Random.Range(plaza.Min.y, plaza.Max.y));
				Vector3 spot = new Vector3(anchor.x + local.x, level, anchor.z + local.y);
				if (Utils.DistanceXZ(spot, fire) >= CelebrateFireClear && (!clearOf.HasValue || Utils.DistanceXZ(spot, clearOf.Value) >= CeremonyClear))
				{
					return(spot);
				}
			}
			return(fire + AwayFromFire(fire, from) * CelebrateFireClear);
		}

		/// <summary>
		/// Works out the way from the plaza's fire to a spot, flat
		/// </summary>
		/// <param name="fire">Where the fire burns</param>
		/// <param name="to">The spot</param>
		/// <returns>The way, a unit vector</returns>
		private static Vector3 AwayFromFire(Vector3 fire, Vector3 to)
		{
			Vector3 away = to - fire;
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
		/// Picks the Jarl's line of the festival's speech - the opening, the harvest, thanks or a prayer, and the toast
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
		/// Celebrating in the plaza - walking to its spot, standing there and mingling on to another spot after a while,
		/// until its schedule has it doing something else. At the Harvest Festival the Jarl gives the speech from beside
		/// the fire and keeps to it, everyone else facing them and holding up their Tankard through it, and all drinking
		/// to its toast. At a wedding the Jarl and the couple keep to their spots before the maypole, the couple facing
		/// each other and everyone else them, and the crowd keeps still through the ceremony, holding up their Tankards
		/// through the vows and cheering the kiss. At the fireworks' hour the Jarl walks up to the fire and sets off the
		/// fireworks they carry one at a time, and the wedding party mingle after
		/// </summary>
		private class CelebrateJob : Job
		{
			private CityCelebration.Stage stage;
			private CelebrateRole role;
			private bool inCouple;
			private bool firstOfCouple;
			private string firstName = "";
			private string secondName = "";
			private bool lowOnFood;
			private Vector3 spot;
			private Vector3 faceAt;
			private Vector3 ceremonyMiddle;
			private Vector3 jarlSpot;
			private bool settled;
			private float mingleAt;
			private int saidLine = -1;
			private bool cheered;

			/// <summary>
			/// At a wedding, for one of the couple, the other's ZDO's ID, and until when it steps in to kiss them, or a
			/// negative number when it isn't stepping in
			/// </summary>
			private ZDOID partnerId = ZDOID.None;
			private float kissStepUntil = -1f;
			private bool fireworksCalled;
			private bool fireworksRefused;
			private bool finaleWaited;
			private float nextFirework;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			public CelebrateJob(VillageLife owner) : base(owner)
			{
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
			/// Checks whether this is a wedding rather than the Harvest Festival
			/// </summary>
			/// <returns>True when it is</returns>
			private bool Wedding()
			{
				return(stage == CityCelebration.Stage.Wedding);
			}

			/// <summary>
			/// Gets the hour the fireworks go up
			/// </summary>
			/// <returns>The hour</returns>
			private float FireworksHour()
			{
				return(Wedding() ? CityWedding.FireworksHour : CityFestival.FireworksHour);
			}

			/// <summary>
			/// Works out which line of the speech or ceremony is due
			/// </summary>
			/// <param name="hour">The hour of the day</param>
			/// <returns>The line's index, or -1 outside them</returns>
			private int LineAt(float hour)
			{
				return(Wedding() ? CityWedding.LineAt(hour) : CityFestival.SpeechLineAt(hour));
			}

			/// <summary>
			/// Picks its role and its first spot - for the Jarl, and the couple at a wedding, the spot they keep to until
			/// the fireworks
			/// </summary>
			public override void Begin()
			{
				stage = CityCelebration.Of(life.village);
				ZDO zdo = life.nview.GetZDO();
				firstOfCouple = CityCelebration.CoupleFirst.Points(life.village.Zdo, zdo);
				inCouple = (Wedding() && (firstOfCouple || CityCelebration.CoupleSecond.Points(life.village.Zdo, zdo)));
				partnerId = ZDOID.None;
				if (inCouple)
				{
					CityCelebration.CoupleOf(life.village, out ZDO first, out ZDO second);
					ZDO partner = (firstOfCouple ? second : first);
					partnerId = ((partner != null) ? partner.m_uid : ZDOID.None);
				}
				role = (life.IsCityJarl() ? CelebrateRole.Jarl : (inCouple ? CelebrateRole.Couple : CelebrateRole.Crowd));
				Vector3 fire = PlazaFireSpot(life.village);
				faceAt = fire;
				// The festival's speech is given from beside the fire
				jarlSpot = fire;
				float hour = Hour();
				if (Wedding())
				{
					CityCelebration.CoupleOf(life.village, out ZDO firstZdo, out ZDO secondZdo);
					firstName = ((firstZdo != null) ? VikingNames.Get(firstZdo) : "");
					secondName = ((secondZdo != null) ? VikingNames.Get(secondZdo) : "");
					CeremonySpots(life.village, out jarlSpot, out ceremonyMiddle, out Vector3 across);
					faceAt = ceremonyMiddle;
					if (role == CelebrateRole.Jarl && hour < FireworksHour())
					{
						spot = jarlSpot;
					}
					else if (role == CelebrateRole.Couple && hour < FireworksHour())
					{
						spot = ceremonyMiddle + across * (CoupleApart * (firstOfCouple ? 0.5f : -0.5f));
						faceAt = ceremonyMiddle - across * (CoupleApart * (firstOfCouple ? 0.5f : -0.5f));
					}
					else
					{
						spot = CelebrateSpot(life.village, life.transform.position, ceremonyMiddle);
					}
				}
				else if (role == CelebrateRole.Jarl && hour < FireworksHour())
				{
					spot = fire + AwayFromFire(fire, life.transform.position) * SpeechFromFire;
					jarlSpot = spot;
					faceAt = spot + (spot - fire);
					lowOnFood = life.CityLowOnFood();
				}
				else
				{
					spot = CelebrateSpot(life.village, life.transform.position, null);
				}
				Plugin.Log.LogInfo("City: " + life.LogName() + " goes to the plaza to celebrate, as " + role + " at the " + CityCelebration.Describe(stage));
				TestLog.Count("City celebrations", "went to the plaza for the " + CityCelebration.Describe(stage));
			}

			/// <summary>
			/// Lowers its Tankard when it's still holding it up
			/// </summary>
			public override void End()
			{
				life.LowerTankard();
			}

			/// <summary>
			/// Walks to its spot, then stands there - keeping still through the speech or ceremony, saying its lines and
			/// holding up its Tankard, and otherwise mingling on now and then - with the Jarl setting off the fireworks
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
				bool fireworksDue = (Wedding() ? CityWedding.FireworksDue(hour) : CityFestival.FireworksDue(hour));
				if (role == CelebrateRole.Jarl && !fireworksRefused && fireworksDue && life.HeldFireworks().Count > 0)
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
				if (StepInToKiss())
				{
					return(false);
				}
				life.ai.StopMoving();
				int line = LineAt(hour);
				// The crowd only keeps to the ceremony while the Jarl is there to hold it
				if (line >= 0 && role != CelebrateRole.Jarl && PlazaJarl(jarlSpot) == null && !Wedding())
				{
					line = -1;
				}
				Face(line);
				Hold(line);
				Speak(line);
				Cheer(line);
				bool keeps = ((role == CelebrateRole.Crowd) ? KeepsStill(hour, line) : hour < FireworksHour());
				if (!keeps && Time.time >= mingleAt)
				{
					spot = CelebrateSpot(life.village, life.transform.position, Wedding() ? (Vector3?)ceremonyMiddle : null);
					settled = false;
				}
				return(false);
			}

			/// <summary>
			/// Checks whether the crowd keeps still for the speech or ceremony - through the festival's speech, and from
			/// the wedding's ceremony to its fireworks
			/// </summary>
			/// <param name="hour">The hour of the day</param>
			/// <param name="line">The line due (see LineAt)</param>
			/// <returns>True while it does</returns>
			private bool KeepsStill(float hour, int line)
			{
				if (Wedding())
				{
					return(hour >= CityWedding.CeremonyHour && hour < CityWedding.FireworksHour);
				}
				return(line >= 0);
			}

			/// <summary>
			/// Turns to what it watches - the Jarl away from the fire for the festival's speech, the couple at a wedding,
			/// each of the couple to the other, and the crowd the Jarl through the festival's speech, the couple through
			/// the wedding, and the fire otherwise
			/// </summary>
			/// <param name="line">The line due (see LineAt)</param>
			private void Face(int line)
			{
				if (role != CelebrateRole.Crowd || Wedding())
				{
					life.Face(faceAt);
					return;
				}
				VillageLife jarl = ((line >= 0) ? PlazaJarl(jarlSpot) : null);
				life.Face((jarl != null) ? jarl.transform.position : PlazaFireSpot(life.village));
			}

			/// <summary>
			/// Holds up its Tankard through the festival's speech, and the crowd's through a wedding's vows, and puts it
			/// back otherwise
			/// </summary>
			/// <param name="line">The line due (see LineAt)</param>
			private void Hold(int line)
			{
				bool up = (Wedding() ? (role == CelebrateRole.Crowd && line >= 0 && CityWedding.RaisesTankards(line)) : line >= 0);
				if (up)
				{
					life.RaiseTankard();
				}
				else
				{
					life.LowerTankard();
				}
			}

			/// <summary>
			/// Says its line once as it comes due - the Jarl the festival's speech, or the wedding's speech and naming the
			/// couple wed, and each of the couple their vow
			/// </summary>
			/// <param name="line">The line due (see LineAt)</param>
			private void Speak(int line)
			{
				if (line < 0 || line == saidLine)
				{
					return;
				}
				string said = null;
				if (!Wedding())
				{
					said = ((role == CelebrateRole.Jarl) ? life.SpeechLine(line, lowOnFood) : null);
				}
				else if (inCouple && line == (firstOfCouple ? CityWedding.FirstVow : CityWedding.SecondVow))
				{
					said = WeddingSpeech.Fill(LineMemory.ChooseFor(life.humanoid, WeddingSpeech.Vows), firstName, secondName, (firstOfCouple ? secondName : firstName));
				}
				else if (role == CelebrateRole.Jarl && WeddingSpeech.JarlLines(line) != null)
				{
					said = WeddingSpeech.Fill(LineMemory.ChooseFor(life.humanoid, WeddingSpeech.JarlLines(line)), firstName, secondName, "");
				}
				if (said == null)
				{
					return;
				}
				saidLine = line;
				VikingSpeech.SayFirst(life.humanoid, said, VikingSpeech.TalkTime, VikingSpeech.CallCull);
				Plugin.Log.LogInfo("City: " + life.LogName() + " says line " + (line + 1) + " at the " + CityCelebration.Describe(stage));
				TestLog.Count("City celebrations", "lines at the " + CityCelebration.Describe(stage));
			}

			/// <summary>
			/// Drinks to the festival's toast, or at a wedding as the Jarl names the couple wed, has the couple kiss and
			/// the crowd cheer - the Jarl marrying them - once
			/// </summary>
			/// <param name="line">The line due (see LineAt)</param>
			private void Cheer(int line)
			{
				bool due = (Wedding() ? line == CityWedding.Pronounce : line == CityFestival.SpeechLines - 1);
				if (!due || cheered)
				{
					return;
				}
				cheered = true;
				if (!Wedding())
				{
					VikingPoses.Emote(life.humanoid, ToastEmote);
					if (role == CelebrateRole.Crowd && Random.value < CrowdToastChance)
					{
						VikingSpeech.Say(life.humanoid, LineMemory.ChooseFor(life.humanoid, FestivalSpeech.CrowdToast), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
					}
					return;
				}
				if (inCouple)
				{
					kissStepUntil = Time.time + KissStepTime;
				}
				if (role == CelebrateRole.Jarl)
				{
					CityCelebration.Marry(life.village);
				}
				if (role == CelebrateRole.Crowd)
				{
					VikingPoses.Emote(life.humanoid, CheerEmote);
					if (Random.value < CrowdToastChance)
					{
						VikingSpeech.Say(life.humanoid, WeddingSpeech.Fill(LineMemory.ChooseFor(life.humanoid, WeddingSpeech.CrowdCheer), firstName, secondName, ""), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
					}
				}
			}

			/// <summary>
			/// Steps one of the couple in toward the other once they're named wed, until they're KissApart from each other
			/// or KissStepTime has passed, then kisses them (see VikingPoses.Kiss)
			/// </summary>
			/// <returns>True while it's stepping in</returns>
			private bool StepInToKiss()
			{
				if (kissStepUntil < 0f)
				{
					return(false);
				}
				GameObject found = ((partnerId != ZDOID.None && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(partnerId) : null);
				Character partner = ((found != null) ? found.GetComponent<Character>() : null);
				if (partner == null || partner.IsDead())
				{
					kissStepUntil = -1f;
					return(false);
				}
				if (life.StepIn(partner, KissApart, kissStepUntil, "stepping in to kiss at the wedding"))
				{
					return(true);
				}
				kissStepUntil = -1f;
				life.ai.StopMoving();
				life.Face(partner.transform.position);
				VikingPoses.Kiss(life.humanoid, partner);
				Plugin.Log.LogInfo("City: " + life.LogName() + " kisses their spouse at their wedding, " + Utils.DistanceXZ(partner.transform.position, life.transform.position).ToString("F2") + "m from them");
				return(false);
			}

			/// <summary>
			/// Has the Jarl walk up to the plaza's fire and set off the fireworks they carry one at a time, FireworkGap
			/// seconds apart, calling out as the first goes up, and after FinaleWait more, the finale all at once - the
			/// fireworks in the city's color kept for it and its thunderstone or surtling core (see
			/// CityFireworks.NextOfShow) - while the fire burns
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
				List<string> next = life.NextOfShow(out bool finale);
				// A pause before the finale, after the show's other fireworks
				if (finale && fireworksCalled && !finaleWaited)
				{
					finaleWaited = true;
					nextFirework = Time.time + FinaleWait;
					return;
				}
				nextFirework = Time.time + FireworkGap;
				if (!fireworksCalled)
				{
					fireworksCalled = true;
					VikingSpeech.SayFirst(life.humanoid, LineMemory.ChooseFor(life.humanoid, FestivalSpeech.JarlFireworks), VikingSpeech.TalkTime, VikingSpeech.CallCull);
				}
				VikingPoses.Interact(life.humanoid);
				int setOff = 0;
				foreach (string prefab in next)
				{
					setOff += (life.SetOffFirework(fire, prefab) ? 1 : 0);
				}
				if (finale && setOff > 0)
				{
					Plugin.Log.LogInfo("City: " + life.LogName() + " sets off the finale, " + setOff + " at once");
					TestLog.Count("City celebrations", "finales set off");
				}
				if (setOff == 0)
				{
					// The rest are put back after the celebration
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
				return("Celebrate in the plaza" + (Wedding() ? " for the wedding" : "") + (settled ? "" : ", on the way"));
			}
		}
	}
}
