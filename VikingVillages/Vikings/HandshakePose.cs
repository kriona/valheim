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
			ZDO zdo = pose.nview.GetZDO();
			zdo.Set(PartnerKey, partner.m_nview.GetZDO().m_uid);
			zdo.Set(RightKey, ClaspShape.PicksRight(rightFree, leftFree, Random.value));
			zdo.Set(StartKey, NetTime.Now());
			return(true);
		}

		/// <summary>
		/// Ends a viking's handshake when it has one, fading it away on every client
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
		/// Starts a handshake in the ZDO that's fresh enough to play, finding the partner and both arms, or notes that the
		/// viking's owner ended the one playing
		/// </summary>
		private void Update()
		{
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
			if (time >= ClaspShape.Duration || character == null || partner == null || character.IsDead() || partner.IsDead())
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
			float weight = ClaspShape.Weight(time) * fit;
			if (weight <= 0f)
			{
				return;
			}
			own.Save();
			other.Save();
			Bend(time, weight);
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
			PutBonesBack();
		}
	}
}
