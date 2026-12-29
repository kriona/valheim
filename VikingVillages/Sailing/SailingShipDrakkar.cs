using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps players off a Sailing event's drakkar, the one ship that holds up in the Ashlands' boiling sea, so none
	/// reaches the Ashlands on it or has it for their own before they can build one - its ladders and helm turn them away,
	/// and one who gets on it some other way is put back in the water beside it. It drops nothing when it breaks, like any
	/// vikings' boat (see VikingBoatDropPatch), and leaves the world as the mod is turned off
	/// </summary>
	internal partial class SailingShip
	{
		/// <summary>
		/// What's shown to a player turned away from a Sailing drakkar
		/// </summary>
		internal const string DrakkarRefusal = "The Vikings let nobody aboard their drakkar";

		/// <summary>
		/// How far past the ship's side a player who got on it is put in the water, how far under the surface, and how
		/// near another ship can be to that spot before they're put on the other side instead, in meters
		/// </summary>
		private const float AsideBeyond = 2f;
		private const float AsideUnder = 1f;
		private const float AsideClear = 12f;

		/// <summary>
		/// Checks whether the ship is a drakkar, which no player rides or takes
		/// </summary>
		public bool OffLimits
		{
			get
			{
				return(Valid() && Fireproof);
			}
		}

		/// <summary>
		/// Checks whether a ship is a Sailing event's drakkar, which no player rides or takes
		/// </summary>
		/// <param name="ship">The ship, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsOffLimits(Ship ship)
		{
			VikingBoat boat = VikingBoat.Of(ship);
			return(boat != null && boat.Sailing != null && boat.Sailing.OffLimits);
		}

		/// <summary>
		/// Puts this game's player back in the water beside the ship when they stand or sit on it and it's off limits, on
		/// every client, since each game moves only its own player
		/// </summary>
		private void TurnAway()
		{
			Player player = Player.m_localPlayer;
			if (player == null || player.IsDead() || !OffLimits)
			{
				return;
			}
			Transform seat = (player.IsAttached() ? player.GetAttachPoint() : null);
			bool sits = (seat != null && seat.GetComponentInParent<Ship>() == ship);
			if (!sits && player.GetStandingOnShip() != ship)
			{
				return;
			}
			if (sits)
			{
				player.AttachStop();
			}
			VillageDocks.HalfSize(Utils.GetPrefabName(gameObject), out float halfBeam, out float halfLength);
			Vector3 spot = SailingRules.AsideSpot(transform.position, transform.forward, player.transform.position, halfBeam + AsideBeyond, halfLength, false);
			if (VikingBoat.Ships().Exists((Ship other) => other != ship && Utils.DistanceXZ(other.transform.position, spot) < AsideClear))
			{
				spot = SailingRules.AsideSpot(transform.position, transform.forward, player.transform.position, halfBeam + AsideBeyond, halfLength, true);
			}
			spot.y = Mathf.Max(ZoneSystem.instance.m_waterLevel - AsideUnder, ZoneSystem.instance.GetGroundHeight(spot));
			player.transform.position = spot;
			player.m_body.position = spot;
			player.m_body.linearVelocity = Vector3.zero;
			player.m_maxAirAltitude = spot.y;
			Physics.SyncTransforms();
			player.Message(MessageHud.MessageType.Center, DrakkarRefusal);
			Plugin.Log.LogInfo("Sailing: " + player.GetPlayerName() + " got on the drakkar " + boat.Key + " and was put back in the water at " + Coords.Of(spot));
			TestLog.Count("Events", "Sailing players put off drakkars");
		}

		/// <summary>
		/// Takes the ship out of the world with its crew as the mod is turned off, on its owner, when it's off limits -
		/// without the mod it would be a ship any player could take
		/// </summary>
		/// <returns>True when it's off limits, so it isn't left as an ordinary ship</returns>
		public bool GoneWithMod()
		{
			if (!OffLimits)
			{
				return(false);
			}
			if (nview.IsOwner() && !gone)
			{
				Leave("left as the mod was turned off", false);
			}
			return(true);
		}
	}
}
