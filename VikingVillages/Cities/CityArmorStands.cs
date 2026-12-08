using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Puts the gear a city building's blueprint shows on each of its armor stands, in the pose it shows, saved by
	/// PlanBuild after the stand's rotation as "pose:slots:Item:variant:Item:variant:...", an empty slot's item left
	/// blank, like "2:2:CapeLinen:0::0:" - with any linen cape in the city's colors (see CityColors.CapeStyle)
	/// </summary>
	internal static class CityArmorStands
	{
		/// <summary>
		/// One slot's gear, as its blueprint saves it - an empty item for an empty slot
		/// </summary>
		internal struct Slot
		{
			public string Item;
			public int Variant;
		}

		/// <summary>
		/// An armor stand's pose and gear, as its blueprint saves them
		/// </summary>
		internal struct Dressed
		{
			public int Pose;
			public Slot[] Slots;
		}

		/// <summary>
		/// Reads the pose and gear an armor stand's blueprint line saves, a pose or variant that can't be read taken as 0,
		/// and only as many slots as the text has an item and variant for
		/// </summary>
		/// <param name="text">The text after the stand's rotation, without its quotes</param>
		/// <param name="dressed">Set to the pose and gear</param>
		/// <returns>False when the text has no pose and number of slots</returns>
		internal static bool Read(string text, out Dressed dressed)
		{
			string[] fields = (text ?? "").Split(':');
			dressed = new Dressed { Pose = 0, Slots = new Slot[0] };
			if (fields.Length < 2 || fields[0].Trim().Length == 0)
			{
				return(false);
			}
			dressed.Pose = CityItemStands.Number(fields, 0, 0);
			int count = Mathf.Clamp(CityItemStands.Number(fields, 1, 0), 0, (fields.Length - 2) / 2);
			dressed.Slots = new Slot[count];
			for (int i = 0; i < count; i++)
			{
				dressed.Slots[i] = new Slot { Item = fields[i * 2 + 2].Trim(), Variant = CityItemStands.Number(fields, i * 2 + 3, 0) };
			}
			return(true);
		}

		/// <summary>
		/// Turns every linen cape among an armor stand's gear to the style of the city's colors, picked by a number of
		/// the stand's own, so a scheme of two colors dresses about half its stands in each
		/// </summary>
		/// <param name="dressed">The stand's pose and gear, changed in place</param>
		/// <param name="scheme">The city's color scheme</param>
		/// <param name="seed">A number of the stand's own</param>
		internal static void InColors(Dressed dressed, CityColors.Scheme scheme, int seed)
		{
			for (int i = 0; i < dressed.Slots.Length; i++)
			{
				if (string.Equals(dressed.Slots[i].Item, CityColors.CapePrefab, System.StringComparison.OrdinalIgnoreCase))
				{
					dressed.Slots[i].Variant = CityColors.CapeStyle(scheme, seed);
				}
			}
		}

		/// <summary>
		/// Dresses a newly built armor stand the way the game's ArmorStand.UpdateAttach does when a player puts gear on
		/// it - each slot's item's hash and variant, and the item itself for the stand to drop - and sets its pose,
		/// with any linen cape in the city's colors
		/// </summary>
		/// <param name="stand">The armor stand</param>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="text">The text its blueprint line saves after its rotation</param>
		/// <param name="scheme">The city's color scheme</param>
		/// <returns>False when the text has no pose and number of slots</returns>
		internal static bool Dress(ArmorStand stand, ZDO zdo, string text, CityColors.Scheme scheme)
		{
			if (stand == null || zdo == null || ObjectDB.instance == null || !Read(text, out Dressed dressed))
			{
				return(false);
			}
			InColors(dressed, scheme, (int)zdo.m_uid.ID);
			int slots = Mathf.Min(dressed.Slots.Length, stand.m_slots.Count);
			for (int i = 0; i < slots; i++)
			{
				Slot slot = dressed.Slots[i];
				if (slot.Item.Length == 0)
				{
					continue;
				}
				GameObject prefab = ObjectDB.instance.GetItemPrefab(slot.Item);
				ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
				if (drop == null)
				{
					Plugin.Log.LogWarning("City: an armor stand's blueprint names " + slot.Item + ", which the game has no item for");
					continue;
				}
				ItemDrop.ItemData item = drop.m_itemData.Clone();
				item.m_dropPrefab = prefab;
				item.m_stack = 1;
				item.m_variant = slot.Variant;
				item.m_durability = item.GetMaxDurability();
				zdo.Set((i + "_item").GetStableHashCode(), prefab.name.GetStableHashCode());
				zdo.Set((i + "_variant").GetStableHashCode(), slot.Variant);
				ItemDrop.SaveToZDO(item, zdo, i);
			}
			zdo.Set(ZDOVars.s_pose, dressed.Pose);
			stand.SetPose(dressed.Pose, false);
			stand.UpdateVisual();
			return(true);
		}
	}
}
