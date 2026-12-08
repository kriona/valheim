using System.Globalization;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Puts the item a city building's blueprint shows on each of its item stands, saved by PlanBuild after the stand's
	/// rotation as "Item:variant:quality:orientation", like "Bread:0:1:0"
	/// </summary>
	internal static class CityItemStands
	{
		/// <summary>
		/// An item stand's item, as its blueprint saves it
		/// </summary>
		internal struct Shown
		{
			public string Item;
			public int Variant;
			public int Quality;
			public int Orientation;
		}

		/// <summary>
		/// Reads the item an item stand's blueprint line saves, its variant, quality and orientation defaulting to the
		/// first variant, quality 1 and the first orientation when left out or unreadable
		/// </summary>
		/// <param name="text">The text after the stand's rotation, without its quotes</param>
		/// <param name="shown">Set to the item</param>
		/// <returns>False when the text names no item</returns>
		internal static bool Read(string text, out Shown shown)
		{
			string[] fields = (text ?? "").Split(':');
			shown = new Shown { Item = fields[0].Trim(), Variant = 0, Quality = 1, Orientation = 0 };
			if (shown.Item.Length == 0)
			{
				return(false);
			}
			shown.Variant = Number(fields, 1, 0);
			shown.Quality = Mathf.Max(1, Number(fields, 2, 1));
			shown.Orientation = Number(fields, 3, 0);
			return(true);
		}

		/// <summary>
		/// Reads a whole number from one of the fields of a stand's blueprint text
		/// </summary>
		/// <param name="fields">The fields</param>
		/// <param name="index">Which field</param>
		/// <param name="fallback">The number when it's missing or can't be read</param>
		/// <returns>The number</returns>
		internal static int Number(string[] fields, int index, int fallback)
		{
			return(((fields.Length > index && int.TryParse(fields[index].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)) ? value : fallback));
		}

		/// <summary>
		/// Puts an item on a newly built item stand the way the game's ItemStand.UpdateAttach does when a player hangs
		/// one - its item's hash, variant, quality and orientation, and the item itself for the stand to drop - which the
		/// stand shows the next time it updates its look
		/// </summary>
		/// <param name="stand">The item stand</param>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="text">The text its blueprint line saves after its rotation</param>
		/// <returns>False when the text names no item the game has</returns>
		internal static bool Attach(ItemStand stand, ZDO zdo, string text)
		{
			if (stand == null || zdo == null || ObjectDB.instance == null || !Read(text, out Shown shown))
			{
				return(false);
			}
			GameObject prefab = ObjectDB.instance.GetItemPrefab(shown.Item);
			ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
			if (drop == null)
			{
				Plugin.Log.LogWarning("City: an item stand's blueprint names " + shown.Item + ", which the game has no item for");
				return(false);
			}
			ItemDrop.ItemData item = drop.m_itemData.Clone();
			item.m_dropPrefab = prefab;
			item.m_stack = 1;
			item.m_variant = shown.Variant;
			item.m_quality = shown.Quality;
			item.m_durability = item.GetMaxDurability();
			zdo.Set(ZDOVars.s_item, prefab.name.GetStableHashCode());
			zdo.Set(ZDOVars.s_variant, shown.Variant);
			zdo.Set(ZDOVars.s_quality, shown.Quality);
			zdo.Set(ZDOVars.s_type, shown.Orientation);
			ItemDrop.SaveToZDO(item, zdo);
			return(true);
		}
	}
}
