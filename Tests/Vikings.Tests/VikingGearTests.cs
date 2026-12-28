using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Kriona.Vikings.Tests
{
	/// <summary>
	/// Tests the table of what vikings carry, wear and are worth in each biome, and how a biome is looked up in it
	/// </summary>
	public class VikingGearTests
	{
		/// <summary>
		/// Checks that every PC viking wears a helmet from the Mountains on, and not before
		/// </summary>
		[Fact]
		public void HelmetsFromTheMountainsOn()
		{
			int mountains = VikingGear.IndexOf(Heightmap.Biome.Mountain);
			for (int i = 0; i < VikingGear.Biomes.Length; i++)
			{
				Assert.Equal(i >= mountains, VikingGear.AlwaysHelmeted(i));
			}
		}

		/// <summary>
		/// Checks that every armor set of a biome whose PC vikings always wear a helmet has one, since a PC
		/// viking wears its set's
		/// </summary>
		[Fact]
		public void HelmetedBiomesHaveHelmets()
		{
			for (int i = 0; i < VikingGear.Biomes.Length; i++)
			{
				if (VikingGear.AlwaysHelmeted(i))
				{
					Assert.All(VikingGear.Biomes[i].Armor, (ArmorSet set) => Assert.NotNull(set.Helmet));
				}
			}
		}

		/// <summary>
		/// Checks that every viking wears a cape from the Mountains on, and not before
		/// </summary>
		[Fact]
		public void CapesFromTheMountainsOn()
		{
			int mountains = VikingGear.IndexOf(Heightmap.Biome.Mountain);
			for (int i = 0; i < VikingGear.Biomes.Length; i++)
			{
				Assert.Equal(i >= mountains, VikingGear.AlwaysCaped(i));
			}
		}

		/// <summary>
		/// Checks that every biome where a PC viking can wear a cape has at least one for a viking whose armor set has none
		/// or who wears no armor
		/// </summary>
		[Fact]
		public void CapedBiomesHaveCapes()
		{
			for (int i = 0; i < VikingGear.Biomes.Length; i++)
			{
				if (VikingGear.PCCape(i, 0f))
				{
					Assert.NotNull(VikingGear.Biomes[i].Capes);
					Assert.NotEmpty(VikingGear.Biomes[i].Capes);
				}
			}
		}

		/// <summary>
		/// Checks that every biome in the table is found at its own place
		/// </summary>
		[Fact]
		public void IndexOfFindsEachBiome()
		{
			for (int i = 0; i < VikingGear.Biomes.Length; i++)
			{
				Assert.Equal(i, VikingGear.IndexOf(VikingGear.Biomes[i].Biome));
			}
		}

		/// <summary>
		/// Checks that a biome with no gear of its own, like the ocean, counts as the Meadows
		/// </summary>
		[Fact]
		public void IndexOfFallsBackToMeadows()
		{
			Assert.Equal(0, VikingGear.IndexOf(Heightmap.Biome.Ocean));
			Assert.Equal(0, VikingGear.IndexOf(Heightmap.Biome.None));
			Assert.Equal(Heightmap.Biome.Meadows, VikingGear.Biomes[0].Biome);
		}

		/// <summary>
		/// Checks that an index outside the table is clamped to its nearest end
		/// </summary>
		[Fact]
		public void GetClampsTheIndex()
		{
			Assert.Same(VikingGear.Biomes[0], VikingGear.Get(-1));
			Assert.Same(VikingGear.Biomes[VikingGear.Biomes.Length - 1], VikingGear.Get(VikingGear.Biomes.Length));
		}

		/// <summary>
		/// Checks that only the Mountains and the Deep North freeze
		/// </summary>
		[Fact]
		public void OnlyColdBiomesFreeze()
		{
			for (int i = 0; i < VikingGear.Biomes.Length; i++)
			{
				Heightmap.Biome biome = VikingGear.Biomes[i].Biome;
				bool cold = (biome == Heightmap.Biome.Mountain || biome == Heightmap.Biome.DeepNorth);
				Assert.Equal(cold, VikingGear.Freezes(i));
			}
		}

		/// <summary>
		/// Checks that each biome is in the table once
		/// </summary>
		[Fact]
		public void BiomesAreListedOnce()
		{
			HashSet<Heightmap.Biome> seen = new HashSet<Heightmap.Biome>();
			foreach (BiomeGear gear in VikingGear.Biomes)
			{
				Assert.True(seen.Add(gear.Biome), gear.Biome + " is listed more than once");
			}
		}

		/// <summary>
		/// Checks that every biome's skill and coin ranges run from low to high
		/// </summary>
		[Fact]
		public void RangesRunLowToHigh()
		{
			foreach (BiomeGear gear in VikingGear.Biomes)
			{
				Assert.True(gear.SkillMin <= gear.SkillMax, gear.Biome + " has its skill range backwards");
				Assert.True(gear.CoinsMin <= gear.CoinsMax, gear.Biome + " has its coin range backwards");
				Assert.InRange(gear.SkillMin, 0f, 100f);
				Assert.InRange(gear.SkillMax, 0f, 100f);
			}
		}

		/// <summary>
		/// Checks that vikings get tougher, more skilled and richer biome by biome, in the order the table lists them
		/// </summary>
		[Fact]
		public void EachBiomeIsTougherThanTheLast()
		{
			for (int i = 1; i < VikingGear.Biomes.Length; i++)
			{
				BiomeGear last = VikingGear.Biomes[i - 1];
				BiomeGear gear = VikingGear.Biomes[i];
				Assert.True(gear.Health > last.Health, gear.Biome + " vikings have no more health than " + last.Biome + " vikings");
				Assert.True(gear.SkillMin >= last.SkillMin, gear.Biome + " vikings start less skilled than " + last.Biome + " vikings");
				Assert.True(gear.CoinsMin >= last.CoinsMin, gear.Biome + " vikings carry fewer coins than " + last.Biome + " vikings");
				Assert.True(gear.Unarmed > last.Unarmed, gear.Biome + " vikings hit no harder unarmed than " + last.Biome + " vikings");
			}
		}

		/// <summary>
		/// Checks that every biome has weapons, ammo, shields and armor to hand out, and that every armor set at least
		/// covers the chest and legs
		/// </summary>
		[Fact]
		public void EveryBiomeHasGear()
		{
			foreach (BiomeGear gear in VikingGear.Biomes)
			{
				Assert.NotEmpty(gear.Weapons);
				Assert.NotEmpty(gear.Ammo);
				Assert.NotEmpty(gear.Shields);
				Assert.NotEmpty(gear.Armor);
				Assert.True(gear.Health > 0f, gear.Biome + " vikings have no health");
				Assert.True(gear.MeleeScale > 0f, gear.Biome + " vikings deal no melee damage");
				foreach (ArmorSet armor in gear.Armor)
				{
					Assert.False(string.IsNullOrEmpty(armor.Chest), gear.Biome + " has an armor set with no chest");
					Assert.False(string.IsNullOrEmpty(armor.Legs), gear.Biome + " has an armor set with no legs");
				}
			}
		}

		/// <summary>
		/// Checks that no biome lists the same weapon, ammo or shield twice, which would make it more likely to be
		/// rolled than the rest
		/// </summary>
		[Fact]
		public void NoGearIsListedTwice()
		{
			foreach (BiomeGear gear in VikingGear.Biomes)
			{
				Assert.Distinct(gear.Weapons);
				Assert.Distinct(gear.Ammo);
				Assert.Distinct(gear.Shields);
			}
		}

		/// <summary>
		/// Checks that every PC viking from the Mountains on has both a bow and a melee weapon, whether it needs a ranged
		/// weapon or not
		/// </summary>
		[Fact]
		public void PCVikingsFromTheMountainsOnHaveBoth()
		{
			for (int i = VikingGear.IndexOf(Heightmap.Biome.Mountain); i < VikingGear.Biomes.Length; i++)
			{
				foreach (float roll in new[] { 0f, 0.2f, 0.5f, 0.8f, 0.999f })
				{
					Assert.Equal(Arms.Both, VikingGear.PCArms(i, false, roll));
					Assert.Equal(Arms.Both, VikingGear.PCArms(i, true, roll));
				}
			}
		}

		/// <summary>
		/// Counts how many of a spread of evenly spaced rolls give a PC viking of a biome each kind of weapons
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <param name="needsRanged">Whether the viking needs a ranged weapon, since its village has none</param>
		/// <param name="steps">How many rolls to spread from 0 to 1</param>
		/// <returns>How many rolls gave each kind</returns>
		private static Dictionary<Arms, int> CountArms(Heightmap.Biome biome, bool needsRanged, int steps)
		{
			int index = VikingGear.IndexOf(biome);
			Dictionary<Arms, int> counts = new Dictionary<Arms, int>();
			for (int i = 0; i < steps; i++)
			{
				Arms arms = VikingGear.PCArms(index, needsRanged, (i + 0.5f) / steps);
				counts[arms] = (counts.TryGetValue(arms, out int count) ? count + 1 : 1);
			}
			return(counts);
		}

		/// <summary>
		/// Checks that a PC viking of the Black Forest in a village with a ranged weapon has only a bow, only a melee weapon or both, a third
		/// of the rolls each
		/// </summary>
		[Fact]
		public void BlackForestVikingsSplitInThirds()
		{
			Dictionary<Arms, int> counts = CountArms(Heightmap.Biome.BlackForest, false, 3000);
			Assert.Equal(3, counts.Count);
			Assert.Equal(1000, counts[Arms.Ranged]);
			Assert.Equal(1000, counts[Arms.Melee]);
			Assert.Equal(1000, counts[Arms.Both]);
		}

		/// <summary>
		/// Checks that a PC viking of the Swamp in a village with a ranged weapon has only a bow a fifth of the rolls, only a melee weapon a
		/// fifth and both the rest
		/// </summary>
		[Fact]
		public void SwampVikingsSplitMostlyBoth()
		{
			Dictionary<Arms, int> counts = CountArms(Heightmap.Biome.Swamp, false, 3000);
			Assert.Equal(3, counts.Count);
			Assert.Equal(600, counts[Arms.Ranged]);
			Assert.Equal(600, counts[Arms.Melee]);
			Assert.Equal(1800, counts[Arms.Both]);
		}

		/// <summary>
		/// Checks that a PC viking needing a ranged weapon in a split biome always has one, alone or with a melee weapon
		/// in the same proportion as the rest of its biome - half and half in the Black Forest, a quarter alone in the
		/// Swamp
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <param name="ranged">How many of 1000 rolls give it only a bow</param>
		[Theory]
		[InlineData(Heightmap.Biome.BlackForest, 500)]
		[InlineData(Heightmap.Biome.Swamp, 250)]
		public void NeedingRangedAlwaysGivesABow(Heightmap.Biome biome, int ranged)
		{
			Dictionary<Arms, int> counts = CountArms(biome, true, 1000);
			Assert.Equal(2, counts.Count);
			Assert.Equal(ranged, counts[Arms.Ranged]);
			Assert.Equal(1000 - ranged, counts[Arms.Both]);
		}

		/// <summary>
		/// Checks that in the Meadows one needing a ranged weapon has both and the rest one weapon of any kind
		/// </summary>
		[Fact]
		public void MeadowsGivesBothWhenNeedingRanged()
		{
			int index = VikingGear.IndexOf(Heightmap.Biome.Meadows);
			Assert.Equal(Arms.Both, VikingGear.PCArms(index, true, 0.5f));
			Assert.Equal(Arms.Any, VikingGear.PCArms(index, false, 0.5f));
		}

		/// <summary>
		/// Checks that every split leaves a share for vikings with both weapons, so no roll falls outside it
		/// </summary>
		[Fact]
		public void SplitsLeaveRoomForBoth()
		{
			foreach (VikingGear.ArmsSplit split in VikingGear.ArmsSplits.Values)
			{
				Assert.InRange(split.Ranged + split.Melee, 0f, 1f);
				Assert.True(split.Ranged >= 0f && split.Melee >= 0f);
			}
		}

		/// <summary>
		/// Checks how many of 1000 evenly spaced rolls give a PC viking of each biome a dverger circlet rather than
		/// a torch
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <param name="circlets">How many rolls should give a circlet</param>
		[Theory]
		[InlineData(Heightmap.Biome.Meadows, 0)]
		[InlineData(Heightmap.Biome.BlackForest, 100)]
		[InlineData(Heightmap.Biome.Swamp, 300)]
		[InlineData(Heightmap.Biome.Mountain, 500)]
		[InlineData(Heightmap.Biome.Plains, 700)]
		[InlineData(Heightmap.Biome.Mistlands, 1000)]
		[InlineData(Heightmap.Biome.AshLands, 1000)]
		[InlineData(Heightmap.Biome.DeepNorth, 1000)]
		public void CircletChanceRisesByBiome(Heightmap.Biome biome, int circlets)
		{
			int index = VikingGear.IndexOf(biome);
			int count = 0;
			for (int i = 0; i < 1000; i++)
			{
				if (VikingGear.PCCirclet(index, (i + 0.5f) / 1000f))
				{
					count++;
				}
			}
			Assert.Equal(circlets, count);
		}

		/// <summary>
		/// Checks how many of 1000 evenly spaced rolls give a PC viking of each biome a shield
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <param name="shields">How many rolls should give a shield</param>
		[Theory]
		[InlineData(Heightmap.Biome.Meadows, 200)]
		[InlineData(Heightmap.Biome.BlackForest, 400)]
		[InlineData(Heightmap.Biome.Swamp, 600)]
		[InlineData(Heightmap.Biome.Mountain, 800)]
		[InlineData(Heightmap.Biome.Plains, 1000)]
		[InlineData(Heightmap.Biome.Mistlands, 1000)]
		[InlineData(Heightmap.Biome.AshLands, 1000)]
		[InlineData(Heightmap.Biome.DeepNorth, 1000)]
		public void ShieldChanceRisesByBiome(Heightmap.Biome biome, int shields)
		{
			int index = VikingGear.IndexOf(biome);
			int count = 0;
			for (int i = 0; i < 1000; i++)
			{
				if (VikingGear.PCShield(index, (i + 0.5f) / 1000f))
				{
					count++;
				}
			}
			Assert.Equal(shields, count);
		}

		/// <summary>
		/// Checks how many of 1000 evenly spaced rolls give a PC viking of each biome a helmet, on average across the
		/// biome's armor sets, where one with no helmet never gives one
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <param name="helmets">How many rolls should give a helmet</param>
		[Theory]
		[InlineData(Heightmap.Biome.Meadows, 250)]
		[InlineData(Heightmap.Biome.BlackForest, 500)]
		[InlineData(Heightmap.Biome.Swamp, 750)]
		[InlineData(Heightmap.Biome.Mountain, 1000)]
		[InlineData(Heightmap.Biome.Plains, 1000)]
		[InlineData(Heightmap.Biome.DeepNorth, 1000)]
		public void HelmetChanceRisesByBiome(Heightmap.Biome biome, int helmets)
		{
			int index = VikingGear.IndexOf(biome);
			ArmorSet[] sets = VikingGear.Get(index).Armor;
			int count = 0;
			foreach (ArmorSet set in sets)
			{
				for (int i = 0; i < 1000; i++)
				{
					if (set.Helmet != null && VikingGear.PCHelmet(index, (i + 0.5f) / 1000f))
					{
						count++;
					}
				}
			}
			Assert.Equal(helmets * sets.Length, count);
		}

		/// <summary>
		/// Checks that the Swamp's PC vikings wear the Black Forest's cape, since the Swamp has none
		/// </summary>
		[Fact]
		public void TheSwampWearsTheBlackForestsCape()
		{
			string[] capes = VikingGear.Get(VikingGear.IndexOf(Heightmap.Biome.BlackForest)).Capes;
			Assert.Equal(new[] { "CapeTrollHide" }, capes);
			Assert.Equal(capes, VikingGear.Get(VikingGear.IndexOf(Heightmap.Biome.Swamp)).Capes);
		}

		/// <summary>
		/// Checks how many of 1000 evenly spaced rolls give a PC viking of each biome a cape
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <param name="capes">How many rolls should give a cape</param>
		[Theory]
		[InlineData(Heightmap.Biome.Meadows, 0)]
		[InlineData(Heightmap.Biome.BlackForest, 250)]
		[InlineData(Heightmap.Biome.Swamp, 500)]
		[InlineData(Heightmap.Biome.Mountain, 1000)]
		[InlineData(Heightmap.Biome.Plains, 1000)]
		[InlineData(Heightmap.Biome.DeepNorth, 1000)]
		public void CapeChanceRisesByBiome(Heightmap.Biome biome, int capes)
		{
			int index = VikingGear.IndexOf(biome);
			int count = 0;
			for (int i = 0; i < 1000; i++)
			{
				if (VikingGear.PCCape(index, (i + 0.5f) / 1000f))
				{
					count++;
				}
			}
			Assert.Equal(capes, count);
		}

		/// <summary>
		/// Checks that a fifth of the PC vikings are mages from the Mistlands on, and none before
		/// </summary>
		[Fact]
		public void AFifthAreMagesFromTheMistlandsOn()
		{
			int mistlands = VikingGear.IndexOf(Heightmap.Biome.Mistlands);
			for (int i = 0; i < VikingGear.Biomes.Length; i++)
			{
				int count = 0;
				for (int roll = 0; roll < 1000; roll++)
				{
					count += (VikingGear.PCMage(i, (roll + 0.5f) / 1000f) ? 1 : 0);
				}
				Assert.Equal(((i >= mistlands) ? 200 : 0), count);
			}
		}

		/// <summary>
		/// Checks that a biome with mages has a staff of each kind and a helmet for them, and that no one else's gear
		/// holds a mage's
		/// </summary>
		[Fact]
		public void OnlyMagesHaveStaffsAndEitrArmor()
		{
			foreach (BiomeGear gear in VikingGear.Biomes)
			{
				if (gear.MageArmor != null)
				{
					Assert.NotEmpty(gear.Staffs);
					Assert.NotEmpty(gear.WardStaffs);
					Assert.NotNull(gear.MageArmor.Helmet);
				}
				Assert.DoesNotContain(gear.Weapons, (string name) => name.StartsWith("Staff"));
				Assert.DoesNotContain(gear.Armor, (ArmorSet set) => set.Chest.Contains("Mage") || set.Legs.Contains("Mage"));
			}
		}

		/// <summary>
		/// Checks that a mage finds a knife a village viking may start with, in its own biome or one below
		/// </summary>
		[Fact]
		public void MagesHaveAKnifeToStartWith()
		{
			for (int i = 0; i < VikingGear.Biomes.Length; i++)
			{
				if (VikingGear.HasMages(i))
				{
					Assert.Contains(VikingGear.Biomes.Take(i + 1).SelectMany((BiomeGear gear) => gear.Weapons), (string name) => name.StartsWith("Knife") && name != "KnifeSkollAndHati");
				}
			}
		}

		/// <summary>
		/// Checks which weapons are melee weapons a mage never fights with
		/// </summary>
		/// <param name="type">The weapon's item type</param>
		/// <param name="skill">Its skill</param>
		/// <param name="ammo">The ammo it shoots, or ""</param>
		/// <param name="eitr">The eitr it takes</param>
		/// <param name="expected">Whether it's one</param>
		[Theory]
		[InlineData(ItemDrop.ItemData.ItemType.OneHandedWeapon, Skills.SkillType.Knives, "", 0f, false)]
		[InlineData(ItemDrop.ItemData.ItemType.TwoHandedWeapon, Skills.SkillType.Knives, "", 0f, false)]
		[InlineData(ItemDrop.ItemData.ItemType.OneHandedWeapon, Skills.SkillType.Swords, "", 0f, true)]
		[InlineData(ItemDrop.ItemData.ItemType.TwoHandedWeapon, Skills.SkillType.Axes, "", 0f, true)]
		[InlineData(ItemDrop.ItemData.ItemType.TwoHandedWeapon, Skills.SkillType.Unarmed, "", 0f, true)]
		[InlineData(ItemDrop.ItemData.ItemType.Bow, Skills.SkillType.Bows, "$ammo_arrows", 0f, false)]
		[InlineData(ItemDrop.ItemData.ItemType.TwoHandedWeapon, Skills.SkillType.BloodMagic, "", 60f, false)]
		[InlineData(ItemDrop.ItemData.ItemType.Shield, Skills.SkillType.Blocking, "", 0f, false)]
		public void MagesFightUpCloseOnlyWithKnives(ItemDrop.ItemData.ItemType type, Skills.SkillType skill, string ammo, float eitr, bool expected)
		{
			ItemDrop.ItemData item = new ItemDrop.ItemData();
			item.m_shared = new ItemDrop.ItemData.SharedData();
			item.m_shared.m_itemType = type;
			item.m_shared.m_skillType = skill;
			item.m_shared.m_ammoType = ammo;
			// The game's constructor makes an animation curve, which only the engine can
			Attack attack = (Attack)RuntimeHelpers.GetUninitializedObject(typeof(Attack));
			attack.m_attackEitr = eitr;
			attack.m_attackType = ((ammo.Length > 0) ? Attack.AttackType.Projectile : Attack.AttackType.Horizontal);
			item.m_shared.m_attack = attack;
			Assert.Equal(expected, VikingCore.IsMeleeButKnife(item));
		}

		/// <summary>
		/// Checks who may wear eitr armor in place of what they have on
		/// </summary>
		/// <param name="mage">Whether the viking is a mage</param>
		/// <param name="eitr">Whether the piece is eitr armor</param>
		/// <param name="wornEitr">Whether what it wears is</param>
		/// <param name="expected">Whether it may</param>
		[Theory]
		[InlineData(false, true, false, false)]
		[InlineData(false, false, false, true)]
		[InlineData(true, true, true, true)]
		[InlineData(true, true, false, true)]
		[InlineData(true, false, true, false)]
		[InlineData(true, false, false, true)]
		public void OnlyMagesWearEitrArmorAndKeepToIt(bool mage, bool eitr, bool wornEitr, bool expected)
		{
			Assert.Equal(expected, VikingCore.MayWear(mage, eitr, wornEitr));
		}

		/// <summary>
		/// Checks that a mage casts unless its staff hurts the enemy less than half as much as its melee weapon
		/// </summary>
		/// <param name="staff">How hard the staff hurts it</param>
		/// <param name="melee">How hard the melee weapon does</param>
		/// <param name="expected">Whether it casts</param>
		[Theory]
		[InlineData(200f, 100f, true)]
		[InlineData(50f, 100f, true)]
		[InlineData(49f, 100f, false)]
		[InlineData(0f, 0f, false)]
		public void MagesCastUnlessTheStaffBarelyHurts(float staff, float melee, bool expected)
		{
			Assert.Equal(expected, VikingCore.PrefersStaff(staff, melee));
		}

		/// <summary>
		/// Checks that only a mage's own staffs are marked, each as its kind
		/// </summary>
		[Fact]
		public void StaffsAreMarkedByKind()
		{
			ItemDrop.ItemData staff = new ItemDrop.ItemData();
			Assert.False(VikingItems.IsAttackStaff(staff) || VikingItems.IsWardStaff(staff));
			VikingItems.MarkStaff(staff, false);
			Assert.True(VikingItems.IsAttackStaff(staff) && !VikingItems.IsWardStaff(staff));
			VikingItems.MarkStaff(staff, true);
			Assert.True(VikingItems.IsWardStaff(staff) && !VikingItems.IsAttackStaff(staff));
			Assert.False(VikingItems.IsAttackStaff(null) || VikingItems.IsWardStaff(null));
		}

		/// <summary>
		/// Checks that only a PC viking of the Mistlands starts with a wisp light
		/// </summary>
		[Fact]
		public void OnlyTheMistlandsStartWithAWisp()
		{
			for (int i = 0; i < VikingGear.Biomes.Length; i++)
			{
				Assert.Equal(VikingGear.Biomes[i].Biome == Heightmap.Biome.Mistlands, VikingGear.PCWisp(i));
			}
		}
	}
}
