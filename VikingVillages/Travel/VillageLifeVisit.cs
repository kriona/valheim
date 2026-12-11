using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A stand-in for a viking out trading, shown where it trades (see QuestVisits)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near what it faces a stand-in stands, in meters, the least and most seconds between its lines, how far from
		/// where it walks off to it's there, and how long past its stay one is left before it's taken out, in seconds
		/// </summary>
		private const float VisitStand = 3f;
		private const float VisitTalkLeast = 15f;
		private const float VisitTalkMost = 35f;
		private const float VisitOffReach = 3f;
		private const float VisitLeaveMost = 180f;

		/// <summary>
		/// How far from the nearest player a stand-in walking off has to be before it's taken out, in meters
		/// </summary>
		private const float VisitGone = 40f;

		/// <summary>
		/// The quests whose trader has greeted their stand-ins, so the trader greets them once
		/// </summary>
		private static readonly HashSet<string> visitGreeted = new HashSet<string>();

		/// <summary>
		/// When the stand-in next says something, by Time.time
		/// </summary>
		private float visitTalkAt;

		/// <summary>
		/// Runs a stand-in for a viking out trading on the client that owns it, in place of its AI - walking in to what it
		/// faces where it trades, then standing there facing it until its stay is over, saying what it's there for now and
		/// then, then walking off along the road home, and taking itself out of the world once no player is near, or once
		/// its stay is long over, as when the world was saved with it
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True, so the AI's own update is skipped</returns>
		private bool UpdateVisit(float dt)
		{
			if (!nview.IsOwner() || humanoid.IsDead())
			{
				return(true);
			}
			ZDO zdo = nview.GetZDO();
			long now = NetTime.Now();
			long until = zdo.GetLong(QuestVisits.UntilKey);
			if (now > until + NetTime.Ticks(VisitLeaveMost))
			{
				RemoveVisitor();
				return(true);
			}
			Vector3 face = zdo.GetVec3(QuestVisits.FaceKey, transform.position);
			if (now < until)
			{
				if (!zdo.GetBool(QuestVisits.ThereKey))
				{
					if (Utils.DistanceXZ(face, transform.position) > VisitStand)
					{
						Go(dt, face, VisitStand, false);
						if (!moveFailed)
						{
							return(true);
						}
						moveFailed = false;
					}
					zdo.Set(QuestVisits.ThereKey, true);
					VisitArrived(zdo, face);
				}
				Face(face);
				if (Time.time >= visitTalkAt)
				{
					visitTalkAt = Time.time + Random.Range(VisitTalkLeast, VisitTalkMost);
					QuestKind visitKind = (QuestKind)zdo.GetInt(QuestVisits.KindKey);
					VikingSpeech.Say(humanoid, VisitSpeech.Line(visitKind, Peaceful(), VisitPlaceName(face), ForFinale(visitKind, face)), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				}
				return(true);
			}
			Vector3 off = zdo.GetVec3(QuestVisits.OutKey, transform.position);
			if (Utils.DistanceXZ(off, transform.position) > VisitOffReach)
			{
				Go(dt, off, VisitOffReach, false);
				if (!moveFailed)
				{
					return(true);
				}
				moveFailed = false;
			}
			if (Player.GetClosestPlayer(transform.position, VisitGone) == null)
			{
				RemoveVisitor();
				return(true);
			}
			ai.MoveAwayAndDespawn(dt, false);
			return(true);
		}

		/// <summary>
		/// Has a stand-in that has just got where it trades say what it's there for, and the trader it faces greet the
		/// quest's stand-ins, once a quest
		/// </summary>
		/// <param name="zdo">The stand-in's ZDO</param>
		/// <param name="face">Where it faces</param>
		private void VisitArrived(ZDO zdo, Vector3 face)
		{
			visitTalkAt = Time.time + Random.Range(VisitTalkLeast, VisitTalkMost);
			QuestKind kind = (QuestKind)zdo.GetInt(QuestVisits.KindKey);
			VikingSpeech.Say(humanoid, VisitSpeech.Arrival(kind, VisitPlaceName(face), ForFinale(kind, face)), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			string quest = zdo.GetString(QuestVisits.VisitKey);
			Trader trader = (!ResourceBook.TradesAtVillage(kind) ? QuestVisits.NearestTrader(face) : null);
			if (trader != null && trader.m_randomGreets != null && trader.m_randomGreets.Count > 0 && visitGreeted.Add(quest))
			{
				trader.Say(trader.m_randomGreets, "Greet");
			}
		}

		/// <summary>
		/// Checks whether a stand-in is at Haldor's on a city's trip for fireworks, for the thunderstone of its show's
		/// finale - the trader it faces being Haldor, by his prefab
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="face">Where it faces</param>
		/// <returns>True when it is</returns>
		private static bool ForFinale(QuestKind kind, Vector3 face)
		{
			if (kind != QuestKind.BuyFireworks)
			{
				return(false);
			}
			Trader trader = QuestVisits.NearestTrader(face);
			return(trader != null && Utils.GetPrefabName(trader.gameObject) == HaldorPrefab);
		}

		/// <summary>
		/// Haldor's prefab
		/// </summary>
		private const string HaldorPrefab = "Haldor";

		/// <summary>
		/// Gets the name of where a stand-in trades, for what it says - the trader it faces, or the village it trades for
		/// food with
		/// </summary>
		/// <param name="face">Where it faces</param>
		/// <returns>The name, or "" when it isn't known</returns>
		private static string VisitPlaceName(Vector3 face)
		{
			Trader trader = QuestVisits.NearestTrader(face);
			if (trader != null)
			{
				return((Localization.instance != null) ? Localization.instance.Localize(trader.m_name) : trader.m_name);
			}
			Village village = Village.Find(face);
			return((village != null) ? VillageNames.Get(village) : "");
		}

		/// <summary>
		/// Takes a stand-in out of the world, its stay over
		/// </summary>
		private void RemoveVisitor()
		{
			if (nview != null && nview.IsValid() && nview.IsOwner())
			{
				nview.Destroy();
			}
		}
	}
}
