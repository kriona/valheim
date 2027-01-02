using UnityEngine;

namespace Kriona.Vikings
{
	/// <summary>
	/// Weighing up a monster - whether it's too tough for a viking to bring down alone, and how many vikings it takes
	/// together
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// How many more hits than the viking could take a monster may need to go down before it counts as tough
		/// </summary>
		private const float ToughMargin = 1f;

		/// <summary>
		/// Weighs a monster up against the viking - it's tough when it would take more of the viking's swings to bring
		/// down, through the monster's armor, than the viking could take of its hardest hits, through the viking's
		/// armor (see MonsterThreat.Hit and SwingDamage), so a troll, bear or brute is tough for a viking in the
		/// Meadows' rags and flint, and not for one in the Plains' padded armor and black metal. A root, a player or a
		/// monster whose hit is unknown never is
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it's tough</returns>
		public bool IsTough(Character monster)
		{
			if (monster == null || monster.IsPlayer() || MonsterThreat.IsRoot(monster) || GetData() == null)
			{
				return(false);
			}
			float hit = MonsterThreat.Hit(monster);
			if (hit <= 0f)
			{
				return(false);
			}
			// Its swings are weighed through the monster's resistances and armor, so one that shrugs off its weapons, like
			// a zombie viking in armor against a spear, is tougher for it
			return(Outlasts(monster.GetMaxHealth(), hit, monster.GetBodyArmor(), humanoid.GetMaxHealth(), BodyArmor(), SwingDamage(monster.GetDamageModifiers())));
		}

		/// <summary>
		/// Checks whether a monster outlasts a viking - it would take more of the viking's swings to bring down, through
		/// the monster's armor, than ToughMargin times as many of the monster's hardest hits as the viking could take,
		/// through the viking's armor. Each side's hit counts for at least 1, so neither takes endless hits
		/// </summary>
		/// <param name="monsterHealth">The monster's health</param>
		/// <param name="monsterHit">The monster's hardest hit, before armor</param>
		/// <param name="monsterArmor">The monster's armor</param>
		/// <param name="vikingHealth">The viking's health</param>
		/// <param name="vikingArmor">The viking's armor</param>
		/// <param name="vikingStrike">What the viking deals in a swing, before armor (see SwingDamage)</param>
		/// <returns>True when it does, so the monster is tough</returns>
		internal static bool Outlasts(float monsterHealth, float monsterHit, float monsterArmor, float vikingHealth, float vikingArmor, float vikingStrike)
		{
			return(Odds(monsterHealth, monsterHit, monsterArmor, vikingHealth, vikingArmor, vikingStrike) > 1f);
		}

		/// <summary>
		/// Works out how far a monster outlasts a viking - how many of the viking's swings it takes to bring down,
		/// through the monster's armor, over ToughMargin times as many of the monster's hardest hits as the viking could
		/// take, through the viking's armor. Each side's hit counts for at least 1, so neither takes endless hits
		/// </summary>
		/// <param name="monsterHealth">The monster's health</param>
		/// <param name="monsterHit">The monster's hardest hit, before armor</param>
		/// <param name="monsterArmor">The monster's armor</param>
		/// <param name="vikingHealth">The viking's health</param>
		/// <param name="vikingArmor">The viking's armor</param>
		/// <param name="vikingStrike">What the viking deals in a swing, before armor (see SwingDamage)</param>
		/// <returns>Above 1 when the monster outlasts the viking, as many times over as it does</returns>
		internal static float Odds(float monsterHealth, float monsterHit, float monsterArmor, float vikingHealth, float vikingArmor, float vikingStrike)
		{
			// Counted as at least 1 before the armor too, since the game's armor works out nothing sensible for no damage
			float dealt = Mathf.Max(1f, HitData.DamageTypes.ApplyArmor(Mathf.Max(1f, vikingStrike), monsterArmor));
			float hitsToKill = monsterHealth / dealt;
			float taken = Mathf.Max(1f, HitData.DamageTypes.ApplyArmor(monsterHit, vikingArmor));
			float hitsToDie = vikingHealth / taken;
			return(hitsToKill / (hitsToDie * ToughMargin));
		}

		/// <summary>
		/// How many times as many vikings as an even fight takes gather before they charge a tough monster together, so a
		/// few to spare are in on it - of a group sharing the monster's hits, and of one taking them all on one viking,
		/// which only comes out lower against a monster barely tougher than a viking (see FightersNeeded)
		/// </summary>
		private const float GroupMargin = 1.25f;
		private const float LoneMargin = 1.5f;

