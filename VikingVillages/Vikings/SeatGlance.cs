using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A seated viking glancing around now and then while it isn't talking - its head turning to one side, holding a
	/// moment and turning back. Each client picks the glances itself, since they're too small to need to match
	/// </summary>
	internal class SeatGlance
	{
		/// <summary>
		/// Seconds between glances
		/// </summary>
		private const float IntervalMin = 4f;
		private const float IntervalMax = 12f;

		/// <summary>
		/// Seconds a glance takes to turn the head, how long it holds there, and how long it takes to turn back
		/// </summary>
		internal const float TurnIn = 0.6f;
		private const float HoldMin = 1f;
		private const float HoldMax = 2.5f;
		internal const float TurnOut = 0.8f;

		/// <summary>
		/// Degrees a glance turns the head to the side and nods it up or down
		/// </summary>
		private const float YawMin = 20f;
		private const float YawMax = 55f;
		private const float PitchMax = 8f;

		/// <summary>
		/// Seconds the glances take to fade out when the viking gets up or something else takes its head
		/// </summary>
		private const float FadeTime = 0.4f;

		/// <summary>
		/// When the glance playing started by the game's time, or a negative number for none, how long it holds, its
		/// degrees of turn and nod, when the next starts, and how much of them is shown, from 0 to 1
		/// </summary>
		private float start = -1f;
		private float hold;
		private float yaw;
		private float pitch;
		private float next = -1f;
		private float weight;

		/// <summary>
		/// Works out how far a glance has the head turned at a moment in it
		/// </summary>
		/// <param name="time">Seconds since it started</param>
		/// <param name="hold">How long it holds</param>
		/// <returns>From 0 to 1</returns>
		internal static float Curve(float time, float hold)
		{
			float end = TurnIn + hold + TurnOut;
			if (time <= 0f || time >= end)
			{
				return(0f);
			}
			return(YawnPose.Ease(time, 0f, TurnIn, TurnIn + hold, end));
		}

		/// <summary>
		/// Moves the glances on to this frame, starting one when it's time and the viking can glance
		/// </summary>
		/// <param name="allowed">Whether the viking sits with its head free - not talking, yawning or the like</param>
		/// <param name="dt">Seconds since the last frame</param>
		/// <returns>True when there's some of a glance to bend onto the head this frame</returns>
		public bool Advance(bool allowed, float dt)
		{
			float now = Time.time;
			weight = Mathf.MoveTowards(weight, (allowed ? 1f : 0f), dt / FadeTime);
			if (!allowed)
			{
				next = -1f;
				if (weight <= 0f)
				{
					start = -1f;
				}
			}
			else
			{
				if (next < 0f)
				{
					next = now + Random.Range(IntervalMin, IntervalMax);
				}
				if (start >= 0f && now - start >= TurnIn + hold + TurnOut)
				{
					start = -1f;
				}
				if (start < 0f && now >= next)
				{
					start = now;
					hold = Random.Range(HoldMin, HoldMax);
					yaw = Random.Range(YawMin, YawMax) * ((Random.value < 0.5f) ? -1f : 1f);
					pitch = Random.Range(-PitchMax, PitchMax);
					next = now + TurnIn + hold + TurnOut + Random.Range(IntervalMin, IntervalMax);
				}
			}
			return(start >= 0f && weight > 0f);
		}

		/// <summary>
		/// Turns the head this frame's share of the glance
		/// </summary>
		/// <param name="bones">The viking's bones, saved for this frame</param>
		public void Bend(PoseBones bones)
		{
			float shown = Curve(Time.time - start, hold) * weight;
			bones.TurnHead(pitch * shown, yaw * shown, 0f);
		}
	}
}
