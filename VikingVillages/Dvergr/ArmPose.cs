using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The math of bending an arm to reach a point, for the poses that move a hand somewhere the animator didn't put it
	/// (see DvergrSitPose)
	/// </summary>
	internal static class ArmPose
	{
		/// <summary>
		/// How much short of straight, or of folded flat, an arm stops, in meters
		/// </summary>
		private const float Slack = 0.0001f;

		/// <summary>
		/// Works out where the elbow goes for the wrist to reach a point - the upper arm and forearm keeping their
		/// lengths, the elbow bending toward a side - with the arm straight toward the point when it's out of reach
		/// </summary>
		/// <param name="shoulder">Where the shoulder is</param>
		/// <param name="wrist">Where the wrist should go</param>
		/// <param name="upper">How long the upper arm is</param>
		/// <param name="lower">How long the forearm is</param>
		/// <param name="pole">Which way the elbow bends</param>
		/// <returns>Where the elbow goes</returns>
		internal static Vector3 Elbow(Vector3 shoulder, Vector3 wrist, float upper, float lower, Vector3 pole)
		{
			Vector3 reach = wrist - shoulder;
			float distance = reach.magnitude;
			Vector3 bend = Vector3.ProjectOnPlane(pole, ((distance > Slack) ? reach / distance : Vector3.up));
			if (bend.sqrMagnitude < Slack * Slack)
			{
				bend = Vector3.Cross(reach, Vector3.up);
				if (bend.sqrMagnitude < Slack * Slack)
				{
					bend = Vector3.right;
				}
			}
			bend.Normalize();
			if (distance <= Slack)
			{
				return(shoulder + bend * upper);
			}
			Vector3 toward = reach / distance;
			float clamped = Mathf.Clamp(distance, Mathf.Abs(upper - lower) + Slack, upper + lower - Slack);
			// How far along toward the point the elbow lies, and how far out to the side, from the two lengths
			float along = (upper * upper - lower * lower + clamped * clamped) / (2f * clamped);
			float side = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
			return(shoulder + toward * along + bend * side);
		}
	}
}
