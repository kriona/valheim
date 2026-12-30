using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What a viking who flies to the tops of the Mistlands' rock spires for a hook finds there (see QuestKind.FetchHook)
	/// </summary>
	internal static class SpireHooks
	{
		/// <summary>
		/// The hook a grappling hook is made with, by prefab name
		/// </summary>
		internal const string Hook = "Hook";

		/// <summary>
		/// The chest on top of a rock spire and the seeker beside it, by prefab name, and the share of spires the game puts
		/// them on, always both together
		/// </summary>
		internal const string Chest = "TreasureChest_dvergrtower";
		internal const string Guard = "Seeker";
		internal const float ChestChance = 0.75f;

		/// <summary>
		/// The most spires a viking flies to on one quest, which finds a hook about 98 times in 100
		/// </summary>
		internal const int MostSpires = 4;

		/// <summary>
		/// How long each spire after the first takes, in seconds - flying on to the next one near and searching its top
		/// </summary>
		internal const float NextSeconds = 90f;

		/// <summary>
		/// Rolls a search of the spires - one after another until a chest holds a hook, or MostSpires have been searched
		/// </summary>
		/// <param name="chest">What a spire's chest holds</param>
		/// <param name="guard">What the seeker beside it drops</param>
		/// <param name="rng">The random numbers</param>
		/// <param name="rolled">What's found, added to</param>
		/// <param name="guards">Set to how many seekers were killed, one for each chest</param>
		/// <returns>How many spires were searched</returns>
		internal static int Search(LootTable chest, LootTable guard, System.Random rng, Dictionary<string, int> rolled, out int guards)
		{
			guards = 0;
			for (int spire = 1; spire <= MostSpires; spire++)
			{
				if (rng.NextDouble() >= ChestChance)
				{
					continue;
				}
				guards++;
				QuestSim.Roll(guard, rng, rolled);
				QuestSim.Roll(chest, rng, rolled);
				if (rolled.ContainsKey(Hook))
				{
					return(spire);
				}
			}
			return(MostSpires);
		}
	}
}
