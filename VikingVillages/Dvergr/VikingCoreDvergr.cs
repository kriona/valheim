using Kriona.Shared;
using UnityEngine;
using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// What only a dvergr viking's core does - its prefab, how it's rolled up, where it sheathes its weapon and the loot
	/// it drops
	/// </summary>
	/// <remarks>
	/// A dvergr viking is a viking the dvergr have hired, with a PC viking's body and gear but no village -
	/// it keeps to the dvergr's outposts and patrols, and fights, takes hits and drops loot the way a zombie viking of
	/// the world does
	/// </remarks>
	internal partial class VikingCore
	{
		/// <summary>
		/// The dvergr's own prefab, whose wandering a dvergr viking copies
		/// </summary>
		private const string DvergrSourcePrefab = "Dverger";

		/// <summary>
		/// The healing mead a dvergr viking starts out with
		/// </summary>
		private const string DvergrMead = "MeadHealthMajor";

		/// <summary>
		/// How often a dvergr viking looks whether it's inside a city's walls with no raid on, in seconds
		/// </summary>
		private const float DvergrCityCheck = 1f;

		/// <summary>
		/// The dvergr viking's prefab, once it's built
		/// </summary>
		private static GameObject dvergrPrefab;

		/// <summary>
		/// Whether the dvergr viking was inside a city's walls with no raid on when it last looked, and when it looks
		/// again, in Time.time seconds
		/// </summary>
		private bool dvergrInCalmCity;
		private float nextDvergrCityCheck;

		/// <summary>
		/// Adds the dvergr viking's prefab to a world's prefabs, building it the first time, with its vikings kept out of
		/// the world while the mod is turned off (see HiddenPrefabs)
		/// </summary>
		/// <param name="scene">The world's ZNetScene, as it wakes</param>
		public static void RegisterDvergr(ZNetScene scene)
		{
			if (dvergrPrefab == null)
			{
				dvergrPrefab = BuildPrefab<DvergrVikingBody, DvergrVikingAI>(scene, DvergrPrefabName, Character.Faction.Dverger, (GameObject viking, MonsterAI ai) => FinishDvergr(scene, viking, ai));
			}
			if (dvergrPrefab == null)
			{
				VikingMod.Log.LogWarning("Couldn't build the dvergr vikings - the Player or Draugr prefab is missing");
				return;
			}
			AddToScene(scene, dvergrPrefab);
			HiddenPrefabs.Hide(VikingMod.Guid, DvergrPrefabName);
		}

		/// <summary>
		/// Sets up what only a dvergr viking's prefab has - provoked like the dvergr, by a player hurting it or a dvergr
		/// near it, quiet, wandering around where it stands as far and as often as the dvergr do, and waving and moving
		/// its mouth as it talks the way a PC viking does (see VikingPoses)
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="viking">The prefab</param>
		/// <param name="ai">Its AI</param>
		private static void FinishDvergr(ZNetScene scene, GameObject viking, MonsterAI ai)
		{
			VikingPoses.AddTo(viking);
			ai.m_aggravatable = true;
			ai.m_idleSound = new EffectList();
			ai.m_alertedEffects = new EffectList();
			GameObject source = scene.GetPrefab(DvergrSourcePrefab);
			MonsterAI dvergrAI = ((source != null) ? source.GetComponent<MonsterAI>() : null);
			if (dvergrAI != null)
			{
				ai.m_randomMoveRange = dvergrAI.m_randomMoveRange;
				ai.m_randomMoveInterval = dvergrAI.m_randomMoveInterval;
			}
		}

		/// <summary>
		/// Rolls a new dvergr viking's look, health, skill, power and gear for the biome the dvergr hired it in - the
		/// Ashlands, or the Mistlands, where they hire most (see DvergrVikingSpawnRules.HomeIndex), or the biome of the
		/// envoy it came with (see Envoy.BiomeKey) - its gear all of that biome and fully repaired like a PC viking's,
		/// maybe silver-lined with Zombie Apocalypse (see VikingSilver.Arm), the trinket it prefers by them (see
		/// AdrenalineTrinkets.Give), with a dverger circlet for light, a wisp light against the mist in the Mistlands, a
		/// little of the biome's food it never eats (see VikingStartFood) and a healing mead for when it's badly hurt -
		/// and names it, with the looks its name comes with (see StyleAfterName)
		/// </summary>
		private void GenerateDvergr()
		{
			ZDO marks = nview.GetZDO();
			int index = (Envoy.Is(marks) ? Envoy.HomeIndex(marks.GetInt(Envoy.BiomeKey, -1)) : DvergrVikingSpawnRules.HomeIndex(VikingGear.IndexOf(WorldGenerator.instance.GetBiome(transform.position))));
			VikingData rolled = VikingGear.RollData(index);
			Arms arms = VikingGear.PCArms(index, false, Random.value);
			Inventory gear = VikingGear.RollLoadout(index, humanoid.GetLevel(), rolled, true, arms, true, true);
			VikingSilver.Arm(gear, index);
			AdrenalineTrinkets.Give(gear, rolled, index);
			gear.AddItem((VikingGear.PCCirclet(index, Random.value) ? VikingGear.CircletPrefab : TorchPrefab), 1, 1, 0, 0L, "", false);
			if (index == VikingGear.IndexOf(Heightmap.Biome.Mistlands))
			{
				VikingGear.AddWisp(gear);
			}
			// A little of the biome's food, which it never eats
			VikingStartFood.Pack(gear, VikingStartFood.FoodsFor(index), VikingStartFood.DvergrMin, VikingStartFood.DvergrMax);
			gear.AddItem(DvergrMead, 1, 1, 0, 0L, "", false);
			ZDO zdo = nview.GetZDO();
			VikingNames.GiveName(zdo, rolled, false);
			StyleAfterName(zdo, rolled);
			SaveGenerated(rolled, gear);
		}

		/// <summary>
		/// Has a dvergr viking pick up gear lying on the ground that's better than its own and take it up (see
		/// TakeUpGear), dropping what it replaces. It goes on fighting with the kind of weapon it had, so one with a sword
		/// that finds a better bow keeps the sword in hand
		/// </summary>
		/// <param name="drop">The gear, owned by this client</param>
		/// <returns>False when it has no room for it or no longer wants it</returns>
		internal bool PickUpGear(ItemDrop drop)
		{
			drop.Load();
			Inventory inventory = humanoid.GetInventory();
			ItemDrop.ItemData item = drop.m_itemData;
			if (item.m_dropPrefab == null)
			{
				item.m_dropPrefab = ObjectDB.instance.GetItemPrefab(Utils.GetPrefabName(drop.gameObject));
			}
			if (item.m_dropPrefab == null || !WouldTakeUp(item) || !inventory.CanAddItem(item))
			{
				return(false);
			}
			ItemDrop.ItemData main = MainWeaponItem();
			item = item.Clone();
			if (!inventory.AddItem(item))
			{
				return(false);
			}
			ZNetScene.instance.Destroy(drop.gameObject);
			TakeUpGear(item, out ItemDrop.ItemData replaced);
			if (replaced != null)
			{
				humanoid.UnequipItem(replaced, false);
				inventory.RemoveItem(replaced);
				ItemDrop.DropItem(replaced, replaced.m_stack, humanoid.GetCenterPoint() + transform.forward * 0.5f, transform.rotation);
			}
			if (main != null && main != replaced)
			{
				FollowWeapon(main);
			}
			EquipWeapon();
			SaveInventory();
			TestLog.Count("Dvergr Vikings took up gear", TestLog.ItemName(item));
			return(true);
		}

		/// <summary>
		/// Has a dvergr viking drink a healing mead when it's badly hurt (see VikingMeads.DrinkIfHurt)
		/// </summary>
		internal void DrinkIfHurt()
		{
			if (VikingMeads.DrinkIfHurt(humanoid, "by a Dvergr Viking"))
			{
				SaveInventory();
			}
		}

		/// <summary>
		/// Has a dvergr viking with no danger near sheathe its weapon and shield inside a city's walls while no raid is on
		/// there, the way the city's PC vikings do, and keep them drawn anywhere else - looking every DvergrCityCheck
		/// seconds
		/// </summary>
		/// <param name="sheathes">Whether it sheathes them</param>
		partial void DvergrSheathes(ref bool sheathes)
		{
			if (Time.time >= nextDvergrCityCheck)
			{
				nextDvergrCityCheck = Time.time + DvergrCityCheck;
				Village city = CityBounds.CityAround(transform.position);
				dvergrInCalmCity = (city != null && !VillageRaids.On(city));
			}
			sheathes = dvergrInCalmCity;
		}

		/// <summary>
		/// Drops a dvergr viking's coins, more for each star, and each piece of its gear by the config's
		/// DvergrGearDropChance, up to its DvergrGearDropMax, as a zombie viking of the world's drop - but no remains,
		/// since it's a living viking - and a PC or NPC Dvergr's gear by the same chance, whose coins and remains are the
		/// game's Dvergr's (see AddDvergrDrops)
		/// </summary>
		partial void DropLoot()
		{
			if (IsVillageDvergr(humanoid))
			{
				DropWornGear(Plugin.DvergrGearDropChance.Value, Plugin.DvergrGearDropMax.Value);
			}
			else if (IsDvergrViking(humanoid))
			{
				DropWorldLoot(Plugin.DvergrGearDropChance.Value, Plugin.DvergrGearDropMax.Value, false);
			}
		}
	}
}
