using HarmonyLib;
using Kriona.Shared;

namespace BuildWater
{
	/// <summary>
	/// Adds the water pieces' prefabs to each world as it loads (see WaterPieces.Register) - also while the mod is
	/// turned off, since a server destroys every ZDO whose prefab is missing
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
	[KeepPatched]
	public static class WaterPiecesPrefabPatch
	{
		/// <summary>
		/// Adds them once the game's prefabs are in
		/// </summary>
		/// <param name="__instance">The world's ZNetScene</param>
		private static void Postfix(ZNetScene __instance)
		{
			WaterPieces.Register(__instance);
		}
	}

	/// <summary>
	/// Keeps the water pieces out of the build menu unless the player has build costs turned off (see
	/// WaterPieces.HideWithoutNoCost)
	/// </summary>
	[HarmonyPatch(typeof(PieceTable), nameof(PieceTable.UpdateAvailable))]
	public static class WaterPiecesMenuPatch
	{
		/// <summary>
		/// Takes them out once the lists are made
		/// </summary>
		/// <param name="__instance">The tool's list of pieces</param>
		/// <param name="player">The player holding the tool</param>
		private static void Postfix(PieceTable __instance, Player player)
		{
			WaterPieces.HideWithoutNoCost(__instance, player);
		}
	}

	/// <summary>
	/// Has the water near a build piece look for openings at once when the piece is broken or taken down (see
	/// WaterBlock.PieceGone)
	/// </summary>
	[HarmonyPatch(typeof(Piece), nameof(Piece.OnDestroy))]
	public static class WaterPieceGonePatch
	{
		/// <summary>
		/// Wakes the water once the piece is on its way out
		/// </summary>
		/// <param name="__instance">The piece</param>
		private static void Postfix(Piece __instance)
		{
			WaterBlock.PieceGone(__instance);
		}
	}

	/// <summary>
	/// Has the water near a door look for openings once the door has swung open (see WaterBlock.DoorOpening)
	/// </summary>
	[HarmonyPatch(typeof(Door), nameof(Door.SetState))]
	public static class WaterDoorPatch
	{
		/// <summary>
		/// Wakes the water when the door starts to open, on every player's game, as the door's animation does
		/// </summary>
		/// <param name="__instance">The door</param>
		/// <param name="state">The door's new state, 0 for closed</param>
		private static void Prefix(Door __instance, int state)
		{
			if (state != 0 && __instance.m_animator != null && __instance.m_animator.GetInteger("state") != state)
			{
				WaterBlock.DoorOpening(__instance);
			}
		}
	}

