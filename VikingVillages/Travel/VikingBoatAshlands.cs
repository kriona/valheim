using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps players off a vikings' boat on its way into the Ashlands - a drakkar, the one ship that holds up in their
	/// boiling sea - so none gets there on it before they can build one. Its ladders and helm turn them away, and one who
	/// gets on it some other way is put back in the water beside it. Any other vikings' boat takes them aboard, and so
	/// does a Sailing ship sent to rescue a player (see SailingShip.Rescues)
	/// </summary>
	internal partial class VikingBoat
	{
		/// <summary>
		/// On a boat, the last leg of its way that takes it into the Ashlands from outside them (see
		/// BoatRules.AshlandsLeg), or 0 for none
		/// </summary>
		public static readonly int AshlandsLegKey = "kriona.VikingVillages.boatAshlandsLeg".GetStableHashCode();

		/// <summary>
		/// What's shown to a player turned away from a boat on its way into the Ashlands
		/// </summary>
		internal const string AshlandsRefusal = "The Vikings let nobody aboard on their way to the Ashlands";

		/// <summary>
		/// How far past the boat's side a player who got on it is put in the water, how far under the surface, and how
		/// near another ship can be to that spot before they're put on the other side instead, in meters
		/// </summary>
		private const float AsideBeyond = 2f;
		private const float AsideUnder = 1f;
		private const float AsideClear = 12f;

		/// <summary>
		/// Checks whether the boat is on its way into the Ashlands, so no player rides or takes it - until it's past the
		/// last leg of its way that leads in
		/// </summary>
		public bool OffLimits
		{
			get
			{
				if (!Valid() || Moored() || (Sailing != null && Sailing.Rescues))
				{
					return(false);
				}
				return(Leg <= nview.GetZDO().GetInt(AshlandsLegKey));
			}
		}

		/// <summary>
		/// Checks whether a ship is a vikings' boat on its way into the Ashlands, which no player rides or takes
		/// </summary>
		/// <param name="ship">The ship, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsOffLimits(Ship ship)
		{
			VikingBoat boat = Of(ship);
			return(boat != null && boat.OffLimits);
		}

		/// <summary>
		/// Notes on a boat given a way across the sea which of its legs leads into the Ashlands, on its owner - none for
		/// a boat their sea would burn, which never goes there
		/// </summary>
		/// <param name="ship">The boat's ship</param>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="route">Its way</param>
		/// <param name="land">Where it lets its crew off past the end of it</param>
		private static void NoteAshlands(Ship ship, ZDO zdo, TravelRoad route, Vector3 land)
		{
			int leg = 0;
			if (ship.m_ashlandsReady && WorldGenerator.instance != null)
			{
				leg = BoatRules.AshlandsLeg(route.Points, land, InAshlands, TravelRoute.CellSize);
			}
			zdo.Set(AshlandsLegKey, leg);
		}

		/// <summary>
		/// Turns a quest's drakkar back for the shore it set sail from, on its owner, once it's at the end of a road that
		/// ends at sea with a player on board - who could never take its helm (see VikingVehicles.HelmRefusal), so its crew
		/// takes them back and walks out on the quest from the village (see TurnedBackKey)
		/// </summary>
		private void BringRidersBack()
		{
			if (!Ship.m_ashlandsReady || Ship.m_players.Count == 0 || !OnQuest() || Homeward() || TurnedBack() || !OnLastLeg() || !EndsAtSea())
			{
				return;
			}
			ZDO zdo = nview.GetZDO();
			Reroute(BoatRules.WayBack(Route(), transform.position));
			zdo.Set(TurnedBackKey, true);
			if (VillageOwned())
			{
				zdo.Set(KeptKey, true);
			}
			Plugin.Log.LogInfo("Boat: " + Key + " is at the end of its road out at sea at " + Coords.Of(transform.position) + " with " + Ship.m_players.Count + " players on board, and takes them back to where it set sail");
			TestLog.Count("Boats", "drakkars taking players back from sea");
		}

		/// <summary>
		/// Checks whether a point is in the Ashlands or the sea that boils around them, by the world's map
		/// </summary>
		/// <param name="x">Its x</param>
		/// <param name="z">Its z</param>
		/// <returns>True when it is</returns>
		private static bool InAshlands(float x, float z)
		{
			TravelRoute.Cell cell = TravelPlanner.Sample(x, z);
			return(cell.Burning || cell.Biome == VikingGear.IndexOf(Heightmap.Biome.AshLands));
		}

		/// <summary>
		/// Puts this game's player back in the water beside the boat when they stand or sit on it and it's off limits, on
		/// every client, since each game moves only its own player
		/// </summary>
		private void TurnAway()
		{
			Player player = Player.m_localPlayer;
			if (player == null || player.IsDead() || Ship == null)
			{
				return;
			}
			Transform seat = (player.IsAttached() ? player.GetAttachPoint() : null);
			bool sits = (seat != null && seat.GetComponentInParent<Ship>() == Ship);
			if ((!sits && player.GetStandingOnShip() != Ship) || !OffLimits)
			{
				return;
			}
			if (sits)
			{
				player.AttachStop();
			}
			VillageDocks.HalfSize(Utils.GetPrefabName(gameObject), out float halfBeam, out float halfLength);
			Vector3 spot = BoatRules.AsideSpot(transform.position, transform.forward, player.transform.position, halfBeam + AsideBeyond, halfLength, false);
			if (Ships().Exists((Ship other) => other != Ship && Utils.DistanceXZ(other.transform.position, spot) < AsideClear))
			{
				spot = BoatRules.AsideSpot(transform.position, transform.forward, player.transform.position, halfBeam + AsideBeyond, halfLength, true);
			}
			spot.y = Mathf.Max(ZoneSystem.instance.m_waterLevel - AsideUnder, ZoneSystem.instance.GetGroundHeight(spot));
			player.transform.position = spot;
			player.m_body.position = spot;
			player.m_body.linearVelocity = Vector3.zero;
			player.m_maxAirAltitude = spot.y;
			Physics.SyncTransforms();
			player.Message(MessageHud.MessageType.Center, AshlandsRefusal);
			Plugin.Log.LogInfo("Boat: " + player.GetPlayerName() + " got on " + Key + ", on its way to the Ashlands, and was put back in the water at " + Coords.Of(spot));
			TestLog.Count("Boats", "players put off boats to the Ashlands");
		}
	}
}
