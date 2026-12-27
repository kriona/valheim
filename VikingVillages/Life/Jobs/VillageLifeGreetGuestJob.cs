using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Jarl going to find a traveler new to the city, shaking their hand and welcoming them (see GreetGuestJob),
	/// or a player it has never met (see WelcomePlayerJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near a traveler the Jarl walks before they start talking, in meters
		/// </summary>
		private const float GreetReach = 4f;

		/// <summary>
		/// How long the Jarl looks for a traveler before giving up for now, in seconds
		/// </summary>
		private const float GreetGiveUp = 120f;

		/// <summary>
		/// How long the Jarl tries to get to a player it goes to welcome before giving up, and how long after giving up it
		/// leaves that player be, in seconds - so a player who keeps moving off takes up little of the Jarl's day
		/// </summary>
		private const float WelcomeGiveUp = 60f;
		private const float WelcomeRetry = 600f;

		/// <summary>
		/// When the Jarl may go to welcome each player it gave up on again, in Time.time seconds, by player ID
		/// </summary>
		private readonly Dictionary<long, float> welcomeRetryAt = new Dictionary<long, float>();

		/// <summary>
		/// Checks whether the viking is its city's Jarl
		/// </summary>
		/// <returns>True when it is</returns>
		private bool IsCityJarl()
		{
			return(village != null && village.IsCity() && nview != null && nview.IsValid() && CityProfessions.Of(nview.GetZDO()) == CityProfessions.Profession.Jarl);
		}

		/// <summary>
		/// Checks whether a traveler is still to be welcomed by its city's Jarl - visiting a city and not welcomed yet, and
		/// of a merchant's party only the merchant, once it has come to its spot in the Merchant's shop
		/// </summary>
		/// <param name="guest">The traveler's life</param>
		/// <returns>True when it is</returns>
		private static bool AwaitsWelcome(VillageLife guest)
		{
			if (guest == null || !guest.CityGuest() || guest.nview.GetZDO().GetBool(Traveler.GreetedKey))
			{
				return(false);
			}
			return(!guest.InMerchantParty() || (guest.IsMerchant() && guest.nview.GetZDO().GetBool(Merchant.ArrivedKey)));
		}

		/// <summary>
		/// Finds a traveler for the city's Jarl to welcome - one this client runs that's still to be welcomed (see
		/// AwaitsWelcome), the nearest of those where the Jarl's work may take it (see CityReaches), or else a Dvergr
		/// traveler still to be welcomed (see EnvoyLife.AwaitsWelcome), or else a player new to the city (see
		/// FindPlayerToWelcome) - while the Jarl is up and about in its work or free time, so it gets on with its day until
		/// a traveler outside comes in
		/// </summary>
		/// <returns>The job, or null for any other viking, or with no one to welcome</returns>
		private Job FindGuestToGreet()
		{
			if (!IsCityJarl() || ai.m_targetCreature != null)
			{
				return(null);
			}
			CitySchedule.Activity? activity = CityActivity();
			if (activity != CitySchedule.Activity.Work && activity != CitySchedule.Activity.Free)
			{
				return(null);
			}
			VillageLife nearest = null;
			float best = float.MaxValue;
			foreach (VillageLife other in All)
			{
				if (other == this || !other.active || other.village != village || !other.nview.IsOwner() || !AwaitsWelcome(other))
				{
					continue;
				}
				float distance = Vector3.Distance(other.transform.position, transform.position);
				if (distance < best && CityReaches(other.transform.position))
				{
					nearest = other;
					best = distance;
				}
			}
			if (nearest != null)
			{
				return(new GreetGuestJob(this, nearest));
			}
			EnvoyLife dvergr = null;
			foreach (EnvoyLife other in EnvoyLife.All)
			{
				if (!other.AwaitsWelcome(village))
				{
					continue;
				}
				float distance = Vector3.Distance(other.transform.position, transform.position);
				if (distance < best && CityReaches(other.transform.position))
				{
					dvergr = other;
					best = distance;
				}
			}
			if (dvergr != null)
			{
				return(new GreetDvergrGuestJob(this, dvergr));
			}
			Player stranger = FindPlayerToWelcome();
			return((stranger != null) ? new WelcomePlayerJob(this, stranger) : null);
		}

		/// <summary>
		/// Finds the nearest player for the city's Jarl to welcome - one inside the walls it has never met and hasn't
		/// given up on in the last WelcomeRetry seconds
		/// </summary>
		/// <returns>The player, or null with none</returns>
		private Player FindPlayerToWelcome()
		{
			Player nearest = null;
			float best = float.MaxValue;
			foreach (Player player in Player.GetAllPlayers())
			{
				if (!WelcomesPlayer(player) || VikingSpeech.Knows(humanoid, player.GetPlayerID()))
				{
					continue;
				}
				if (welcomeRetryAt.TryGetValue(player.GetPlayerID(), out float retry) && Time.time < retry)
				{
					continue;
				}
				float distance = Vector3.Distance(player.transform.position, transform.position);
				if (distance < best)
				{
					nearest = player;
					best = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Checks whether the city's Jarl can go on welcoming a player - alive, not in ghost mode or an enemy, and inside
		/// the walls where the Jarl's work takes it
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>True when it can</returns>
		private bool WelcomesPlayer(Player player)
		{
			if (player == null || player.IsDead() || GhostPlayers.Ghost(player) || BaseAI.IsEnemy(humanoid, player))
			{
				return(false);
			}
			Vector3 point = player.transform.position;
			return(CityRange.Allows(village, CityRange.Range.City, point) && CityReaches(point));
		}

		/// <summary>
		/// Picks the talk the city's Jarl welcomes a traveler with, noting it welcomed, when it's the Jarl starting a talk
		/// with a traveler still to be welcomed (see AwaitsWelcome)
		/// </summary>
		/// <param name="leader">The viking that started the talk</param>
		/// <param name="partner">The viking it talks to</param>
		/// <returns>The talk's lines, or null for any other talk</returns>
		private static string[] WelcomeTalk(VillageLife leader, VillageLife partner)
		{
			if (!leader.IsCityJarl() || !AwaitsWelcome(partner) || !partner.nview.IsOwner())
			{
				return(null);
			}
			string[][] travelerWelcomes = (partner.IsDvergr() ? AshlandsDvergrSpeech.For(DvergrTravelerSpeech.JarlWelcomes, partner.IsAshlandsDvergr()) : TravelerSpeech.JarlWelcomes(Traveler.ByPortal(partner.nview.GetZDO())));
			string[] talk = (partner.IsMerchant() ? MerchantSpeech.PickTalk(MerchantSpeech.JarlWelcomes, partner.MerchantValues("")) : TravelerSpeech.PickTalk(travelerWelcomes, partner.TravelerValues("")));
			if (talk != null)
			{
				partner.nview.GetZDO().Set(Traveler.GreetedKey, true);
				Plugin.Log.LogInfo("City: " + leader.LogName() + ", the Jarl, welcomes " + partner.LogName() + " to " + VillageNames.Get(leader.village));
			}
			return(talk);
		}

		/// <summary>
		/// The city's Jarl going to find a traveler new to the city - walking to them until within GreetReach, then
		/// talking with them once they're strolling or standing about (see WelcomeTalk), stepping in and shaking their hand
		/// as the welcome starts (see TalkSession.ShakeFirst), or welcoming them in their seat when they sit by the fire,
		/// with no handshake (see TalkSession.Seated) - giving up after GreetGiveUp seconds
		/// </summary>
		private class GreetGuestJob : Job
		{
			private readonly VillageLife guest;
			private float giveUpAt;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The Jarl's life</param>
			/// <param name="traveler">The traveler's life</param>
			public GreetGuestJob(VillageLife owner, VillageLife traveler) : base(owner)
			{
				guest = traveler;
			}

			/// <summary>
			/// Notes when it gives up
			/// </summary>
			public override void Begin()
			{
				giveUpAt = Time.time + GreetGiveUp;
			}

			/// <summary>
			/// Finds the traveler it goes to welcome
			/// </summary>
			/// <returns>The traveler</returns>
			public override Character Focus()
			{
				return((guest != null) ? guest.humanoid : null);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Who it goes to welcome</returns>
			public override string Describe()
			{
				return("Welcome " + ((guest != null) ? guest.LogName() : "a traveler"));
			}

			/// <summary>
			/// Walks to the traveler, and once near and the traveler is free to talk, starts welcoming them, the talk taking
			/// the job's place - in their seat when they sit by the fire and no one else is talking with them there
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it gave up, or the traveler is gone or welcomed</returns>
			public override bool Tick(float dt)
			{
				if (guest == null || !guest.active || guest.humanoid.IsDead() || !AwaitsWelcome(guest) || Time.time >= giveUpAt)
				{
					return(true);
				}
				if (Vector3.Distance(guest.transform.position, life.transform.position) > GreetReach)
				{
					life.Go(dt, guest.transform.position, GreetReach - 1f, false);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						return(true);
					}
					return(false);
				}
				life.ai.StopMoving();
				// Go isn't called this near, so the time it waits here isn't counted as held up on its walk, and the next step
				// toward a traveler who moves off is a walk of its own for the stuck and pacing checks (see WalkProgress)
				life.ResetStuck();
				life.Face(guest.transform.position);
				if (guest.job is GatherJob gather && gather.Sitting())
				{
					if (guest.SeatedTalker() != null)
					{
						return(false);
					}
					TalkSession seated = new TalkSession(life, guest, Random.Range(TalkTimeMin, TalkTimeMax), true);
					guest.seatedTalk = seated;
					life.job = new TalkJob(life, seated);
					life.job.Begin();
					return(false);
				}
				if (guest.job != null && !(guest.job is StrollJob) && !(guest.job is IdleJob))
				{
					return(false);
				}
				TalkSession session = new TalkSession(life, guest, Random.Range(TalkTimeMin, TalkTimeMax));
				session.ShakeFirst = true;
				guest.JoinTalk(session);
				life.job = new TalkJob(life, session);
				life.job.Begin();
				return(false);
			}
		}

		/// <summary>
		/// The city's Jarl going to find a Dvergr traveler new to the city - walking to it until within GreetReach, then
		/// welcoming it once it's free to talk (see EnvoyLife.TalkFrom), shaking its hand as they meet unless it sits in a
		/// chair (see EnvoyTalkJob) - giving up after GreetGiveUp seconds
		/// </summary>
		private class GreetDvergrGuestJob : Job
		{
			private readonly EnvoyLife guest;
			private float giveUpAt;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The Jarl's life</param>
			/// <param name="traveler">The Dvergr traveler's life</param>
			public GreetDvergrGuestJob(VillageLife owner, EnvoyLife traveler) : base(owner)
			{
				guest = traveler;
			}

			/// <summary>
			/// Notes when it gives up
			/// </summary>
			public override void Begin()
			{
				giveUpAt = Time.time + GreetGiveUp;
			}

			/// <summary>
			/// Finds the traveler it goes to welcome
			/// </summary>
			/// <returns>The traveler</returns>
			public override Character Focus()
			{
				return((guest != null) ? guest.Body() : null);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Who it goes to welcome</returns>
			public override string Describe()
			{
				return("Welcome " + ((guest != null) ? guest.LogName() : "a traveler"));
			}

			/// <summary>
			/// Walks to the traveler, and once near and the traveler is free to talk, starts welcoming it, the talk taking the
			/// job's place
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it gave up, or the traveler is gone or welcomed</returns>
			public override bool Tick(float dt)
			{
				if (guest == null || guest.Gone() || !guest.AwaitsWelcome(life.village) || Time.time >= giveUpAt)
				{
					return(true);
				}
				if (Vector3.Distance(guest.transform.position, life.transform.position) > GreetReach)
				{
					life.Go(dt, guest.transform.position, GreetReach - 1f, false);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						return(true);
					}
					return(false);
				}
				life.ai.StopMoving();
				// Go isn't called this near, so the time it waits here isn't counted as held up on its walk (see GreetGuestJob)
				life.ResetStuck();
				life.Face(guest.transform.position);
				if (!guest.FreeToTalk())
				{
					return(false);
				}
				EnvoyTalk session = guest.TalkFrom(life.humanoid, "");
				if (session == null)
				{
					return(true);
				}
				guest.JoinTalk(session);
				life.job = new EnvoyTalkJob(life, session, !guest.Seated());
				life.job.Begin();
				return(false);
			}
		}

		/// <summary>
		/// The city's Jarl going to welcome a player it has never met - walking to them until within GreetReach, then
		/// welcoming them to the city (see Greet) and shaking their hand (see ShakeHandsJob). It gives up after
		/// WelcomeGiveUp seconds, or once it can't get to them or they leave the city, and leaves that player be for
		/// WelcomeRetry seconds
		/// </summary>
		private class WelcomePlayerJob : Job
		{
			private readonly Player player;
			private float giveUpAt;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The Jarl's life</param>
			/// <param name="stranger">The player</param>
			public WelcomePlayerJob(VillageLife owner, Player stranger) : base(owner)
			{
				player = stranger;
			}

			/// <summary>
			/// Notes when it gives up
			/// </summary>
			public override void Begin()
			{
				giveUpAt = Time.time + WelcomeGiveUp;
			}

			/// <summary>
			/// Finds the player it goes to welcome
			/// </summary>
			/// <returns>The player</returns>
			public override Character Focus()
			{
				return(player);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Who it goes to welcome</returns>
			public override string Describe()
			{
				return("Welcome " + ((player != null) ? player.GetPlayerName() : "a player"));
			}

			/// <summary>
			/// Walks to the player, and once near, welcomes them unless it already greeted them on the way, and sets off to
			/// shake their hand, the handshake taking the job's place
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it gave up, or the player is gone</returns>
			public override bool Tick(float dt)
			{
				if (player == null || !life.WelcomesPlayer(player))
				{
					return(GiveUp("they left the city"));
				}
				if (Time.time >= giveUpAt)
				{
					return(GiveUp("it couldn't get to them in " + WelcomeGiveUp.ToString("F0") + "s"));
				}
				if (Vector3.Distance(player.transform.position, life.transform.position) > GreetReach)
				{
					life.Go(dt, player.transform.position, GreetReach - 1f, false);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						return(GiveUp("it can't get to them"));
					}
					return(false);
				}
				life.ai.StopMoving();
				life.ResetStuck();
				life.Face(player.transform.position);
				if (!VikingSpeech.Knows(life.humanoid, player.GetPlayerID()))
				{
					life.Greet(player, GreetFaceTime, false, false);
					Plugin.Log.LogInfo("City: " + life.LogName() + ", the Jarl, welcomes a player to " + VillageNames.Get(life.village));
				}
				return(!life.ShakeHandsWith(player, "welcoming them to the city"));
			}

			/// <summary>
			/// Gives up welcoming the player, leaving them be for WelcomeRetry seconds
			/// </summary>
			/// <param name="why">Why, for the log</param>
			/// <returns>True, so the job ends</returns>
			private bool GiveUp(string why)
			{
				if (player != null)
				{
					life.welcomeRetryAt[player.GetPlayerID()] = Time.time + WelcomeRetry;
				}
				Plugin.Log.LogInfo("City: " + life.LogName() + ", the Jarl, gives up welcoming a player - " + why);
				return(true);
			}
		}
	}
}
