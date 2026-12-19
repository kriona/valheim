using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The math of bending a leg sitting on a seat so its foot rests on the floor, rather than sinking through it (see
	/// ChairFeet) or hanging above it (see DvergrSitPose)
	/// </summary>
	internal static class LegPose
	{
		/// <summary>
		/// Works out where the knee and ankle go for a leg hanging from a seat to rest its foot on the floor - the ankle
		/// raised straight up to the lowest it can be, and the knee bending up toward a side to make room, the thigh and
		/// shin keeping their lengths
		/// </summary>
		/// <param name="hip">Where the thigh starts</param>
		/// <param name="knee">Where the knee hangs</param>
		/// <param name="ankle">Where the ankle hangs</param>
		/// <param name="lowest">The lowest the ankle can be - the floor's height and the ankle's height above it</param>
		/// <param name="pole">Which way the knee bends</param>
		/// <param name="newKnee">Set to where the knee goes</param>
		/// <param name="newAnkle">Set to where the ankle goes</param>
		/// <returns>False when the ankle hangs at lowest or above, the leg left as it is</returns>
		internal static bool FootOnFloor(Vector3 hip, Vector3 knee, Vector3 ankle, float lowest, Vector3 pole, out Vector3 newKnee, out Vector3 newAnkle)
		{
			newKnee = knee;
			newAnkle = ankle;
			if (ankle.y >= lowest)
			{
				return(false);
			}
			FootToFloor(hip, knee, ankle, lowest, pole, out newKnee, out newAnkle);
			return(true);
		}

		/// <summary>
		/// Works out where the knee and ankle go for a leg sitting on a seat to put its foot on the floor, up or down - the
		/// ankle moved straight up or down to its height above the floor, the knee bending toward a side, the thigh and
		/// shin keeping their lengths. A leg too short to reach the floor straightens toward it, its ankle as low as it
		/// reaches
		/// </summary>
		/// <param name="hip">Where the thigh starts</param>
		/// <param name="knee">Where the knee is</param>
		/// <param name="ankle">Where the ankle is</param>
		/// <param name="height">The height the ankle goes to - the floor's height and the ankle's height above it</param>
		/// <param name="pole">Which way the knee bends</param>
		/// <param name="newKnee">Set to where the knee goes</param>
		/// <param name="newAnkle">Set to where the ankle goes</param>
		internal static void FootToFloor(Vector3 hip, Vector3 knee, Vector3 ankle, float height, Vector3 pole, out Vector3 newKnee, out Vector3 newAnkle)
		{
			float lower = Vector3.Distance(knee, ankle);
			Vector3 target = new Vector3(ankle.x, height, ankle.z);
			newKnee = ArmPose.Elbow(hip, target, Vector3.Distance(hip, knee), lower, pole);
			Vector3 shin = target - newKnee;
			newAnkle = ((shin.sqrMagnitude > 0.000001f) ? newKnee + shin.normalized * lower : target);
		}

		/// <summary>
		/// Works out which way a foot points from its ankle to rest flat on the floor - its toes down at a height above
		/// the floor, turned the way they point now, the foot keeping its length
		/// </summary>
		/// <param name="ankle">Where the ankle is</param>
		/// <param name="toes">Where the toes are now</param>
		/// <param name="toeLowest">The lowest the toes can be - the floor's height and the toes' height above it</param>
		/// <param name="forward">The way the toes point when they point straight up or down now, level</param>
		/// <returns>The direction from the ankle to where the toes go, as long as the foot</returns>
		internal static Vector3 FlatFoot(Vector3 ankle, Vector3 toes, float toeLowest, Vector3 forward)
		{
			Vector3 foot = toes - ankle;
			float length = foot.magnitude;
			Vector3 level = new Vector3(foot.x, 0f, foot.z);
			level = ((level.sqrMagnitude > 0.000001f) ? level.normalized : new Vector3(forward.x, 0f, forward.z).normalized);
			float drop = Mathf.Clamp(ankle.y - toeLowest, -length, length);
			return(level * Mathf.Sqrt(Mathf.Max(0f, length * length - drop * drop)) + Vector3.down * drop);
		}
	}
}
