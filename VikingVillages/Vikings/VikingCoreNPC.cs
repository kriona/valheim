using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;
using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// What only an NPC viking's core does - its prefab, how it's rolled up: a peaceful villager's clothes, knife and
	/// skills in place of a PC viking's armor and weapons
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// The NPC viking's prefab, once it's built
		/// </summary>
		private static GameObject npcPrefab;

		/// <summary>
		/// Adds the NPC viking's prefab to a world's prefabs, building it the first time - set up the same way as a PC
		/// viking's (see FinishPC) - with its vikings kept out of the world while the mod is turned off (see HiddenPrefabs)
		/// </summary>
		/// <param name="scene">The world's ZNetScene, as it wakes</param>
		public static void RegisterNPC(ZNetScene scene)
		{
			if (npcPrefab == null)
			{
				npcPrefab = BuildPrefab<NPCVikingBody, NPCVikingAI>(scene, NPCPrefabName, Character.Faction.Dverger, FinishPC);
			}
			if (npcPrefab == null)
			{
				VikingMod.Log.LogWarning("Couldn't build the NPC vikings - the Player or Draugr prefab is missing");
				return;
			}
			AddToScene(scene, npcPrefab);
			HiddenPrefabs.Hide(VikingMod.Guid, NPCPrefabName);
		}

		/// <summary>
		/// Rolls a new NPC viking's look, health and skills for its village's biome the way a PC viking's are (see
		/// Generate) - but with none of the skills it would fight with, a little in its fists and knife and more in
		/// Farming, Cooking, Crafting and Fishing, or a city's in its profession's work (see NPCVikings.Skill) - dressed in its biome's clothes and cape (see NPCVikings.Outfit),
		/// with its biome's knife (see NPCVikings.KnifeFor) and no other weapon or shield, a hammer by a PC viking's odds
		/// (see VikingHammers.Give), and with a torch or dverger circlet, a wisp light in the Mistlands, a strength belt and
		/// pockets by the same odds as a PC viking's - or a city's with its profession's gear (see CityGear) - fed and
		/// carrying food like a PC viking (see VikingStartFood), and
		/// names it, with the looks its name comes with. A merchant is of the biome it comes from, with a name no viking of
		/// the village it visits has, the way a traveler is named (see Merchant)
		/// </summary>
		private void GenerateNPC()
		{
			bool traveler = Traveler.Is(nview.GetZDO());
			int home = (traveler ? Mathf.Clamp(nview.GetZDO().GetInt(Traveler.OriginKey, 0), 0, VikingGear.Biomes.Length - 1) : VillageCooking.BiomeAt(VillageFarm()));
			// One spawned with vv_spawnviking is of the biome it was spawned for
			int index = VikingSpawnCommand.BiomeFor(nview.GetZDO(), home);
			VikingData rolled = VikingGear.RollData(index);
			int model = VikingNames.PresetModel(nview.GetZDO());
			if (model >= 0 && model != rolled.Model)
			{
				VikingGear.SetModel(rolled, model);
			}
			CityProfessions.Profession profession = CityProfessions.OwnOf(nview.GetZDO());
			float unarmed = Random.Range(NPCVikings.FightSkillMin, NPCVikings.FightSkillMax);
			float knives = Random.Range(NPCVikings.FightSkillMin, NPCVikings.FightSkillMax);
			foreach (int skill in new List<int>(rolled.Skills.Keys))
			{
				rolled.Skills[skill] = NPCVikings.Skill((Skills.SkillType)skill, rolled.Skills[skill], unarmed, knives, profession);
			}
			// A city's NPC viking comes with its profession's gear (see CityGear)
			rolled.Height = CityGear.RowsFor(profession, VikingUpgrades.PCRows(index, Random.value));
			Inventory gear = new Inventory(ZombiePrefabName, null, rolled.Width, rolled.Height);
			float chestRoll = CityGear.ChestRoll(NPCVikings.OutfitsFor(index).Chests, profession, Random.value);
			foreach (string piece in NPCVikings.Outfit(index, chestRoll, Random.value, Random.value, Random.value))
			{
				VikingGear.AddWorn(gear, piece);
			}
			// Its knife of its biome, for slaughtering livestock and for a fight it can't get away from
			ItemDrop.ItemData knife = VikingGear.MakeItem(NPCVikings.KnifeFor(index), 1, 1);
			if (knife != null && gear.AddItem(knife))
			{
				rolled.WeaponSlot = knife.m_gridPos;
			}
			// Its hammer by the same odds as a PC viking's
			VikingHammers.Give(nview.GetZDO(), gear, index, Random.value);
			// A Baker's Serving Tray, to set out feasts with
			ItemDrop.ItemData tray = (CityFeasts.KeepsTray(profession) ? VikingGear.MakeItem(CityFeasts.TrayPrefab, 1, 1) : null);
			if (tray != null)
			{
				gear.AddItem(tray);
			}
			CityGear.AddLight(gear, CityGear.LightFor(profession, true, VikingGear.PCCirclet(index, Random.value)), profession, TorchPrefab);
			CityGear.AddCape(gear, profession, VillageFarm(), nview.GetZDO().m_uid.GetHashCode());
			if (VikingGear.PCWisp(index))
			{
				VikingGear.AddWisp(gear);
			}
			if (CityGear.BeltFor(profession, VikingUpgrades.PCBelt(index, Random.value)))
			{
				ItemDrop.ItemData belt = gear.AddItem(VikingUpgrades.BeltPrefab, 1, 1, 0, 0L, "", false);
				if (belt != null && !VikingGear.PCWisp(index))
				{
					belt.m_equipped = true;
				}
			}
			ZDO zdo = nview.GetZDO();
			Traveler.AddHook(zdo, gear);
			VikingStartFood.Give(zdo, gear, index, VikingStartFood.CarriedMin, VikingStartFood.CarriedMax);
			if (traveler)
			{
				VikingNames.GiveTravelerName(zdo, rolled, Traveler.HostOf(zdo));
			}
			else
			{
				VikingNames.GiveName(zdo, rolled, false);
			}
			StyleAfterName(zdo, rolled);
			SaveGenerated(rolled, gear);
			if (TestLog.On)
			{
				Plugin.Log.LogInfo("New NPC viking: " + TestLog.Name(humanoid) + ", rolled up for the " + VikingGear.Biomes[index].Biome);
			}
		}
	}
}
