using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A viking's torches on a quest - whether they'll last it, so it crafts another before it leaves (see
	/// QuestLeaveJob), and burning them down as it comes home
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How much longer a viking leaving on a quest has to get out of the village for each torch it crafts first, in
		/// seconds, and the most torches that adds time for
		/// </summary>
		private const float TorchLeaveExtra = 45f;
		private const int TorchLeaveMost = 3;

		/// <summary>
		/// Checks whether the viking's own torches won't burn as long as it holds one out on a quest - which they never
		/// need to when it has a dverger circlet of its own to light its way
		/// </summary>
		/// <param name="seconds">How long it holds one out, in seconds (see QuestGame.TorchSeconds)</param>
		/// <returns>True when they won't</returns>
		private bool QuestTorchShort(float seconds)
		{
			if (seconds <= 0f || (viking != null && viking.HasCirclet()))
			{
				return(false);
			}
			return(QuestGame.TorchesLast(humanoid) < seconds);
		}

		/// <summary>
		/// Works out how many more torches the viking crafts before it leaves on a quest, for the time it gives itself to
		/// craft them - as many as burning that long takes on top of its own, if new ones were all it crafted
		/// </summary>
		/// <param name="seconds">How long it holds one out, in seconds (see QuestGame.TorchSeconds)</param>
		/// <returns>How many, or 0 when its own will do</returns>
		private int QuestTorchesWanted(float seconds)
		{
			if (!QuestTorchShort(seconds))
			{
				return(0);
			}
			ItemDrop.ItemData torch = QuestGame.ItemData(TorchPrefab);
			float drain = ((torch != null && torch.m_shared.m_useDurability) ? torch.m_shared.m_durabilityDrain * Game.m_durabilityRate : 0f);
			if (drain <= 0f)
			{
				return(1);
			}
			float missing = seconds - QuestGame.TorchesLast(humanoid);
			return(Mathf.Max(1, Mathf.CeilToInt(missing / (torch.GetMaxDurability() / drain))));
		}

		/// <summary>
		/// Burns down the viking's own torches as it comes home from a quest, for as long as it held one out there, the
		/// most burnt first the way it pulls them out (see QuestTorches.Burn) - those that burnt out are gone, as a
		/// held torch is once it burns out (see Humanoid.DrainEquipedItemDurability)
		/// </summary>
		/// <param name="seconds">How long it held one out, in seconds</param>
		private void BurnQuestTorches(float seconds)
		{
			if (seconds <= 0f)
			{
				return;
			}
			List<ItemDrop.ItemData> torches = QuestGame.OwnTorches(humanoid);
			if (torches.Count == 0)
			{
				return;
			}
			QuestGame.TorchBurns(torches, out List<float> durability, out List<float> drain);
			List<float> left = QuestTorches.Burn(durability, drain, seconds, out float unlit);
			Inventory inventory = humanoid.GetInventory();
			int burntOut = 0;
			for (int i = 0; i < torches.Count; i++)
			{
				torches[i].m_durability = left[i];
				if (left[i] <= 0f && torches[i].m_shared.m_destroyBroken)
				{
					if (humanoid.IsItemEquiped(torches[i]))
					{
						humanoid.UnequipItem(torches[i], false);
					}
					inventory.RemoveItem(torches[i]);
					burntOut++;
				}
			}
			inventory.Changed();
			if (burntOut > 0)
			{
				TestLog.Count("Quests", "torches burnt out on them", burntOut);
			}
			Plugin.Log.LogInfo(TestLog.Name(nview.GetZDO()) + " held a torch out for " + seconds.ToString("F0") + "s on the quest, burning out " + burntOut + " of its " + torches.Count + " torches" + ((unlit > 0f) ? ", and went " + unlit.ToString("F0") + "s without light" : ""));
		}
	}
}
