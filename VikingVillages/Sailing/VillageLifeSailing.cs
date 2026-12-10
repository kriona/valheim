using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A PC Viking of a Sailing ship wrecked at sea (see SailingWreck) - treading water where it went down until it comes
	/// back for them, or, for the one who builds it again, swimming ashore, building it at the water's edge with one
	/// swing of the hammer, as a Viking on the road builds a boat, and sailing it back for the rest
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Whether the Viking has found where it builds a wrecked ship again, and since when it has been at it, in
		/// Time.time seconds
		/// </summary>
		private bool rebuildPlanned;
		private float rebuildSince;

		/// <summary>
		/// Has a Viking of a wrecked Sailing ship who builds it again do so once it's ashore - finding where the ship goes
		/// in the water, toward where it went down, walking to the water's edge and swinging its hammer once, then putting
		/// the ship in the water with itself at the helm and its way back for the rest. With nowhere to put it in the
		/// water, it gives up and plans its road like any Viking wrecked at sea
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True while it builds</returns>
		private bool UpdateRebuild(float dt, ZDO zdo)
		{
			if (crossing != Crossing.None || !SailingWreck.Builds(zdo) || humanoid.InWater())
			{
				return(false);
			}
			SailingWreck.Record record = SailingWreck.Record.Read(zdo.GetByteArray(SailingWreck.WreckKey));
			if (record == null)
			{
				return(false);
			}
			if (!rebuildPlanned)
			{
				if (!FindLaunchToward(transform.position, record.At, out launchSpot))
				{
					Plugin.Log.LogInfo(LogName() + " found no water deep enough by the shore at " + transform.position.ToString("F0") + " to build its wrecked ship again, and plans its road");
					SailingWreck.Built(zdo);
					PlanRoadAgain(zdo);
					return(true);
				}
				rebuildPlanned = true;
				rebuildSince = Time.time;
				buildSpot = WaterEdge(transform.position, launchSpot);
				swings = 0;
				nextSwing = Time.time + 0.5f;
				VikingSpeech.Say(humanoid, SailingSpeech.Rebuild(), VikingSpeech.CallTime, VikingSpeech.CallCull);
			}
			if (swings == 0 && Utils.DistanceXZ(transform.position, buildSpot) > BuildReach && Time.time - rebuildSince < BuildWalkMost)
			{
				mover = "walking to the water's edge to build its wrecked ship again";
				nextSwing = Mathf.Max(nextSwing, Time.time + 0.3f);
				if (Go(dt, buildSpot, BuildReach / 2f, true))
				{
					moveFailed = false;
					buildSpot = transform.position;
				}
				return(true);
			}
			mover = "building its wrecked ship again";
			Face(launchSpot);
			HoldHammer(true);
			if (Time.time < nextSwing)
			{
				return(true);
			}
			if (swings < BuildSwings)
			{
				VikingPoses.Swing(humanoid);
				swings++;
				nextSwing = Time.time + BuildSwingGap;
				return(true);
			}
			HoldHammer(false);
			rebuildPlanned = false;
			Relaunch(zdo, record);
			return(true);
		}

		/// <summary>
		/// Puts a wrecked Sailing ship back in the water, as it was, with the Viking who built it at its seat and its way
		/// back to where it went down, then on to the edge of the world - the rest of its crew climbing back on as it comes
		/// about for them, like anyone overboard
		/// </summary>
		/// <param name="zdo">The Viking's ZDO</param>
		/// <param name="record">What the ship was</param>
		private void Relaunch(ZDO zdo, SailingWreck.Record record)
		{
			SailingWreck.Built(zdo);
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(TravelTime.BoatPrefab(record.Biome)) : null);
			if (prefab == null)
			{
				PlanRoadAgain(zdo);
				return;
			}
			TravelRoad road = new TravelRoad();
			List<Vector3> way = SailingWreck.WayBack(launchSpot, record);
			road.Add(way[0], TravelLeg.Foot);
			for (int i = 1; i < way.Count; i++)
			{
				road.Add(new Vector3(way[i].x, launchSpot.y, way[i].z), TravelLeg.Sea);
			}
			VikingBoat boat = VikingBoat.Build(prefab, launchSpot, record.At - launchSpot, record.Group, record.Index, record.Crew, road, road.Points[road.Count - 1], 0, 0, record.Kind + 1);
			if (boat == null || boat.Sailing == null)
			{
				PlanRoadAgain(zdo);
				return;
			}
			boat.Sailing.Restore(record);
			myBoat = boat;
			mySeat = Mathf.Max(0, record.Crew.IndexOf(VikingIdentity.Get(zdo)));
			GetAboard(zdo, "built its wrecked ship again and got");
			boat.StartHomeward();
			SailingEvent.Track(boat.GetComponent<ZNetView>().GetZDO().m_uid);
			Plugin.Log.LogInfo(LogName() + " built its wrecked " + TravelTime.BoatName(record.Biome) + " again at " + launchSpot.ToString("F0") + ", and sails back for the rest of its crew at " + record.At.ToString("F0"));
			TestLog.Count("Events", "Sailing ships built again");
		}

		/// <summary>
		/// Gets the Sailing ship the Viking is on board, or null
		/// </summary>
		/// <returns>The ship</returns>
		private SailingShip SailingAboard()
		{
			return((myBoat != null && crossing == Crossing.Aboard) ? myBoat.Sailing : null);
		}

		/// <summary>
		/// Checks whether the Viking is one of a wrecked Sailing ship's crew, treading water for it or building it again
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it is</returns>
		private static bool SailingWrecked(ZDO zdo)
		{
			return(SailingWreck.Treads(zdo) || SailingWreck.Builds(zdo));
		}

		/// <summary>
		/// Picks what one of a Sailing ship's crew says when a player they know talks to them - the talk of the voyage on
		/// board (see SailingShip.TalkTo), or of their wreck while they wait for the ship to be built again
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line, or null when the Viking isn't one of a Sailing ship's crew</returns>
		private string SailingAnswer(Player player)
		{
			bool known = VikingSpeech.Knows(humanoid, player.GetPlayerID());
			SailingShip aboard = SailingAboard();
			if (aboard != null)
			{
				return(aboard.TalkTo(player.GetPlayerName(), known));
			}
			return(SailingWrecked(nview.GetZDO()) ? SailingSpeech.WreckAnswer(player.GetPlayerName(), known) : null);
		}

		/// <summary>
		/// Picks how one of a Sailing ship's crew greets a player (see SailingSpeech.Greeting)
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="known">Whether the Viking knows them</param>
		/// <returns>The line, or null when the Viking isn't one of a Sailing ship's crew</returns>
		private string SailingGreeting(Player player, bool known)
		{
			bool wrecked = SailingWrecked(nview.GetZDO());
			if (SailingAboard() == null && !wrecked)
			{
				return(null);
			}
			return(SailingSpeech.Greeting(player.GetPlayerName(), known, VikingNames.Get(humanoid), (wrecked && SailingAboard() == null)));
		}

		/// <summary>
		/// Has a Viking of a wrecked Sailing ship, but the one who builds it again, tread water where it went down rather
		/// than swim for the shore, as it's wrecked
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it does</returns>
		private bool TreadAfterWreck(ZDO zdo)
		{
			if (!SailingWreck.Treads(zdo) || SailingWreck.Builds(zdo))
			{
				return(false);
			}
			StopDefending(false);
			GetOffBoard();
			Plugin.Log.LogInfo(LogName() + " lost its Sailing ship at sea at " + transform.position.ToString("F0") + ", and treads water for it to be built again");
			VikingSpeech.Say(humanoid, VikingRoadSpeech.Wrecked(), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			nextTreadCall = Time.time + VikingSpeech.CallTime + 4f;
			myBoat = null;
			SetCrossing(zdo, Crossing.Overboard);
			return(true);
		}

		/// <summary>
		/// Keeps a Viking of a wrecked Sailing ship treading water while its ship is being built again - looking for the
		/// ship built again, which it swims back to once it's loaded, and calling out now and then meanwhile
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True while it treads water for it</returns>
		private bool TreadForRebuild(ZDO zdo)
		{
			if (!SailingWreck.Treads(zdo))
			{
				return(false);
			}
			myBoat = VikingBoat.FindFor(CrossingGroup(zdo), VikingIdentity.Get(zdo), out mySeat);
			if (myBoat != null)
			{
				return(false);
			}
			mover = "treading water for its wrecked ship to be built again";
			ai.StopMoving();
			if (Time.time >= nextTreadCall)
			{
				nextTreadCall = Time.time + TreadCallInterval;
				VikingSpeech.Say(humanoid, VikingRoadSpeech.TreadWater(), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			}
			return(true);
		}
	}
}
