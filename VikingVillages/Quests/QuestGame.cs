using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out what happens on a village's quest from the game - the vikings' tools, skills and room to carry, the
	/// rocks and trees they work, and the world's resource and durability rates - with QuestSim doing the sums
	/// </summary>
	/// <remarks>
	/// The quest as a whole is worked out as it sets out (see Prepare): how long the work takes, what each viking brings
	/// home, how worn its tool comes back, and how a fight with what it kills goes. What happens to each viking - its harm,
	/// what it eats and drinks, and how its skills rise - is worked out as it leaves (see OutcomeFor), from what it
	/// took along
	/// </remarks>
	internal static class QuestGame
	{
		/// <summary>
		/// The weight and slots a viking keeps free for the food and potions it takes along, when working out what it can
		/// carry home
		/// </summary>
		private const float SupplyWeight = 12f;
		private const int SupplySlots = 3;

		/// <summary>
		/// How much damage breaks off one of an item when its rock or tree can't be read
		/// </summary>
		private const float DefaultHealthPerUnit = 30f;

		/// <summary>
		/// The most foods and healing potions a viking takes along on a quest
		/// </summary>
		public const int FoodMax = 9;
		public const int PotionMax = 2;

		/// <summary>
		/// Finds the way a quest gets the item it's for
		/// </summary>
		/// <param name="book">Every way to get each item</param>
		/// <param name="kind">The quest</param>
		/// <param name="item">The item, or ""</param>
		/// <returns>The way, or a bare one for the quest when the book has none</returns>
		public static ResourceSource SourceFor(ResourceBook book, QuestKind kind, string item)
		{
			ResourceSource source = ((book != null && item.Length > 0) ? book.SourcesOf(item).Find((ResourceSource candidate) => candidate.Kind == SourceKind.Quest && candidate.Quest == kind) : null);
			return(source ?? new ResourceSource { Kind = SourceKind.Quest, Quest = kind });
		}

		/// <summary>
		/// Finds the loaded vikings of a quest, in the order of its members
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The quest</param>
		/// <returns>The vikings, or null when one of them isn't loaded here</returns>
		public static List<Humanoid> Members(Village village, QuestRecord record)
		{
			List<Humanoid> found = new List<Humanoid>();
			List<Character> vikings = village.Vikings();
			foreach (string member in record.Members)
			{
				Humanoid humanoid = vikings.Find((Character viking) => viking != null && !viking.IsDead() && viking.m_nview != null && viking.m_nview.IsValid() && VikingIdentity.Get(viking.m_nview.GetZDO()) == member) as Humanoid;
				if (humanoid == null)
				{
					return(null);
				}
				found.Add(humanoid);
			}
			return(found);
		}

		/// <summary>
		/// Gets the village biome a quest's target is picked by - the village's own, or for a quest harder than that,
		/// which its vikings go on in better gear, the easiest that goes on it
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <param name="villageBiome">The village's biome, by VikingGear's order</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int TargetsFrom(QuestKind kind, string item, int villageBiome)
		{
			ResourceBook book = ResourceBookGame.Get();
			QuestRule rule = ((book != null) ? book.RuleOf(kind) : null);
			return((rule != null) ? Mathf.Max(villageBiome, rule.BiomeFor(SourceFor(book, kind, item ?? ""))) : villageBiome);
		}

		/// <summary>
		/// Gets the biome a quest is dangerous by - where it works: the biome a hunt or foraging works in, the trees'
		/// biome for chopping trees, the boulders' for mining stone (see QuestTargets.StoneBiome), the biome of the village
		/// food or barley is bought at (see FoodTrade.SellsIn), and the camp's biome of the trader treasure is sold to or something is bought from -
		/// Haldor's, in the Black Forest, whatever the quest buys from him, and the Bog Witch's, in the Swamp - or for the
		/// rest, which go to a place of their own biome, the hardest of the quest's and its item's easiest biomes
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <param name="villageBiome">The village's biome, by VikingGear's order</param>
		/// <param name="roadBiome">The biome its road goes to, by VikingGear's order, or -1 when it isn't known</param>
		/// <param name="ruleBiome">The hardest of the quest's and its item's easiest biomes</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int QuestBiomeOf(QuestKind kind, string item, int villageBiome, int roadBiome, int ruleBiome)
		{
			switch (kind)
			{
				case QuestKind.Hunt:
				case QuestKind.Forage:
					return(QuestLoot.WorksIn(kind, item, villageBiome, roadBiome));
				case QuestKind.ChopTrees:
				case QuestKind.MineStone:
					return(QuestTargets.BiomeOf(kind, item, villageBiome));
				case QuestKind.TradeFood:
				case QuestKind.BuyBarley:
				case QuestKind.BuySupplies:
					return(FoodTrade.SellsIn(kind, roadBiome, villageBiome) ? roadBiome : FoodTrade.TradeBiome(kind, villageBiome));
				case QuestKind.SellTreasure:
				case QuestKind.SellExcess:
				case QuestKind.BuyCirclet:
				case QuestKind.BuyBelt:
				case QuestKind.BuyWiderPockets:
				case QuestKind.BuyDeeperPockets:
				case QuestKind.BuyBarrelHoops:
				case QuestKind.BuyYmirFlesh:
				case QuestKind.BuyFireworks:
				case QuestKind.BuySpice:
				case QuestKind.BuyMistlandsSpice:
				case QuestKind.BuyAshlandsSpice:
				case QuestKind.BuyDeepNorthSpice:
				case QuestKind.BuyBait:
					return((roadBiome >= 0) ? roadBiome : QuestTargets.BiomeOf(kind, item, villageBiome));
				default:
					return(ruleBiome);
			}
		}

		/// <summary>
		/// Why a quest doesn't go when nothing it would bring home is wanted (see Prepare)
		/// </summary>
		public const string NothingWanted = "nothing it would bring home is wanted";

		/// <summary>
		/// Takes the boss drops out of what a quest finds, which aren't carried but go into the village's hidden store
		/// (see BossStore)
		/// </summary>
		/// <param name="found">What it finds, by prefab name, left without them</param>
		/// <returns>Each boss drop's prefab name and how many, in order of their names</returns>
		internal static List<KeyValuePair<string, int>> TakeBossDrops(Dictionary<string, int> found)
		{
			List<KeyValuePair<string, int>> drops = new List<KeyValuePair<string, int>>();
			List<string> items = new List<string>(found.Keys);
			items.Sort(System.StringComparer.Ordinal);
			foreach (string item in items)
			{
				if (BossStore.IsBossDrop(item))
				{
					drops.Add(new KeyValuePair<string, int>(item, found[item]));
					found.Remove(item);
				}
			}
			return(drops);
		}

		/// <summary>
		/// Leaves behind what a quest finds that its village wouldn't keep - past the stacks it keeps, or a city's chests
		/// have room for, of something its vikings don't use, or what summons a boss (see VillageLife.KeepRoom) - so they
		/// don't carry it home only to drop it outside the village again, never leaving behind the item the quest is for,
		/// or a boss drop, which goes into the village's hidden store (see BossStore). Of ancient seeds, it brings home
		/// only those the store has a use for, even on a quest for them (see BossStore.SeedRoom)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The quest</param>
		/// <param name="found">What it finds, by prefab name, cut down to what the village keeps</param>
		private static void LeaveUnwanted(Village village, QuestRecord record, Dictionary<string, int> found)
		{
			foreach (string item in new List<string>(found.Keys))
			{
				bool seeds = (item == BossStore.Seed);
				if (!seeds && (item == record.Item || BossStore.IsBossDrop(item)))
				{
					continue;
				}
				int room = (seeds ? BossStore.SeedRoom(record.Kind, ResourceBookGame.Get(), VillageLife.HoldingsOf(village).Count(item)) : VillageLife.KeepRoom(village, item));
				if (found[item] <= room)
				{
					continue;
				}
				TestLog.Count("Left behind on quests", item, found[item] - room);
				if (room <= 0)
				{
					found.Remove(item);
				}
				else
				{
					found[item] = room;
				}
			}
		}

		/// <summary>
		/// Checks whether a forage picks only as many of what it's after as the village wants (see
		/// QuestRules.ForagePicksFor and QuestLoot.CapHaul) - every forage for a plant, but a stranded village's forage
		/// for wood, which brings home all the branches it finds, the stone axe's wood being the least it wants, and a
		/// forage for flint, which brings home all it finds for the gear that takes it next
		/// </summary>
		/// <param name="record">The quest</param>
		/// <returns>True when it does</returns>
		internal static bool CapsForage(QuestRecord record)
		{
			return(record.Kind == QuestKind.Forage && record.Item.Length > 0 && record.Item != QuestLoot.BranchWood && record.Item != QuestLoot.Flint && record.Amount > 0);
		}

		/// <summary>
		/// Works out a quest as it sets out - for one that takes a tool, how much of its item the vikings can carry home
		/// between them and how long their tools take to get it, wearing each tool; and what else it brings back (see
		/// QuestLoot), leaving behind what the village wouldn't keep (see LeaveUnwanted), and not going at all when
		/// nothing it would bring home is wanted - then shares what it finds out among the vikings by their room, works out a fight with the creatures
		/// the quest kills, if any, and the harm it does each viking (see QuestFightGame), and when it's due back. When
		/// the village's cart may go along, its room counts toward what they bring home, and it goes when it ends up
		/// holding anything (see CartRules.ShareWithCart) - pulled by the first of them, and slowing the trip home by its
		/// load (see CartRules.Slowdown)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The quest, its plans and due time filled in</param>
		/// <param name="source">The way the quest gets its item</param>
		/// <param name="there">How long the trip there takes, in seconds</param>
		/// <param name="back">How long the trip back takes, in seconds</param>
		/// <param name="roadBiome">The biome the road goes to, by VikingGear's order, or -1 when it isn't known</param>
		/// <param name="sails">Whether it sails from the village</param>
		/// <param name="cartAllowed">Whether the village's cart may go along</param>
		/// <param name="why">Set to why it doesn't go, or "" when it does</param>
		/// <returns>False when one of its vikings isn't loaded here, or nothing it would bring home is wanted</returns>
		public static bool Prepare(Village village, QuestRecord record, ResourceSource source, float there, float back, int roadBiome, bool sails, bool cartAllowed, out string why)
		{
			why = "";
			List<Humanoid> members = Members(village, record);
			ResourceBook book = ResourceBookGame.Get();
			QuestRule rule = ((book != null) ? book.RuleOf(record.Kind) : null);
			if (members == null || rule == null)
			{
				why = "its vikings aren't all here";
				return(false);
			}
			bool flies = QuestFlight.OnlyFlies(record.Kind);
			if (flies && HarborValkyries.Ready(village) < members.Count)
			{
				why = "no valkyrie is home and well enough for each of its vikings to ride";
				return(false);
			}
			int biome = TargetsFrom(record.Kind, record.Item, VillageCooking.VillageBiome(village));
			record.QuestBiome = QuestBiomeOf(record.Kind, record.Item, biome, roadBiome, rule.BiomeFor(source));
			record.Wanted = rule.VikingsFor(biome);
			record.Plans.Clear();
			record.Professions.Clear();
			List<CarrySpace> spaces = new List<CarrySpace>();
			for (int i = 0; i < members.Count; i++)
			{
				ZDO zdo = members[i].m_nview.GetZDO();
				record.Professions.Add(CityProfessions.RoleOf(zdo));
				record.Plans.Add(new MemberPlan());
				ItemDrop.ItemData hook = ((i < record.Hooks.Count && record.Hooks[i] && !VikingGear.HasHook(members[i].GetInventory())) ? ItemData(VikingGear.HookPrefab) : null);
				spaces.Add(SpaceOf(members[i], ToolItem(record.Tools[i]), record.QuestBiome, hook));
			}
			// The powers it uses out there (see QuestPowers) - kept for the work when its vikings know one it calls for, and
			// Moder's used on the way there when they don't
			PowerTimeline powers = TimelineOf(members, record.SetOutAt);
			FightResult plain = QuestFightGame.Fight(record.Kind, record.QuestBiome, members, village);
			List<int> fightPowers = ((plain != null) ? QuestFightGame.PowersFor(record.Kind, members.Count, plain) : new List<int>());
			bool farmingFinds = (QuestLoot.FindSkill(record.Kind, record.Item) == Skills.SkillType.Farming);
			List<int> wanted = QuestPowers.Wanted(fightPowers, source.Tool != ToolKind.None && record.Item.Length > 0, farmingFinds);
			bool keepPowers = QuestPowers.CanUse(wanted, powers.Users);
			// Moder's wind gets no one along faster on a valkyrie
			float thereTaken = ((keepPowers || flies) ? there : powers.Stretch(VikingPowers.Moder, 0f, there, ModerTravel.TripBoost));
			int cartSlots = (cartAllowed ? VillageCarts.Slots() : 0);
			float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 0f);
			float daylight = ((EnvMan.instance != null) ? QuestRules.Daylight(EnvMan.instance.GetDayFraction(), dayLength, sails) : float.MaxValue);
			bool byNight = (EnvMan.instance != null && QuestRules.BoundByNight(record.Kind, there, back, dayLength, sails));
			record.ByNight = byNight;
			float backMost = back;
			if (byNight && cartSlots > 0)
			{
				// Pulling the cart, the daylight has to last for hooking it up and a road home slowed by a full load - and
				// when that leaves too little for the work, the cart stays home
				float cartDaylight = daylight - QuestRules.CartLeaveExtra;
				float cartBack = back * CartRules.Slowdown(CartRules.FullWeight);
				if (QuestRules.WorkBeforeNight(cartDaylight, there, cartBack) >= QuestRules.LeastWork(record.Kind))
				{
					daylight = cartDaylight;
					backMost = cartBack;
				}
				else
				{
					cartSlots = 0;
				}
			}
			List<CarrySpace> roomy = ((cartSlots > 0 && members.Count > 0) ? CartRules.Pooled(spaces, cartSlots) : spaces);
			Dictionary<string, int> found = new Dictionary<string, int>();
			float work = (byNight ? QuestRules.WorkBeforeNight(daylight, there, backMost) : float.MaxValue);
			float active = QuestRules.ActiveSeconds(record.Kind);
			if (source.Tool != ToolKind.None && record.Item.Length > 0)
			{
				// Chopping trees stops in time to be home before night
				active += Gather(village, record, source, members, roomy, found, (byNight ? Mathf.Max(QuestRules.TreesLeastSeconds, work - active) : float.MaxValue), (keepPowers && wanted.Contains(VikingPowers.Elder)) ? powers : null, thereTaken);
			}
			int offered = rule.OfferingCount;
			if (record.Kind == QuestKind.BlastGold)
			{
				offered = Blast(record, roomy, found, rule.OfferingCount);
			}
			int most = 0;
			if (record.Kind == QuestKind.Hunt)
			{
				most = Mathf.Max(QuestRules.HuntKillsLeast, (byNight ? QuestRules.HuntKillsBeforeNight(daylight, there, backMost) : QuestRules.HuntKillsMost));
			}
			else if (record.Kind == QuestKind.Forage)
			{
				most = Mathf.Max(QuestRules.ForagePicksLeast, (byNight ? QuestRules.ForagePicksBeforeNight(daylight, there, backMost) : QuestRules.ForagePicksMost));
				if (CapsForage(record))
				{
					most = QuestRules.ForagePicksFor(record.Amount, members.Count, QuestLoot.FruitPerPick(record.Item)[0], most);
				}
			}
			// Yagluth's power raises the Farming that what foraging finds goes by, for the share of the work it's on them
			float farmingLevels = 0f;
			if (keepPowers && farmingFinds && wanted.Contains(VikingPowers.Yagluth))
			{
				float window = ((record.Kind == QuestKind.Forage) ? most * QuestRules.ForagePickSeconds : QuestRules.ActiveSeconds(record.Kind));
				float share = powers.UseThrough(new List<int> { VikingPowers.Yagluth }, thereTaken, thereTaken + window)[0];
				farmingLevels = share * SkillLevelsOf(VikingPowers.Yagluth, Skills.SkillType.Farming);
			}
			if (record.Kind == QuestKind.CollectSap)
			{
				// It brings home what the extractors hold by the time it gets to them (see SapExtractors.Empty)
				record.Amount = SapExtractors.Of(village, record.SetOutAt + NetTime.Ticks(thereTaken)).Ready;
				if (record.Amount <= 0)
				{
					why = NothingWanted;
					return(false);
				}
			}
			// A trade's goods are bought only once it's there, and never go in the cart (see TradeFor)
			int taken = QuestLoot.Roll(village, record, members, (ResourceBook.IsTrade(record.Kind) ? spaces : roomy), most, found, roadBiome, farmingLevels);
			if (ResourceBook.BuysAtVillage(record.Kind) && record.Amount <= 0)
			{
				why = NothingWanted;
				return(false);
			}
			if (CapsForage(record))
			{
				int cut = QuestLoot.CapHaul(found, record.Item, record.Amount);
				if (cut > 0)
				{
					TestLog.Count("Left behind on quests", record.Item, cut);
				}
			}
			BossItems.SellTotems(found);
			LeaveUnwanted(village, record, found);
			// A quest that would bring home nothing the village wants isn't needed - but for a trade, worked out from what
			// its vikings take along
			if (found.Count == 0 && !ResourceBook.IsTrade(record.Kind))
			{
				why = NothingWanted;
				return(false);
			}
			if (rule.Offering.Length > 0 && offered > 0 && record.Plans.Count > 0)
			{
				// The first of them takes along what the quest uses up there, from the village's chests
				record.Plans[0].Spend.Add(new KeyValuePair<string, int>(rule.Offering, offered));
			}
			if (record.Kind == QuestKind.Hunt)
			{
				// A hunt takes as long as its busiest hunter's prey take
				active = taken * QuestRules.HuntKillSeconds;
			}
			else if (record.Kind == QuestKind.Forage)
			{
				active = most * QuestRules.ForagePickSeconds;
			}
			else if (record.Kind == QuestKind.FetchHook)
			{
				// It flies on from spire to spire until it finds a hook
				active += (taken - 1) * SpireHooks.NextSeconds;
			}
			// A boss drop is no item to carry, as it goes into the village's hidden store as the first of them comes home
			List<KeyValuePair<string, int>> bossDrops = TakeBossDrops(found);
			List<KeyValuePair<string, int>> ordered = Ordered(found, record.Item);
			Dictionary<string, int> cartShare = null;
			List<Dictionary<string, int>> shares = ((roomy != spaces) ? CartRules.ShareWithCart(ordered, record.Item, spaces, cartSlots, WeightOf, StackOf, out cartShare) : QuestSim.Share(ordered, spaces, WeightOf, StackOf));
			if (cartShare != null && cartShare.Count > 0 && record.Plans.Count > 0)
			{
				// The first of them pulls the cart, which slows them on the way home by what it holds
				record.Plans[0].CartLoot = Ordered(cartShare, record.Item);
				float load = CartRules.WeightOf(cartShare, WeightOf);
				back *= CartRules.Slowdown(load);
				Plugin.Log.LogInfo("Quest: " + record.Kind + " takes the village's cart along, bringing home " + load.ToString("F0") + " weight in it");
			}
			for (int i = 0; i < members.Count; i++)
			{
				record.Plans[i].Loot = Ordered(shares[i], record.Item);
				if (ResourceBook.IsTrade(record.Kind) && record.Plans[i].Spend.Count > 0)
				{
					// What a trade brings home is worked out again as the viking leaves, from what it really took along
					record.Plans[i].Loot = PlannedTrade(record, record.Plans[i].Spend);
				}
			}
			if (record.Plans.Count > 0)
			{
				record.Plans[0].Loot.AddRange(bossDrops);
			}
			FightResult fight = plain;
			if (plain != null && keepPowers && fightPowers.Count > 0)
			{
				float[] covered = powers.UseThrough(fightPowers, thereTaken, thereTaken + plain.Seconds);
				Dictionary<int, float> on = new Dictionary<int, float>();
				for (int i = 0; i < fightPowers.Count; i++)
				{
					on[fightPowers[i]] = covered[i];
				}
				fight = (QuestFightGame.Fight(record.Kind, record.QuestBiome, members, village, on) ?? plain);
			}
			if (fight != null)
			{
				// The work there takes as long as the fight, when that's longer than the quest's usual work
				active = Mathf.Max(active, fight.Seconds);
				for (int i = 0; i < members.Count; i++)
				{
					record.Plans[i].FightHarm = fight.Harms[i];
					record.Plans[i].BareFightHarm = fight.BareHarms[i];
				}
				LogFight(record, members, fight, active);
			}
			record.ActiveSeconds = active;
			// Once the work is done, those still ready use Moder's power to get home sooner
			float backTaken = (flies ? back : powers.Stretch(VikingPowers.Moder, thereTaken + active, back, ModerTravel.TripBoost));
			NotePowers(record, members, powers, there, thereTaken, active, back, backTaken);
			float seconds = QuestRules.Duration(thereTaken, backTaken, active, Random.Range(-1f, 1f));
			record.Due = record.SetOutAt + NetTime.Ticks(seconds);
			return(true);
		}

		/// <summary>
		/// Makes the timeline of the forsaken powers a quest's vikings use out there (see PowerTimeline), from when it
		/// sets out
		/// </summary>
		/// <param name="members">The vikings</param>
		/// <param name="setOutAt">When it sets out, in ZNet time ticks</param>
		/// <returns>The timeline</returns>
		private static PowerTimeline TimelineOf(List<Humanoid> members, long setOutAt)
		{
			List<PowerTimeline.User> users = new List<PowerTimeline.User>();
			foreach (Humanoid member in members)
			{
				ZDO zdo = ((member.m_nview != null && member.m_nview.IsValid()) ? member.m_nview.GetZDO() : null);
				users.Add((zdo != null) ? VikingPowers.UserOf(zdo, setOutAt) : new PowerTimeline.User());
			}
			return(new PowerTimeline(users));
		}

		/// <summary>
		/// Works out how many levels a power adds to a skill, by the game's own effect (see SE_Stats.ModifySkillLevel)
		/// </summary>
		/// <param name="power">The power, by index in VikingPowers.Names</param>
		/// <param name="skill">The skill</param>
		/// <returns>The levels, 0 when ObjectDB isn't loaded</returns>
		private static float SkillLevelsOf(int power, Skills.SkillType skill)
		{
			SE_Stats stats = VikingPowers.Stats(power);
			float levels = 0f;
			if (stats != null)
			{
				stats.ModifySkillLevel(skill, ref levels);
			}
			return(levels);
		}

		/// <summary>
		/// Works out how much harder a power has a tool hit (see SE_Stats.ModifyAttack)
		/// </summary>
		/// <param name="power">The power, by index in VikingPowers.Names</param>
		/// <param name="tool">The kind of tool</param>
		/// <returns>The share more, 0 when ObjectDB isn't loaded</returns>
		private static float ToolBoostOf(int power, ToolKind tool)
		{
			SE_Stats stats = VikingPowers.Stats(power);
			if (stats == null)
			{
				return(0f);
			}
			return((tool == ToolKind.Pickaxe) ? stats.m_percentigeDamageModifiers.m_pickaxe : stats.m_percentigeDamageModifiers.m_chop);
		}

		/// <summary>
		/// Notes on a quest what the forsaken powers its vikings use out there do - when each one's cooldown ends after
		/// using one, every power on them, how long Moder's power has left on them as they're back, the stretches the
		/// Elder's power heals them faster and how much faster Moder's power gets them along the roads there and back -
		/// and logs the powers used
		/// </summary>
		/// <param name="record">The quest, its plans made</param>
		/// <param name="members">Its vikings</param>
		/// <param name="powers">The powers they use</param>
		/// <param name="there">How long the road there takes without Moder's power, in seconds</param>
		/// <param name="thereTaken">How long it takes them</param>
		/// <param name="active">How long the work there takes, in seconds</param>
		/// <param name="back">How long the road back takes without Moder's power, in seconds</param>
		/// <param name="backTaken">How long it takes them</param>
		private static void NotePowers(QuestRecord record, List<Humanoid> members, PowerTimeline powers, float there, float thereTaken, float active, float back, float backTaken)
		{
			float end = thereTaken + active + backTaken;
			record.PowersFelt = powers.Felt();
			record.ModerLeft = Mathf.Max(0f, powers.Until(VikingPowers.Moder) - end);
			record.ElderWindows.Clear();
			foreach (KeyValuePair<float, float> window in powers.Windows(VikingPowers.Elder, thereTaken, thereTaken + active))
			{
				record.ElderWindows.Add(new KeyValuePair<float, float>(window.Key - thereTaken, window.Value - thereTaken));
			}
			record.PaceThere = ((there > 0f) ? thereTaken / there : 1f);
			record.PaceBack = ((back > 0f) ? backTaken / back : 1f);
			List<string> uses = new List<string>();
			for (int i = 0; i < members.Count && i < record.Plans.Count; i++)
			{
				int user = i;
				record.Plans[i].UsedPower = powers.Uses.Exists((PowerTimeline.Use use) => use.User == user);
				record.Plans[i].PowerReady = powers.Users[i].Ready - end;
			}
			if (powers.Uses.Count == 0)
			{
				return;
			}
			foreach (PowerTimeline.Use use in powers.Uses)
			{
				uses.Add(VikingNames.Get(members[use.User]) + " " + VikingPowers.PowerName(use.Power) + "'s at " + use.At.ToString("F0") + "s");
			}
			TestLog.Count("Quests", "powers used out there", powers.Uses.Count);
			Plugin.Log.LogInfo("Quest powers: " + record.Kind + " uses " + string.Join(", ", uses) + " - " + thereTaken.ToString("F0") + "s there for " + there.ToString("F0") + "s of road, " + active.ToString("F0") + "s of work, " + backTaken.ToString("F0") + "s back for " + back.ToString("F0") + "s of road" + ((record.ModerLeft > 0f) ? ", coming home with " + record.ModerLeft.ToString("F0") + "s of Moder's power left" : ""));
		}

		/// <summary>
		/// Logs how a quest's fight is worked out to go - how long it takes, and each viking's swing, armor,
		/// block power and health, the harm the fight does it and the harm the quest's danger would have done it instead
		/// (see QuestSim.Harm), to weigh the two up against each other
		/// </summary>
		/// <param name="record">The quest, its biome and how many it takes filled in</param>
		/// <param name="members">Its vikings</param>
		/// <param name="fight">How the fight goes</param>
		/// <param name="active">How long the work there takes, in seconds</param>
		private static void LogFight(QuestRecord record, List<Humanoid> members, FightResult fight, float active)
		{
			List<string> sides = new List<string>();
			for (int i = 0; i < members.Count; i++)
			{
				Humanoid humanoid = members[i];
				VikingCore core = humanoid.GetComponent<VikingCore>();
				int gap = record.QuestBiome - ((core != null) ? core.GearBiome() : 0);
				float danger = QuestSim.HarmShare(QuestSim.Danger(record.Kind), gap, members.Count, record.Wanted, QuestRules.ActiveSeconds(record.Kind));
				float swing = ((core != null) ? core.StrikeDamage() : 0f);
				string spells = (QuestFightGame.SpellHits(humanoid, out float bolt, out float nova) ? ", Icebolt " + bolt.ToString("F0") + ", Nova " + nova.ToString("F0") : "");
				string meads = ((fight.Healed[i] > 0f) ? " after meads heal " + fight.Healed[i].ToString("F0") : "");
				sides.Add(VikingNames.Get(humanoid) + " (hits for " + swing.ToString("F0") + spells + ", armor " + humanoid.GetBodyArmor().ToString("F0") + ", block " + ((core != null) ? core.BlockPower() : 0f).ToString("F0") + ", health " + humanoid.GetMaxHealth().ToString("F0") + ") harmed by " + (fight.HarmShares[i] * 100f).ToString("F0") + "%" + meads + " - " + (danger * 100f).ToString("F0") + "% by the quest's danger");
			}
			Plugin.Log.LogInfo("Quest fight: " + record.Kind + " takes " + fight.Seconds.ToString("F0") + "s of fighting, " + active.ToString("F0") + "s there in all - " + string.Join("; ", sides));
		}

		/// <summary>
		/// Works out the vikings mining or cutting for a quest's item - as much as they can carry home between them, or as
		/// much as they get done in the time they have, each tool swinging until that's done or it wears out - and notes
		/// each one's tool, its wear and its hits. Chopping trees brings back the rest of what the trees drop too (see
		/// AddTreeLoot)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The quest, its plans filled in</param>
		/// <param name="source">The way the quest gets its item, with its tool and the rock or tree</param>
		/// <param name="members">Its vikings</param>
		/// <param name="spaces">Each viking's room</param>
		/// <param name="found">What they bring back, added to</param>
		/// <param name="most">The most time they have for it, in seconds</param>
		/// <param name="powers">The powers they use out there, when they use the Elder's for the work, which has their
		/// tools hit harder while it's on them (see ToolBoostOf), or null</param>
		/// <param name="from">When the work starts on the powers' timeline</param>
		/// <returns>How long the work takes, in seconds</returns>
		private static float Gather(Village village, QuestRecord record, ResourceSource source, List<Humanoid> members, List<CarrySpace> spaces, Dictionary<string, int> found, float most, PowerTimeline powers, float from)
		{
			List<QuestTool> tools = new List<QuestTool>();
			List<int> owners = new List<int>();
			for (int i = 0; i < members.Count; i++)
			{
				ItemDrop.ItemData tool = ToolFor(members[i], record.Tools[i], source);
				if (tool == null)
				{
					continue;
				}
				tools.Add(WorkOf(members[i], tool, source));
				owners.Add(i);
				record.Plans[i].Tool = tool.m_dropPrefab.name;
			}
			int units = QuestSim.CarryUnits(spaces, WeightOf(record.Item), StackOf(record.Item));
			string target = TargetOf(record, source);
			float unitHealth = HealthPerUnit(target, record.Item);
			float boost = ((powers != null) ? ToolBoostOf(VikingPowers.Elder, source.Tool) : 0f);
			float seconds = ((boost > 0f) ? QuestSim.Gather(units, unitHealth, tools, QuestSim.SwingSeconds, Game.m_durabilityRate).Seconds : 0f);
			if (seconds > 0f)
			{
				// Under the Elder's power their tools hit harder, as much quicker on the whole as the stretches under it
				// make the work
				float taken = powers.Stretch(VikingPowers.Elder, from, seconds, 1f + boost);
				float faster = ((taken > 0f) ? seconds / taken : 1f);
				for (int i = 0; i < tools.Count; i++)
				{
					QuestTool tool = tools[i];
					tool.Damage *= faster;
					tools[i] = tool;
				}
			}
			// They break off only as much as they have time for
			GatherResult result = QuestSim.GatherWithin(units, unitHealth, tools, QuestSim.SwingSeconds, Game.m_durabilityRate, most);
			for (int t = 0; t < owners.Count; t++)
			{
				MemberPlan plan = record.Plans[owners[t]];
				plan.ToolLeft = result.DurabilityLeft[t];
				plan.Hits = result.Hits[t];
			}
			QuestSim.Add(found, record.Item, Scale(record.Item, result.Units));
			AddTreeLoot(target, record, result.Units, found);
			return(result.Seconds);
		}

		/// <summary>
		/// Works out how a viking works with a tool on a quest - how hard each hit is at its skill, and how the tool wears
		/// </summary>
		/// <param name="member">The viking</param>
		/// <param name="tool">The tool</param>
		/// <param name="source">The way the quest gets its item, with the kind of tool it takes</param>
		/// <returns>The tool as it works</returns>
		private static QuestTool WorkOf(Humanoid member, ItemDrop.ItemData tool, ResourceSource source)
		{
			bool mines = (source.Tool == ToolKind.Pickaxe);
			float damage = (mines ? tool.GetDamage().m_pickaxe : tool.GetDamage().m_chop);
			float skill = member.GetSkillFactor(mines ? Skills.SkillType.Pickaxes : Skills.SkillType.WoodCutting) * 100f;
			return(new QuestTool { Damage = damage * QuestSim.SkillFactor(skill), Durability = tool.m_durability, Drain = tool.m_shared.m_useDurabilityDrain });
		}

		/// <summary>
		/// Works out how many of its item a quest can be expected to bring home, setting out as the vikings wake - what
		/// the creatures it kills drop on average, or what its vikings cut or mine before their tools wear out and in time
		/// to be home before night, no more than they can carry. The world's resource rate is left out, since it scales
		/// the same item alike whichever quest brings it
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The quest, its vikings and their tools picked</param>
		/// <param name="source">The way the quest gets its item</param>
		/// <param name="there">How long the road there takes, in seconds</param>
		/// <param name="back">How long the road back takes, in seconds</param>
		/// <param name="sails">Whether it sails from the village</param>
		/// <returns>How many, 0 when one of its vikings isn't loaded here</returns>
		public static float Expected(Village village, QuestRecord record, ResourceSource source, float there, float back, bool sails)
		{
			List<Humanoid> members = Members(village, record);
			if (members == null || EnvMan.instance == null)
			{
				return(0f);
			}
			int biome = QuestTargets.BiomeOf(record.Kind, record.Item, TargetsFrom(record.Kind, record.Item, VillageCooking.VillageBiome(village)));
			List<CarrySpace> spaces = new List<CarrySpace>();
			List<QuestTool> tools = new List<QuestTool>();
			for (int i = 0; i < members.Count; i++)
			{
				spaces.Add(SpaceOf(members[i], ToolItem(record.Tools[i]), biome));
				ItemDrop.ItemData tool = ((source.Tool != ToolKind.None) ? ToolFor(members[i], record.Tools[i], source) : null);
				if (tool != null)
				{
					tools.Add(WorkOf(members[i], tool, source));
				}
			}
			int room = QuestSim.CarryUnits(spaces, WeightOf(record.Item), StackOf(record.Item));
			if (source.Tool == ToolKind.None)
			{
				return(Mathf.Min(room, QuestLoot.Expected(record.Kind, members.Count, record.Item)));
			}
			float dayLength = EnvMan.instance.m_dayLengthSec;
			float most = float.MaxValue;
			if (QuestRules.BoundByNight(record.Kind, there, back, dayLength, sails))
			{
				float work = QuestRules.WorkBeforeNight(QuestRules.Daylight(QuestRules.MorningStart, dayLength, sails), there, back);
				most = Mathf.Max(QuestRules.TreesLeastSeconds, work - QuestRules.ActiveSeconds(record.Kind));
			}
			float unitHealth = HealthPerUnit(TargetIn(record.Kind, record.Item, biome, source), record.Item);
			return(QuestSim.GatherWithin(room, unitHealth, tools, QuestSim.SwingSeconds, Game.m_durabilityRate, most).Units);
		}

		/// <summary>
		/// Works out the vikings blasting gold - as much petrified tissue as they can carry home between them, from the hit
		/// areas the fewest ember charges break for it, no more charges than the quest takes along (see GoldBlasts), all of
		/// it scaled by the world's resource rate
		/// </summary>
		/// <param name="record">The quest, its plans made</param>
		/// <param name="spaces">Each viking's room</param>
		/// <param name="found">What they bring back, added to</param>
		/// <param name="most">The most ember charges they can use</param>
		/// <returns>How many ember charges they use</returns>
		private static int Blast(QuestRecord record, List<CarrySpace> spaces, Dictionary<string, int> found, int most)
		{
			string item = ((record.Item.Length > 0) ? record.Item : ResourceBook.PetrifiedTissue);
			int wanted = QuestSim.CarryUnits(spaces, WeightOf(item), StackOf(item));
			float perArea = TissuePerArea(item);
			int charges = GoldBlasts.ChargesFor(wanted, perArea, most, out int areas);
			int tissue = GoldBlasts.TissueFrom(wanted, perArea, areas);
			QuestSim.Add(found, item, Scale(item, tissue));
			Plugin.Log.LogInfo("Quest: " + record.Kind + " uses " + charges + " ember charges, breaking " + areas + " hit areas for " + tissue + " " + item);
			return(charges);
		}

		/// <summary>
		/// Reads how much of an item each hit area of a split gold vein drops on average (see GoldBlasts.VeinPieces)
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many, or GoldBlasts.DefaultTissuePerArea when the vein can't be read</returns>
		private static float TissuePerArea(string item)
		{
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(GoldBlasts.VeinPieces) : null);
			MineRock5 rock = ((prefab != null) ? prefab.GetComponent<MineRock5>() : null);
			float drops = ((rock != null) ? AverageDrops(rock.m_dropItems, item) : 0f);
			return((drops > 0f) ? drops : GoldBlasts.DefaultTissuePerArea);
		}

		/// <summary>
		/// Gets the rock or tree a quest mines or cuts for its item (see TargetIn), writing the tree to the log
		/// </summary>
		/// <param name="record">The quest, its biome filled in</param>
		/// <param name="source">The way the quest gets its item</param>
		/// <returns>The rock's or tree's prefab name, or null</returns>
		private static string TargetOf(QuestRecord record, ResourceSource source)
		{
			string target = TargetIn(record.Kind, record.Item, record.QuestBiome, source);
			if (record.Kind == QuestKind.ChopTrees)
			{
				Plugin.Log.LogInfo("Quest: " + record.Kind + " for " + record.Item + " cuts " + target + " in " + VikingGear.Get(record.QuestBiome).Biome);
			}
			return(target);
		}

		/// <summary>
		/// Gets the rock or tree a quest mines or cuts for an item in a biome - for chopping trees, the commonest tree
		/// growing there that drops the item and that the quest's axes cut (see TreeGrowth.TreeFor), so what the trees
		/// give besides it is theirs, like a fir's resin; otherwise, or when the game's trees aren't known, the one its
		/// way of getting the item names
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for</param>
		/// <param name="biome">The biome it works in, by VikingGear's order</param>
		/// <param name="source">The way the quest gets its item</param>
		/// <returns>The rock's or tree's prefab name, or null</returns>
		private static string TargetIn(QuestKind kind, string item, int biome, ResourceSource source)
		{
			return(((kind == QuestKind.ChopTrees) ? TreeGrowth.TreeFor(item, biome, source.ToolTier) : null) ?? source.ToolTarget);
		}

		/// <summary>
		/// Adds the rest of what the trees a quest cuts down drop besides its item - their resin, seeds, feathers and the
		/// like, from the standing tree and every log it falls into (see TreePieces) - rolling the whole tree's drops once
		/// for each tree it takes to cut that much of its item, and scaled by the world's resource rate. The item itself is
		/// left to the cutting, and a rock adds nothing
		/// </summary>
		/// <param name="target">The tree's prefab name</param>
		/// <param name="record">The quest</param>
		/// <param name="units">How many of its item the vikings cut</param>
		/// <param name="found">What they bring back, added to</param>
		private static void AddTreeLoot(string target, QuestRecord record, int units, Dictionary<string, int> found)
		{
			GameObject prefab = ((target != null && ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(target) : null);
			List<TreePiece> pieces = ((prefab != null) ? TreePieces(prefab) : new List<TreePiece>());
			float perTree = 0f;
			foreach (TreePiece piece in pieces)
			{
				perTree += AverageDrops(piece.Drops, record.Item);
			}
			int trees = TreesFor(units, perTree);
			if (trees <= 0)
			{
				return;
			}
			List<LootTable> loot = pieces.ConvertAll((TreePiece piece) => FromDropTable(piece.Drops));
			System.Random rng = new System.Random((record.Id + "/trees").GetHashCode());
			Dictionary<string, int> rolled = new Dictionary<string, int>();
			for (int i = 0; i < trees; i++)
			{
				foreach (LootTable table in loot)
				{
					QuestSim.Roll(table, rng, rolled);
				}
			}
			rolled.Remove(record.Item);
			foreach (KeyValuePair<string, int> entry in rolled)
			{
				QuestSim.Add(found, entry.Key, Scale(entry.Key, entry.Value));
			}
		}

		/// <summary>
		/// Works out how many trees it takes to cut so much of an item - at least one once any is cut
		/// </summary>
		/// <param name="units">How many of the item were cut</param>
		/// <param name="perTree">How many of it a whole tree gives, on average</param>
		/// <returns>How many trees, or 0 when none was cut or a tree gives none of it</returns>
		internal static int TreesFor(int units, float perTree)
		{
			if (units <= 0 || perTree <= 0f)
			{
				return(0);
			}
			return(Mathf.Max(1, Mathf.RoundToInt(units / perTree)));
		}

		/// <summary>
		/// One piece of a tree as it's cut down - the standing tree or one of its logs - with the health it takes to
		/// break and what it drops when it does
		/// </summary>
		internal class TreePiece
		{
			public float Health;
			public DropTable Drops;
		}

		/// <summary>
		/// Lists the pieces of a whole tree as it's cut down to nothing, the way the game breaks them - the standing tree,
		/// which drops as it falls (see TreeBase), its log, and each smaller log that one splits into, in turn (see
		/// TreeLog.Destroy)
		/// </summary>
		/// <param name="prefab">The standing tree's prefab</param>
		/// <returns>The pieces, none when it isn't a tree</returns>
		internal static List<TreePiece> TreePieces(GameObject prefab)
		{
			List<TreePiece> pieces = new List<TreePiece>();
			TreeBase tree = prefab.GetComponent<TreeBase>();
			if (tree == null)
			{
				return(pieces);
			}
			pieces.Add(new TreePiece { Health = tree.m_health, Drops = tree.m_dropWhenDestroyed });
			AddLogPieces(tree.m_logPrefab, pieces, 0);
			return(pieces);
		}

		/// <summary>
		/// How many times a log can split into smaller logs before the rest are left out, in case a log's smaller log
		/// splits into itself
		/// </summary>
		private const int MaxLogSplits = 4;

		/// <summary>
		/// Adds a log as a piece, and the smaller logs it splits into, one for each spot one appears at
		/// </summary>
		/// <param name="logPrefab">The log's prefab, or null</param>
		/// <param name="pieces">The pieces, added to</param>
		/// <param name="splits">How many times the logs above it have split</param>
		private static void AddLogPieces(GameObject logPrefab, List<TreePiece> pieces, int splits)
		{
			TreeLog log = ((logPrefab != null) ? logPrefab.GetComponent<TreeLog>() : null);
			if (log == null || splits > MaxLogSplits)
			{
				return;
			}
			pieces.Add(new TreePiece { Health = log.m_health, Drops = log.m_dropWhenDestroyed });
			if (log.m_subLogPrefab == null || log.m_subLogPoints == null)
			{
				return;
			}
			foreach (Transform point in log.m_subLogPoints)
			{
				AddLogPieces(log.m_subLogPrefab, pieces, splits + 1);
			}
		}

		/// <summary>
		/// Puts what was found in the order it's carried home - what the quest was for first, then the rest by name
		/// </summary>
		/// <param name="found">What was found</param>
		/// <param name="first">The item that goes first, or ""</param>
		/// <returns>Each item and how many</returns>
		private static List<KeyValuePair<string, int>> Ordered(Dictionary<string, int> found, string first)
		{
			List<KeyValuePair<string, int>> ordered = new List<KeyValuePair<string, int>>(found);
			ordered.Sort((KeyValuePair<string, int> a, KeyValuePair<string, int> b) =>
			{
				if ((a.Key == first) != (b.Key == first))
				{
					return((a.Key == first) ? -1 : 1);
				}
				return(string.CompareOrdinal(a.Key, b.Key));
			});
			return(ordered);
		}

		/// <summary>
		/// Scales how many of an item a quest finds by the world's resource rate, the way the game scales drops (see
		/// Game.ScaleDrops)
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="count">How many</param>
		/// <returns>How many, scaled</returns>
		public static int Scale(string item, int count)
		{
			ItemDrop.ItemData data = ItemData(item);
			if (count <= 0 || data == null || Game.instance == null)
			{
				return(Mathf.Max(0, count));
			}
			return(Game.instance.ScaleDrops(data, count));
		}

		/// <summary>
		/// Works out how much room a viking has to carry things home - under the weight it can carry, less what it already
		/// carries, the tool and grappling hook it takes from a chest and its food and potions, and its empty slots less
		/// theirs. A viking that wears a wisp light and carries a strength belt wears the belt for a quest outside the
		/// Mistlands (see VikingUpgrades.QuestCarryBonus)
		/// </summary>
		/// <param name="humanoid">The viking</param>
		/// <param name="tool">The tool it takes from a chest, or null</param>
		/// <param name="questBiome">The biome the quest goes to, by VikingGear's order</param>
		/// <param name="hook">The hook it takes from a chest, or null</param>
		/// <returns>Its room</returns>
		private static CarrySpace SpaceOf(Humanoid humanoid, ItemDrop.ItemData tool, int questBiome, ItemDrop.ItemData hook = null)
		{
			PlayerLikeVikingBody body = humanoid.GetComponent<PlayerLikeVikingBody>();
			Inventory inventory = humanoid.GetInventory();
			float limit = ((body != null) ? body.GetMaxCarryWeight() : PlayerLikeVikingBody.MaxCarryWeight) + VikingUpgrades.QuestCarryBonus(humanoid, questBiome);
			float weight = inventory.GetTotalWeight() + SupplyWeight + ((tool != null) ? tool.m_shared.m_weight : 0f) + ((hook != null) ? hook.m_shared.m_weight : 0f);
			int slots = inventory.m_width * inventory.m_height - inventory.m_inventory.Count - SupplySlots - ((tool != null) ? 1 : 0) - ((hook != null) ? 1 : 0);
			return(new CarrySpace { WeightRoom = Mathf.Max(0f, limit - weight), FreeSlots = Mathf.Max(0, slots) });
		}

		/// <summary>
		/// Finds the tool a viking works with on a quest - one good enough it carries, or the one it takes from a chest
		/// </summary>
		/// <param name="humanoid">The viking</param>
		/// <param name="fromChest">The tool it takes from a chest, by prefab name, or ""</param>
		/// <param name="source">The way the quest gets its item, with the tool it takes</param>
		/// <returns>The tool, or null when it has none</returns>
		private static ItemDrop.ItemData ToolFor(Humanoid humanoid, string fromChest, ResourceSource source)
		{
			ItemDrop.ItemData carried = humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => VillageQuests.GoodTool(item, source));
			return(carried ?? ToolItem(fromChest));
		}

		/// <summary>
		/// Gets a tool by its prefab name, new
		/// </summary>
		/// <param name="prefab">The tool's prefab name, or ""</param>
		/// <returns>The tool, or null</returns>
		private static ItemDrop.ItemData ToolItem(string prefab)
		{
			return((prefab.Length > 0) ? ItemData(prefab) : null);
		}

		/// <summary>
		/// Gets a copy of an item's data by its prefab name, with its drop prefab set
		/// </summary>
		/// <param name="prefab">The prefab name</param>
		/// <returns>The data, or null when the game has no such item</returns>
		public static ItemDrop.ItemData ItemData(string prefab)
		{
			GameObject found = ((ObjectDB.instance != null && !string.IsNullOrEmpty(prefab)) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
			ItemDrop drop = ((found != null) ? found.GetComponent<ItemDrop>() : null);
			if (drop == null)
			{
				return(null);
			}
			ItemDrop.ItemData data = drop.m_itemData.Clone();
			data.m_dropPrefab = found;
			return(data);
		}

		/// <summary>
		/// Gets an item's weight by its prefab name
		/// </summary>
		/// <param name="prefab">The prefab name</param>
		/// <returns>The weight, or 1 when it isn't known</returns>
		public static float WeightOf(string prefab)
		{
			ItemDrop.ItemData data = ItemData(prefab);
			return((data != null) ? data.m_shared.m_weight : 1f);
		}

		/// <summary>
		/// Gets how many of an item make a stack, by its prefab name
		/// </summary>
		/// <param name="prefab">The prefab name</param>
		/// <returns>How many, or 1 when it isn't known</returns>
		public static int StackOf(string prefab)
		{
			ItemDrop.ItemData data = ItemData(prefab);
			return((data != null) ? Mathf.Max(1, data.m_shared.m_maxStackSize) : 1);
		}

		/// <summary>
		/// Works out how much damage breaks off one of an item from a rock or tree, on average - its health over what it
		/// drops of the item, for a tree the health of it and every log it falls into over what all of them drop (see
		/// TreePieces), since most trees drop their wood only from their logs
		/// </summary>
		/// <param name="target">The rock's or tree's prefab name, or null</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>The damage, or DefaultHealthPerUnit when it can't be read</returns>
		private static float HealthPerUnit(string target, string item)
		{
			GameObject prefab = ((target != null && ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(target) : null);
			if (prefab == null)
			{
				return(DefaultHealthPerUnit);
			}
			float health = 0f;
			float drops = 0f;
			MineRock5 rock5 = prefab.GetComponent<MineRock5>();
			MineRock rock = prefab.GetComponent<MineRock>();
			TreeBase tree = prefab.GetComponent<TreeBase>();
			Destructible destructible = prefab.GetComponent<Destructible>();
			if (rock5 != null)
			{
				health = rock5.m_health;
				drops = AverageDrops(rock5.m_dropItems, item);
			}
			else if (rock != null)
			{
				health = rock.m_health;
				drops = AverageDrops(rock.m_dropItems, item);
			}
			else if (tree != null)
			{
				foreach (TreePiece piece in TreePieces(prefab))
				{
					health += piece.Health;
					drops += AverageDrops(piece.Drops, item);
				}
			}
			else if (destructible != null)
			{
				DropOnDestroyed dropper = prefab.GetComponent<DropOnDestroyed>();
				health = destructible.m_health;
				drops = ((dropper != null) ? AverageDrops(dropper.m_dropWhenDestroyed, item) : 0f);
			}
			return((health > 0f && drops > 0f) ? health / drops : DefaultHealthPerUnit);
		}

		/// <summary>
		/// Works out how many of an item a drop table drops on average - how many times it picks, how likely it picks the
		/// item, and the size of the stack
		/// </summary>
		/// <param name="table">The table, or null</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many, or 0 when it never drops it</returns>
		internal static float AverageDrops(DropTable table, string item)
		{
			if (table == null || table.m_drops == null || table.m_drops.Count == 0)
			{
				return(0f);
			}
			float total = 0f;
			float stack = 0f;
			float weight = 0f;
			foreach (DropTable.DropData drop in table.m_drops)
			{
				total += drop.m_weight;
				if (drop.m_item != null && drop.m_item.name == item)
				{
					weight += drop.m_weight;
					stack = (drop.m_stackMin + drop.m_stackMax) / 2f;
				}
			}
			if (total <= 0f || weight <= 0f)
			{
				return(0f);
			}
			float picks = (table.m_dropMin + table.m_dropMax) / 2f * table.m_dropChance;
			return(picks * weight / total * stack);
		}

		/// <summary>
		/// Converts a drop table of the game's - a chest's, rock's or tree's - into a loot table to roll
		/// </summary>
		/// <param name="table">The table, or null</param>
		/// <returns>The loot table, empty when there's none</returns>
		public static LootTable FromDropTable(DropTable table)
		{
			LootTable loot = new LootTable { Picks = true };
			if (table == null || table.m_drops == null)
			{
				return(loot);
			}
			loot.PicksMin = table.m_dropMin;
			loot.PicksMax = table.m_dropMax;
			loot.Chance = table.m_dropChance;
			loot.OneOfEach = table.m_oneOfEach;
			foreach (DropTable.DropData drop in table.m_drops)
			{
				if (drop.m_item != null)
				{
					loot.Drops.Add(new LootDrop { Item = drop.m_item.name, Min = drop.m_stackMin, Max = drop.m_stackMax, Weight = drop.m_weight });
				}
			}
			return(loot);
		}

		/// <summary>
		/// Converts a creature's drops into a loot table to roll, each drop rolled on its own
		/// </summary>
		/// <param name="drops">The creature's drops, or null</param>
		/// <returns>The loot table, empty when there's none</returns>
		public static LootTable FromCharacterDrop(CharacterDrop drops)
		{
			LootTable loot = new LootTable { Picks = false };
			if (drops == null)
			{
				return(loot);
			}
			foreach (CharacterDrop.Drop drop in drops.m_drops)
			{
				if (drop.m_prefab != null)
				{
					loot.Drops.Add(new LootDrop { Item = drop.m_prefab.name, Min = drop.m_amountMin, Max = drop.m_amountMax, Chance = drop.m_chance });
				}
			}
			return(loot);
		}

		/// <summary>
		/// Works out how a quest goes for one of its vikings as it leaves - what it brings home and its tool's wear from
		/// the quest's plan, the foods it eats of what it took along (see QuestSim.Eat), whose health sets its max health
		/// while it's out and as it comes home, or for a PC or NPC Dvergr, whose max health is its own, those it eats
		/// once it's hurt (see QuestSim.EatToHeal), then the harm it takes - the fight's on a quest that kills creatures
		/// (see QuestFight), and otherwise the quest's danger for its gear - its health through it as its foods heal it, faster
		/// under the Elder's power, and the healing meads it drinks (see QuestSim.Health), the fight's harm eased by a
		/// poison resistance mead it has with it, whether it dies of the harm the
		/// meads and the Elder's power leave (see QuestSim.DeathChance), how long it holds a torch out (see TorchSeconds),
		/// how its skills rise, what it spends, and the forsaken powers it used and was under out there (see
		/// NotePowers)
		/// </summary>
		/// <param name="humanoid">The viking</param>
		/// <param name="core">Its core</param>
		/// <param name="record">The quest</param>
		/// <param name="member">Its GUID</param>
		/// <param name="carried">What it takes along for the quest - food, potions and what it spends</param>
		/// <param name="village">The name of the village it sets out from</param>
		/// <param name="strongest">Whether it eats its strongest food first out of a fight too (see
		/// CityFood.StrongestFirst)</param>
		/// <param name="lasting">Set to the foods it still has eaten as it comes home, with the time each has left</param>
		/// <returns>How it goes</returns>
		public static QuestOutcome OutcomeFor(Humanoid humanoid, VikingCore core, QuestRecord record, string member, List<ItemDrop.ItemData> carried, string village, bool strongest, out List<QuestMeal> lasting)
		{
			MemberPlan plan = record.PlanOf(member);
			QuestOutcome outcome = new QuestOutcome();
			outcome.Kind = record.Kind;
			outcome.Item = record.Item;
			outcome.Companions = record.Others(VikingNames.Get(humanoid));
			outcome.Loot = plan.Loot;
			outcome.Tool = plan.Tool;
			outcome.ToolLeft = plan.ToolLeft;
			outcome.Kills = plan.Kills;
			outcome.SetOutAt = record.SetOutAt;
			outcome.Village = village;
			float seconds = Mathf.Max(0f, (record.Due - record.SetOutAt) / (float)NetTime.Ticks(1f));
			List<ItemDrop.ItemData> potions = carried.FindAll((ItemDrop.ItemData item) => VikingMeads.IsMead(item));
			int gearBiome = ((core != null) ? core.GearBiome() : 0);
			PlayerLikeVikingBody body = humanoid as PlayerLikeVikingBody;
			List<QuestFood> foods = FoodsOf(carried, (ItemDrop.ItemData item) => item.m_stack);
			List<QuestMeal> eating = ((body != null) ? body.Food.Eating() : new List<QuestMeal>());
			bool dvergr = (body != null && body.IsVillageDvergr());
			QuestMeals meals;
			if (dvergr)
			{
				QuestSim.RankHealing(foods);
				meals = QuestSim.EatToHeal(eating, foods, humanoid.GetMaxHealth());
			}
			else
			{
				bool mage = (core != null && core.IsMage());
				QuestSim.Rank(foods, QuestLoot.Fights(record.Kind), CityFood.OnPCDiet(humanoid.m_nview.GetZDO()), mage, strongest);
				meals = QuestSim.Eat(eating, foods, seconds, int.MaxValue, mage);
			}
			int potionCount = 0;
			float heal = 0f;
			float cooldown = 0f;
			foreach (ItemDrop.ItemData potion in potions)
			{
				potionCount += potion.m_stack;
				if (VikingMeads.HealOf(potion) > heal)
				{
					heal = VikingMeads.HealOf(potion);
					cooldown = VikingMeads.CooldownOf(potion);
				}
			}
			// Its food sets its health while it's out, and the foods it still has eaten its health as it comes home - but a
			// PC or NPC Dvergr's is the same fed or not
			float max = meals.MaxHealth;
			float endMax = meals.EndMaxHealth;
			// The quest's danger harms it by a share of its max health out there
			float fightHarm = plan.BareFightHarm;
			ItemDrop.ItemData poisonMead = ((plan.FightHarm < plan.BareFightHarm) ? VikingMeads.PoisonMeadOf(humanoid) : null);
			if (poisonMead != null)
			{
				// It drinks the poison resistance mead it really has with it as the fight starts
				fightHarm = plan.FightHarm;
				outcome.Used.Add(new KeyValuePair<string, int>(PrefabNames.Of(poisonMead.m_dropPrefab), 1));
				TestLog.Count("Meads", "poison resistance meads drunk on a quest");
			}
			float harm = ((plan.FightHarm >= 0f) ? fightHarm : QuestSim.Harm(record.Kind, record.QuestBiome, gearBiome, record.Members.Count, record.Wanted, record.ActiveSeconds, max));
			// The work is between the road there and back, taken as alike
			float workFrom = Mathf.Max(0f, (seconds - record.ActiveSeconds) / 2f);
			// The Elder's power heals it faster while it's on them out there
			List<KeyValuePair<float, float>> elder = record.ElderWindows.ConvertAll((KeyValuePair<float, float> window) => new KeyValuePair<float, float>(window.Key + workFrom, window.Value + workFrom));
			SE_Stats elderStats = VikingPowers.Stats(VikingPowers.Elder);
			float regenBoost = ((elderStats != null) ? Mathf.Max(1f, elderStats.m_healthRegenMultiplier) : 1f);
			float health = QuestSim.Health(meals, humanoid.GetHealth(), harm, workFrom, workFrom + record.ActiveSeconds, seconds, potionCount, heal, cooldown, elder, regenBoost, out int drunk, out float mead, out float boosted);
			float healed = mead + boosted;
			// What a PC or NPC Dvergr eats is known only now, since it eats once it's hurt
			foreach (KeyValuePair<string, int> eaten in meals.Eaten)
			{
				outcome.Used.Add(eaten);
				if (dvergr)
				{
					TestLog.Count("Dvergr foods", "eaten on quests", eaten.Value);
				}
			}
			lasting = meals.Lasting;
			outcome.UsedPower = plan.UsedPower;
			outcome.PowerReady = plan.PowerReady;
			outcome.PowersFelt = record.PowersFelt;
			outcome.ModerLeft = record.ModerLeft;
			UseUp(potions, drunk, outcome.Used);
			// A viking with a circlet of its own wears that for light instead (see VikingCore.UpdateTorch)
			outcome.TorchSeconds = ((core != null && core.HasCirclet()) ? 0f : TorchSeconds(record));
			if (outcome.TorchSeconds > TorchesLast(humanoid))
			{
				TestLog.Count("Quests", record.Kind + ": a viking's torches will burn out on it");
			}
			outcome.HealthShare = ((endMax > 0f) ? health / endMax : 1f);
			// The worse a quest harms it, less what its healing meads heal, the likelier it dies there, which leaves it out
			// when the others come home
			if (max > 0f && Random.value < QuestSim.DeathChance(Mathf.Max(0f, harm - healed) / max))
			{
				outcome.HealthShare = 0f;
				TestLog.Count("Quests", record.Kind + ": a viking will die on it");
			}
			if (ResourceBook.IsTrade(record.Kind))
			{
				Trade(record, carried, outcome);
			}
			else
			{
				LeaveOfferings(plan, carried, outcome);
			}
			if (plan.Hits > 0)
			{
				ItemDrop.ItemData tool = ItemData(plan.Tool);
				Skills.SkillType skill = ((tool != null && tool.m_shared.m_skillType == Skills.SkillType.Pickaxes) ? Skills.SkillType.Pickaxes : Skills.SkillType.WoodCutting);
				outcome.Skills.Add(new KeyValuePair<int, float>((int)skill, plan.Hits));
			}
			if (plan.Kills > 0 && core != null)
			{
				outcome.Skills.Add(new KeyValuePair<int, float>((int)WeaponSkill(humanoid, record.Kind == QuestKind.Hunt || ResourceBook.TakesRanged(record.Kind)), plan.Kills * QuestLoot.HitsPerKill));
			}
			if (record.Kind == QuestKind.Forage && QuestLoot.FindSkill(record.Kind, record.Item) == Skills.SkillType.Farming)
			{
				// Each plant picked raises Farming by one, the way picking does for a player (see Pickable.Interact)
				outcome.Skills.Add(new KeyValuePair<int, float>((int)Skills.SkillType.Farming, QuestRules.ForagePicks(record.ActiveSeconds)));
			}
			// So does each plant picked besides foraging, like a burial chamber's yellow mushrooms
			int plants = QuestLoot.PlantsPicked(record.Kind, record.Members.Count, record.Members.IndexOf(member));
			if (plants > 0)
			{
				outcome.Skills.Add(new KeyValuePair<int, float>((int)Skills.SkillType.Farming, plants));
			}
			return(outcome);
		}

		/// <summary>
		/// Works out how long a viking on a quest holds a torch out - all through the work on a quest that goes underground
		/// (see QuestRule.NeedsLight), and otherwise while it's out at night (see QuestTorches.BurnSeconds)
		/// </summary>
		/// <param name="record">The quest, its due time and work filled in</param>
		/// <returns>How long, in seconds</returns>
		public static float TorchSeconds(QuestRecord record)
		{
			ResourceBook book = ResourceBookGame.Get();
			QuestRule rule = ((book != null) ? book.RuleOf(record.Kind) : null);
			float dayLength = ((EnvMan.instance != null) ? (float)EnvMan.instance.m_dayLengthSec : 0f);
			float tick = NetTime.Ticks(1f);
			float seconds = Mathf.Max(0f, (record.Due - record.SetOutAt) / tick);
			return(QuestTorches.BurnSeconds(record.SetOutAt / (double)tick, seconds, record.ActiveSeconds, rule != null && rule.NeedsLight, dayLength));
		}

		/// <summary>
		/// Finds a viking's own torches - not one it carries for a chest or holds as a prop
		/// </summary>
		/// <param name="humanoid">The viking</param>
		/// <returns>The torches</returns>
		public static List<ItemDrop.ItemData> OwnTorches(Humanoid humanoid)
		{
			return(humanoid.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch && !VikingItems.IsCarried(item) && !VikingItems.IsProp(item)));
		}

		/// <summary>
		/// Reads torches' durability and how much each burns down a second, at the world's durability rate the way the
		/// game burns a held torch down (see Humanoid.DrainEquipedItemDurability) - 0 for one that never burns down
		/// </summary>
		/// <param name="torches">The torches</param>
		/// <param name="durability">Set to each torch's durability</param>
		/// <param name="drain">Set to how much each burns down a second</param>
		public static void TorchBurns(List<ItemDrop.ItemData> torches, out List<float> durability, out List<float> drain)
		{
			durability = torches.ConvertAll((ItemDrop.ItemData torch) => torch.m_durability);
			drain = torches.ConvertAll((ItemDrop.ItemData torch) => (torch.m_shared.m_useDurability ? torch.m_shared.m_durabilityDrain * Game.m_durabilityRate : 0f));
		}

		/// <summary>
		/// Works out how long a viking's own torches burn between them
		/// </summary>
		/// <param name="humanoid">The viking</param>
		/// <returns>How long, in seconds, or float.MaxValue when one never burns down</returns>
		public static float TorchesLast(Humanoid humanoid)
		{
			TorchBurns(OwnTorches(humanoid), out List<float> durability, out List<float> drain);
			return(QuestTorches.Lasts(durability, drain));
		}

		/// <summary>
		/// Uses up what a viking took along to leave where the quest went (see QuestRule.Offering), as much of it as the
		/// quest takes and it carries
		/// </summary>
		/// <param name="plan">The viking's plan, with what it takes along to leave</param>
		/// <param name="carried">What it took along</param>
		/// <param name="outcome">How the quest goes for it, what it used added to</param>
		private static void LeaveOfferings(MemberPlan plan, List<ItemDrop.ItemData> carried, QuestOutcome outcome)
		{
			foreach (KeyValuePair<string, int> offering in plan.Spend)
			{
				int left = offering.Value;
				foreach (ItemDrop.ItemData item in carried)
				{
					if (left <= 0)
					{
						break;
					}
					if (item.m_dropPrefab != null && item.m_dropPrefab.name == offering.Key)
					{
						int used = Mathf.Min(left, item.m_stack);
						outcome.Used.Add(new KeyValuePair<string, int>(offering.Key, used));
						left -= used;
					}
				}
			}
		}

		/// <summary>
		/// Works out what a viking trading with Haldor brings home for what it took along - coins for the treasure sold
		/// (see QuestLoot.Trade), or as much of what the trip buys as that pays for (see TradeFor) - or trading for food
		/// or buying barley, as much of what it went for as its purse pays for (see FoodTrade.Buy), or selling a city's
		/// excess, coins for the goods
		/// </summary>
		/// <param name="record">The quest - selling treasure or excess, or buying something</param>
		/// <param name="coins">The coins it took along</param>
		/// <param name="value">What the treasure it took along sells for</param>
		/// <param name="spends">Set to whether it spends what it took along</param>
		/// <returns>What it brings home, each item and how many</returns>
		private static List<KeyValuePair<string, int>> TradeFor(QuestRecord record, int coins, int value, out bool spends)
		{
			if (ResourceBook.BuysAtVillage(record.Kind))
			{
				return(FoodTrade.Buy(record.Buys, coins + value, out spends));
			}
			if (!ResourceBook.IsPurchase(record.Kind))
			{
				return(QuestLoot.Trade(record.Kind, coins, value, PriceOf(record.Kind), out spends));
			}
			return(HaldorTrade.Buy(Wants(record), coins + value, out spends));
		}

		/// <summary>
		/// Lists what a viking on a trip to Haldor buys with the coins and treasure it took along - on a trip for pockets,
		/// the pockets for itself, and on one for circlets and belts, everything the trip buys, in order (see
		/// QuestRecord.Buys)
		/// </summary>
		/// <param name="record">The quest</param>
		/// <returns>What it buys, first first, each with its price</returns>
		private static List<Purchase> Wants(QuestRecord record)
		{
			if (ResourceBook.BuysPockets(record.Kind))
			{
				return(new List<Purchase> { new Purchase { Item = ResourceBook.Bought(record.Kind), Count = 1, Price = PriceOf(record.Kind) } });
			}
			List<KeyValuePair<string, int>> buys = ((record.Buys.Count > 0) ? record.Buys : new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(ResourceBook.Bought(record.Kind), 1) });
			return(buys.ConvertAll((KeyValuePair<string, int> buy) => new Purchase { Item = buy.Key, Count = buy.Value, Price = PriceOfItem(buy.Key), Stack = StackOf(ResourceBook.PurchaseOf(buy.Key)) }));
		}

		/// <summary>
		/// Gets what a trader asks for an item a quest buys - a firework by its color, or the thunderstone of a city's
		/// show (see CityFireworks.PriceOf), and anything else by its quest (see PriceOf)
		/// </summary>
		/// <param name="item">The item's prefab name, or the key of the pockets</param>
		/// <returns>The price in coins, or int.MaxValue when it isn't known</returns>
		internal static int PriceOfItem(string item)
		{
			return(CityFireworks.IsBoughtForShow(item) ? CityFireworks.PriceOf(item) : PriceOf(ResourceBook.PurchaseOf(item)));
		}

		/// <summary>
		/// Gets how many of the thing a quest buys each purchase at Haldor's brings (see QuestRule.Stack)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>How many, 1 when it isn't known</returns>
		internal static int StackOf(QuestKind kind)
		{
			ResourceBook book = ResourceBookGame.Get();
			QuestRule rule = ((book != null && ResourceBook.IsPurchase(kind)) ? book.RuleOf(kind) : null);
			return((rule != null) ? Mathf.Max(1, rule.Stack) : 1);
		}

		/// <summary>
		/// Works out what a viking trading with Haldor brings home for the coins and treasure it took along (see
		/// TradeFor), spending all it took when it trades
		/// </summary>
		/// <param name="record">The quest - selling treasure or buying something</param>
		/// <param name="carried">What it took along</param>
		/// <param name="outcome">How the quest goes for it, its loot and what it used filled in</param>
		private static void Trade(QuestRecord record, List<ItemDrop.ItemData> carried, QuestOutcome outcome)
		{
			List<ItemDrop.ItemData> purse = PurseOf(record, carried, out int coins, out int value);
			outcome.Loot = TradeFor(record, coins, value, out bool spends);
			if (!spends)
			{
				return;
			}
			foreach (ItemDrop.ItemData item in purse)
			{
				outcome.Used.Add(new KeyValuePair<string, int>(item.m_dropPrefab.name, item.m_stack));
			}
		}

		/// <summary>
		/// Finds what a viking on a quest that trades can pay with, of what it took along - coins, treasure, and at
		/// another village the goods the quest trades there
		/// </summary>
		/// <param name="record">The quest</param>
		/// <param name="carried">What it took along</param>
		/// <param name="coins">Set to how many coins it has</param>
		/// <param name="value">Set to what the treasure and goods are worth, in coins</param>
		/// <returns>The items it pays with</returns>
		private static List<ItemDrop.ItemData> PurseOf(QuestRecord record, List<ItemDrop.ItemData> carried, out int coins, out int value)
		{
			coins = 0;
			value = 0;
			List<ItemDrop.ItemData> purse = new List<ItemDrop.ItemData>();
			foreach (ItemDrop.ItemData item in carried)
			{
				string name = item.m_dropPrefab.name;
				if (name == ResourceBook.Coins)
				{
					coins += item.m_stack;
					purse.Add(item);
				}
				else if (System.Array.IndexOf(ResourceBook.Treasure, name) >= 0)
				{
					value += item.m_stack * item.m_shared.m_value;
					purse.Add(item);
				}
				else if (ResourceBook.TradesAtVillage(record.Kind) && FoodTrade.GoodsPrice(name) > 0 && record.Plans.Exists((MemberPlan plan) => plan.Spend.Exists((KeyValuePair<string, int> spend) => spend.Key == name)))
				{
					// Goods it took along to trade, rather than its food and tools
					value += item.m_stack * FoodTrade.GoodsPrice(name);
					purse.Add(item);
				}
			}
			return(purse);
		}

		/// <summary>
		/// Checks whether a viking carries too little of what it's to spend on a quest - on one that trades, not enough
		/// to trade at all (see TradeFor), and on any other, less than its plan of anything
		/// </summary>
		/// <param name="record">The quest</param>
		/// <param name="plan">The viking's plan, with what it's to spend</param>
		/// <param name="carried">What it carries for the quest</param>
		/// <returns>True when it does, and never for one with nothing to spend</returns>
		internal static bool LacksSpend(QuestRecord record, MemberPlan plan, List<ItemDrop.ItemData> carried)
		{
			if (plan.Spend.Count == 0)
			{
				return(false);
			}
			if (ResourceBook.IsTrade(record.Kind))
			{
				PurseOf(record, carried, out int coins, out int value);
				TradeFor(record, coins, value, out bool spends);
				return(!spends);
			}
			Dictionary<string, int> counts = new Dictionary<string, int>();
			foreach (ItemDrop.ItemData item in carried)
			{
				QuestSim.Add(counts, item.m_dropPrefab.name, item.m_stack);
			}
			return(ShortOf(plan.Spend, counts));
		}

		/// <summary>
		/// Checks whether any of what a viking is to take along is short
		/// </summary>
		/// <param name="wanted">What it's to take, each item's prefab name and how many</param>
		/// <param name="carried">How many of each item it carries, by prefab name</param>
		/// <returns>True when it carries less of any of them</returns>
		internal static bool ShortOf(List<KeyValuePair<string, int>> wanted, Dictionary<string, int> carried)
		{
			return(wanted.Exists((KeyValuePair<string, int> entry) => !carried.TryGetValue(entry.Key, out int count) || count < entry.Value));
		}

		/// <summary>
		/// Works out what a viking trading with Haldor is planned to bring home for what it's to take along from the
		/// village's chests (see TradeFor), the way Trade works it out as it leaves
		/// </summary>
		/// <param name="record">The quest - selling treasure or buying something</param>
		/// <param name="spend">What it's to take along, each item's prefab name and how many</param>
		/// <returns>What it brings home, each item and how many</returns>
		private static List<KeyValuePair<string, int>> PlannedTrade(QuestRecord record, List<KeyValuePair<string, int>> spend)
		{
			int coins = 0;
			int value = 0;
			foreach (KeyValuePair<string, int> entry in spend)
			{
				if (entry.Key == ResourceBook.Coins)
				{
					coins += entry.Value;
				}
				else if (System.Array.IndexOf(ResourceBook.Treasure, entry.Key) >= 0)
				{
					ItemDrop.ItemData data = ItemData(entry.Key);
					value += ((data != null) ? entry.Value * data.m_shared.m_value : 0);
				}
				else if (ResourceBook.TradesAtVillage(record.Kind))
				{
					value += entry.Value * FoodTrade.GoodsPrice(entry.Key);
				}
			}
			return(TradeFor(record, coins, value, out bool _));
		}

		/// <summary>
		/// Gets what the thing a quest buys costs at Haldor's (see ResourceBook.Bought)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>The price in coins, or int.MaxValue when it isn't known</returns>
		internal static int PriceOf(QuestKind kind)
		{
			ResourceBook book = ResourceBookGame.Get();
			QuestRule rule = ((book != null && ResourceBook.IsPurchase(kind)) ? book.RuleOf(kind) : null);
			return((rule != null) ? rule.Coins : int.MaxValue);
		}

		/// <summary>
		/// Gets the skill of the weapon a viking fights with - its melee weapon's, or its bow's when it has no other - or
		/// hunting, its bow's whenever it has one
		/// </summary>
		/// <param name="humanoid">The viking</param>
		/// <param name="hunting">Whether it's hunting</param>
		/// <returns>The skill, or Unarmed when it has no weapon</returns>
		private static Skills.SkillType WeaponSkill(Humanoid humanoid, bool hunting)
		{
			Skills.SkillType melee = Skills.SkillType.None;
			Skills.SkillType ranged = Skills.SkillType.None;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (VikingItems.IsCarried(item) || VikingItems.IsProp(item) || VikingItems.IsWardStaff(item) || !item.IsWeapon() || item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch || item.m_shared.m_damages.m_pickaxe > 0f || item.m_shared.m_tamedOnly)
				{
					continue;
				}
				if (!VikingCore.IsRanged(item))
				{
					melee = ((melee != Skills.SkillType.None) ? melee : item.m_shared.m_skillType);
				}
				else if (ranged == Skills.SkillType.None)
				{
					ranged = item.m_shared.m_skillType;
				}
			}
			Skills.SkillType first = (hunting ? ranged : melee);
			Skills.SkillType second = (hunting ? melee : ranged);
			if (first != Skills.SkillType.None)
			{
				return(first);
			}
			return((second != Skills.SkillType.None) ? second : Skills.SkillType.Unarmed);
		}

		/// <summary>
		/// Gathers the food among stacks of items into one food of each item - its health, how much it heals, how long it
		/// lasts at the world's food rate, and how many of it there are, counting each stack its own way
		/// </summary>
		/// <param name="stacks">The stacks, food or not</param>
		/// <param name="count">How many of a stack count</param>
		/// <returns>The foods, in the order first found</returns>
		public static List<QuestFood> FoodsOf(List<ItemDrop.ItemData> stacks, System.Func<ItemDrop.ItemData, int> count)
		{
			List<QuestFood> foods = new List<QuestFood>();
			foreach (ItemDrop.ItemData item in stacks)
			{
				if (!VikingFood.IsFood(item))
				{
					continue;
				}
				string name = item.m_dropPrefab.name;
				QuestFood food = foods.Find((QuestFood known) => known.Item == name);
				if (food == null)
				{
					food = FoodOf(item);
					foods.Add(food);
				}
				food.Count += count(item);
			}
			return(foods);
		}

		/// <summary>
		/// Gets a food as a viking carries it on a quest or trip - its health, how much it heals, and how long it lasts at
		/// the world's food rate - with none of it counted yet
		/// </summary>
		/// <param name="item">The food</param>
		/// <returns>The food</returns>
		public static QuestFood FoodOf(ItemDrop.ItemData item)
		{
			return(new QuestFood { Item = item.m_dropPrefab.name, Health = item.m_shared.m_food, Regen = item.m_shared.m_foodRegen, Burn = VikingFood.Lasts(item.m_shared.m_foodBurnTime, Game.m_foodRate), Kind = VikingFood.KindOf(item.m_shared) });
		}

		/// <summary>
		/// Notes a number of items used up out of what was carried, a stack at a time
		/// </summary>
		/// <param name="items">The stacks carried</param>
		/// <param name="count">How many are used up</param>
		/// <param name="used">What's used, by prefab name, added to</param>
		private static void UseUp(List<ItemDrop.ItemData> items, int count, List<KeyValuePair<string, int>> used)
		{
			foreach (ItemDrop.ItemData item in items)
			{
				if (count <= 0)
				{
					break;
				}
				int take = Mathf.Min(count, item.m_stack);
				used.Add(new KeyValuePair<string, int>(item.m_dropPrefab.name, take));
				count -= take;
			}
		}
	}
}
