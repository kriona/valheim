using System.Collections.Generic;
using System.Linq;
using Kriona.Vikings;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which kind of mage a PC Dvergr is, what it wears and holds, which spells it casts and how it picks one
	/// </summary>
	public class PCDvergrMageTests
	{
		/// <summary>
		/// Every kind of mage
		/// </summary>
		private static readonly int[] Kinds = { PCDvergrMage.Fire, PCDvergrMage.Ice, PCDvergrMage.Support };

		/// <summary>
		/// The indexes of the biomes Dvergr are from
		/// </summary>
		private static readonly int Mistlands = VikingGear.IndexOf(Heightmap.Biome.Mistlands);
		private static readonly int Ashlands = VikingGear.IndexOf(Heightmap.Biome.AshLands);
		private static readonly int DeepNorth = VikingGear.IndexOf(Heightmap.Biome.DeepNorth);

		/// <summary>
		/// Makes the spells a mage could cast now
		/// </summary>
		/// <param name="prioritized">Whether each is cast ahead of the rest</param>
		/// <returns>The spells</returns>
		private static List<PCDvergrMage.Choice> Choices(params bool[] prioritized)
		{
			return(prioritized.Select((bool first) => new PCDvergrMage.Choice { Prioritized = first }).ToList());
		}

		[Theory]
		[InlineData(0f, PCDvergrMage.Fire)]
		[InlineData(0.32f, PCDvergrMage.Fire)]
		[InlineData(0.34f, PCDvergrMage.Ice)]
		[InlineData(0.67f, PCDvergrMage.Support)]
		[InlineData(1f, PCDvergrMage.Support)]
		public void PicksEachKindAsOften(float roll, int kind)
		{
			Assert.Equal(kind, PCDvergrMage.Pick(roll));
		}

		[Fact]
		public void EachKindHasItsOwnSuitStaffAndMage()
		{
			Assert.All(new[] { Mistlands, Ashlands, DeepNorth }, (int home) => Assert.Equal(3, Kinds.Select((int kind) => PCDvergrMage.Suit(kind, home)).Distinct().Count()));
			Assert.Equal(3, Kinds.Select((int kind) => PCDvergrMage.Staff(kind, false)).Distinct().Count());
			Assert.Equal(3, Kinds.Select((int kind) => PCDvergrMage.GameMage(kind, false)).Distinct().Count());
			foreach (int kind in Kinds)
			{
				Assert.True(PCDvergrMage.IsStaff(PCDvergrMage.Staff(kind, false)));
				Assert.True(PCDvergrMage.IsStaff(PCDvergrMage.Staff(kind, true)));
				Assert.True(DvergrNames.IsMagePrefab(PCDvergrMage.GameMage(kind, false)));
				Assert.Equal(AshlandsMage.PrefabName, PCDvergrMage.GameMage(kind, true));
			}
			Assert.False(PCDvergrMage.IsStaff("SwordMistwalker"));
		}

		[Fact]
		public void AshlandsMagesCastEverythingWhateverTheirSuit()
		{
			foreach (int kind in Kinds)
			{
				Assert.Equal(9, PCDvergrMage.Spells(kind, true).Distinct().Count());
				Assert.Contains(AshlandsMage.ClusterbombSpell, PCDvergrMage.Spells(kind, true));
			}
		}

		[Fact]
		public void MistlandsMagesKeepToTheirKind()
		{
			Assert.Contains(CityDvergr.ClusterbombItem, PCDvergrMage.Spells(PCDvergrMage.Fire, false));
			Assert.Contains(AshlandsMage.NovaSpell, PCDvergrMage.Spells(PCDvergrMage.Ice, false));
			Assert.Contains(AshlandsMage.HealSpell, PCDvergrMage.Spells(PCDvergrMage.Support, false));
			Assert.DoesNotContain(AshlandsMage.HealSpell, PCDvergrMage.Spells(PCDvergrMage.Fire, false));
		}

		[Theory]
		[InlineData(PCDvergrMage.Fire, false, false, false)]
		[InlineData(PCDvergrMage.Ice, false, true, true)]
		[InlineData(PCDvergrMage.Support, false, false, true)]
		[InlineData(PCDvergrMage.Fire, true, false, true)]
		public void CastsMistilesByKindAndPlace(int kind, bool ashlands, bool atCity, bool casts)
		{
			Assert.Equal(casts, PCDvergrMage.CastsMistile(kind, ashlands, atCity));
		}

		[Theory]
		[InlineData("attack_nova", PCDvergrMage.BurstAnimation)]
		[InlineData("attack_heal", PCDvergrMage.BurstAnimation)]
		[InlineData("attack_protect", PCDvergrMage.BurstAnimation)]
		[InlineData("attack_icicle", PCDvergrMage.ThrowAnimation)]
		[InlineData("attack_cast", PCDvergrMage.ThrowAnimation)]
		public void CastsWithAPlayersAnimation(string dvergrs, string players)
		{
			Assert.Equal(players, PCDvergrMage.Animation(dvergrs));
		}

		[Fact]
		public void CastsAPrioritizedSpellFirst()
		{
			Assert.Equal(-1, PCDvergrMage.PickSpell(Choices(), 0.5f));
			Assert.Equal(1, PCDvergrMage.PickSpell(Choices(false, true, true), 0.99f));
			Assert.Equal(0, PCDvergrMage.PickSpell(Choices(false, false), 0.49f));
			Assert.Equal(1, PCDvergrMage.PickSpell(Choices(false, false), 0.51f));
			Assert.Equal(1, PCDvergrMage.PickSpell(Choices(false, false), 1f));
		}

		[Fact]
		public void DressesByKindAndHome()
		{
			Assert.Equal(new[] { "DvergerSuitArbalest", "DvergerHairMale" }, PCDvergrModel.Wears(PCDvergr.Man, PCDvergrMage.None, Mistlands));
			Assert.Equal(new[] { "DvergerSuitArbalest_Ashlands", "DvergerHairFemale_Redhair" }, PCDvergrModel.Wears(PCDvergr.Woman, PCDvergrMage.None, Ashlands));
			Assert.Equal(new[] { "DvergerSuitFire", "DvergerHairFemale_Redhair" }, PCDvergrModel.Wears(PCDvergr.Woman, PCDvergrMage.Fire, Ashlands));
			Assert.Equal(new[] { AshlandsMage.YellowSuit, "DvergerHairMale_Redbeard" }, PCDvergrModel.Wears(PCDvergr.Man, PCDvergrMage.Ice, Ashlands));
			Assert.Equal(new[] { AshlandsMage.OrangeSuit, "DvergerHairMale_Redbeard" }, PCDvergrModel.Wears(PCDvergr.Man, PCDvergrMage.Support, Ashlands));
			Assert.Equal(new[] { "DvergerSuitArbalest", "DvergerHairFemale" }, PCDvergrModel.Wears(PCDvergr.Woman, PCDvergrMage.None, DeepNorth));
			Assert.Equal(new[] { "DvergerSuitIce", "DvergerHairMale" }, PCDvergrModel.Wears(PCDvergr.Man, PCDvergrMage.Ice, DeepNorth));
			Assert.Empty(PCDvergrModel.Wears(PCDvergr.Haldor, PCDvergrMage.None, Ashlands));
			Assert.Empty(PCDvergrModel.Wears(PCDvergr.Hildir, PCDvergrMage.None, DeepNorth));
		}
	}
}
