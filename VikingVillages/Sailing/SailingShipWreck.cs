using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A Sailing ship going down at sea and being built again (see SailingWreck)
	/// </summary>
	internal partial class SailingShip
	{
		/// <summary>
		/// Notes the ship breaking, so it's built again (see Wrecked)
		/// </summary>
		private void WatchForWreck()
		{
			WearNTear wear = GetComponent<WearNTear>();
			if (wear != null)
			{
				wear.m_onDestroyed += Wrecked;
			}
		}

		/// <summary>
		/// Hands what the ship was to one of its crew loaded here as it breaks, on its owner - the one at the helm, or the
		/// first of the rest - who swims ashore and builds it again, and has the rest tread water where it went down until
		/// it comes back for them (see VillageLife.RideAlong). With none of them loaded here, it's gone with them, and
		/// broken going over the edge of the world, it takes them with it
		/// </summary>
		private void Wrecked()
		{
			if (!Valid() || !nview.IsOwner() || gone)
			{
				return;
			}
			gone = true;
			ZDO zdo = nview.GetZDO();
			// Broken going over the edge of the world, it's gone with its crew as it would have been
			if (Utils.LengthXZ(transform.position) > SailingRules.EdgeKill)
			{
				RemoveCrew(zdo, true);
				return;
			}
			List<bool> loaded = new List<bool>();
			List<Character> members = new List<Character>();
			for (int seat = 0; seat < boat.Crew.Count; seat++)
			{
				Character member = boat.CrewMember(seat);
				members.Add(member);
				loaded.Add(member != null && member.m_nview != null && member.m_nview.IsValid() && !member.IsDead());
			}
			int builder = SailingWreck.PickBuilder(loaded);
			if (builder < 0)
			{
				Plugin.Log.LogInfo("Sailing: ship " + boat.Key + " was wrecked at " + Coords.Of(transform.position) + " with none of its crew loaded");
				RemoveCrew(zdo, true);
				return;
			}
			SailingWreck.Record record = new SailingWreck.Record
			{
				Kind = (int)Kind,
				Biome = zdo.GetInt(BiomeKey, SailingRules.FirstBiome),
				Token = zdo.GetLong(TokenKey, 0L),
				Cities = zdo.GetString(CitiesKey, ""),
				Seen = zdo.GetBool(SeenKey),
				TorchSeats = zdo.GetString(TorchSeatsKey, ""),
				NextModer = zdo.GetLong(NextModerKey, 0L),
				Dropped = zdo.GetBool(DroppedKey),
				Group = zdo.GetString(VikingBoat.GroupKey, ""),
				Index = zdo.GetInt(VikingBoat.IndexKey),
				Crew = boat.Crew,
				CrewZdos = CrewZdos(zdo),
				At = transform.position
			};
			List<Vector3> rest = RestOfWay();
			record.Way.AddRange(rest.GetRange(1, rest.Count - 1));
			foreach (Player player in ship.m_players)
			{
				if (player != null && !boat.OffLimits)
				{
					record.Riders.Add(player.GetPlayerID());
				}
			}
			long now = NetTime.Now();
			foreach (ZDOID id in record.CrewZdos)
			{
				ZDO member = ZDOMan.instance.GetZDO(id);
				if (member != null)
				{
					member.Set(SailingWreck.WreckedAtKey, now);
				}
			}
			members[builder].m_nview.GetZDO().Set(SailingWreck.WreckKey, record.Write());
			Plugin.Log.LogInfo("Sailing: ship " + boat.Key + " was wrecked at " + Coords.Of(transform.position) + " with " + ship.m_players.Count + " players on board, and " + TestLog.Name(members[builder]) + " swims ashore to build it again");
			TestLog.Count("Events", "Sailing ships wrecked");
		}

		/// <summary>
		/// Gives a ship just built again what it was before it was wrecked, and has it come about for the players who were
		/// on board as for anyone overboard
		/// </summary>
		/// <param name="record">What it was</param>
		public void Restore(SailingWreck.Record record)
		{
			ZDO zdo = nview.GetZDO();
			zdo.Set(TokenKey, record.Token);
			zdo.Set(BiomeKey, record.Biome);
			zdo.Set(CitiesKey, record.Cities);
			zdo.Set(SeenKey, record.Seen);
			zdo.Set(TorchSeatsKey, record.TorchSeats);
			zdo.Set(NextModerKey, record.NextModer);
			zdo.Set(DroppedKey, record.Dropped);
			zdo.Set(SpawnedAtKey, NetTime.Now());
			SetCrewZdos(zdo, record.CrewZdos);
			List<ZDOID> riders = new List<ZDOID>();
			foreach (Player player in Player.GetAllPlayers())
			{
				if (player != null && record.Riders.Contains(player.GetPlayerID()))
				{
					riders.Add(player.GetZDOID());
				}
			}
			boat.AddRiders(riders);
		}
	}
}
