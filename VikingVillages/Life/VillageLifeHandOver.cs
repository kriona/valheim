using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Vikings handing over what they carry - a viking whose job takes something no chest holds walks up to another of
	/// its village who carries it and takes it from them. A Farmer or Farm Guard gives only what the fields don't still
	/// take (see FieldHeld), and any other viking all it carries to put away. A giver another game runs is asked by an
	/// RPC, and its game decides how much it gives
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The RPC a viking asks a giver's owner for items by, and the one the owner answers with how many it gave
		/// </summary>
		private const string HandOverRpc = "vv_HandOver";
		private const string HandedRpc = "vv_Handed";

		/// <summary>
		/// How near a viking gets to a giver to take from them, and how far apart a giver's game lets them be, in meters
		/// </summary>
		private const float HandOverReach = 2.5f;
		private const float HandOverFar = 8f;

		/// <summary>
		/// How long a viking follows a giver before leaving them to the others, and how long it waits for the answer of a
		/// giver another game runs, in seconds
		/// </summary>
		private const float HandOverChase = 45f;
		private const float HandOverAnswerWait = 5f;

		/// <summary>
		/// How often what a village's vikings carry is looked at afresh, in seconds
		/// </summary>
		private const float CarrierLookInterval = 5f;

		/// <summary>
		/// What a viking carries that it might hand over - its loot and, for one keeping what the fields take, what it
		/// carries to plant with - by prefab name
		/// </summary>
		private class CarriedStock
		{
			public VillageLife Life;
			public bool KeepsForFields;
			public Dictionary<string, int> Loot = new Dictionary<string, int>();
			public Dictionary<string, int> Craft = new Dictionary<string, int>();
		}

		/// <summary>
		/// What was last seen of what a village's vikings carry, and when, by Time.time
		/// </summary>
		private class CarrierLook
		{
			public float At;
			public List<CarriedStock> Carriers = new List<CarriedStock>();
		}

		/// <summary>
		/// What was last seen of what each village's vikings carry, by its generator's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, CarrierLook> carrierLooks = new Dictionary<ZDOID, CarrierLook>();

		/// <summary>
		/// What each viking another game runs carries, read from its saved inventory, with the revision of its ZDO it was
		/// read at, so it's only read again once that changes
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<uint, CarriedStock>> savedStocks = new Dictionary<ZDOID, KeyValuePair<uint, CarriedStock>>();

		/// <summary>
		/// The hand-over the viking is on, which a giver's answer finds, or null
		/// </summary>
		private HandOver handOver;

		/// <summary>
		/// The givers the viking leaves alone after it couldn't get to them or they gave nothing, by ZDO, with until when
		/// by Time.time
		/// </summary>
		private readonly Dictionary<ZDOID, float> giversLeft = new Dictionary<ZDOID, float>();

		/// <summary>
		/// Leaves a giver alone for AvoidTime seconds
		/// </summary>
		/// <param name="giver">The giver's ZDO</param>
		private void LeaveGiver(ZDOID giver)
		{
			giversLeft[giver] = Time.time + AvoidTime;
		}

		/// <summary>
		/// Checks whether the viking leaves a giver alone (see LeaveGiver)
		/// </summary>
		/// <param name="giver">The giver's ZDO</param>
		/// <returns>True when it does</returns>
		private bool GiverLeft(ZDOID giver)
		{
			if (!giversLeft.TryGetValue(giver, out float until))
			{
				return(false);
			}
			if (Time.time < until)
			{
				return(true);
			}
			giversLeft.Remove(giver);
			return(false);
		}

		/// <summary>
		/// Registers the RPCs of vikings handing things over
		/// </summary>
		private void RegisterHandOverRpcs()
		{
			nview.Register<ZDOID, string, int>(HandOverRpc, RPC_HandOver);
			nview.Register<ZDOID, string, int>(HandedRpc, RPC_Handed);
		}

		/// <summary>
		/// Works out how many of an item a viking gives - a viking keeping what the fields take gives what it carries of
		/// it, loot and what it carries to plant with, beyond what the fields still take, and any other viking all its
		/// loot of it
		/// </summary>
		/// <param name="loot">How many it carries as loot</param>
		/// <param name="craft">How many it carries to plant with</param>
		/// <param name="keepsForFields">Whether it keeps what the fields take (see KeepsForFields)</param>
		/// <param name="fieldsWant">How many the fields still take (see FieldHeld)</param>
		/// <returns>How many</returns>
		internal static int HandOverSpare(int loot, int craft, bool keepsForFields, int fieldsWant)
		{
			if (!keepsForFields)
			{
				return(loot);
			}
			return(Mathf.Max(0, loot + craft - fieldsWant));
		}

		/// <summary>
		/// Works out how many of an item a viking carries that count toward what the village holds back to plant its
		/// fields with - all a viking keeping what the fields take carries of it, and any other viking's loot of it
		/// </summary>
		/// <param name="loot">How many it carries as loot</param>
		/// <param name="craft">How many it carries to plant with</param>
		/// <param name="keepsForFields">Whether it keeps what the fields take (see KeepsForFields)</param>
		/// <returns>How many</returns>
		internal static int HandOverCarried(int loot, int craft, bool keepsForFields)
		{
			return(keepsForFields ? loot + craft : loot);
		}

		/// <summary>
		/// Checks whether a viking keeps what the fields still take of what it carries - a city's Farmers and Farm Guards,
		/// and any viking tending the fields
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="village">Its village</param>
		/// <param name="current">Its job, or null when another game runs it</param>
		/// <returns>True when it does</returns>
		private static bool KeepsForFields(ZDO zdo, Village village, Job current)
		{
			if (current is FarmJob)
			{
				return(true);
			}
			if (!village.IsCity())
			{
				return(false);
			}
			CityProfessions.Profession profession = CityProfessions.Of(zdo);
			return(profession == CityProfessions.Profession.Farmer || profession == CityProfessions.Profession.FarmGuard);
		}

		/// <summary>
		/// Checks whether a viking gives its loot - not a city's Chef, Baker or Brewer, nor any viking cooking, making a
		/// meal or delivering, whose loot is what it's working with
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="village">Its village</param>
		/// <param name="current">Its job, or null when another game runs it</param>
		/// <returns>True when it does</returns>
		private static bool GivesLoot(ZDO zdo, Village village, Job current)
		{
			if (current is CookJob || current is MealJob || current is DeliverJob)
			{
				return(false);
			}
			if (!village.IsCity())
			{
				return(true);
			}
			CityProfessions.Profession profession = CityProfessions.Of(zdo);
			return(profession != CityProfessions.Profession.Chef && profession != CityProfessions.Profession.Baker && profession != CityProfessions.Profession.Brewer);
		}

		/// <summary>
		/// Looks at what a village's loaded vikings carry, or gets what was seen in the last CarrierLookInterval seconds
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>What was seen</returns>
		private static CarrierLook LookAtCarriers(Village village)
		{
			if (carrierLooks.TryGetValue(village.Zdo.m_uid, out CarrierLook known) && Time.time - known.At < CarrierLookInterval)
			{
				return(known);
			}
			long start = PerfLog.Start();
			CarrierLook look = new CarrierLook { At = Time.time };
			foreach (VillageLife life in All)
			{
				if (life == null || life.nview == null || !life.nview.IsValid() || life.humanoid == null || life.humanoid.IsDead())
				{
					continue;
				}
				Village home = Village.Of(life.nview.GetZDO());
				if (home == null || home.Zdo.m_uid != village.Zdo.m_uid)
				{
					continue;
				}
				CarriedStock stock = StockOf(life, village);
				if (stock != null && (stock.Loot.Count > 0 || stock.Craft.Count > 0))
				{
					look.Carriers.Add(stock);
				}
			}
			carrierLooks[village.Zdo.m_uid] = look;
			PerfLog.End(PerfLog.FindGroup, "hand-over: look at what the vikings carry", start);
			return(look);
		}

		/// <summary>
		/// Finds what a viking carries that it might hand over - from its inventory when this game runs it, or else from
		/// the inventory its ZDO holds, read again only once the ZDO has changed
		/// </summary>
		/// <param name="life">The viking</param>
		/// <param name="village">Its village</param>
		/// <returns>What it carries, or null when its saved inventory can't be read</returns>
		private static CarriedStock StockOf(VillageLife life, Village village)
		{
			ZDO zdo = life.nview.GetZDO();
			if (life.nview.IsOwner())
			{
				return(StockFrom(life, life.humanoid.GetInventory().GetAllItems(), KeepsForFields(zdo, village, life.job), GivesLoot(zdo, village, life.job)));
			}
			if (savedStocks.TryGetValue(zdo.m_uid, out KeyValuePair<uint, CarriedStock> saved) && saved.Key == zdo.DataRevision && saved.Value.Life == life)
			{
				return(saved.Value);
			}
			VikingData data = VikingData.FromBytes(zdo.GetByteArray(VikingCore.DataKey));
			byte[] bytes = zdo.GetByteArray(VikingCore.InventoryKey);
			if (data == null || bytes == null)
			{
				return(null);
			}
			Inventory inventory = new Inventory("", null, data.Width, data.Height);
			inventory.Load(new ZPackage(bytes));
			CarriedStock stock = StockFrom(life, inventory.GetAllItems(), KeepsForFields(zdo, village, null), GivesLoot(zdo, village, null));
			savedStocks[zdo.m_uid] = new KeyValuePair<uint, CarriedStock>(zdo.DataRevision, stock);
			return(stock);
		}

		/// <summary>
		/// Counts what a viking's items hold that it might hand over - its loot when it gives loot, but for the food a
		/// city's Jarl is delivering (see CarriesForTrip), and what it carries to plant with when it keeps what the fields
		/// take
		/// </summary>
		/// <param name="life">The viking</param>
		/// <param name="items">Its items</param>
		/// <param name="keepsForFields">Whether it keeps what the fields take (see KeepsForFields)</param>
		/// <param name="givesLoot">Whether it gives its loot (see GivesLoot)</param>
		/// <returns>What it carries</returns>
		private static CarriedStock StockFrom(VillageLife life, List<ItemDrop.ItemData> items, bool keepsForFields, bool givesLoot)
		{
			CarriedStock stock = new CarriedStock { Life = life, KeepsForFields = keepsForFields };
			foreach (ItemDrop.ItemData item in items)
			{
				if (item.m_dropPrefab == null)
				{
					continue;
				}
				Dictionary<string, int> counts = null;
				if (givesLoot && IsCarriedFor(item, CarryLoot) && !life.CarriesForTrip(PrefabNames.Of(item)))
				{
					counts = stock.Loot;
				}
				else if (keepsForFields && IsCarriedFor(item, CarryCraft))
				{
					counts = stock.Craft;
				}
				if (counts != null)
				{
					string name = PrefabNames.Of(item.m_dropPrefab);
					counts.TryGetValue(name, out int count);
					counts[name] = count + item.m_stack;
				}
			}
			return(stock);
		}

		/// <summary>
		/// Counts how many of an item the village's other vikings carry toward what it holds back to plant its fields
		/// with (see HandOverCarried) - what the fields' hold-back leaves of it is what they'd hand over
		/// </summary>
		/// <param name="name">The item's prefab name</param>
		/// <returns>How many</returns>
		private int CarriedByOthers(string name)
		{
			if (village == null)
			{
				return(0);
			}
			int count = 0;
			foreach (CarriedStock stock in LookAtCarriers(village).Carriers)
			{
				if (stock.Life != this)
				{
					count += HandOverCarried(CountOf(stock.Loot, name), CountOf(stock.Craft, name), stock.KeepsForFields);
				}
			}
			return(count);
		}

		/// <summary>
		/// Counts how many of an item the village's other vikings would hand over (see HandOverSpare)
		/// </summary>
		/// <param name="name">The item's prefab name</param>
		/// <returns>How many</returns>
		private int SpareWithOthers(string name)
		{
			if (village == null)
			{
				return(0);
			}
			int count = 0;
			foreach (CarriedStock stock in LookAtCarriers(village).Carriers)
			{
				if (stock.Life != this)
				{
					count += SpareOf(stock, name);
				}
			}
			return(count);
		}

		/// <summary>
		/// Works out how many of an item a viking would hand over, from what was seen of what it carries
		/// </summary>
		/// <param name="stock">What it carries</param>
		/// <param name="name">The item's prefab name</param>
		/// <returns>How many</returns>
		private int SpareOf(CarriedStock stock, string name)
		{
			int loot = CountOf(stock.Loot, name);
			int craft = CountOf(stock.Craft, name);
			if (loot <= 0 && craft <= 0)
			{
				return(0);
			}
			return(HandOverSpare(loot, craft, stock.KeepsForFields, (stock.KeepsForFields ? FieldHeld(village, name) : 0)));
		}

		/// <summary>
		/// Gets how many of an item a count holds
		/// </summary>
		/// <param name="counts">The counts, by prefab name</param>
		/// <param name="name">The item's prefab name</param>
		/// <returns>How many, or 0</returns>
		private static int CountOf(Dictionary<string, int> counts, string name)
		{
			return(counts.TryGetValue(name, out int count) ? count : 0);
		}

		/// <summary>
		/// Finds the nearest other viking of the village that would hand over an item - one it isn't leaving alone after
		/// it couldn't get to them
		/// </summary>
		/// <param name="name">The item's prefab name</param>
		/// <returns>The giver, or null when there's none</returns>
		private VillageLife GiverWith(string name)
		{
			if (village == null)
			{
				return(null);
			}
			VillageLife nearest = null;
			float best = float.MaxValue;
			foreach (CarriedStock stock in LookAtCarriers(village).Carriers)
			{
				VillageLife other = stock.Life;
				if (other == this || other == null || other.nview == null || !other.nview.IsValid() || GiverLeft(other.nview.GetZDO().m_uid) || SpareOf(stock, name) <= 0)
				{
					continue;
				}
				float distance = Vector3.Distance(transform.position, other.transform.position);
				if (distance < best)
				{
					nearest = other;
					best = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Hands over some of what the viking carries to another viking of its village, on the giver's owner - only what
		/// it would give (see HandOverSpare), its loot first, and only to a viking of its village close by
		/// </summary>
		/// <param name="name">The item's prefab name</param>
		/// <param name="wanted">How many the taker asked for</param>
		/// <param name="taker">The taker</param>
		/// <returns>How many it gave, taken out of its inventory</returns>
		private int GiveAway(string name, int wanted, VillageLife taker)
		{
			ZDO zdo = nview.GetZDO();
			Village home = Village.Of(zdo);
			Village theirs = Village.Of(taker.nview.GetZDO());
			if (wanted <= 0 || home == null || theirs == null || home.Zdo.m_uid != theirs.Zdo.m_uid || humanoid.IsDead() || Vector3.Distance(transform.position, taker.transform.position) > HandOverFar)
			{
				return(0);
			}
			bool keeps = KeepsForFields(zdo, home, job);
			int loot = ((GivesLoot(zdo, home, job) && !HoldsDelivery(name)) ? CarriedLootOf(name) : 0);
			int craft = (keeps ? CarriedCraft(name) : 0);
			int give = Mathf.Min(wanted, HandOverSpare(loot, craft, keeps, (keeps ? FieldHeld(home, name) : 0)));
			if (give <= 0)
			{
				return(0);
			}
			int fromLoot = Mathf.Min(give, loot);
			RemoveCarried(name, CarryLoot, fromLoot);
			RemoveCarried(name, CarryCraft, give - fromLoot);
			// What it carries changed, so the next look at the village's carriers sees it afresh
			carrierLooks.Remove(home.Zdo.m_uid);
			NoteHaul();
			return(give);
		}

		/// <summary>
		/// Takes some of what the viking carries for a purpose out of its inventory
		/// </summary>
		/// <param name="name">The item's prefab name</param>
		/// <param name="purpose">CarryLoot or CarryCraft</param>
		/// <param name="amount">How many</param>
		private void RemoveCarried(string name, string purpose, int amount)
		{
			Inventory inventory = humanoid.GetInventory();
			int left = amount;
			foreach (ItemDrop.ItemData item in inventory.m_inventory.FindAll((ItemDrop.ItemData carried) => IsCarriedFor(carried, purpose) && carried.m_dropPrefab != null && carried.m_dropPrefab.name == name))
			{
				if (left <= 0)
				{
					break;
				}
				int used = Mathf.Min(left, item.m_stack);
				inventory.RemoveItem(item, used);
				left -= used;
			}
		}

		/// <summary>
		/// Puts what a giver handed over in the viking's inventory, on its owner - carried for what its hand-over is for,
		/// or as loot to put away when it's no longer on one - putting down at its feet what it has no room for
		/// </summary>
		/// <param name="from">The giver's ZDO</param>
		/// <param name="name">The item's prefab name</param>
		/// <param name="given">How many</param>
		private void Receive(ZDOID from, string name, int given)
		{
			ItemDrop.ItemData template = ItemOf(name);
			if (template == null || given <= 0)
			{
				return;
			}
			bool waited = (handOver != null && handOver.Waits(from, name));
			int carried = Carry(template, given, (waited ? handOver.Purpose : CarryLoot));
			if (carried < given)
			{
				ItemDrop.DropItem(template, given - carried, transform.position + transform.forward * 0.6f + Vector3.up * 0.5f, Quaternion.identity);
			}
			TestLog.Count("Handed over between vikings, by item", name, given);
		}

		/// <summary>
		/// Answers a viking asking the giver for items, on the giver's owner - handing over what it would give (see
		/// GiveAway) and telling the taker's game how many
		/// </summary>
		/// <param name="sender">The client that asked</param>
		/// <param name="taker">The taker's ZDO</param>
		/// <param name="name">The item's prefab name</param>
		/// <param name="wanted">How many it asked for</param>
		private void RPC_HandOver(long sender, ZDOID taker, string name, int wanted)
		{
			if (!nview.IsOwner() || ZNetScene.instance == null)
			{
				return;
			}
			GameObject found = ZNetScene.instance.FindInstance(taker);
			VillageLife life = ((found != null) ? found.GetComponent<VillageLife>() : null);
			if (life == null || life.nview == null || !life.nview.IsValid())
			{
				return;
			}
			int given = GiveAway(name, wanted, life);
			life.nview.InvokeRPC(sender, HandedRpc, nview.GetZDO().m_uid, name, given);
		}

		/// <summary>
		/// Takes a giver's answer, on the taker's game - carrying what was given when this game still runs the taker, or
		/// else putting it down where the taker stands, so nothing given is lost
		/// </summary>
		/// <param name="sender">The client that answered</param>
		/// <param name="from">The giver's ZDO</param>
		/// <param name="name">The item's prefab name</param>
		/// <param name="given">How many it gave</param>
		private void RPC_Handed(long sender, ZDOID from, string name, int given)
		{
			if (given > 0)
			{
				if (nview.IsOwner())
				{
					Receive(from, name, given);
				}
				else
				{
					ItemDrop.ItemData template = ItemOf(name);
					if (template != null)
					{
						ItemDrop.DropItem(template, given, transform.position + Vector3.up * 0.5f, Quaternion.identity);
					}
				}
			}
			if (handOver != null && handOver.Waits(from, name))
			{
				handOver.Answer(given);
			}
		}

		/// <summary>
		/// A viking taking an item from another viking of its village who carries it (see GiverWith) - following them
		/// until it's close, reaching out, and taking what they give, which a job uses the way it uses what it takes from
		/// a chest
		/// </summary>
		private class HandOver
		{
			private readonly VillageLife life;
			private readonly VillageLife giver;
			private readonly ZDOID giverId;
			private readonly string item;
			private readonly int wanted;
			private readonly float startedAt;
			private float reachAt = -1f;
			private float askedAt = -1f;

			/// <summary>
			/// What the viking carries what it's given for - CarryCraft or CarryLoot
			/// </summary>
			public readonly string Purpose;

			/// <summary>
			/// Whether it's over, and how many it was given
			/// </summary>
			public bool Done;
			public int Got;

			/// <summary>
			/// Makes the hand-over
			/// </summary>
			/// <param name="owner">The taker's life</param>
			/// <param name="from">The giver</param>
			/// <param name="name">The item's prefab name</param>
			/// <param name="amount">How many it wants</param>
			/// <param name="purpose">What it carries them for</param>
			private HandOver(VillageLife owner, VillageLife from, string name, int amount, string purpose)
			{
				life = owner;
				giver = from;
				giverId = from.nview.GetZDO().m_uid;
				item = name;
				wanted = amount;
				Purpose = purpose;
				startedAt = Time.time;
			}

			/// <summary>
			/// Starts the viking taking an item from the nearest other viking of its village who'd hand it over
			/// </summary>
			/// <param name="life">The taker</param>
			/// <param name="name">The item's prefab name</param>
			/// <param name="amount">How many it wants</param>
			/// <param name="purpose">What it carries them for - CarryCraft or CarryLoot</param>
			/// <returns>The hand-over, or null when no viking would hand it over</returns>
			public static HandOver Start(VillageLife life, string name, int amount, string purpose)
			{
				if (amount <= 0)
				{
					return(null);
				}
				VillageLife from = life.GiverWith(name);
				if (from == null)
				{
					return(null);
				}
				HandOver started = new HandOver(life, from, name, amount, purpose);
				life.handOver = started;
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Hand-over: " + TestLog.Name(life.humanoid) + " goes to " + TestLog.Name(from.humanoid) + " for " + amount + " " + name + ", with no chest holding any");
				}
				return(started);
			}

			/// <summary>
			/// Checks whether the hand-over waits on an answer about an item from a giver
			/// </summary>
			/// <param name="from">The giver's ZDO</param>
			/// <param name="name">The item's prefab name</param>
			/// <returns>True when it does</returns>
			public bool Waits(ZDOID from, string name)
			{
				return(!Done && from == giverId && name == item);
			}

			/// <summary>
			/// Notes the giver's answer
			/// </summary>
			/// <param name="given">How many it gave</param>
			public void Answer(int given)
			{
				Finish(given, ((given > 0) ? null : "it gave none"));
			}

			/// <summary>
			/// Follows the giver until it's close, reaches out and asks for the item - from the giver directly when this game
			/// runs them, or else by an RPC to their game, then waiting for the answer
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's over</returns>
			public bool Tick(float dt)
			{
				if (Done)
				{
					return(true);
				}
				if (giver == null || giver.nview == null || !giver.nview.IsValid() || giver.humanoid.IsDead())
				{
					return(Finish(0, "the giver was gone"));
				}
				if (askedAt >= 0f)
				{
					return((Time.time - askedAt > HandOverAnswerWait) ? Finish(0, "no answer came") : false);
				}
				if (Time.time - startedAt > HandOverChase)
				{
					return(Finish(0, "it couldn't catch up"));
				}
				Vector3 at = giver.transform.position;
				if (Utils.DistanceXZ(life.transform.position, at) > HandOverReach)
				{
					reachAt = -1f;
					life.Go(dt, at, HandOverReach * 0.8f, false);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						return(Finish(0, "it couldn't get to them"));
					}
					return(false);
				}
				if (reachAt < 0f)
				{
					life.Face(at);
					VikingPoses.Interact(life.humanoid);
					reachAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < reachAt)
				{
					return(false);
				}
				ItemDrop.ItemData template = ItemOf(item);
				int ask = ((template != null) ? Mathf.Min(wanted, life.CarryRoom(template, Purpose)) : 0);
				if (ask <= 0)
				{
					return(Finish(0, "it had no room"));
				}
				askedAt = Time.time;
				if (giver.nview.IsOwner())
				{
					int given = giver.GiveAway(item, ask, life);
					life.Receive(giverId, item, given);
					return(Finish(given, ((given > 0) ? null : "it gave none")));
				}
				giver.nview.InvokeRPC(HandOverRpc, life.nview.GetZDO().m_uid, item, ask);
				return(false);
			}

			/// <summary>
			/// Ends the hand-over, noting how many it was given, and why for none, for the log
			/// </summary>
			/// <param name="given">How many it was given</param>
			/// <param name="why">Why it was given none, or null</param>
			/// <returns>True, so a tick can return it</returns>
			private bool Finish(int given, string why)
			{
				if (Done)
				{
					return(true);
				}
				Done = true;
				Got = given;
				if (life.handOver == this)
				{
					life.handOver = null;
				}
				// A giver it couldn't get anything from is left to the others for a while, so it doesn't keep going back
				if (given <= 0)
				{
					life.LeaveGiver(giverId);
				}
				bool remote = (giver != null && giver.nview != null && giver.nview.IsValid() && !giver.nview.IsOwner());
				TestLog.Count("Hand-overs, by how they ended", ((given > 0) ? "given" : "none - " + why) + (remote ? ", from another game's viking" : ""));
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Hand-over: " + TestLog.Name(life.humanoid) + ((given > 0) ? " took " + given + " " + item : " got no " + item + " - " + why) + " from " + ((giver != null) ? TestLog.Name(giver.humanoid) : "a viking no longer loaded"));
				}
				return(true);
			}

			/// <summary>
			/// Lets go of the hand-over as the job it's for ends - an answer still to come is carried as loot
			/// </summary>
			public void End()
			{
				if (life.handOver == this)
				{
					life.handOver = null;
				}
				Done = true;
			}
		}
	}
}
