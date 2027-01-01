using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Repairing a damaged piece of the village (see RepairJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near a viking's eye a piece has to be for it to repair the piece from where its walk there was held up,
		/// through whatever is in the way, in meters - as near as a player's aim has to hit a piece to repair it
		/// (see HammerReach)
		/// </summary>
		private const float RepairThroughReach = HammerReach;

		/// <summary>
		/// Repairing a damaged piece of the village - walking to it and swinging at it, which takes no wood, or swinging
		/// from where it's held up on the way when the piece is within RepairThroughReach of its eye
		/// </summary>
		private class RepairJob : Job
		{
			private readonly WearNTear piece;
			private readonly ZDOID pieceId;
			private readonly bool pointedOut;
			private HammerWork work;

			/// <summary>
			/// The part of the piece it works on, where it walks to reach it, and whether they've been picked
			/// </summary>
			private Vector3 aim;
			private Vector3 stand;
			private bool hasAim;

			/// <summary>
			/// Whether the spot it walks to was found on the navmesh, rather than being the ground under the aim
			/// </summary>
			private bool standOnMesh;

			/// <summary>
			/// Whether the spot it walks to lies in a pen from every side of the piece, so it goes into the pen to repair
			/// it (see PickHammerAim and GoesIntoPens)
			/// </summary>
			public bool InPen { get; private set; }

			/// <summary>
			/// When it next looks for an enemy near the piece (see DropsWorkAt)
			/// </summary>
			private float nextEnemyCheck;

			/// <summary>
			/// Whether the job has checked the piece's health as the game shows it against its ZDO's (see NoteStaleHealth)
			/// </summary>
			private bool healthChecked;

			/// <summary>
			/// The pieces already written to the log as reading full to the game while their ZDO holds less (see
			/// NoteStaleHealth), so each is written once
			/// </summary>
			private static readonly HashSet<WearNTear> staleNoted = new HashSet<WearNTear>();

			/// <summary>
			/// Makes the job, with the piece already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="target">The piece</param>
			/// <param name="id">Its ZDO</param>
			/// <param name="byPlayer">True when a player pointed it out, so it goes there without waiting for a bridge</param>
			public RepairJob(VillageLife owner, WearNTear target, ZDOID id, bool byPlayer = false) : base(owner)
			{
				piece = target;
				pieceId = id;
				pointedOut = byPlayer;
				work = new HammerWork(owner, RepairSwings);
			}

			/// <summary>
			/// Walks to the piece, swings at it once it reaches it (see HammerWork) and repairs it
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's repaired, or gone, or it can't get there, or it leaves it for an enemy near it (see
			/// DropsWorkAt) or until there's a bridge to it (see WaitsForBridge)</returns>
			public override bool Tick(float dt)
			{
				if (piece == null || !VillageRecords.BelowFull(piece))
				{
					return(true);
				}
				if (!healthChecked)
				{
					healthChecked = true;
					NoteStaleHealth();
				}
				if (life.DropsWorkAt(piece.transform.position, ref nextEnemyCheck))
				{
					life.ai.StopMoving();
					return(true);
				}
				// It can keep moving without ever getting within reach, which never counts as stuck, so it gives up once it
				// stops getting any nearer
				if (work.OutOfTime && !RepairFromHere("time ran out"))
				{
					life.LogHammerGiveUp("Repair", piece, false, hasAim, aim, stand, standOnMesh);
					life.ai.StopMoving();
					life.AvoidHammerWork(piece.m_nview, false);
					return(true);
				}
				// A long piece like a fence is worked on from wherever along it is nearest where the viking started, picked
				// once so the way there doesn't change as it walks - a point up on a roof would have its way to the door
				// flip between inside and out - and walked to on the ground under it, from outside a pen whose wall it is
				if (!hasAim)
				{
					InPen = life.PickHammerAim(piece, out aim, out stand, out standOnMesh, out bool overWater);
					hasAim = true;
					work.WalksUnseen = overWater;
					if (!pointedOut && life.WaitsForBridge(stand, Utils.GetPrefabName(piece.gameObject)) && !RepairFromHere("way there waits for a bridge"))
					{
						life.ai.StopMoving();
						life.Avoid(life.hammerAvoided, piece.m_nview, RepairAvoidTime, BridgeNotCounted);
						return(true);
					}
					if (life.HasToSwim(stand) && life.PassesOverForSwim(piece.m_nview, stand) && !RepairFromHere("swim there was too far"))
					{
						life.ai.StopMoving();
						life.Avoid(life.hammerAvoided, piece.m_nview, RepairAvoidTime, SwimNotCounted);
						return(true);
					}
				}
				if (!work.Tick(dt, aim, stand, piece.gameObject))
				{
					bool seenAhead = work.SeenAhead;
					string heldUp = "walk got stuck";
					if (seenAhead)
					{
						heldUp = "spot had something between it and the piece, seen before it set out";
					}
					else if (work.MissedReach)
					{
						heldUp = "walk ended with something between it and the piece";
					}
					else if (life.HammerWalkKeptInside(true))
					{
						heldUp = "walk was kept inside where its profession keeps it";
					}
					if (life.moveFailed && !work.Started && RepairFromHere(heldUp))
					{
						life.moveFailed = false;
						return(false);
					}
					if (life.moveFailed)
					{
						// It can't get to this piece, so it leaves it alone for a while rather than trying it again
						life.LogHammerGiveUp("Repair", piece, true, hasAim, aim, stand, standOnMesh, work.MissedReach, seenAhead);
						life.AvoidHammerWork(piece.m_nview, true);
						return(true);
					}
					return(false);
				}
				if (piece.Repair())
				{
					VillageSignals.SendEffect(VillageSignals.RepairEffect, pieceId);
					TestLog.Count("Work done", "pieces repaired");
					life.NoteWorkDone(EmoteSpeech.RepairWork);
				}
				return(true);
			}

			/// <summary>
			/// Writes to the log, in test or debug mode, once for each piece, a piece to repair that the game shows as at
			/// full health (WearNTear.GetHealthPercentage) while its ZDO holds less - with whether this copy of the piece
			/// is the one the game finds for its ZDO, which alone hears its health change, who owns the ZDO and how long
			/// ago the piece loaded - counting each by whether it's the game's copy
			/// </summary>
			private void NoteStaleHealth()
			{
				if (!(TestLog.On || Player.m_debugMode) || piece.GetHealthPercentage() < 1f || !staleNoted.Add(piece))
				{
					return;
				}
				staleNoted.RemoveWhere((WearNTear noted) => noted == null);
				ZDO zdo = piece.m_nview.GetZDO();
				ZNetView found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(zdo) : null);
				string copy = "this copy of it the one the game finds for its ZDO";
				if (found == null)
				{
					copy = "no copy of it found by the game for its ZDO";
				}
				else if (found != piece.m_nview)
				{
					copy = "the game finding another copy of it for its ZDO, at " + Coords.Of(found.transform.position, "F1");
				}
				TestLog.Count("Pieces to repair the game shows at full health", ((found == piece.m_nview) ? "the game's copy" : "another copy"));
				string owner = (!zdo.HasOwner() ? "no one" : (piece.m_nview.IsOwner() ? "this client" : "another client"));
				Plugin.Log.LogInfo("Repair: " + TestLog.Name(life.humanoid, "F1") + " takes up the " + Utils.GetPrefabName(piece.gameObject) + " at " + Coords.Of(piece.transform.position, "F1") + ", which the game shows at " + (piece.GetHealthPercentage() * 100f).ToString("F0") + "% health while its ZDO holds " + zdo.GetFloat(ZDOVars.s_health, piece.m_health).ToString("F1") + " of " + piece.m_health.ToString("F1") + " - " + copy + ", the ZDO owned by " + owner + ", the piece loaded " + (Time.time - piece.m_createTime).ToString("F0") + "s ago");
			}

			/// <summary>
			/// Has the viking work on the piece from where it stands, when its walk there is held up or ends with something
			/// between it and the piece, or its spot has something in between before it sets out, within RepairThroughReach
			/// of it - aiming at the point of the piece nearest its eye, through whatever is in the way (see SwingFromHere),
			/// and counting it for the test log when that's short of the spot it walked to. Swimming, where it may not swing a tool (see WaterTools), it can't
			/// </summary>
			/// <param name="why">Why its walk was held up, for the log</param>
			/// <returns>True when the piece is near enough</returns>
			private bool RepairFromHere(string why)
			{
				if (!WaterTools.MayUseGear(life.humanoid))
				{
					return(false);
				}
				Vector3 eye = life.humanoid.GetEyePoint();
				Vector3 point = NearestPointThrough(piece, eye, out float distance);
				if (distance > RepairThroughReach)
				{
					return(false);
				}
				Vector3 here = life.transform.position;
				if (Utils.DistanceXZ(stand, here) > ArriveReach)
				{
					TestLog.Count("Work done", "pieces repaired from where the walk was held up, " + why);
					if (TestLog.On || Player.m_debugMode)
					{
						Plugin.Log.LogInfo("Repair: " + TestLog.Name(life.humanoid, "F1") + " repairs " + Utils.GetPrefabName(piece.gameObject) + " at " + Coords.Of(piece.transform.position, "F1") + " from where it stands as its " + why + ", " + distance.ToString("F1") + "m from its eye, rather than " + Utils.DistanceXZ(stand, here).ToString("F1") + "m on at " + Coords.Of(stand, "F1"));
					}
				}
				life.ai.StopMoving();
				aim = point;
				stand = here;
				hasAim = true;
				work.SwingFromHere();
				return(true);
			}

			/// <summary>
			/// Describes the job for the debug hover text and the log
			/// </summary>
			/// <returns>Its name and the piece, like "Repair stone_wall_4x2 at (...)"</returns>
			public override string Describe()
			{
				return((piece != null) ? "Repair " + Utils.GetPrefabName(piece.gameObject) + " at " + Coords.Of(piece.transform.position, "F1") : "Repair");
			}

			/// <summary>
			/// Lets go of the piece
			/// </summary>
			public override void End()
			{
				Release(pieceId);
			}
		}
	}
}
