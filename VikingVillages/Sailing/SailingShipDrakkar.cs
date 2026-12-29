using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// What sets a Sailing event's drakkar apart, the one ship that holds up in the Ashlands' boiling sea - players ride
	/// it like any Sailing ship unless it's on its way there (see VikingBoat.OffLimits), but never take it for their own,
	/// so none has one before they can build it. It drops nothing when it breaks, like any vikings' boat (see
	/// VikingBoatDropPatch), and leaves the world as the mod is turned off
	/// </summary>
	internal partial class SailingShip
	{
		/// <summary>
		/// What's shown to a player who tries to take a Sailing drakkar's helm with none of its Vikings near
		/// </summary>
		internal const string DrakkarRefusal = "The Vikings let nobody take their drakkar";

		/// <summary>
		/// Checks whether the ship is a drakkar
		/// </summary>
		private bool Drakkar
		{
			get
			{
				return(Valid() && TravelTime.BoatSurvivesAshlands(nview.GetZDO().GetInt(BiomeKey, SailingRules.FirstBiome)));
			}
		}

		/// <summary>
		/// Gets whether a way the ship finds as it sails goes through the Ashlands' boiling water - only a drakkar's that's
		/// in it already, so one with players on board never takes them there from outside
		/// </summary>
		private bool ThroughBoiling
		{
			get
			{
				return(Drakkar && TravelPlanner.Sample(transform.position.x, transform.position.z).Burning);
			}
		}

		/// <summary>
		/// Checks whether the ship was sent, or turned back, to rescue a player, so it takes them aboard wherever it goes
		/// </summary>
		public bool Rescues
		{
			get
			{
				return(Valid() && (Kind == SailingEvent.Kind.Rescue || nview.GetZDO().GetLong(RescueForKey, 0L) != 0L));
			}
		}

		/// <summary>
		/// Checks whether a ship is a Sailing event's drakkar, whose helm is never a player's
		/// </summary>
		/// <param name="ship">The ship, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsDrakkar(Ship ship)
		{
			VikingBoat boat = VikingBoat.Of(ship);
			return(boat != null && boat.Sailing != null && boat.Sailing.Drakkar);
		}

		/// <summary>
		/// Takes the ship out of the world with its crew as the mod is turned off, on its owner, when it's a drakkar -
		/// without the mod it would be a ship any player could take
		/// </summary>
		/// <returns>True when it's a drakkar, so it isn't left as an ordinary ship</returns>
		public bool GoneWithMod()
		{
			if (!Drakkar)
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
