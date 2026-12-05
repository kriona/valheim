using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which damage modifiers keep the cold off, the way the game works it out (see CityWarmth)
	/// </summary>
	public class CityWarmthTests
	{
		/// <summary>
		/// Checks that slightly resistant, resistant and very resistant to frost protect, and nothing else does
		/// </summary>
		[Fact]
		public void ProtectsLikeTheGame()
		{
			Assert.True(CityWarmth.Protects(HitData.DamageModifier.SlightlyResistant));
			Assert.True(CityWarmth.Protects(HitData.DamageModifier.Resistant));
			Assert.True(CityWarmth.Protects(HitData.DamageModifier.VeryResistant));
			Assert.False(CityWarmth.Protects(HitData.DamageModifier.Normal));
			Assert.False(CityWarmth.Protects(HitData.DamageModifier.Weak));
			Assert.False(CityWarmth.Protects(HitData.DamageModifier.Immune));
		}

		/// <summary>
		/// Checks that only a frost modifier in a list counts
		/// </summary>
		[Fact]
		public void LooksForFrost()
		{
			List<HitData.DamageModPair> fire = new List<HitData.DamageModPair> { new HitData.DamageModPair { m_type = HitData.DamageType.Fire, m_modifier = HitData.DamageModifier.Resistant } };
			List<HitData.DamageModPair> frost = new List<HitData.DamageModPair> { new HitData.DamageModPair { m_type = HitData.DamageType.Frost, m_modifier = HitData.DamageModifier.Resistant } };
			Assert.False(CityWarmth.Protects(fire));
			Assert.True(CityWarmth.Protects(frost));
			Assert.False(CityWarmth.Protects((List<HitData.DamageModPair>)null));
		}

		/// <summary>
		/// Checks that only quests to the Mountains and the Deep North take wolf capes
		/// </summary>
		[Fact]
		public void FreezingQuestsAreTheMountainsAndDeepNorth()
		{
			Assert.True(CityWarmth.FreezingQuest(ResourceBook.Mountain));
			Assert.True(CityWarmth.FreezingQuest(ResourceBook.DeepNorth));
			Assert.False(CityWarmth.FreezingQuest(ResourceBook.Meadows));
			Assert.False(CityWarmth.FreezingQuest(ResourceBook.Plains));
			Assert.False(CityWarmth.FreezingQuest(-1));
		}
	}
}
