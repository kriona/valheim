using UnityEngine;

namespace Kriona.Vikings
{
	/// <summary>
	/// Lighting a viking's way - the torch it burns and the circlet it swaps its helmet for in the dark - and the crown
	/// it wears by day in place of its helmet
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// Has a PC or dvergr viking pull out a torch when it's dark while it isn't fighting, or while it fights with
		/// a one-handed weapon and nothing in its other hand, and put it away otherwise - in its village from just before
		/// sunset until dawn while it's away from the fire and not resting, and elsewhere at night - and always by day
		/// </summary>
		/// <remarks>
		/// The torch goes in the hand beside a one-handed weapon, or in place of another weapon. When the viking spots an
		/// enemy its AI wields its weapon again, which puts the torch away for a shield or a weapon that takes both
		/// hands, and keeps it beside a one-handed weapon with no shield - so a viking woken to fight pulls one out
		/// beside a one-handed weapon too. It's a torch of its own, which burns down while it's held (see BurnTorch) - a
		/// viking with none goes without, and crafts another (see VillageLife.FindTorchWork). A viking with a dverger
		/// circlet of its own wears that in place of its helmet instead, and never pulls out a torch (see WearCirclet),
		/// and one with a Midsummer Crown wears it in place of its helmet while the circlet is off (see UpdateCrown)
		/// </remarks>
		public void UpdateTorch()
		{
			if (!IsLivingViking(humanoid) || ai == null || GearHeld())
			{
				return;
			}
			ItemDrop.ItemData torch = FindTorch();
			bool night = ((life != null && life.IsActive()) ? life.WantsTorch() : EnvMan.IsNight());
			ItemDrop.ItemData circlet = FindCirclet(null);
			if (circlet != null)
			{
				if (torch != null && humanoid.IsItemEquiped(torch))
				{
					humanoid.UnequipItem(torch, false);
					if (InDanger())
					{
						EquipWeapon();
					}
				}
				WearCirclet(circlet, night && !InDanger());
				UpdateCrown();
				return;
			}
			UpdateCrown();
			bool fighting = (ai.IsAlerted() || ai.GetTargetCreature() != null);
			ItemDrop.ItemData right = humanoid.m_rightItem;
			bool handFree = (right != null && right.m_shared.m_itemType == ItemDrop.ItemData.ItemType.OneHandedWeapon && humanoid.m_leftItem == null);
			if (night && (!fighting || handFree))
			{
				if (torch != null && !humanoid.IsItemEquiped(torch))
				{
					humanoid.EquipItem(torch, false);
				}
			}
			else if (!night && torch != null && humanoid.IsItemEquiped(torch))
			{
				humanoid.UnequipItem(torch, false);
				// With no danger the weapon stays sheathed on its back
				if (InDanger())
				{
					EquipWeapon();
				}
			}
		}

