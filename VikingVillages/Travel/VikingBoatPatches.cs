using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Makes a ship a vikings' boat as it loads, when its ZDO says it's one (see VikingBoat)
	/// </summary>
	[HarmonyPatch(typeof(Ship), "Awake")]
	public static class VikingBoatAwakePatch
	{
		/// <summary>
		/// Turns the ship into a vikings' boat when it's one, and notes it among the ships loaded (see VikingBoat.Ships)
		/// </summary>
		/// <param name="__instance">The ship</param>
		private static void Postfix(Ship __instance)
		{
			VikingBoat.NoteShip(__instance);
			VikingBoat.Take(__instance);
		}
	}

	/// <summary>
	/// Lets a vikings' boat sail with no player on board - the game stops a ship and slows it to a drift whenever no
	/// player is on it, which this counts its crew as one for while it sails (see VikingBoat.Sails)
	/// </summary>
	[HarmonyPatch(typeof(Ship), nameof(Ship.CustomFixedUpdate))]
	public static class VikingBoatRidersPatch
	{
		/// <summary>
		/// The ship being moved right now, for Riders
		/// </summary>
		private static Ship moving;

		/// <summary>
		/// Notes the ship being moved
		/// </summary>
		/// <param name="__instance">The ship</param>
		private static void Prefix(Ship __instance)
		{
			moving = __instance;
		}

		/// <summary>
		/// Forgets the ship once it has been moved
		/// </summary>
		private static void Postfix()
		{
			moving = null;
		}

		/// <summary>
		/// Has the ship count the players on board through Riders
		/// </summary>
		/// <param name="instructions">The method's instructions</param>
		/// <returns>The instructions, changed</returns>
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			MethodInfo count = AccessTools.PropertyGetter(typeof(List<Player>), nameof(List<Player>.Count));
			MethodInfo riders = AccessTools.Method(typeof(VikingBoatRidersPatch), nameof(Riders));
			foreach (CodeInstruction instruction in instructions)
			{
				if (instruction.Calls(count))
				{
					instruction.opcode = OpCodes.Call;
					instruction.operand = riders;
				}
				yield return(instruction);
			}
		}

		/// <summary>
		/// Counts the players on board the ship being moved - at least one for a vikings' boat under way, or a harbor's boat
		/// out for someone in the water (see HarborBoat)
		/// </summary>
		/// <param name="players">The players on board</param>
		/// <returns>How many the ship counts</returns>
		public static int Riders(List<Player> players)
		{
			VikingBoat boat = VikingBoat.Of(moving);
			bool sails = ((boat != null) ? boat.Sails() : (CalmWater.Any && HarborBoat.Working(moving)));
			return(sails ? Mathf.Max(1, players.Count) : players.Count);
		}
	}

	/// <summary>
	/// Counts a vikings' boat under way as steered, so its sail and rudder move and it can back off (see
	/// Ship.HaveControllingPlayer)
	/// </summary>
	[HarmonyPatch(typeof(Ship), "HaveControllingPlayer")]
	public static class VikingBoatSteeredPatch
	{
		/// <summary>
		/// Counts the boat as steered while it sails
		/// </summary>
		/// <param name="__instance">The ship</param>
		/// <param name="__result">Whether it's steered</param>
		private static void Postfix(Ship __instance, ref bool __result)
		{
			VikingBoat boat = VikingBoat.Of(__instance);
			if (boat != null && boat.Sails())
			{
				__result = true;
			}
		}
	}

	/// <summary>
	/// Sails a vikings' boat by the world's wind, the way the game does a player's (see Ship.GetSailForce) - its strength
	/// and where it comes from, with the wind from behind while anyone on board is under Moder's power - but always
	/// pushing it straight ahead, since it steers itself along its road, and never stopping it dead heading into the
	/// wind (see BoatRules.SailWind)
	/// </summary>
	[HarmonyPatch(typeof(Ship), "GetSailForce")]
	public static class VikingBoatWindPatch
	{
		/// <summary>
		/// How strong the wind is with no weather to go by, from 0 to 1 (see EnvMan.GetWindIntensity)
		/// </summary>
		private const float NoWeatherWind = 0.5f;

		/// <summary>
		/// Works out the sail's push from the world's wind
		/// </summary>
		/// <param name="__instance">The ship</param>
		/// <param name="sailSize">How much sail is up, from 0 to 1</param>
		/// <param name="__result">The push</param>
		/// <returns>False to skip the game's own for a vikings' boat</returns>
		private static bool Prefix(Ship __instance, float sailSize, ref Vector3 __result)
		{
			VikingBoat boat = VikingBoat.Of(__instance);
			if (boat == null)
			{
				return(true);
			}
			Vector3 target = Push(__instance, boat, sailSize);
			__instance.m_sailForce = Vector3.SmoothDamp(__instance.m_sailForce, target, ref __instance.m_windChangeVelocity, 1f, 99f);
			__result = __instance.m_sailForce;
			return(false);
		}

		/// <summary>
		/// Works out the push a vikings' boat's sail settles to in the wind it has now, straight ahead of it
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <param name="boat">Its boat</param>
		/// <param name="sailSize">How much sail is up, from 0 to 1</param>
		/// <returns>The push</returns>
		internal static Vector3 Push(Ship ship, VikingBoat boat, float sailSize)
		{
			Vector3 forward = ship.transform.forward;
			float windDot = -1f;
			float intensity = NoWeatherWind;
			if (EnvMan.instance != null)
			{
				intensity = EnvMan.instance.GetWindIntensity();
				if (!boat.ModerWind())
				{
					windDot = Vector3.Dot(EnvMan.instance.GetWindDir(), -forward);
				}
			}
			float factor = BoatRules.SailWind(windDot, intensity);
			return(forward * (factor * ship.m_sailForceFactor * sailSize));
		}
	}

	/// <summary>
	/// Keeps a vikings' boat from dropping what it's built of when it breaks, since they built it from nothing
	/// </summary>
	[HarmonyPatch(typeof(Piece), nameof(Piece.DropResources))]
	public static class VikingBoatDropPatch
	{
		/// <summary>
		/// Skips the drop for a vikings' boat
		/// </summary>
		/// <param name="__instance">The piece</param>
		/// <returns>False to skip it</returns>
		private static bool Prefix(Piece __instance)
		{
			return(__instance.GetComponent<VikingBoat>() == null);
		}
	}

	/// <summary>
	/// Keeps a player from climbing the ladders of a vikings' boat on its way to the Ashlands (see
	/// VikingBoat.IsOffLimits)
	/// </summary>
	[HarmonyPatch(typeof(Ladder), nameof(Ladder.Interact))]
	public static class VikingBoatLadderPatch
	{
		/// <summary>
		/// Turns the player away from the ladder, saying why
		/// </summary>
		/// <param name="__instance">The ladder</param>
		/// <param name="character">Who's using it</param>
		/// <param name="hold">Whether the use key is held down</param>
		/// <param name="__result">Whether it was used</param>
		/// <returns>False to skip the game's own for a boat no player boards</returns>
		private static bool Prefix(Ladder __instance, Humanoid character, bool hold, ref bool __result)
		{
			if (!(character is Player player) || !VikingBoat.IsOffLimits(__instance.GetComponentInParent<Ship>()))
			{
				return(true);
			}
			if (!hold)
			{
				player.Message(MessageHud.MessageType.Center, VikingBoat.AshlandsRefusal);
			}
			__result = false;
			return(false);
		}
	}

	/// <summary>
	/// Keeps a player from taking the helm of a vikings' boat while a viking is near or its village doesn't welcome them
	/// - they ride along as a passenger - and makes it theirs when they take it otherwise (see VikingVehicles). The helm
	/// of a boat on its way to the Ashlands (see VikingBoat.IsOffLimits) or of a Sailing drakkar is never theirs
	/// </summary>
	[HarmonyPatch(typeof(ShipControlls), nameof(ShipControlls.Interact))]
	public static class VikingBoatHelmPatch
	{
		/// <summary>
		/// Turns the player away from the helm of a vikings' boat they can't take, saying why, or gives it to them
		/// </summary>
		/// <param name="__instance">The helm</param>
		/// <param name="character">Who's using it</param>
		/// <param name="repeat">Whether the use key is held down</param>
		/// <param name="__result">Whether it was used</param>
		/// <returns>False to skip the game's own while they can't take it</returns>
		private static bool Prefix(ShipControlls __instance, Humanoid character, bool repeat, ref bool __result)
		{
			Ship ship = __instance.m_ship;
			Player player = character as Player;
			if (repeat || player == null || !VikingVehicles.IsVikingShip(ship) || player.GetStandingOnShip() != ship || !__instance.InUseDistance(player))
			{
				return(true);
			}
			string why = (VikingBoat.IsOffLimits(ship) ? VikingBoat.AshlandsRefusal : VikingVehicles.Refusal(ship.m_nview, VikingVehicles.BoatRefusal));
			why = (why ?? (SailingShip.IsDrakkar(ship) ? SailingShip.DrakkarRefusal : null));
			if (why != null)
			{
				player.Message(MessageHud.MessageType.Center, why);
				__result = false;
				return(false);
			}
			VikingBoat boat = VikingBoat.Of(ship);
			if (boat != null)
			{
				boat.Claim(player);
			}
			else
			{
				ship.m_nview.ClaimOwnership();
				Plugin.Log.LogInfo("Boat: " + player.GetPlayerName() + " took a Vikings' ship at " + Coords.Of(ship.transform.position));
			}
			VikingVehicles.SetCreator(ship.GetComponent<Piece>(), player);
			VikingVehicles.Forget(ship.m_nview);
			return(true);
		}
	}
}
