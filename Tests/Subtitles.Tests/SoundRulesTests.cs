using System;
using System.Collections.Generic;
using Kriona.Tests;

namespace Subtitles.Tests
{
	/// <summary>
	/// Tests reading the rules for sounds' subtitles, and that the rules the mod comes with have words for every phrase
	/// </summary>
	public class SoundRulesTests
	{
		[Fact]
		public void ReadsKindNameAndPhrase()
		{
			SoundRule rule = SoundRule.Parse("enemy $enemy_troll $caption_footsteps");
			Assert.Equal(SubtitleKind.Enemy, rule.Kind);
			Assert.Equal("enemy_troll", rule.Name);
			Assert.Equal("caption_footsteps", rule.Phrase);
			Assert.False(rule.Own);
			Assert.False(rule.Hidden);
		}

		[Fact]
		public void ASingleTokenIsThePhrase()
		{
			SoundRule rule = SoundRule.Parse("own $caption_eating");
			Assert.True(rule.Own);
			Assert.Null(rule.Kind);
			Assert.Null(rule.Name);
			Assert.Equal("caption_eating", rule.Phrase);
			Assert.False(rule.FromOwnGame);
		}

		[Fact]
		public void OwnGameIsAnOwnActionToo()
		{
			SoundRule rule = SoundRule.Parse("general owngame $caption_trinket");
			Assert.True(rule.Own);
			Assert.True(rule.FromOwnGame);
			Assert.False(rule.Anywhere);
		}

		[Fact]
		public void AnywhereNeedsOwnGame()
		{
			Assert.True(SoundRule.Parse("owngame anywhere").Anywhere);
			Assert.Throws<FormatException>(() => SoundRule.Parse("own anywhere"));
		}

		[Fact]
		public void AnExactRuleGoesBeforeTheFishingRodsWildcard()
		{
			SoundRules rules = new SoundRules(TranslationFiles.ReadEmbedded("Sounds.txt"));
			Assert.True(rules.Find("sfx_fishingrod_linebreak").Anywhere);
			Assert.True(rules.Find("sfx_fishingrod_swing").Own);
			Assert.False(rules.Find("sfx_fishingrod_swing").FromOwnGame);
		}

		[Fact]
		public void RejectsWordsItDoesntKnow()
		{
			Assert.Throws<FormatException>(() => SoundRule.Parse("enemies"));
			Assert.Throws<FormatException>(() => SoundRule.Parse("$a $b $c"));
		}

		[Fact]
		public void TheSoundsOwnRuleThenTheLongestMatchWins()
		{
			SoundRules rules = new SoundRules("sfx_a* = general\nsfx_ab* = enemy\nsfx_abc = boss");
			Assert.Equal(SubtitleKind.Boss, rules.Find("sfx_abc").Kind);
			Assert.Equal(SubtitleKind.Enemy, rules.Find("sfx_abd").Kind);
			Assert.Equal(SubtitleKind.General, rules.Find("SFX_AX").Kind);
			Assert.Null(rules.Find("sfx_b"));
		}

		[Fact]
		public void ReadsTheKindAndNameOfCreaturesWithAComponent()
		{
			SoundRules rules = new SoundRules("creature MyTroll = $my_troll");
			Assert.False(rules.HasComponents);
			Assert.True(rules.HasName("MyTroll"));
			Assert.False(rules.HasName("Troll"));
			List<string> bad = new List<string>();
			rules.AddMod("component MyMod.Giant = enemy $my_giant\ncomponent MyMod.Pet = wildlife\ncomponent MyMod.Bad = own $my_bad", bad.Add);
			Assert.True(rules.HasComponents);
			Assert.Equal(SubtitleKind.Enemy, rules.FindComponent("MyMod.Giant").Kind);
			Assert.Equal("my_giant", rules.FindComponent("MyMod.Giant").Phrase);
			Assert.Equal(SubtitleKind.Wildlife, rules.FindComponent("MyMod.Pet").Kind);
			Assert.Null(rules.FindComponent("MyMod.Pet").Phrase);
			Assert.Null(rules.FindComponent("MyMod.Bad"));
			Assert.Single(bad);
		}

