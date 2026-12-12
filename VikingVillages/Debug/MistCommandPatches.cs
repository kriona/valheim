using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Hides the weather's fog once the game has set it, while kri_vv_mist has the fog and mist off (see MistCommand)
	/// </summary>
	[HarmonyPatch(typeof(EnvMan), nameof(EnvMan.SetEnv))]
	public static class MistFogPatch
	{
		/// <summary>
		/// Hides the fog and looks for mist to hide
		/// </summary>
		private static void Postfix()
		{
			MistCommand.AfterSetEnv();
		}
	}

	/// <summary>
	/// Keeps the Mistlands' mist from being put out around the player while kri_vv_mist has it off (see MistCommand)
	/// </summary>
	[HarmonyPatch(typeof(ParticleMist), nameof(ParticleMist.Update))]
	public static class MistParticlePatch
	{
		/// <summary>
		/// Skips the update while the mist is hidden
		/// </summary>
		/// <returns>False to skip the game's update</returns>
		private static bool Prefix()
		{
			return(!MistCommand.Hidden);
		}
	}

	/// <summary>
	/// Keeps the game's mist emitters from putting out mist while kri_vv_mist has it off (see MistCommand)
	/// </summary>
	[HarmonyPatch(typeof(MistEmitter), nameof(MistEmitter.Update))]
	public static class MistEmitterPatch
	{
		/// <summary>
		/// Skips the update while the mist is hidden
		/// </summary>
		/// <returns>False to skip the game's update</returns>
		private static bool Prefix()
		{
			return(!MistCommand.Hidden);
		}
	}

	/// <summary>
	/// Keeps the game's distant fog emitters from putting out fog while kri_vv_mist has it off (see MistCommand)
	/// </summary>
	[HarmonyPatch(typeof(DistantFogEmitter), nameof(DistantFogEmitter.Update))]
	public static class MistDistantFogPatch
	{
		/// <summary>
		/// Skips the update while the fog is hidden
		/// </summary>
		/// <returns>False to skip the game's update</returns>
		private static bool Prefix()
		{
			return(!MistCommand.Hidden);
		}
	}

	/// <summary>
	/// Stops the mist of a world object as it loads while kri_vv_mist has the mist off (see MistCommand)
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.CreateObject))]
	public static class MistLoadedPatch
	{
		/// <summary>
		/// Stops the object's mist when it's mist
		/// </summary>
		/// <param name="zdo">The object's ZDO</param>
		/// <param name="__result">The object</param>
		private static void Postfix(ZDO zdo, GameObject __result)
		{
			MistCommand.Loaded(zdo, __result);
		}
	}
}
