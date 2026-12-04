using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A talk between one of a Dvergr envoy and one of the village's vikings, which the envoy's life (see EnvoyLife) and
	/// the village viking's job (see VillageLife.EnvoyTalkJob) share - the one who started it walks up to the other, then
	/// they take turns to speak a line each, the one who started it first
	/// </summary>
	/// <remarks>
	/// The envoy's side runs the turns, so a talk only goes on while both are run by the same client
	/// </remarks>
	internal class EnvoyTalk
	{
		/// <summary>
		/// How near the two stand to talk, in meters, how long they have to meet, and how long each turn lasts at least
		/// and at most, in seconds
		/// </summary>
		internal const float TalkDistance = 1.8f;
		internal const float MeetTime = 30f;
		internal const float TurnTimeMin = 3f;
		internal const float TurnTimeMax = 5f;

		/// <summary>
		/// The envoy's one in the talk, and the village's viking
		/// </summary>
		public readonly Character Envoy;
		public readonly Character Villager;

		/// <summary>
		/// Whether the envoy's one started it
		/// </summary>
		public readonly bool EnvoyLeads;

		/// <summary>
		/// What they say, a line a turn, how many have been said, and when the next is
		/// </summary>
		public readonly string[] Lines;
		public int Said;
		public float NextTurn;

		/// <summary>
		/// Whether the one who started it has reached the other, whether it's over, and whether it ran to its end
		/// </summary>
		public bool Met;
		public bool Over;
		public bool Finished;

		/// <summary>
		/// When the talk gives up, in Time.time seconds - pushed back once they meet, by the time its lines take
		/// </summary>
		public float Until;

		/// <summary>
		/// What happens once the last line is said, or null
		/// </summary>
		public readonly System.Action Done;

		/// <summary>
		/// Starts a talk
		/// </summary>
		/// <param name="envoy">The envoy's one</param>
		/// <param name="villager">The village's viking</param>
		/// <param name="envoyLeads">Whether the envoy's one started it</param>
		/// <param name="lines">What they say, the one who started it first</param>
		/// <param name="done">What happens once the last line is said, or null</param>
		public EnvoyTalk(Character envoy, Character villager, bool envoyLeads, string[] lines, System.Action done = null)
		{
			Envoy = envoy;
			Villager = villager;
			EnvoyLeads = envoyLeads;
			Lines = lines ?? new string[0];
			Done = done;
			Until = Time.time + MeetTime;
		}

		/// <summary>
		/// Gets the one who speaks the next line
		/// </summary>
		/// <returns>The speaker</returns>
		public Character Speaker()
		{
			return(((Said % 2 == 0) == EnvoyLeads) ? Envoy : Villager);
		}

		/// <summary>
		/// Gets the one who started it
		/// </summary>
		/// <returns>The leader</returns>
		public Character Leader()
		{
			return(EnvoyLeads ? Envoy : Villager);
		}

		/// <summary>
		/// Checks whether either of them has gone - dead, destroyed or no longer run here
		/// </summary>
		/// <returns>True when one has</returns>
		public bool Broken()
		{
			return(Gone(Envoy) || Gone(Villager));
		}

		/// <summary>
		/// Checks whether one of the two has gone
		/// </summary>
		/// <param name="character">The one</param>
		/// <returns>True when it's dead, destroyed or no longer run by this client</returns>
		private static bool Gone(Character character)
		{
			return(character == null || character.IsDead() || character.m_nview == null || !character.m_nview.IsValid() || !character.m_nview.IsOwner());
		}

		/// <summary>
		/// Notes that the one who started it has reached the other, starting the turns with its first line
		/// </summary>
		public void Meet()
		{
			if (Met)
			{
				return;
			}
			Met = true;
			Until = Time.time + Lines.Length * TurnTimeMax + TurnTimeMax;
			NextTurn = Time.time;
		}

		/// <summary>
		/// Has the one whose turn it is say the next line once its turn comes, calling the other by its first name when
		/// it has one (see VikingNames.CallName), and ends the talk once every line has had its turn, running what
		/// happens then
		/// </summary>
		public void Tick()
		{
			if (Over || !Met || Time.time < NextTurn)
			{
				return;
			}
			if (Said >= Lines.Length)
			{
				Finished = true;
				Over = true;
				if (Done != null)
				{
					Done();
				}
				return;
			}
			Character speaker = Speaker();
			Character listener = ((speaker == Envoy) ? Villager : Envoy);
			string listenerName = (VikingCore.IsLivingViking(listener) ? VikingNames.CallName(listener) : "");
			VikingSpeech.Chatter(speaker, EnvoySpeech.Address(Lines[Said], listenerName), VikingSpeech.TalkTime);
			if (VikingCore.IsLivingViking(speaker) && Random.value < 0.3f)
			{
				VikingPoses.Gesture(speaker);
			}
			Said++;
			NextTurn = Time.time + Random.Range(TurnTimeMin, TurnTimeMax);
		}

		/// <summary>
		/// Ends the talk early
		/// </summary>
		public void End()
		{
			Over = true;
		}
	}
}