		/// <summary>
		/// Finds the viking's own torch that's burnt down the most, so it uses that one up first
		/// </summary>
		/// <returns>The torch, or null when it has none</returns>
		private ItemDrop.ItemData FindTorch()
		{
			ItemDrop.ItemData found = null;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch && !VikingItems.IsCarried(item) && (found == null || item.m_durability < found.m_durability))
				{
					found = item;
				}
			}
			return(found);
		}

		/// <summary>
		/// Checks whether an item is a dverger circlet, which a PC viking wears for light in place of a torch
		/// </summary>
		/// <param name="item">The item, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsCirclet(ItemDrop.ItemData item)
		{
			return(item != null && item.m_dropPrefab != null && item.m_dropPrefab.name == VikingGear.CircletPrefab);
		}

		/// <summary>
		/// Finds the viking's own dverger circlet - not one it carries for a chest - the one it wears when it has several
		/// </summary>
		/// <param name="except">A circlet to leave out, like one being weighed up, or null</param>
		/// <returns>The circlet, or null when it has none</returns>
		private ItemDrop.ItemData FindCirclet(ItemDrop.ItemData except)
		{
			if (IsCirclet(humanoid.m_helmetItem) && humanoid.m_helmetItem != except)
			{
				return(humanoid.m_helmetItem);
			}
			return(humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => item != except && IsCirclet(item) && !VikingItems.IsCarried(item) && !VikingItems.IsProp(item)));
		}

		/// <summary>
		/// Checks whether the viking has a dverger circlet of its own, which lights its way so it never needs a torch
		/// </summary>
		/// <returns>True when it has</returns>
		public bool HasCirclet()
		{
			return(FindCirclet(null) != null);
		}

		/// <summary>
		/// Checks whether an item is a Midsummer Crown, which a viking that has one wears in place of its helmet by day
		/// (see UpdateCrown)
		/// </summary>
		/// <param name="item">The item, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsCrown(ItemDrop.ItemData item)
		{
			return(item != null && item.m_dropPrefab != null && item.m_dropPrefab.name == VikingGear.CrownPrefab);
		}

		/// <summary>
		/// Checks whether an item is a Celebratory Cap, which a viking wears in place of its helmet while it celebrates
		/// (see UpdateCrown)
		/// </summary>
		/// <param name="item">The item, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsCap(ItemDrop.ItemData item)
		{
			return(item != null && item.m_dropPrefab != null && item.m_dropPrefab.name == VikingGear.CapPrefab);
		}

		/// <summary>
		/// Checks whether an item is worn on the head in place of the viking's helmet - its dverger circlet, its crown or
		/// its Celebratory Cap
		/// </summary>
		/// <param name="item">The item, or null</param>
		/// <returns>True when it is</returns>
		private static bool InPlaceOfHelmet(ItemDrop.ItemData item)
		{
			return(IsCirclet(item) || IsCrown(item) || IsCap(item));
		}

		/// <summary>
		/// Finds the viking's own piece of headgear of a kind - not one it carries for a chest - the one it wears first
		/// </summary>
		/// <param name="kind">Checks the kind</param>
		/// <returns>The piece, or null when it has none</returns>
		private ItemDrop.ItemData FindOwnHeadgear(System.Predicate<ItemDrop.ItemData> kind)
		{
			if (kind(humanoid.m_helmetItem))
			{
				return(humanoid.m_helmetItem);
			}
			return(humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => kind(item) && !VikingItems.IsCarried(item) && !VikingItems.IsProp(item)));
		}

		/// <summary>
		/// Finds what the viking wears in place of its helmet by day - its Celebratory Cap while it celebrates (see
		/// IVikingLife.WearsCelebrationCap), and otherwise its Midsummer Crown
		/// </summary>
		/// <returns>The cap or crown, or null when it wears neither now</returns>
		private ItemDrop.ItemData FindCrown()
		{
			ItemDrop.ItemData cap = ((life != null && life.IsActive() && life.WearsCelebrationCap()) ? FindOwnHeadgear(IsCap) : null);
			return(cap ?? FindOwnHeadgear(IsCrown));
		}

		/// <summary>
		/// Checks whether a viking with a crown wears its helmet in its place now - a PC viking in danger, since an NPC
		/// viking never fights
		/// </summary>
		/// <returns>True when it does</returns>
		private bool HelmetOverCrown()
		{
			return(!IsNPCViking(humanoid) && InDanger());
		}

		/// <summary>
		/// Has a viking with a Midsummer Crown of its own, or a Celebratory Cap while it celebrates, wear it in place of
		/// its helmet while its dverger circlet is off - by day, out of danger - and its helmet in a fight, a PC viking's
		/// (see HelmetOverCrown). A cap still on once it's done celebrating comes off for its crown or helmet
		/// </summary>
		private void UpdateCrown()
		{
			ItemDrop.ItemData crown = FindCrown();
			if (crown == null && IsCap(humanoid.m_helmetItem))
			{
				humanoid.UnequipItem(humanoid.m_helmetItem, false);
				ItemDrop.ItemData usual = OwnHelmet(null);
				if (usual != null)
				{
					humanoid.EquipItem(usual, false);
				}
				return;
			}
			if (crown == null || IsCirclet(humanoid.m_helmetItem))
			{
				return;
			}
			if (!HelmetOverCrown())
			{
				if (!humanoid.IsItemEquiped(crown))
				{
					humanoid.EquipItem(crown, false);
				}
				return;
			}
			if (!humanoid.IsItemEquiped(crown))
			{
				return;
			}
			humanoid.UnequipItem(crown, false);
			ItemDrop.ItemData helmet = OwnHelmet(null);
			if (helmet != null)
			{
				humanoid.EquipItem(helmet, false);
			}
		}

		/// <summary>
		/// Finds the helmet of its own with the most armor that the viking wears when its dverger circlet and crown are
		/// off - not one it carries for a chest
		/// </summary>
		/// <param name="except">A helmet to leave out, like one being weighed against it, or null</param>
		/// <returns>The helmet, or null when it has none</returns>
		private ItemDrop.ItemData OwnHelmet(ItemDrop.ItemData except)
		{
			ItemDrop.ItemData best = null;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (item == except || item.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Helmet || InPlaceOfHelmet(item) || VikingItems.IsCarried(item) || VikingItems.IsProp(item))
				{
					continue;
				}
				if (best == null || item.GetArmor() > best.GetArmor())
				{
					best = item;
				}
			}
			return(best);
		}

		/// <summary>
		/// Checks whether the viking puts an item on and takes it off as it needs light or a fight comes, rather than
		/// wearing whatever is best - its dverger circlet and crown, and any helmet while either is on in its place (see
		/// WearCirclet and UpdateCrown)
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it does</returns>
		public bool SwapsForLight(ItemDrop.ItemData item)
		{
			if (item == null)
			{
				return(false);
			}
			return(InPlaceOfHelmet(item) || (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Helmet && InPlaceOfHelmet(humanoid.m_helmetItem)));
		}

		/// <summary>
		/// Puts the viking's dverger circlet on in place of its helmet while it wants light, or takes it off and puts its
		/// helmet back on (see OwnHelmet) - or its crown, when it has one and isn't wearing its helmet for a fight (see
		/// UpdateCrown)
		/// </summary>
		/// <param name="circlet">The circlet</param>
		/// <param name="lit">True to wear the circlet</param>
		private void WearCirclet(ItemDrop.ItemData circlet, bool lit)
		{
			if (lit)
			{
				if (!humanoid.IsItemEquiped(circlet))
				{
					humanoid.EquipItem(circlet, false);
				}
				return;
			}
			if (!humanoid.IsItemEquiped(circlet))
			{
				return;
			}
			humanoid.UnequipItem(circlet, false);
			ItemDrop.ItemData crown = FindCrown();
			ItemDrop.ItemData helmet = ((crown != null && !HelmetOverCrown()) ? crown : OwnHelmet(null));
			if (helmet != null)
			{
				humanoid.EquipItem(helmet, false);
			}
		}

		/// <summary>
		/// Has a PC or dvergr viking wearing its dverger circlet, crown or Celebratory Cap put its helmet back on as soon
		/// as it's in danger, rather than at its next UpdateTorch
		/// </summary>
		private void UpdateCircletDanger()
		{
			if (!InPlaceOfHelmet(humanoid.m_helmetItem) || !IsLivingViking(humanoid) || ai == null || GearHeld() || !InDanger())
			{
				return;
			}
			if (IsCirclet(humanoid.m_helmetItem))
			{
				WearCirclet(humanoid.m_helmetItem, false);
			}
			UpdateCrown();
		}

		/// <summary>
		/// Burns down the torch a PC or dvergr viking holds the way a player's does, since the game only wears down
		/// a player's equipment - putting it away and dropping it from its inventory once it's burnt out
		/// </summary>
		private void BurnTorch()
		{
			if (!IsLivingViking(humanoid))
			{
				return;
			}
			ItemDrop.ItemData torch = ((humanoid.m_rightItem != null && humanoid.m_rightItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch) ? humanoid.m_rightItem : humanoid.m_leftItem);
			if (torch == null || torch.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Torch || !torch.m_shared.m_useDurability)
			{
				return;
			}
			humanoid.DrainEquipedItemDurability(torch, Time.deltaTime);
		}
	}
}
