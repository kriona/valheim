using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Viking bringing food and potions to a player who respawned in its Player House after a death that
	/// drained their skills (see CityRespawnAid) - picked from the Vikings this client runs, it drops what it's doing,
	/// fetches what it doesn't carry from the city's chests, runs to the house's door and waits there for the player to
	/// take it, throwing it to them and wishing them luck (see RespawnAidJob). After, it puts back anything it fetched
	/// and didn't hand over (see AidPutBackJob) and restocks its own food and meads if it gave some of them away
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What a helper carries the food and potions for, so they're never taken for its own
		/// </summary>
		private const string CarryAid = "respawnAid";

		/// <summary>
		/// Sent by the player taking what a helper brought them to the helper's owner (see RPC_AidTake)
		/// </summary>
		private const string AidTakeRpc = "kriona.VikingVillages.RespawnAidTake";

		/// <summary>
		/// How often this client looks for a player's ask no Viking has taken up yet, in seconds
		/// </summary>
		private const float AidLookInterval = 1f;

		/// <summary>
		/// How long a helper keeps on while the player isn't there to be seen asking - dead and waiting to respawn, say -
		/// before it gives up, in seconds
		/// </summary>
		private const float AidMissingGrace = 30f;

		/// <summary>
		/// How far out from the house's doorstep a helper waits, how near that spot it gets, and how far off it runs
		/// rather than walks, in meters
		/// </summary>
		private const float AidStandOut = 1.5f;
		private const float AidReach = 1.2f;
		private const float AidRunFrom = 3f;

		/// <summary>
		/// How near a helper waiting at the door the player comes before it calls to them again, and how long after it
		/// first called, in meters and seconds - and how near it faces them rather than the door
		/// </summary>
		private const float AidOfferNear = 8f;
		private const float AidOfferAgain = 20f;
		private const float AidFaceNear = 15f;

		/// <summary>
		/// How far a player may be from a helper to take what it brought, in meters - about as far as a player reaches
		/// to use something
		/// </summary>
		private const float AidHandReach = 5f;

		/// <summary>
		/// How long what a helper throws flies before it lands at the player's feet, in seconds, how far in front of them
		/// it lands, and how far apart each of the items lands, in meters
		/// </summary>
		private const float AidThrowTime = 0.6f;
		private const float AidLandAhead = 0.6f;
		private const float AidLandApart = 0.3f;

		/// <summary>
		/// When this client next looks for an ask no Viking has taken up
		/// </summary>
		private static float nextAidLook;

		/// <summary>
		/// Whether this viking took up the ask it holds in this life of its own, rather than before its city unloaded, so
		/// it goes on with it after something cuts it short - a fight, say
		/// </summary>
		private bool aidStarted;

		/// <summary>
		/// Looks after the asks for food - the local player's own (see CityRespawnAid.UpdateLocal), and every player's in
		/// a city that no Viking has taken up yet, picking the Viking this client runs that's best placed to bring it (see
		/// PickAidHelper) - call it from the plugin's Update
		/// </summary>
		public static void UpdateRespawnAid()
		{
			CityRespawnAid.UpdateLocal();
			if (Time.time < nextAidLook)
			{
				return;
			}
			nextAidLook = Time.time + AidLookInterval;
			foreach (Player player in Player.GetAllPlayers())
			{
				long ask = CityRespawnAid.AskOf(player);
				if (ask <= 0L || player.IsDead())
				{
					continue;
				}
				Vector3 at = player.transform.position;
				Village city = Village.Find(at);
				if (city == null || !city.IsCity() || !city.Contains(at) || VillageRaids.On(city) || AidAnswered(player.GetPlayerID(), ask))
				{
					continue;
				}
				VillageLife helper = PickAidHelper(city, player);
				if (helper != null)
				{
					helper.TakeUpAid(player, ask);
				}
			}
		}

		/// <summary>
		/// Checks whether a Viking loaded on this client is answering a player's ask, or is done with it
		/// </summary>
		/// <param name="playerId">The player's ID</param>
		/// <param name="ask">The ask</param>
		/// <returns>True when one is</returns>
		private static bool AidAnswered(long playerId, long ask)
		{
			foreach (VillageLife life in All)
			{
				if (life != null && life.nview != null && life.nview.IsValid() && CityRespawnAid.OnAsk(life.nview.GetZDO(), playerId, ask, out bool _))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Picks the Viking of a city this client runs to bring a player food - the Jarl first when near the player, then
		/// the nearest PC Viking with free time, then the nearest Watch Viking patrolling the streets (see AidRank)
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="player">The player</param>
		/// <returns>Its life, or null when none may</returns>
		private static VillageLife PickAidHelper(Village city, Player player)
		{
			VillageLife best = null;
			CityRespawnAid.Rank bestRank = CityRespawnAid.Rank.StreetPatrol;
			float bestDistance = float.MaxValue;
			foreach (VillageLife life in All)
			{
				if (life == null)
				{
					continue;
				}
				float distance = Vector3.Distance(life.transform.position, player.transform.position);
				CityRespawnAid.Rank? rank = life.AidRank(city, distance);
				if (!rank.HasValue)
				{
					continue;
				}
				if (best == null || CityRespawnAid.Before(rank.Value, distance, bestRank, bestDistance))
				{
					best = life;
					bestRank = rank.Value;
					bestDistance = distance;
				}
			}
			return(best);
		}

		/// <summary>
		/// Works out whether the viking, one of a city's this client runs, may bring a player food and how it's ranked
		/// (see CityRespawnAid.RankOf) - not in a fight, leaving on a quest, a traveler, or already bringing someone's.
		/// The Jarl leaves whatever else it's doing, and the others only standing about, strolling, petting, looking out,
		/// talking, training, gathering or walking their patrol
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="distance">How far it is from the player, in meters</param>
		/// <returns>Its rank, or null when it may not</returns>
		private CityRespawnAid.Rank? AidRank(Village city, float distance)
		{
			if (!active || village != city || nview == null || !nview.IsValid() || !nview.IsOwner() || humanoid.IsDead() || IsTraveler() || ai.m_targetCreature != null || job is QuestLeaveJob || job is RespawnAidJob || CityRespawnAid.Helping(nview.GetZDO()))
			{
				return(null);
			}
			CitySchedule.Activity? activity = CityActivity();
			bool asleep = (Asleep() || activity == CitySchedule.Activity.Sleep);
			bool jarl = IsCityJarl();
			bool jarlBusy = (jarl && !asleep && (job is HostEnvoyJob || job is AwaitEnvoyJob || job is SeeOffEnvoyJob || job is WeddingCrownsJob || job is HandCrownJob || job is CelebrateJob || FindEnvoyHostWork(true) != null));
			bool streetPatrol = (!jarl && activity == CitySchedule.Activity.Work && CityWatch.RoleOf(village, nview.GetZDO(), out CityWatch.Role role) && role.Kind == CityWatch.Kind.Streets);
			bool leavable = (job == null || job is IdleJob || job is StrollJob || job is PetJob || job is LookoutJob || job is TalkJob || job is TrainJob || job is GatherJob || (streetPatrol && job is WatchPostJob));
			return(CityRespawnAid.RankOf(jarl, jarlBusy, asleep, Peaceful(), activity, streetPatrol, leavable, distance));
		}

		/// <summary>
		/// Takes up a player's ask, noting it on the viking's ZDO, and drops what it's doing to bring them food
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="ask">The ask</param>
		private void TakeUpAid(Player player, long ask)
		{
			ZDO zdo = nview.GetZDO();
			zdo.Set(CityRespawnAid.HelperAskKey, ask);
			zdo.Set(CityRespawnAid.HelperPlayerKey, player.GetPlayerID());
			zdo.Set(CityRespawnAid.ReadyKey, false);
			aidStarted = true;
			Interrupt("bringing food to a player who respawned");
			job = new RespawnAidJob(this);
			job.Begin();
			Plugin.Log.LogInfo("City: " + LogName() + ", " + CityProfessions.Name(CityProfessions.Of(zdo)) + ", brings food and potions to " + player.GetPlayerName() + ", who respawned in the Player House");
			TestLog.Count("City", "respawn food brought by a " + CityProfessions.Name(CityProfessions.Of(zdo)));
		}

		/// <summary>
		/// Finds a city viking's work with a player's ask for food - going on bringing it after something cut it short,
		/// or giving it up when a raid has come or the city loaded again since it took it up; then putting back what it
		/// fetched and didn't hand over (see AidPutBackJob), and restocking its own food and meads from its home's food
		/// chests when it gave some of them away
		/// </summary>
		/// <returns>The job, or null when it has none</returns>
		private Job FindRespawnAidWork()
		{
			if (village == null || !village.IsCity() || nview == null || !nview.IsValid() || !nview.IsOwner())
			{
				return(null);
			}
			ZDO zdo = nview.GetZDO();
			if (CityRespawnAid.Helping(zdo))
			{
				if (aidStarted && !VillageRaids.On(village))
				{
					return(new RespawnAidJob(this));
				}
				GiveUpAid((aidStarted ? "a raid came to the city" : "the city loaded again"));
			}
			foreach (ItemDrop.ItemData item in CarriedAid())
			{
				Container chest = AidPutBackChest(item);
				if (chest != null)
				{
					return(new AidPutBackJob(this, chest));
				}
				// With no chest to put it in, it's kept as the viking's own, rather than carried for no one
				item.m_customData.Remove(VikingItems.CarryKey);
				Plugin.Log.LogInfo("City: " + LogName() + " finds no chest to put back " + item.m_stack + " " + TestLog.ItemName(item) + " it fetched for a player, and keeps it");
			}
			if (zdo.GetBool(CityRespawnAid.RestockKey))
			{
				Container restock = FindRestockChest();
				if (restock != null)
				{
					return(new RestockJob(this, restock));
				}
				zdo.Set(CityRespawnAid.RestockKey, false);
			}
			return(null);
		}

		/// <summary>
		/// Gives up the ask the viking holds, noting it as done with so no other Viking takes it up, and the player's
		/// client drops it
		/// </summary>
		/// <param name="why">Why, for the log</param>
		private void GiveUpAid(string why)
		{
			ZDO zdo = nview.GetZDO();
			long ask = zdo.GetLong(CityRespawnAid.HelperAskKey);
			if (ask > 0L)
			{
				zdo.Set(CityRespawnAid.HelperAskKey, -ask);
			}
			zdo.Set(CityRespawnAid.ReadyKey, false);
			aidStarted = false;
			Plugin.Log.LogInfo("City: " + LogName() + " gives up bringing food to a player who respawned - " + why);
			TestLog.Count("City", "respawn food given up, " + why);
		}

		/// <summary>
		/// Works out why the viking stops bringing a player food - "" when it's done with it already or another Viking
		/// answers the ask in its place, and otherwise why it gives up: a raid has come, the player no longer asks or has
		/// left the city, or the player has been gone AidMissingGrace seconds
		/// </summary>
		/// <param name="player">Set to the player, or null while they're gone</param>
		/// <param name="missingSince">Since when the player has been gone, in Time.time seconds, or below 0 while they're
		/// there</param>
		/// <returns>Why it stops, or null while it goes on</returns>
		private string AidCheck(out Player player, ref float missingSince)
		{
			player = null;
			ZDO zdo = nview.GetZDO();
			long ask = zdo.GetLong(CityRespawnAid.HelperAskKey);
			if (ask <= 0L)
			{
				return("");
			}
			if (VillageRaids.On(village))
			{
				return("a raid came to the city");
			}
			long playerId = zdo.GetLong(CityRespawnAid.HelperPlayerKey);
			if (OtherAnswersAid(playerId, ask))
			{
				zdo.Set(CityRespawnAid.HelperAskKey, 0L);
				zdo.Set(CityRespawnAid.ReadyKey, false);
				aidStarted = false;
				Plugin.Log.LogInfo("City: " + LogName() + " leaves bringing food to a player to another Viking who took it up too");
				return("");
			}
			player = AidPlayer(playerId);
			long asked = CityRespawnAid.AskOf(player);
			// A player who has just died again, or whose new body hasn't been given the ask yet, is waited for a while
			if (player == null || asked == 0L)
			{
				player = null;
				if (missingSince < 0f)
				{
					missingSince = Time.time;
				}
				return((Time.time - missingSince > AidMissingGrace) ? "the player is gone" : null);
			}
			missingSince = -1f;
			if (asked != ask)
			{
				return("the player asked again");
			}
			return(village.Contains(player.transform.position) ? null : "the player left the city");
		}

		/// <summary>
		/// Checks whether another Viking loaded on this client holds the same ask and keeps it - one that's done with it
		/// already, or one whose ZDO comes first, so two clients that took it up at once settle on one
		/// </summary>
		/// <param name="playerId">The player's ID</param>
		/// <param name="ask">The ask</param>
		/// <returns>True when another keeps it</returns>
		private bool OtherAnswersAid(long playerId, long ask)
		{
			ZDOID mine = nview.GetZDO().m_uid;
			foreach (VillageLife other in All)
			{
				if (other == this || other == null || other.nview == null || !other.nview.IsValid())
				{
					continue;
				}
				ZDO zdo = other.nview.GetZDO();
				if (CityRespawnAid.OnAsk(zdo, playerId, ask, out bool done) && (done || ComesFirst(zdo.m_uid, mine)))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether one ZDO comes before another, the same on every client
		/// </summary>
		/// <param name="a">The one</param>
		/// <param name="b">The other</param>
		/// <returns>True when the one comes first</returns>
		private static bool ComesFirst(ZDOID a, ZDOID b)
		{
			return((a.UserID != b.UserID) ? a.UserID < b.UserID : a.ID < b.ID);
		}

		/// <summary>
		/// Finds a player by their ID among those loaded - their living body over one that just died
		/// </summary>
		/// <param name="playerId">The player's ID</param>
		/// <returns>The player, or null when they aren't loaded or alive</returns>
		private static Player AidPlayer(long playerId)
		{
			foreach (Player player in Player.GetAllPlayers())
			{
				if (player != null && !player.IsDead() && player.GetPlayerID() == playerId)
				{
					return(player);
				}
			}
			return(null);
		}

		/// <summary>
		/// Lists the food and potions the viking carries for a player
		/// </summary>
		/// <returns>Their stacks</returns>
		private List<ItemDrop.ItemData> CarriedAid()
		{
			return(humanoid.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => IsCarriedFor(item, CarryAid)));
		}

		/// <summary>
		/// Counts the items of a prefab the viking carries for a player
		/// </summary>
		/// <param name="prefab">The prefab name</param>
		/// <returns>How many</returns>
		private int AidCarried(string prefab)
		{
			int count = 0;
			foreach (ItemDrop.ItemData item in CarriedAid())
			{
				if (item.m_dropPrefab != null && item.m_dropPrefab.name == prefab)
				{
					count += item.m_stack;
				}
			}
			return(count);
		}

		/// <summary>
		/// Counts the items of a prefab the viking has to bring a player - those it carries for them and its own
		/// </summary>
		/// <param name="prefab">The prefab name</param>
		/// <returns>How many</returns>
		private int AidHas(string prefab)
		{
			return(AidCarried(prefab) + OwnCount(prefab));
		}

		/// <summary>
		/// Finds the chest a helper fetches from next - the nearest to where it stands that it may go to and that holds any
		/// of what it's still short of that the vikings don't carry for anything, whatever the chest is for, leaving out
		/// those it has been to already
		/// </summary>
		/// <param name="prefabs">The prefab names of the items it's short of</param>
		/// <param name="tried">The chests it has been to</param>
		/// <returns>The chest, or null when none holds any</returns>
		private Container AidSourceChest(List<string> prefabs, HashSet<Container> tried)
		{
			return(Nearest(UsableChests().FindAll((Container chest) => !tried.Contains(chest) && chest.GetInventory() != null && CityReaches(chest.transform.position) && chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => item.m_dropPrefab != null && prefabs.Contains(item.m_dropPrefab.name) && !VikingItems.IsCarried(item)))));
		}

		/// <summary>
		/// Checks whether an item is one of a prefab that no viking carries for anything
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="prefab">The prefab name</param>
		/// <returns>True when it is</returns>
		private static bool IsPlain(ItemDrop.ItemData item, string prefab)
		{
			return(item.m_dropPrefab != null && item.m_dropPrefab.name == prefab && !VikingItems.IsCarried(item));
		}

		/// <summary>
		/// Takes from a chest the helper has reached what it's still short of bringing, carried for the player
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>How many it took</returns>
		private int TakeAidFrom(Container chest)
		{
			if (!OpenChest(chest))
			{
				return(0);
			}
			Inventory store = chest.GetInventory();
			int took = 0;
			foreach (string prefab in CityRespawnAid.Items(CityFood.DietOf(village)))
			{
				int wanted = CityRespawnAid.Short(AidHas(prefab));
				ItemDrop.ItemData stored;
				while (wanted > 0 && (stored = store.GetAllItems().Find((ItemDrop.ItemData item) => IsPlain(item, prefab))) != null)
				{
					int moved = Carry(stored, Mathf.Min(wanted, stored.m_stack), CarryAid);
					if (moved <= 0)
					{
						break;
					}
					store.RemoveItem(stored, moved);
					if (VikingFood.IsFood(stored))
					{
						FoodLedger.Out(village, "taken for a player who respawned", stored, moved);
					}
					wanted -= moved;
					took += moved;
				}
			}
			Plugin.Log.LogInfo("City: " + LogName() + " takes " + took + " food and potions from a chest for a player who respawned");
			return(took);
		}

		/// <summary>
		/// Finds the chest a helper puts back an item it fetched and didn't hand over - the nearest it may go to with room
		/// for it, the chest the item is kept in for the city first (see CityDeliveries.Sources), then one that holds
		/// some already, then any
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>The chest, or null when none has room</returns>
		private Container AidPutBackChest(ItemDrop.ItemData item)
		{
			if (item.m_dropPrefab == null)
			{
				return(null);
			}
			string prefab = item.m_dropPrefab.name;
			ItemDrop.ItemData plain = item.Clone();
			plain.m_customData.Remove(VikingItems.CarryKey);
			List<Container> room = UsableChests().FindAll((Container chest) => chest.GetInventory() != null && CityReaches(chest.transform.position) && chest.GetInventory().CanAddItem(plain, 1));
			List<Container> stock = (CityDeliveries.Sources.TryGetValue(prefab, out string source) ? room.FindAll((Container chest) => CityChests.RoleNameOf(chest) == source) : new List<Container>());
			if (stock.Count > 0)
			{
				return(Nearest(stock));
			}
			List<Container> holding = room.FindAll((Container chest) => chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData stored) => IsPlain(stored, prefab)));
			return(Nearest((holding.Count > 0) ? holding : room));
		}

		/// <summary>
		/// Finds where a helper waits for a player - AidStandOut out from the Player House's doorstep nearest the player,
		/// or with no door found, just outside its walls on the helper's side
		/// </summary>
		/// <param name="player">The player, or null while they're gone</param>
		/// <param name="spot">Set to where it waits</param>
		/// <param name="door">Set to the doorstep, which it faces while the player isn't near</param>
		/// <returns>False when the city has no Player House</returns>
		private bool AidSpot(Player player, out Vector3 spot, out Vector3 door)
		{
			spot = Vector3.zero;
			door = Vector3.zero;
			if (!CityPlayerHouse.Find(village, out VillagePaths.House house))
			{
				return(false);
			}
			Vector3 near = ((player != null) ? player.transform.position : transform.position);
			float nearest = float.MaxValue;
			foreach (Vector3 step in Village.Doorsteps(house))
			{
				float distance = Vector3.Distance(step, near);
				if (distance < nearest)
				{
					nearest = distance;
					door = step;
				}
			}
			if (nearest == float.MaxValue)
			{
				Vector3 side = transform.position - house.Center;
				side.y = 0f;
				door = house.Center + ((side.sqrMagnitude > 0.01f) ? side.normalized : Vector3.forward) * (house.HalfSize + AidStandOut);
			}
			Vector3 outward = door - house.Center;
			outward.y = 0f;
			spot = door + ((outward.sqrMagnitude > 0.01f) ? outward.normalized : Vector3.forward) * AidStandOut;
			return(true);
		}

		/// <summary>
		/// Calls to the player that it has brought them food, waving
		/// </summary>
		/// <param name="player">The player</param>
		private void OfferAid(Player player)
		{
			VikingPoses.Wave(humanoid);
			VikingSpeech.Say(humanoid, LineMemory.ChooseFor(humanoid, RespawnAidSpeech.Offer).Replace("{0}", player.GetPlayerName()), VikingSpeech.CallTime, VikingSpeech.CallCull);
		}

		/// <summary>
		/// Checks whether the viking has brought a player food they may take now - it holds their ask, has everything it
		/// could find, and the player still asks
		/// </summary>
		/// <param name="player">The player, or null</param>
		/// <returns>True when it has</returns>
		public bool AidOffered(Player player)
		{
			if (player == null || nview == null || !nview.IsValid())
			{
				return(false);
			}
			ZDO zdo = nview.GetZDO();
			long ask = zdo.GetLong(CityRespawnAid.HelperAskKey);
			return(ask > 0L && zdo.GetBool(CityRespawnAid.ReadyKey) && zdo.GetLong(CityRespawnAid.HelperPlayerKey) == player.GetPlayerID() && CityRespawnAid.AskOf(player) == ask);
		}

		/// <summary>
		/// Gets the key's line for taking what the viking brought, for its hover text while it has brought the player
		/// food (see AidOffered)
		/// </summary>
		/// <param name="player">The player, or null</param>
		/// <returns>The line, or "" when it hasn't</returns>
		public string AidPrompt(Player player)
		{
			return(AidOffered(player) ? Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] Take food and potions") : "");
		}

		/// <summary>
		/// Asks the viking's owner to hand a player what it brought them (see RPC_AidTake)
		/// </summary>
		/// <param name="player">The player</param>
		private void AskForAid(Player player)
		{
			nview.InvokeRPC(AidTakeRpc, player.GetZDOID(), nview.GetZDO().GetLong(CityRespawnAid.HelperAskKey));
		}

		/// <summary>
		/// Hands a player what the viking brought them, on its owner, when it still holds their ask and they're near
		/// enough (see GiveAid)
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="playerId">The player's ZDO</param>
		/// <param name="ask">The ask the player took it for</param>
		private void RPC_AidTake(long sender, ZDOID playerId, long ask)
		{
			if (!nview.IsOwner() || humanoid.IsDead() || ask <= 0L || nview.GetZDO().GetLong(CityRespawnAid.HelperAskKey) != ask)
			{
				return;
			}
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(playerId) : null);
			Player player = ((found != null) ? found.GetComponent<Player>() : null);
			if (player == null || !AidOffered(player) || Vector3.Distance(player.transform.position, transform.position) > AidHandReach)
			{
				return;
			}
			GiveAid(player);
		}

		/// <summary>
		/// Throws a player everything the viking brought them - Each of every item (see CityRespawnAid.Items), from what
		/// it carries for them first, then its own - landing at their feet, and wishes them luck, saying so when it
		/// couldn't find everything. It's then done with their ask, and restocks its own food and meads after if it gave
		/// some of them away
		/// </summary>
		/// <param name="player">The player</param>
		private void GiveAid(Player player)
		{
			ZDO zdo = nview.GetZDO();
			long ask = zdo.GetLong(CityRespawnAid.HelperAskKey);
			ai.StopMoving();
			Face(player.transform.position);
			VikingPoses.Interact(humanoid);
			Vector3 toward = player.transform.position - transform.position;
			toward.y = 0f;
			toward = ((toward.sqrMagnitude > 0.01f) ? toward.normalized : transform.forward);
			Vector3 from = transform.position + toward * 0.5f + Vector3.up * 1.3f;
			bool shortOf = false;
			bool ownGiven = false;
			int thrown = 0;
			string[] items = CityRespawnAid.Items(CityFood.DietOf(village));
			for (int i = 0; i < items.Length; i++)
			{
				string prefab = items[i];
				CityRespawnAid.Split(AidCarried(prefab), OwnCount(prefab), out int fromCarried, out int fromOwn);
				int given = RemoveAid(prefab, fromCarried, true) + RemoveAid(prefab, fromOwn, false);
				shortOf |= (given < CityRespawnAid.Each);
				ownGiven |= (fromOwn > 0);
				if (given > 0)
				{
					ThrowAid(prefab, given, from, player, i - (items.Length - 1) * 0.5f);
					thrown += given;
				}
			}
			zdo.Set(CityRespawnAid.HelperAskKey, -ask);
			zdo.Set(CityRespawnAid.ReadyKey, false);
			if (ownGiven)
			{
				zdo.Set(CityRespawnAid.RestockKey, true);
			}
			aidStarted = false;
			string line = LineMemory.ChooseFor(humanoid, (shortOf ? RespawnAidSpeech.LuckShort : RespawnAidSpeech.Luck));
			VikingSpeech.Say(humanoid, line.Replace("{0}", player.GetPlayerName()), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			greeting = player;
			greetUntil = Time.time + TalkFaceTime;
			playerLastNear[player.GetZDOID()] = Time.time;
			Plugin.Log.LogInfo("City: " + LogName() + " throws " + player.GetPlayerName() + " " + thrown + " food and potions after their respawn" + (shortOf ? ", short of some" : "") + (ownGiven ? ", some of them its own" : ""));
			TestLog.Count("City", (shortOf ? "respawn food handed over, short of some" : "respawn food handed over"));
		}

		/// <summary>
		/// Takes items of a prefab out of the viking's inventory to give a player - those it carries for them, or its own
		/// </summary>
		/// <param name="prefab">The prefab name</param>
		/// <param name="count">How many</param>
		/// <param name="carried">True for those it carries for the player, false for its own</param>
		/// <returns>How many it took out</returns>
		private int RemoveAid(string prefab, int count, bool carried)
		{
			Inventory inventory = humanoid.GetInventory();
			int removed = 0;
			foreach (ItemDrop.ItemData item in inventory.GetAllItems().ToArray())
			{
				if (removed >= count)
				{
					break;
				}
				if (item.m_dropPrefab == null || item.m_dropPrefab.name != prefab || (carried ? !IsCarriedFor(item, CarryAid) : VikingItems.IsCarried(item)))
				{
					continue;
				}
				int taking = Mathf.Min(count - removed, item.m_stack);
				inventory.RemoveItem(item, taking);
				removed += taking;
			}
			return(removed);
		}

		/// <summary>
		/// Throws items to land at a player's feet, a little in front of them and spread out by which item they are, marked
		/// so no Viking picks them up
		/// </summary>
		/// <param name="prefab">The items' prefab name</param>
		/// <param name="count">How many</param>
		/// <param name="from">Where they leave the viking's hand</param>
		/// <param name="player">The player</param>
		/// <param name="place">Their place in the row the items land in, from its middle</param>
		private void ThrowAid(string prefab, int count, Vector3 from, Player player, float place)
		{
			ItemDrop.ItemData item = ItemOf(prefab);
			if (item == null)
			{
				return;
			}
			Vector3 toward = transform.position - player.transform.position;
			toward.y = 0f;
			toward = ((toward.sqrMagnitude > 0.01f) ? toward.normalized : player.transform.forward);
			Vector3 side = Vector3.Cross(Vector3.up, toward);
			float spread = place * AidLandApart;
			Vector3 land = player.transform.position + toward * AidLandAhead + side * spread + Vector3.up * 0.2f;
			ItemDrop drop = ItemDrop.DropItem(item, count, from, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
			if (drop == null)
			{
				return;
			}
			if (drop.m_nview != null && drop.m_nview.IsValid())
			{
				drop.m_nview.GetZDO().Set(CityRespawnAid.GiftKey, true);
			}
			Rigidbody body = drop.GetComponent<Rigidbody>();
			if (body != null)
			{
				body.linearVelocity = CityRespawnAid.ThrowVelocity(from, land, Physics.gravity.y, AidThrowTime);
			}
		}

		/// <summary>
		/// A city's Viking bringing a player who respawned in its Player House food and potions - fetching what it's
		/// short of from the city's chests (see AidSourceChest), then running to the house's door and waiting there
		/// (see AidSpot), calling to the player as it gets there and once more as they come near, until they take it (see
		/// GiveAid) or WaitHours pass. It gives up when a raid comes, or the player stops asking, leaves the city or is
		/// gone too long (see AidCheck)
		/// </summary>
		private class RespawnAidJob : Job
		{
			private readonly HashSet<Container> tried = new HashSet<Container>();
			private Container chest;
			private float actAt = -1f;
			private float missingSince = -1f;
			private bool spotFound;
			private Vector3 spot;
			private Vector3 door;
			private bool arrived;
			private float arrivedAt;
			private bool calledAgain;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The helper's life</param>
			public RespawnAidJob(VillageLife owner) : base(owner)
			{
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				if (chest != null)
				{
					return("Bringing food to a player who respawned, fetching it from a chest");
				}
				if (!arrived)
				{
					return("Bringing food to a player who respawned, on the way");
				}
				return("Bringing food to a player who respawned, waiting at the door");
			}

			/// <summary>
			/// Fetches what the helper is short of, then goes to the house's door and waits there for the player
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's done with the ask, or gave it up</returns>
			public override bool Tick(float dt)
			{
				string why = life.AidCheck(out Player player, ref missingSince);
				if (why != null)
				{
					if (why.Length > 0)
					{
						life.GiveUpAid(why);
					}
					return(true);
				}
				ZDO zdo = life.nview.GetZDO();
				if (!zdo.GetBool(CityRespawnAid.ReadyKey))
				{
					return(Fetch(dt, zdo));
				}
				if (!spotFound)
				{
					spotFound = life.AidSpot(player, out spot, out door);
					if (!spotFound)
					{
						life.GiveUpAid("the city has no Player House");
						return(true);
					}
				}
				if (!arrived)
				{
					float distance = Utils.DistanceXZ(life.transform.position, spot);
					if (distance > AidReach)
					{
						bool far = (distance > AidRunFrom);
						if (far)
						{
							life.Hurry();
						}
						life.Go(dt, spot, AidReach, far);
						if (life.moveFailed)
						{
							life.moveFailed = false;
							life.GiveUpAid("it couldn't get to the Player House");
							return(true);
						}
						return(false);
					}
					arrived = true;
					arrivedAt = Time.time;
					life.ai.StopMoving();
					if (player != null)
					{
						life.OfferAid(player);
					}
				}
				life.ai.StopMoving();
				Worked();
				float near = ((player != null) ? Vector3.Distance(player.transform.position, life.transform.position) : float.MaxValue);
				life.Face((near <= AidFaceNear) ? player.GetEyePoint() : door);
				if (!calledAgain && near <= AidOfferNear && Time.time - arrivedAt >= AidOfferAgain)
				{
					calledAgain = true;
					life.OfferAid(player);
				}
				float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
				if (Time.time - arrivedAt > CityRespawnAid.WaitHours * CityRespawnAid.HourSeconds(dayLength))
				{
					life.GiveUpAid("the player didn't come for it within " + CityRespawnAid.WaitHours + " game hour");
					return(true);
				}
				return(false);
			}

			/// <summary>
			/// Fetches what the helper is short of, running to the nearest chest holding any of it from wherever it stands,
			/// until it has everything or no chest it hasn't been to holds what it's still short of - then it's ready to hand
			/// it over, or gives up when it has none of any of it
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="zdo">The helper's ZDO</param>
			/// <returns>True when it gave up</returns>
			private bool Fetch(float dt, ZDO zdo)
			{
				if (chest != null && !life.Usable(chest))
				{
					tried.Add(chest);
					chest = null;
					actAt = -1f;
				}
				if (chest != null)
				{
					if (actAt >= 0f)
					{
						if (Time.time >= actAt)
						{
							life.TakeAidFrom(chest);
							tried.Add(chest);
							chest = null;
							actAt = -1f;
						}
						return(false);
					}
					if (!life.AtChest(chest))
					{
						life.Hurry();
						life.GoToChest(dt, chest, true);
						if (life.moveFailed)
						{
							life.moveFailed = false;
							tried.Add(chest);
							chest = null;
						}
						return(false);
					}
					life.Face(chest.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(chest);
					actAt = Time.time + ReachTime;
					return(false);
				}
				int has = 0;
				List<string> shortOf = new List<string>();
				foreach (string prefab in CityRespawnAid.Items(CityFood.DietOf(life.village)))
				{
					has += Mathf.Min(life.AidHas(prefab), CityRespawnAid.Each);
					if (CityRespawnAid.Short(life.AidHas(prefab)) > 0)
					{
						shortOf.Add(prefab);
					}
				}
				if (shortOf.Count > 0)
				{
					chest = life.AidSourceChest(shortOf, tried);
					if (chest != null)
					{
						return(false);
					}
				}
				if (has == 0)
				{
					life.GiveUpAid("the city has none of the food and potions");
					return(true);
				}
				zdo.Set(CityRespawnAid.ReadyKey, true);
				Plugin.Log.LogInfo("City: " + life.LogName() + " has the food and potions for a player who respawned" + ((shortOf.Count > 0) ? ", but no chest had enough " + string.Join(", ", shortOf) : ""));
				return(false);
			}
		}

		/// <summary>
		/// A helper putting back in a chest the food and potions it fetched for a player and didn't hand over
		/// </summary>
		private class AidPutBackJob : Job
		{
			private readonly Container chest;
			private float actAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The helper's life</param>
			/// <param name="store">The chest</param>
			public AidPutBackJob(VillageLife owner, Container store) : base(owner)
			{
				chest = store;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Putting back food fetched for a player");
			}

			/// <summary>
			/// Walks to the chest and puts back what it carries for a player that fits - leaving a chest it can't get to
			/// alone for a while
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has, or it can't</returns>
			public override bool Tick(float dt)
			{
				if (chest == null || !life.Usable(chest))
				{
					return(true);
				}
				if (actAt >= 0f)
				{
					if (Time.time < actAt)
					{
						return(false);
					}
					Act();
					return(true);
				}
				if (!life.AtChest(chest))
				{
					life.GoToChest(dt, chest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(chest.m_nview);
						return(true);
					}
					return(false);
				}
				life.Face(chest.transform.position);
				VikingPoses.Interact(life.humanoid);
				life.ShowChestOpen(chest);
				actAt = Time.time + ReachTime;
				return(false);
			}

			/// <summary>
			/// Puts every item the helper carries for a player that fits into the chest, as the city's again
			/// </summary>
			private void Act()
			{
				if (!life.OpenChest(chest))
				{
					return;
				}
				Inventory store = chest.GetInventory();
				Inventory inventory = life.humanoid.GetInventory();
				int put = 0;
				foreach (ItemDrop.ItemData item in life.CarriedAid())
				{
					ItemDrop.ItemData plain = item.Clone();
					plain.m_customData.Remove(VikingItems.CarryKey);
					if (!store.CanAddItem(plain) || !store.AddItem(plain))
					{
						continue;
					}
					inventory.RemoveItem(item);
					if (VikingFood.IsFood(plain))
					{
						FoodLedger.In(life.village, "put back after a player's respawn", plain, plain.m_stack);
					}
					put += plain.m_stack;
				}
				if (put == 0)
				{
					life.Avoid(chest.m_nview);
				}
				Plugin.Log.LogInfo("City: " + life.LogName() + " puts back " + put + " food and potions it fetched for a player");
				TestLog.Count("City", "respawn food put back", put);
			}
		}
	}
}
