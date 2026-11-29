using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A stretch bent onto the bones - the arms reach overhead, the back arches and the head tilts back - played by a
	/// PC viking (see VikingPoses.Stretch) and by a player with the stretch command (see PlayerPoses). Its owner writes
	/// when it started to the character's ZDO, and every client that sees it while it's fresh waits for the character
	/// to be up on its feet and standing still to play it, fading it out early when it moves off, attacks, staggers,
	/// swims or dies
	/// </summary>
	internal class StretchPose
	{
		/// <summary>
		/// How long the stretch lasts once the character is standing, in seconds
		/// </summary>
		public const float Duration = 2.4f;

		/// <summary>
		/// Seconds the stretch takes to ease out at its end, and to fade away when it's cut short - the rest of it is the
		/// reach up
		/// </summary>
		internal const float EaseOut = 0.8f;
		private const float CancelTime = 0.3f;

		/// <summary>
		/// How much of the stretch is reached half way through the reach up, the rest coming over the other half (see
		/// PoseCurves.StretchCurve)
		/// </summary>
		internal const float ReachAtHalf = 0.95f;

		/// <summary>
		/// How long a stretch waits for the character to get up from a bed, chair or the floor before it's dropped, in
		/// seconds
		/// </summary>
		private const float WaitMax = 2f;

		/// <summary>
		/// How fast the character can walk forward before a stretch fades away, in meters a second
		/// </summary>
		public const float MaxSpeed = 0.5f;

		/// <summary>
		/// Degrees the back arches and the head tilts back at the height of the stretch
		/// </summary>
		private const float ArchAngle = 16f;
		private const float HeadAngle = 22f;

		/// <summary>
		/// How the arms reach overhead - the degrees in front of straight up they reach to over the first half of the
		/// reach up, before swinging to straight up over the second (see PoseCurves.StretchArmsUp), how far out to the
		/// side the upper arms point and how far in the forearms lean, against straight up, and how far the shoulders
		/// lift
		/// </summary>
		private const float ArmFrontAngle = 22f;
		private const float ArmOutward = 0.2f;
		private const float ForearmInward = 0.08f;
		private const float Shrug = 0.3f;

		/// <summary>
		/// The stretch start this client has seen, in ZNet time ticks, whether it's waiting for the character to stand
		/// and since when, by the game's time, when it started on this client, or a negative number while it isn't
		/// stretching, how far into it it got, and how much of it is shown, from 0 to 1
		/// </summary>
		private long seen;
		private bool pending;
		private float waitStart;
		private float start = -1f;
		private float time;
		private float weight;

		/// <summary>
		/// Whether a stretch is waiting for the character to stand, and whether one is playing - not counting one
		/// fading away after it was cut short
		/// </summary>
		public bool Waiting => pending;
		public bool Playing => start >= 0f;

		/// <summary>
		/// Checks whether a stretch started at a moment is still going on, so another isn't started over it
		/// </summary>
		/// <param name="started">When it started, in ZNet time ticks, or 0 for none</param>
		/// <param name="now">The time, in ZNet time ticks</param>
		/// <returns>True when it is</returns>
		internal static bool Going(long started, long now)
		{
			return(started != 0L && now - started < NetTime.Ticks(Duration));
		}

		/// <summary>
		/// Notices a new stretch in the ZDO, which waits for the character to stand when it's fresh enough to play
		/// </summary>
		/// <param name="started">When the stretch in the ZDO started, in ZNet time ticks, or 0 for none</param>
		public void Notice(long started)
		{
			if (started == seen)
			{
				return;
			}
			seen = started;
			start = -1f;
			pending = PoseCurves.StretchFresh(started, NetTime.Now());
			waitStart = Time.time;
		}

		/// <summary>
		/// Moves the stretch on to this frame - starting a waiting one once the character can stretch, or dropping it
		/// when it waits too long, and cutting one short when it can't go on
		/// </summary>
		/// <param name="canStart">Whether the character can start stretching now - on its feet, standing still and
		/// doing nothing else</param>
		/// <param name="canGoOn">Whether it can go on stretching now, for one already playing</param>
		/// <param name="dt">Seconds since the last frame</param>
		/// <returns>True when there's some of a stretch to bend onto the bones this frame</returns>
		public bool Advance(bool canStart, bool canGoOn, float dt)
		{
			bool started = false;
			if (pending)
			{
				if (canStart)
				{
					pending = false;
					start = Time.time;
					started = true;
				}
				else if (Time.time - waitStart > WaitMax)
				{
					pending = false;
				}
			}
			if (start >= 0f)
			{
				time = Time.time - start;
				// One that starts this frame could start, so it can go on
				if (time >= Duration || (!canGoOn && !started))
				{
					start = -1f;
				}
			}
			if (start >= 0f)
			{
				weight = PoseCurves.StretchCurve(time);
			}
			else
			{
				weight = Mathf.MoveTowards(weight, 0f, dt / CancelTime);
			}
			return(weight > 0f);
		}

		/// <summary>
		/// Arches the back, tilts the head back and reaches the arms overhead - up in front of the head, then swinging
		/// to straight up
		/// </summary>
		/// <param name="bones">The character's bones, saved for this frame</param>
		public void Bend(PoseBones bones)
		{
			Transform root = bones.Root;
			Vector3 up = root.up;
			Vector3 right = root.right;
			float arch = ArchAngle * weight;
			bones.ArchBack(arch);
			Vector3 bodyUp = Quaternion.AngleAxis(-arch, right) * up;
			// Turning about the right axis by a positive angle tips a bone's top forward
			Vector3 armUp = Quaternion.AngleAxis(ArmFrontAngle * (1f - PoseCurves.StretchArmsUp(time)), right) * up;
			for (int i = 0; i < 2; i++)
			{
				Transform arm = bones.Arms[i];
				Transform foreArm = bones.ForeArms[i];
				if (arm == null || foreArm == null)
				{
					continue;
				}
				float side = ((i == 0) ? -1f : 1f);
				Transform shoulder = bones.Shoulders[i];
				if (shoulder != null)
				{
					Vector3 toArm = arm.position - shoulder.position;
					PoseBones.Turn(shoulder, toArm, toArm.normalized + bodyUp * Shrug, weight);
				}
				Vector3 upper = armUp + right * (side * ArmOutward);
				PoseBones.Turn(arm, foreArm.position - arm.position, upper, weight);
				Transform hand = bones.Hands[i];
				if (hand != null)
				{
					Vector3 lower = armUp - right * (side * ForearmInward);
					PoseBones.Turn(foreArm, hand.position - foreArm.position, lower, weight);
				}
			}
			float tilt = HeadAngle * weight;
			bones.TurnHead(-tilt, 0f, 0f);
		}
	}
}