		[Fact]
		public void ReplacesTokens()
		{
			SoundRules rules = new SoundRules("$enemy_bear = $enemy_bjorn");
			Assert.Equal("enemy_bjorn", rules.Resolve("enemy_bear"));
			Assert.Equal("enemy_wolf", rules.Resolve("enemy_wolf"));
		}

		[Fact]
		public void EveryPhraseInTheModsRulesHasEnglishWords()
		{
			SoundRules rules = new SoundRules(TranslationFiles.ReadEmbedded("Sounds.txt"));
			Dictionary<string, string> english = PoFile.ReadEnglish(TranslationFiles.ReadEmbedded(TranslationFiles.Template));
			int phrases = 0;
			foreach (SoundRule rule in rules.All)
			{
				// The game has these in every language
				if (rule.Phrase == null || rule.Phrase == "hud_equipping" || rule.Phrase == "hud_unequipping")
				{
					continue;
				}
				phrases++;
				Assert.True(english.TryGetValue(rule.Phrase, out string text), rule.Phrase + " isn't in Subtitles.pot");
				Assert.True(rule.Name == null || text.Contains(SubtitleTexts.NamePlace), rule.Phrase + " has no place for " + rule.Name);
			}
			Assert.True(phrases > 100);
		}

		[Theory]
		[InlineData("fx_footstep_wood_land/sfx_footstep", "caption_land")]
		[InlineData("sfx_land_water", "caption_splash")]
		[InlineData("sfx_footstep_water", "caption_wade")]
		[InlineData("sfx_footstep_swim", "caption_swim")]
		[InlineData("sfx_drop", "caption_droppingitem")]
		[InlineData("sfx_pickup", "caption_pickingup")]
		[InlineData("sfx_equip", EquipSounds.AnyPhrase)]
		[InlineData("sfx_equip_start", "hud_equipping")]
		[InlineData("fx_GP_Activation/sfx_expl", "caption_forsakenpower")]
		[InlineData("sfx_oozebomb_explode", "caption_bomb")]
		[InlineData("fx_boar_pet/sfx", "caption_petting")]
		[InlineData("sfx_gui_craftitem", "caption_crafting")]
		[InlineData("sfx_gui_craftitem_cauldron", "caption_crafting")]
		[InlineData("sfx_gui_craftitem_forge", "caption_crafting")]
		[InlineData("sfx_gui_craftitem_workbench", "caption_crafting")]
		// The game's own caption for finishing stays
		[InlineData("sfx_gui_craftitem_workbench_end", null)]
		public void UncaptionedOwnActionsHaveSubtitles(string sound, string phrase)
		{
			SoundRule rule = new SoundRules(TranslationFiles.ReadEmbedded("Sounds.txt")).Find(sound);
			Assert.True(rule.Own);
			Assert.Equal(phrase, rule.Phrase);
		}

