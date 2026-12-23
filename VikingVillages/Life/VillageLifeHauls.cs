using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a village's vikings are carrying to its chests, so the room for it is left to them - with room for 30 onions
	/// and a viking on its way with 30, another leaves the onions lying about, and the ripe ones in the fields, until
	/// there's room for more. It only decides what's picked up - what a viking already carries it always puts away
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What was last seen on its way to a village's chests, by prefab name - in all, and with each viking - and when,
		/// by Time.time
		/// </summary>
		private class HaulLook
		{
			public float At;
			public Dictionary<string, int> Total = new Dictionary<string, int>();
			public Dictionary<VillageLife, Dictionary<string, int>> With = new Dictionary<VillageLife, Dictionary<string, int>>();
		}

		/// <summary>
		/// What was last seen on its way to each village's chests, by its generator's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, HaulLook> haulLooks = new Dictionary<ZDOID, HaulLook>();

		/// <summary>
		/// Works out how many of an item a viking tending the fields carries to the chests - its loot of it, less what the
		/// spots it's about to plant take past what it carries to plant with
		/// </summary>
		/// <param name="loot">How many it carries as loot</param>
		/// <param name="craft">How many it carries to plant with</param>
		/// <param name="toPlant">How many the spots it's about to plant take</param>
		/// <returns>How many, never less than none</returns>
		internal static int BoundForChests(int loot, int craft, int toPlant)
		{
			return(Mathf.Max(0, loot - Mathf.Max(0, toPlant - craft)));
		}

		/// <summary>
		/// Counts how many of an item the village's other vikings are carrying to its chests
		/// </summary>
		/// <param name="name">The item's prefab name, or null</param>
		/// <returns>How many</returns>
		private int LootWithOthers(string name)
		{
			if (village == null || name == null)
			{
				return(0);
			}
			HaulLook look = LookAtHauls(village);
			int own = (look.With.TryGetValue(this, out Dictionary<string, int> haul) ? CountOf(haul, name) : 0);
			return(CountOf(look.Total, name) - own);
		}

		/// <summary>
		/// Counts how many of an item all of a village's vikings are carrying to its chests
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="name">The item's prefab name, or null</param>
		/// <returns>How many</returns>
		private static int LootOnTheWay(Village village, string name)
		{
			return((name != null) ? CountOf(LookAtHauls(village).Total, name) : 0);
		}

		/// <summary>
		/// Looks at what a village's loaded vikings are carrying to its chests, or gets what was seen in the last
		/// CarrierLookInterval seconds, with what each has picked up or put away since (see NoteHaul)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>What was seen</returns>
		private static HaulLook LookAtHauls(Village village)
		{
			if (haulLooks.TryGetValue(village.Zdo.m_uid, out HaulLook known) && Time.time - known.At < CarrierLookInterval)
			{
				return(known);
			}
			long start = PerfLog.Start();
			HaulLook look = new HaulLook { At = Time.time };
			foreach (VillageLife life in All)
			{
				if (life == null || life.nview == null || !life.nview.IsValid() || life.humanoid == null || life.humanoid.IsDead())
				{
					continue;
				}
				Village home = Village.Of(life.nview.GetZDO());
				if (home != null && home.Zdo.m_uid == village.Zdo.m_uid)
				{
					AddHaul(look, life, HaulOf(life, village));
				}
			}
			haulLooks[village.Zdo.m_uid] = look;
			PerfLog.End(PerfLog.FindGroup, "look at what's on its way to the chests", start);
			return(look);
		}

		/// <summary>
		/// Notes what a viking is carrying to the chests in what was seen of its village
		/// </summary>
		/// <param name="look">What was seen, with nothing noted for the viking</param>
		/// <param name="life">The viking</param>
		/// <param name="haul">What it carries, by prefab name, or null for nothing</param>
		private static void AddHaul(HaulLook look, VillageLife life, Dictionary<string, int> haul)
		{
			if (haul == null || haul.Count == 0)
			{
				return;
			}
			look.With[life] = haul;
			foreach (KeyValuePair<string, int> entry in haul)
			{
				look.Total[entry.Key] = CountOf(look.Total, entry.Key) + entry.Value;
			}
		}

		/// <summary>
		/// Counts again what the viking is carrying to the chests as it picks loot up, puts it away or puts it down, so
		/// the others know at once - without looking at what the rest of the village carries
		/// </summary>
		private void NoteHaul()
		{
			if (village == null || !haulLooks.TryGetValue(village.Zdo.m_uid, out HaulLook look))
			{
				return;
			}
			if (look.With.TryGetValue(this, out Dictionary<string, int> before))
			{
				foreach (KeyValuePair<string, int> entry in before)
				{
					look.Total[entry.Key] = CountOf(look.Total, entry.Key) - entry.Value;
				}
				look.With.Remove(this);
			}
			AddHaul(look, this, HaulOf(this, village));
		}

		/// <summary>
		/// Counts what a viking is carrying to its village's chests - its loot, but not what its job takes elsewhere (see
		/// Job.TakesElsewhere), the arrows a city's Smith holds on to (see HoldsCityArrows), what a viking tending the
		/// fields is about to plant (see BoundForChests), or anything while it's away on the road. For a viking another
		/// game runs, it's the loot it would hand over, from its saved inventory (see StockOf)
		/// </summary>
		/// <param name="life">The viking</param>
		/// <param name="village">Its village</param>
		/// <returns>How many of each item, by prefab name, or null for nothing</returns>
		private static Dictionary<string, int> HaulOf(VillageLife life, Village village)
		{
			if (life.Travelling())
			{
				return(null);
			}
			if (!life.nview.IsOwner())
			{
				CarriedStock stock = StockOf(life, village);
				return((stock != null) ? stock.Loot : null);
			}
			Dictionary<string, int> haul = null;
			foreach (ItemDrop.ItemData item in life.humanoid.GetInventory().GetAllItems())
			{
				if (item.m_dropPrefab == null || !IsCarriedFor(item, CarryLoot) || life.HoldsCityArrows(item) || (life.job != null && life.job.TakesElsewhere(item)))
				{
					continue;
				}
				haul = (haul ?? new Dictionary<string, int>());
				string name = PrefabNames.Of(item.m_dropPrefab);
				haul[name] = CountOf(haul, name) + item.m_stack;
			}
			if (haul != null && life.job is FarmJob farm)
			{
				foreach (KeyValuePair<string, int> entry in farm.StillPlants())
				{
					if (haul.TryGetValue(entry.Key, out int loot))
					{
						haul[entry.Key] = BoundForChests(loot, life.CarriedCraft(entry.Key), entry.Value);
					}
				}
			}
			return(haul);
		}
	}
}
