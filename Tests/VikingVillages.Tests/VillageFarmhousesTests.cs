using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a farm is sized at random as it's generated - its fence, fence sections and how many more rooms it gets
	/// </summary>
	public class VillageFarmhousesTests
	{
		/// <summary>
		/// The range the game's own fence stands from a farm's middle in, and its own number of fence sections, in the
		/// tests
		/// </summary>
		private const float OwnRadiusMin = 18f;
		private const float OwnRadiusMax = 32f;
		private const int OwnSections = 10;

		/// <summary>
		/// How much a distance can be off from float rounding, in meters
		/// </summary>
		private const float Tolerance = 0.0001f;

		/// <summary>
		/// Checks that a farm's seed always gives it the same size
		/// </summary>
		/// <param name="seed">The farm's seed</param>
		[Theory]
		[InlineData(0)]
		[InlineData(1234)]
		[InlineData(-98765)]
		public void SameSeedGivesTheSameSize(int seed)
		{
			VillageFarmhouses.FarmSize first = VillageFarmhouses.Size(seed, false, 0f, OwnRadiusMin, OwnRadiusMax, OwnSections);
			VillageFarmhouses.FarmSize second = VillageFarmhouses.Size(seed, false, 0f, OwnRadiusMin, OwnRadiusMax, OwnSections);
			Assert.Equal(first.RadiusMin, second.RadiusMin);
			Assert.Equal(first.RadiusMax, second.RadiusMax);
			Assert.Equal(first.Sections, second.Sections);
			Assert.Equal(first.RoomScale, second.RoomScale);
		}

		/// <summary>
		/// Checks that farms with different seeds come in different sizes
		/// </summary>
		[Fact]
		public void DifferentSeedsGiveDifferentSizes()
		{
			HashSet<float> sizes = new HashSet<float>();
			for (int seed = 0; seed < 20; seed++)
			{
				sizes.Add(VillageFarmhouses.Size(seed, false, 0f, OwnRadiusMin, OwnRadiusMax, OwnSections).RadiusMin);
			}
			Assert.True(sizes.Count > 10);
		}

		/// <summary>
		/// Checks that a farm's fence always stands between 18 and 32 meters out, its generator free to put it within 2
		/// meters either side of the size picked
		/// </summary>
		[Fact]
		public void FenceStaysInRange()
		{
			for (int seed = 0; seed < 500; seed++)
			{
				VillageFarmhouses.FarmSize size = VillageFarmhouses.Size(seed, false, 0f, OwnRadiusMin, OwnRadiusMax, OwnSections);
				Assert.True(size.RadiusMin >= VillageFarmhouses.FenceRadiusMin);
				Assert.True(size.RadiusMax <= VillageFarmhouses.FenceRadiusMax);
				Assert.InRange(size.RadiusMax - size.RadiusMin, 2f - Tolerance, 4f + Tolerance);
			}
		}

		/// <summary>
		/// Checks that a farm by the Black Forest is one of the larger ones, picked from 26.4 meters up, and that a farm
		/// elsewhere can be smaller
		/// </summary>
		[Fact]
		public void ForestFarmIsLarger()
		{
			bool smaller = false;
			for (int seed = 0; seed < 200; seed++)
			{
				VillageFarmhouses.FarmSize forest = VillageFarmhouses.Size(seed, true, 0f, OwnRadiusMin, OwnRadiusMax, OwnSections);
				Assert.True(forest.RadiusMin >= 24.4f - Tolerance);
				Assert.True(forest.RadiusMax >= 28.4f - Tolerance);
				Assert.True(forest.RadiusMax <= VillageFarmhouses.FenceRadiusMax);
				if (VillageFarmhouses.Size(seed, false, 0f, OwnRadiusMin, OwnRadiusMax, OwnSections).RadiusMin < 24.4f)
				{
					smaller = true;
				}
			}
			Assert.True(smaller);
		}

		/// <summary>
		/// Checks that a farm's fence never stands nearer than its floor, wherever its size is picked, and that a floor
		/// past the largest size keeps it at the largest
		/// </summary>
		[Fact]
		public void FenceKeepsToItsFloor()
		{
			bool varies = false;
			float first = VillageFarmhouses.Size(0, false, 26.6f, OwnRadiusMin, OwnRadiusMax, OwnSections).RadiusMin;
			for (int seed = 0; seed < 500; seed++)
			{
				foreach (bool nearHarder in new bool[] { false, true })
				{
					VillageFarmhouses.FarmSize size = VillageFarmhouses.Size(seed, nearHarder, 26.6f, OwnRadiusMin, OwnRadiusMax, OwnSections);
					Assert.True(size.RadiusMin >= 26.6f - Tolerance);
					Assert.True(size.RadiusMax <= VillageFarmhouses.FenceRadiusMax);
					Assert.True(size.RadiusMax >= size.RadiusMin);
					varies |= (size.RadiusMin != first);
				}
				VillageFarmhouses.FarmSize largest = VillageFarmhouses.Size(seed, false, 40f, OwnRadiusMin, OwnRadiusMax, OwnSections);
				Assert.Equal(VillageFarmhouses.FenceRadiusMax, largest.RadiusMin);
				Assert.Equal(VillageFarmhouses.FenceRadiusMax, largest.RadiusMax);
			}
			Assert.True(varies);
		}

		/// <summary>
		/// Checks that a house needs the plaza, its depth on either side of its middle and room to move along its band -
		/// 26.6 meters for a Meadows tier A house 8.3 meters deep, whichever way its doors face
		/// </summary>
		[Fact]
		public void HouseFitReachTakesItsDepthTwice()
		{
			Assert.Equal(26.6f, VillageLayout.HouseFitReach(new Vector2(6f, 8.3f), Vector3.forward), 3);
			Assert.Equal(26.6f, VillageLayout.HouseFitReach(new Vector2(8.3f, 6f), Vector3.right), 3);
			Assert.Equal(8.3f, VillageLayout.Depth(new Vector2(6f, 8.3f), Vector3.back), 3);
		}

		/// <summary>
		/// Makes a house 10 meters across
		/// </summary>
		/// <param name="x">How far east it stands, in meters</param>
		/// <returns>The house</returns>
		private static VillagePaths.House House(float x)
		{
			return(new VillagePaths.House { Center = new Vector3(x, 0f, 0f), HalfSize = 5f });
		}

		/// <summary>
		/// Checks that a farm's farmhouses count toward the houses its village needs along with an empty house close by
		/// them, but not one standing off on its own
		/// </summary>
		[Fact]
		public void CountsFarmhousesAndEmptyHousesCloseBy()
		{
			List<VillagePaths.House> farmhouses = new List<VillagePaths.House> { House(0f), House(20f), House(40f) };
			Assert.Equal(3, VillageFarmhouses.LivedIn(farmhouses, new List<VillagePaths.House>()));
			Assert.Equal(4, VillageFarmhouses.LivedIn(farmhouses, new List<VillagePaths.House> { House(60f) }));
			Assert.Equal(3, VillageFarmhouses.LivedIn(farmhouses, new List<VillagePaths.House> { House(100f) }));
			Assert.Equal(4, VillageFarmhouses.LivedIn(farmhouses, new List<VillagePaths.House> { House(100f), House(60f) }));
			Assert.Equal(3, farmhouses.Count);
		}

		/// <summary>
		/// Checks that a farm with no farmhouses has no houses its vikings live in, however many empty ones are near it
		/// </summary>
		[Fact]
		public void CountsNoHousesWithoutAFarmhouse()
		{
			Assert.Equal(0, VillageFarmhouses.LivedIn(new List<VillagePaths.House>(), new List<VillagePaths.House> { House(0f), House(20f) }));
		}

		/// <summary>
		/// Checks that a farm gets more rooms for the more ground it takes in than the game's own, but never fewer than
		/// the game's own or more than three times as many
		/// </summary>
		[Fact]
		public void RoomScaleIsClamped()
		{
			for (int seed = 0; seed < 50; seed++)
			{
				// Far larger than the game's own, so its rooms are capped at three times as many
				Assert.Equal(3f, VillageFarmhouses.Size(seed, false, 0f, 10f, 10f, OwnSections).RoomScale);
				// Far smaller, so it keeps the game's own count
				Assert.Equal(1f, VillageFarmhouses.Size(seed, false, 0f, 100f, 100f, OwnSections).RoomScale);
				// Up to (32 + 30) / (18 + 32) longer, so up to 1.54 times the ground
				Assert.InRange(VillageFarmhouses.Size(seed, false, 0f, OwnRadiusMin, OwnRadiusMax, OwnSections).RoomScale, 1f, 1.54f);
			}
		}

		/// <summary>
		/// Checks that a longer fence gets as many more sections as it's longer, rounded up, so even a fence far shorter
		/// than the game's keeps a section
		/// </summary>
		[Fact]
		public void SectionsRoundUp()
		{
			for (int seed = 0; seed < 50; seed++)
			{
				Assert.Equal(1, VillageFarmhouses.Size(seed, false, 0f, 500f, 500f, 1).Sections);
				Assert.Equal(0, VillageFarmhouses.Size(seed, false, 0f, OwnRadiusMin, OwnRadiusMax, 0).Sections);
				// Between 38 / 50 and 62 / 50 times as long
				Assert.InRange(VillageFarmhouses.Size(seed, false, 0f, OwnRadiusMin, OwnRadiusMax, OwnSections).Sections, 8, 13);
			}
		}

		/// <summary>
		/// Checks that a farm grown for its fields takes in that much more ground, its fence moved out by no more than
		/// the most it's grown, with as many more sections as it's longer and no more rooms
		/// </summary>
		[Fact]
		public void FieldsGrowTheFarm()
		{
			VillageFarmhouses.FarmSize size = VillageFarmhouses.Size(7, true, 0f, OwnRadiusMin, OwnRadiusMax, OwnSections);
			Assert.Equal(size.RadiusMin, VillageFarmhouses.Grow(size, 0f, OwnRadiusMin, OwnRadiusMax, OwnSections).RadiusMin);
			VillageFarmhouses.FarmSize grown = VillageFarmhouses.Grow(size, 500f, OwnRadiusMin, OwnRadiusMax, OwnSections);
			float radius = (size.RadiusMin + size.RadiusMax) / 2f;
			float grownRadius = (grown.RadiusMin + grown.RadiusMax) / 2f;
			Assert.Equal(500f, Mathf.PI * (grownRadius * grownRadius - radius * radius), 1);
			Assert.Equal(size.RadiusMax - size.RadiusMin, grown.RadiusMax - grown.RadiusMin, 3);
			Assert.True(grown.Sections >= size.Sections);
			Assert.Equal(size.RoomScale, grown.RoomScale);
			VillageFarmhouses.FarmSize capped = VillageFarmhouses.Grow(size, 1000000f, OwnRadiusMin, OwnRadiusMax, OwnSections);
			Assert.Equal(size.RadiusMax + VillageFarmhouses.FenceGrowthMax, capped.RadiusMax, 3);
			Assert.True(capped.RadiusMax <= VillageFarmhouses.FenceRadiusGrown);
		}

		/// <summary>
		/// Checks that the smallest Plains farm has its fence moved out far enough to fit its lox and hen pens, its
		/// fields of barley, flax and carrots and its windmill around its houses - by 6 meters or more, even with the
		/// windmill on its small stone base
		/// </summary>
		[Fact]
		public void SmallestPlainsFarmFitsItsGrounds()
		{
			// The fence of the smallest farm by a harder biome, FenceSpread either side of 26.4 meters
			VillageFarmhouses.FarmSize size = new VillageFarmhouses.FarmSize { RadiusMin = 24.4f, RadiusMax = 28.4f, Sections = OwnSections, RoomScale = 1f };
			float extra = FarmPens.ExtraArea(new List<Livestock.Animal> { Livestock.Find("Lox"), Livestock.Find("Hen") });
			extra += FarmPlots.ExtraArea(new List<Crops.Crop> { Crops.Find("Barley"), Crops.Find("Flax"), Crops.Find("Carrot") });
			extra += FarmMill.ExtraArea(ResourceBook.Plains);
			VillageFarmhouses.FarmSize grown = VillageFarmhouses.Grow(size, extra, OwnRadiusMin, OwnRadiusMax, OwnSections);
			Assert.InRange(grown.RadiusMin - size.RadiusMin, 6f, VillageFarmhouses.FenceGrowthMax);
		}
	}
}
