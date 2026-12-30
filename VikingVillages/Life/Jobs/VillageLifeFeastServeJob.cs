using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Setting out a city's feasts on the tables of its barracks and taverns (see FeastServeJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// When the viking next looks for a table with no feast left on it, by Time.time
		/// </summary>
		private float nextFeastServe;

		/// <summary>
		/// How much of its height a feast stands above what it stands on can be off by, in meters (see TableAt)
		/// </summary>
		private const float FeastTableReach = 0.4f;

		/// <summary>
		/// The physics layers a table is found on, set on first use (see TableAt)
		/// </summary>
		private static int tableMask;

		/// <summary>
		/// Finds feasts for the viking to set out in its city, whenever a place for one has none or an empty one and the
		/// Bakery holds a feast, while the city is on the feast diet (see CityFood.Diet) - the Maintenance Worker's work
		/// and that of the vikings helping it for the day, and the Baker's own while none of them is at work (see
		/// DeliveryHelper). It takes a Serving Tray, its own or the spare from the Bakery's chest. One viking at a time
		/// does, by the city's Deliver order for feasts
		/// </summary>
		/// <returns>The job, or null when none is to be set out, or it can't be</returns>
		private Job FindFeastServeWork()
		{
			if (village == null || !village.IsCity() || Time.time < nextFeastServe || nview == null || !nview.IsValid())
			{
				return(null);
			}
			nextFeastServe = Time.time + DeliveryLookInterval;
			CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
			bool baker = (profession == CityProfessions.Profession.Baker);
			if (!CityFood.OnFeasts(CityFood.DietOf(village)) || (CityDeliveries.Delivers(profession).Length > 0 && !baker) || (baker && DeliveryHelper(false)))
			{
				return(null);
			}
			List<CityFeasts.Spot> spots = BareFeastSpots();
			if (spots.Count == 0)
			{
				return(null);
			}
			CityFeasts.Kind feast = CityFeasts.Of(village);
			Container store = null;
			if (CarriedLootOf(feast.Item) <= 0)
			{
				store = FeastChest(feast);
				if (store == null)
				{
					TestLog.Count("Feasts not set out, by why", "none in the Bakery");
					return(null);
				}
			}
			Container trays = null;
			if (OwnTool(CityFeasts.TrayPrefab) == null && ReclaimCarriedTool(CityFeasts.TrayPrefab) == null)
			{
				trays = ChestWithCraft(CityFeasts.TrayPrefab);
				if (trays == null)
				{
					TestLog.Count("Feasts not set out, by why", "no Serving Tray");
					return(null);
				}
			}
			if (!HoldOrder(CityWorkOrders.Kind.Deliver, feast.Item))
			{
				return(null);
			}
			return(new FeastServeJob(this, feast, spots, store, trays));
		}

		/// <summary>
		/// Finds the Bakery's chest of feasts the viking may take from
		/// </summary>
		/// <param name="feast">The city's feast (see CityFeasts.Of)</param>
		/// <returns>The chest, or null when it holds none or can't be used</returns>
		private Container FeastChest(CityFeasts.Kind feast)
		{
			return(Nearest(UsableChests().FindAll((Container chest) => CityChests.RoleNameOf(chest) == CityFeasts.Chest && !Avoided(chest.m_nview.GetZDO().m_uid) && CityChests.Held(chest, feast.Item) > 0)));
		}

		/// <summary>
		/// Lists the places in the viking's city a feast is to be set out at now - loaded, with a table there it hasn't
		/// just failed to get to, and no feast on it or one with no servings left
		/// </summary>
		/// <remarks>
		/// Everything around a place has to be loaded only where no feast is found, empty or not, to tell a place without one
		/// from a place whose feast hasn't loaded yet
		/// </remarks>
		/// <returns>The places</returns>
		private List<CityFeasts.Spot> BareFeastSpots()
		{
			List<Feast> feasts = CityFeasts.SetOut(village);
			Dictionary<Vector2s, bool> zones = new Dictionary<Vector2s, bool>();
			return(CityFeasts.Spots(village).FindAll((CityFeasts.Spot spot) =>
			{
				Feast feast = FeastAt(feasts, spot.Position);
				return(FeastBare(feast) && TableOpen(TableAt(spot.Position)) && (feast != null || AreaReady(spot.Position, zones)));
			}));
		}

		/// <summary>
		/// Checks whether everything around a point is loaded, once for each zone - ZNetScene.IsAreaReady goes through every
		/// object in the point's zone and those around it, with the same answer anywhere in the zone
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="zones">The answers for the zones looked at in this update, added to</param>
		/// <returns>True when it is</returns>
		private static bool AreaReady(Vector3 point, Dictionary<Vector2s, bool> zones)
		{
			Vector2s zone = ZoneSystem.GetZone(point);
			if (!zones.TryGetValue(zone, out bool ready))
			{
				ready = ZNetScene.instance.IsAreaReady(point);
				zones[zone] = ready;
			}
			return(ready);
		}

		/// <summary>
		/// Checks whether the viking can go to set a feast out on a table
		/// </summary>
		/// <param name="table">The table, or null when it's gone</param>
		/// <returns>True when there's one, and the viking isn't leaving it alone after failing to get to it</returns>
		private bool TableOpen(GameObject table)
		{
			ZNetView view = ((table != null) ? table.GetComponent<ZNetView>() : null);
			return(table != null && (view == null || !view.IsValid() || !Avoided(view.GetZDO().m_uid)));
		}

		/// <summary>
		/// Finds the feast set out at a place
		/// </summary>
		/// <param name="feasts">The city's feasts</param>
		/// <param name="spot">The place</param>
		/// <returns>The feast, or null when there's none</returns>
		internal static Feast FeastAt(List<Feast> feasts, Vector3 spot)
		{
			return(feasts.Find((Feast feast) => feast != null && Vector3.Distance(feast.transform.position, spot) <= CityFeasts.SpotReach));
		}

		/// <summary>
		/// Checks whether a place needs a new feast
		/// </summary>
		/// <param name="feast">The feast there, or null</param>
		/// <returns>True when there's none, or it has no servings left</returns>
		private static bool FeastBare(Feast feast)
		{
			return(feast == null || feast.GetStack() <= 0);
		}

		/// <summary>
		/// Finds the piece a feast stands on at a place
		/// </summary>
		/// <param name="spot">The place</param>
		/// <returns>The piece, or null when it's gone</returns>
		private static GameObject TableAt(Vector3 spot)
		{
			if (tableMask == 0)
			{
				tableMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid");
			}
			foreach (RaycastHit hit in Physics.RaycastAll(spot + Vector3.up * FeastTableReach, Vector3.down, FeastTableReach * 2f, tableMask, QueryTriggerInteraction.Ignore))
			{
				Piece piece = hit.collider.GetComponentInParent<Piece>();
				if (piece != null && piece.GetComponent<Feast>() == null)
				{
					return(piece.gameObject);
				}
			}
			return(null);
		}

		/// <summary>
		/// Walks the viking to a feast, or to the table one goes on, until it reaches the place - from the spot in the
		/// building to use it from (see ThingStand), on the same floor, giving up when it can't get there
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="thing">The feast or the table</param>
		/// <param name="spot">Where the feast stands or goes</param>
		/// <returns>1 once it reaches it, 0 while it's on its way, -1 when it can't get there</returns>
		private int WalkToFeast(float dt, GameObject thing, Vector3 spot)
		{
			if (Vector3.Distance(humanoid.GetEyePoint(), spot) <= InteractReach && (Reaches(thing) || ReachesPoint(spot, thing)))
			{
				ai.StopMoving();
				return(1);
			}
			StandLook look = ThingStand(thing, spot);
			Vector3 stand = ((look != null) ? look.Spot : spot);
			if (GoUp(dt, stand, ((look != null) ? look.Within : ChestReach), false, ((look != null) ? ChestStandHeight : ChestStandBelow)) && !moveFailed)
			{
				if (StepOnTo(thing, stand))
				{
					return(0);
				}
				ai.StopMoving();
				moveFailed = true;
				NoteReachMiss(thing, stand);
			}
			if (!moveFailed)
			{
				return(0);
			}
			moveFailed = false;
			if (look != null)
			{
				look.WalkFailed = true;
			}
			return(-1);
		}

		/// <summary>
		/// Setting out feasts on the tables of a city's barracks and taverns with a Serving Tray - taking the tray and as
		/// many feasts as there are places for, then taking away each empty one and setting out a new one in its place, the
		/// nearest first, the tray wearing down as a player's does. A broken tray is repaired at a workbench first. The
		/// spare tray goes back in a chest after, and the Baker keeps theirs
		/// </summary>
		private class FeastServeJob : Job
		{
			private readonly CityFeasts.Kind feast;
			private readonly List<CityFeasts.Spot> spots;
			private readonly ItemRun trayRun;
			private readonly ToolRepair repair;
			private Container store;
			private int current = -1;
			private float actAt = -1f;
			private float hitAt = -1f;
			private float renewAt;

			/// <summary>
			/// Makes the job, with the city's Deliver order for feasts already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="setting">The feast the city sets out (see CityFeasts.Of)</param>
			/// <param name="bare">The places to set feasts out at</param>
			/// <param name="from">The chest it takes the feasts from, or null when it carries some already</param>
			/// <param name="trays">The chest it takes a Serving Tray from, or null when it has one</param>
			public FeastServeJob(VillageLife owner, CityFeasts.Kind setting, List<CityFeasts.Spot> bare, Container from, Container trays) : base(owner)
			{
				feast = setting;
				spots = bare;
				store = from;
				trayRun = ((trays != null) ? new ItemRun(owner, trays, (ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == CityFeasts.TrayPrefab, CityFeasts.TrayPrefab, null, false) : null);
				repair = new ToolRepair(owner);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name, and how many places are left to set feasts out at</returns>
			public override string Describe()
			{
				return("Setting out feasts (" + spots.Count + " left)");
			}

			/// <summary>
			/// Checks whether loot it carries is a feast, which goes on a table
			/// </summary>
			/// <param name="item">The loot</param>
			/// <returns>True when it is</returns>
			public override bool TakesElsewhere(ItemDrop.ItemData item)
			{
				return(PrefabNames.Of(item) == feast.Item);
			}

			/// <summary>
			/// Lists the city's Deliver order for feasts, which it holds
			/// </summary>
			/// <param name="orders">The orders, added to</param>
			public override void AddOrders(List<CityWorkOrders.Order> orders)
			{
				orders.Add(new CityWorkOrders.Order { Kind = CityWorkOrders.Kind.Deliver, Item = feast.Item });
			}

			/// <summary>
			/// Gets the tray, repairing it when it's broken, and the feasts, then sets them out
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once every place has a feast, or it has no feast or working tray to set one out with</returns>
			public override bool Tick(float dt)
			{
				if (Time.time >= renewAt)
				{
					renewAt = Time.time + OrderRenewInterval;
					life.HoldOrder(CityWorkOrders.Kind.Deliver, feast.Item);
					if (trayRun != null)
					{
						trayRun.Renew();
					}
				}
				ItemDrop.ItemData tray = life.OwnTool(CityFeasts.TrayPrefab);
				if (tray == null)
				{
					return(trayRun == null || (trayRun.Tick(dt, out ItemDrop.ItemData _) && life.OwnTool(CityFeasts.TrayPrefab) == null));
				}
				if (hitAt < 0f && tray.m_shared.m_useDurability && tray.m_durability <= 0f)
				{
					return(!repair.Tick(dt, tray, out bool gaveUp) && gaveUp);
				}
				if (store != null)
				{
					TakeFeasts(dt);
					return(false);
				}
				if (current < 0)
				{
					current = NextSpot();
					if (current < 0)
					{
						return(true);
					}
				}
				SetOut(dt, tray);
				return(false);
			}

			/// <summary>
			/// Walks to the Bakery's chest and takes a feast for each place, as many as it holds and the viking can carry
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			private void TakeFeasts(float dt)
			{
				if (!life.Usable(store))
				{
					store = null;
					return;
				}
				if (!life.AtChest(store))
				{
					actAt = -1f;
					life.GoToChest(dt, store);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(store.m_nview);
						store = null;
					}
					return;
				}
				if (actAt < 0f)
				{
					life.Face(store.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(store);
					actAt = Time.time + ReachTime;
					return;
				}
				if (Time.time < actAt)
				{
					return;
				}
				actAt = -1f;
				life.TakeAsLoot(store, feast.Item, spots.Count - life.CarriedLootOf(feast.Item));
				store = null;
			}

			/// <summary>
			/// Finds the nearest place left that still needs a feast, while the viking carries one, leaving out those that
			/// don't any more
			/// </summary>
			/// <returns>Its index among the places, or -1 when there's none</returns>
			private int NextSpot()
			{
				if (life.CarriedLootOf(feast.Item) <= 0)
				{
					return(-1);
				}
				List<Feast> feasts = CityFeasts.SetOut(life.village);
				spots.RemoveAll((CityFeasts.Spot spot) => !FeastBare(FeastAt(feasts, spot.Position)));
				int nearest = -1;
				float nearestDistance = float.MaxValue;
				for (int i = 0; i < spots.Count; i++)
				{
					float distance = Vector3.Distance(spots[i].Position, life.transform.position);
					if (distance < nearestDistance)
					{
						nearest = i;
						nearestDistance = distance;
					}
				}
				return(nearest);
			}

			/// <summary>
			/// Walks to the place, swings the tray at it and sets a feast out there - leaving out a place it can't get to
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="tray">The Serving Tray</param>
			private void SetOut(float dt, ItemDrop.ItemData tray)
			{
				Vector3 spot = spots[current].Position;
				if (hitAt >= 0f)
				{
					life.Face(spot);
					if (Time.time < hitAt)
					{
						return;
					}
					hitAt = -1f;
					Place(spots[current], tray);
					LeaveSpot();
					return;
				}
				Feast old = FeastAt(CityFeasts.SetOut(life.village), spot);
				GameObject thing = ((old != null) ? old.gameObject : TableAt(spot));
				if (!FeastBare(old) || thing == null)
				{
					LeaveSpot();
					return;
				}
				int reached = life.WalkToFeast(dt, thing, spot);
				if (reached < 0)
				{
					TestLog.Count("Feasts not set out, by why", "couldn't get to the table");
					// Left alone for a while, so its other chores get done before it tries the table again
					GameObject table = TableAt(spot);
					life.Avoid(((table != null) ? table.GetComponent<ZNetView>() : null), RepairAvoidTime);
					LeaveSpot();
				}
				if (reached <= 0)
				{
					return;
				}
				life.Face(spot);
				if (!life.humanoid.IsItemEquiped(tray))
				{
					life.humanoid.EquipItem(tray, false);
				}
				VikingPoses.Swing(life.humanoid, tray);
				hitAt = Time.time + SwingHitTime;
			}

			/// <summary>
			/// Takes away the empty feast at a place and sets out one the viking carries there, wearing the tray down
			/// </summary>
			/// <param name="spot">The place</param>
			/// <param name="tray">The Serving Tray</param>
			private void Place(CityFeasts.Spot spot, ItemDrop.ItemData tray)
			{
				Feast old = FeastAt(CityFeasts.SetOut(life.village), spot.Position);
				if (!FeastBare(old) || life.CarriedLootOf(feast.Item) <= 0 || !CityFeasts.Place(feast, spot, old))
				{
					return;
				}
				life.RemoveCarried(feast.Item, CarryLoot, 1);
				if (tray.m_shared.m_useDurability)
				{
					tray.m_durability = Mathf.Max(0f, tray.m_durability - tray.m_shared.m_useDurabilityDrain * Game.m_durabilityRate);
				}
				TestLog.Count("City", "Feasts set out");
				FoodLedger.In(life.village, "set out", feast.Served, CityFeasts.Servings);
				CityOrderLog.Done(life.village, CityWorkOrders.Kind.Deliver, feast.Item, 1);
			}

			/// <summary>
			/// Moves on from the place it's at to the next
			/// </summary>
			private void LeaveSpot()
			{
				spots.RemoveAt(current);
				current = -1;
			}

			/// <summary>
			/// Gives back the city's Deliver order and puts the spare tray away in a chest - the Baker keeping theirs
			/// </summary>
			public override void End()
			{
				if (trayRun != null)
				{
					trayRun.Release();
				}
				repair.Release();
				ItemDrop.ItemData tray = life.OwnTool(CityFeasts.TrayPrefab);
				if (CityFeasts.KeepsTray(CityProfessions.OwnOf(life.nview.GetZDO())))
				{
					if (tray != null && life.humanoid.IsItemEquiped(tray))
					{
						life.humanoid.UnequipItem(tray, false);
					}
				}
				else
				{
					life.PutToolAway(CityFeasts.TrayPrefab);
				}
				life.GiveBackOrder(CityWorkOrders.Kind.Deliver, feast.Item);
			}
		}
	}
}
