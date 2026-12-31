using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The home of a boat a village's quest took - which boat it is, where its middle lies there and which way it faces,
	/// the ID of the quest it's out on, and until when it counts as still sailing in once the quest is over, in ZNet time
	/// ticks
	/// </summary>
	internal class BoatHome
	{
		public string Prefab = "";
		public Vector3 Spot;
		public Vector3 Facing = Vector3.forward;
		public string Quest = "";
		public long SailingIn;

		/// <summary>
		/// What's become of the boat - out on its quest or sailing home, lying at its home, lying somewhere else, or lost
		/// </summary>
		internal enum State
		{
			Out,
			Home,
			Astray,
			Lost
		}

		/// <summary>
		/// Works out what's become of a boat
		/// </summary>
		/// <param name="away">Whether its quest is still on or it's still sailing in</param>
		/// <param name="standing">Whether the boat is by the village</param>
		/// <param name="crewed">Whether a crew still sails it</param>
		/// <param name="distance">How far it is from its home, in meters</param>
		/// <returns>What has</returns>
		internal static State StateOf(bool away, bool standing, bool crewed, float distance)
		{
			if (standing && !crewed && !away)
			{
				return((distance <= BoatHomes.HomeReach) ? State.Home : State.Astray);
			}
			return((away || standing) ? State.Out : State.Lost);
		}

		/// <summary>
		/// Writes homes as bytes
		/// </summary>
		/// <param name="homes">The homes</param>
		/// <returns>The bytes</returns>
		internal static byte[] Encode(List<BoatHome> homes)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(homes.Count);
			foreach (BoatHome home in homes)
			{
				pkg.Write(home.Prefab);
				pkg.Write(home.Spot);
				pkg.Write(home.Facing);
				pkg.Write(home.Quest);
				pkg.Write(home.SailingIn);
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads homes from the bytes they're written as
		/// </summary>
		/// <param name="bytes">The bytes, or null</param>
		/// <returns>The homes, empty when there are none</returns>
		internal static List<BoatHome> Decode(byte[] bytes)
		{
			List<BoatHome> homes = new List<BoatHome>();
			if (bytes == null || bytes.Length == 0)
			{
				return(homes);
			}
			ZPackage pkg = new ZPackage(bytes);
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				homes.Add(new BoatHome { Prefab = pkg.ReadString(), Spot = pkg.ReadVector3(), Facing = pkg.ReadVector3(), Quest = pkg.ReadString(), SailingIn = pkg.ReadLong() });
			}
			return(homes);
		}

		/// <summary>
		/// Finds the home at a spot
		/// </summary>
		/// <param name="homes">The homes</param>
		/// <param name="spot">The spot</param>
		/// <returns>The home, or null when none is there</returns>
		internal static BoatHome At(List<BoatHome> homes, Vector3 spot)
		{
			return(homes.Find((BoatHome home) => Utils.DistanceXZ(home.Spot, spot) <= BoatHomes.SameSpot));
		}
	}

	/// <summary>
	/// Sees that every boat of a village's own that a quest sails in ends up back at its home - noting where it lay as the
	/// quest takes it, putting one that came ashore elsewhere back there once no player is near to see, and telling the
	/// vikings which were lost, to build back (see VillageLife.FindBoatWork)
	/// </summary>
	/// <remarks>
	/// A home is only noted from when a quest takes its boat until the boat lies there again. The ship itself keeps its
	/// home for good, so it goes back there after every quest. A boat a player took isn't the village's any more, so its
	/// home counts as empty
	/// </remarks>
	internal static class BoatHomes
	{
		/// <summary>
		/// On a village's ZDO, the homes of the boats its quests took, and on a ship, its home and which way it faces there
		/// </summary>
		private static readonly int HomesKey = "kriona.VikingVillages.boatHomes".GetStableHashCode();
		private static readonly int HomeKey = "kriona.VikingVillages.boatHome".GetStableHashCode();
		private static readonly int FacingKey = "kriona.VikingVillages.boatHomeFacing".GetStableHashCode();

		/// <summary>
		/// How far from its home a boat can lie and still be home, since one with no dock drifts a little, and how near
		/// each other two spots are the same home, in meters
		/// </summary>
		internal const float HomeReach = 6f;
		internal const float SameSpot = 1f;

		/// <summary>
		/// How far past a village's edge its boats are looked for, in meters - past where they come back from out at sea (see
		/// VillageQuests.SailHome)
		/// </summary>
		private const float LookReach = 300f;

		/// <summary>
		/// How long a boat has to sail in once its quest is over before it counts as lost when it isn't found, in seconds
		/// </summary>
		private const float SailInTime = 300f;

		/// <summary>
		/// How near a player keeps a boat from being put back, to it or its home, in meters
		/// </summary>
		private const float SightReach = 80f;

		/// <summary>
		/// Notes where a ship's home is on it
		/// </summary>
		/// <param name="ship">The ship's ZDO, owned by this client</param>
		/// <param name="spot">Where its middle lies there</param>
		/// <param name="facing">Which way it faces there</param>
		internal static void SetHome(ZDO ship, Vector3 spot, Vector3 facing)
		{
			ship.Set(HomeKey, spot);
			ship.Set(FacingKey, facing);
		}

		/// <summary>
		/// Gets the home noted on a ship
		/// </summary>
		/// <param name="ship">The ship's ZDO</param>
		/// <param name="spot">Set to where its middle lies there</param>
		/// <param name="facing">Set to which way it faces there</param>
		/// <returns>False when it has none</returns>
		internal static bool HomeOf(ZDO ship, out Vector3 spot, out Vector3 facing)
		{
			spot = ship.GetVec3(HomeKey, Vector3.zero);
			facing = ship.GetVec3(FacingKey, Vector3.forward);
			return(spot != Vector3.zero);
		}

		/// <summary>
		/// Notes that a quest takes one of a village's own boats, and where its home is - the one noted on it, the berth it
		/// was taken from to fetch someone out of the water, or where it lies now
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="ship">The ship, owned by this client</param>
		/// <param name="quest">The quest's ID</param>
		/// <returns>The boat's home</returns>
		internal static BoatHome Leave(Village village, Ship ship, string quest)
		{
			ZDO zdo = ship.m_nview.GetZDO();
			if (!HomeOf(zdo, out Vector3 spot, out Vector3 facing) && !HarborBoat.Berth(ship, out spot, out facing))
			{
				spot = ship.transform.position;
				facing = ship.transform.forward;
				facing.y = 0f;
			}
			spot.y = ZoneSystem.instance.m_waterLevel;
			SetHome(zdo, spot, facing);
			List<BoatHome> homes = Read(village);
			homes.Remove(BoatHome.At(homes, spot));
			BoatHome home = new BoatHome { Prefab = Utils.GetPrefabName(ship.gameObject), Spot = spot, Facing = facing, Quest = quest };
			homes.Add(home);
			Write(village, homes);
			return(home);
		}

		/// <summary>
		/// Gives a new boat a quest's vikings build the home of a lost one of its kind, so it takes its place
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="prefab">The boat's prefab</param>
		/// <param name="quest">The quest's ID</param>
		/// <returns>The home, or null when none of that kind was lost</returns>
		internal static BoatHome Replace(Village village, string prefab, string quest)
		{
			List<BoatHome> homes = Read(village);
			// The quest isn't on record yet, so a home it gave another of its new boats still counts as lost
			BoatHome home = homes.Find((BoatHome one) => one.Prefab == prefab && one.Quest != quest && StateOf(village, one, out ZDO _) == BoatHome.State.Lost);
			if (home != null)
			{
				home.Quest = quest;
				home.SailingIn = 0L;
				Write(village, homes);
			}
			return(home);
		}

		/// <summary>
		/// Checks whether a boat of a kind that's out or lost has its home by a village
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="prefab">The boat's prefab</param>
		/// <returns>True when one does</returns>
		internal static bool Has(Village village, string prefab)
		{
			return(Read(village).Exists((BoatHome home) => home.Prefab == prefab));
		}

		/// <summary>
		/// Notes that a quest is over and its boats have SailInTime seconds to sail in
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="quest">The quest's ID</param>
		internal static void SailIn(Village village, string quest)
		{
			List<BoatHome> homes = Read(village);
			foreach (BoatHome home in homes.FindAll((BoatHome one) => one.Quest == quest))
			{
				home.SailingIn = NetTime.Now() + NetTime.Ticks(SailInTime);
			}
			Write(village, homes);
		}

		/// <summary>
		/// Checks whether the boat of a home is by the village, as one is that never sailed on its quest
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">The home</param>
		/// <returns>True when it is</returns>
		internal static bool Standing(Village village, Vector3 spot)
		{
			return(FindShip(village, spot) != null);
		}

		/// <summary>
		/// Finds a village's lost boats that can be built back - with their home loaded and no ship lying in it
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>Their homes</returns>
		internal static List<BoatHome> Lost(Village village)
		{
			return(Read(village).FindAll((BoatHome home) => ZoneSystem.instance != null && ZoneSystem.instance.IsZoneLoaded(home.Spot) && StateOf(village, home, out ZDO _) == BoatHome.State.Lost && !VillageDocks.Taken(home.Spot)));
		}

		/// <summary>
		/// Looks after a village's boats - forgetting the homes of those lying there again, and putting back those that lie
		/// elsewhere
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		internal static void Update(Village village)
		{
			List<BoatHome> homes = Read(village);
			if (homes.Count == 0 || ZNetScene.instance == null || ZoneSystem.instance == null)
			{
				return;
			}
			int settled = homes.RemoveAll((BoatHome one) =>
			{
				BoatHome.State state = StateOf(village, one, out ZDO ship);
				return(state == BoatHome.State.Home || (state == BoatHome.State.Astray && PutBack(ship, one)));
			});
			if (settled > 0)
			{
				Write(village, homes);
			}
		}

		/// <summary>
		/// Puts a boat back at its home, with what's in its hold - while it and its home are loaded, no one is on board, no
		/// player is near enough to see it and no other ship lies there
		/// </summary>
		/// <param name="zdo">The boat's ZDO</param>
		/// <param name="home">Its home</param>
		/// <returns>True when it was</returns>
		private static bool PutBack(ZDO zdo, BoatHome home)
		{
			ZNetView view = ZNetScene.instance.FindInstance(zdo);
			Ship ship = ((view != null) ? view.GetComponent<Ship>() : null);
			if (ship == null || ship.m_players.Count > 0 || !ZoneSystem.instance.IsZoneLoaded(home.Spot) || VillageDocks.Taken(home.Spot))
			{
				return(false);
			}
			Vector3 from = ship.transform.position;
			if (Player.IsPlayerInRange(from, SightReach) || Player.IsPlayerInRange(home.Spot, SightReach) || HarborBoat.Working(ship) || VillageLife.VikingOn(from))
			{
				return(false);
			}
			view.ClaimOwnership();
			Quaternion rotation = ((home.Facing.sqrMagnitude > 0.01f) ? Quaternion.LookRotation(home.Facing) : Quaternion.identity);
			ship.transform.SetPositionAndRotation(home.Spot, rotation);
			if (ship.m_body != null)
			{
				ship.m_body.position = home.Spot;
				ship.m_body.rotation = rotation;
				ship.m_body.linearVelocity = Vector3.zero;
				ship.m_body.angularVelocity = Vector3.zero;
			}
			zdo.SetPosition(home.Spot);
			zdo.SetRotation(rotation);
			Plugin.Log.LogInfo("Boat: a " + home.Prefab + " left at " + Coords.Of(from) + " was put back at its home at " + Coords.Of(home.Spot));
			TestLog.Count("Boats", "put back at their homes");
			return(true);
		}

		/// <summary>
		/// Works out what's become of the boat of a home
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="home">The home</param>
		/// <param name="ship">Set to the boat's ZDO, or null when it isn't by the village</param>
		/// <returns>What has</returns>
		private static BoatHome.State StateOf(Village village, BoatHome home, out ZDO ship)
		{
			ship = FindShip(village, home.Spot);
			bool crewed = (ship != null && ship.GetString(VikingBoat.GroupKey, "").Length > 0);
			bool away = (VillageQuests.Read(village, home.Quest) != null || (ship == null && NetTime.Now() < home.SailingIn));
			return(BoatHome.StateOf(away, ship != null, crewed, ((ship != null) ? Utils.DistanceXZ(ship.GetPosition(), home.Spot) : 0f)));
		}

		/// <summary>
		/// Finds the ship by a village whose home is at a spot, no player's
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">The spot</param>
		/// <returns>The ship's ZDO, or null when there's none</returns>
		private static ZDO FindShip(Village village, Vector3 spot)
		{
			List<ZDO> near = new List<ZDO>();
			VillageRespawn.ZdosNear(village.Middle, village.Radius + LookReach, near);
			return(near.Find((ZDO zdo) =>
			{
				Vector3 home = zdo.GetVec3(HomeKey, Vector3.zero);
				return(home != Vector3.zero && Utils.DistanceXZ(home, spot) <= SameSpot && zdo.GetLong(ZDOVars.s_creator, 0L) == 0L);
			}));
		}

		/// <summary>
		/// Reads the homes noted on a village
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The homes</returns>
		private static List<BoatHome> Read(Village village)
		{
			return(BoatHome.Decode(village.Zdo.GetByteArray(HomesKey)));
		}

		/// <summary>
		/// Notes homes on a village, in place of those noted
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="homes">The homes</param>
		private static void Write(Village village, List<BoatHome> homes)
		{
			village.Zdo.Set(HomesKey, BoatHome.Encode(homes));
		}
	}
}