		/// <summary>
		/// Works out how many vikings it takes to fight a monster hand to hand together - 1 for one that isn't tough
		/// (see IsTough), and otherwise enough like this viking, with some to spare, to bring it down from the health it
		/// has left (see FightersNeeded(float, float, float, float, float, float))
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>How many vikings, this one among them</returns>
		public int FightersNeeded(Character monster)
		{
			if (!IsTough(monster))
			{
				return(1);
			}
			return(FightersNeeded(monster.GetHealth(), MonsterThreat.Hit(monster), monster.GetBodyArmor(), humanoid.GetMaxHealth(), BodyArmor(), SwingDamage(monster.GetDamageModifiers())));
		}

		/// <summary>
		/// Works out how many vikings like this one it takes to fight a monster of a prefab hand to hand together, before
		/// one has spawned - by the health and attacks its prefab gives it, at one star
		/// </summary>
		/// <param name="prefab">The monster's prefab, or null</param>
		/// <returns>How many vikings, this one among them - 1 for one with no attacks, like a hen - or 0 when its prefab
		/// can't tell, as a zombie viking's can't, whose health and weapons are rolled as it spawns</returns>
		public int FightersNeeded(GameObject prefab)
		{
			Character monster = ((prefab != null) ? prefab.GetComponent<Character>() : null);
			if (monster == null || prefab.name == ZombiePrefabName || GetData() == null)
			{
				return(0);
			}
			float hit = MonsterThreat.PrefabHit(monster);
			if (hit <= 0f)
			{
				return(1);
			}
			return(FightersNeeded(monster.m_health, hit, 0f, humanoid.GetMaxHealth(), BodyArmor(), SwingDamage(monster.m_damageModifiers)));
		}

		/// <summary>
		/// Works out how many vikings alike it takes to fight a monster hand to hand together - 1 when it doesn't
		/// outlast one of them (see Odds), and otherwise the square root of how many times over it does, GroupMargin
		/// over, rounded up. It's the square root since each viking in a group both adds its swings and takes its share
		/// of the hits, so twice as many stand up to a monster four times as tough. No more than LoneMargin times the
		/// odds, for a monster barely tougher than a viking
		/// </summary>
		/// <param name="monsterHealth">The monster's health</param>
		/// <param name="monsterHit">The monster's hardest hit, before armor</param>
		/// <param name="monsterArmor">The monster's armor</param>
		/// <param name="vikingHealth">A viking's health</param>
		/// <param name="vikingArmor">A viking's armor</param>
		/// <param name="vikingStrike">What a viking deals in a swing, before armor (see SwingDamage)</param>
		/// <returns>How many vikings</returns>
		internal static int FightersNeeded(float monsterHealth, float monsterHit, float monsterArmor, float vikingHealth, float vikingArmor, float vikingStrike)
		{
			float odds = Odds(monsterHealth, monsterHit, monsterArmor, vikingHealth, vikingArmor, vikingStrike);
			return((odds <= 1f) ? 1 : Mathf.CeilToInt(Mathf.Min(Mathf.Sqrt(odds) * GroupMargin, odds * LoneMargin)));
		}

		/// <summary>
		/// Checks whether the viking hangs on to an item of its own when it lightens its load - what it wears or has on
		/// its back, its shield, its best melee weapon and bow, the ammo its bow shoots, a mage's staffs, its torch, its
		/// dverger circlet, crown and the helmet it wears when they're off, and a tool a mod has it keep (see KeepsTool)
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it does</returns>
		public bool Keeps(ItemDrop.ItemData item)
		{
			if (item == null || humanoid.IsItemEquiped(item) || item == humanoid.m_hiddenRightItem || item == humanoid.m_hiddenLeftItem || item == shield)
			{
				return(true);
			}
			ItemDrop.ItemData.ItemType type = item.m_shared.m_itemType;
			if (type == ItemDrop.ItemData.ItemType.Torch || (VikingItems.IsWardStaff(item) && !VikingItems.IsCarried(item)) || InPlaceOfHelmet(item) || (InPlaceOfHelmet(humanoid.m_helmetItem) && item == OwnHelmet(null)))
			{
				return(true);
			}
			ItemDrop.ItemData bow = BestOfKind(true, null);
			if (type == ItemDrop.ItemData.ItemType.Ammo && bow != null && item.m_shared.m_ammoType == bow.m_shared.m_ammoType)
			{
				return(true);
			}
			bool tool = false;
			KeepsTool(item, ref tool);
			return(tool || item == bow || item == BestOfKind(false, null));
		}

		/// <summary>
		/// Lets a mod have a viking hang on to a tool of its own when it lightens its load - like the hammer a village's
		/// viking builds with
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="keeps">Set to true to keep it</param>
		partial void KeepsTool(ItemDrop.ItemData item, ref bool keeps);
	}
}
