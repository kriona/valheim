using System.Collections.Generic;
using System.Linq;
using Kriona.Vikings;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the robes of Dvergr in Haldor's model - which each biome's wear, and how the plaid of his texture is recolored
	/// </summary>
	public class HaldorRobeTests
	{
		/// <summary>
		/// Haldor's plaid brown, a gray as dark as both his beard and parts of the plaid, the pale strip of his eyes, the
		/// black of a frayed hem and a hole in one
		/// </summary>
		private static readonly Color32 Brown = new Color32(80, 62, 48, 255);
		private static readonly Color32 Gray = new Color32(90, 90, 90, 255);
		private static readonly Color32 Pale = new Color32(200, 190, 180, 255);
		private static readonly Color32 Black = new Color32(5, 5, 5, 255);
		private static readonly Color32 Hole = new Color32(0, 0, 0, 0);

		/// <summary>
		/// Gets a robe by its name
		/// </summary>
		/// <param name="name">The name</param>
		/// <returns>The robe</returns>
		private static HaldorRobe.Robe Named(string name)
		{
			return(System.Array.Find(HaldorRobe.Robes, (HaldorRobe.Robe robe) => robe.Name == name));
		}

		/// <summary>
		/// Gets a pixel's index, listed from the texture's top left
		/// </summary>
		/// <param name="x">Its column</param>
		/// <param name="y">Its row</param>
		/// <returns>The index</returns>
		private static int At(int x, int y)
		{
			return(y * DvergrDyes.Size + x);
		}

		/// <summary>
		/// Makes a texture all of one color
		/// </summary>
		/// <param name="color">The color</param>
		/// <returns>Its pixels</returns>
		private static Color32[] Plain(Color32 color)
		{
			return(Enumerable.Repeat(color, DvergrDyes.Size * DvergrDyes.Size).ToArray());
		}

		[Fact]
		public void EveryRobeHasItsOwnName()
		{
			Assert.Equal(HaldorRobe.Robes.Length, HaldorRobe.Robes.Select((HaldorRobe.Robe robe) => robe.Name).Distinct().Count());
		}

		[Theory]
		[InlineData(Heightmap.Biome.Meadows, "green,ochre")]
		[InlineData(Heightmap.Biome.BlackForest, "green,ochre")]
		[InlineData(Heightmap.Biome.Swamp, "green,ochre")]
		[InlineData(Heightmap.Biome.Mountain, "green,ochre")]
		[InlineData(Heightmap.Biome.Plains, "green,ochre")]
		[InlineData(Heightmap.Biome.Mistlands, "blue,purple")]
		[InlineData(Heightmap.Biome.AshLands, "plaid,red,orange")]
		[InlineData(Heightmap.Biome.DeepNorth, "Deep North blue,royal purple,forest green")]
		public void EachBiomeWearsItsOwnColorsAsOften(Heightmap.Biome biome, string names)
		{
			const int Rolls = 600;
			Dictionary<string, int> counts = new Dictionary<string, int>();
			for (int i = 0; i < Rolls; i++)
			{
				string name = HaldorRobe.Robes[HaldorRobe.Pick(VikingGear.IndexOf(biome), (i + 0.5f) / Rolls)].Name;
				counts[name] = counts.GetValueOrDefault(name) + 1;
			}
			string[] expected = names.Split(',');
			Assert.Equal(expected.OrderBy((string name) => name), counts.Keys.OrderBy((string name) => name));
			Assert.All(counts.Values, (int count) => Assert.Equal(Rolls / expected.Length, count));
			Assert.Contains(HaldorRobe.Robes[HaldorRobe.Pick(VikingGear.IndexOf(biome), 1f)].Name, expected);
		}

		[Fact]
		public void DyesGrayClothBesideTheBeardButNotTheBeard()
		{
			// The front of the hood, as gray as the tip of the beard beside it
			int hood = At(52, 95);
			int beard = At(75, 95);
			Color32[] robe = HaldorRobe.Recolored(Plain(Gray), Named("blue"));
			Assert.True(robe[hood].b > robe[hood].r);
			Assert.Equal(Gray, robe[beard]);
		}

		[Fact]
		public void LeavesHisEyesAndSkin()
		{
			Color32[] own = Plain(Brown);
			own[At(103, 70)] = Pale;
			Color32[] robe = HaldorRobe.Recolored(own, Named("red"));
			Assert.Equal(Pale, robe[At(103, 70)]);
			Assert.Equal(Brown, robe[At(110, 10)]);
			Color32 cloth = robe[At(10, 100)];
			Assert.True(cloth.r > cloth.g && cloth.r > cloth.b);
		}

		[Fact]
		public void EveryAshlandsRobeHasARedBeard()
		{
			int beard = At(45, 40);
			int tip = At(75, 95);
			int cloth = At(10, 100);
			Color32[] own = Plain(Brown);
			own[beard] = Gray;
			own[tip] = Gray;
			foreach (string name in new[] { "plaid", "red", "orange" })
			{
				Color32[] robe = HaldorRobe.Recolored(own, Named(name));
				Assert.Equal(DvergrDyes.Hair(Gray, DvergrDyes.Red), robe[beard]);
				Assert.Equal(DvergrDyes.Hair(Gray, DvergrDyes.Red), robe[tip]);
				Assert.Equal(name == "plaid", robe[cloth].Equals(Brown));
			}
		}

		[Fact]
		public void OnlyTheDeepNorthHasSolidHemsAndABrownBeard()
		{
			int hole = At(110, 118);
			int hem = At(20, 126);
			int beard = At(45, 40);
			Color32[] own = Plain(Brown);
			own[hole] = Hole;
			own[hem] = Black;
			own[beard] = Gray;
			Color32[] north = HaldorRobe.Recolored(own, Named("forest green"));
			Assert.Equal(north[At(10, 100)], north[hole]);
			Assert.Equal(north[At(10, 100)], north[hem]);
			Assert.Equal(DvergrDyes.Hair(Gray, DvergrDyes.Brown), north[beard]);
			Color32[] green = HaldorRobe.Recolored(own, Named("green"));
			Assert.Equal(0, green[hole].a);
			Assert.True(DvergrDyes.Value(green[hem]) < 0.05f);
			Assert.Equal(Gray, green[beard]);
		}
	}
}
