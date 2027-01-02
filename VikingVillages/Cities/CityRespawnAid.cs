using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Viking bringing food and potions to a player who respawns in its Player House after a death that drained
	/// their skills (see PLAINS_CITIES.md's Player House) - what's brought, who brings it, and the player's side: noting the
	/// death and the respawn, and keeping the ask on the player's own ZDO until it's answered, given up or no longer
	/// wanted. The Viking's side is VillageLife's (see VillageLifeRespawnAidJob)
	/// </summary>
	/// <remarks>
	/// The ask is kept on the player's ZDO, which only their own client writes, and who's answering it on the helper's
	/// ZDO, which only the helper's owner writes, so each client only ever writes its own and reads the other's
	/// </remarks>
	internal static class CityRespawnAid
	{
		/// <summary>
		/// On a player's ZDO, when they asked for food - the network time of their respawn, in ticks - or 0 while they
		/// haven't
		/// </summary>
		public static readonly int AskKey = "kriona.VikingVillages.respawnAidAsk".GetStableHashCode();

		/// <summary>
		/// On a helper's ZDO, the ask it's answering - the ask's time while it brings it, the same negated once it has
		/// handed it over or given up, so no other Viking takes it up - and the ID of the player who asked
		/// </summary>
		public static readonly int HelperAskKey = "kriona.VikingVillages.respawnAidHelperAsk".GetStableHashCode();
		public static readonly int HelperPlayerKey = "kriona.VikingVillages.respawnAidHelperPlayer".GetStableHashCode();

		/// <summary>
		/// On a helper's ZDO, that it has everything it brings, so the player may take it (see VillageLife.AidOffered)
		/// </summary>
		public static readonly int ReadyKey = "kriona.VikingVillages.respawnAidReady".GetStableHashCode();

		/// <summary>
		/// On a helper's ZDO, that it gave away food or potions of its own and restocks them from its home's food chests
		/// before going back to its duties
		/// </summary>
		public static readonly int RestockKey = "kriona.VikingVillages.respawnAidRestock".GetStableHashCode();

		/// <summary>
		/// On an item a helper threw to a player, that no Viking picks it up as loot
		/// </summary>
		public static readonly int GiftKey = "kriona.VikingVillages.respawnAidGift".GetStableHashCode();

		/// <summary>
		/// What's brought, Each of every one - cooked lox meat, cooked deer meat, bread, and the city's medium healing and
		/// stamina meads - and on the feast diet, whose deer meat is the city's stockpile, onion soup in place of the deer
		/// meat. A harbor's Vikings bring cooked seeker meat, hare meat and fish, an Ashlands city's cooked asksvin tails,
		/// volture meat and onion soup, and a Deep North city's cooked moose meat, Meat in Bread and cooked seal blubber,
		/// with major healing and medium stamina meads on either of their diets
		/// </summary>
		private static readonly string[] DeerItems = { "CookedLoxMeat", CityFood.CookedDeerMeat, "Bread", "MeadHealthMedium", "MeadStaminaMedium" };
		private static readonly string[] FeastItems = { "CookedLoxMeat", "OnionSoup", "Bread", "MeadHealthMedium", "MeadStaminaMedium" };
		private static readonly string[] MistlandsItems = { CityFood.CookedSeekerMeat, CityFood.CookedHareMeat, CityFood.CookedFish, CityBrewing.HarborHealingMead, CityBrewing.StaminaMead };
		private static readonly string[] AshlandsItems = { CityFood.CookedAsksvin, CityFood.CookedVolture, CityFood.OnionSoup, CityBrewing.HarborHealingMead, CityBrewing.StaminaMead };
		private static readonly string[] DeepNorthItems = { CityFood.CookedMoose, CityFood.MeatInBread, CityFood.CookedBlubber, CityBrewing.HarborHealingMead, CityBrewing.StaminaMead };
		internal const int Each = 2;

		/// <summary>
		/// Lists what's brought on a city's diet
		/// </summary>
		/// <param name="diet">The city's diet</param>
		/// <returns>The items' prefab names, only read</returns>
		internal static string[] Items(CityFood.Diet diet)
		{
			if (!CityFood.OnPlainsDiet(diet))
			{
				CityKind city = CityFood.CityOf(diet);
				if (city == CityKind.DeepNorth)
				{
					return(DeepNorthItems);
				}
				return((city == CityKind.Ashlands) ? AshlandsItems : MistlandsItems);
			}
			return(CityFood.OnFeasts(diet) ? FeastItems : DeerItems);
		}

		/// <summary>
		/// The most game hours an ask waits for a Viking to take it up, and a helper waits at the door for the player
		/// </summary>
		internal const float UnansweredHours = 1f;
		internal const float WaitHours = 1f;

		/// <summary>
		/// How long after respawning the local player's client looks for the Player House they're in, in seconds - the
		/// city may load a moment after they appear
		/// </summary>
		private const float SpawnLook = 15f;

		/// <summary>
		/// How far past the Player House's walls a respawn still counts as in it, in meters
		/// </summary>
		private const float HousePadding = 1f;

		/// <summary>
		/// How often the local player's client looks at its ask, in seconds
		/// </summary>
		private const float LookInterval = 1f;

		/// <summary>
		/// Who may bring the food, best first (see RankOf)
		/// </summary>
		internal enum Rank
		{
			Jarl,
			FreeTime,
			StreetPatrol
		}

		/// <summary>
		/// Whether the local player's last death drained their skills, until they respawn
		/// </summary>
		private static bool diedHard;

		/// <summary>
		/// Until when the local player's client looks for the Player House they respawned in, in Time.time seconds, or -1
		/// while it isn't looking
		/// </summary>
		private static float spawnLookUntil = -1f;

		/// <summary>
		/// The local player's ask, kept here as well as on their ZDO so it carries over to their next body should they die
		/// again before it's answered, or 0 for none
		/// </summary>
		private static long localAsk;

		/// <summary>
		/// When a Viking was last seen answering the local player's ask, or when it was made, in Time.time seconds
		/// </summary>
		private static float answeredSeenAt;

		/// <summary>
		/// When the local player's client next looks at its ask
		/// </summary>
		private static float nextLook;

		/// <summary>
		/// Notes how the local player died - whether the death drained their skills, the player not being under the
		/// game's No Skill Drain
		/// </summary>
		/// <param name="drained">True when it did</param>
		public static void NoteDeath(bool drained)
		{
			diedHard = drained;
		}

		/// <summary>
		/// Notes that the local player respawned, so the client looks for the Player House they're in after a death that
		/// drained their skills
		/// </summary>
		public static void NoteSpawned()
		{
			if (diedHard)
			{
				spawnLookUntil = Time.time + SpawnLook;
			}
			diedHard = false;
		}

		/// <summary>
		/// Gets a player's ask (see AskKey)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The ask, or 0 for none</returns>
		public static long AskOf(Player player)
		{
			ZNetView view = ((player != null) ? player.m_nview : null);
			return((view != null && view.IsValid()) ? view.GetZDO().GetLong(AskKey) : 0L);
		}

		/// <summary>
		/// Checks whether a Viking is answering an ask now - not one it has handed over or given up
		/// </summary>
		/// <param name="zdo">The Viking's ZDO</param>
		/// <returns>True when it is</returns>
		public static bool Helping(ZDO zdo)
		{
			return(zdo != null && zdo.GetLong(HelperAskKey) > 0L);
		}

		/// <summary>
		/// Checks whether a Viking's ZDO shows it answering, or done with, a player's ask
		/// </summary>
		/// <param name="zdo">The Viking's ZDO</param>
		/// <param name="playerId">The player's ID</param>
		/// <param name="ask">The ask</param>
		/// <param name="done">Set to whether it has handed it over or given up</param>
		/// <returns>True when it's on that ask</returns>
		public static bool OnAsk(ZDO zdo, long playerId, long ask, out bool done)
		{
			long held = ((zdo != null) ? zdo.GetLong(HelperAskKey) : 0L);
			done = (held < 0L);
			return(ask != 0L && held != 0L && System.Math.Abs(held) == ask && zdo.GetLong(HelperPlayerKey) == playerId);
		}

		/// <summary>
		/// How near the player the Jarl has to be to bring the food as the Jarl, in meters - farther away, they're ranked
		/// like any other Viking
		/// </summary>
		internal const float JarlReach = 40f;

		/// <summary>
		/// Works out who may bring the food - the Jarl within JarlReach of the player unless hosting a Dvergr envoy, asleep
		/// or at a ceremony, a PC Viking with free time doing nothing it can't leave, or a Watch Viking on its shift
		/// patrolling the streets, and nobody else
		/// </summary>
		/// <param name="jarl">Whether it's the city's Jarl</param>
		/// <param name="jarlBusy">Whether the Jarl is hosting a Dvergr envoy or at a ceremony</param>
		/// <param name="asleep">Whether it's asleep or its schedule has it in bed</param>
		/// <param name="npc">Whether it's an NPC Viking</param>
		/// <param name="activity">What its schedule has it doing</param>
		/// <param name="streetPatrol">Whether it's on the Watch patrolling the streets today</param>
		/// <param name="leavable">Whether what it's doing is something it may leave for this</param>
		/// <param name="distance">How far it is from the player, in meters</param>
		/// <returns>Its rank, or null when it may not</returns>
		internal static Rank? RankOf(bool jarl, bool jarlBusy, bool asleep, bool npc, CitySchedule.Activity? activity, bool streetPatrol, bool leavable, float distance)
		{
			if (asleep || !activity.HasValue)
			{
				return(null);
			}
			if (jarl && distance <= JarlReach)
			{
				return((jarlBusy || activity.Value == CitySchedule.Activity.Celebrate) ? (Rank?)null : Rank.Jarl);
			}
			if (!leavable)
			{
				return(null);
			}
			if (!npc && activity.Value == CitySchedule.Activity.Free)
			{
				return(Rank.FreeTime);
			}
			return((streetPatrol && activity.Value == CitySchedule.Activity.Work) ? Rank.StreetPatrol : (Rank?)null);
		}

		/// <summary>
		/// Checks whether one Viking who may bring the food is picked over another - a better rank first, then the one
		/// nearer the player
		/// </summary>
		/// <param name="rank">The one's rank</param>
		/// <param name="distance">How far the one is from the player, in meters</param>
		/// <param name="otherRank">The other's rank</param>
		/// <param name="otherDistance">How far the other is from the player, in meters</param>
		/// <returns>True when the one is picked</returns>
		internal static bool Before(Rank rank, float distance, Rank otherRank, float otherDistance)
		{
			if (rank != otherRank)
			{
				return(rank < otherRank);
			}
			return(distance < otherDistance);
		}

		/// <summary>
		/// Works out how many more of an item a helper needs to bring Each
		/// </summary>
		/// <param name="have">How many it has, carried for the player or of its own</param>
		/// <returns>How many it's short of</returns>
		internal static int Short(int have)
		{
			return(Mathf.Max(0, Each - have));
		}

		/// <summary>
		/// Works out how a helper gives an item - the ones it carries for the player first, then its own, up to Each
		/// </summary>
		/// <param name="carried">How many it carries for the player</param>
		/// <param name="own">How many it has of its own</param>
		/// <param name="fromCarried">Set to how many it gives of those it carries for the player</param>
		/// <param name="fromOwn">Set to how many it gives of its own</param>
		internal static void Split(int carried, int own, out int fromCarried, out int fromOwn)
		{
			fromCarried = Mathf.Clamp(carried, 0, Each);
			fromOwn = Mathf.Clamp(own, 0, Each - fromCarried);
		}

		/// <summary>
		/// Works out how long a game hour lasts, in seconds
		/// </summary>
		/// <param name="dayLength">How long a game day lasts, in seconds</param>
		/// <returns>The seconds</returns>
		internal static float HourSeconds(float dayLength)
		{
			return(dayLength / 24f);
		}

		/// <summary>
		/// Works out the speed to throw an item at so it lands on a spot after a time, falling the way the game's
		/// physics has it fall
		/// </summary>
		/// <param name="from">Where it leaves the hand</param>
		/// <param name="to">Where it lands</param>
		/// <param name="gravity">The world's gravity, down being negative</param>
		/// <param name="time">How long it flies, in seconds</param>
		/// <returns>The speed</returns>
		internal static Vector3 ThrowVelocity(Vector3 from, Vector3 to, float gravity, float time)
		{
			Vector3 across = to - from;
			return(new Vector3(across.x / time, across.y / time - 0.5f * gravity * time, across.z / time));
		}

		/// <summary>
		/// Looks after the local player's ask - asking once they've respawned in a city's Player House after a death that
		/// drained their skills, and dropping the ask once a Viking has handed it over or given up, once no Viking has taken
		/// it up for UnansweredHours, and as they leave the city or a raid comes to it - call it from the plugin's Update
		/// </summary>
		public static void UpdateLocal()
		{
			Player player = Player.m_localPlayer;
			if (Time.time < nextLook || player == null || player.m_nview == null || !player.m_nview.IsValid() || player.IsDead())
			{
				return;
			}
			nextLook = Time.time + LookInterval;
			Village city = Village.Find(player.transform.position);
			bool inCity = (city != null && city.IsCity() && city.Contains(player.transform.position));
			if (spawnLookUntil >= 0f)
			{
				if (inCity && localAsk == 0L && InPlayerHouse(city, player.transform.position))
				{
					spawnLookUntil = -1f;
					Ask(player, city);
				}
				else if (Time.time >= spawnLookUntil)
				{
					spawnLookUntil = -1f;
				}
			}
			if (localAsk == 0L)
			{
				return;
			}
			ZDO zdo = player.m_nview.GetZDO();
			// The ask carries over to the player's next body should they die again before it's answered
			if (zdo.GetLong(AskKey) != localAsk)
			{
				zdo.Set(AskKey, localAsk);
			}
			string why = WhyDropped(player, city, inCity);
			if (why != null)
			{
				Plugin.Log.LogInfo("City: " + player.GetPlayerName() + "'s ask for food after respawning ends - " + why);
				localAsk = 0L;
				zdo.Set(AskKey, 0L);
			}
		}

		/// <summary>
		/// Asks the city's Vikings for food, noting the ask on the player's ZDO
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="city">The city</param>
		private static void Ask(Player player, Village city)
		{
			localAsk = NetTime.Now();
			answeredSeenAt = Time.time;
			player.m_nview.GetZDO().Set(AskKey, localAsk);
			Plugin.Log.LogInfo("City: " + player.GetPlayerName() + " respawned in the Player House of " + VillageNames.Get(city) + " after a death that drained their skills, and a Viking brings them food");
			TestLog.Count("City", "respawn food asked for");
		}

		/// <summary>
		/// Checks whether a point is in a city's Player House
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		private static bool InPlayerHouse(Village city, Vector3 point)
		{
			return(CityPlayerHouse.Find(city, out VillagePaths.House house) && Village.InHouse(house, point, HousePadding));
		}

		/// <summary>
		/// Works out why the local player's ask is dropped - a Viking has handed it over or given up, none has taken it up
		/// for UnansweredHours, they've left the city, or a raid has come to it
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="city">The city they're in, or null</param>
		/// <param name="inCity">Whether they're inside it</param>
		/// <returns>Why, or null while it stands</returns>
		private static string WhyDropped(Player player, Village city, bool inCity)
		{
			if (!inCity)
			{
				return("they left the city");
			}
			if (VillageRaids.On(city))
			{
				return("a raid came to the city");
			}
			long id = player.GetPlayerID();
			foreach (VillageLife life in VillageLife.All)
			{
				ZNetView view = ((life != null) ? life.GetComponent<ZNetView>() : null);
				if (view == null || !view.IsValid() || !OnAsk(view.GetZDO(), id, localAsk, out bool done))
				{
					continue;
				}
				if (done)
				{
					return("a Viking handed it over or gave up");
				}
				answeredSeenAt = Time.time;
			}
			float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			if (Time.time - answeredSeenAt > UnansweredHours * HourSeconds(dayLength))
			{
				return("no Viking took it up");
			}
			return(null);
		}
	}
}
