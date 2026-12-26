using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the trinkets PC and dvergr vikings wear - the chance each biome's start with one, which ones a viking can
	/// prefer, how a trinket is weighed for a viking, and what it does in a fight worked out by numbers
	/// </summary>
	public class AdrenalineTrinketsTests
	{
		/// <summary>
		/// Heart of the Forest's effect, as the game has it - 50 adrenaline, health regen up a quarter for 60 seconds
		/// </summary>
		private static readonly TrinketEffect HeartOfTheForest = new TrinketEffect { MaxAdrenaline = 50f, Duration = 60f, Regen = 1.25f };

		/// <summary>
		/// Iron Brooch's effect - 65 adrenaline, a heal of 50 and 20 armor for 30 seconds
		/// </summary>
		private static readonly TrinketEffect IronBrooch = new TrinketEffect { MaxAdrenaline = 65f, Duration = 30f, Regen = 1f, Heal = 50f, Armor = 20f };

		/// <summary>
		/// Wolf Sight's effect - 55 adrenaline, Bows and Spears up 20 and pierce damage up a tenth for 30 seconds
		/// </summary>
		private static readonly TrinketEffect WolfSight = new TrinketEffect { MaxAdrenaline = 55f, Duration = 30f, Regen = 1f, Pierce = 0.1f, Skill = Skills.SkillType.Bows, SkillBonus = 20f, Skill2 = Skills.SkillType.Spears, SkillBonus2 = 20f };

		/// <summary>
		/// Bracelets of the Brave's effect - 85 adrenaline, a heal of 100, Clubs up 20 and blunt damage up a tenth for 60
		/// seconds
		/// </summary>
		private static readonly TrinketEffect Bracelets = new TrinketEffect { MaxAdrenaline = 85f, Duration = 60f, Regen = 1f, Heal = 100f, Blunt = 0.1f, Skill = Skills.SkillType.Clubs, SkillBonus = 20f };

		/// <summary>
		/// Evasion Mantle's effect - 60 adrenaline, a parry half again as strong, blocks at half the stamina and Dodge up 20
		/// for 120 seconds
		/// </summary>
		private static readonly TrinketEffect EvasionMantle = new TrinketEffect { MaxAdrenaline = 60f, Duration = 120f, Regen = 1f, ParryBonus = 0.5f, BlockStaminaSaved = 0.5f, Skill = Skills.SkillType.Dodge, SkillBonus = 20f };

		/// <summary>
		/// Makes a viking that fights with one weapon
		/// </summary>
		/// <param name="skill">The weapon's skill</param>
		/// <param name="level">The viking's level in it</param>
		/// <param name="blunt">The share of its damage that's blunt</param>
		/// <param name="slash">The share that's slash</param>
		/// <param name="pierce">The share that's pierce</param>
		/// <param name="health">The viking's max health</param>
		/// <param name="armor">Its armor</param>
		/// <returns>The viking</returns>
		private static TrinketWearer Fighter(Skills.SkillType skill, float level, float blunt, float slash, float pierce, float health, float armor)
		{
			TrinketWearer wearer = new TrinketWearer { MaxHealth = health, Armor = armor };
			wearer.Weapons.Add(new TrinketWeapon { Skill = skill, Level = level, Blunt = blunt, Slash = slash, Pierce = pierce, Weight = 1f });
			return(wearer);
		}

		/// <summary>
		/// Pairs trinkets with their effects for Preferred
		/// </summary>
		/// <param name="pairs">Each trinket's prefab, biome and effect</param>
		/// <returns>The candidates</returns>
		private static List<KeyValuePair<AdrenalineTrinket, TrinketEffect>> Candidates(params (string Prefab, int Biome, TrinketEffect Effect)[] pairs)
		{
			List<KeyValuePair<AdrenalineTrinket, TrinketEffect>> candidates = new List<KeyValuePair<AdrenalineTrinket, TrinketEffect>>();
			foreach ((string Prefab, int Biome, TrinketEffect Effect) pair in pairs)
			{
				candidates.Add(new KeyValuePair<AdrenalineTrinket, TrinketEffect>(new AdrenalineTrinket { Prefab = pair.Prefab, Biome = pair.Biome }, pair.Effect));
			}
			return(candidates);
		}

		/// <summary>
		/// Checks the chance each biome's vikings start with a trinket - none in the Meadows, 10% in the Black Forest,
		/// 40% in the Swamp, 70% in the Mountains and every one from the Plains on
		/// </summary>
		[Fact]
		public void StartChanceRisesWithTheBiome()
		{
			Assert.False(AdrenalineTrinkets.StartsWithOne(ResourceBook.Meadows, 0f));
			Assert.True(AdrenalineTrinkets.StartsWithOne(ResourceBook.BlackForest, 0.09f));
			Assert.False(AdrenalineTrinkets.StartsWithOne(ResourceBook.BlackForest, 0.11f));
			Assert.True(AdrenalineTrinkets.StartsWithOne(ResourceBook.Swamp, 0.39f));
			Assert.False(AdrenalineTrinkets.StartsWithOne(ResourceBook.Swamp, 0.41f));
			Assert.True(AdrenalineTrinkets.StartsWithOne(ResourceBook.Mountain, 0.69f));
			Assert.False(AdrenalineTrinkets.StartsWithOne(ResourceBook.Mountain, 0.71f));
			Assert.True(AdrenalineTrinkets.StartsWithOne(ResourceBook.Plains, 0.99f));
			Assert.True(AdrenalineTrinkets.StartsWithOne(ResourceBook.Mistlands, 0.99f));
			Assert.True(AdrenalineTrinkets.StartsWithOne(ResourceBook.DeepNorth, 0.99f));
		}

		/// <summary>
		/// Checks that a viking can prefer its own biome's trinkets and every easier one's, and none of a harder biome
		/// </summary>
		[Fact]
		public void VikingPrefersItsBiomeOrEasier()
		{
			Assert.Empty(AdrenalineTrinkets.Within(ResourceBook.Meadows));
			Assert.Equal(new[] { "TrinketBronzeHealth" }, AdrenalineTrinkets.Within(ResourceBook.BlackForest).ConvertAll((AdrenalineTrinket trinket) => trinket.Prefab));
			Assert.Equal(4, AdrenalineTrinkets.Within(ResourceBook.Mountain).Count);
			Assert.Equal(AdrenalineTrinkets.All.Length, AdrenalineTrinkets.Within(ResourceBook.DeepNorth).Count);
			Assert.DoesNotContain(AdrenalineTrinkets.Within(ResourceBook.Plains), (AdrenalineTrinket trinket) => trinket.Prefab == "TrinketScaleStaminaDamage");
		}

		/// <summary>
		/// Checks that only the trinkets on the list count as trinkets
		/// </summary>
		[Fact]
		public void OnlyListedTrinketsCount()
		{
			Assert.True(AdrenalineTrinkets.IsTrinket("TrinketIronHealth"));
			Assert.True(AdrenalineTrinkets.IsTrinket("TrinketBloodGoldHealth"));
			Assert.False(AdrenalineTrinkets.IsTrinket("TrinketBronzeStamina"));
			Assert.False(AdrenalineTrinkets.IsTrinket(null));
		}

		/// <summary>
		/// Checks that a spear fighter prefers Wolf Sight, which raises Spears and pierce damage, over Iron Brooch and
		/// Heart of the Forest
		/// </summary>
		[Fact]
		public void SpearFighterPrefersWolfSight()
		{
			TrinketWearer spear = Fighter(Skills.SkillType.Spears, 45f, 0f, 0f, 1f, 300f, 60f);
			AdrenalineTrinket preferred = AdrenalineTrinkets.Preferred(Candidates(("TrinketBronzeHealth", ResourceBook.BlackForest, HeartOfTheForest), ("TrinketIronHealth", ResourceBook.Swamp, IronBrooch), ("TrinketSilverDamage", ResourceBook.Mountain, WolfSight)), spear, 0.5f);
			Assert.Equal("TrinketSilverDamage", preferred.Prefab);
		}

		/// <summary>
		/// Checks that a sword fighter, which Wolf Sight does nothing for, prefers Iron Brooch's heal and armor
		/// </summary>
		[Fact]
		public void SwordFighterPrefersIronBrooch()
		{
			TrinketWearer sword = Fighter(Skills.SkillType.Swords, 45f, 0f, 1f, 0f, 300f, 60f);
			AdrenalineTrinket preferred = AdrenalineTrinkets.Preferred(Candidates(("TrinketBronzeHealth", ResourceBook.BlackForest, HeartOfTheForest), ("TrinketIronHealth", ResourceBook.Swamp, IronBrooch), ("TrinketSilverDamage", ResourceBook.Mountain, WolfSight)), sword, 0.5f);
			Assert.Equal("TrinketIronHealth", preferred.Prefab);
		}

		/// <summary>
		/// Checks that a mace fighter prefers Bracelets of the Brave, which raise Clubs and blunt damage, over Evasion
		/// Mantle, even with a shield
		/// </summary>
		[Fact]
		public void MaceFighterPrefersBracelets()
		{
			TrinketWearer mace = Fighter(Skills.SkillType.Clubs, 55f, 1f, 0f, 0f, 450f, 80f);
			mace.Shield = true;
			mace.Blocking = 55f;
			AdrenalineTrinket preferred = AdrenalineTrinkets.Preferred(Candidates(("TrinketBlackDamageHealth", ResourceBook.Plains, Bracelets), ("TrinketBlackStamina", ResourceBook.Plains, EvasionMantle)), mace, 0.5f);
			Assert.Equal("TrinketBlackDamageHealth", preferred.Prefab);
		}

		/// <summary>
		/// Checks that Evasion Mantle's Dodge is worth something to any viking, and the rest of it more to one with a shield,
		/// the better it blocks
		/// </summary>
		[Fact]
		public void MantleIsWorthMoreWithAShield()
		{
			TrinketWearer bare = Fighter(Skills.SkillType.Swords, 50f, 0f, 1f, 0f, 450f, 80f);
			float dodging = AdrenalineTrinkets.Value(EvasionMantle, bare);
			// 20 Dodge has it try 12% more often, weighed by half, on a trinket that fills at 60 adrenaline
			Assert.Equal(0.12f * 0.5f * 50f / 60f, dodging, 4);
			bare.Shield = true;
			bare.Blocking = 10f;
			float unskilled = AdrenalineTrinkets.Value(EvasionMantle, bare);
			bare.Blocking = 90f;
			Assert.True(unskilled > dodging);
			Assert.True(AdrenalineTrinkets.Value(EvasionMantle, bare) > unskilled);
		}

		/// <summary>
		/// Checks that of two trinkets alike, the harder biome's scores higher
		/// </summary>
		[Fact]
		public void HarderBiomeBreaksAClose()
		{
			TrinketWearer viking = Fighter(Skills.SkillType.Swords, 50f, 0f, 1f, 0f, 300f, 60f);
			AdrenalineTrinket easy = new AdrenalineTrinket { Prefab = "easy", Biome = ResourceBook.Swamp };
			AdrenalineTrinket hard = new AdrenalineTrinket { Prefab = "hard", Biome = ResourceBook.Plains };
			Assert.True(AdrenalineTrinkets.Score(hard, IronBrooch, viking) > AdrenalineTrinkets.Score(easy, IronBrooch, viking));
		}

		/// <summary>
		/// Checks that a skill raised adds damage the way a viking's damage rises with skill, and nothing for another
		/// weapon's skill
		/// </summary>
		[Fact]
		public void SkillGainFollowsDamage()
		{
			TrinketWeapon spear = new TrinketWeapon { Skill = Skills.SkillType.Spears, Level = 50f };
			float before = 0.4f + 0.6f * 0.5f;
			float after = 0.4f + 0.6f * 0.7f;
			Assert.Equal(after / before - 1f, AdrenalineTrinkets.SkillGain(Skills.SkillType.Spears, 20f, spear), 4);
			Assert.Equal(0f, AdrenalineTrinkets.SkillGain(Skills.SkillType.Bows, 20f, spear));
			Assert.Equal(0f, AdrenalineTrinkets.SkillGain(Skills.SkillType.Spears, 20f, new TrinketWeapon { Skill = Skills.SkillType.Spears, Level = 100f }), 4);
		}

		/// <summary>
		/// Checks the share of damage each resistance takes off
		/// </summary>
		[Fact]
		public void ResistanceShares()
		{
			Assert.Equal(0.25f, AdrenalineTrinkets.Resistance(HitData.DamageModifier.SlightlyResistant));
			Assert.Equal(0.5f, AdrenalineTrinkets.Resistance(HitData.DamageModifier.Resistant));
			Assert.Equal(0f, AdrenalineTrinkets.Resistance(HitData.DamageModifier.Weak));
			Assert.Equal(0f, AdrenalineTrinkets.Resistance(HitData.DamageModifier.Normal));
		}

		/// <summary>
		/// Checks that a weapon's damage splits into its blunt, slash and pierce shares, counting its other damage
		/// </summary>
		[Fact]
		public void WeaponDamageShares()
		{
			HitData.DamageTypes damages = new HitData.DamageTypes { m_slash = 30f, m_pierce = 10f, m_fire = 10f };
			AdrenalineTrinkets.Shares(damages, out float blunt, out float slash, out float pierce);
			Assert.Equal(0f, blunt);
			Assert.Equal(0.6f, slash, 4);
			Assert.Equal(0.2f, pierce, 4);
			AdrenalineTrinkets.Shares(new HitData.DamageTypes(), out blunt, out slash, out pierce);
			Assert.Equal(0f, slash);
		}

		/// <summary>
		/// Checks that a trinket's effect runs for the share of a fight its time takes against the time to fill again
		/// </summary>
		[Fact]
		public void RunningShareWeighsFillAgainstDuration()
		{
			Assert.Equal(60f / (60f + 50f / AdrenalineTrinkets.FightAdrenalinePerSecond), AdrenalineTrinkets.RunningShare(HeartOfTheForest), 4);
			Assert.Equal(0f, AdrenalineTrinkets.RunningShare(new TrinketEffect()));
		}

		/// <summary>
		/// Checks what a trinket does in a fight worked out by numbers - Wolf Sight's harder swings with a spear and
		/// nothing with a sword, and Iron Brooch's heal and armor
		/// </summary>
		[Fact]
		public void FightBonusFollowsTheEffect()
		{
			TrinketWeapon spear = new TrinketWeapon { Skill = Skills.SkillType.Spears, Level = 50f, Pierce = 1f };
			AdrenalineTrinkets.FightBonus(WolfSight, spear, out float swing, out float armor, out float harm, out float health);
			Assert.True(swing > 1f);
			Assert.Equal(0f, armor);
			Assert.Equal(1f, harm);
			Assert.Equal(0f, health);
			TrinketWeapon sword = new TrinketWeapon { Skill = Skills.SkillType.Swords, Level = 50f, Slash = 1f };
			AdrenalineTrinkets.FightBonus(WolfSight, sword, out swing, out armor, out harm, out health);
			Assert.Equal(1f, swing);
			AdrenalineTrinkets.FightBonus(IronBrooch, sword, out swing, out armor, out harm, out health);
			Assert.Equal(50f, health);
			Assert.Equal(20f * AdrenalineTrinkets.RunningShare(IronBrooch), armor, 4);
		}

		/// <summary>
		/// Checks that a viking gains no adrenaline fighting a tamed animal, like livestock it slaughters, but still
		/// loses it, and gains it as usual fighting anything else
		/// </summary>
		[Theory]
		[InlineData(5f, false, true)]
		[InlineData(5f, true, false)]
		[InlineData(-5f, true, true)]
		[InlineData(-5f, false, true)]
		public void NoAdrenalineFromTamedAnimals(float change, bool targetTamed, bool expected)
		{
			Assert.Equal(expected, VikingAdrenaline.Gains(change, targetTamed));
		}
	}
}
