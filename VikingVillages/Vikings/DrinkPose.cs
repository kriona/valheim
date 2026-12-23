using System;
using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A seated viking's sip from a tankard on an item stand within reach (see TankardStands), bent onto the bones - the
	/// right hand reaches for it, leaning in when it's far, takes it, brings it to the mouth and tips it as the head
	/// tips back, then sets it back down. Nothing really moves: as the hand takes it, the stand's tankard is hidden on
	/// this client and a copy shows in the hand, and they swap back as it's set down. Its owner writes when it started
	/// and where the stand is to the viking's ZDO (see VikingPoses.Drink), and every client that sees it plays it from
	/// how far into it it is, so the tankard leaves the stand at the same time on each
	/// </summary>
	internal class DrinkPose
	{
		/// <summary>
		/// How long a sip lasts, and when in it the hand has the tankard, has it at the mouth, starts lowering it and has
		/// set it back down, in seconds
		/// </summary>
		public const float Duration = 4.5f;
		internal const float ReachEnd = 0.8f;
		internal const float LiftEnd = 1.6f;
		internal const float SipEnd = 3f;
		internal const float LowerEnd = 3.8f;

		/// <summary>
		/// Seconds the tankard takes to tip up to drink from once it's at the mouth, and back down before it's lowered
		/// </summary>
		internal const float TiltIn = 0.4f;
		internal const float TiltOut = 0.4f;

		/// <summary>
		/// Seconds the arm takes to drop back when a sip is cut short
		/// </summary>
		private const float CancelTime = 0.3f;

		/// <summary>
		/// Degrees the tankard tips toward the face and the head tips back as the viking drinks
		/// </summary>
		private const float SipTilt = 50f;
		private const float HeadTip = 12f;

		/// <summary>
		/// How the body leans in to reach a tankard - not at all for one within LeanFrom meters across, and LeanPerMeter
		/// degrees for each meter farther, up to LeanMax
		/// </summary>
		private const float LeanFrom = 0.45f;
		private const float LeanPerMeter = 22f;
		private const float LeanMax = 18f;

		/// <summary>
		/// Where the mouth is from the head bone, in meters forward and up along the viking's axes, as the yawn has it
		/// (see YawnPose)
		/// </summary>
		private const float MouthForward = 0.12f;
		private const float MouthUp = 0.05f;

		/// <summary>
		/// How far toward the viking's right the handle turns as the hand takes the tankard from its stand, for each meter
		/// toward the viking
		/// </summary>
		private const float StandHandleRight = 0.5f;

		/// <summary>
		/// The right hand, which holds the tankard, since the game's tankards are made to be held in it
		/// </summary>
		private const int Hand = 1;

		/// <summary>
		/// The sip start this client has seen, in ZNet time ticks, when it started on this client, by the game's time,
		/// or a negative number once it's over or cut short, how far into it it got, and how much of it is shown, from 1
		/// while it plays down to 0 as it fades
		/// </summary>
		private long seen;
		private float start = -1f;
		private float time;
		private float fade;

		/// <summary>
		/// The stand drunk from, where it is, the stand's tankard while this client hides it, the copy in the hand, and
		/// which way the copy's top points in its own space - read from the stand's tankard, which stands upright
		/// </summary>
		private ItemStand stand;
		private Vector3 spot;
		private GameObject hidden;
		private GameObject mug;
		private Vector3 mugUp = Vector3.up;

		/// <summary>
		/// The tankard's shape in its own space (see Measure) - the middle of its body, the middle of its rim, how wide
		/// its body is from the middle, and which way its handle sticks out
		/// </summary>
		private Vector3 mugCenter;
		private Vector3 mugTop;
		private float mugRadius;
		private Vector3 mugHandle = Vector3.right;

		/// <summary>
		/// Whether a sip is playing - not counting one fading away after it was cut short
		/// </summary>
		public bool Playing => start >= 0f;

		/// <summary>
		/// Checks whether a sip started at a moment is still going on, so another isn't started over it and no other
		/// viking drinks from its tankard
		/// </summary>
		/// <param name="started">When it started, in ZNet time ticks, or 0 for none</param>
		/// <param name="now">The time, in ZNet time ticks</param>
		/// <returns>True when it is</returns>
		internal static bool Going(long started, long now)
		{
			return(started != 0L && now - started < NetTime.Ticks(Duration));
		}

		/// <summary>
		/// Works out where a sip is at a moment in it
		/// </summary>
		/// <param name="time">Seconds since it started</param>
		/// <param name="arm">Set to how much of the arm's reach is shown, from 0 to 1</param>
		/// <param name="toMouth">Set to how far from the stand to the mouth the hand is, from 0 to 1</param>
		/// <param name="sip">Set to how far the tankard and head are tipped, from 0 to 1</param>
		/// <param name="holding">Set to whether the hand holds the tankard</param>
		internal static void Phase(float time, out float arm, out float toMouth, out float sip, out bool holding)
		{
			arm = ((time <= 0f || time >= Duration) ? 0f : YawnPose.Ease(time, 0f, ReachEnd, LowerEnd, Duration));
			if (time < ReachEnd || time >= LowerEnd)
			{
				toMouth = 0f;
			}
			else if (time < LiftEnd)
			{
				toMouth = Mathf.SmoothStep(0f, 1f, (time - ReachEnd) / (LiftEnd - ReachEnd));
			}
			else if (time < SipEnd)
			{
				toMouth = 1f;
			}
			else
			{
				toMouth = Mathf.SmoothStep(0f, 1f, (LowerEnd - time) / (LowerEnd - SipEnd));
			}
			sip = ((time <= LiftEnd || time >= SipEnd) ? 0f : YawnPose.Ease(time, LiftEnd, LiftEnd + TiltIn, SipEnd - TiltOut, SipEnd));
			holding = (time >= ReachEnd && time < LowerEnd);
		}

		/// <summary>
		/// Works out how far the body leans in to reach a tankard
		/// </summary>
		/// <param name="across">How far the stand is from the viking, level, in meters at its own size</param>
		/// <returns>Degrees</returns>
		internal static float LeanFor(float across)
		{
			return(Mathf.Clamp((across - LeanFrom) * LeanPerMeter, 0f, LeanMax));
		}

		/// <summary>
		/// Notices a new sip in the ZDO and starts it from how far into it it is when this client has the stand loaded
		/// with its tankard showing - or puts the tankard back when the sip in the ZDO is ended
		/// </summary>
		/// <param name="started">When the sip in the ZDO started, in ZNet time ticks, or 0 for none</param>
		/// <param name="at">Where its stand is</param>
		/// <param name="humanoid">The viking</param>
		public void Notice(long started, Vector3 at, Humanoid humanoid)
		{
			if (started == seen)
			{
				return;
			}
			seen = started;
			Release();
			start = -1f;
			if (started == 0L)
			{
				return;
			}
			float into = Mathf.Max(0f, (float)(NetTime.Now() - started) / TimeSpan.TicksPerSecond);
			if (into >= LowerEnd)
			{
				return;
			}
			ItemStand found = TankardStands.At(at);
			if (!TankardStands.ShowsTankard(found) || !MakeMug(humanoid, found))
			{
				return;
			}
			stand = found;
			spot = at;
			start = Time.time - into;
			time = into;
			fade = 1f;
		}

		/// <summary>
		/// Makes the copy of the stand's tankard in the viking's right hand, hidden until the hand takes it, the way the
		/// game shows an item held (see VisEquipment.AttachItem)
		/// </summary>
		/// <param name="humanoid">The viking</param>
		/// <param name="from">The stand</param>
		/// <returns>True when it's made</returns>
		private bool MakeMug(Humanoid humanoid, ItemStand from)
		{
			Transform joint = ((humanoid.m_visEquipment != null) ? humanoid.m_visEquipment.m_rightHand : null);
			GameObject prefab = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(from.m_visualHash) : null);
			GameObject attach = ((prefab != null) ? ItemStand.GetAttachPrefab(prefab) : null);
			if (joint == null || attach == null)
			{
				return(false);
			}
			mug = UnityEngine.Object.Instantiate(attach, joint);
			VisEquipment.CleanupInstance(mug);
			mug.transform.localPosition = Vector3.zero;
			mug.transform.localRotation = Quaternion.identity;
			Transform offset = prefab.transform.Find("equipoffset");
			if (offset != null)
			{
				mug.transform.localPosition += offset.position;
				mug.transform.localRotation *= offset.rotation;
			}
			mug.SetActive(false);
			mugUp = Quaternion.Inverse(from.m_visualItem.transform.rotation) * Vector3.up;
			List<Vector3> corners = new List<Vector3>();
			foreach (MeshFilter filter in mug.GetComponentsInChildren<MeshFilter>(true))
			{
				if (filter.sharedMesh == null)
				{
					continue;
				}
				Bounds bounds = filter.sharedMesh.bounds;
				for (int i = 0; i < 8; i++)
				{
					Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3(((i & 1) == 0) ? -1f : 1f, ((i & 2) == 0) ? -1f : 1f, ((i & 4) == 0) ? -1f : 1f));
					corners.Add(mug.transform.InverseTransformPoint(filter.transform.TransformPoint(corner)));
				}
			}
			Measure(corners, mugUp, mug.transform.InverseTransformPoint(joint.position), out mugCenter, out mugTop, out mugRadius, out mugHandle);
			return(true);
		}

		/// <summary>
		/// Works out a tankard's shape from the corners of its meshes - its handle sticking out toward where the hand
		/// holds it, and its body the rest, as wide across as it is from side to side
		/// </summary>
		/// <param name="corners">The corners of its meshes' bounds, in its own space</param>
		/// <param name="up">Which way its top points, in its own space</param>
		/// <param name="held">Where the hand holding it is, in its own space</param>
		/// <param name="center">Set to the middle of its body</param>
		/// <param name="top">Set to the middle of its rim</param>
		/// <param name="radius">Set to how far its body reaches out from the middle</param>
		/// <param name="handle">Set to which way its handle sticks out from the body, across its up</param>
		internal static void Measure(IList<Vector3> corners, Vector3 up, Vector3 held, out Vector3 center, out Vector3 top, out float radius, out Vector3 handle)
		{
			up = up.normalized;
			if (corners.Count == 0)
			{
				center = Vector3.zero;
				top = up * 0.1f;
				radius = 0.05f;
				handle = Across(held, up, Vector3.right);
				return;
			}
			Vector3 min = corners[0];
			Vector3 max = corners[0];
			foreach (Vector3 corner in corners)
			{
				min = Vector3.Min(min, corner);
				max = Vector3.Max(max, corner);
			}
			handle = Across(held - (min + max) * 0.5f, up, Vector3.right);
			Vector3 side = Vector3.Cross(up, handle);
			float farMost = float.MaxValue;
			float sideMin = float.MaxValue;
			float sideMax = float.MinValue;
			float low = float.MaxValue;
			float high = float.MinValue;
			foreach (Vector3 corner in corners)
			{
				farMost = Mathf.Min(farMost, Vector3.Dot(corner, handle));
				sideMin = Mathf.Min(sideMin, Vector3.Dot(corner, side));
				sideMax = Mathf.Max(sideMax, Vector3.Dot(corner, side));
				low = Mathf.Min(low, Vector3.Dot(corner, up));
				high = Mathf.Max(high, Vector3.Dot(corner, up));
			}
			radius = (sideMax - sideMin) * 0.5f;
			Vector3 axis = handle * (farMost + radius) + side * ((sideMin + sideMax) * 0.5f);
			center = axis + up * ((low + high) * 0.5f);
			top = axis + up * high;
		}

		/// <summary>
		/// Gets the part of a direction that runs across another, as a unit direction
		/// </summary>
		/// <param name="direction">The direction</param>
		/// <param name="normal">The direction to take out of it, a unit direction</param>
		/// <param name="fallback">What to start from instead when the direction runs along the normal</param>
		/// <returns>The direction across the normal</returns>
		internal static Vector3 Across(Vector3 direction, Vector3 normal, Vector3 fallback)
		{
			Vector3 flat = direction - normal * Vector3.Dot(direction, normal);
			if (flat.sqrMagnitude < 1e-8f)
			{
				flat = fallback - normal * Vector3.Dot(fallback, normal);
			}
			if (flat.sqrMagnitude < 1e-8f)
			{
				flat = Vector3.Cross(normal, Vector3.forward);
			}
			if (flat.sqrMagnitude < 1e-8f)
			{
				flat = Vector3.Cross(normal, Vector3.right);
			}
			return(flat.normalized);
		}

		/// <summary>
		/// Moves the sip on to this frame, swapping the tankard between the stand and the hand as it's taken and set
		/// down, and cutting the sip short, with the tankard back on its stand, when it isn't allowed now
		/// </summary>
		/// <param name="allowed">Whether the viking can drink now - seated and doing nothing that moves its arms</param>
		/// <param name="dt">Seconds since the last frame</param>
		/// <returns>True when there's some of a sip to bend onto the bones this frame</returns>
		public bool Advance(bool allowed, float dt)
		{
			if (start >= 0f)
			{
				time = Time.time - start;
				if (time >= Duration)
				{
					start = -1f;
					fade = 0f;
					Release();
				}
				else if (!allowed || stand == null)
				{
					start = -1f;
					Release();
				}
				else
				{
					Phase(time, out _, out _, out _, out bool holding);
					SetHolding(holding);
				}
			}
			else if (fade > 0f)
			{
				fade = Mathf.MoveTowards(fade, 0f, dt / CancelTime);
			}
			return(fade > 0f);
		}

		/// <summary>
		/// Shows the tankard in the hand and hides the stand's, or puts it back on the stand
		/// </summary>
		/// <param name="holding">Whether the hand holds it</param>
		private void SetHolding(bool holding)
		{
			if (mug == null)
			{
				return;
			}
			if (holding && !mug.activeSelf)
			{
				GameObject onStand = stand.m_visualItem;
				if (onStand != null && onStand.activeSelf)
				{
					onStand.SetActive(false);
					hidden = onStand;
				}
				mug.SetActive(true);
			}
			else if (!holding && mug.activeSelf)
			{
				ShowStand();
				mug.SetActive(false);
			}
		}

		/// <summary>
		/// Shows the stand's tankard again when this client hid it
		/// </summary>
		private void ShowStand()
		{
			if (hidden != null)
			{
				hidden.SetActive(true);
			}
			hidden = null;
		}

		/// <summary>
		/// Puts the tankard back on its stand and removes the copy in the hand - call it when the viking goes away too
		/// </summary>
		public void Release()
		{
			ShowStand();
			if (mug != null)
			{
				UnityEngine.Object.Destroy(mug);
			}
			mug = null;
			stand = null;
		}

		/// <summary>
		/// Bends this frame's share of the sip onto the bones - the lean in, the head tipping back, and the arm carrying
		/// the tankard from where it stood on its stand, its handle turned toward the viking, to its rim at the mouth,
		/// its handle out to the right, tipped back toward the face for the sip. The wrist and hand are worked back from
		/// where the tankard goes, so it's the tankard that finds the mouth
		/// </summary>
		/// <param name="bones">The viking's bones, saved for this frame</param>
		public void Bend(PoseBones bones)
		{
			Phase(time, out float arm, out float toMouth, out float sip, out _);
			arm *= fade;
			sip *= fade;
			if (arm <= 0f)
			{
				return;
			}
			Transform root = bones.Root;
			Vector3 up = root.up;
			Vector3 right = bones.Right;
			Vector3 forward = bones.Forward;
			float scale = root.lossyScale.y;
			Vector3 cup =((stand != null && stand.m_visualItem != null) ? stand.m_visualItem.transform.position : spot);
			Vector3 level = cup - root.position;
			level -= up * Vector3.Dot(level, up);
			float across = level.magnitude / scale;
			bones.ArchBack(-LeanFor(across) * arm * (1f - toMouth));
			float tip = HeadTip * sip;
			bones.TurnHead(-tip, 0f, 0f);
			Vector3 back = ((across > 1e-3f) ? -level.normalized : -forward);
			Transform hand = bones.Hands[Hand];
			if (bones.Head == null || hand == null || mug == null)
			{
				return;
			}
			Transform held = mug.transform;
			Quaternion inHand = Quaternion.Inverse(hand.rotation) * held.rotation;
			Vector3 fromHand = Quaternion.Inverse(hand.rotation) * (held.position - hand.position);
			Vector3 size = held.lossyScale;
			Quaternion shape = Quaternion.LookRotation(mugHandle, mugUp);
			// On the stand, the copy stands where the stand's tankard is, turned about its up so the handle faces the hand
			Transform onStand = ((stand != null && stand.m_visualItem != null) ? stand.m_visualItem.transform : null);
			Vector3 standUp = ((onStand != null) ? onStand.rotation * mugUp : up);
			Vector3 standCenter = ((onStand != null) ? onStand.TransformPoint(mugCenter) : spot);
			Vector3 standHandle = Across(back + right * StandHandleRight, standUp, right);
			Quaternion atStand = Quaternion.LookRotation(standHandle, standUp) * Quaternion.Inverse(shape);
			// At the mouth, wherever the face looks, turning about its right axis by a negative angle tips the tankard's top
			// back toward the face, with the near side of its rim at the lips
			Vector3 faceRight = bones.FaceRight;
			Vector3 face = bones.FaceForward;
			Quaternion tipped = Quaternion.AngleAxis(-tip, faceRight);
			Vector3 mouth = bones.Head.position + ((tipped * face) * MouthForward + (tipped * up) * MouthUp) * scale;
			Vector3 sipUp = Quaternion.AngleAxis(-SipTilt * sip, faceRight) * up;
			Quaternion atMouth = Quaternion.LookRotation(Across(faceRight, sipUp, face), sipUp) * Quaternion.Inverse(shape);
			Vector3 towardFace = Across(-face, sipUp, -face);
			Vector3 mouthCenter = mouth - atMouth * Vector3.Scale(size, mugTop - mugCenter) - towardFace * (mugRadius * size.x);
			Quaternion mugTurn = Quaternion.Slerp(atStand, atMouth, toMouth);
			Vector3 mugAt = Vector3.Lerp(standCenter, mouthCenter, toMouth) - mugTurn * Vector3.Scale(size, mugCenter);
			Quaternion handTurn = mugTurn * Quaternion.Inverse(inHand);
			Vector3 wrist = mugAt - handTurn * fromHand;
			Vector3 pole = right * 0.9f - up * 0.5f;
			bones.PlaceWrist(Hand, wrist, pole, arm);
			hand.rotation = Quaternion.Slerp(hand.rotation, handTurn, arm);
		}
	}
}
