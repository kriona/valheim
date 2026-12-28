using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The village's loot a viking carries as its quest sets out - put away before it packs (see QuestLootJob), and
	/// noted for the test log when it leaves with some
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The quest the viking last looked for loot to put away before, how long it has spent putting it away for that
		/// quest, in seconds, and the stacks it still carried when it was done, which it doesn't try again
		/// </summary>
		private string questLootFor = "";
		private float questLootSpent;
		private readonly HashSet<ItemDrop.ItemData> questLootLeft = new HashSet<ItemDrop.ItemData>();

		/// <summary>
		/// Checks whether the viking is getting ready for a quest or leaving on it
		/// </summary>
		/// <returns>True when it is</returns>
		private bool SettingOutOnQuest()
		{
			return(job is QuestLeaveJob || job is QuestLootJob);
		}

		/// <summary>
		/// Finds the job putting away the loot the viking carries before it packs for a quest, when a chest takes any of
		/// it that it hasn't tried yet and there's time (see QuestRules.PutsLootAwayFirst). The food a city's Jarl was
		/// delivering and the arrows its Smith holds on to for the barracks count too
		/// </summary>
		/// <param name="record">The quest, setting out</param>
		/// <returns>The job, or null when there's nothing to put away or no time to</returns>
		private Job FindLootBeforeQuest(QuestRecord record)
		{
			EndJarlDelivery("leaving on a quest");
			List<ItemDrop.ItemData> items = humanoid.GetInventory().GetAllItems();
			if (items.Exists(IsCityArrows))
			{
				arrowTripDue = true;
			}
			if (questLootFor != record.Id)
			{
				questLootFor = record.Id;
				questLootSpent = 0f;
				questLootLeft.Clear();
			}
			if (!MayPutLootAwayFirst(record) || !items.Exists((ItemDrop.ItemData item) => IsCarriedFor(item, CarryLoot) && !questLootLeft.Contains(item) && FindChestFor(item, true) != null))
			{
				return(null);
			}
			return(new QuestLootJob(this, record));
		}

		/// <summary>
		/// Checks whether the viking has time to put loot away before it packs for a quest (see
		/// QuestRules.PutsLootAwayFirst)
		/// </summary>
		/// <param name="record">The quest</param>
		/// <returns>True when it has</returns>
		private bool MayPutLootAwayFirst(QuestRecord record)
		{
			return(QuestRules.PutsLootAwayFirst(questLootSpent, record.PackLeft(NetTime.Now(), NetTime.Ticks(1f))));
		}

		/// <summary>
		/// Counts the loot the viking carries, by name, for the test log
		/// </summary>
		/// <returns>How many of each</returns>
		private Dictionary<string, int> LootCarried()
		{
			Dictionary<string, int> carried = new Dictionary<string, int>();
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (IsCarriedFor(item, CarryLoot))
				{
					QuestSim.Add(carried, TestLog.ItemName(item), item.m_stack);
				}
			}
			return(carried);
		}

		/// <summary>
		/// Lists items for the log, like "1 Serving Tray, 3 Resin"
		/// </summary>
		/// <param name="items">How many of each, by name</param>
		/// <returns>The list, or "nothing"</returns>
		private static string ListLoot(Dictionary<string, int> items)
		{
			List<string> names = new List<string>();
			foreach (KeyValuePair<string, int> item in items)
			{
				names.Add(item.Value + " " + item.Key);
			}
			return((names.Count > 0) ? string.Join(", ", names) : "nothing");
		}

		/// <summary>
		/// Writes to the log what loot the viking takes out of the village as it leaves on a quest, and counts it by
		/// whether a chest at home takes it
		/// </summary>
		/// <param name="record">The quest</param>
		private void LogLootLeaving(QuestRecord record)
		{
			if (!TestLog.On && !Player.m_debugMode)
			{
				return;
			}
			List<string> leaving = new List<string>();
			bool chestTakes = false;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData carried) => IsCarriedFor(carried, CarryLoot)))
			{
				bool takes = (village != null && FindChestFor(item, true) != null);
				chestTakes |= takes;
				string why = ((village == null) ? "its village isn't loaded" : (takes ? "a chest takes it" : "no chest takes it"));
				leaving.Add(item.m_stack + " " + TestLog.ItemName(item) + " (" + why + ")");
				TestLog.Count("Loot leaving with vikings on quests, by whether a chest takes it", why + ": " + TestLog.ItemName(item), item.m_stack);
			}
			if (leaving.Count == 0)
			{
				return;
			}
			TestLog.Count("Quests", (chestTakes ? "vikings leaving with loot a chest takes" : "vikings leaving with loot no chest takes"));
			Plugin.Log.LogInfo("Quest: " + LogName() + " leaves on " + record.Kind + " with the village's loot - " + string.Join(", ", leaving) + ", after " + ((questLootFor == record.Id) ? questLootSpent : 0f).ToString("F0") + "s putting loot away");
		}

		/// <summary>
		/// Putting the loot the viking carries in the chests before it packs for a quest, jogging - for as long as it has
		/// time to (see QuestRules.PutsLootAwayFirst), and holding on to what no chest takes, which goes along with it.
		/// It ends once its quest's vikings are leaving, or are held at home
		/// </summary>
		private class QuestLootJob : LootJob
		{
			private readonly string questId;
			private readonly string questKind;

			/// <summary>
			/// The quest's vikings leaving, or being held at home, and the time left, are looked at again every
			/// RecordInterval seconds, next at this Time.time
			/// </summary>
			private const float RecordInterval = 1f;
			private float nextRecordLook;

			/// <summary>
			/// How the job ended, for the test log, or null while it goes on
			/// </summary>
			private string ended;

			/// <summary>
			/// The loot it carried as it started, by name, while it's logged, or null
			/// </summary>
			private readonly Dictionary<string, int> carriedBefore;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="record">The quest, setting out</param>
			public QuestLootJob(VillageLife owner, QuestRecord record) : base(owner, null, true, false, false)
			{
				questId = record.Id;
				questKind = record.Kind.ToString();
				nextRecordLook = Time.time + RecordInterval;
				carriedBefore = ((TestLog.On || Player.m_debugMode) ? owner.LootCarried() : null);
			}

			/// <summary>
			/// Holds on to what no chest takes, rather than putting it down or carrying it out of the village first
			/// </summary>
			/// <returns>True</returns>
			protected override bool KeepsUnstored()
			{
				return(true);
			}

			/// <summary>
			/// Jogs to the chests and puts the loot in them, while there's time
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once there's nothing more to put away, no more time for it, or the quest isn't waiting for the
			/// viking to get ready</returns>
			public override bool Tick(float dt)
			{
				life.questLootSpent += dt;
				if (Time.time >= nextRecordLook)
				{
					nextRecordLook = Time.time + RecordInterval;
					QuestRecord record = VillageQuests.Read(life.village, questId);
					if (record == null || !record.Leaves || record.Going)
					{
						ended = "its quest left, was held back or was called off";
						return(true);
					}
					if (!life.MayPutLootAwayFirst(record))
					{
						ended = "out of time";
						return(true);
					}
				}
				life.Hurry();
				if (!base.Tick(dt))
				{
					return(false);
				}
				foreach (ItemDrop.ItemData item in life.humanoid.GetInventory().GetAllItems())
				{
					if (IsCarriedFor(item, CarryLoot))
					{
						life.questLootLeft.Add(item);
					}
				}
				ended = ((life.CarriedLoot() == null) ? "all of it put away" : "no chest took the rest");
				return(true);
			}

			/// <summary>
			/// Lets go of the job, counting how it ended and writing what it put away to the log
			/// </summary>
			public override void End()
			{
				base.End();
				if (carriedBefore == null)
				{
					return;
				}
				string how = (ended ?? "broken off by " + (life.stoppingFor ?? "something else"));
				TestLog.Count("Loot put away before packing for a quest, by how it ended", how);
				Dictionary<string, int> left = life.LootCarried();
				Dictionary<string, int> stored = new Dictionary<string, int>();
				foreach (KeyValuePair<string, int> item in carriedBefore)
				{
					int gone = item.Value - (left.TryGetValue(item.Key, out int still) ? still : 0);
					if (gone > 0)
					{
						stored[item.Key] = gone;
					}
				}
				Plugin.Log.LogInfo("Quest: " + life.LogName() + " put away " + ListLoot(stored) + " before packing for " + questKind + " - " + how + ", " + life.questLootSpent.ToString("F0") + "s spent on it, still carrying " + ListLoot(left));
			}
		}
	}
}
