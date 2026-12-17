using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Shows a trading quest's vikings where they trade while a player is there - at the trader's camp they sell to or
	/// buy from, or the village they trade for food with. As their stay there starts, the server has the client in whose
	/// reach it is put up a stand-in for each of them out of sight along their road, from what they were as they left,
	/// who walks in, faces the trader or the village's fire and talks for the stay, then walks off along the road home
	/// and is taken out of the world once no one can see it (see VillageLife.UpdateVisit)
	/// </summary>
	/// <remarks>
	/// The quest itself goes on in the server's queue all the while, its vikings still there as they left, so nothing a
	/// stand-in does changes how it goes - a stand-in can't be hurt (see QuestVisitDamagePatch) and its pack can't be
	/// opened, since what it carries is still out on the quest. One the world was saved with is taken out as soon as it's
	/// loaded again, its stay long over
	/// </remarks>
	internal static class QuestVisits
	{
		/// <summary>
		/// On a stand-in, the quest it's shown for, where it faces while it stays, where it walks off to, until when it
		/// stays, in ZNet time ticks, the quest's kind, and whether it has got there
		/// </summary>
		public static readonly int VisitKey = "kriona.VikingVillages.questVisit".GetStableHashCode();
		public static readonly int FaceKey = "kriona.VikingVillages.questVisitFace".GetStableHashCode();
		public static readonly int OutKey = "kriona.VikingVillages.questVisitOut".GetStableHashCode();
		public static readonly int UntilKey = "kriona.VikingVillages.questVisitUntil".GetStableHashCode();
		public static readonly int KindKey = "kriona.VikingVillages.questVisitKind".GetStableHashCode();
		public static readonly int ThereKey = "kriona.VikingVillages.questVisitThere".GetStableHashCode();

		/// <summary>
		/// The routed RPC the server sends a client to put a quest's stand-ins up, with a package of them
		/// </summary>
		private const string VisitRpc = Plugin.PluginGuid + ".QuestVisit";

		/// <summary>
		/// How often the server looks at the quests staying where they trade, in seconds, how much of a stay has to be
		/// left for its vikings to be shown, how far back along their road they walk in from and out along it they walk off
		/// to, in meters, and how far from the trader they look for one, in meters
		/// </summary>
		private const float LookInterval = 2f;
		private const float StayLeftLeast = 20f;
		private const float WalkReach = 35f;
		private const float TraderReach = 40f;

		/// <summary>
		/// How many spots along their road are tried for a stand-in to walk in from out of every player's sight
		/// </summary>
		private const int HiddenTries = 8;

		/// <summary>
		/// The quests the server has shown, so each stay is shown once
		/// </summary>
		private static readonly HashSet<string> shown = new HashSet<string>();

		/// <summary>
		/// When the server next looks at the quests, by Time.time
		/// </summary>
		private static float nextLook;

		/// <summary>
		/// Registers the RPC with a world's routed RPC
		/// </summary>
		public static void Register()
		{
			shown.Clear();
			ZRoutedRpc.instance.Register<ZPackage>(VisitRpc, OnVisit);
		}

		/// <summary>
		/// Checks whether a viking is a stand-in for one out on a trading quest
		/// </summary>
		/// <param name="viking">Any component on the viking</param>
		/// <returns>True when it is</returns>
		public static bool Is(Component viking)
		{
			ZNetView view = ((viking != null) ? viking.GetComponent<ZNetView>() : null);
			return(view != null && view.IsValid() && Is(view.GetZDO()));
		}

		/// <summary>
		/// Checks whether a viking's ZDO is a stand-in's
		/// </summary>
		/// <param name="zdo">The ZDO, or null</param>
		/// <returns>True when it is</returns>
		public static bool Is(ZDO zdo)
		{
			return(zdo != null && !string.IsNullOrEmpty(zdo.GetString(VisitKey)));
		}

		/// <summary>
		/// Looks at the server's queue for trading quests just starting their stay where they trade with a player near,
		/// every LookInterval seconds, and has that player's client put up their stand-ins - call it from the server's
		/// update of the queue
		/// </summary>
		/// <param name="queue">The groups on the road</param>
		public static void Update(List<TravelEntry> queue)
		{
			if (Time.time < nextLook)
			{
				return;
			}
			nextLook = Time.time + LookInterval;
			long now = NetTime.Now();
			double tick = NetTime.Ticks(1f);
			HashSet<string> queued = new HashSet<string>();
			foreach (TravelEntry entry in queue)
			{
				if (!entry.OnQuest || !ResourceBook.IsTrade((QuestKind)entry.QuestKind) || entry.Journey == null)
				{
					continue;
				}
				queued.Add(entry.QuestId);
				if (shown.Contains(entry.QuestId))
				{
					continue;
				}
				float elapsed = entry.Elapsed(now, tick);
				TravelJourney.Place place = entry.Journey.At(elapsed, entry.From);
				if (place.Stage <= 0 || place.Stage >= entry.Journey.Stages.Count || entry.Journey.Stages[place.Stage].Road != null)
				{
					continue;
				}
				float started = 0f;
				for (int i = 0; i < place.Stage; i++)
				{
					started += entry.Journey.StageSeconds(i);
				}
				float left = started + entry.Journey.StageSeconds(place.Stage) - elapsed;
				if (left < StayLeftLeast)
				{
					continue;
				}
				long peer = VillageTravel.PeerNear(place.Position);
				if (peer == 0L)
				{
					continue;
				}
				TravelRoad there = entry.Journey.Stages[place.Stage - 1].Road;
				TravelRoad back = ((place.Stage + 1 < entry.Journey.Stages.Count) ? entry.Journey.Stages[place.Stage + 1].Road : null);
				ZPackage pkg = new ZPackage();
				pkg.Write(entry.QuestId);
				pkg.Write(entry.QuestKind);
				pkg.Write(place.Position);
				pkg.Write(Back(there, place.Position));
				pkg.Write(Along(back, place.Position));
				pkg.Write(now + NetTime.Ticks(left));
				pkg.Write(entry.Vikings.Count);
				foreach (byte[] snapshot in entry.Vikings)
				{
					pkg.Write(snapshot);
				}
				ZRoutedRpc.instance.InvokeRoutedRPC(peer, VisitRpc, pkg);
				shown.Add(entry.QuestId);
				Plugin.Log.LogInfo("Quest: showing the " + (QuestKind)entry.QuestKind + " quest " + entry.QuestId + " where it trades, at " + Coords.Of(place.Position));
			}
			shown.IntersectWith(queued);
		}

		/// <summary>
		/// Finds where vikings walk in from along the road they came by - WalkReach back from its end
		/// </summary>
		/// <param name="road">The road, or null</param>
		/// <param name="end">Where it ends</param>
		/// <returns>The spot</returns>
		private static Vector3 Back(TravelRoad road, Vector3 end)
		{
			List<Vector3> points = ((road != null) ? new List<Vector3>(road.Points) : new List<Vector3>());
			points.Reverse();
			return(Walk(points, end));
		}

		/// <summary>
		/// Finds where vikings walk off to along the road home - WalkReach along it from where they stay
		/// </summary>
		/// <param name="road">The road home, or null</param>
		/// <param name="start">Where it starts</param>
		/// <returns>The spot</returns>
		private static Vector3 Along(TravelRoad road, Vector3 start)
		{
			return(Walk((road != null) ? road.Points : new List<Vector3>(), start));
		}

		/// <summary>
		/// Walks WalkReach along a line of points from where they start, or the length of them when they're shorter -
		/// due north of the start for no points at all
		/// </summary>
		/// <param name="points">The points, the first where it starts</param>
		/// <param name="start">Where it starts when there are none</param>
		/// <returns>The spot reached</returns>
		internal static Vector3 Walk(List<Vector3> points, Vector3 start)
		{
			if (points.Count < 2)
			{
				return(start + Vector3.forward * WalkReach);
			}
			float left = WalkReach;
			for (int i = 1; i < points.Count; i++)
			{
				float leg = Vector3.Distance(points[i - 1], points[i]);
				if (leg >= left)
				{
					return(Vector3.Lerp(points[i - 1], points[i], left / Mathf.Max(0.01f, leg)));
				}
				left -= leg;
			}
			return(points[points.Count - 1]);
		}

		/// <summary>
		/// Puts up a quest's stand-ins on this client - each from what it was as it left, out of every player's sight
		/// near where they walk in from, set to walk in to the trader they trade with, or the fire of the village, and stay
		/// until their stay is over
		/// </summary>
		/// <param name="sender">The server</param>
		/// <param name="pkg">The quest, where they stay, walk in from and off to, until when, and each viking</param>
		private static void OnVisit(long sender, ZPackage pkg)
		{
			if (ZNetScene.instance == null)
			{
				return;
			}
			string quest = pkg.ReadString();
			QuestKind kind = (QuestKind)pkg.ReadInt();
			Vector3 stay = pkg.ReadVector3();
			Vector3 from = pkg.ReadVector3();
			Vector3 off = pkg.ReadVector3();
			long until = pkg.ReadLong();
			int count = pkg.ReadInt();
			Vector3 face = FaceFor(kind, stay);
			Vector3 start = HiddenSpot(from);
			for (int i = 0; i < count; i++)
			{
				byte[] snapshot = pkg.ReadByteArray();
				GameObject prefab = ZNetScene.instance.GetPrefab(VillageDeparted.PrefabOf(snapshot));
				if (prefab == null)
				{
					continue;
				}
				Vector3 spot = start + new Vector3(i * 1.5f, 0f, 0f);
				spot.y = ZoneSystem.instance.GetGroundHeight(spot);
				GameObject made = Object.Instantiate(prefab, spot, Quaternion.LookRotation(Flat(face - spot)));
				ZNetView view = made.GetComponent<ZNetView>();
				if (view == null || view.GetZDO() == null)
				{
					continue;
				}
				ZDO zdo = view.GetZDO();
				VillageDeparted.ApplySnapshot(snapshot, zdo);
				zdo.Set(VisitKey, quest);
				zdo.Set(KindKey, (int)kind);
				zdo.Set(FaceKey, face);
				zdo.Set(OutKey, off);
				zdo.Set(UntilKey, until);
			}
			Plugin.Log.LogInfo("Quest: put up " + count + " stand-ins for the quest " + quest + " at " + Coords.Of(start) + ", walking in to " + Coords.Of(face));
		}

		/// <summary>
		/// Finds what a quest's vikings face where they trade - the trader nearest where they stay, for selling or buying,
		/// or the fire of the village they trade food or a city's excess with - or where they stay, with neither found
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="stay">Where they stay</param>
		/// <returns>The spot they face</returns>
		private static Vector3 FaceFor(QuestKind kind, Vector3 stay)
		{
			if (ResourceBook.TradesAtVillage(kind))
			{
				Village village = Village.Find(stay);
				Fireplace fire = ((village != null) ? village.Fire() : null);
				return((fire != null) ? fire.transform.position : stay);
			}
			Trader trader = NearestTrader(stay);
			return((trader != null) ? trader.transform.position : stay);
		}

		/// <summary>
		/// Finds the trader nearest a spot, within TraderReach of it
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>The trader, or null when there's none loaded that near</returns>
		public static Trader NearestTrader(Vector3 spot)
		{
			Trader nearest = null;
			float nearestDistance = TraderReach;
			foreach (Trader trader in Object.FindObjectsByType<Trader>(FindObjectsSortMode.None))
			{
				float distance = Utils.DistanceXZ(trader.transform.position, spot);
				if (distance < nearestDistance)
				{
					nearest = trader;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Finds a spot near where a quest's vikings walk in from that no player can see, trying HiddenTries spots around
		/// it, or the spot itself when none is hidden
		/// </summary>
		/// <param name="from">Where they walk in from</param>
		/// <returns>The spot, on the ground</returns>
		private static Vector3 HiddenSpot(Vector3 from)
		{
			for (int i = 0; i < HiddenTries; i++)
			{
				Vector3 spot = from + Quaternion.Euler(0f, i * 360f / HiddenTries, 0f) * Vector3.forward * (i * 2f);
				spot.y = ZoneSystem.instance.GetGroundHeight(spot);
				if (VillageRespawn.Hidden(spot))
				{
					return(spot);
				}
			}
			from.y = ZoneSystem.instance.GetGroundHeight(from);
			return(from);
		}

		/// <summary>
		/// Flattens a direction onto the ground, north when it has none
		/// </summary>
		/// <param name="way">The direction</param>
		/// <returns>The flattened direction</returns>
		private static Vector3 Flat(Vector3 way)
		{
			way.y = 0f;
			return((way.sqrMagnitude > 0.0001f) ? way : Vector3.forward);
		}
	}
}
