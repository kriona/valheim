using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The handshake the vv_shake command forces on two vikings or Dvergr (see ShakeCommand), taking both over
	/// entirely in place of their AI, village life and everything else they'd do (see ForcedShakePatches): each walks to
	/// its side of a spot with room around it (see VillageLife.MeetingSpots) and faces the other, then the one who leads
	/// steps in and shakes the other's hand (see HandshakePose), and both stand facing each other while it lasts. It
	/// lets go of them once the handshake is over, after GiveUp seconds, or when either dies, goes or is run by
	/// another client
	/// </summary>
	internal static class ForcedShake
	{
		/// <summary>
		/// How near its side of the meeting spot each walks, in meters
		/// </summary>
		private const float SpotReach = 0.35f;

		/// <summary>
		/// How long it tries before letting go of them, in seconds
		/// </summary>
		private const float GiveUp = 60f;

		/// <summary>
		/// How long one walking to its spot can go without getting StuckProgress meters nearer before it stays where it
		/// is, in seconds
		/// </summary>
		private const float StuckTime = 4f;
		private const float StuckProgress = 0.1f;

		/// <summary>
		/// How much farther apart than they stand to shake hands the one who leads walks up by its path rather than
		/// stepping straight in, in meters
		/// </summary>
		private const float PathBeyond = 1f;

		/// <summary>
		/// How much nearer than they stand to shake hands the two can come before the one who leads backs away, in
		/// meters, and how fast it backs away, as a share of its walk
		/// </summary>
		private const float TooNear = 0.08f;
		private const float BackPace = 0.3f;

		/// <summary>
		/// The most degrees either can be turned from the other to start shaking hands, and the most seconds after the
		/// stepping in it waits for them to turn
		/// </summary>
		private const float FaceAngle = 15f;
		private const float FaceWait = 2f;

		/// <summary>
		/// The two shaking hands, where each stands, whether each got there, the nearest each has been to its spot and
		/// when it last got nearer, and when the stepping in ends and the handshake ends, in Time.time seconds, or -1
		/// before then
		/// </summary>
		private class Pair
		{
			public Character Starter;
			public Character Partner;
			public Vector3 StarterSpot;
			public Vector3 PartnerSpot;
			public bool StarterThere;
			public bool PartnerThere;
			public float StarterNearest = float.MaxValue;
			public float PartnerNearest = float.MaxValue;
			public float StarterNearerAt;
			public float PartnerNearerAt;
			public float GiveUpAt;
			public float StepUntil = -1f;
			public float ShookUntil = -1f;
		}

		/// <summary>
		/// The pairs being shaken
		/// </summary>
		private static readonly List<Pair> pairs = new List<Pair>();

		/// <summary>
		/// Takes two over to shake hands, letting go of any pair either was in
		/// </summary>
		/// <param name="starter">The one who steps in and shakes, which has a handshake (see HandshakePose)</param>
		/// <param name="partner">Whose hand they shake</param>
		/// <param name="where">Where they meet, for the console</param>
		internal static void Start(Character starter, Character partner, out string where)
		{
			Pair old;
			while ((old = Find(starter) ?? Find(partner)) != null)
			{
				Finish(old, "a new handshake on command");
			}
			VillageLife.MeetingSpots(starter.transform.position, partner.transform.position, HandshakePose.Apart(starter, partner), out Vector3 own, out Vector3 theirs, out string kind);
			pairs.Add(new Pair { Starter = starter, Partner = partner, StarterSpot = own, PartnerSpot = theirs, StarterNearerAt = Time.time, PartnerNearerAt = Time.time, GiveUpAt = Time.time + GiveUp });
			where = kind + ", at " + Coords.Of(own, "F1") + " and " + Coords.Of(theirs, "F1");
			Plugin.Log.LogInfo("Shake: " + TestLog.Name(starter) + " and " + TestLog.Name(partner) + " meet to shake hands on command " + where);
		}

		/// <summary>
		/// Checks whether a creature is taken over for a handshake
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it is</returns>
		internal static bool Has(Character character)
		{
			return(pairs.Count > 0 && Find(character) != null);
		}

		/// <summary>
		/// Moves a creature taken over for a handshake, in place of its AI's update and everything that goes with it, on
		/// the client that runs it
		/// </summary>
		/// <param name="ai">Its AI</param>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True when it moved it, so the AI's update is skipped</returns>
		internal static bool Drive(BaseAI ai, float dt)
		{
			if (pairs.Count == 0 || ai == null)
			{
				return(false);
			}
			Pair pair = Find(ai.m_character);
			if (pair == null || ai.m_nview == null || !ai.m_nview.IsValid() || !ai.m_nview.IsOwner())
			{
				return(false);
			}
			string over = Over(pair);
			if (over != null)
			{
				Finish(pair, over);
				return(false);
			}
			bool starter = (ai.m_character == pair.Starter);
			Character other = (starter ? pair.Partner : pair.Starter);
			// Its AI's update, which sheathes a viking's weapon, is skipped, so it's sheathed here - the game's Dvergr
			// sling theirs themselves (see DvergrSheathe)
			VikingCore core = ai.GetComponent<VikingCore>();
			if (core != null)
			{
				core.UpdateSheath(true);
			}
			float apart = HandshakePose.Apart(pair.Starter, pair.Partner);
			if (pair.ShookUntil >= 0f)
			{
				// One kneeling stays down rather than backing away
				Hold(ai, other, apart, starter && !HandshakePose.Kneels(ai.m_character, other));
				return(true);
			}
			if (pair.StepUntil >= 0f)
			{
				if (starter)
				{
					StepIn(ai, pair, apart, dt);
				}
				else
				{
					Hold(ai, other, apart, false);
				}
				return(true);
			}
			Vector3 spot = (starter ? pair.StarterSpot : pair.PartnerSpot);
			bool there = (starter ? pair.StarterThere : pair.PartnerThere);
			float fromSpot = Utils.DistanceXZ(ai.transform.position, spot);
			if (!there && fromSpot > SpotReach + 0.15f && !ai.MoveTo(dt, spot, SpotReach, false))
			{
				if (!Stuck(pair, starter, fromSpot))
				{
					return(true);
				}
				Plugin.Log.LogInfo("Shake: " + TestLog.Name(ai.m_character) + " can't get to their spot, " + fromSpot.ToString("F1") + "m from it, and stays where they are");
			}
			if (starter)
			{
				pair.StarterThere = true;
			}
			else
			{
				pair.PartnerThere = true;
			}
			Hold(ai, other, apart, false);
			if (pair.StarterThere && pair.PartnerThere)
			{
				// It may take a little longer to step in when either couldn't get all the way to its side
				pair.StepUntil = Time.time + VillageLife.ShakeStepTime + Utils.DistanceXZ(pair.Starter.transform.position, pair.Partner.transform.position);
			}
			return(true);
		}

		/// <summary>
		/// Checks whether one walking to its spot has stopped getting nearer it, noting how near it's got
		/// </summary>
		/// <param name="pair">The pair</param>
		/// <param name="starter">True for the one who leads, false for the other</param>
		/// <param name="fromSpot">How far it is from its spot, in meters</param>
		/// <returns>True when it's gone StuckTime seconds without getting StuckProgress meters nearer</returns>
		private static bool Stuck(Pair pair, bool starter, float fromSpot)
		{
			float nearest = (starter ? pair.StarterNearest : pair.PartnerNearest);
			if (fromSpot < nearest - StuckProgress)
			{
				if (starter)
				{
					pair.StarterNearest = fromSpot;
					pair.StarterNearerAt = Time.time;
				}
				else
				{
					pair.PartnerNearest = fromSpot;
					pair.PartnerNearerAt = Time.time;
				}
				return(false);
			}
			return(Time.time - (starter ? pair.StarterNearerAt : pair.PartnerNearerAt) >= StuckTime);
		}

		/// <summary>
		/// Brings the one who leads in toward the other until they're as far apart as their bodies have them stand (see
		/// HandshakePose.Apart) - walking up by its path while it's far, then stepping straight in, slowing as it nears so
		/// it doesn't carry on into them - then, once both face each other, shakes their hand. It shakes once the stepping
		/// in is over, wherever it got to, and once FaceWait seconds after that, however they're turned
		/// </summary>
		/// <param name="ai">The one who leads's AI</param>
		/// <param name="pair">The pair</param>
		/// <param name="apart">How far apart they stand to shake hands, in meters</param>
		/// <param name="dt">Seconds since the AI's last update</param>
		private static void StepIn(BaseAI ai, Pair pair, float apart, float dt)
		{
			Vector3 toward = pair.Partner.transform.position - pair.Starter.transform.position;
			toward.y = 0f;
			float distance = toward.magnitude;
			if (Time.time < pair.StepUntil)
			{
				if (distance > apart + PathBeyond)
				{
					ai.MoveTo(dt, pair.Partner.transform.position, apart, false);
					return;
				}
				float pace = ClaspShape.StepPace(distance, apart);
				if (pace > 0f)
				{
					ai.MoveTowards(toward / distance, false);
					ai.m_character.SetMoveDir(ai.m_character.m_moveDir * pace);
					return;
				}
			}
			Hold(ai, pair.Partner, apart, true);
			if (Time.time < pair.StepUntil + FaceWait && !(Faces(pair.Starter, pair.Partner) && Faces(pair.Partner, pair.Starter)))
			{
				return;
			}
			if (!HandshakePose.Shake(pair.Starter, pair.Partner))
			{
				Finish(pair, TestLog.Name(pair.Starter) + " has no handshake pose, or " + TestLog.Name(pair.Partner) + " isn't networked");
				return;
			}
			pair.ShookUntil = Time.time + HandshakePose.Lasts(pair.Starter, pair.Partner);
			Plugin.Log.LogInfo("Shake: " + TestLog.Name(pair.Starter) + " shakes hands with " + TestLog.Name(pair.Partner) + " on command, " + distance.ToString("F2") + "m from them, turned " + TurnedFrom(pair.Starter, pair.Partner).ToString("F0") + " and " + TurnedFrom(pair.Partner, pair.Starter).ToString("F0") + " degrees from each other");
		}

		/// <summary>
		/// Stands a creature facing another's eyes - still, or for the one who leads, backing slowly away while they're
		/// nearer than they stand to shake hands, so their bodies don't push at each other
		/// </summary>
		/// <param name="ai">Its AI</param>
		/// <param name="other">The other</param>
		/// <param name="apart">How far apart they stand to shake hands, in meters</param>
		/// <param name="keepsApart">True for the one who leads, which backs away</param>
		private static void Hold(BaseAI ai, Character other, float apart, bool keepsApart)
		{
			ai.LookAt(other.GetEyePoint());
			Vector3 toward = other.transform.position - ai.transform.position;
			toward.y = 0f;
			float distance = toward.magnitude;
			if (keepsApart && distance > 0.01f && distance < apart - TooNear)
			{
				ai.m_character.SetMoveDir(-toward / distance * BackPace);
				return;
			}
			ai.StopMoving();
		}

		/// <summary>
		/// Checks whether a creature is turned toward another, within FaceAngle
		/// </summary>
		/// <param name="who">The creature</param>
		/// <param name="other">The other</param>
		/// <returns>True when it is</returns>
		private static bool Faces(Character who, Character other)
		{
			return(TurnedFrom(who, other) <= FaceAngle);
		}

		/// <summary>
		/// Works out how far a creature is turned from facing another, along the ground
		/// </summary>
		/// <param name="who">The creature</param>
		/// <param name="other">The other</param>
		/// <returns>The angle, in degrees</returns>
		private static float TurnedFrom(Character who, Character other)
		{
			Vector3 toward = other.transform.position - who.transform.position;
			Vector3 forward = who.transform.forward;
			toward.y = 0f;
			forward.y = 0f;
			if (toward.sqrMagnitude < 1e-6f || forward.sqrMagnitude < 1e-6f)
			{
				return(0f);
			}
			return(Vector3.Angle(forward, toward));
		}

		/// <summary>
		/// Finds why a pair is let go of, when it is
		/// </summary>
		/// <param name="pair">The pair</param>
		/// <returns>Why, or null while they carry on</returns>
		private static string Over(Pair pair)
		{
			if (pair.Starter == null || pair.Partner == null || pair.Starter.IsDead() || pair.Partner.IsDead())
			{
				return("one of them died or is gone");
			}
			if (pair.ShookUntil >= 0f && Time.time >= pair.ShookUntil)
			{
				return("the handshake is over");
			}
			if (Time.time >= pair.GiveUpAt)
			{
				return("it gave up after " + GiveUp.ToString("F0") + "s, " + (pair.StarterThere ? "" : TestLog.Name(pair.Starter) + " not at their spot, ") + (pair.PartnerThere ? "" : TestLog.Name(pair.Partner) + " not at their spot, ") + Utils.DistanceXZ(pair.Starter.transform.position, pair.Partner.transform.position).ToString("F1") + "m apart");
			}
			if (!Runs(pair.Starter) || !Runs(pair.Partner))
			{
				return("another client runs one of them");
			}
			return(null);
		}

		/// <summary>
		/// Checks whether this client runs a creature
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it does</returns>
		private static bool Runs(Character character)
		{
			return(character.m_nview != null && character.m_nview.IsValid() && character.m_nview.IsOwner());
		}

		/// <summary>
		/// Lets go of a pair, ending its handshake
		/// </summary>
		/// <param name="pair">The pair</param>
		/// <param name="why">Why, for the log</param>
		private static void Finish(Pair pair, string why)
		{
			pairs.Remove(pair);
			HandshakePose.End(pair.Starter);
			Plugin.Log.LogInfo("Shake: " + ((pair.Starter != null) ? TestLog.Name(pair.Starter) : "someone") + " and " + ((pair.Partner != null) ? TestLog.Name(pair.Partner) : "someone") + " are let go of - " + why);
		}

		/// <summary>
		/// Finds the pair a creature is in
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>The pair, or null</returns>
		private static Pair Find(Character character)
		{
			if (character == null)
			{
				return(null);
			}
			foreach (Pair pair in pairs)
			{
				if (pair.Starter == character || pair.Partner == character)
				{
					return(pair);
				}
			}
			return(null);
		}
	}
}