	/// <summary>
	/// Puts out a fire whose flames are under built water, as the game puts out one under the sea - a campfire's flames
	/// are at its base, and a standing torch's at its top, so a torch standing in water burns while its top is above it
	/// </summary>
	[HarmonyPatch(typeof(Fireplace), nameof(Fireplace.IsBurning))]
	public static class WaterFirePatch
	{
		/// <summary>
		/// Says the fire isn't burning when the point the game checks for water, where its flames are, is under built
		/// water, following Fireplace.IsBurning
		/// </summary>
		/// <param name="__instance">The fire</param>
		/// <param name="__result">Whether it's burning</param>
		private static void Postfix(Fireplace __instance, ref bool __result)
		{
			if (!__result)
			{
				return;
			}
			UnityEngine.Vector3 flames = (__instance.m_enabledObject ? __instance.m_enabledObject.transform.position : __instance.transform.position);
			if (WaterBlock.UnderWater(flames))
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Lets a player swimming in built water jump out onto the pool's edge (see WaterExit)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.Jump))]
	public static class WaterExitPatch
	{
		/// <summary>
		/// Notes whether the character is a player swimming in built water before the game makes them jump
		/// </summary>
		/// <param name="__instance">The character</param>
		/// <param name="__state">Set to whether they are</param>
		private static void Prefix(Character __instance, out bool __state)
		{
			__state = WaterExit.Swimming(__instance);
		}

		/// <summary>
		/// Starts the climb out, whether or not the game made them jump - it does only while they touch something
		/// solid, as the side of the pool
		/// </summary>
		/// <param name="__instance">The character</param>
		/// <param name="__state">Whether they were swimming in built water</param>
		private static void Postfix(Character __instance, bool __state)
		{
			if (__state)
			{
				WaterExit.Start(__instance, __instance.m_jumpTimer == 0f);
			}
		}
	}

	/// <summary>
	/// Keeps a climb out of built water going each physics step, against the water's pull (see WaterExit)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.UpdateMotion))]
	public static class WaterClimbPatch
	{
		/// <summary>
		/// Keeps the player rising and moving onto the edge once the game has moved them
		/// </summary>
		/// <param name="__instance">The character</param>
		private static void Postfix(Character __instance)
		{
			WaterExit.Keep(__instance);
		}
	}

	/// <summary>
	/// Keeps the ripples of effects made on built water inside the water (see WaterRipples.FitNew)
	/// </summary>
	[HarmonyPatch(typeof(EffectList), nameof(EffectList.Create))]
	public static class WaterEffectRipplesPatch
	{
		/// <summary>
		/// Fits the ripples of each effect made, before they first show
		/// </summary>
		/// <param name="basePos">Where the effects were made</param>
		/// <param name="__result">The effects made</param>
		private static void Postfix(UnityEngine.Vector3 basePos, UnityEngine.GameObject[] __result)
		{
			if (__result == null || !WaterBlock.Any)
			{
				return;
			}
			foreach (UnityEngine.GameObject instance in __result)
			{
				WaterRipples.FitNew(instance, basePos);
			}
		}
	}

	/// <summary>
	/// Keeps the ripples of footsteps and landings on built water inside the water, like the splash of landing in it
	/// (see WaterRipples.FitNew) - the game makes those without an EffectList
	/// </summary>
	[HarmonyPatch(typeof(FootStep), nameof(FootStep.DoEffect))]
	public static class WaterStepRipplesPatch
	{
		/// <summary>
		/// Fits the ripples of the effects just made, the newest in the game's list of footstep effects
		/// </summary>
		/// <param name="effect">The footstep effect</param>
		/// <param name="point">Where it was made</param>
		private static void Postfix(FootStep.StepEffect effect, UnityEngine.Vector3 point)
		{
			if (!WaterBlock.Any || effect == null || effect.m_effectPrefabs == null)
			{
				return;
			}
			UnityEngine.GameObject[] made = FootStep.s_stepInstances.ToArray();
			for (int i = System.Math.Max(0, made.Length - effect.m_effectPrefabs.Length); i < made.Length; i++)
			{
				WaterRipples.FitNew(made[i], point);
			}
		}
	}

	/// <summary>
	/// Keeps the ripples around a character in built water inside the water (see WaterRipples)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.UpdateContinousEffects))]
	public static class WaterRipplesPatch
	{
		/// <summary>
		/// Fits the ripples once the game has placed the character's water effect
		/// </summary>
		/// <param name="__instance">The character</param>
		private static void Postfix(Character __instance)
		{
			WaterRipples.Fit(__instance);
		}
	}

	/// <summary>
	/// Lets a player placing a water piece aim at the water already built, to stack on it (see WaterAim)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.PieceRayTest))]
	public static class WaterAimPatch
	{
		/// <summary>
		/// Moves the aim to the water they look at, when it's nearer than what the game found
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="__result">Whether somewhere to place was found</param>
		/// <param name="point">Where the aim landed</param>
		/// <param name="normal">The way the surface there faces</param>
		/// <param name="piece">The piece the aim met</param>
		/// <param name="heightmap">The ground the aim met</param>
		/// <param name="waterSurface">The sea the aim met</param>
		private static void Postfix(Player __instance, ref bool __result, ref UnityEngine.Vector3 point, ref UnityEngine.Vector3 normal, ref Piece piece, ref Heightmap heightmap, ref UnityEngine.Collider waterSurface)
		{
			WaterAim.Aim(__instance, ref __result, ref point, ref normal, ref piece, ref heightmap, ref waterSurface);
		}
	}

	/// <summary>
	/// Has the hammer of a player with build costs turned off hover over the water piece they aim at (see
	/// WaterRemoval.Hover)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.UpdateWearNTearHover))]
	public static class WaterHoverPatch
	{
		/// <summary>
		/// Hovers over it once the game has found what it hovers over
		/// </summary>
		/// <param name="__instance">The player</param>
		private static void Postfix(Player __instance)
		{
			if (__instance.InPlaceMode())
			{
				WaterRemoval.Hover(__instance);
			}
		}
	}

	/// <summary>
	/// Takes down the water piece a player with build costs turned off aims the hammer at (see WaterRemoval)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.RemovePiece))]
	public static class WaterRemovePatch
	{
		/// <summary>
		/// Takes it down in place of what the game would, when they aim at one
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="__result">Set to whether a piece was taken down</param>
		/// <returns>False when they aimed at water, skipping the game's own</returns>
		private static bool Prefix(Player __instance, ref bool __result)
		{
			if (!WaterRemoval.TryRemove(__instance, out bool removed))
			{
				return(true);
			}
			__result = removed;
			return(false);
		}
	}
}
