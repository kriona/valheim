using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps every crop growing however many are loaded. The game checks a plant only while its next check isn't overdue
	/// (see Plant.SUpdate, which goes on only at or before m_updateTime, then sets it 10 seconds on). Its slow-update
	/// loop reaches each plant less often the more are loaded - over 10 seconds a pass for a city's 6,400 at 30 fps -
	/// and a plant it reaches late is never checked again until its zone loads again, so it never grows. Moving an
	/// overdue check up to now lets the game's own check run, and leaves a plant reached in time as the game has it
	/// </summary>
	[HarmonyPatch(typeof(Plant), nameof(Plant.SUpdate))]
	public static class PlantCheckPatch
	{
		/// <summary>
		/// Moves a plant's check up to now when the loop reached it past the time it was due
		/// </summary>
		/// <param name="__instance">The plant</param>
		/// <param name="time">The time the loop reached it, in Time.time seconds</param>
		private static void Prefix(Plant __instance, float time)
		{
			if (time > __instance.m_updateTime)
			{
				__instance.m_updateTime = time;
			}
		}
	}
}
