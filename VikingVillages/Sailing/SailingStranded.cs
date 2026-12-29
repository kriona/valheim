using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Watches this game's player at sea for being stranded - swimming with no shore or boat they could reach on the
	/// stamina they have left - and sends a Sailing ship to rescue them once they have been for a few seconds (see
	/// SailingLaunch.SendRescue and EVENTS.md). Each swim gets one rescue at most, until the player is out of the water, and none
	/// comes near a harbor
	/// </summary>
	internal static class SailingStranded
	{
		/// <summary>
		/// How often the player is looked at, and how long they have to be stranded before a ship comes, in seconds
		/// </summary>
		private const float CheckInterval = 1f;
		private const float StrandedFor = 5f;

		/// <summary>
		/// How far out the nearest shore is looked for, in rings how far apart and how many ways around, in meters, and how
		/// shallow the water has to be for a player to stand up in it, in meters
		/// </summary>
		private const float ShoreFarthest = 400f;
		private const float ShoreRing = 8f;
		private const int ShoreWays = 32;
		private const float WadeDepth = 1.2f;

		/// <summary>
		/// How near a harbor, by its calm water (see CalmWater), a player gets no ship, in meters - farther than a ship
		/// passes from the player it comes to (see SailingLaunch)
		/// </summary>
		private const float HarborReach = 100f;

		/// <summary>
		/// When the player is next looked at, in Time.time seconds, and since when they have been stranded, or -1
		/// </summary>
		private static float nextCheck;
		private static float strandedSince = -1f;

		/// <summary>
		/// Whether a ship has been sent to rescue the player on this swim
		/// </summary>
		private static bool rescued;

		/// <summary>
		/// Forgets the last world's player, as a world is joined
		/// </summary>
		public static void Forget()
		{
			nextCheck = 0f;
			strandedSince = -1f;
			rescued = false;
		}

		/// <summary>
		/// Looks at this game's player every CheckInterval seconds, sending a ship to rescue them once they've been
		/// stranded StrandedFor seconds - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			Player player = Player.m_localPlayer;
			if (!ServerCheck.Active || player == null || player.IsDead() || ZoneSystem.instance == null || WorldGenerator.instance == null || Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			if (!player.IsSwimming())
			{
				strandedSince = -1f;
				// Out of the water, ashore or on a boat, the next swim may get a rescue of its own
				if (!player.InWater())
				{
					rescued = false;
				}
				return;
			}
			// A player from a wrecked ship waits for it to be built again and come for them with its crew
			if (rescued || SailingWreck.Awaits(player))
			{
				return;
			}
			// A harbor has stairs out of the water and boats moored in the way of a ship
			if (CalmWater.Near(player.transform.position, HarborReach) || Boils(player))
			{
				strandedSince = -1f;
				return;
			}
			float reach = Reach(player);
			float refuge = NearestRefuge(player.transform.position, reach * SailingRules.SwimMargin);
			if (!SailingRules.Stranded(refuge, reach))
			{
				strandedSince = -1f;
				return;
			}
			if (strandedSince < 0f)
			{
				strandedSince = Time.time;
				Plugin.Log.LogInfo("Sailing: " + player.GetPlayerName() + " is stranded at " + Coords.Of(player.transform.position) + ", able to swim " + reach.ToString("F0") + "m with the nearest shore or boat " + ((refuge < float.MaxValue) ? refuge.ToString("F0") + "m away" : "out of sight"));
				return;
			}
			if (Time.time - strandedSince < StrandedFor || SailingLaunch.Busy)
			{
				return;
			}
			rescued = true;
			// A Sailing ship near them comes back for them rather than another being sent
			if (!SailingShip.TurnBack(player))
			{
				SailingLaunch.SendRescue(player, -1);
			}
		}

		/// <summary>
		/// Checks whether the sea a player is in boils, where no ship comes for them - it burns every ship but a drakkar,
		/// and a drakkar takes nobody aboard (see SailingShip.OffLimits)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>True when it does</returns>
		public static bool Boils(Player player)
		{
			return(TravelPlanner.Sample(player.transform.position.x, player.transform.position.z).Burning);
		}

		/// <summary>
		/// Sends a ship to rescue this game's player at once, stranded or not, from the console
		/// </summary>
		/// <param name="biome">The biome its Vikings come from, by VikingGear's order, or -1 to pick one</param>
		/// <returns>False when another ship is being sent already</returns>
		public static bool Force(int biome)
		{
			Player player = Player.m_localPlayer;
			if (player == null || SailingLaunch.Busy)
			{
				return(false);
			}
			rescued = true;
			strandedSince = -1f;
			SailingLaunch.SendRescue(player, biome);
			return(true);
		}

		/// <summary>
		/// Works out how far a player can swim on the stamina they have left, the way the game's Player.OnSwimming uses it
		/// - by their swim skill, what they wear, their status effects and the world's stamina rate - at their swimming
		/// speed (see Character.UpdateSwimming)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The distance, in meters</returns>
		private static float Reach(Player player)
		{
			float skill = player.m_skills.GetSkillFactor(Skills.SkillType.Swim);
			float drain = SailingRules.SwimDrain(player.m_swimStaminaDrainMinSkill, player.m_swimStaminaDrainMaxSkill, skill, player.GetEquipmentSwimStaminaModifier());
			player.m_seman.ModifySwimStaminaUsage(drain, ref drain);
			drain *= Game.m_moveStaminaRate;
			float speed = player.m_swimSpeed * player.GetAttackSpeedFactorMovement();
			return(SailingRules.SwimReach(player.GetStamina(), drain, speed));
		}

		/// <summary>
		/// Finds how far the nearest shore or boat is from a point - any ship loaded that takes players, and ground shallow enough to
		/// stand up on by the world's shape, looked for in rings out to how far is needed, ShoreFarthest at most
		/// </summary>
		/// <param name="at">The point</param>
		/// <param name="needed">How far out it's worth looking, in meters</param>
		/// <returns>The distance, in meters, or float.MaxValue when there's none that near</returns>
		private static float NearestRefuge(Vector3 at, float needed)
		{
			float nearest = float.MaxValue;
			foreach (Ship ship in VikingBoat.Ships())
			{
				if (!SailingShip.IsOffLimits(ship))
				{
					nearest = Mathf.Min(nearest, Utils.DistanceXZ(at, ship.transform.position));
				}
			}
			float water = ZoneSystem.instance.m_waterLevel;
			float farthest = Mathf.Min(Mathf.Min(needed, ShoreFarthest), nearest);
			for (float ring = ShoreRing; ring <= farthest; ring += ShoreRing)
			{
				for (int i = 0; i < ShoreWays; i++)
				{
					Vector3 point = at + Quaternion.AngleAxis(360f * i / ShoreWays, Vector3.up) * Vector3.forward * ring;
					if (WorldGenerator.instance.GetHeight(point.x, point.z) >= water - WadeDepth)
					{
						return(ring);
					}
				}
			}
			return(nearest);
		}
	}
}
