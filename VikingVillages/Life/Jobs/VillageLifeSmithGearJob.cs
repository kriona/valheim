using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Smith crafting new gear for its PC vikings - each piece goes in a chest that keeps it, for a viking to
	/// take up as better gear (see UpgradeJob), while they upgrade and line their own - and a city viking getting the
	/// weapon it's missing
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Seconds between the Smith's looks at the new piece the city's goal is, and at the gear it could craft from what
		/// the city can spare, which goes through every recipe
		/// </summary>
		private const float SmithGoalGearInterval = 10f;
		private const float SmithSpareGearInterval = 30f;

		/// <summary>
		/// When the Smith next looks at each, in Time.time seconds
		/// </summary>
		private float nextSmithGoalGear;
		private float nextSmithSpareGear;

		/// <summary>
		/// Seconds between the looks a viking on watch takes for a weapon it's missing before it goes to its post, so one
		/// that can't be made doesn't keep it from the post, and when it next looks, in Time.time seconds
		/// </summary>
		private const float WatchWeaponInterval = 120f;
		private float nextWatchWeapon;

		/// <summary>
		/// Checks whether a village's goal is a new piece of gear for a viking, rather than an upgrade, a lining, a piece
		/// to build back, the butcher knife or a farm tool
		/// </summary>
		/// <param name="goal">The goal's prefab name, with its prefix, or ""</param>
		/// <param name="quality">The quality it's to be at</param>
		/// <returns>True when it is</returns>
		internal static bool IsNewGearGoal(string goal, int quality)
		{
			return(!string.IsNullOrEmpty(goal) && quality <= 1 && goal != ButcherKnifePrefab && !goal.StartsWith(BuildGoalPrefix) && !goal.StartsWith(ToolGoalPrefix) && !goal.StartsWith(LiningGoalPrefix));
		}

		/// <summary>
		/// Finds the new piece of gear a city's goal is for its Smith to craft, once the city has everything it takes and
		/// while a PC viking still wants one made (see StillWanted)
		/// </summary>
		/// <returns>The job, or null when the goal isn't a new piece or it can't be crafted now</returns>
		private Job FindSmithGoalGear()
		{
			if (village == null || !village.IsCity() || Time.time < nextSmithGoalGear)
			{
				return(null);
			}
			nextSmithGoalGear = Time.time + SmithGoalGearInterval;
			string goal = village.Zdo.GetString(GoalKey, "");
			int quality = village.Zdo.GetInt(GoalQualityKey, 1);
			if (!IsNewGearGoal(goal, quality))
			{
				return(null);
			}
			PlanStep step = CurrentGoalStep(village);
			if (step == null || step.Kind != StepKind.Ready || !StillWanted(village, village.Vikings(), goal, quality))
			{
				return(null);
			}
			return(SmithGearJob(goal));
		}

		/// <summary>
		/// Finds a new piece of gear for a city's Smith to craft from what its chests can spare past its goal (see
		/// CanSpareCraft) - for the PC viking with the weakest gear who wants one, the best the city can make of the first
		/// kind it wants, in the order of CraftedGearKinds
		/// </summary>
		/// <returns>The job, or null when there's nothing a viking wants that the city can make</returns>
		private Job FindSmithSpareGear()
		{
			if (village == null || !village.IsCity() || ObjectDB.instance == null || Time.time < nextSmithSpareGear)
			{
				return(null);
			}
			nextSmithSpareGear = Time.time + SmithSpareGearInterval;
			long start = PerfLog.Start();
			List<ItemDrop.ItemData> pieces = SpareGear();
			start = PerfLog.Next(PerfLog.FindGroup, "Smith's spare gear: what can be made", start);
			Job job = ((pieces.Count > 0) ? FindSpareGearJob(pieces) : null);
			PerfLog.End(PerfLog.FindGroup, "Smith's spare gear: who wants it", start);
			return(job);
		}

		/// <summary>
		/// Finds which new piece of gear a city's Smith crafts of those it can (see FindSmithSpareGear)
		/// </summary>
		/// <param name="pieces">The gear the city can craft (see SpareGear)</param>
		/// <returns>The job, or null when no viking wants any the Smith can craft</returns>
		private Job FindSpareGearJob(List<ItemDrop.ItemData> pieces)
		{
			List<ItemDrop.ItemData> waiting = WaitingGear(village);
			foreach (Humanoid wearer in WeakestFirst(village, village.Vikings()))
			{
				VikingCore core = wearer.GetComponent<VikingCore>();
				foreach (string kind in CraftedGearKinds)
				{
					ItemDrop.ItemData best = null;
					foreach (ItemDrop.ItemData piece in pieces)
					{
						if (CraftedGearKind(piece) == kind && WantsMade(village, wearer, piece, waiting) && (best == null || core.GearValue(piece) > core.GearValue(best)))
						{
							best = piece;
						}
					}
					Job job = ((best != null) ? SmithGearJob(best.m_dropPrefab.name) : null);
					if (job != null)
					{
						return(job);
					}
				}
			}
			return(null);
		}

		/// <summary>
		/// Lists the gear the city can craft from what its chests can spare past its goal and what it keeps for tools and
		/// arrows (see CityTools.Reserve), and has a chest with room for. The chests are counted once, as nothing in them
		/// changes while it looks, and only a recipe they hold enough for is planned
		/// </summary>
		/// <returns>One new item of each</returns>
		private List<ItemDrop.ItemData> SpareGear()
		{
			List<Container> chests = UsableChests();
			Dictionary<string, int> stock = CountStock(chests);
			List<ItemDrop.ItemData> pieces = new List<ItemDrop.ItemData>();
			foreach (Recipe recipe in ObjectDB.instance.m_recipes)
			{
				if (!Crafts(recipe) || !HoldsFor(recipe, stock))
				{
					continue;
				}
				ItemDrop.ItemData item = ItemOf(recipe.m_item.gameObject.name);
				if (item != null && CraftedGearKind(item) != null && CanSpareCraft(item.m_dropPrefab.name, chests, true, stock) && CityKeepsGear(village, item))
				{
					pieces.Add(item);
				}
			}
			return(pieces);
		}

		/// <summary>
		/// Checks whether a count of what the chests hold has what a recipe takes besides wood, which comes in several
		/// kinds
		/// </summary>
		/// <param name="recipe">The recipe</param>
		/// <param name="stock">How many of each item the chests hold, by prefab name</param>
		/// <returns>True when it does</returns>
		private static bool HoldsFor(Recipe recipe, Dictionary<string, int> stock)
		{
			foreach (Piece.Requirement requirement in recipe.m_resources)
			{
				int amount = CraftAmount(requirement, 1);
				if (amount > 0 && !WoodItems.Contains(requirement.m_resItem.gameObject.name) && CountOf(stock, requirement.m_resItem.gameObject.name) < amount)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Makes the Smith's job crafting a new piece of gear and putting it in a chest
		/// </summary>
		/// <param name="prefab">The piece's prefab name</param>
		/// <returns>The job, or null when the chests the Smith can use don't hold what it takes past what the city's other
		/// vikings are crafting with, or the city has no station for it</returns>
		private Job SmithGearJob(string prefab)
		{
			ArrowPlan plan = PlanCraft(prefab, out string _);
			if (plan == null || plan.Station == null || plan.Wood > VillageWood() - PromisedToOthers(RecipeWood) || !LeavesPromised(plan))
			{
				return(null);
			}
			return(new WeaponJob(this, plan, prefab, "Crafting " + Localization.instance.Localize(ItemOf(prefab).m_shared.m_name) + " for the city", true));
		}

		/// <summary>
		/// Lists the gear waiting for a viking of a city to take it up - what its chests hold, and what its vikings are on
		/// their way to put in one, like a piece the Smith has just crafted - leaving out the tools the Smithy's chest
		/// keeps, and those on their way to it, which no viking takes up (see CityTools.KeptAsTool)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The gear, none outside a city</returns>
		private static List<ItemDrop.ItemData> WaitingGear(Village village)
		{
			List<ItemDrop.ItemData> waiting = new List<ItemDrop.ItemData>();
			if (!village.IsCity())
			{
				return(waiting);
			}
			foreach (Container chest in VillageChests(village))
			{
				string role = CityChests.RoleNameOf(chest);
				waiting.AddRange(chest.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => CraftedGearKind(item) != null && !VikingItems.IsCarried(item) && !CityTools.KeptAsTool(role, PrefabNames.Of(item))));
			}
			foreach (Character character in village.Vikings())
			{
				if (character is Humanoid humanoid)
				{
					waiting.AddRange(humanoid.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => CraftedGearKind(item) != null && IsCarriedFor(item, CarryLoot) && !CityTools.KeptAsTool(CityTools.SmithyChest, PrefabNames.Of(item))));
				}
			}
			return(waiting);
		}

		/// <summary>
		/// Checks whether a viking wants a new piece of gear made - one it would take up over its own, a trinket only while
		/// it wears none. In a city, where the piece goes in a chest, it also has to be one the viking takes from there
		/// (see WantsFromChest), with nothing of its kind the viking would take up waiting already (see WaitingGear)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="wearer">The viking</param>
		/// <param name="piece">The piece, new</param>
		/// <param name="waiting">The gear waiting in the city (see WaitingGear)</param>
		/// <returns>True when it does</returns>
		private static bool WantsMade(Village village, Humanoid wearer, ItemDrop.ItemData piece, List<ItemDrop.ItemData> waiting)
		{
			VikingCore core = wearer.GetComponent<VikingCore>();
			if (core == null || !core.WouldTakeUp(piece) || (piece.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trinket && wearer.m_trinketItem != null))
			{
				return(false);
			}
			if (!village.IsCity())
			{
				return(true);
			}
			CityProfessions.Profession profession = CityProfessions.OwnOf(wearer.m_nview.GetZDO());
			if (profession == CityProfessions.Profession.None || CityGear.FromWeaver(profession, piece.m_shared.m_itemType))
			{
				return(false);
			}
			string kind = CraftedGearKind(piece);
			return(!waiting.Exists((ItemDrop.ItemData item) => CraftedGearKind(item) == kind && core.WouldTakeUp(item)));
		}

		/// <summary>
		/// Checks whether one of a city's chests that keeps a piece of gear for good has room for it, so a new one can be
		/// put where a viking finds it - not one that keeps it as a tool, which no viking takes up (see
		/// CityTools.KeptAsTool)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="piece">The piece</param>
		/// <returns>True when one has</returns>
		private static bool CityKeepsGear(Village village, ItemDrop.ItemData piece)
		{
			return(VillageChests(village).Exists((Container chest) => CityChests.KeepsOf(chest) is CityChests.Kept[] keeps && !CityChests.Misplaced(keeps, CityChests.FactsOf(piece)) && !CityTools.KeptAsTool(CityChests.RoleNameOf(chest), PrefabNames.Of(piece)) && CityChests.RoomIn(keeps, chest, piece) > 0));
		}

		/// <summary>
		/// Lists a village's PC vikings by what the gear they wear is worth, the weakest first (see WornValue) - in a city
		/// leaving out its guests, who aren't its own to arm
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="vikings">The village's vikings</param>
		/// <returns>The vikings</returns>
		private static List<Humanoid> WeakestFirst(Village village, List<Character> vikings)
		{
			List<KeyValuePair<float, Humanoid>> ranked = new List<KeyValuePair<float, Humanoid>>();
			foreach (Character character in vikings)
			{
				VikingCore core = ((character != null) ? character.GetComponent<VikingCore>() : null);
				Humanoid humanoid = character as Humanoid;
				if (core != null && humanoid != null && !VikingCore.IsNPCViking(humanoid) && !CityGuest(village, humanoid))
				{
					ranked.Add(new KeyValuePair<float, Humanoid>(WornValue(core, humanoid), humanoid));
				}
			}
			ranked.Sort((KeyValuePair<float, Humanoid> a, KeyValuePair<float, Humanoid> b) => a.Key.CompareTo(b.Key));
			return(ranked.ConvertAll((KeyValuePair<float, Humanoid> entry) => entry.Value));
		}

		/// <summary>
		/// Checks whether a viking is in a city without being one of its own, like a traveler
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="humanoid">The viking</param>
		/// <returns>True when it is</returns>
		private static bool CityGuest(Village village, Humanoid humanoid)
		{
			return(village.IsCity() && CityProfessions.OwnOf(humanoid.m_nview.GetZDO()) == CityProfessions.Profession.None);
		}

		/// <summary>
		/// Finds how a city's PC viking gets the weapon it's missing of the two every viking carries - taking one up from a
		/// chest, or else crafting it (see FindSidearmWork)
		/// </summary>
		/// <returns>The job, or null outside a city, or when it has both or can't get the one it's missing</returns>
		private Job FindCityWeaponWork()
		{
			if (village == null || !village.IsCity() || Peaceful() || IsDvergr() || viking == null || ((BowAmmo() != null || viking.IsMage()) && viking.MeleeDamage() > 0f))
			{
				return(null);
			}
			if (CarriedLoot() == null)
			{
				Container armory = Nearest(UsableChests().FindAll((Container chest) => UpgradeIn(chest, true) != null));
				if (armory != null)
				{
					return(new UpgradeJob(this, armory));
				}
			}
			return(FindSidearmWork());
		}

		/// <summary>
		/// Finds how a viking on watch gets a weapon it's missing before it goes to its post (see FindCityWeaponWork), and
		/// writes it to the log
		/// </summary>
		/// <returns>The job, or null when it isn't on watch, has both weapons, can't get the one it's missing or has looked
		/// lately</returns>
		private Job FindWatchWeaponWork()
		{
			if (Time.time < nextWatchWeapon || !OnWatch(out CityWatch.Role role))
			{
				return(null);
			}
			Job job = FindCityWeaponWork();
			if (job != null)
			{
				nextWatchWeapon = Time.time + WatchWeaponInterval;
				NoteWatchJobAhead(job, "gets the weapon it's missing first", role);
			}
			return(job);
		}

		/// <summary>
		/// Checks whether the viking is one of a city's Watch with its schedule having it on watch now
		/// </summary>
		/// <param name="role">Set to its role on watch</param>
		/// <returns>True when it is</returns>
		private bool OnWatch(out CityWatch.Role role)
		{
			role = default(CityWatch.Role);
			return(village != null && village.IsCity() && CityActivity() == CitySchedule.Activity.Work && CityWatch.RoleOf(village, nview.GetZDO(), out role));
		}

		/// <summary>
		/// How long before its watch one of a city's Watch starts no more work on its gear, in hours - longer than an
		/// upgrade takes, so what it takes isn't left in its pack through the watch
		/// </summary>
		internal const float GearWorkBeforeWatch = 2.5f;

		/// <summary>
		/// Checks whether the viking leaves upgrading its gear for later because it's on watch or about to be (see
		/// GearWorkBeforeWatch)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool WatchBeforeGear()
		{
			ZDO zdo = nview.GetZDO();
			if (village == null || !village.IsCity() || EnvMan.instance == null || CityProfessions.Of(zdo) != CityProfessions.Profession.Watch)
			{
				return(false);
			}
			return(OnWatch(out CityWatch.Role _) || CitySchedule.WorkStartsWithin(CityProfessions.Profession.Watch, CityProfessions.ShiftOf(zdo), DayClock.Now() * 24f, GearWorkBeforeWatch));
		}
	}
}