		[Theory]
		[InlineData("Beehive/SFX", "caption_bees")]
		[InlineData("Deathsquito/SFX", "caption_buzzing")]
		[InlineData("sfx_poison_start", "caption_poisoned")]
		[InlineData("fx_fireball_staff_explosion/sfx", "caption_projexploding")]
		[InlineData("fx_shaman_fireball_expl/sfx", "caption_projexploding")]
		[InlineData("fx_DvergerMage_Fire_hit/sfx", "caption_projexploding")]
		[InlineData("fx_DvergerMage_Ice_hit/sfx_dragon_coldball_explode", "caption_projexploding")]
		[InlineData("sfx_hatchling_coldball_explode", "caption_projexploding")]
		[InlineData("fx_crystal_destruction/sfx", "caption_crystalwallbreaking")]
		[InlineData("sfx_ship_waterimpact", "caption_shipsplash")]
		[InlineData("fx_crit/sfx_crit", "caption_criticalhit")]
		[InlineData("fx_backstab/sfx_backstab", "caption_sneakattack")]
		[InlineData("sfx_wolf_attack_hit", "caption_landinghit")]
		[InlineData("sfx_troll_rock_destroyed", "caption_heavyimpact")]
		[InlineData("fx_shaman_protect/sfx", "caption_castingspell")]
		[InlineData("fx_shaman_protect/sfx_shield", "caption_shielding")]
		[InlineData("fx_GoblinShieldHit/sfx", "caption_shieldhit")]
		[InlineData("fx_GoblinShieldBreak/sfx", "caption_shieldbreaking")]
		[InlineData("fx_StaffShield_Hit/sfx", "caption_shieldhit")]
		[InlineData("fx_StaffShield_Break/sfx", "caption_shieldbreaking")]
		[InlineData("fx_shield_start/sfx", "caption_castingmagic")]
		[InlineData("sfx_icestaff_start", "caption_castingmagic")]
		[InlineData("sfx_stafffrostorbs_cast", "caption_castingmagic")]
		[InlineData("sfx_stafforbofahri_cast", "caption_castingmagic")]
		[InlineData("sfx_staffspiritcaller_cast", "caption_castingmagic")]
		[InlineData("sfx_staffthunderblood_cast", "caption_castingmagic")]
		[InlineData("sfx_stonegolem_second_start", "caption_attacking")]
		[InlineData("sfx_imp_fireball_explode", "caption_projectile")]
		[InlineData("sfx_deepnorth_gate_close_loop", "caption_gateclose")]
		[InlineData("sfx_deepnorth_gate_open_loop", "caption_gateopen")]
		[InlineData("dverger_demister/SFX", "caption_demister")]
		[InlineData("dverger_demister_ruins/SFX", "caption_demister")]
		public void SoundsTheGameLeavesOutHaveSubtitles(string sound, string phrase)
		{
			Assert.Equal(phrase, new SoundRules(TranslationFiles.ReadEmbedded("Sounds.txt")).Find(sound).Phrase);
		}

		[Fact]
		public void TheRavensPuffOfSmokeHasOneSubtitle()
		{
			SoundRules rules = new SoundRules(TranslationFiles.ReadEmbedded("Sounds.txt"));
			SoundRule rule = rules.Find("fx_raven_despawn/sfx_raven_teleport");
			Assert.Equal(RavenSounds.SharedName, rule.Name);
			Assert.Equal(RavenSounds.SharedPhrase, rule.Phrase);
			Assert.True(rules.Find("fx_raven_despawn/sfx_raven_poof").Hidden);
			Assert.Contains("caption_vanishing", PoFile.ReadEnglish(TranslationFiles.ReadEmbedded(TranslationFiles.Template)).Keys);
		}

		[Fact]
		public void TheInterfacesSoundsHaveSubtitles()
		{
			SoundRules rules = new SoundRules(TranslationFiles.ReadEmbedded("Sounds.txt"));
			Assert.True(rules.Find("sfx_gui_button").FromInterface);
			Assert.Equal("caption_click", rules.Find("sfx_gui_button").Phrase);
			Assert.True(rules.Find("sfx_gui_select").FromInterface);
			Assert.True(rules.Find("sfx_gui_moveitem").FromInterface);
			Assert.Equal("caption_selling", rules.Find("sfx_gui_sell").Phrase);
			Assert.Equal("caption_buying", rules.Find("Store_Screen/sfx_pickup").Phrase);
			Assert.Equal("caption_openinventory", rules.Find("sfx_gui_inventory_open").Phrase);
			Assert.Equal("caption_closeinventory", rules.Find("sfx_gui_inventory_close").Phrase);
			Assert.Null(rules.Find("sfx_gui_moveitem_vibrateonly"));
			Assert.Null(rules.Find("sfx_gui_button_vibrateonly_light"));
			Assert.False(rules.Find("sfx_drop").FromInterface);
		}

		[Fact]
		public void PlayersOrdinaryStepsHaveNoSubtitle()
		{
			SoundRules rules = new SoundRules(TranslationFiles.ReadEmbedded("Sounds.txt"));
			Assert.Null(rules.Find("fx_footstep_wood_jog/sfx_footstep"));
			Assert.Null(rules.Find("sfx_footstep"));
			Assert.Null(rules.Find("sfx_jump"));
		}

		[Fact]
		public void EveryPatchFindsItsTarget()
		{
			Assert.Empty(PatchTargets.Unresolved(typeof(Plugin).Assembly));
		}
	}
}
