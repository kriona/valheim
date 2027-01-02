using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A village's vikings with a Dvergr envoy that visits (see Envoy) - greeting it as it comes to the middle, talking
	/// with it now and then, taking its gift for the village's chests, and talking about it to each other and to
	/// players while it's there and for a while after
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How likely a viking of the village is to go and talk with the envoy when it picks what to do by day, once it
		/// has greeted it
		/// </summary>
		private const float EnvoyTalkWeight = 30f;

		/// <summary>
		/// The envoy this viking of the village has greeted, by when it leaves, or 0 when it hasn't greeted one
		/// </summary>
		private long greetedEnvoy;

		/// <summary>
		/// Gets the viking's body
		/// </summary>
		/// <returns>The viking</returns>
		public Character Body()
		{
			return(humanoid);
		}

		/// <summary>
		/// Checks whether the viking can talk with one of an envoy visiting its village - one of the village's own, run
		/// by this client and awake with nothing to fight, strolling or standing about, or for the gift, doing anything
		/// in the village but resting or sitting
		/// </summary>
		/// <param name="host">The village the envoy visits</param>
		/// <param name="anyAwake">True to take it whatever it's doing in the village, not only strolling or standing</param>
		/// <param name="dvergrTalk">Whether it's one of the envoy's Dvergr coming to chat, who has talks with a harbor's
		/// Dvergr too - a Dvergr viking's and the gift's are written for vikings</param>
		/// <returns>True when it can</returns>
		public bool FreeForEnvoy(Village host, bool anyAwake, bool dvergrTalk)
		{
			if (!active || host == null || village != host || humanoid == null || humanoid.IsDead() || nview == null || !nview.IsValid() || !nview.IsOwner())
			{
				return(false);
			}
			if (ai.m_targetCreature != null || IsTraveler() || Asleep() || job is EnvoyTalkJob || !HasWordsFor(dvergrTalk))
			{
				return(false);
			}
			if (anyAwake)
			{
				return(job == null || (!job.Resting() && !job.Sitting() && !job.Outing()));
			}
			return(job == null || job is StrollJob || job is IdleJob);
		}

		/// <summary>
		/// Checks whether there are talks for the viking to have with one of an envoy - any for a viking, and for a PC or
		/// NPC Dvergr only those a harbor's Dvergr from the Mistlands have with the envoy's Dvergr (see MistlandsDvergrSpeech)
		/// </summary>
		/// <param name="dvergr">Whether the envoy's one is a Dvergr, rather than a Dvergr viking</param>
		/// <returns>True when there are</returns>
		private bool HasWordsFor(bool dvergr)
		{
			return(!VillageDvergrSpeech.Is(humanoid) || (dvergr && CityKind.IsHarbor(village) && !PCDvergr.PastMistlands(DvergrHome())));
		}

		/// <summary>
		/// Starts the viking talking with one of the envoy that has come up to it
		/// </summary>
		/// <param name="session">The talk</param>
		public void JoinEnvoyTalk(EnvoyTalk session)
		{
			// The Jarl talks from the throne
			if (job is HostEnvoyJob host && host.TakeTalk(session))
			{
				return;
			}
			StopJobFor("one of the Dvergr envoy coming to talk");
			VikingPoses.StopAll(humanoid);
			job = new EnvoyTalkJob(this, session, false);
			job.Begin();
		}

		/// <summary>
		/// Has the viking join in a talk from its chair while it hosts the envoy's mages - the Jarl's spouse in the
		/// Ambassador's talks with the Jarl - turning to whoever speaks, and leaving its job as it is when it isn't sitting
		/// </summary>
		/// <param name="session">The talk</param>
		/// <returns>True when it joined in</returns>
		public bool JoinFromSeat(EnvoyTalk session)
		{
			return(job is HostEnvoyJob host && host.TakeTalk(session));
		}

		/// <summary>
		/// Takes the envoy's gift, carried for the village's chests
		/// </summary>
		/// <param name="template">The item</param>
		/// <param name="amount">How many</param>
		/// <returns>How many it had room for</returns>
		public int TakeGift(ItemDrop.ItemData template, int amount)
		{
			return(Carry(template, amount, CarryLoot));
		}

		/// <summary>
		/// Puts as much of the envoy's gift in one of the village's chests as a viking would (see ChestRoom)
		/// </summary>
		/// <param name="host">The village</param>
		/// <param name="chest">The chest, taken over and brought up to date</param>
		/// <param name="gift">The gift, whose stack is how many there are</param>
		/// <returns>How many it put in</returns>
		internal static int StoreGift(Village host, Container chest, ItemDrop.ItemData gift)
		{
			int amount = Mathf.Min(gift.m_stack, ChestRoom(chest, gift, VillageChests(host)));
			if (amount <= 0)
			{
				return(0);
			}
			ItemDrop.ItemData item = gift.Clone();
			item.m_stack = amount;
			return(chest.GetInventory().AddItem(item) ? amount : 0);
		}

		/// <summary>
		/// Finds one of an envoy visiting the village to talk with, free to talk - while the viking is in the village and
		/// hasn't greeted this envoy yet, one anywhere in it that came to the middle, or else one at random within
		/// TalkSearch. A viking out of the village, like one out foraging, greets the envoy once it's back. Only one seen
		/// coming to the middle on this client is greeted, since which envoy a viking has greeted is kept only while it's
		/// loaded. A PC or NPC Dvergr finds only one it has words for (see HasWordsFor)
		/// </summary>
		/// <param name="greeting">Set to whether the viking goes to greet it</param>
		/// <returns>The envoy's one, or null when there's none</returns>
		private EnvoyLife FindEnvoyToTalk(out bool greeting)
		{
			greeting = false;
			if (IsTraveler() || EnvoyLife.All.Count == 0 || !HasWordsFor(true))
			{
				return(null);
			}
			if (InVillage(transform.position))
			{
				EnvoyLife fresh = EnvoyLife.All.Find((EnvoyLife envoy) => envoy.Visits(village) && HasWordsFor(envoy.IsDvergr()) && envoy.FreeToTalk() && envoy.VisitId() != greetedEnvoy && envoy.ArrivedAt >= 0f);
				if (fresh != null)
				{
					greeting = true;
					return(fresh);
				}
			}
			List<EnvoyLife> free = EnvoyLife.All.FindAll((EnvoyLife envoy) => envoy.Visits(village) && HasWordsFor(envoy.IsDvergr()) && envoy.FreeToTalk() && Vector3.Distance(envoy.transform.position, transform.position) <= TalkSearch);
			if (free.Count == 0)
			{
				return(null);
			}
			return(free[Random.Range(0, free.Count)]);
		}

		/// <summary>
		/// Starts the viking talking with one of the envoy, walking up to it - noting the envoy as greeted when it goes to
		/// greet it, and shaking its hand as it gets there, unless it sits in a chair
		/// </summary>
		/// <param name="envoy">The envoy's one</param>
		/// <param name="greeting">Whether it goes to greet it</param>
		/// <returns>The job, or null when they have nothing to talk about</returns>
		private Job TalkToEnvoy(EnvoyLife envoy, bool greeting)
		{
			EnvoyTalk session = envoy.TalkFrom(humanoid, envoy.OtherVillager(humanoid));
			if (session == null)
			{
				return(null);
			}
			if (greeting)
			{
				greetedEnvoy = envoy.VisitId();
			}
			envoy.JoinTalk(session);
			return(new EnvoyTalkJob(this, session, greeting && !envoy.Seated()));
		}

		/// <summary>
		/// Picks what one of the village's vikings says to a player about the envoy visiting, or that visited lately, now
		/// and then (see EnvoySpeech.VillageAnswerChance)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line, or null for anything else</returns>
		private string EnvoyVisitAnswer(Player player)
		{
			Envoy.Visit visit = ((Random.value < EnvoySpeech.VillageAnswerChance) ? Envoy.VisitOf(village) : null);
			if (visit == null)
			{
				return(null);
			}
			Dictionary<string, string> values = EnvoySpeech.Values(player.GetPlayerName(), VillageNames.Get(village), "", AnyName(visit.Vikings), Envoy.FromAshlands(village));
			return(EnvoySpeech.Pick(visit.Here ? EnvoySpeech.VisitingAnswers : EnvoySpeech.VisitedAnswers, values));
		}

		/// <summary>
		/// Picks a talk two of the village's vikings have about the envoy visiting, or that visited lately, now and then
		/// (see EnvoySpeech.VillageTalkChance)
		/// </summary>
		/// <param name="leader">The viking that started the talk</param>
		/// <returns>The talk's lines, or null for a talk about anything else</returns>
		private static string[] EnvoyVillageTalk(VillageLife leader)
		{
			Envoy.Visit visit = ((Random.value < EnvoySpeech.VillageTalkChance) ? Envoy.VisitOf(leader.village) : null);
			if (visit == null)
			{
				return(null);
			}
			Dictionary<string, string> values = EnvoySpeech.Values("", VillageNames.Get(leader.village), "", AnyName(visit.Vikings), Envoy.FromAshlands(leader.village));
			return(EnvoySpeech.PickTalk(visit.Here ? EnvoySpeech.VisitingTalks : EnvoySpeech.VisitedTalks, values));
		}

		/// <summary>
		/// Picks one of some names at random
		/// </summary>
		/// <param name="names">The names</param>
		/// <returns>One of them, or "" when there are none</returns>
		private static string AnyName(List<string> names)
		{
			return((names.Count > 0) ? names[Random.Range(0, names.Count)] : "");
		}

		/// <summary>
		/// Talking with one of a Dvergr envoy (see EnvoyTalk) - walking up to it when the viking started the talk, or
		/// standing and facing it as it comes up, then speaking or listening in turn, the envoy's side keeping the turns.
		/// A viking that came to greet it steps in and shakes its hand as it gets there, the talk starting with it
		/// </summary>
		private class EnvoyTalkJob : Job
		{
			private readonly EnvoyTalk session;
			private VikingPoses.TalkMode mode = VikingPoses.TalkMode.None;

			/// <summary>
			/// Whether it shakes the hand of the envoy's one as it gets there, whether it has, and when it stops stepping in
			/// to, in Time.time seconds, or -1 before it starts to
			/// </summary>
			private readonly bool shakes;
			private bool shook;
			private float shakeStepUntil = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="talk">The talk</param>
			/// <param name="shake">Whether it shakes the hand of the envoy's one as it gets there, greeting it</param>
			public EnvoyTalkJob(VillageLife owner, EnvoyTalk talk, bool shake) : base(owner)
			{
				session = talk;
				shakes = shake;
			}

			/// <summary>
			/// Finds the one of the envoy it's talking with
			/// </summary>
			/// <returns>The envoy's one</returns>
			public override Character Focus()
			{
				return(session.Envoy);
			}

			/// <summary>
			/// Walks up to the envoy's one, or faces it as it comes up - stepping in and shaking its hand once there when it
			/// came to greet it (see StepInToShake) - then faces it and speaks or listens in turn
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once the talk is over</returns>
			public override bool Tick(float dt)
			{
				if (session.Over || session.Broken() || Time.time > session.Until)
				{
					return(true);
				}
				Character other = session.Envoy;
				if (!session.Met)
				{
					if (session.EnvoyLeads)
					{
						life.ai.StopMoving();
						if (Utils.DistanceXZ(other.transform.position, life.transform.position) < TalkSearch)
						{
							life.Face(other.transform.position);
						}
						return(false);
					}
					if (Utils.DistanceXZ(other.transform.position, life.transform.position) > EnvoyTalk.TalkDistance)
					{
						life.Go(dt, other.transform.position, EnvoyTalk.TalkDistance, false);
						if (life.moveFailed)
						{
							session.End();
							return(true);
						}
						return(false);
					}
					if (shakes && StepInToShake(other))
					{
						return(false);
					}
					session.Meet();
				}
				life.ai.StopMoving();
				life.Face(other.transform.position);
				SetMode((session.Speaker() == life.humanoid) ? VikingPoses.TalkMode.Speaking : VikingPoses.TalkMode.Listening);
				return(false);
			}

			/// <summary>
			/// Sets how the viking's head moves as it talks, when it has changed
			/// </summary>
			/// <param name="next">Speaking, listening or neither</param>
			private void SetMode(VikingPoses.TalkMode next)
			{
				if (next != mode)
				{
					mode = next;
					VikingPoses.SetTalk(life.humanoid, mode);
				}
			}

			/// <summary>
			/// Steps in toward the envoy's one until they're as far apart as their bodies have them stand (see
			/// HandshakePose.Apart), or for ShakeStepTime, then shakes its hand (see HandshakePose)
			/// </summary>
			/// <param name="other">The envoy's one</param>
			/// <returns>True while it's still stepping in</returns>
			private bool StepInToShake(Character other)
			{
				if (shakeStepUntil < 0f)
				{
					shakeStepUntil = Time.time + ShakeStepTime;
				}
				if (life.StepIn(other, HandshakePose.Apart(life.humanoid, other), shakeStepUntil, "stepping in to shake hands", true))
				{
					return(true);
				}
				life.Face(other.transform.position);
				if (HandshakePose.Shake(life.humanoid, other))
				{
					shook = true;
					Plugin.Log.LogInfo(life.LogName() + " shakes hands with " + TestLog.Name(other) + " greeting the Dvergr envoy, " + Utils.DistanceXZ(other.transform.position, life.transform.position).ToString("F2") + "m from them");
					TestLog.Count("Vikings", "Handshakes");
				}
				return(false);
			}

			/// <summary>
			/// Ends the talk for both, and the handshake it started, fading it away when it's cut short
			/// </summary>
			public override void End()
			{
				session.End();
				VikingPoses.SetTalk(life.humanoid, VikingPoses.TalkMode.None);
				if (shook)
				{
					HandshakePose.End(life.humanoid);
				}
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Talk with the Dvergr envoy" + (session.Met ? "" : ", walking there"));
			}
		}
	}
}
