using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The tombstones PC and NPC vikings leave when they die (see VikingCore.DropGrave), whose things the vikings take as
	/// if they lay on the ground where the tombstone stands - found, wanted, claimed and picked up the way the loot code
	/// goes about items on the ground, with the tombstone's object standing for each of them
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Something lying for the vikings to pick up - an item on the ground, or a thing in a viking's tombstone
		/// </summary>
		internal struct Lying
		{
			/// <summary>
			/// The item's object, or the tombstone's
			/// </summary>
			public ZNetView View;

			/// <summary>
			/// The item on the ground, or null for a thing in a tombstone
			/// </summary>
			public ItemDrop Drop;

			/// <summary>
			/// The item's data, or the thing in the tombstone
			/// </summary>
			public ItemDrop.ItemData Item;
		}

		/// <summary>
		/// The loaded vikings' tombstones (see ListLoaded)
		/// </summary>
		/// <returns>The tombstones, some of which may have been emptied or destroyed since they were listed</returns>
		private static List<Container> LoadedGraves()
		{
			ListLoaded();
			return(loadedGraves);
		}

		/// <summary>
		/// Goes through the loaded items on the ground and the things in the loaded vikings' tombstones, each as it lies
		/// </summary>
		/// <returns>Each item, leaving out those destroyed since they were listed (see ListLoaded)</returns>
		private static IEnumerable<Lying> LoadedLying()
		{
			foreach (ItemDrop drop in LoadedDrops())
			{
				ZNetView view = ((drop != null) ? drop.m_nview : null);
				if (view != null && view.IsValid())
				{
					yield return(new Lying { View = view, Drop = drop, Item = drop.m_itemData });
				}
			}
			foreach (Container grave in LoadedGraves())
			{
				ZNetView view = ((grave != null) ? grave.m_nview : null);
				if (view == null || !view.IsValid())
				{
					continue;
				}
				foreach (ItemDrop.ItemData item in GraveThings(grave))
				{
					yield return(new Lying { View = view, Item = item });
				}
			}
		}

		/// <summary>
		/// How much farther than a reach something may have been noted to lie and still be looked at (see MayLieWithin),
		/// in meters - more than a viking pulls an item in one update (see PullItem)
		/// </summary>
		internal const float SpotSlack = 1f;

		/// <summary>
		/// Where each of loadedDrops and loadedGraves lies, in the same order, and when that was noted, in Time.time
		/// seconds, or -1 before it has been (see NoteSpots)
		/// </summary>
		private static readonly List<Vector3> dropSpots = new List<Vector3>();
		private static readonly List<Vector3> graveSpots = new List<Vector3>();
		private static float spotsNotedAt = -1f;

		/// <summary>
		/// Notes where the loaded items on the ground and vikings' tombstones lie, once for all the vikings updated at the
		/// same time, so each viking looking for what lies near it doesn't ask every object where it is
		/// </summary>
		private static void NoteSpots()
		{
			if (spotsNotedAt == Time.time)
			{
				return;
			}
			List<ItemDrop> drops = LoadedDrops();
			List<Container> graves = LoadedGraves();
			spotsNotedAt = Time.time;
			dropSpots.Clear();
			graveSpots.Clear();
			// One destroyed since it was listed keeps its place in the order, and is left out as it's looked at
			foreach (ItemDrop drop in drops)
			{
				dropSpots.Add((drop != null) ? drop.transform.position : Vector3.zero);
			}
			foreach (Container grave in graves)
			{
				graveSpots.Add((grave != null) ? grave.transform.position : Vector3.zero);
			}
		}

		/// <summary>
		/// Goes through what lies near a point, like LoadedLying, passing over what was noted to lie farther off (see
		/// NoteSpots) - some of it may lie up to SpotSlack past the reach, so the caller checks how far off each is
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="reach">How far from the point, in meters</param>
		/// <returns>Each item, leaving out those destroyed since they were listed (see ListLoaded)</returns>
		private static IEnumerable<Lying> LoadedLyingNear(Vector3 point, float reach)
		{
			NoteSpots();
			for (int i = 0; i < dropSpots.Count; i++)
			{
				if (!MayLieWithin(dropSpots[i], point, reach))
				{
					continue;
				}
				ItemDrop drop = loadedDrops[i];
				ZNetView view = ((drop != null) ? drop.m_nview : null);
				if (view != null && view.IsValid())
				{
					yield return(new Lying { View = view, Drop = drop, Item = drop.m_itemData });
				}
			}
			for (int i = 0; i < graveSpots.Count; i++)
			{
				if (!MayLieWithin(graveSpots[i], point, reach))
				{
					continue;
				}
				Container grave = loadedGraves[i];
				ZNetView view = ((grave != null) ? grave.m_nview : null);
				if (view == null || !view.IsValid())
				{
					continue;
				}
				foreach (ItemDrop.ItemData item in GraveThings(grave))
				{
					yield return(new Lying { View = view, Item = item });
				}
			}
		}

		/// <summary>
		/// Checks whether something may lie within reach of a point, going by where it was noted to lie, give or take
		/// SpotSlack
		/// </summary>
		/// <param name="spot">Where it was noted to lie</param>
		/// <param name="point">The point</param>
		/// <param name="reach">The reach, in meters</param>
		/// <returns>False when it lies too far off</returns>
		internal static bool MayLieWithin(Vector3 spot, Vector3 point, float reach)
		{
			float farthest = reach + SpotSlack;
			return((spot - point).sqrMagnitude <= farthest * farthest);
		}

		/// <summary>
		/// Gets the data of something lying, giving an item on the ground its prefab the way ItemOf does
		/// </summary>
		/// <param name="lying">The item</param>
		/// <returns>The data, or null for an item the game doesn't know</returns>
		private static ItemDrop.ItemData ItemOf(Lying lying)
		{
			return((lying.Drop != null) ? ItemOf(lying.Drop) : lying.Item);
		}

		/// <summary>
		/// Checks whether an object is a viking's tombstone
		/// </summary>
		/// <param name="view">The object</param>
		/// <returns>True when it is</returns>
		private static bool IsGrave(ZNetView view)
		{
			return(view != null && view.IsValid() && view.GetZDO().GetBool(VikingCore.GraveKey) && view.GetComponent<TombStone>() != null);
		}

		/// <summary>
		/// How long a viking leaves a tombstone in the water under a deck alone when it can't get to it, in seconds -
		/// longer than AvoidTime, since it stays out of reach until it drifts out or the deck is gone, and a viking can
		/// drown trying
		/// </summary>
		private const float DeckGraveAvoidTime = 300f;

		/// <summary>
		/// How far below and above the water's surface a deck over a tombstone is looked for, in meters, and how wide the
		/// look is from its middle
		/// </summary>
		private const float DeckGraveBelow = 2f;
		private const float DeckGraveAbove = 3f;
		private const float DeckGraveWidth = 0.3f;

		/// <summary>
		/// Checks whether an object is a viking's tombstone floating or lying in the water under something built, like a
		/// dock or its stairs - not under a ship, which sails off
		/// </summary>
		/// <param name="view">The object</param>
		/// <returns>True when it is</returns>
		private static bool GraveUnderDeck(ZNetView view)
		{
			if (!IsGrave(view) || ZoneSystem.instance == null)
			{
				return(false);
			}
			Vector3 lying = view.transform.position;
			float water = ZoneSystem.instance.m_waterLevel;
			if (lying.y > water + SwimSurface || ZoneSystem.instance.GetGroundHeight(lying) >= water)
			{
				return(false);
			}
			EnsureOverheadMask();
			Vector3 from = new Vector3(lying.x, water - DeckGraveBelow, lying.z);
			foreach (RaycastHit hit in Physics.SphereCastAll(from, DeckGraveWidth, Vector3.up, DeckGraveBelow + DeckGraveAbove, overheadMask, QueryTriggerInteraction.Ignore))
			{
				// What the look starts inside of, like a pole, is given as hit at the world's origin, below the tombstone
				if (hit.point.y > lying.y && hit.collider.GetComponentInParent<WearNTear>() != null && hit.collider.GetComponentInParent<Ship>() == null)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Gets a viking's tombstone's chest
		/// </summary>
		/// <param name="view">The object</param>
		/// <returns>The chest, or null when the object isn't a viking's tombstone</returns>
		private static Container GraveOf(ZNetView view)
		{
			return(IsGrave(view) ? view.GetComponent<Container>() : null);
		}

		/// <summary>
		/// Lists the things in a viking's tombstone that would lie on the ground - those the game knows - for counting
		/// what lies in a village
		/// </summary>
		/// <param name="grave">The tombstone's chest</param>
		/// <returns>The things, in a list of their own so the tombstone can be taken from as it's gone through</returns>
		private static List<ItemDrop.ItemData> GraveContents(Container grave)
		{
			List<ItemDrop.ItemData> things = new List<ItemDrop.ItemData>();
			foreach (ItemDrop.ItemData item in grave.GetInventory().GetAllItems())
			{
				if (item.m_shared != null && item.m_dropPrefab != null)
				{
					things.Add(item);
				}
			}
			return(things);
		}

		/// <summary>
		/// Lists the things in a viking's tombstone that would be loot on the ground (see GraveContents), leaving out
		/// fish, which the vikings leave lying
		/// </summary>
		/// <param name="grave">The tombstone's chest</param>
		/// <returns>The things, in a list of their own so the tombstone can be taken from as it's gone through</returns>
		private static List<ItemDrop.ItemData> GraveThings(Container grave)
		{
			return(GraveContents(grave).FindAll((ItemDrop.ItemData item) => item.m_dropPrefab.GetComponent<Fish>() == null));
		}

		/// <summary>
		/// Checks whether a player has a viking's tombstone open, which keeps the vikings from taking from it - no
		/// viking ever opens one
		/// </summary>
		/// <param name="grave">The tombstone's chest</param>
		/// <returns>True when one has</returns>
		private static bool GraveOpen(Container grave)
		{
			return(grave.IsInUse() || grave.m_nview.GetZDO().GetInt(ZDOVars.s_inUse) != 0);
		}

		/// <summary>
		/// Checks whether a viking's tombstone holds loot the viking puts away, the way IsLoot checks an item on the
		/// ground the game dropped - at rest, standing for DropSettle since its viking died, with something in it, and no
		/// player looking in
		/// </summary>
		/// <param name="view">The tombstone</param>
		/// <returns>True when it does</returns>
		private static bool IsGraveLoot(ZNetView view)
		{
			Container grave = GraveOf(view);
			if (grave == null || GraveOpen(grave) || GraveThings(grave).Count == 0)
			{
				return(false);
			}
			Rigidbody body = grave.GetComponent<Rigidbody>();
			if (body != null && !body.isKinematic && body.linearVelocity.sqrMagnitude > LootRestSpeed * LootRestSpeed)
			{
				return(false);
			}
			return(VikingGraves.Standing(view) >= DropSettle);
		}

		/// <summary>
		/// Checks whether a viking's tombstone holds loot the viking picks up the way IsKillDrop checks an item on the
		/// ground - something in it, and no player looking in, however long it has stood there
		/// </summary>
		/// <param name="view">The tombstone</param>
		/// <returns>True when it does</returns>
		private static bool IsGraveKillDrop(ZNetView view)
		{
			Container grave = GraveOf(view);
			return(grave != null && !GraveOpen(grave) && GraveThings(grave).Count > 0);
		}

		/// <summary>
		/// Makes a viking's tombstone this client's to take from, the way the vikings take a chest over - left alone while
		/// a player has it open - loading what another game changed in it
		/// </summary>
		/// <param name="view">The tombstone</param>
		/// <returns>True when this client owns it</returns>
		private static bool OwnGrave(ZNetView view)
		{
			Container grave = GraveOf(view);
			if (grave == null || GraveOpen(grave))
			{
				return(false);
			}
			if (!view.IsOwner())
			{
				view.ClaimOwnership();
			}
			grave.Load();
			return(true);
		}

		/// <summary>
		/// Finds the thing to take from a viking's tombstone this client owns - the one asked for while it's still in
		/// there (see SameThing), or else the first the viking has room to carry
		/// </summary>
		/// <param name="grave">The tombstone's chest</param>
		/// <param name="wanted">The thing the viking picked, or null for any</param>
		/// <returns>The thing as the tombstone holds it now, which may be another object than the one asked for, or null
		/// when it's gone or there's none</returns>
		private ItemDrop.ItemData GraveThing(Container grave, ItemDrop.ItemData wanted)
		{
			List<ItemDrop.ItemData> things = GraveThings(grave);
			if (wanted != null)
			{
				return(things.Find((ItemDrop.ItemData item) => SameThing(item, wanted)));
			}
			return(things.Find((ItemDrop.ItemData item) => CarryRoom(item, CarryLoot) > 0));
		}

		/// <summary>
		/// Checks whether two items are the same thing in a tombstone - the same kind of item in the same slot, however
		/// many are left of it. The game makes every item of a chest anew each time it loads the chest, which it does
		/// whenever the chest's ZDO has changed, as a tombstone's does all the time while it bobs in the water
		/// </summary>
		/// <param name="a">One item</param>
		/// <param name="b">The other</param>
		/// <returns>True when they are</returns>
		internal static bool SameThing(ItemDrop.ItemData a, ItemDrop.ItemData b)
		{
			return(a.m_gridPos == b.m_gridPos && a.m_shared.m_name == b.m_shared.m_name && a.m_quality == b.m_quality && a.m_variant == b.m_variant && a.m_worldLevel == b.m_worldLevel);
		}
	}
}
