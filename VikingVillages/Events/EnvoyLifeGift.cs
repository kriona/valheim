using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The giver of a Dvergr envoy putting the envoy's gift in one of the village's chests itself, when none of the
	/// village's vikings is free to take it
	/// </summary>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// How long the giver waits for a chest with room for the gift when there's none, in seconds, since one may only
		/// be open for a moment
		/// </summary>
		private const float GiftChestWait = 10f;

		/// <summary>
		/// How near a chest the giver walks, in meters, and how long it reaches into it, in seconds
		/// </summary>
		private const float ChestReach = 1.5f;
		private const float ChestReachTime = 0.8f;

		/// <summary>
		/// The gift the giver puts in the village's chests, its stack how many are left of it, the chest it takes it to,
		/// when its reach into it ends, in Time.time seconds, or -1 on the way there, and the chests it couldn't get to
		/// </summary>
		private ItemDrop.ItemData gift;
		private Container giftChest;
		private float giftAt = -1f;
		private readonly HashSet<ZDOID> avoidedChests = new HashSet<ZDOID>();

		/// <summary>
		/// Checks whether a chest is free for the giver to put the gift in - loaded, and open to no one in any game, since
		/// what another game's player moves in it meanwhile would be lost
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when it is</returns>
		private static bool GiftChestFree(Container chest)
		{
			if (chest == null || chest.m_nview == null || !chest.m_nview.IsValid() || chest.IsInUse() || (InventoryGui.instance != null && InventoryGui.instance.m_currentContainer == chest))
			{
				return(false);
			}
			return(chest.m_nview.GetZDO().GetInt(ZDOVars.s_inUse) == 0 && !VillageLife.HeldByPlayer(chest));
		}

		/// <summary>
		/// Takes a chest over from whoever owns it, so it can change what's in it, with what's in it brought up to date
		/// </summary>
		/// <param name="chest">The chest</param>
		private static void TakeOverChest(Container chest)
		{
			if (!chest.m_nview.IsOwner())
			{
				chest.m_nview.ClaimOwnership();
			}
			// The game doesn't load a chest marked in use, so the mark is lifted while it loads (see VillageLife.OpenChest)
			bool inUse = chest.m_inUse;
			chest.m_inUse = false;
			chest.Load();
			chest.m_inUse = inUse;
		}

		/// <summary>
		/// Picks one of the gifts of the biome the envoy comes from at random (see Envoy.GiftsFrom), and how many
		/// </summary>
		/// <returns>The gift, its stack how many, or null when the game has no such item</returns>
		private ItemDrop.ItemData PickGift()
		{
			Envoy.Gift[] gifts = Envoy.GiftsFrom(FromAshlands());
			Envoy.Gift picked = gifts[Envoy.PickIndex(gifts.Length, Random.value)];
			ItemDrop.ItemData item = Envoy.GiftItem(picked);
			if (item == null)
			{
				Plugin.Log.LogWarning("The envoy's gift " + picked.Prefab + " isn't an item the game has");
				return(null);
			}
			item.m_stack = Random.Range(picked.Min, picked.Max + 1);
			return(item);
		}

		/// <summary>
		/// Hands the gift to the nearest of the village's vikings (see GiveNearest), or sets off for a chest with it when
		/// none is free (see RunGiftChest)
		/// </summary>
		private void GiveOrStore()
		{
			if (GiveNearest())
			{
				SetDoing(Doing.Choose);
				return;
			}
			gift = PickGift();
			giftChest = null;
			SetDoing(Doing.GiftChest);
		}

		/// <summary>
		/// Finds the chest the gift goes in, the one a viking would put it in (see VillageLife.FindChestFor), of those no
		/// one has open and that haven't failed to take it
		/// </summary>
		/// <returns>The chest, or null when none has room for any of it</returns>
		private Container FindGiftChest()
		{
			if (gift == null)
			{
				return(null);
			}
			return(VillageLife.FindChestFor(gift, VillageLife.VillageChests(village), transform.position, (Container chest) => GiftChestFree(chest) && !avoidedChests.Contains(chest.m_nview.GetZDO().m_uid)));
		}

		/// <summary>
		/// Takes the gift to a chest and puts it in, then what's left of it to the next, until it's all put away or no
		/// chest has had room for it for GiftChestWait. When it can't get to a chest, it puts it in from as near as it got
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunGiftChest(float dt)
		{
			if (!GiftChestFree(giftChest))
			{
				giftAt = -1f;
				giftChest = FindGiftChest();
				if (giftChest == null)
				{
					ai.StopMoving();
					if (gift == null || Time.time - doingSince > GiftChestWait)
					{
						GiveUpGift();
						SetDoing(Doing.Choose);
					}
					return;
				}
				doingSince = Time.time;
				walkFailed = false;
			}
			if (giftAt >= 0f)
			{
				ai.StopMoving();
				if (Time.time >= giftAt)
				{
					StoreGift(giftChest);
					giftChest.m_closeEffects.Create(giftChest.transform.position, giftChest.transform.rotation);
					giftChest = null;
					doingSince = Time.time;
					if (gift.m_stack <= 0)
					{
						SetDoing(Doing.Choose);
					}
				}
				return;
			}
			if (!Walk(dt, giftChest.transform.position, ChestReach))
			{
				return;
			}
			Face(giftChest.transform.position);
			VikingPoses.Interact(character);
			giftChest.m_openEffects.Create(giftChest.transform.position, giftChest.transform.rotation);
			giftAt = Time.time + ChestReachTime;
		}

		/// <summary>
		/// Puts the gift in the village's chests at once, wherever they are, for an envoy that left while no player was
		/// near
		/// </summary>
		private void StoreGiftAway()
		{
			gift = PickGift();
			for (Container chest = FindGiftChest(); chest != null; chest = FindGiftChest())
			{
				StoreGift(chest);
			}
			if (gift == null || gift.m_stack > 0)
			{
				GiveUpGift();
			}
		}

		/// <summary>
		/// Puts as much of the gift as a chest takes in it and notes that the gift is given, or leaves the chest alone from
		/// then on when it takes none
		/// </summary>
		/// <param name="chest">The chest</param>
		private void StoreGift(Container chest)
		{
			TakeOverChest(chest);
			int put = VillageLife.StoreGift(village, chest, gift);
			if (put <= 0)
			{
				avoidedChests.Add(chest.m_nview.GetZDO().m_uid);
				return;
			}
			gift.m_stack -= put;
			nview.GetZDO().Set(GiftDoneKey, true);
			Envoy.NoteGift(village, VisitId());
			Plugin.Log.LogInfo(LogName() + " put " + put + " " + gift.m_dropPrefab.name + " in a chest at " + Coords.Of(chest.transform.position) + " as the envoy's gift to " + VillageNames.Get(village) + ", with no one free to take it" + ((gift.m_stack > 0) ? " - " + gift.m_stack + " left" : "") + ShortOf(chest.transform.position));
		}

		/// <summary>
		/// Notes that the giver is done with the gift, with no chest having room for what's left of it
		/// </summary>
		private void GiveUpGift()
		{
			nview.GetZDO().Set(GiftDoneKey, true);
			if (gift != null)
			{
				Plugin.Log.LogInfo(LogName() + " found no one in " + VillageNames.Get(village) + " to hand the envoy's gift to, and no chest with room for " + gift.m_stack + " " + gift.m_dropPrefab.name);
			}
		}
	}
}
