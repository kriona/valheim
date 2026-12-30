using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// How tough a viking is for a quest - the share of the health it has now that the quest's fight would harm it by
	/// alongside others just like it, and how long that fight would take them, in seconds, less of either being tougher
	/// </summary>
	internal struct Toughness
	{
		public float HarmShare;
		public float Seconds;
	}

	/// <summary>
	/// Works out which of a village's vikings are the toughest for a quest, by their health, armor and weapon together,
	/// with the same sums as the quest's fight (see QuestFight) - a harder hit ends the fight sooner, armor and a shield
	/// take more off each blow, and more health leaves a blow a smaller share of it
	/// </summary>
	internal static class QuestToughness
	{
		/// <summary>
		/// Checks whether a quest takes the toughest first - any but foraging, collecting sap and trading trips, which have
		/// their own order (see NPCQuests.Pick, CityQuests.ForageOrder and CityQuests.SapOrder)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>True when it does</returns>
		internal static bool TakesToughest(QuestKind kind)
		{
			return(kind != QuestKind.Forage && kind != QuestKind.CollectSap && !NPCQuests.TradesWith(kind));
		}

		/// <summary>
		/// Weighs a viking up in a fight alongside others just like it, as many as the quest takes, with no healing meads
		/// </summary>
		/// <param name="kinds">The kinds of enemy</param>
		/// <param name="foes">The enemies, in the order they come, each by its kind's index</param>
		/// <param name="pack">How many come at once, or 0 for all of them</param>
		/// <param name="fighter">The viking, with the health it has now</param>
		/// <param name="vikings">How many the quest takes</param>
		/// <returns>How tough it is</returns>
		internal static Toughness Of(List<Enemy> kinds, List<int> foes, int pack, Fighter fighter, int vikings)
		{
			List<Fighter> alike = new List<Fighter>();
			for (int i = 0; i < System.Math.Max(1, vikings); i++)
			{
				alike.Add(fighter);
			}
			FightResult fight = QuestFight.Fight(kinds, foes, pack, alike);
			// Not rounded the way a fight's own share is, so vikings close to each other still come out apart
			float share = ((fighter.Health > 0f) ? fight.Harms[0] / fighter.Health : float.MaxValue);
			return(new Toughness { HarmShare = share, Seconds = fight.Seconds });
		}

		/// <summary>
		/// Puts two vikings in the order they go on a quest - the one the fight would cost less of its health first, and
		/// of two it would cost the same, like none at all, the one who'd end it sooner
		/// </summary>
		/// <param name="a">How tough one is</param>
		/// <param name="b">How tough the other is</param>
		/// <returns>Less than 0 when a goes first, more than 0 when b does, and 0 when they're as tough</returns>
		internal static int Compare(Toughness a, Toughness b)
		{
			int harm = a.HarmShare.CompareTo(b.HarmShare);
			return((harm != 0) ? harm : a.Seconds.CompareTo(b.Seconds));
		}
	}
}
