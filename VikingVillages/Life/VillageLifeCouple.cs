using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's married or engaged couple together - their kiss as one goes to bed or leaves for work (see SpouseKissJob)
	/// and their couple's chats in the morning, at the tavern, before going to bed and through the day (see CoupleSpeech) -
	/// and what a married viking says of its spouse while they aren't there (see CitySpouseSpeech)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near its spouse a city viking has to be to kiss them as it goes to bed or leaves for work, how long the two
		/// step in toward each other at most, and how long a kiss or a last chat waits for the viking's next update to
		/// start it before it's dropped, in meters and seconds
		/// </summary>
		private const float KissReach = 3f;
		private const float SpouseKissStepTime = 2.5f;
		private const float SpouseKissWait = 5f;

		/// <summary>
		/// How long a couple's last chat before going to bed lasts, in seconds
		/// </summary>
		private const float BedTalkTimeMin = 8f;
		private const float BedTalkTimeMax = 12f;

		/// <summary>
		/// What the viking is about to do with its spouse at its next update (see UpdateSpouseKiss)
		/// </summary>
		private enum SpousePlan
		{
			None,
			Kiss,
			BedTalk
		}

		/// <summary>
		/// What the viking is about to do with its spouse, with whom, and until when it may still start, in Time.time
		/// seconds
		/// </summary>
		private SpousePlan spousePlan = SpousePlan.None;
		private ZDOID spousePlanWith = ZDOID.None;
		private float spousePlanBy;

		/// <summary>
		/// The occasions the viking has had a couple's chat on, a bit each (see CoupleSpeech.Mark), and the day they're
		/// for
		/// </summary>
		private int coupleHad;
		private long coupleHadDay = -1;

		/// <summary>
		/// Finds the life of the one a city viking is married or engaged to, when it's loaded
		/// </summary>
		/// <returns>Their life, or null</returns>
		private VillageLife Partnered()
		{
			if (village == null || !village.IsCity() || nview == null || !nview.IsValid() || ZNetScene.instance == null)
			{
				return(null);
			}
			GameObject found = CityMarriage.LoadedSpouseObject(nview.GetZDO());
			VillageLife other = ((found != null) ? found.GetComponent<VillageLife>() : null);
			if (other == null || other.humanoid == null || other.humanoid.IsDead() || other.nview == null || !other.nview.IsValid())
			{
				return(null);
			}
			return(other);
		}

		/// <summary>
		/// Checks whether another viking is the one this one is married or engaged to
		/// </summary>
		/// <param name="other">The other viking</param>
		/// <returns>True when it is</returns>
		private bool CoupleOf(VillageLife other)
		{
			if (other == null || village == null || !village.IsCity() || nview == null || !nview.IsValid() || other.nview == null || !other.nview.IsValid())
			{
				return(false);
			}
			return(CityMarriage.IsSpouse(nview.GetZDO(), other.nview.GetZDO()));
		}

		/// <summary>
		/// Checks whether the viking is engaged, rather than married, to the one its spouse key names
		/// </summary>
		/// <returns>True when it is</returns>
		private bool Engaged()
		{
			return(nview.GetZDO().GetBool(CitySuccession.EngagedKey));
		}

		/// <summary>
		/// Finds the one a city viking at home is married to, rather than engaged, while they're alive and in the city too
		/// - one away on a quest has no ZDO to find, and neither does one who died, before the viking hears of it
		/// </summary>
		/// <returns>The spouse's ZDO, or null</returns>
		private ZDO SpouseAtHome()
		{
			return((AtHomeInCity() && !Engaged()) ? CityMarriage.SpouseIn(nview.GetZDO(), village) : null);
		}

		/// <summary>
		/// Gets the name of the viking's spouse to talk about while they aren't there - in the city, but farther than
		/// TalkSearch (see SpouseAtHome)
		/// </summary>
		/// <returns>The spouse's first name, or "" with none to talk about</returns>
		private string AbsentSpouseName()
		{
			ZDO spouse = SpouseAtHome();
			if (spouse == null || Vector3.Distance(spouse.GetPosition(), transform.position) <= TalkSearch)
			{
				return("");
			}
			return(VikingNames.CallName(VikingNames.Get(spouse)));
		}

		/// <summary>
		/// Picks a talk a married city viking starts about its spouse while they aren't there, now and then (see
		/// CitySpouseSpeech.MarriedTalkChance)
		/// </summary>
		/// <param name="leader">The viking that started the talk</param>
		/// <param name="partner">The viking it talks to</param>
		/// <returns>The talk's lines, or null for a talk about anything else</returns>
		private static string[] SpouseTalk(VillageLife leader, VillageLife partner)
		{
			if (Random.value >= CitySpouseSpeech.MarriedTalkChance || !partner.AtHomeInCity())
			{
				return(null);
			}
			string spouse = leader.AbsentSpouseName();
			return((spouse.Length > 0) ? CitySpouseSpeech.Fill(LineMemory.Choose(CitySpouseSpeech.MarriedTalks, VikingSpeech.FirstLine), spouse) : null);
		}

		/// <summary>
		/// Picks what a married city viking says to a player of its spouse while they aren't there, now and then (see
		/// CitySpouseSpeech.MarriedChatChance)
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <returns>The line, or null when it says something else</returns>
		private string SpouseAnswer(string player)
		{
			if (Random.value >= CitySpouseSpeech.MarriedChatChance)
			{
				return(null);
			}
			string spouse = AbsentSpouseName();
			return((spouse.Length > 0) ? CitySpouseSpeech.Fill(LineMemory.ChooseFor(humanoid, CitySpouseSpeech.MarriedChat), spouse, player) : null);
		}

		/// <summary>
		/// Checks whether the one a viking is married or engaged to is free for a couple's chat - run by this client,
		/// awake, not fighting nor staying up inside, and standing about, strolling or gathered, or heading to bed when
		/// it's bedtime
		/// </summary>
		/// <param name="other">Its spouse or the one it's to wed</param>
		/// <param name="bedtime">Whether it's for the last chat before going to bed</param>
		/// <returns>True when they're free</returns>
		private static bool FreeForCouple(VillageLife other, bool bedtime)
		{
			if (!other.active || !other.nview.IsOwner() || other.inBed || other.ai.m_targetCreature != null || other.ai.IsAlerted() || other.StayingUp())
			{
				return(false);
			}
			return(other.job == null || other.job is IdleJob || other.job is StrollJob || other.job is GatherJob || (bedtime && other.job is RestJob));
		}

		/// <summary>
		/// Finds a couple's chat for the viking on an occasion, once a day - with the one it's married or engaged to,
		/// when they're free and within TalkSearch
		/// </summary>
		/// <param name="occasion">The occasion</param>
		/// <returns>The job, or null</returns>
		private Job FindCoupleChat(CoupleSpeech.Occasion occasion)
		{
			if (EnvMan.instance == null || CoupleSpeech.Had(coupleHad, coupleHadDay, EnvMan.instance.GetDay(), occasion))
			{
				return(null);
			}
			VillageLife other = Partnered();
			if (other == null || !FreeForCouple(other, false) || Vector3.Distance(transform.position, other.transform.position) > TalkSearch)
			{
				return(null);
			}
			return(StartCoupleChat(other, occasion, Random.Range(TalkTimeMin, TalkTimeMax), false));
		}

		/// <summary>
		/// Starts a couple's chat with the one the viking is married or engaged to, marking the occasion had for both
		/// </summary>
		/// <param name="other">Its spouse or the one it's to wed</param>
		/// <param name="occasion">The occasion</param>
		/// <param name="duration">How long they talk, in seconds</param>
		/// <param name="kissAfter">Whether they kiss once it's over</param>
		/// <returns>The viking's talk job</returns>
		private Job StartCoupleChat(VillageLife other, CoupleSpeech.Occasion occasion, float duration, bool kissAfter)
		{
			long day = EnvMan.instance.GetDay();
			coupleHad = CoupleSpeech.Mark(coupleHad, ref coupleHadDay, day, occasion);
			other.coupleHad = CoupleSpeech.Mark(other.coupleHad, ref other.coupleHadDay, day, occasion);
			TalkSession session = new TalkSession(this, other, duration, false, CoupleLines(occasion));
			session.KissAfter = kissAfter;
			other.JoinTalk(session);
			Plugin.Log.LogInfo("City: " + LogName() + " has a couple's chat with " + other.LogName() + ", " + occasion + (kissAfter ? ", to kiss after" : ""));
			TestLog.Count("City", "Couple's chat, " + occasion);
			return(new TalkJob(this, session));
		}

		/// <summary>
		/// Picks a couple's chat for the viking and the one it's married or engaged to
		/// </summary>
		/// <param name="occasion">When it's had</param>
		/// <returns>The talk's lines</returns>
		private string[] CoupleLines(CoupleSpeech.Occasion occasion)
		{
			return(LineMemory.Choose(CoupleSpeech.Talks(Engaged(), occasion), VikingSpeech.FirstLine));
		}

		/// <summary>
		/// Has the viking say goodnight to its spouse, or the one it's to wed, as it goes to bed - a last chat and a kiss
		/// when this client runs them both and they're free and within TalkSearch - or else kiss them as it goes to bed or
		/// leaves for work when they're within KissReach, both awake and not fighting, both stopping what they're doing to
		/// step in and kiss (see SpouseKissJob) when this client runs the other too
		/// </summary>
		/// <param name="bedtime">Whether it's going to bed</param>
		private void KissSpouse(bool bedtime)
		{
			if (KissingSpouse() || inBed || ai.IsAlerted())
			{
				return;
			}
			VillageLife spouse = Partnered();
			if (spouse == null || spouse.inBed || spouse.KissingSpouse())
			{
				return;
			}
			bool both = spouse.nview.IsOwner();
			if (both && spouse.ai.IsAlerted())
			{
				return;
			}
			float apart = Vector3.Distance(transform.position, spouse.transform.position);
			if (bedtime && both && EnvMan.instance != null && apart <= TalkSearch && !CoupleSpeech.Had(coupleHad, coupleHadDay, EnvMan.instance.GetDay(), CoupleSpeech.Occasion.Bedtime) && FreeForCouple(spouse, true))
			{
				PlanSpouse(SpousePlan.BedTalk, spouse);
				Plugin.Log.LogInfo("City: " + LogName() + " goes to say goodnight to " + spouse.LogName());
				return;
			}
			if (apart > KissReach)
			{
				return;
			}
			PlanSpouse(SpousePlan.Kiss, spouse);
			if (both)
			{
				spouse.PlanSpouse(SpousePlan.Kiss, this);
			}
			Plugin.Log.LogInfo("City: " + LogName() + " goes to kiss " + spouse.LogName() + (both ? "" : ", who another client runs"));
		}

		/// <summary>
		/// Checks whether the viking is about to kiss or say goodnight to its spouse, or doing it
		/// </summary>
		/// <returns>True when it is</returns>
		private bool KissingSpouse()
		{
			return(spousePlan != SpousePlan.None || job is SpouseKissJob || (job is TalkJob talk && talk.KissesAfter()));
		}

		/// <summary>
		/// Sets the viking to kiss or say goodnight to its spouse at its next update
		/// </summary>
		/// <param name="plan">What it does</param>
		/// <param name="spouse">Its spouse's life</param>
		private void PlanSpouse(SpousePlan plan, VillageLife spouse)
		{
			spousePlan = plan;
			spousePlanWith = spouse.nview.GetZDO().m_uid;
			spousePlanBy = Time.time + SpouseKissWait;
		}

		/// <summary>
		/// Starts the kiss, or the last chat before bed, the viking is set to have with its spouse (see KissSpouse),
		/// stopping what it's doing - while it's still in time, and for the chat while the spouse is still free
		/// </summary>
		private void UpdateSpouseKiss()
		{
			if (spousePlan == SpousePlan.None)
			{
				return;
			}
			SpousePlan plan = spousePlan;
			ZDOID with = spousePlanWith;
			spousePlan = SpousePlan.None;
			spousePlanWith = ZDOID.None;
			if (Time.time > spousePlanBy)
			{
				return;
			}
			if (plan == SpousePlan.BedTalk)
			{
				VillageLife spouse = Partnered();
				if (spouse == null || !FreeForCouple(spouse, true))
				{
					return;
				}
				Interrupt("saying goodnight to their spouse");
				job = StartCoupleChat(spouse, CoupleSpeech.Occasion.Bedtime, Random.Range(BedTalkTimeMin, BedTalkTimeMax), true);
				job.Begin();
				return;
			}
			Interrupt("kissing their spouse");
			job = new SpouseKissJob(this, with);
			job.Begin();
		}

		/// <summary>
		/// Has a couple kiss once their last chat before bed is over, when they're still within KissReach
		/// </summary>
		/// <param name="other">The other of the couple</param>
		private void KissAfterChat(VillageLife other)
		{
			if (other == null || !other.active || other.humanoid == null || other.humanoid.IsDead() || Vector3.Distance(transform.position, other.transform.position) > KissReach)
			{
				return;
			}
			PlanSpouse(SpousePlan.Kiss, other);
			other.PlanSpouse(SpousePlan.Kiss, this);
		}
	}
}
