using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How the Dvergr mages fight at a city (see PLAINS_CITIES.md's Raids) - never a clusterbomb at an enemy by the farms,
	/// whose fields and pens it would burn, a fireball there that hurts only what it hits, and Mistiles at an enemy 1 to 50
	/// meters away, which chase it over the gate and walls
	/// </summary>
	internal static class CityDvergr
	{
		/// <summary>
		/// The fire mage's attacks and its fireball's projectile, and the Mistile, by their prefab names
		/// </summary>
		internal const string ClusterbombItem = "DvergerStaffFire_clusterbomb";
		internal const string FireballProjectile = "DvergerStaffFire_fireball_projectile";
		internal const string MistileItem = "DvergerMistile";

		/// <summary>
		/// The start of every Dvergr mage's prefab name
		/// </summary>
		internal const string MagePrefix = "DvergerMage";

		/// <summary>
		/// How far past a farm's ground a clusterbomb's or fireball's fire would reach it, in meters
		/// </summary>
		internal const float FarmMargin = 8f;

		/// <summary>
		/// How far past the ground a city's building reaches a mage counts as at the city, in meters
		/// </summary>
		internal const float CityMargin = 50f;

		/// <summary>
		/// The nearest and farthest a mage casts a Mistile at, in meters
		/// </summary>
		internal const float MistileMin = 1f;
		internal const float MistileMax = 50f;

		/// <summary>
		/// Whether the Mistile's prefab has been looked for and not found, which is logged once
		/// </summary>
		private static bool mistileMissing;

		/// <summary>
		/// Checks whether a point is within FarmMargin of any farm of the cities this client has
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool NearFarms(Vector3 point)
		{
			foreach (CityMoat.Site site in CityMoat.Sites())
			{
				if (NearFarms(site.Plan, new Vector2(point.x - site.Origin.x, point.z - site.Origin.z)))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point in a city's coordinates is within FarmMargin of one of its farms
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool NearFarms(CityPlan plan, Vector2 point)
		{
			return(plan.Farms.Exists((CityFarms.Farm farm) => farm.Box.Grow(FarmMargin).Contains(point)));
		}

		/// <summary>
		/// Checks whether a point is at one of the cities this client has - within CityMargin of its ground
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool AtCity(Vector3 point)
		{
			foreach (CityMoat.Site site in CityMoat.Sites())
			{
				if (site.Plan.Site.Grow(CityMargin).Contains(new Vector2(point.x - site.Origin.x, point.z - site.Origin.z)))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a creature is one of the game's Dvergr mages
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it is</returns>
		internal static bool IsMage(Character character)
		{
			return(character != null && !character.IsPlayer() && character.GetFaction() == Character.Faction.Dverger && Utils.GetPrefabName(character.gameObject).StartsWith(MagePrefix));
		}

		/// <summary>
		/// Checks whether an item is an attack of a prefab
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="prefab">The prefab's name</param>
		/// <returns>True when it is</returns>
		internal static bool IsAttack(ItemDrop.ItemData item, string prefab)
		{
			return(item != null && item.m_dropPrefab != null && item.m_dropPrefab.name == prefab);
		}

		/// <summary>
		/// Gives a mage at a city its own Mistile, reaching MistileMin to MistileMax, once, or has the one it already
		/// casts, as a support mage or an Ashlands mage does, reach as far - with its own copy of the attack's shared data,
		/// so the game's other Dvergr keep theirs as they are
		/// </summary>
		/// <param name="mage">The mage</param>
		internal static void GiveMistile(Humanoid mage)
		{
			Inventory inventory = mage.GetInventory();
			if (inventory == null)
			{
				return;
			}
			ItemDrop.ItemData carried = inventory.GetAllItems().Find((ItemDrop.ItemData item) => IsAttack(item, MistileItem));
			if (carried != null)
			{
				if (carried.m_shared.m_aiAttackRange < MistileMax)
				{
					Reach(carried);
				}
				return;
			}
			if (mistileMissing)
			{
				return;
			}
			GameObject prefab = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(MistileItem) : null);
			ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
			if (drop == null)
			{
				mistileMissing = true;
				Plugin.Log.LogWarning("City: the Dvergr mages can't cast Mistiles, as " + MistileItem + " wasn't found");
				return;
			}
			ItemDrop.ItemData mistile = drop.m_itemData.Clone();
			mistile.m_dropPrefab = prefab;
			Reach(mistile);
			inventory.AddItem(mistile);
		}

		/// <summary>
		/// Has a Mistile reach MistileMin to MistileMax, with its own copy of the attack's shared data
		/// </summary>
		/// <param name="mistile">The Mistile</param>
		private static void Reach(ItemDrop.ItemData mistile)
		{
			mistile.m_shared = (ItemDrop.ItemData.SharedData)AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(mistile.m_shared, null);
			mistile.m_shared.m_aiAttackRange = MistileMax;
			mistile.m_shared.m_aiAttackRangeMin = MistileMin;
		}

		/// <summary>
		/// Strips a fireball that lands by a city's farms of its blast and the fire it leaves, so it hurts only what it
		/// hits
		/// </summary>
		/// <param name="fireball">The fireball's projectile</param>
		internal static void Defuse(Projectile fireball)
		{
			fireball.m_aoe = 0f;
			fireball.m_spawnOnHit = null;
			fireball.m_randomSpawnOnHit = new List<GameObject>();
		}
	}
}
