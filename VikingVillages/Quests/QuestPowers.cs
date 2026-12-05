using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Picks the forsaken powers a quest's vikings use out there (see PowerTimeline), apart from the game so it can be
	/// tested - those its fight calls for, the way a viking in the world picks one for the enemies near it (see
	/// VikingPowers.FightPowers), the Elder's for mining or cutting, which the power hits harder at, and Yagluth's for
	/// foraging or finding bees, whose Farming the power raises. A quest that wants none of them uses Moder's both ways
	/// instead, and one that does keeps its powers for the work, using Moder's only on the way home, by those who are
	/// still ready (see QuestGame.Prepare)
	/// </summary>
	internal static class QuestPowers
	{
		/// <summary>
		/// The share of its health a quest's fight has to harm a viking by, after its healing meads, for the Elder's
		/// power to be worth using in it
		/// </summary>
		public const float HurtShare = 0.1f;

		/// <summary>
		/// Works out how many enemies a quest's fight counts as near at once, for picking its powers - one for a quest
		/// that fights only one, and otherwise the most that come at once, at least two, since the rest keep coming
		/// </summary>
		/// <param name="pack">How many come at once (see QuestFightGame.PackOf)</param>
		/// <param name="total">How many it fights in all</param>
		/// <returns>How many</returns>
		internal static int FightEnemies(int pack, int total)
		{
			return((total <= 1) ? 1 : System.Math.Max(pack, 2));
		}

		/// <summary>
		/// Checks whether a quest's fight hurts any of its vikings enough for the Elder's power (see HurtShare)
		/// </summary>
		/// <param name="harmShares">The share of each viking's health the fight harms it by, after its meads</param>
		/// <returns>True when it does</returns>
		internal static bool Hurts(List<float> harmShares)
		{
			return(harmShares != null && harmShares.Exists((float share) => share >= HurtShare));
		}

		/// <summary>
		/// Picks the powers a quest's vikings use for its work, most wanted first - those for its fight, then the
		/// Elder's for mining or cutting and Yagluth's for foraging or finding bees, each once
		/// </summary>
		/// <param name="fight">The powers its fight calls for (see VikingPowers.FightPowers), most wanted first</param>
		/// <param name="toolWork">Whether it mines or cuts with a pickaxe or an axe</param>
		/// <param name="farmingFinds">Whether what it finds goes by Farming</param>
		/// <returns>The powers, by index in VikingPowers.Names</returns>
		internal static List<int> Wanted(List<int> fight, bool toolWork, bool farmingFinds)
		{
			List<int> wanted = new List<int>(fight);
			if (toolWork && !wanted.Contains(VikingPowers.Elder))
			{
				wanted.Add(VikingPowers.Elder);
			}
			if (farmingFinds && !wanted.Contains(VikingPowers.Yagluth))
			{
				wanted.Add(VikingPowers.Yagluth);
			}
			return(wanted);
		}

		/// <summary>
		/// Checks whether any of a quest's vikings knows one of the powers it wants, so it keeps them for its work
		/// rather than using Moder's on the way there
		/// </summary>
		/// <param name="wanted">The powers, by index in VikingPowers.Names</param>
		/// <param name="users">The vikings</param>
		/// <returns>True when one does</returns>
		internal static bool CanUse(List<int> wanted, List<PowerTimeline.User> users)
		{
			foreach (int power in wanted)
			{
				if (users.Exists((PowerTimeline.User user) => (user.Known & (1 << power)) != 0))
				{
					return(true);
				}
			}
			return(false);
		}
	}
}
