using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Holds back the test log's counts of a new village until its chests are stocked and its vikings have moved in, so
	/// the first count of its resources, goals and coins, which every later one is set against, isn't short (see
	/// ResourceLedger, GoalLedger and GoldLedger), and its food isn't called low before it has any (see
	/// VillageLife.CheckFoodLow)
	/// </summary>
	/// <remarks>
	/// A village has moved in once it has had every viking it starts with (see VillageRespawn.PopulatedKey), which comes
	/// after its chests are stocked and lasts even when its vikings are all dead or away, or once a player started it.
	/// Only a village seen before then waits, so one already lived in is counted as soon as it has settled
	/// </remarks>
	internal static class VillageCountWait
	{
		/// <summary>
		/// How long after a village was last seen waiting for its vikings it's counted, in seconds - longer than the list
		/// of loaded chests is kept (see VillageLife.LoadedListTime), and enough for the last vikings to be given their
		/// gear
		/// </summary>
		internal const float MovedInDelay = 5f;

		/// <summary>
		/// How long a settled village waits for its vikings before it's counted without them, in seconds, so one that
		/// never gets them is still counted
		/// </summary>
		internal const float WaitMax = 300f;

		/// <summary>
		/// The wait of a village seen before its vikings moved in
		/// </summary>
		internal class Wait
		{
			/// <summary>
			/// When the village was last seen without the vikings it starts with, in seconds
			/// </summary>
			private float lastWaiting;

			/// <summary>
			/// Since when the village has been settled, in seconds, or null while it isn't
			/// </summary>
			private float? settledSince;

			/// <summary>
			/// Notes how the village stands and works out whether it can be counted
			/// </summary>
			/// <param name="settled">Whether everything across it has loaded</param>
			/// <param name="movedIn">Whether it has had every viking it starts with</param>
			/// <param name="now">The time, in seconds</param>
			/// <returns>True when it's settled, and its vikings moved in MovedInDelay ago or it has waited WaitMax</returns>
			internal bool Ready(bool settled, bool movedIn, float now)
			{
				if (!movedIn)
				{
					lastWaiting = now;
				}
				if (!settled)
				{
					settledSince = null;
					return(false);
				}
				settledSince = settledSince ?? now;
				return((movedIn && now - lastWaiting >= MovedInDelay) || now - settledSince.Value >= WaitMax);
			}
		}

		/// <summary>
		/// The wait of each village seen before its vikings moved in, by where its farm stands on the ground, rounded to
		/// the meter
		/// </summary>
		private static readonly Dictionary<Vector2Int, Wait> waits = new Dictionary<Vector2Int, Wait>();

		/// <summary>
		/// Checks whether a village can be counted - call it each time the village is due a count or a look at its food,
		/// even while it isn't settled, since one can be stocked and moved into in the same look that finds it settled
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it has settled and isn't waiting for its vikings</returns>
		internal static bool Ready(Village village)
		{
			bool settled = VillageRespawn.Settled(village);
			bool movedIn = (village.IsFounded() || (village.Zdo != null && village.Zdo.GetBool(VillageRespawn.PopulatedKey)));
			Vector2Int key = new Vector2Int(Mathf.RoundToInt(village.Farm.x), Mathf.RoundToInt(village.Farm.z));
			if (!waits.TryGetValue(key, out Wait wait))
			{
				if (movedIn)
				{
					return(settled);
				}
				wait = new Wait();
				waits[key] = wait;
			}
			return(wait.Ready(settled, movedIn, Time.time));
		}

		/// <summary>
		/// Forgets every village's wait, as a run starts
		/// </summary>
		internal static void Clear()
		{
			waits.Clear();
		}
	}
}
