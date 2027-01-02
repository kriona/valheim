using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Foraging by day for food and flint growing near the village (see ForageJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The food each pickable's prefab gives, by the prefab's name, or null for one that gives no food
		/// </summary>
		private static readonly Dictionary<string, ItemDrop.ItemData> forageFoods = new Dictionary<string, ItemDrop.ItemData>();

		/// <summary>
		/// What each creature's or bird's prefab drops when it's killed, by the prefab's name (see Drops)
		/// </summary>
		private static readonly Dictionary<string, HashSet<string>> dropsByPrefab = new Dictionary<string, HashSet<string>>();

		/// <summary>
		/// What the vikings gather besides food, by prefab name, whether it grows back or not - flint, for arrows, and
		/// stone, only gathered for a hoe (see FindPathWork)
		/// </summary>
		private static readonly HashSet<string> ForageMaterials = new HashSet<string> { "Flint", StonePrefab };
		private const string StonePrefab = "Stone";

		/// <summary>
		/// Finds what a pickable gives that the viking gathers - food that grows back, like berries and mushrooms, or what
		/// a cauldron's recipe takes that grows back, like thistle (see FindForage), but not crops a player planted, or
		/// flint (see ForageMaterials)
		/// </summary>
		/// <param name="pickable">The pickable</param>
		/// <returns>The item, or null when it gives nothing the viking gathers</returns>
		private static ItemDrop.ItemData ForageFood(Pickable pickable)
		{
			if (pickable.m_itemPrefab == null || ObjectDB.instance == null)
			{
				return(null);
			}
			string name = PrefabNames.Of(pickable.m_itemPrefab);
			bool material = ForageMaterials.Contains(name);
			if (!material && pickable.m_respawnTimeMinutes <= 0f)
			{
				return(null);
			}
			if (!forageFoods.TryGetValue(name, out ItemDrop.ItemData food))
			{
				food = ItemOf(name);
				if (!material && !VikingFood.IsFood(food) && !VillageCooking.IsCauldronIngredient(name))
				{
					food = null;
				}
				forageFoods[name] = food;
			}
			return(food);
		}

		/// <summary>
		/// Checks whether a pickable is something the viking can forage now - grown back, and giving food or flint
		/// </summary>
		/// <param name="pickable">The pickable</param>
		/// <returns>True when it is</returns>
		private static bool IsForage(Pickable pickable)
		{
			return(pickable != null && pickable.m_nview != null && pickable.m_nview.IsValid() && pickable.CanBePicked() && ForageFood(pickable) != null);
		}

		/// <summary>
		/// Checks whether a pickable is a wild plant of one thing the viking is after that doesn't grow back once picked,
		/// like the carrot seeds growing wild in the Black Forest that a village's fields need - not a crop someone
		/// planted, which grows on tilled ground
		/// </summary>
		/// <param name="pickable">The pickable</param>
		/// <param name="only">The prefab name of the one thing the viking is after, or null</param>
		/// <returns>True when it is</returns>
		private static bool IsWildCrop(Pickable pickable, string only)
		{
			if (only == null || pickable == null || pickable.m_nview == null || !pickable.m_nview.IsValid() || pickable.m_itemPrefab == null || pickable.m_itemPrefab.name != only)
			{
				return(false);
			}
			return(pickable.m_respawnTimeMinutes <= 0f && pickable.CanBePicked() && !FarmFields.Tilled(pickable.transform.position));
		}

		/// <summary>
		/// Checks whether a pickable is something the viking can forage now - what it forages for anything (see
		/// IsForage), or a wild plant of the one thing it's after (see IsWildCrop)
		/// </summary>
		/// <param name="pickable">The pickable</param>
		/// <param name="only">The prefab name of the one thing the viking is after, or null</param>
		/// <returns>True when it is</returns>
		private static bool Forageable(Pickable pickable, string only)
		{
			return(IsForage(pickable) || IsWildCrop(pickable, only));
		}

		/// <summary>
		/// Gets what picking a pickable the viking forages gives
		/// </summary>
		/// <param name="pickable">The pickable</param>
		/// <returns>The item, or null when the game has none of that name</returns>
		private static ItemDrop.ItemData ForageItem(Pickable pickable)
		{
			return(ForageFood(pickable) ?? ((pickable.m_itemPrefab != null) ? ItemOf(pickable.m_itemPrefab.name) : null));
		}

		/// <summary>
		/// Counts how many of an item the viking carries for a chest
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>How many</returns>
		private int CarriedLootOf(ItemDrop.ItemData item)
		{
			int count = 0;
			foreach (ItemDrop.ItemData carried in humanoid.GetInventory().GetAllItems())
			{
				if (StacksWith(carried, item, CarryLoot))
				{
					count += carried.m_stack;
				}
			}
			return(count);
		}

		/// <summary>
		/// Finds the nearest food to forage within ForageReach of the village - one no other viking is after, with no
		/// enemy within ForageSafety of it, and ForageDangerMargin more outside the village, that the viking has room to
		/// carry and one of the village's chests has room for along with what it already carries of it - only in the village
		/// while the viking may not leave it (see MayLeave), and none out past where danger turned it back while the danger
		/// is still there (see LeftForDanger).
		/// Stone is only gathered when it's what the viking is after, and what only a cauldron's recipe takes, like thistle,
		/// only by a village with a cauldron. A city's viking finds only the one thing it's after, on the city's own ground
		/// and with a chest keeping it by name (see CityChores.PicksWild)
		/// </summary>
		/// <param name="only">The prefab name of the one thing the viking is after, or null for any food or flint</param>
		/// <param name="stand">Given where the viking can stand to reach the pickable - its own spot for one in a pen</param>
		/// <returns>The pickable, or null when there's none</returns>
		private Pickable FindForage(string only, out Vector3 stand)
		{
			long start = PerfLog.Start();
			Pickable found = NearestForage(only, out stand);
			PerfLog.End(PerfLog.FindGroup, "looking for forage", start);
			return(found);
		}

		/// <summary>
		/// Finds what FindForage gives, looking through the pickables listed around the village (see ForageNear)
		/// </summary>
		/// <param name="only">The prefab name of the one thing the viking is after, or null for any food or flint</param>
		/// <param name="stand">Given where the viking can stand to reach the pickable - its own spot for one in a pen</param>
		/// <returns>The pickable, or null when there's none</returns>
		private Pickable NearestForage(string only, out Vector3 stand)
		{
			stand = Vector3.zero;
			bool city = village.IsCity();
			if (!CityChores.PicksWild(city, only))
			{
				return(null);
			}
			List<Container> chests = UsableChests();
			if (chests.Count == 0)
			{
				return(null);
			}
			bool cauldron = (FindStation(VillageCooking.CauldronHash) != null);
			// A city's vikings never go out past its ground for what crafting is short of
			float reach = ((MayLeave() && !city) ? ForageReach : 0f);
			bool dangerStays = TurnedBackDangerStays();
			long start = PerfLog.Start();
			List<KeyValuePair<float, Pickable>> found = new List<KeyValuePair<float, Pickable>>();
			foreach (KeyValuePair<string, List<NearPickable>> group in ForageNear(village, ForageNearTime).For(only, StonePrefab))
			{
				// A city forages only what one of its chests keeps by name, so what it doesn't need isn't gathered into
				// the Storage Hall's chests for anything with no home
				if (city && !CityChests.HasNamedHome(group.Key, CityKind.BaseOf(village)))
				{
					continue;
				}
				foreach (NearPickable near in group.Value)
				{
					// The list can be a few seconds old, so what has been picked or is gone since is passed over
					if ((only == null && !near.Gathered) || !StillThere(near) || OutsideOf(village, near) > reach)
					{
						continue;
					}
					if (dangerStays && OutsideOf(village, near) > 0f && LeftForDanger(near.At))
					{
						continue;
					}
					Pickable pickable = near.Pickable;
					ZDOID id = pickable.m_nview.GetZDO().m_uid;
					if (Avoided(id) || (!near.Gathered && !IsWildCrop(pickable, only)))
					{
						continue;
					}
					if (!cauldron && only == null && !ForageMaterials.Contains(group.Key) && !VikingFood.IsFood(ForageFood(pickable)))
					{
						continue;
					}
					if (HeldByOther(id))
					{
						continue;
					}
					found.Add(new KeyValuePair<float, Pickable>(Vector3.Distance(near.At, transform.position), pickable));
				}
			}
			found.Sort((KeyValuePair<float, Pickable> a, KeyValuePair<float, Pickable> b) => a.Key.CompareTo(b.Key));
			start = PerfLog.Next(PerfLog.FindGroup, "forage: go through what's listed", start);
			// Whether there's room for each thing, by its prefab and how many a pick gives, since every bush of it asks
			Dictionary<(GameObject Prefab, int Amount), bool> rooms = new Dictionary<(GameObject Prefab, int Amount), bool>();
			int unreachable = 0;
			foreach (KeyValuePair<float, Pickable> entry in found)
			{
				Pickable pickable = entry.Value;
				(GameObject Prefab, int Amount) kind = (pickable.m_itemPrefab, ForageAmount(pickable));
				if (!rooms.TryGetValue(kind, out bool room))
				{
					room = HasForageRoom(pickable, kind.Amount, chests);
					rooms[kind] = room;
				}
				if (!room)
				{
					continue;
				}
				// The viking turns back from an enemy within ForageSafety of itself, so out of the village one wandering about
				// a little past that from the forage would turn it back on the way
				float safety = (village.Contains(pickable.transform.position) ? ForageSafety : ForageSafety + ForageDangerMargin);
				if (DangerNear(pickable.transform.position, safety, out Character _))
				{
					continue;
				}
				start = PerfLog.Next(PerfLog.FindGroup, "forage: room and danger", start);
				// Food it can't get within reach of is left alone for a while - except in a pen, which has no way in but
				// over its fence, which a forager jumps
				stand = pickable.transform.position;
				bool penned = InPen(pickable.m_nview.GetZDO().m_uid, pickable.transform.position);
				bool missed = false;
				if (!penned && !CanReach(pickable.transform.position, out stand, out string why, out bool noPath))
				{
					LogForageMiss(pickable, why, noPath);
					Avoid(pickable.m_nview);
					missed = true;
				}
				bool passedOver = (missed || (!penned && PassesOverForSwim(pickable.m_nview, stand)));
				start = PerfLog.Next(PerfLog.FindGroup, "forage: a way to it", start);
				if (passedOver)
				{
					unreachable++;
					if (unreachable >= ReachTries)
					{
						return(null);
					}
					continue;
				}
				return(pickable);
			}
			PerfLog.End(PerfLog.FindGroup, "forage: room and danger", start);
			return(null);
		}

		/// <summary>
		/// Checks whether the viking has room to carry what a pick of a pickable gives, and one of the chests has room for
		/// it along with what the viking already carries of it
		/// </summary>
		/// <param name="pickable">The pickable</param>
		/// <param name="amount">How many a pick gives (see ForageAmount)</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>True when both have, false when it gives nothing</returns>
		private bool HasForageRoom(Pickable pickable, int amount, List<Container> chests)
		{
			ItemDrop.ItemData gives = ForageItem(pickable);
			if (gives == null)
			{
				return(false);
			}
			ItemDrop.ItemData food = gives.Clone();
			food.m_stack = CarriedLootOf(food) + amount;
			return(CarryRoom(food, CarryLoot) >= amount && AnyHasRoom(food, chests));
		}

		/// <summary>
		/// Checks whether there's still danger where the viking was last turned back from getting forage, wood or loot,
		/// within ForageSafety and ForageDangerMargin of it (see DangerNear) - forgetting the spot once there's none
		/// </summary>
		/// <returns>True while there is</returns>
		private bool TurnedBackDangerStays()
		{
			if (turnedBackAt.HasValue && !DangerNear(turnedBackAt.Value, ForageSafety + ForageDangerMargin, out Character _))
			{
				turnedBackAt = null;
			}
			return(turnedBackAt.HasValue);
		}

		/// <summary>
		/// Checks whether the viking leaves something outside the village alone for the danger that last turned it back -
		/// call it only while that danger is still there (see TurnedBackDangerStays)
		/// </summary>
		/// <param name="lying">Where the thing lies, outside the village</param>
		/// <returns>True when it does</returns>
		private bool LeftForDanger(Vector3 lying)
		{
			return(PastDanger(lying, turnedBackAt.Value, village.Middle, village.Contains(turnedBackAt.Value)));
		}

		/// <summary>
		/// Checks whether something outside a village lies out past where danger turned a viking back - nearer that spot
		/// than the village's middle, seen from above, so what lies on the village's other sides doesn't count - or
		/// anywhere outside when the viking turned back before it had left the village, as the danger is that near
		/// </summary>
		/// <param name="lying">Where the thing lies</param>
		/// <param name="turnedBack">Where the viking turned back</param>
		/// <param name="middle">The village's middle</param>
		/// <param name="inVillage">Whether it turned back in the village</param>
		/// <returns>True when it does</returns>
		internal static bool PastDanger(Vector3 lying, Vector3 turnedBack, Vector3 middle, bool inVillage)
		{
			return(inVillage || Utils.DistanceXZ(lying, turnedBack) < Utils.DistanceXZ(lying, middle));
		}

		/// <summary>
		/// Has a viking on its way to wood or loot outside the village head home when there's danger near it, noting where,
		/// so it doesn't set out that way again while the danger is still there (see LeftForDanger)
		/// </summary>
		/// <param name="after">What it was after, for the test log, like "wood"</param>
		/// <returns>True when it heads home</returns>
		private bool TurnsBack(string after)
		{
			Vector3 position = transform.position;
			if (!DangerNear(position, ForageSafety, out Character enemy))
			{
				return(false);
			}
			turnedBackAt = position;
			TestLog.Count("Trips out of the village turned back, a monster near", after);
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Turned back: " + TestLog.Name(humanoid, "F1") + " leaves the " + after + " it was after out of the village and heads home, " + TestLog.Name(enemy, "F1") + " " + Vector3.Distance(enemy.transform.position, position).ToString("F0") + "m off");
			}
			Flee(FleeReason.Forage);
			return(true);
		}

		/// <summary>
		/// Picks food the viking has reached, the same as a player picking it, so it grows back as usual - carried for a
		/// chest rather than dropped, and counted as gathered in the test log's totals. The forage job notes it in the
		/// village's food ledger, since what's picked on the road is eaten there rather than brought home
		/// </summary>
		/// <remarks>
		/// It picks as much as a player would - scaled by the world's resource rate, unless the pickable isn't scaled -
		/// and, following Pickable.Interact, gets the pickable's bonus from the skill picking it raises, as often as the
		/// pickable's chance at full skill, scaled by how far up the skill the viking is (see ForageBonus). What raises
		/// no skill, like flint and stone, gives no bonus and raises nothing. Every client shows the bonus above the
		/// viking with the pickable's bonus sound, and the skill rises for each pick, the same as a player's
		/// </remarks>
		/// <param name="pickable">The pickable</param>
		/// <param name="only">The prefab name of the one thing the viking is after, or null</param>
		/// <returns>How many it picked</returns>
		private int PickForage(Pickable pickable, string only)
		{
			if (!Forageable(pickable, only))
			{
				return(0);
			}
			ItemDrop.ItemData food = ForageItem(pickable);
			if (food == null)
			{
				return(0);
			}
			int carried = Pick(pickable, food);
			TestLog.Count("Gathered", TestLog.ItemName(food), carried);
			return(carried);
		}

		/// <summary>
		/// Picks a pickable the viking has reached, the same as a player picking it, carrying what it gives for a chest
		/// (see PickForage) - leaving it to the caller to count, since a forager's pick is gathered and a farmer's
		/// harvested
		/// </summary>
		/// <param name="pickable">The pickable, which can be picked</param>
		/// <param name="food">What it gives</param>
		/// <returns>How many it picked</returns>
		private int Pick(Pickable pickable, ItemDrop.ItemData food)
		{
			int amount = ForageAmount(pickable);
			Skills.SkillType skill = pickable.m_pickRaiseSkill;
			float skillFactor = ((skill != Skills.SkillType.None) ? humanoid.GetSkillFactor(skill) : 0f);
			int bonus = ForageBonus(skill, skillFactor, pickable.m_maxLevelBonusChance, pickable.m_bonusYieldAmount, Random.value);
			int room = CarryRoom(food, CarryLoot);
			if (room < amount)
			{
				return(0);
			}
			bonus = Mathf.Min(bonus, room - amount);
			// The bonus goes out before the pick, since picking something that doesn't grow back destroys it and its ZDO
			// at once on its owner
			if (bonus > 0)
			{
				VillageSignals.SendForageBonus(pickable.m_nview.GetZDO().m_uid, nview.GetZDO().m_uid, bonus);
			}
			Vector3 at = pickable.transform.position;
			List<ItemDrop.ItemData> extras = ((pickable.m_extraDrops != null && !pickable.m_extraDrops.IsEmpty()) ? new List<ItemDrop.ItemData>(pickable.m_extraDrops.GetDropListItems()) : null);
			pickable.m_pickEffector.Create(at, Quaternion.identity);
			pickable.m_nview.InvokeRPC(ZNetView.Everybody, "RPC_SetPicked", true);
			if (viking != null && skill != Skills.SkillType.None)
			{
				viking.RaiseSkill(skill, 1f);
			}
			int carried = Carry(food, amount + bonus, CarryLoot);
			if (extras != null)
			{
				CarryExtras(extras, at);
			}
			return(carried);
		}

		/// <summary>
		/// Has the viking carry what a pick gives besides what it's picked for, like the seeds of poteitr (see
		/// Pickable.RPC_Pick) - dropping what it has no room for where it was picked
		/// </summary>
		/// <param name="extras">What the pick gives besides</param>
		/// <param name="at">Where it was picked</param>
		private void CarryExtras(List<ItemDrop.ItemData> extras, Vector3 at)
		{
			foreach (ItemDrop.ItemData extra in extras)
			{
				int left = extra.m_stack - Carry(extra, extra.m_stack, CarryLoot);
				if (left > 0)
				{
					ItemDrop.DropItem(extra, left, at + Vector3.up * 0.5f, Quaternion.identity);
				}
			}
		}

		/// <summary>
		/// Works out the bonus a pick gives, following Pickable.Interact - only for a pickable whose picking raises a
		/// skill, as often as its chance at full skill, scaled by how far up that skill the picker is
		/// </summary>
		/// <param name="skill">The skill picking it raises, or None</param>
		/// <param name="skillFactor">How far up that skill the picker is, from 0 to 1</param>
		/// <param name="maxLevelBonusChance">The pickable's chance of a bonus at full skill</param>
		/// <param name="bonusYieldAmount">How much more a bonus gives</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>How much more it gives, or 0 for no bonus</returns>
		internal static int ForageBonus(Skills.SkillType skill, float skillFactor, float maxLevelBonusChance, int bonusYieldAmount, float roll)
		{
			if (skill == Skills.SkillType.None || roll >= skillFactor * maxLevelBonusChance)
			{
				return(0);
			}
			return(Mathf.Max(0, bonusYieldAmount));
		}

		/// <summary>
		/// Works out how much food picking a pickable gives before any bonus - its amount scaled by the world's resource
		/// rate, the same as for a player, unless it isn't scaled
		/// </summary>
		/// <param name="pickable">The pickable</param>
		/// <returns>How many</returns>
		private static int ForageAmount(Pickable pickable)
		{
			int amount = Mathf.Max(1, pickable.m_amount);
			if (pickable.m_dontScale || Game.instance == null || pickable.m_itemPrefab == null)
			{
				return(amount);
			}
			return(Mathf.Max(1, Mathf.Max(pickable.m_minAmountScaled, Game.instance.ScaleDrops(pickable.m_itemPrefab, amount))));
		}

		/// <summary>
		/// Finds work taking the honey from the village's beehives - in a city, for one whose profession forages while no
		/// Brewer sees to them (see LeavesHoneyToBrewer) - as soon as a hive is ripe (see RipeAt), since a full hive makes
		/// no more until its honey is taken. The forage goes to the ripe hive first (see FindHive), and a hive with less in
		/// it is left to the rolled forage. It's the viking's own work, ahead of the upkeep and of the chores of a
		/// profession taken up for the day
		/// </summary>
		/// <returns>The job, or null when no hive is ripe, enough of the village are foraging, or it's left to the Brewer or
		/// an NPC viking</returns>
		private Job FindRipeHoneyWork()
		{
			// Left to an NPC viking before the job is made, since a forage ended before it began would count as a food run
			if (OtherDoing(ForagingKey) || LeavesHoneyToBrewer() || FindHive(true) == null || LeavesToNPC("Forage"))
			{
				return(null);
			}
			return(new ForageJob(this));
		}

		/// <summary>
		/// Foraging by day - taking the honey from the beehives built in the village, and picking berries, mushrooms and
		/// other food growing within ForageReach of the village, and flint, away from enemies, until it carries ForageLoad or
		/// there's no more a chest has room for, then going home, where it puts what it gathered away as loot
		/// </summary>
		/// <remarks>
		/// When an enemy comes for it or it's hurt outside the village, UpdateFlee runs it home for help
		/// </remarks>
		private class ForageJob : Job
		{
			private Pickable target;
			private Beehive hive;
			private ZDOID targetId;
			private int picked;
			private float pickAt = -1f;
			private float nextRenew;

			/// <summary>
			/// The food and raw food the viking carried as it began, and whether it found anything to gather, for the test
			/// log's count of how the forage ended (see LogFoodRun)
			/// </summary>
			private int carriedAtStart;
			private bool found;

			/// <summary>
			/// The enemy near the viking that turned it back, with where it is and how far off, for the test log, or null
			/// </summary>
			private string turnedBackBy;

			/// <summary>
			/// How near the viking walks to the food it's after, in meters (see ReachFromStand) - it picks it as soon as it
			/// reaches it on the way (see Reaches)
			/// </summary>
			private float reach = ItemReach;

			/// <summary>
			/// The prefab name of the one thing the viking gathers, like stone for a hoe, or null for any food or flint
			/// </summary>
			private readonly string only;

			/// <summary>
			/// Whether the viking takes the beehives' honey - unless it's after the one thing it gathers
			/// </summary>
			public bool TakesHoney => only == null;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="onlyItem">The prefab name of the one thing it gathers, leaving the beehives alone, or null
			/// for any food or flint</param>
			public ForageJob(VillageLife owner, string onlyItem = null) : base(owner)
			{
				only = onlyItem;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name, and the one thing it gathers</returns>
			public override string Describe()
			{
				return((only != null) ? "Forage (" + only + ")" : "Forage");
			}

			/// <summary>
			/// Notes that the viking is foraging, so no other viking of the village starts to
			/// </summary>
			public override void Begin()
			{
				life.SetDoing(ForagingKey, true);
				nextRenew = Time.time + ClaimRenew;
				carriedAtStart = life.LogFoodCarried();
			}

			/// <summary>
			/// Checks whether the food the viking is after is outside the village
			/// </summary>
			/// <returns>True when it is</returns>
			public override bool Outing()
			{
				return(target != null && !life.village.Contains(target.transform.position));
			}

			/// <summary>
			/// Finds the nearest food, walks to it and picks it, until it has gathered enough - heading home as soon as
			/// an enemy comes near, and noting where, so it doesn't set out that way again while there's still danger there
			/// (see LeftForDanger). On the Harvest Festival's morning it takes only the beehives' honey, as much as it
			/// can carry (see FestivalHoneyOnly)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has gathered enough or there's no more to gather, or it's dusk</returns>
			public override bool Tick(float dt)
			{
				bool honeyOnly = (TakesHoney && life.FestivalHoneyOnly());
				if (IsNight() || IsDusk() || (picked >= ForageLoad && !honeyOnly))
				{
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					life.SetDoing(ForagingKey, true);
					nextRenew = Time.time + ClaimRenew;
				}
				Vector3 position = life.transform.position;
				if (!life.village.Contains(position) && life.DangerNear(position, ForageSafety, out Character enemy))
				{
					life.turnedBackAt = position;
					if (TestLog.On)
					{
						turnedBackBy = TestLog.Name(enemy) + ", " + Vector3.Distance(enemy.transform.position, position).ToString("F0") + "m off";
					}
					life.fleeing = true;
					return(true);
				}
				if (hive != null)
				{
					return(Harvest(dt));
				}
				if (target == null || honeyOnly || !Forageable(target, only))
				{
					Release();
					// The village's beehives come first, since they're close by
					hive = (TakesHoney ? life.FindHive() : null);
					if (hive != null)
					{
						found = true;
						targetId = hive.m_nview.GetZDO().m_uid;
						Claim(targetId);
						pickAt = -1f;
						return(false);
					}
					if (honeyOnly)
					{
						life.EndFestivalHoney();
						return(true);
					}
					target = life.FindForage(only, out Vector3 stand);
					if (target == null)
					{
						return(true);
					}
					found = true;
					reach = ReachFromStand(Utils.DistanceXZ(stand, target.transform.position));
					targetId = target.m_nview.GetZDO().m_uid;
					Claim(targetId);
					life.UpdateOuting(Outing());
					pickAt = -1f;
				}
				if (pickAt >= 0f)
				{
					if (Time.time < pickAt)
					{
						return(false);
					}
					// Read before the pick, which destroys what doesn't grow back
					ItemDrop.ItemData gives = ForageItem(target);
					int got = life.PickForage(target, only);
					FoodLedger.In(life.village, "gathered", gives, got);
					// Only food picked counts as food found around the village, not flint, stone or what the cauldron takes
					if (got > 0 && VikingFood.IsFood(ForageFood(target)))
					{
						life.NoteFoodFound();
					}
					picked += got;
					Release();
					target = null;
					return(false);
				}
				if (!life.WalkToReach(dt, target.gameObject, target.transform.position, reach))
				{
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(target.m_nview);
						Release();
						target = null;
					}
					return(false);
				}
				life.Face(target.transform.position);
				VikingPoses.Interact(life.humanoid);
				pickAt = Time.time + ReachTime;
				return(false);
			}

			/// <summary>
			/// Walks to the beehive and takes its honey - leaving a hive it can't get to alone
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>False, so the job goes on</returns>
			private bool Harvest(float dt)
			{
				if (hive == null || hive.GetHoneyLevel() <= 0)
				{
					Release();
					hive = null;
					return(false);
				}
				if (pickAt >= 0f)
				{
					if (Time.time < pickAt)
					{
						return(false);
					}
					picked += life.TakeHoney(hive);
					Release();
					hive = null;
					return(false);
				}
				if (!life.WalkToReach(dt, hive.gameObject, hive.transform.position, ChestReach))
				{
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(hive.m_nview);
						Release();
						hive = null;
					}
					return(false);
				}
				life.Face(hive.transform.position);
				VikingPoses.Interact(life.humanoid);
				pickAt = Time.time + ReachTime;
				return(false);
			}

			/// <summary>
			/// Lets go of the food or beehive it was after
			/// </summary>
			private void Release()
			{
				if (targetId != ZDOID.None)
				{
					Release(targetId);
					targetId = ZDOID.None;
				}
			}

			/// <summary>
			/// Lets go of the food it was after, keeping what it gathered to put away, and notes it's no longer foraging -
			/// counting how a forage for food ended for the test log (see LogFoodRun)
			/// </summary>
			public override void End()
			{
				if (only == null)
				{
					string why = (!found ? "nothing to gather found" : ((IsNight() || IsDusk()) ? "dusk" : (life.fleeing ? "fled" : "stopped before picking anything")));
					life.LogFoodRun("forage", carriedAtStart, why, ((why == "fled" && turnedBackBy != null) ? " from " + turnedBackBy : ""));
				}
				Release();
				life.SetDoing(ForagingKey, false);
			}
		}
	}
}
