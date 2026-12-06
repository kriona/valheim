using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A kiss bent onto the bones of a PC viking facing its partner (see VikingPoses.Kiss) - the upper body leans in until
	/// the two faces meet, the head tilts to its own right, so the two tilt opposite ways, and both hands take hold of the
	/// partner's upper arms - with one heart rising above them once the faces meet. Its owner writes when it started and
	/// who with to the viking's ZDO, and every client that sees it while it's fresh plays it, fading it out early when
	/// the viking walks off, attacks, staggers, swims, dies or lies down
	/// </summary>
	internal class KissPose
	{
		/// <summary>
		/// How long a kiss lasts, in seconds
		/// </summary>
		public const float Duration = 4f;

		/// <summary>
		/// Seconds the body takes to lean in and back out, and when the hands start for the partner's arms and how long
		/// they take to get there and back
		/// </summary>
		internal const float LeanIn = 0.9f;
		internal const float LeanOut = 0.9f;
		internal const float HoldStart = 0.2f;
		internal const float HoldIn = 0.7f;
		internal const float HoldOut = 0.8f;

		/// <summary>
		/// Seconds into the kiss the heart rises, once the faces have met
		/// </summary>
		internal const float HeartAt = 1f;

		/// <summary>
		/// Seconds a kiss takes to fade away when it's cut short
		/// </summary>
		private const float CancelTime = 0.3f;

		/// <summary>
		/// How fast the viking can walk forward before a kiss fades away, in meters a second
		/// </summary>
		public const float MaxSpeed = StretchPose.MaxSpeed;

		/// <summary>
		/// How far apart the partners are taken to stand when the partner isn't loaded, in meters
		/// </summary>
		private const float UnseenApart = 0.8f;

		/// <summary>
		/// How far apart the two head bones end up, in meters, so the faces just meet
		/// </summary>
		private const float FaceGap = 0.17f;

		/// <summary>
		/// The most degrees the upper body leans in, however far apart the partners stand
		/// </summary>
		private const float MaxLean = 32f;

		/// <summary>
		/// How much of the lean the head takes back, so the face stays level rather than looking down, and the degrees it
		/// tilts to its right and nods down
		/// </summary>
		private const float HeadLevel = 0.7f;
		private const float HeadTilt = 15f;
		private const float HeadNod = 4f;

		/// <summary>
		/// Where the hands take hold of the partner's upper arms - how high up the partner, how far out to each side of
		/// their middle and how far toward this viking from it, in meters scaled with the partner
		/// </summary>
		private const float ArmHeight = 1.3f;
		private const float ArmSide = 0.22f;
		private const float ArmNear = 0.08f;

		/// <summary>
		/// Which way the elbows point as the hands take hold - down, out to their side and back toward this viking
		/// </summary>
		private const float ElbowDown = 1f;
		private const float ElbowOut = 0.5f;
		private const float ElbowBack = 0.3f;

		/// <summary>
		/// How high above the meeting of the heads the heart rises from, in meters
		/// </summary>
		internal const float HeartAbove = 0.35f;

		/// <summary>
		/// The kiss start this client has seen, in ZNet time ticks, when it started on this client, by the game's time,
		/// or a negative number once it's over or cut short, how far into it it got, how much of it is shown, from 1
		/// while it plays down to 0 as it fades, and whether its heart has risen
		/// </summary>
		private long seen;
		private float start = -1f;
		private float time;
		private float fade;
		private bool heartShown;

		/// <summary>
		/// Checks whether a kiss started at a moment is still going on
		/// </summary>
		/// <param name="started">When it started, in ZNet time ticks, or 0 for none</param>
		/// <param name="now">The time, in ZNet time ticks</param>
		/// <returns>True when it is</returns>
		internal static bool Going(long started, long now)
		{
			return(started != 0L && now - started < NetTime.Ticks(Duration));
		}

		/// <summary>
		/// Notices a new kiss in the ZDO and starts it when it's fresh enough to play, or fades the one playing away when
		/// the kiss in the ZDO is ended
		/// </summary>
		/// <param name="started">When the kiss in the ZDO started, in ZNet time ticks, or 0 for none</param>
		/// <returns>True when a new kiss started</returns>
		public bool Notice(long started)
		{
			if (started == seen)
			{
				return(false);
			}
			seen = started;
			if (!PoseCurves.StretchFresh(started, NetTime.Now()))
			{
				start = -1f;
				return(false);
			}
			start = Time.time;
			time = 0f;
			fade = 1f;
			heartShown = false;
			return(true);
		}

		/// <summary>
		/// Moves the kiss on to this frame, cutting it short when it isn't allowed now
		/// </summary>
		/// <param name="allowed">Whether the viking can kiss now</param>
		/// <param name="dt">Seconds since the last frame</param>
		/// <returns>True when there's some of a kiss to bend onto the bones this frame</returns>
		public bool Advance(bool allowed, float dt)
		{
			if (start >= 0f)
			{
				time = Time.time - start;
				if (time >= Duration)
				{
					start = -1f;
					fade = 0f;
				}
				else if (!allowed)
				{
					start = -1f;
				}
			}
			else if (fade > 0f)
			{
				fade = Mathf.MoveTowards(fade, 0f, dt / CancelTime);
			}
			return(fade > 0f);
		}

		/// <summary>
		/// Checks whether the heart is due to rise this frame - once, as the faces meet, while the kiss still plays - and
		/// notes that it has
		/// </summary>
		/// <returns>True when it is</returns>
		public bool TakeHeart()
		{
			if (heartShown || start < 0f || time < HeartAt)
			{
				return(false);
			}
			heartShown = true;
			return(true);
		}

		/// <summary>
		/// Bends this frame's share of the kiss onto the bones - leaning in toward the partner, tilting the head and taking
		/// hold of the partner's arms
		/// </summary>
		/// <param name="bones">The viking's bones, saved for this frame</param>
		/// <param name="partner">The partner, or null when this client doesn't have them loaded</param>
		public void Bend(PoseBones bones, Transform partner)
		{
			float body = YawnPose.Ease(time, 0f, LeanIn, Duration - LeanOut, Duration) * fade;
			float hold = YawnPose.Ease(time, HoldStart, HoldStart + HoldIn, Duration - HoldOut, Duration) * fade;
			Transform root = bones.Root;
			float scale = root.lossyScale.y;
			float apart = UnseenApart * scale;
			if (partner != null)
			{
				Vector3 between = partner.position - root.position;
				between.y = 0f;
				apart = between.magnitude;
			}
			float lean = 0f;
			if (bones.Head != null && bones.Spine.Length > 0)
			{
				float reach = Vector3.Dot(bones.Head.position - bones.Spine[0].position, root.up);
				float ahead = Vector3.Dot(bones.Head.position - root.position, root.forward);
				lean = LeanFor(apart, ahead, reach, FaceGap * scale, MaxLean) * body;
			}
			// A negative arch leans the upper body forward
			bones.ArchBack(-lean);
			bones.TurnHead(-lean * HeadLevel + HeadNod * body, 0f, HeadTilt * body);
			if (partner != null && hold > 0f)
			{
				for (int i = 0; i < 2; i++)
				{
					HoldArm(bones, i, partner, hold);
				}
			}
		}

		/// <summary>
		/// Checks whether a viking shows the heart of its kiss rather than its partner - the one with the lower ID, or the
		/// viking when the partner has none - so the pair shows one
		/// </summary>
		/// <param name="viking">The viking's ZDO's ID</param>
		/// <param name="partner">The partner's ZDO's ID</param>
		/// <returns>True when it does</returns>
		internal static bool ShowsHeart(ZDOID viking, ZDOID partner)
		{
			if (partner == ZDOID.None)
			{
				return(true);
			}
			if (viking.UserID != partner.UserID)
			{
				return(viking.UserID < partner.UserID);
			}
			return(viking.ID < partner.ID);
		}

		/// <summary>
		/// Works out where the heart rises - above the middle of the two heads, or above where they meet when the partner
		/// isn't loaded
		/// </summary>
		/// <param name="bones">The viking's bones</param>
		/// <param name="partner">The partner, or null</param>
		/// <returns>The spot</returns>
		public static Vector3 HeartSpot(PoseBones bones, Transform partner)
		{
			Transform root = bones.Root;
			float scale = root.lossyScale.y;
			Vector3 head = ((bones.Head != null) ? bones.Head.position : root.position + root.up * (1.7f * scale));
			Vector3 middle = ((partner != null) ? root.position + (partner.position - root.position) * 0.5f : root.position + root.forward * (UnseenApart * 0.5f * scale));
			middle.y = head.y;
			return(middle + root.up * (HeartAbove * scale));
		}

		/// <summary>
		/// Brings a hand to hold the partner's upper arm on its side, the elbow pointing down and out
		/// </summary>
		/// <param name="bones">The viking's bones</param>
		/// <param name="hand">0 for the left hand, 1 for the right</param>
		/// <param name="partner">The partner</param>
		/// <param name="hold">How far to bring it, from 0 to 1</param>
		private static void HoldArm(PoseBones bones, int hand, Transform partner, float hold)
		{
			Transform arm = bones.Arms[hand];
			Transform foreArm = bones.ForeArms[hand];
			Transform wristBone = bones.Hands[hand];
			if (arm == null || foreArm == null || wristBone == null)
			{
				return;
			}
			Transform root = bones.Root;
			Vector3 up = root.up;
			Vector3 right = root.right;
			Vector3 toward = partner.position - root.position;
			toward.y = 0f;
			toward = ((toward.sqrMagnitude > 1e-4f) ? toward.normalized : root.forward);
			float side = ((hand == 0) ? -1f : 1f);
			float scale = partner.lossyScale.y;
			Vector3 wrist = partner.position + up * (ArmHeight * scale) + right * (side * ArmSide * scale) - toward * (ArmNear * scale);
			Vector3 shoulder = arm.position;
			Vector3 elbow = foreArm.position;
			float upper = Vector3.Distance(shoulder, elbow);
			float lower = Vector3.Distance(elbow, wristBone.position);
			Vector3 pole = -up * ElbowDown + right * (side * ElbowOut) - toward * ElbowBack;
			Vector3 elbowTo = YawnPose.ElbowPoint(shoulder, wrist, upper, lower, pole);
			PoseBones.Turn(arm, elbow - shoulder, elbowTo - shoulder, hold);
			PoseBones.Turn(foreArm, wristBone.position - foreArm.position, wrist - foreArm.position, hold);
		}

		/// <summary>
		/// Works out how far the upper body leans in for the face to meet the partner's, who leans in the same - each head
		/// coming forward to half the gap between them, short of half FaceGap, by tipping the body over from the bottom
		/// of the spine
		/// </summary>
		/// <param name="apart">How far apart the two stand, level</param>
		/// <param name="ahead">How far the head already stands ahead of the viking's middle</param>
		/// <param name="reach">How high the head stands above the bottom of the spine</param>
		/// <param name="gap">How far apart the heads end up</param>
		/// <param name="most">The most degrees it leans</param>
		/// <returns>The degrees it leans, 0 when the heads already meet</returns>
		internal static float LeanFor(float apart, float ahead, float reach, float gap, float most)
		{
			float needed = apart * 0.5f - gap * 0.5f - ahead;
			if (needed <= 0f || reach <= 1e-3f)
			{
				return(0f);
			}
			return(Mathf.Min(most, Mathf.Asin(Mathf.Clamp01(needed / reach)) * Mathf.Rad2Deg));
		}
	}
}
