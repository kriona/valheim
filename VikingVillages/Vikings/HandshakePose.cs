using System.Collections;
using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A viking shaking hands with someone - a player, another viking or one of the Dvergr - by clasping forearms (see
	/// ClaspShape): each takes hold of the other's forearm in front of the elbow with the same hand, both left or both
	/// right, shakes it up and down a little and lets go. The viking's owner writes when it started, who with and which
	/// hand to the viking's ZDO (see Shake), and every client that sees it while it's fresh bends both arms - the
	/// viking's and its partner's - once the animators and every other pose have run, putting them back at the end of the
	/// frame. It fades away while the two stand too far apart or turned from each other, while either sits, lies down,
	/// swims, attacks or staggers, and when the viking's owner ends it (see End)
	/// </summary>
	[DefaultExecutionOrder(10001)]
	internal class HandshakePose : MonoBehaviour
	{
		/// <summary>
		/// On a viking, when its handshake started in ZNet time ticks, or 0, who it shakes hands with, and whether it's
		/// with the right hand rather than the left
		/// </summary>
		private static readonly int StartKey = "kriona.VikingVillages.vikingShake".GetStableHashCode();
		private static readonly KeyValuePair<int, int> PartnerKey = ZDO.GetHashZDOID("kriona.VikingVillages.vikingShakePartner");
		private static readonly int RightKey = "kriona.VikingVillages.vikingShakeRight".GetStableHashCode();

		/// <summary>
		/// How far apart the two can stand for the handshake to show, in meters at the viking's size
		/// </summary>
		private const float MaxApart = 1.4f;

		/// <summary>
		/// The most degrees either can be turned away from the other for the handshake to show
		/// </summary>
		private const float FaceAngle = 75f;

		/// <summary>
		/// Seconds the handshake takes to fade away, and back, as the two stop and start standing right for it
		/// </summary>
		private const float FitTime = 0.25f;

		/// <summary>
		/// How far in front of the other's elbow the longer forearm's wrist stops, so the palm holds the forearm, how far
		/// to either side of the line between the elbows each forearm lies, so the two lie side by side, and how far the
		/// hands go up and down as they shake, in meters at the viking's size
		/// </summary>
		private const float Grip = 0.13f;
		private const float Spacing = 0.035f;
		private const float PumpHeight = 0.04f;

		/// <summary>
		/// The handshakes playing on this client
		/// </summary>
		private static readonly List<HandshakePose> playing = new List<HandshakePose>();

		private Character character;
		private ZNetView nview;

		/// <summary>
		/// Whether this client draws nothing, being a dedicated server
		/// </summary>
		private bool dedicated;

		/// <summary>
		/// The handshake start this client has seen, in ZNet time ticks, when it started on this client, by the game's
		/// time, or a negative number while there's none, whether the viking's owner has ended it, and how much of it
		/// is shown while the two stand right for it, from 0 to 1
		/// </summary>
		private long seen;
		private float begin = -1f;
		private bool ending;
		private float fit;

		/// <summary>
		/// Who the viking shakes hands with, whether with the right hand, and the arm of each it bends
		/// </summary>
		private Character partner;
		private bool right;
		private ShakeArm own;
		private ShakeArm other;

		/// <summary>
		/// Whether the viking kneels to its partner, and its partner to it (see Kneels)
		/// </summary>
		private bool ownKneels;
		private bool otherKneels;

		/// <summary>
		/// On the viking's owner, those of the two who knelt for the handshake it started, and when they stand back up, in
		/// Time.time seconds (see StandUp)
		/// </summary>
		private readonly List<Character> kneeling = new List<Character>();
		private float standAt;

		/// <summary>
		/// Has a viking shake hands with someone - ending its yawn or stretch, which would take its arms - with the right
		/// hand or the left at random, or the one both have free when only one does
		/// </summary>
		/// <param name="viking">The viking, owned by this client</param>
		/// <param name="partner">Who it shakes hands with</param>
		/// <returns>False when the viking isn't owned here or has no handshake, or the partner isn't networked</returns>
		public static bool Shake(Character viking, Character partner)
		{
			HandshakePose pose = ((viking != null) ? viking.GetComponent<HandshakePose>() : null);
			if (pose == null || pose.nview == null || !pose.nview.IsValid() || !pose.nview.IsOwner() || partner == null || partner.m_nview == null || !partner.m_nview.IsValid())
			{
				return(false);
			}
			VikingPoses.EndYawnAndStretch(viking);
			bool rightFree = (HandFree(viking, true) && HandFree(partner, true));
			bool leftFree = (HandFree(viking, false) && HandFree(partner, false));
			// One kneeling to the other kneels now, shakes once it's down and stands once the hands have let go (see
			// VikingPoses.Emote)
			pose.StandUp();
			foreach (Character who in new Character[] { viking, partner })
			{
				if (Kneels(who, (who == viking) ? partner : viking))
				{
					pose.kneeling.Add(who);
					VikingPoses.Emote(who, VikingPoses.KneelEmote);
				}
			}
			bool kneels = (pose.kneeling.Count > 0);
			pose.standAt = Time.time + ClaspShape.KneelLead + ClaspShape.Duration;
			ZDO zdo = pose.nview.GetZDO();
			zdo.Set(PartnerKey, partner.m_nview.GetZDO().m_uid);
			zdo.Set(RightKey, ClaspShape.PicksRight(rightFree, leftFree, Random.value));
			zdo.Set(StartKey, NetTime.Now() + (kneels ? NetTime.Ticks(ClaspShape.KneelLead) : 0L));
			return(true);
		}

		/// <summary>
		/// Checks whether a character kneels to shake another's hand - a PC or NPC viking to one of the Dvergr, so its hand
		/// comes down to where the Dvergr can reach it
		/// </summary>
		/// <param name="who">The character</param>
		/// <param name="other">Whose hand it shakes</param>
		/// <returns>True when it kneels</returns>
		public static bool Kneels(Character who, Character other)
		{
			return(VikingCore.IsPlayerLikeViking(who) && !VikingCore.IsVillageDvergr(who) && IsDvergr(other));
		}

		/// <summary>
		/// Works out how long a handshake started now lasts, with the kneel before it and the standing back up after when
		/// one of the two kneels
		/// </summary>
		/// <param name="viking">The viking shaking hands</param>
		/// <param name="partner">Whose hand it shakes</param>
		/// <returns>How long, in seconds</returns>
		public static float Lasts(Character viking, Character partner)
		{
			return(ClaspShape.Duration + ((Kneels(viking, partner) || Kneels(partner, viking)) ? ClaspShape.KneelLead + ClaspShape.StandTime : 0f));
		}

		/// <summary>
		/// Checks whether a character shakes hands in a handshake playing on this client, as the one who leads or the one
		/// whose hand is shaken - so it puts its weapon away for it
		/// </summary>
		/// <param name="who">The character</param>
		/// <returns>True when it does</returns>
		public static bool Involves(Character who)
		{
			if (who == null)
			{
				return(false);
			}
			foreach (HandshakePose pose in playing)
			{
				if (pose != null && (pose.character == who || pose.partner == who))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Puts back the bones a character's handshakes turned this frame - called by the poses under the handshake
		/// before they put back their own, since each saved what it turned from after the one before had turned it, so
		/// they have to be put back last first or the bones are left turned into the next frame
		/// </summary>
		/// <param name="who">The character</param>
		public static void PutBackFor(Character who)
		{
			if (who == null)
			{
				return;
			}
			foreach (HandshakePose pose in playing)
			{
				if (pose != null && (pose.character == who || pose.partner == who))
				{
					pose.PutBonesBack();
				}
			}
		}

		/// <summary>
		/// Works out how far apart two stand to shake hands, by their bodies and whether either kneels (see
		/// ClaspShape.Apart)
		/// </summary>
		/// <param name="first">One of the two</param>
		/// <param name="second">The other</param>
		/// <returns>How far apart, in meters</returns>
		public static float Apart(Character first, Character second)
		{
			return(ClaspShape.Apart(IsDvergr(first), IsDvergr(second), Kneels(first, second) || Kneels(second, first)));
		}

		/// <summary>
		/// Checks whether a character is one of the Dvergr - the game's, a PC or NPC Dvergr or a Dvergr viking - whose cloak
		/// stands out wider than a player's or a viking's body
		/// </summary>
		/// <param name="who">The character</param>
		/// <returns>True when it is</returns>
		private static bool IsDvergr(Character who)
		{
			return(DvergrSheathe.IsFor(who) || VikingCore.IsVillageDvergr(who) || VikingCore.IsDvergrViking(who));
		}

		/// <summary>
		/// Ends a viking's handshake when it has one, fading it away on every client, and stands up those who knelt for it
		/// </summary>
		/// <param name="viking">The viking, owned by this client</param>
		public static void End(Character viking)
		{
			ZNetView view = ((viking != null) ? viking.m_nview : null);
			if (view == null || !view.IsValid() || !view.IsOwner())
			{
				return;
			}
			ZDO zdo = view.GetZDO();
			if (zdo.GetLong(StartKey) != 0L)
			{
				zdo.Set(StartKey, 0L);
			}
			HandshakePose pose = viking.GetComponent<HandshakePose>();
			if (pose != null)
			{
				pose.StandUp();
			}
		}

		/// <summary>
		/// Checks whether a character holds nothing in a hand - always so for one of the Dvergr, whose weapon is slung on
		/// its back where they shake hands (see DvergrSheathe)
		/// </summary>
		/// <param name="character">The character</param>
		/// <param name="right">True for the right hand</param>
		/// <returns>True when it holds nothing there</returns>
		private static bool HandFree(Character character, bool right)
		{
			Humanoid humanoid = character as Humanoid;
			if (humanoid == null || DvergrSheathe.IsFor(character))
			{
				return(true);
			}
			return((right ? humanoid.m_rightItem : humanoid.m_leftItem) == null);
		}

		/// <summary>
		/// Finds the viking's parts
		/// </summary>
		private void Awake()
		{
			character = GetComponent<Character>();
			nview = GetComponent<ZNetView>();
		}

		/// <summary>
		/// Notes whether this client draws anything, and starts putting the bones back at the end of each frame when it
		/// does
		/// </summary>
		private void Start()
		{
			dedicated = (ZNet.instance != null && ZNet.instance.IsDedicated());
			if (!dedicated)
			{
				StartCoroutine(PutBack());
			}
		}

		/// <summary>
		/// Stands up, on the viking's owner, those who knelt for the handshake it started once it's time, then starts a
		/// handshake in the ZDO that's fresh enough to play, finding the partner and both arms, or notes that the viking's
		/// owner ended the one playing
		/// </summary>
		private void Update()
		{
			if (kneeling.Count > 0 && Time.time >= standAt)
			{
				StandUp();
			}
			if (dedicated || nview == null || !nview.IsValid())
			{
				return;
			}
			ZDO zdo = nview.GetZDO();
			long started = zdo.GetLong(StartKey);
			if (started == seen)
			{
				return;
			}
			seen = started;
			long now = NetTime.Now();
			if (!PoseCurves.StretchFresh(started, now))
			{
				ending = true;
				return;
			}
			Stop();
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(zdo.GetZDOID(PartnerKey)) : null);
			partner = ((found != null) ? found.GetComponent<Character>() : null);
			right = zdo.GetBool(RightKey);
			own = ShakeArm.Find(character, right);
			other = ShakeArm.Find(partner, right);
			if (own == null || other == null)
			{
				Stop();
				return;
			}
			begin = Time.time - (now - started) / (float)NetTime.Ticks(1f);
			ending = false;
			fit = 1f;
			// The animator hasn't played this frame's kneel yet, so the back and head are still as they stood
			ownKneels = Kneels(character, partner);
			otherKneels = Kneels(partner, character);
			if (ownKneels)
			{
				own.NoteStanding(transform);
			}
			if (otherKneels)
			{
				other.NoteStanding(partner.transform);
			}
			if (!playing.Contains(this))
			{
				playing.Add(this);
			}
			// The player whose hand is shaken puts away what they hold, as the viking and the Dvergr do (see
			// VikingCore.UpdateSheath and DvergrSheathe)
			if (partner == Player.m_localPlayer && !partner.InAttack())
			{
				Player.m_localPlayer.HideHandItems();
			}
		}

		/// <summary>
		/// Bends both arms into this frame's share of the handshake, over what the animators and every other pose gave
		/// them, fading it while the two don't stand right for it
		/// </summary>
		private void LateUpdate()
		{
			if (begin < 0f)
			{
				return;
			}
			float time = Time.time - begin;
			// One kneeling is held upright as it stands back up, after the hands have let go
			float lasts = ClaspShape.Duration + ((ownKneels || otherKneels) ? ClaspShape.StandTime : 0f);
			if (time >= lasts || character == null || partner == null || character.IsDead() || partner.IsDead())
			{
				Stop();
				return;
			}
			fit = Mathf.MoveTowards(fit, ((!ending && StandsRight()) ? 1f : 0f), Time.deltaTime / FitTime);
			if (ending && fit <= 0f)
			{
				Stop();
				return;
			}
			PCDvergrLook.PoseNow(character);
			PCDvergrLook.PoseNow(partner);
			float weight = ClaspShape.Weight(time) * fit;
			float upright = ((ownKneels || otherKneels) ? ClaspShape.Upright(time) * fit : 0f);
			if (weight <= 0f && upright <= 0f)
			{
				return;
			}
			own.Save();
			other.Save();
			// The back is straightened before the arms are bent, since it moves the shoulders they reach from
			if (ownKneels)
			{
				own.Straighten(transform, partner.GetEyePoint(), upright);
			}
			if (otherKneels)
			{
				other.Straighten(partner.transform, character.GetEyePoint(), upright);
			}
			LeanDown(weight);
			Bend(time, weight);
		}

		/// <summary>
		/// Leans the taller of the two toward the shorter from the waist, as far as how much higher its shoulder is calls
		/// for (see ClaspShape.Lean), so its hand comes down to where the shorter one can reach without lifting its arm
		/// past its head - unless it kneels, which brings it down instead
		/// </summary>
		/// <param name="weight">How far into the lean, from 0 to 1</param>
		private void LeanDown(float weight)
		{
			float higher = own.Upper.position.y - other.Upper.position.y;
			Vector3 toward = partner.transform.position - transform.position;
			if (higher >= 0f && !ownKneels)
			{
				own.Lean(ClaspShape.Lean(higher) * weight, toward);
			}
			else if (higher < 0f && !otherKneels)
			{
				other.Lean(ClaspShape.Lean(-higher) * weight, -toward);
			}
		}

		/// <summary>
		/// Checks whether the two stand right for the handshake - near each other, each turned toward the other, neither
		/// swimming, attacking or staggering, and neither sitting or lying down
		/// </summary>
		/// <returns>True when they do</returns>
		private bool StandsRight()
		{
			Vector3 between = partner.transform.position - transform.position;
			between.y = 0f;
			if (between.magnitude > MaxApart * transform.lossyScale.y)
			{
				return(false);
			}
			if (Busy(character) || Busy(partner))
			{
				return(false);
			}
			return(Facing(transform, between) && Facing(partner.transform, -between));
		}

		/// <summary>
		/// Checks whether a character can't hold out its hand - swimming, attacking, staggering, sitting or lying down
		/// </summary>
		/// <param name="who">The character</param>
		/// <returns>True when it can't</returns>
		private static bool Busy(Character who)
		{
			if (who.IsSwimming() || who.InAttack() || who.IsStaggering() || who.IsAttached() || DvergrSitPose.Sitting(who))
			{
				return(true);
			}
			Player player = who as Player;
			if (player != null)
			{
				return(player.InBed() || player.InEmote());
			}
			return(VikingCore.IsLivingViking(who) && VikingPoses.SettledDown(who, out bool _));
		}

		/// <summary>
		/// Checks whether a character is turned toward a way, within FaceAngle of it
		/// </summary>
		/// <param name="who">The character</param>
		/// <param name="toward">The way, along the ground</param>
		/// <returns>True when it is</returns>
		private static bool Facing(Transform who, Vector3 toward)
		{
			Vector3 forward = who.forward;
			forward.y = 0f;
			if (forward.sqrMagnitude < 1e-6f || toward.sqrMagnitude < 1e-6f)
			{
				return(true);
			}
			return(Vector3.Angle(forward, toward) <= FaceAngle);
		}

		/// <summary>
		/// Bends both arms toward the clasp (see ClaspShape.Solve) - each forearm to its own side of the line between the
		/// elbows, so they lie side by side, each palm facing the other's forearm, and both lifted together as the hands
		/// shake
		/// </summary>
		/// <param name="time">Seconds into the handshake</param>
		/// <param name="weight">How far to bend the arms, from 0 to 1</param>
		private void Bend(float time, float weight)
		{
			float size = transform.lossyScale.y;
			ClaspShape.Solve(own.Upper.position, other.Upper.position, own.UpperLength, other.UpperLength, own.ForeLength, other.ForeLength, Grip * size, out Vector3 elbowA, out Vector3 elbowB, out Vector3 wristA, out Vector3 wristB);
			Vector3 line = elbowB - elbowA;
			line.y = 0f;
			Vector3 side = transform.right * (right ? 1f : -1f);
			Vector3 outward = Vector3.Cross(Vector3.up, line);
			if (outward.sqrMagnitude < 1e-8f)
			{
				outward = side;
			}
			else if (Vector3.Dot(outward, side) < 0f)
			{
				outward = -outward;
			}
			outward.Normalize();
			Vector3 lift = Vector3.up * (ClaspShape.Pump(time) * PumpHeight * size);
			Vector3 ownShift = outward * (Spacing * size) + lift;
			Vector3 otherShift = -outward * (Spacing * size) + lift;
			own.Reach(elbowA + ownShift, wristA + ownShift, -outward, weight);
			other.Reach(elbowB + otherShift, wristB + otherShift, outward, weight);
		}

		/// <summary>
		/// Lets go of the handshake playing, its bones put back at the end of the frame they were last bent in
		/// </summary>
		private void Stop()
		{
			begin = -1f;
			partner = null;
			playing.Remove(this);
		}

		/// <summary>
		/// Ends the kneel of each of the two who knelt for the handshake the viking's owner started (see Kneels) - the
		/// game's kneel holds until it's ended
		/// </summary>
		private void StandUp()
		{
			foreach (Character knelt in kneeling)
			{
				if (knelt != null)
				{
					VikingPoses.EndEmote(knelt, VikingPoses.KneelEmote);
				}
			}
			kneeling.Clear();
		}

		/// <summary>
		/// Puts back each bone the handshake turned at the end of every frame, once it's been drawn
		/// </summary>
		/// <returns>The coroutine</returns>
		private IEnumerator PutBack()
		{
			WaitForEndOfFrame wait = new WaitForEndOfFrame();
			while (true)
			{
				yield return wait;
				PutBonesBack();
			}
		}

		/// <summary>
		/// Puts back the bones of both arms turned this frame, when they were
		/// </summary>
		private void PutBonesBack()
		{
			if (own != null)
			{
				own.PutBack();
			}
			if (other != null)
			{
				other.PutBack();
			}
		}

		/// <summary>
		/// Puts the bones back as the viking goes
		/// </summary>
		private void OnDestroy()
		{
			playing.Remove(this);
			PutBonesBack();
		}
	}
}
