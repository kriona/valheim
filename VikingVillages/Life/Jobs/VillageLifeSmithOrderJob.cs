using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Smith crafting, upgrading and lining gear for the Vikings who ask (see CityOrders) - the order is kept
	/// on the Smith's ZDO, written by the Smith, and by the Viking asking only as they hand it over, when this client
	/// runs both
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What the Smith carries a piece of an order as, so it's neither worn nor put away in a chest
		/// </summary>
		private const string CarryOrder = "order";

		/// <summary>
		/// How near the Smith or the Viking it's for a viking has to get to hand a piece over, in meters, how far off it
		/// runs, and how long it tries to get there before giving up, in seconds
		/// </summary>
		private const float OrderReach = 2.5f;
		private const float OrderRunFrom = 10f;
		private const float OrderWalkMost = 120f;

		/// <summary>
		/// Seconds between the Smith's looks at its order, and when it next looks, in Time.time seconds
		/// </summary>
		private const float OrderCheckInterval = 10f;
		private float nextOrderCheck;

		/// <summary>
		/// Finds work on a city's order for its Smith (see CityOrders) - bringing a finished piece back to the Viking it's
		/// for, or putting it away in a chest when they've died or gone; in its work time, crafting, upgrading or lining
		/// the piece once they've asked; and with no order, taking one (see TakeOrder) - a weapon for a PC Viking missing
		/// one, or else the city's goal once the city has everything its piece takes
		/// </summary>
		/// <returns>The job, or null when there's nothing to do on an order now</returns>
		private Job FindSmithOrderWork()
		{
			if (village == null || !village.IsCity() || Time.time < nextOrderCheck || CityProfessions.Of(nview.GetZDO()) != CityProfessions.Profession.Smith)
			{
				return(null);
			}
			nextOrderCheck = Time.time + OrderCheckInterval;
			ZDO zdo = nview.GetZDO();
			CityOrders.State state = (CityOrders.State)zdo.GetInt(CityOrders.StateKey);
			CityOrders.Kind kind = (CityOrders.Kind)zdo.GetInt(CityOrders.KindKey);
			string prefab = zdo.GetString(CityOrders.PrefabKey, "");
			int quality = zdo.GetInt(CityOrders.QualityKey, 1);
			Character asker = OrderAsker(zdo);
			float waited = (NetTime.Now() - zdo.GetLong(CityOrders.SinceKey)) / (float)System.TimeSpan.TicksPerSecond;
			bool working = (CityActivity() == CitySchedule.Activity.Work);
			ItemDrop.ItemData piece = humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => IsCarriedFor(item, CarryOrder));
			switch (state)
			{
				case CityOrders.State.None:
					if (piece != null)
					{
						ToChest(piece, "it had no order for it");
					}
					return(working ? TakeOrder() : null);
				case CityOrders.State.Asking:
					if (asker == null || asker.IsDead() || CityOrders.TimedOut(state, waited))
					{
						EndOrder("its Viking didn't come to ask");
					}
					return(null);
				case CityOrders.State.Working:
					if (piece != null && OrderDone(kind, piece, prefab, quality))
					{
						SetOrderState(CityOrders.State.Delivering);
						return(DeliverOrder(asker, piece));
					}
					if (CityOrders.TimedOut(state, waited))
					{
						if (piece != null)
						{
							Plugin.Log.LogInfo("City: " + LogName() + " couldn't finish the order for " + prefab + " in time, so it brings it back");
							SetOrderState(CityOrders.State.Delivering);
							return(DeliverOrder(asker, piece));
						}
						EndOrder("it couldn't finish it in time");
						return(null);
					}
					return(working ? WorkOnOrder(kind, prefab, piece) : null);
				case CityOrders.State.Delivering:
					if (piece == null)
					{
						EndOrder("it has nothing to bring back");
						return(null);
					}
					return(DeliverOrder(asker, piece));
				default:
					return(null);
			}
		}

		/// <summary>
		/// Takes an order - first a weapon for a PC Viking missing one (see SidearmAskerFor), then the city's goal, when
		/// it's gear for a Viking and the city has everything it takes, for the PC Viking with the weakest gear who wants
		/// it (see OrderAskerFor)
		/// </summary>
		/// <returns>Always null, as the Smith waits for the Viking to come and ask</returns>
		private Job TakeOrder()
		{
			CityOrders.Kind kind = CityOrders.Kind.Sidearm;
			int quality = 1;
			Character asker = SidearmAskerFor(out string prefab);
			if (asker == null)
			{
				kind = CityOrders.OfGoal(village.Zdo.GetString(GoalKey, ""), village.Zdo.GetInt(GoalQualityKey, 1), out prefab);
				quality = village.Zdo.GetInt(GoalQualityKey, 1);
				PlanStep step = CurrentGoalStep(village);
				if (kind == CityOrders.Kind.None || step == null || step.Kind != StepKind.Ready)
				{
					return(null);
				}
				asker = OrderAskerFor(kind, prefab, quality);
			}
			if (asker == null)
			{
				return(null);
			}
			ZDO zdo = nview.GetZDO();
			zdo.Set(CityOrders.KindKey, (int)kind);
			zdo.Set(CityOrders.PrefabKey, prefab);
			zdo.Set(CityOrders.QualityKey, quality);
			zdo.Set(CityOrders.AskerKey, asker.m_nview.GetZDO().m_uid);
			SetOrderState(CityOrders.State.Asking);
			Plugin.Log.LogInfo("City: " + LogName() + " takes the order for " + kind + " " + prefab + " at quality " + quality + " for " + asker.GetHoverName());
			TestLog.Count("Smith orders taken", kind.ToString());
			return(null);
		}

		/// <summary>
		/// Finds a PC Viking of the city, run by this client, missing one of the two weapons every viking carries, and
		/// the weapon the Smith crafts them the way they would for themselves (see FindSidearmWork) - a crude bow for one
		/// with no bow, or for one with no melee weapon a flint axe while the chests hold flint, a stone axe while they
		/// hold stone, or else a club - when the city's stations and chests can make it
		/// </summary>
		/// <param name="prefab">Set to the weapon's prefab name, or null</param>
		/// <returns>The Viking, or null when none is missing a weapon the city can make</returns>
		private Character SidearmAskerFor(out string prefab)
		{
			prefab = null;
			List<Container> chests = UsableChests();
			int wood = VillageWood();
			foreach (Character character in village.Vikings())
			{
				Humanoid other = character as Humanoid;
				VillageLife life = ((other != null) ? other.GetComponent<VillageLife>() : null);
				if (life == null || life.viking == null || other.IsDead() || !other.m_nview.IsOwner() || VikingCore.IsNPCViking(other) || CityProfessions.Of(other.m_nview.GetZDO()) == CityProfessions.Profession.None)
				{
					continue;
				}
				List<string> picks = new List<string>();
				if (life.BowAmmo() == null)
				{
					picks.Add(CrudeBowPrefab);
				}
				else if (life.viking.MeleeDamage() <= 0f)
				{
					if (CraftStock(FlintPrefab, chests) > 0)
					{
						picks.Add(FlintAxePrefab);
					}
					if (CraftStock(StonePrefab, chests) > 0)
					{
						picks.Add(StoneAxePrefab);
					}
					picks.Add(ClubPrefab);
				}
				foreach (string pick in picks)
				{
					ArrowPlan plan = PlanCraft(pick, out string _);
					if (plan != null && plan.Station != null && plan.Wood <= wood)
					{
						prefab = pick;
						return(character);
					}
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds the PC Viking of the city an order is for - the one with the weakest gear who would take up the new
		/// piece, wears the piece at the quality below, or has the weapon to line, the way the goal is kept (see
		/// StillWanted)
		/// </summary>
		/// <param name="kind">What the order is for</param>
		/// <param name="prefab">The piece's prefab name</param>
		/// <param name="quality">The quality it's to be at</param>
		/// <returns>The Viking, or null when none wants it</returns>
		private Character OrderAskerFor(CityOrders.Kind kind, string prefab, int quality)
		{
			ItemDrop.ItemData item = ItemOf(prefab);
			if (item == null)
			{
				return(null);
			}
			Character best = null;
			float bestValue = float.MaxValue;
			foreach (Character character in village.Vikings())
			{
				VikingCore core = ((character != null) ? character.GetComponent<VikingCore>() : null);
				Humanoid other = character as Humanoid;
				if (core == null || other == null || other.IsDead() || VikingCore.IsNPCViking(other) || CityProfessions.Of(other.m_nview.GetZDO()) == CityProfessions.Profession.None)
				{
					continue;
				}
				if (OwnPieceFor(kind, other, prefab, quality) == null && (kind != CityOrders.Kind.Craft || !core.WouldTakeUp(item) || (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trinket && other.m_trinketItem != null)))
				{
					continue;
				}
				float value = WornValue(core, other);
				if (value < bestValue)
				{
					best = character;
					bestValue = value;
				}
			}
			return(best);
		}

		/// <summary>
		/// Finds the piece of a Viking's own an upgrade or lining is for - the piece at the quality below, or the
		/// weapon not yet lined
		/// </summary>
		/// <param name="kind">What the order is for</param>
		/// <param name="owner">The Viking</param>
		/// <param name="prefab">The piece's prefab name</param>
		/// <param name="quality">The quality it's to be at</param>
		/// <returns>The piece, or null for a new piece or when they have none</returns>
		private static ItemDrop.ItemData OwnPieceFor(CityOrders.Kind kind, Humanoid owner, string prefab, int quality)
		{
			if (kind == CityOrders.Kind.Line)
			{
				VikingCore core = owner.GetComponent<VikingCore>();
				return((core != null) ? LineableWeapons(core, owner).Find((ItemDrop.ItemData own) => own.m_dropPrefab != null && own.m_dropPrefab.name == prefab) : null);
			}
			if (kind == CityOrders.Kind.Upgrade)
			{
				return(owner.GetInventory().GetAllItems().Find((ItemDrop.ItemData own) => !VikingItems.IsCarried(own) && own.m_dropPrefab != null && own.m_dropPrefab.name == prefab && own.m_quality == quality - 1));
			}
			return(null);
		}

		/// <summary>
		/// Finds the Viking the Smith's order is for
		/// </summary>
		/// <param name="zdo">The Smith's ZDO</param>
		/// <returns>The Viking, or null when they aren't loaded</returns>
		private static Character OrderAsker(ZDO zdo)
		{
			ZDOID id = zdo.GetZDOID(CityOrders.AskerKey);
			GameObject found = ((id != ZDOID.None && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(id) : null);
			return((found != null) ? found.GetComponent<Character>() : null);
		}

		/// <summary>
		/// Checks whether the piece the Smith carries for its order is done - a new piece crafted, upgraded to the
		/// order's quality, or lined
		/// </summary>
		/// <param name="kind">What the order is for</param>
		/// <param name="piece">The piece</param>
		/// <param name="prefab">The piece's prefab name</param>
		/// <param name="quality">The quality it's to be at</param>
		/// <returns>True when it is</returns>
		private static bool OrderDone(CityOrders.Kind kind, ItemDrop.ItemData piece, string prefab, int quality)
		{
			if (piece.m_dropPrefab == null || piece.m_dropPrefab.name != prefab)
			{
				return(false);
			}
			if (kind == CityOrders.Kind.Line)
			{
				return(ZombieLink.LiningRecipe(piece) == null);
			}
			return(piece.m_quality >= quality);
		}

		/// <summary>
		/// Finds the Smith's work on its order - crafting the new piece at its station, or upgrading or lining the piece
		/// it was handed, from what the city's chests hold
		/// </summary>
		/// <param name="kind">What the order is for</param>
		/// <param name="prefab">The piece's prefab name</param>
		/// <param name="piece">The piece it was handed, or null</param>
		/// <returns>The job, or null when it can't work on it now</returns>
		private Job WorkOnOrder(CityOrders.Kind kind, string prefab, ItemDrop.ItemData piece)
		{
			if (IsNight() || IsDusk())
			{
				return(null);
			}
			ArrowPlan plan;
			if (CityOrders.Crafts(kind))
			{
				plan = PlanCraft(prefab, out string _);
			}
			else if (piece == null)
			{
				return(null);
			}
			else
			{
				plan = ((kind == CityOrders.Kind.Line) ? PlanLining(piece) : PlanUpgrade(piece));
			}
			if (plan == null || plan.Station == null || plan.Wood > VillageWood() || !ClaimObject(plan.Station.GetComponent<ZNetView>()))
			{
				return(null);
			}
			if (!CityOrders.Crafts(kind))
			{
				return(new GearUpgradeJob(this, plan));
			}
			string name = Localization.instance.Localize(ItemOf(prefab).m_shared.m_name);
			return(new WeaponJob(this, plan, prefab, "Crafting " + name + " for an order", true, false, CarryOrder));
		}

		/// <summary>
		/// Finds the job bringing the Smith's finished piece back to the Viking it's for - or, when they've died or
		/// aren't in the city, putting it away in a chest
		/// </summary>
		/// <param name="asker">The Viking, or null when they aren't loaded</param>
		/// <param name="piece">The piece</param>
		/// <returns>The job, or null when the piece goes to a chest</returns>
		private Job DeliverOrder(Character asker, ItemDrop.ItemData piece)
		{
			if (asker == null || asker.IsDead() || !village.Vikings().Contains(asker))
			{
				ToChest(piece, "its Viking has died or gone");
				EndOrder("its Viking has died or gone");
				return(null);
			}
			return(new OrderDeliverJob(this, asker, piece));
		}

		/// <summary>
		/// Has the Smith carry a piece as loot, so it's put away in a chest that keeps it
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <param name="why">Why, for the log</param>
		private void ToChest(ItemDrop.ItemData piece, string why)
		{
			piece.m_customData[VikingItems.CarryKey] = CarryLoot;
			humanoid.GetInventory().Changed();
			Plugin.Log.LogInfo("City: " + LogName() + " puts the " + TestLog.ItemName(piece) + " away in a chest, as " + why);
			TestLog.Count("Smith orders put away in a chest", TestLog.ItemName(piece));
		}

		/// <summary>
		/// Moves the Smith's order on to where it is now, noting since when
		/// </summary>
		/// <param name="state">Where it is</param>
		private void SetOrderState(CityOrders.State state)
		{
			ZDO zdo = nview.GetZDO();
			zdo.Set(CityOrders.StateKey, (int)state);
			zdo.Set(CityOrders.SinceKey, NetTime.Now());
		}

		/// <summary>
		/// Drops the Smith's order
		/// </summary>
		/// <param name="why">Why, for the log</param>
		private void EndOrder(string why)
		{
			ZDO zdo = nview.GetZDO();
			Plugin.Log.LogInfo("City: " + LogName() + "'s order for " + zdo.GetString(CityOrders.PrefabKey, "") + " ends, as " + why);
			zdo.Set(CityOrders.StateKey, (int)CityOrders.State.None);
			zdo.Set(CityOrders.AskerKey, ZDOID.None);
		}

		/// <summary>
		/// Finds a city's Smith
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The Smith, or null when the city has none living and loaded</returns>
		internal static Character CitySmith(Village village)
		{
			return(village.Vikings().Find((Character other) => other != null && !other.IsDead() && other.m_nview != null && other.m_nview.IsValid() && CityProfessions.Of(other.m_nview.GetZDO()) == CityProfessions.Profession.Smith));
		}

		/// <summary>
		/// Finds the job asking the city's Smith for the order the Smith took for this viking (see CityOrders), while it
		/// waits for them to ask
		/// </summary>
		/// <returns>The job, or null when the Smith has no order waiting for this viking</returns>
		private Job FindAskSmithWork()
		{
			if (village == null || !village.IsCity())
			{
				return(null);
			}
			Character smith = CitySmith(village);
			if (smith == null || smith == humanoid)
			{
				return(null);
			}
			ZDO order = smith.m_nview.GetZDO();
			if ((CityOrders.State)order.GetInt(CityOrders.StateKey) != CityOrders.State.Asking || order.GetZDOID(CityOrders.AskerKey) != nview.GetZDO().m_uid)
			{
				return(null);
			}
			return(new AskSmithJob(this, smith));
		}

		/// <summary>
		/// A Viking walking to the city's Smith to ask for the order the Smith took for them, handing over their piece
		/// for an upgrade or lining
		/// </summary>
		private class AskSmithJob : Job
		{
			private readonly Character smith;
			private float actAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="toSmith">The Smith</param>
			public AskSmithJob(VillageLife owner, Character toSmith) : base(owner)
			{
				smith = toSmith;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Asking the Smith for " + ((smith != null && smith.m_nview != null && smith.m_nview.IsValid()) ? smith.m_nview.GetZDO().GetString(CityOrders.PrefabKey, "") : "an order"));
			}

			/// <summary>
			/// Walks to the Smith, then asks - handing over the piece when the order is for one of theirs, which it
			/// can only do while this client runs the Smith too
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has asked, or it can't</returns>
			public override bool Tick(float dt)
			{
				if (smith == null || smith.IsDead() || smith.m_nview == null || !smith.m_nview.IsValid() || Time.time - StartedAt > OrderWalkMost)
				{
					return(true);
				}
				ZDO order = smith.m_nview.GetZDO();
				if ((CityOrders.State)order.GetInt(CityOrders.StateKey) != CityOrders.State.Asking)
				{
					return(true);
				}
				if (Utils.DistanceXZ(life.transform.position, smith.transform.position) > OrderReach)
				{
					life.Go(dt, smith.transform.position, OrderReach * 0.8f, Utils.DistanceXZ(life.transform.position, smith.transform.position) > OrderRunFrom);
					return(life.moveFailed);
				}
				if (actAt < 0f)
				{
					life.ai.StopMoving();
					life.Face(smith.transform.position);
					VikingPoses.Interact(life.humanoid);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				if (!smith.m_nview.IsOwner())
				{
					return(true);
				}
				CityOrders.Kind kind = (CityOrders.Kind)order.GetInt(CityOrders.KindKey);
				string prefab = order.GetString(CityOrders.PrefabKey, "");
				if (CityOrders.HandsOver(kind))
				{
					ItemDrop.ItemData piece = OwnPieceFor(kind, life.humanoid, prefab, order.GetInt(CityOrders.QualityKey, 1));
					Humanoid smithBody = smith as Humanoid;
					if (piece == null || smithBody == null)
					{
						return(true);
					}
					if (piece.m_equipped)
					{
						life.humanoid.UnequipItem(piece, false);
					}
					life.humanoid.GetInventory().RemoveItem(piece);
					piece.m_customData[VikingItems.CarryKey] = CarryOrder;
					if (!smithBody.GetInventory().AddItem(piece))
					{
						piece.m_customData.Remove(VikingItems.CarryKey);
						life.humanoid.GetInventory().AddItem(piece);
						return(true);
					}
				}
				order.Set(CityOrders.StateKey, (int)CityOrders.State.Working);
				order.Set(CityOrders.SinceKey, NetTime.Now());
				Plugin.Log.LogInfo("City: " + life.LogName() + " asked the Smith for " + kind + " " + prefab);
				TestLog.Count("Smith orders asked for", kind.ToString());
				return(true);
			}
		}

		/// <summary>
		/// The Smith bringing a finished piece back to the Viking it's for, who takes it up, or keeps a missing weapon
		/// beside their other - or putting it away in a
		/// chest when it can't get to them, or can't hand it over because another client runs them
		/// </summary>
		private class OrderDeliverJob : Job
		{
			private readonly Character asker;
			private readonly ItemDrop.ItemData piece;
			private float actAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The Smith's life</param>
			/// <param name="forViking">The Viking it's for</param>
			/// <param name="finished">The piece</param>
			public OrderDeliverJob(VillageLife owner, Character forViking, ItemDrop.ItemData finished) : base(owner)
			{
				asker = forViking;
				piece = finished;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Bringing " + TestLog.ItemName(piece) + " to " + ((asker != null) ? asker.GetHoverName() : "nobody"));
			}

			/// <summary>
			/// Walks to the Viking and hands the piece over
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's handed over or put away</returns>
			public override bool Tick(float dt)
			{
				if (!life.humanoid.GetInventory().ContainsItem(piece))
				{
					return(true);
				}
				if (asker == null || asker.IsDead() || asker.m_nview == null || !asker.m_nview.IsValid() || Time.time - StartedAt > OrderWalkMost)
				{
					life.ToChest(piece, "it couldn't get to its Viking");
					life.EndOrder("it couldn't get to its Viking");
					return(true);
				}
				if (Utils.DistanceXZ(life.transform.position, asker.transform.position) > OrderReach)
				{
					life.Go(dt, asker.transform.position, OrderReach * 0.8f, Utils.DistanceXZ(life.transform.position, asker.transform.position) > OrderRunFrom);
					if (life.moveFailed)
					{
						life.ToChest(piece, "it couldn't get to its Viking");
						life.EndOrder("it couldn't get to its Viking");
						return(true);
					}
					return(false);
				}
				if (actAt < 0f)
				{
					life.ai.StopMoving();
					life.Face(asker.transform.position);
					VikingPoses.Interact(life.humanoid);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				VillageLife other = asker.GetComponent<VillageLife>();
				Humanoid body = asker as Humanoid;
				if (other == null || body == null || !asker.m_nview.IsOwner())
				{
					life.ToChest(piece, "another client runs its Viking");
					life.EndOrder("another client runs its Viking");
					return(true);
				}
				// A missing weapon is theirs to keep beside the other, while better gear is weighed up before it's taken up
				bool own = CityOrders.KeptAsOwn((CityOrders.Kind)life.nview.GetZDO().GetInt(CityOrders.KindKey));
				life.humanoid.GetInventory().RemoveItem(piece);
				if (own)
				{
					piece.m_customData.Remove(VikingItems.CarryKey);
				}
				else
				{
					piece.m_customData[VikingItems.CarryKey] = CarryLoot;
				}
				if (!body.GetInventory().AddItem(piece))
				{
					life.humanoid.GetInventory().AddItem(piece);
					life.ToChest(piece, "its Viking had no room for it");
					life.EndOrder("its Viking had no room for it");
					return(true);
				}
				if (!own)
				{
					other.TakeUpGear();
				}
				Plugin.Log.LogInfo("City: " + life.LogName() + " handed " + TestLog.ItemName(piece) + " to " + asker.GetHoverName());
				TestLog.Count("Smith orders handed over", TestLog.ItemName(piece));
				life.EndOrder("it's handed over");
				return(true);
			}
		}
	}
}
