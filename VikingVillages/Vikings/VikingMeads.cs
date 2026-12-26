using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// A viking's meads - how much a healing or stamina mead gives back and how long until it can drink another, its
	/// drinking a healing mead in a fight when it's badly hurt, a stamina mead swimming when it's about to drown or in a
	/// fight when it's badly hurt and too tired to roll (see MeadRules) and a poison resistance mead in a
	/// fight with something that poisons
	/// </summary>
	internal static class VikingMeads
	{
		/// <summary>
		/// Gets how much a healing mead heals - at once and over time
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>The health, or 0 for anything else</returns>
		public static float HealOf(ItemDrop.ItemData item)
		{
			if (item == null || item.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Consumable || item.m_shared.m_food > 0f)
			{
				return(0f);
			}
			SE_Stats stats = item.m_shared.m_consumeStatusEffect as SE_Stats;
			return((stats != null) ? stats.m_healthUpFront + stats.m_healthOverTime : 0f);
		}

		/// <summary>
		/// Checks whether an item is a healing mead
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it heals</returns>
		public static bool IsMead(ItemDrop.ItemData item)
		{
			return(HealOf(item) > 0f);
		}

		/// <summary>
		/// Checks whether an item is a mead that has its drinker resist poison
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		public static bool GuardsPoison(ItemDrop.ItemData item)
		{
			if (item == null || item.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Consumable || item.m_shared.m_food > 0f)
			{
				return(false);
			}
			SE_Stats stats = item.m_shared.m_consumeStatusEffect as SE_Stats;
			return(stats != null && stats.m_mods.Exists((HitData.DamageModPair mod) => mod.m_type == HitData.DamageType.Poison && VillageLife.ResistsPoison(mod.m_modifier)));
		}

		/// <summary>
		/// Checks whether a viking resists poison already - by its armor, a mead's effect or a forsaken power
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>True when it does</returns>
		public static bool ResistsPoison(Humanoid viking)
		{
			return(VillageLife.ResistsPoison(viking.GetDamageModifiers().GetModifier(HitData.DamageType.Poison)));
		}

		/// <summary>
		/// Finds a poison resistance mead a viking may drink (see Drinkable)
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>The mead, or null when it has none</returns>
		public static ItemDrop.ItemData PoisonMeadOf(Humanoid viking)
		{
			return(viking.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => GuardsPoison(item) && Drinkable(item)));
		}

		/// <summary>
		/// Has a viking in a fight drink a poison resistance mead it has when an enemy near it poisons (see
		/// VikingPowers.PoisonNear) - unless it resists poison already, or is about to by the Queen's power
		/// </summary>
		/// <param name="viking">The viking, on its owner</param>
		/// <param name="powers">Its forsaken powers</param>
		/// <returns>True when it drinks one</returns>
		public static bool DrinkAgainstPoison(Humanoid viking, VikingPowers powers)
		{
			ItemDrop.ItemData mead = PoisonMeadOf(viking);
			if (mead == null || ResistsPoison(viking) || !powers.PoisonNear() || powers.QueenComing())
			{
				return(false);
			}
			Drink(viking, mead);
			TestLog.Count("Meads", "poison resistance meads drunk in a fight");
			return(true);
		}

		/// <summary>
		/// Gets how long after drinking a healing mead a viking waits to drink another - as long as its effect lasts, as
		/// the game keeps a player from drinking another of its kind until then (see Player.CanConsumeItem)
		/// </summary>
		/// <param name="item">The mead</param>
		/// <returns>How long, in seconds, or 0 for an item with no effect</returns>
		public static float CooldownOf(ItemDrop.ItemData item)
		{
			StatusEffect effect = ((item != null) ? item.m_shared.m_consumeStatusEffect : null);
			return((effect != null) ? effect.m_ttl : 0f);
		}

		/// <summary>
		/// Gets how much stamina a stamina mead gives - at once and over time, a share of the drinker's max stamina for
		/// one that gives that
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="maxStamina">The most stamina the drinker can have</param>
		/// <returns>The stamina, or 0 for anything else, like a mead that only speeds its regen</returns>
		public static float StaminaOf(ItemDrop.ItemData item, float maxStamina)
		{
			if (item == null || item.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Consumable || item.m_shared.m_food > 0f)
			{
				return(0f);
			}
			SE_Stats stats = item.m_shared.m_consumeStatusEffect as SE_Stats;
			if (stats == null)
			{
				return(0f);
			}
			float overTime = (stats.m_staminaOverTimeIsFraction ? stats.m_staminaOverTime * maxStamina : stats.m_staminaOverTime);
			return(UnityEngine.Mathf.Max(0f, stats.m_staminaUpFront + overTime));
		}

		/// <summary>
		/// The meads a viking may drink and how much each gives back, gathered by Pick, kept between calls so they make
		/// no garbage
		/// </summary>
		private static readonly List<ItemDrop.ItemData> meadsFound = new List<ItemDrop.ItemData>();
		private static readonly List<float> healsFound = new List<float>();

		/// <summary>
		/// Has a viking drink a healing mead when it's badly hurt (see MeadRules.Hurt) - one of its own or one it
		/// carries for a quest, picked by MeadRules.Pick, while no mead's effect is on it - the way a player drinks one
		/// (see Player.ConsumeItem), with the game's effect healing it
		/// </summary>
		/// <param name="viking">The viking, on its owner</param>
		/// <param name="when">When it drinks, for the test log's count, like "in a fight"</param>
		/// <returns>True when it drinks one</returns>
		public static bool DrinkIfHurt(Humanoid viking, string when)
		{
			if (viking == null || viking.IsDead() || !MeadRules.Hurt(viking.GetHealth(), viking.GetMaxHealth()))
			{
				return(false);
			}
			ItemDrop.ItemData mead = Pick(viking, false, viking.GetMaxHealth() - viking.GetHealth());
			if (mead == null)
			{
				return(false);
			}
			Drink(viking, mead);
			TestLog.Count("Meads", "drunk " + when);
			return(true);
		}

		/// <summary>
		/// Has a swimming viking about to drown drink a stamina mead (see MeadRules.AboutToDrown) - one of its own or one
		/// it carries for a quest, picked by MeadRules.Pick, while no stamina mead's effect is on it - with the game's
		/// effect filling its stamina (see LivingVikingBody.AddStamina)
		/// </summary>
		/// <param name="viking">The viking, on its owner</param>
		/// <param name="missing">The stamina it's missing</param>
		/// <returns>True when it drinks one</returns>
		public static bool DrinkForStamina(Humanoid viking, float missing)
		{
			if (viking == null || viking.IsDead())
			{
				return(false);
			}
			ItemDrop.ItemData mead = Pick(viking, true, missing);
			if (mead == null)
			{
				return(false);
			}
			Drink(viking, mead);
			TestLog.Count("Meads", "stamina meads drunk swimming");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Water: " + TestLog.Label(viking) + " at " + Coords.Of(viking.transform.position) + " is about to drown, so it drinks " + mead.m_shared.m_name);
			}
			return(true);
		}

		/// <summary>
		/// Has a badly hurt viking in a fight, or running from one, drink a stamina mead when it was just too tired to roll
		/// out of the way of an attack (see MeadRules.TooTiredToRoll) - unless it has a healing mead it can drink, which
		/// comes first
		/// </summary>
		/// <param name="viking">The viking, on its owner</param>
		/// <param name="badlyHurt">Whether it's badly hurt (see VillageLife.BadlyHurt)</param>
		/// <returns>True when it drinks one</returns>
		public static bool DrinkToRoll(LivingVikingBody viking, bool badlyHurt)
		{
			if (viking == null || viking.IsDead() || !viking.Dodges() || !MeadRules.TooTiredToRoll(badlyHurt, viking.Stamina(), viking.RollCost(), viking.Dodge.SinceTired()))
			{
				return(false);
			}
			if (Pick(viking, false, viking.GetMaxHealth() - viking.GetHealth()) != null)
			{
				return(false);
			}
			ItemDrop.ItemData mead = Pick(viking, true, viking.MaxStamina() - viking.Stamina());
			if (mead == null)
			{
				return(false);
			}
			Drink(viking, mead);
			TestLog.Count("Meads", "stamina meads drunk too tired to roll");
			return(true);
		}

		/// <summary>
		/// Checks whether an item is a stamina mead, one that gives stamina rather than only speeding its regen
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		public static bool IsStaminaMead(ItemDrop.ItemData item)
		{
			return(StaminaOf(item, 1f) > 0f);
		}

		/// <summary>
		/// Finds a stamina mead a viking may drink (see Drinkable)
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>The mead, or null when it has none</returns>
		public static ItemDrop.ItemData StaminaMeadOf(Humanoid viking)
		{
			return(viking.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => IsStaminaMead(item) && Drinkable(item)));
		}

		/// <summary>
		/// Picks the healing or stamina mead a viking drinks (see MeadRules.Pick), from those it may drink (see
		/// Drinkable) - none while the effect of one of them is still on it, as the game keeps a player from drinking
		/// another of its kind until then (see Player.CanConsumeItem)
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="forStamina">True for a stamina mead, false for a healing mead</param>
		/// <param name="missing">The stamina or health it's missing</param>
		/// <returns>The mead, or null when it drinks none</returns>
		private static ItemDrop.ItemData Pick(Humanoid viking, bool forStamina, float missing)
		{
			List<ItemDrop.ItemData> meads = meadsFound;
			List<float> heals = healsFound;
			meads.Clear();
			heals.Clear();
			float maxStamina = viking.GetMaxStamina();
			foreach (ItemDrop.ItemData item in viking.GetInventory().GetAllItems())
			{
				float heal = (forStamina ? StaminaOf(item, maxStamina) : HealOf(item));
				if (heal <= 0f || !Drinkable(item))
				{
					continue;
				}
				StatusEffect effect = item.m_shared.m_consumeStatusEffect;
				if (viking.m_seman.HaveStatusEffect(effect.NameHash()) || viking.m_seman.HaveStatusEffectCategory(effect.m_category))
				{
					return(null);
				}
				meads.Add(item);
				heals.Add(heal);
			}
			int picked = MeadRules.Pick(heals, missing);
			return((picked >= 0) ? meads[picked] : null);
		}

		/// <summary>
		/// Has a viking drink a mead the way a player drinks one (see Player.ConsumeItem) - its effect put on it, one taken
		/// from the stack, with the game's sound and the eating animation
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="mead">The mead</param>
		private static void Drink(Humanoid viking, ItemDrop.ItemData mead)
		{
			viking.m_seman.AddStatusEffect(mead.m_shared.m_consumeStatusEffect, true);
			viking.GetInventory().RemoveOneItem(mead);
			viking.m_consumeItemEffects.Create(viking.transform.position, UnityEngine.Quaternion.identity);
			viking.m_zanim.SetTrigger("eat");
		}

		/// <summary>
		/// Checks whether a viking may drink a mead in its inventory - its own, or one it carries for a quest, but not one
		/// it carries for its village's chests, crafting or trading
		/// </summary>
		/// <param name="item">The mead</param>
		/// <returns>True when it may</returns>
		private static bool Drinkable(ItemDrop.ItemData item)
		{
			return(!VikingItems.IsCarried(item) || VillageLife.IsCarriedFor(item, VillageLife.CarryQuest));
		}
	}
}
