using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What the test log (see TestLog) watches of a viking keeping its gear repaired - each piece it repairs, a piece
	/// left worn below GearWornShare for LogWornTooLong, and what kept it from being repaired, also told when a piece
	/// breaks (see LogBrokenGear)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How long a piece of the viking's gear can stay worn below GearWornShare before the log calls it left worn, in
		/// seconds
		/// </summary>
		private const float LogWornTooLong = 300f;

		/// <summary>
		/// When each piece of the viking's gear was first seen worn below GearWornShare, by Time.time, and the pieces the
		/// log has called left worn
		/// </summary>
		private Dictionary<ItemDrop.ItemData, float> logWornSince = new Dictionary<ItemDrop.ItemData, float>();
		private HashSet<ItemDrop.ItemData> logWornTold = new HashSet<ItemDrop.ItemData>();

		/// <summary>
		/// When the viking last repaired a piece of its gear, by Time.time, or below 0 when it hasn't
		/// </summary>
		private float logRepairedAt = -1f;

		/// <summary>
		/// Forgets which pieces of the viking's gear were worn, as a run starts
		/// </summary>
		private void LogResetGear()
		{
			logWornSince = new Dictionary<ItemDrop.ItemData, float>();
			logWornTold = new HashSet<ItemDrop.ItemData>();
		}

		/// <summary>
		/// Notes the viking's gear worn below GearWornShare, and writes a piece left worn that long for LogWornTooLong,
		/// with what kept it from being repaired - leaving out the cultivator and scythe of a viking tending the fields,
		/// which it works on with until the next swing would take one under its reserve (see RepairsBeforeSwing)
		/// </summary>
		private void LogWornGear()
		{
			Dictionary<ItemDrop.ItemData, float> worn = new Dictionary<ItemDrop.ItemData, float>();
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				float max = item.GetMaxDurability();
				if (!KeepsRepaired(item) || max <= 0f || item.m_durability >= max * GearWornShare)
				{
					continue;
				}
				if (job is FarmJob && IsFarmTool(item) && !RepairsBeforeSwing(item))
				{
					continue;
				}
				float since = (logWornSince.TryGetValue(item, out float known) ? known : Time.time);
				worn[item] = since;
				if (Time.time - since < LogWornTooLong || logWornTold.Contains(item))
				{
					continue;
				}
				logWornTold.Add(item);
				string why = GearRepairWhy(item, out GearRepairRules.Block block);
				TestLog.Count("Troubles", "gear left worn");
				TestLog.Count("Gear left worn, by why", GearRepairRules.Name(block));
				Plugin.Log.LogWarning("Worn: " + LogName() + " has had its " + Localization.instance.Localize(item.m_shared.m_name) + " below " + Mathf.RoundToInt(GearWornShare * 100f) + "% for " + (Time.time - since).ToString("F0") + "s, now " + Mathf.RoundToInt(item.m_durability / max * 100f) + "% - " + why + LogLastRepair() + " - " + LogDoing());
			}
			logWornTold.RemoveWhere((ItemDrop.ItemData item) => !worn.ContainsKey(item));
			logWornSince = worn;
		}

		/// <summary>
		/// Describes how long a piece of the viking's gear has been worn below GearWornShare, and when it last repaired
		/// anything, for the line about the piece breaking
		/// </summary>
		/// <param name="item">The piece</param>
		/// <returns>The description, starting with a comma</returns>
		private string LogWornFor(ItemDrop.ItemData item)
		{
			string worn = (logWornSince.TryGetValue(item, out float since) ? ", below " + Mathf.RoundToInt(GearWornShare * 100f) + "% for " + (Time.time - since).ToString("F0") + "s of this run" : "");
			return(worn + LogLastRepair());
		}

		/// <summary>
		/// Describes when the viking last repaired a piece of its gear
		/// </summary>
		/// <returns>The description, starting with a comma</returns>
		private string LogLastRepair()
		{
			return((logRepairedAt >= 0f) ? ", last repaired gear " + (Time.time - logRepairedAt).ToString("F0") + "s ago" : ", hasn't repaired gear since it loaded");
		}

		/// <summary>
		/// Writes the viking repairing a piece of its gear, and counts it, before it's repaired
		/// </summary>
		/// <param name="item">The piece, still worn</param>
		/// <param name="bench">The station it's repaired at</param>
		internal void LogGearRepaired(ItemDrop.ItemData item, CraftingStation bench)
		{
			logRepairedAt = Time.time;
			logWornSince.Remove(item);
			logWornTold.Remove(item);
			TestLog.Count("Work done", "gear repaired");
			float max = item.GetMaxDurability();
			string share = ((max > 0f) ? Mathf.RoundToInt(item.m_durability / max * 100f) + "%" : "?");
			Plugin.Log.LogInfo("Repair: " + LogName() + " repaired its " + Localization.instance.Localize(item.m_shared.m_name) + " from " + share + " at the " + Utils.GetPrefabName(bench.gameObject) + " at " + Coords.Of(bench.transform.position, "F1"));
		}

		/// <summary>
		/// Works out what keeps the viking from repairing a piece of its gear - the piece itself, the station its recipe
		/// names, or the village's station of that kind that comes nearest to repairing it (see GearRepairRules)
		/// </summary>
		/// <param name="item">The piece</param>
		/// <param name="block">What keeps it</param>
		/// <returns>A description of it for the log</returns>
		private string GearRepairWhy(ItemDrop.ItemData item, out GearRepairRules.Block block)
		{
			Recipe recipe = ((ObjectDB.instance != null) ? ObjectDB.instance.GetRecipe(item) : null);
			bool hasRecipe = (recipe != null && (recipe.m_repairStation != null || recipe.m_craftingStation != null));
			CraftingStation needed = (hasRecipe ? StationTheyUse(recipe, RepairBiome(village)) : null);
			int prefab = ((needed != null) ? needed.gameObject.name.GetStableHashCode() : 0);
			CraftingStation best = null;
			GearRepairRules.Block bestBlock = GearRepairRules.Block.NoStation;
			if (needed != null && village != null)
			{
				foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
				{
					if (instance.Key.GetPrefab() != prefab || instance.Value == null || !village.OwnsPiece(instance.Value.transform.position))
					{
						continue;
					}
					CraftingStation bench = instance.Value.GetComponent<CraftingStation>();
					if (bench == null)
					{
						continue;
					}
					GearRepairRules.Block stationBlock = StationBlock(item, bench, instance.Key.m_uid, recipe.m_minStationLevel);
					if (best == null || GearRepairRules.Nearer(bestBlock, stationBlock) != bestBlock)
					{
						best = bench;
						bestBlock = stationBlock;
					}
				}
			}
			block = GearRepairRules.ForPiece(item.m_shared.m_canBeReparied, hasRecipe, needed != null, best != null);
			if (block == GearRepairRules.Block.None)
			{
				block = bestBlock;
			}
			string text = GearRepairRules.Name(block);
			if (block == GearRepairRules.Block.OtherStation)
			{
				CraftingStation other = ((recipe.m_repairStation != null) ? recipe.m_repairStation : recipe.m_craftingStation);
				text += " (" + other.gameObject.name + ")";
			}
			else if (needed != null)
			{
				string station = needed.gameObject.name + " level " + recipe.m_minStationLevel;
				text += ((best != null) ? " - " + station + " needed, the village's at " + Coords.Of(best.transform.position, "F1") + " is level " + best.GetLevel() : " - " + station + " needed");
			}
			return(text);
		}

		/// <summary>
		/// Works out what keeps one of the village's stations from repairing a piece of the viking's gear - where it
		/// stands, then the station itself
		/// </summary>
		/// <param name="item">The piece</param>
		/// <param name="bench">The station</param>
		/// <param name="id">Its ZDO</param>
		/// <param name="level">The station level the piece's recipe needs</param>
		/// <returns>What keeps it, or None when it could repair the piece now</returns>
		private GearRepairRules.Block StationBlock(ItemDrop.ItemData item, CraftingStation bench, ZDOID id, int level)
		{
			Vector3 at = bench.transform.position;
			bool repairsAt = RepairStationRules.RepairsAt(RepairPlace(at, CityHomes.Places(village)), IsFarmTool(item));
			GearRepairRules.Block place = GearRepairRules.ForPlace(repairsAt, CityReaches(at), PastGatesTonight(at));
			if (place != GearRepairRules.Block.None)
			{
				return(place);
			}
			bool roofed = true;
			if (bench.m_craftRequireRoof && bench.m_roofCheckPoint != null)
			{
				Cover.GetCoverForPoint(bench.m_roofCheckPoint.position, out float cover, out bool underRoof);
				roofed = (underRoof && cover >= StationMinCover);
			}
			bool lit = (!bench.m_craftRequireFire || bench.m_haveFire);
			return(GearRepairRules.ForStation(Mathf.Min(bench.GetLevel(), 4) >= level, roofed, lit, Avoided(id)));
		}

		/// <summary>
		/// Describes for the log why no station repairs a tool (see FindRepairStation) - the station its recipe names and
		/// the level it needs, and each of the village's loaded stations of that kind with its level and what keeps it
		/// from repairing the tool (see StationBlock)
		/// </summary>
		/// <param name="item">The tool</param>
		/// <returns>The description</returns>
		internal string RepairMissWhy(ItemDrop.ItemData item)
		{
			Recipe recipe = RepairRecipe(item);
			if (recipe == null)
			{
				return("it can't be repaired, or its recipe names no station");
			}
			string needed = ((recipe.m_repairStation != null) ? recipe.m_repairStation.gameObject.name : null);
			if (recipe.m_craftingStation != null && (recipe.m_repairStation == null || recipe.m_craftingStation.m_name != recipe.m_repairStation.m_name))
			{
				needed = ((needed != null) ? needed + " or " : "") + recipe.m_craftingStation.gameObject.name;
			}
			List<string> seen = new List<string>();
			foreach (CraftingStation bench in CraftingStation.m_allStations)
			{
				ZNetView view = ((bench != null) ? bench.m_nview : null);
				ZDO zdo = ((view != null && view.IsValid()) ? view.GetZDO() : null);
				if (zdo == null || System.Array.IndexOf(RepairStationHashes, zdo.GetPrefab()) < 0 || !RecipeStation(recipe, bench) || village == null || !village.OwnsPiece(bench.transform.position))
				{
					continue;
				}
				GearRepairRules.Block block = StationBlock(item, bench, zdo.m_uid, recipe.m_minStationLevel);
				seen.Add(GearRepairRules.StationSeen(Utils.GetPrefabName(bench.gameObject), Coords.Of(bench.transform.position, "F1"), bench.GetLevel(), block));
			}
			return(GearRepairRules.StationMiss(needed, recipe.m_minStationLevel, seen));
		}
	}
}
