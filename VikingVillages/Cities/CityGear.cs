using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The gear a city viking's profession comes with as it's rolled up (see CITIES.md's Gear) - a dverger circlet for
	/// every PC viking and the Jarl in place of a torch, no light at all for the other NPC vikings, who never have a
	/// circlet in a village either (see WantsCirclet), the Jarl's Midsummer
	/// Crown, a strength belt for the Merchant and the Smith, wider pockets for the Merchant, harvester clothes for the
	/// Farmers and no one else, and an axe of their own for the Woodcutters
	/// </summary>
	internal static class CityGear
	{
		/// <summary>
		/// The light a viking carries for the night
		/// </summary>
		internal enum Light
		{
			Torch,
			Circlet,
			None
		}

		/// <summary>
		/// The Jarl's crown, worn by day
		/// </summary>
		internal const string CrownPrefab = VikingGear.CrownPrefab;

		/// <summary>
		/// Works out the light a viking carries - its city profession's, or what was rolled for it when it has none. An NPC
		/// viking other than a city's Jarl never has a circlet (see WantsCirclet), carrying a torch in a village and no
		/// light at all in a city
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <param name="rolledCirclet">Whether a circlet was rolled for it rather than a torch</param>
		/// <returns>The light</returns>
		internal static Light LightFor(CityProfessions.Profession profession, bool npc, bool rolledCirclet)
		{
			if (!WantsCirclet(npc, profession))
			{
				return((profession == CityProfessions.Profession.None) ? Light.Torch : Light.None);
			}
			if (profession == CityProfessions.Profession.None)
			{
				return(rolledCirclet ? Light.Circlet : Light.Torch);
			}
			return(Light.Circlet);
		}

		/// <summary>
		/// Checks whether a viking ever has a dverger circlet - every PC viking, and of the NPC vikings only a city's Jarl -
		/// so it's bought, handed out and taken up only for them
		/// </summary>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <param name="profession">Its city profession, or None outside a city</param>
		/// <returns>True when it does</returns>
		internal static bool WantsCirclet(bool npc, CityProfessions.Profession profession)
		{
			return(!npc || profession == CityProfessions.Profession.Jarl);
		}

		/// <summary>
		/// Checks whether a PC viking may be a mage (see VikingGear.PCMage) - in a city only one who fights for a living, of
		/// the Watch, the Hunters and the Adventurers
		/// </summary>
		/// <param name="profession">Its city profession, or None outside a city</param>
		/// <returns>True when it may</returns>
		internal static bool MayBeMage(CityProfessions.Profession profession)
		{
			return(profession == CityProfessions.Profession.None || profession == CityProfessions.Profession.Watch || profession == CityProfessions.Profession.Hunter || profession == CityProfessions.Profession.Adventurer);
		}

		/// <summary>
		/// Works out whether a viking has a strength belt - always for the Merchant and the Smith, and otherwise as rolled
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <param name="rolled">Whether one was rolled for it</param>
		/// <returns>True when it has one</returns>
		internal static bool BeltFor(CityProfessions.Profession profession, bool rolled)
		{
			return(rolled || profession == CityProfessions.Profession.Merchant || profession == CityProfessions.Profession.Smith);
		}

		/// <summary>
		/// Works out a viking's inventory rows - at least wider pockets for the Merchant, and otherwise as rolled
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <param name="rolled">The rows rolled for it</param>
		/// <returns>Its rows</returns>
		internal static int RowsFor(CityProfessions.Profession profession, int rolled)
		{
			return((profession == CityProfessions.Profession.Merchant && rolled < VikingUpgrades.WiderRows) ? VikingUpgrades.WiderRows : rolled);
		}

		/// <summary>
		/// Turns a roll for an NPC viking's chest piece into one that picks harvester clothes for a Farmer and anything
		/// else for the rest of a city's NPC vikings - left as it is for a viking that isn't a city's
		/// </summary>
		/// <param name="chests">The chest pieces of its biome (see NPCVikings.OutfitsFor)</param>
		/// <param name="profession">Its profession</param>
		/// <param name="roll">The roll, from 0 to 1</param>
		/// <returns>The roll to pick its chest piece by</returns>
		internal static float ChestRoll(string[] chests, CityProfessions.Profession profession, float roll)
		{
			if (profession == CityProfessions.Profession.None || chests.Length == 0)
			{
				return(roll);
			}
			bool farmer = (profession == CityProfessions.Profession.Farmer);
			List<int> allowed = new List<int>();
			for (int i = 0; i < chests.Length; i++)
			{
				bool harvest = (chests[i] == NPCVikings.HarvestTunic || chests[i] == NPCVikings.HarvestDress);
				if (harvest == farmer)
				{
					allowed.Add(i);
				}
			}
			if (allowed.Count == 0)
			{
				return(roll);
			}
			int picked = allowed[UnityEngine.Mathf.Min((int)(roll * allowed.Count), allowed.Count - 1)];
			return((picked + 0.5f) / chests.Length);
		}

		/// <summary>
		/// The axe a Woodcutter starts with (see AddAxe)
		/// </summary>
		internal const string WoodcutterAxePrefab = "AxeBlackMetal";

		/// <summary>
		/// Checks whether a profession keeps an axe of its own on it all the time, rather than taking one from the chests
		/// for each quest - the Woodcutters
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>True when it does</returns>
		internal static bool KeepsAxe(CityProfessions.Profession profession)
		{
			return(profession == CityProfessions.Profession.Woodcutter);
		}

		/// <summary>
		/// Checks whether an item chops trees - a weapon with chop damage, not held for show
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it does</returns>
		internal static bool Chops(ItemDrop.ItemData item)
		{
			return(item != null && item.IsWeapon() && item.m_shared.m_damages.m_chop > 0f && !VikingItems.IsProp(item));
		}

		/// <summary>
		/// Gives a new viking whose profession keeps an axe (see KeepsAxe) one of its own, unless it was rolled something
		/// that chops already
		/// </summary>
		/// <param name="gear">Its inventory</param>
		/// <param name="profession">Its profession</param>
		internal static void AddAxe(Inventory gear, CityProfessions.Profession profession)
		{
			if (!KeepsAxe(profession) || gear.GetAllItems().Exists(Chops))
			{
				return;
			}
			gear.AddItem(WoodcutterAxePrefab, 1, 1, 0, 0L, "", false);
		}

		/// <summary>
		/// Dresses a new city viking in a linen cape of its city's colors (see CityColors.CapeStyle), in place of any cape
		/// it was rolled - nothing for a viking that isn't a city's
		/// </summary>
		/// <param name="gear">Its inventory</param>
		/// <param name="profession">Its profession</param>
		/// <param name="farm">Its village's farm</param>
		/// <param name="seed">A number of its own</param>
		internal static void AddCape(Inventory gear, CityProfessions.Profession profession, UnityEngine.Vector3 farm, int seed)
		{
			Village city = ((profession != CityProfessions.Profession.None) ? Village.ForFarm(farm) : null);
			if (city == null || !city.IsCity())
			{
				return;
			}
			foreach (ItemDrop.ItemData item in new List<ItemDrop.ItemData>(gear.GetAllItems()))
			{
				if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shoulder)
				{
					gear.RemoveItem(item);
				}
			}
			ItemDrop.ItemData cape = gear.AddItem(CityColors.CapePrefab, 1, 1, CityColors.CapeStyle(CityColors.Of(city.Zdo), seed), 0L, "", false);
			if (cape != null)
			{
				cape.m_equipped = true;
			}
		}

		/// <summary>
		/// Checks whether a city viking keeps the cape it wears in its city's colors, rather than taking up another
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <param name="worn">The cape it wears, or null</param>
		/// <returns>True when it keeps it</returns>
		internal static bool KeepsCape(CityProfessions.Profession profession, ItemDrop.ItemData worn)
		{
			return(profession != CityProfessions.Profession.None && worn != null && worn.m_dropPrefab != null && worn.m_dropPrefab.name == CityColors.CapePrefab);
		}

		/// <summary>
		/// Checks whether a piece of gear is a cape for a city viking, who gets a new one only at the Weaver Shop (see
		/// VillageLife.FindCapeBackWork), so it's never the city's goal or taken from a chest as better gear
		/// </summary>
		/// <param name="profession">The viking's profession</param>
		/// <param name="type">The piece's type</param>
		/// <returns>True when it is</returns>
		internal static bool FromWeaver(CityProfessions.Profession profession, ItemDrop.ItemData.ItemType type)
		{
			return(profession != CityProfessions.Profession.None && type == ItemDrop.ItemData.ItemType.Shoulder);
		}

		/// <summary>
		/// Gives a new viking its light and, for the Jarl, its crown, worn in place of any helmet or hat it was rolled
		/// </summary>
		/// <param name="gear">Its inventory</param>
		/// <param name="light">Its light</param>
		/// <param name="profession">Its profession</param>
		/// <param name="torchPrefab">The torch's prefab</param>
		internal static void AddLight(Inventory gear, Light light, CityProfessions.Profession profession, string torchPrefab)
		{
			if (light != Light.None)
			{
				gear.AddItem((light == Light.Circlet) ? VikingGear.CircletPrefab : torchPrefab, 1, 1, 0, 0L, "", false);
			}
			if (profession != CityProfessions.Profession.Jarl)
			{
				return;
			}
			foreach (ItemDrop.ItemData item in gear.GetAllItems())
			{
				if (item.m_equipped && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Helmet)
				{
					item.m_equipped = false;
				}
			}
			ItemDrop.ItemData crown = gear.AddItem(CrownPrefab, 1, 1, 0, 0L, "", false);
			if (crown != null)
			{
				crown.m_equipped = true;
			}
		}
	}
}
