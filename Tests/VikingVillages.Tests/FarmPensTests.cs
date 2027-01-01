using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the animals villages keep and the pens they keep them in - which animals a village of each biome keeps, how
	/// big each pen is, where its spawners stand and how pens are written down
	/// </summary>
	public class FarmPensTests
	{
		/// <summary>
		/// Gets the prefab names of some animals
		/// </summary>
		/// <param name="animals">The animals</param>
		/// <returns>Their prefab names, in order</returns>
		private static List<string> Names(List<Livestock.Animal> animals)
		{
			return(animals.Select((Livestock.Animal animal) => animal.Prefab).ToList());
		}

		/// <summary>
		/// Checks that a pen's ground can rise and fall 4 meters in the Mountains, and 3 in every other biome
		/// </summary>
		[Fact]
		public void MountainsPensStandOnMoreUnevenGround()
		{
			for (int biome = ResourceBook.Meadows; biome <= ResourceBook.DeepNorth; biome++)
			{
				Assert.Equal((biome == ResourceBook.Mountain) ? 4f : 3f, FarmPens.Unevenness(biome));
			}
		}

		/// <summary>
		/// Checks that a village keeps every animal of its own biome first, then the easier biomes' that do it good,
		/// hardest first, and none of the harder biomes'
		/// </summary>
		[Fact]
		public void VillagesKeepTheirOwnAnimalsFirst()
		{
			Assert.Equal(new List<string> { "Boar", "Deer" }, Names(Livestock.Wanted(ResourceBook.Meadows, Livestock.All, (Livestock.Animal animal) => false)));
			Assert.Equal(new List<string> { "Lox", "Hen", "Wolf" }, Names(Livestock.Wanted(ResourceBook.Plains, Livestock.All, (Livestock.Animal animal) => animal.Prefab == "Wolf")));
		}

		/// <summary>
		/// Checks that a village with no animals of its own biome, none of the easier ones doing it good, still keeps the
		/// hardest of the easier biomes'
		/// </summary>
		[Fact]
		public void VillagesKeepAtLeastOneAnimal()
		{
			Assert.Equal(new List<string> { "Boar" }, Names(Livestock.Wanted(ResourceBook.BlackForest, Livestock.All, (Livestock.Animal animal) => false)));
			Assert.Equal(new List<string> { "Boar" }, Names(Livestock.Wanted(ResourceBook.Swamp, Livestock.All, (Livestock.Animal animal) => false)));
			Assert.Equal(new List<string> { "Wolf" }, Names(Livestock.Wanted(ResourceBook.Mountain, Livestock.All, (Livestock.Animal animal) => false)));
		}

		/// <summary>
		/// Checks that a village from the Mistlands on always keeps hens, for their eggs, whether or not their meat does it
		/// good
		/// </summary>
		/// <param name="biome">The village's biome</param>
		[Theory]
		[InlineData(ResourceBook.Mistlands)]
		[InlineData(ResourceBook.AshLands)]
		[InlineData(ResourceBook.DeepNorth)]
		public void HardVillagesAlwaysKeepHens(int biome)
		{
			Assert.Contains("Hen", Names(Livestock.Wanted(biome, Livestock.All, (Livestock.Animal animal) => false)));
		}

		/// <summary>
		/// Checks that lox, Asksvin and moose get big pens, and the rest small ones
		/// </summary>
		[Fact]
		public void BigAnimalsGetBigPens()
		{
			Assert.Equal(FarmPens.BigHalf, FarmPens.Half("Lox"));
			Assert.Equal(FarmPens.BigHalf, FarmPens.Half("Asksvin"));
			Assert.Equal(FarmPens.BigHalf, FarmPens.Half("Moose"));
			Assert.Equal(FarmPens.SmallHalf, FarmPens.Half("Boar"));
			Assert.Equal(FarmPens.SmallHalf, FarmPens.Half("Hen"));
			Assert.True(Livestock.Find("Lox").Stone);
			Assert.True(Livestock.Find("Asksvin").Stone);
			Assert.False(Livestock.Find("Moose").Stone);
		}

		/// <summary>
		/// Checks that deer, hares and seals, which the game can't tame, are kept calm instead, and only seals by the water
		/// </summary>
		[Fact]
		public void UntameableAnimalsAreKeptCalm()
		{
			Assert.True(Livestock.Find("Deer").Calm);
			Assert.True(Livestock.Find("Hare").Calm);
			Assert.True(Livestock.Find("Seal").Calm);
			Assert.True(Livestock.Find("Seal").ByWater);
			Assert.False(Livestock.Find("Deer").ByWater);
			Assert.False(Livestock.Find("Boar").Calm);
		}

		/// <summary>
		/// Checks that with the calm animals left out, a village keeps only those the game can tame - the Meadows only
		/// boars, and the Mistlands only hens
		/// </summary>
		[Fact]
		public void CalmAnimalsCanBeLeftOut()
		{
			IEnumerable<Livestock.Animal> tameable = Livestock.All.Where((Livestock.Animal animal) => !animal.Calm);
			Assert.Equal(new List<string> { "Boar" }, Names(Livestock.Wanted(ResourceBook.Meadows, tameable, (Livestock.Animal animal) => false)));
			Assert.Equal(new List<string> { "Hen" }, Names(Livestock.Wanted(ResourceBook.Mistlands, tameable, (Livestock.Animal animal) => false)));
			Assert.Contains("Hare", Names(Livestock.Wanted(ResourceBook.Mistlands, Livestock.All, (Livestock.Animal animal) => false)));
		}

		/// <summary>
		/// Checks that a pen's spawners stand inside its fence, away from its gate and from each other
		/// </summary>
		/// <param name="animal">The animal the pen keeps</param>
		[Theory]
		[InlineData("Boar")]
		[InlineData("Lox")]
		public void SpawnersStandInsideThePen(string animal)
		{
			Vector2 half = FarmPens.Half(animal);
			List<Vector2> spots = FarmPens.SpawnerSpots(animal);
			Assert.Equal(2, spots.Count);
			foreach (Vector2 spot in spots)
			{
				Assert.True(Mathf.Abs(spot.x) < half.x - FarmPlots.FenceReach);
				Assert.True(Mathf.Abs(spot.y) < half.y - FarmPlots.FenceReach);
				Assert.True(spot.x < 0f);
			}
			Assert.True(Vector2.Distance(spots[0], spots[1]) >= 2f);
		}

		/// <summary>
		/// Checks that a hen pen has four spawners, since hens are small, inside its fence, away from its gate and from
		/// each other
		/// </summary>
		[Fact]
		public void HenPensHaveFourSpawners()
		{
			Vector2 half = FarmPens.Half("Hen");
			List<Vector2> spots = FarmPens.SpawnerSpots("Hen");
			Assert.Equal(4, spots.Count);
			foreach (Vector2 spot in spots)
			{
				Assert.True(Mathf.Abs(spot.x) < half.x - FarmPlots.FenceReach);
				Assert.True(Mathf.Abs(spot.y) < half.y - FarmPlots.FenceReach);
				Assert.True(spot.x < 0f);
				foreach (Vector2 other in spots)
				{
					if (other != spot)
					{
						Assert.True(Vector2.Distance(spot, other) >= 1.5f);
					}
				}
			}
		}

		/// <summary>
		/// Checks that a big pen's fence closes it in with one gate, a section every 2 meters of each side
		/// </summary>
		[Fact]
		public void BigPensAreFencedWithOneGate()
		{
			List<FarmPlots.Section> fence = FarmPlots.Fence(FarmPens.BigHalf);
			Assert.Equal(24, fence.Count);
			Assert.Single(fence, (FarmPlots.Section section) => section.Gate);
		}

		/// <summary>
		/// Checks that a big pen's wall closes it in with one gate, each side as long as the fence's, in 4 meter sections
		/// but for the one left over beside the gate
		/// </summary>
		[Fact]
		public void BigPensAreWalledWithOneGate()
		{
			List<FarmPlots.Section> walls = FarmPlots.Walls(FarmPens.BigHalf);
			Assert.Single(walls, (FarmPlots.Section section) => section.Gate);
			Assert.Equal(11, walls.Count((FarmPlots.Section section) => section.Long));
			Assert.Single(walls, (FarmPlots.Section section) => !section.Long && !section.Gate);
			// Every side is covered end to end, the gate at the same spot as the fence's
			float covered = walls.Sum((FarmPlots.Section section) => (section.Long ? FarmPlots.WallLength : FarmPlots.SegmentLength));
			Assert.Equal(FarmPens.BigHalf.x * 4f + FarmPens.BigHalf.y * 4f, covered);
			Assert.Equal(FarmPlots.Fence(FarmPens.BigHalf).Single((FarmPlots.Section section) => section.Gate).Local, walls.Single((FarmPlots.Section section) => section.Gate).Local);
			FarmPlots.Section filler = walls.Single((FarmPlots.Section section) => !section.Long && !section.Gate);
			Assert.Equal(new Vector2(FarmPens.BigHalf.x, -1f), filler.Local);
			Assert.Contains(walls, (FarmPlots.Section section) => section.Long && section.Along && section.Local == new Vector2(FarmPens.BigHalf.x, -4f));
			Assert.Contains(walls, (FarmPlots.Section section) => section.Long && section.Along && section.Local == new Vector2(FarmPens.BigHalf.x, 4f));
		}

		/// <summary>
		/// Checks that a pen against the stake wall leaves out only the side of its fence or wall opposite its gate
		/// </summary>
		[Fact]
		public void PensAgainstTheWallLeaveOutTheirBack()
		{
			List<FarmPlots.Section> fence = FarmPlots.Fence(FarmPens.BigHalf);
			List<FarmPlots.Section> open = FarmPlots.WithoutBack(fence);
			Assert.Equal(fence.Count - 6, open.Count);
			Assert.Single(open, (FarmPlots.Section section) => section.Gate);
			Assert.DoesNotContain(open, (FarmPlots.Section section) => section.Along && section.Local.x < 0f);
			List<FarmPlots.Section> walls = FarmPlots.Walls(FarmPens.BigHalf);
			Assert.Equal(walls.Count - 3, FarmPlots.WithoutBack(walls).Count);
		}

		/// <summary>
		/// Checks that only the lox are walled in
		/// </summary>
		[Fact]
		public void OnlyLoxAreWalledIn()
		{
			Assert.Equal(new[] { "Lox" }, Livestock.All.Where((Livestock.Animal animal) => animal.Walled).Select((Livestock.Animal animal) => animal.Prefab).ToArray());
		}

		/// <summary>
		/// Checks that pens written down read back the same, and nothing reads as no pens
		/// </summary>
		[Fact]
		public void PensReadBackAsWritten()
		{
			List<FarmPens.Pen> pens = new List<FarmPens.Pen>
			{
				new FarmPens.Pen { Center = new Vector3(4f, 30f, -12f), Yaw = 15f, Animal = "Lox", AgainstWall = true },
				new FarmPens.Pen { Center = new Vector3(-8f, 31f, 20f), Yaw = -90f, Animal = "Hen" }
			};
			List<FarmPens.Pen> read = FarmPens.Read(FarmPens.Write(pens));
			Assert.Equal(2, read.Count);
			for (int i = 0; i < pens.Count; i++)
			{
				Assert.Equal(pens[i].Center, read[i].Center);
				Assert.Equal(pens[i].Yaw, read[i].Yaw);
				Assert.Equal(pens[i].Animal, read[i].Animal);
				Assert.Equal(pens[i].AgainstWall, read[i].AgainstWall);
			}
			Assert.Empty(FarmPens.Read(null));
		}

		/// <summary>
		/// Checks that a farm takes in more ground for a big animal's pen than a small one's
		/// </summary>
		[Fact]
		public void BigPensTakeMoreGround()
		{
			float big = FarmPens.ExtraArea(new List<Livestock.Animal> { Livestock.Find("Lox") });
			float small = FarmPens.ExtraArea(new List<Livestock.Animal> { Livestock.Find("Boar") });
			Assert.True(big > small);
			Assert.True(small > 0f);
		}

		/// <summary>
		/// Checks that a spot inside a pen's fence has its fenced-in rays reach past the pen's diagonal - 12x12 meters for
		/// lox, 8x8 for hens - so they reach the fence from anywhere in it
		/// </summary>
		/// <param name="animal">The pen's animal</param>
		[Theory]
		[InlineData("Lox")]
		[InlineData("Hen")]
		public void EnclosureReachSpansThePen(string animal)
		{
			FarmPens.Pen pen = new FarmPens.Pen { Center = new Vector3(10f, 30f, -20f), Yaw = 0f, Animal = animal };
			Vector2 half = FarmPens.Half(animal);
			float diagonal = 2f * half.magnitude;
			float middle = FarmPens.EnclosureReach(pen, pen.Center);
			float corner = FarmPens.EnclosureReach(pen, pen.Center + new Vector3(half.x - 0.1f, 0f, -half.y + 0.1f));
			Assert.True(middle > diagonal);
			Assert.Equal(middle, corner);
		}

		/// <summary>
		/// Checks that a spot outside a pen's fence, or well above or below its floor, isn't in the pen, so it keeps the
		/// usual reach
		/// </summary>
		/// <param name="x">How far across the pen the spot is from its middle, in meters</param>
		/// <param name="y">How far above its middle</param>
		/// <param name="z">How far along it</param>
		[Theory]
		[InlineData(6.5f, 0f, 0f)]
		[InlineData(0f, 0f, -6.5f)]
		[InlineData(0f, 2.5f, 0f)]
		[InlineData(0f, -2.5f, 0f)]
		public void EnclosureReachLeavesOutSpotsOutOfThePen(float x, float y, float z)
		{
			FarmPens.Pen pen = new FarmPens.Pen { Center = new Vector3(10f, 30f, -20f), Yaw = 0f, Animal = "Lox" };
			Assert.Equal(0f, FarmPens.EnclosureReach(pen, pen.Center + new Vector3(x, y, z)));
		}

		/// <summary>
		/// Checks that the pieces of a hen pen's fence - on its sides, its ends and its corners, and a stone wall stacked
		/// over the line - are on its fence, while a spot inside it, past it, or well below or above it isn't
		/// </summary>
		/// <param name="x">How far across the pen the spot is from its middle, in meters</param>
		/// <param name="y">How far above its middle</param>
		/// <param name="z">How far along it</param>
		/// <param name="expected">Whether it's on the fence</param>
		[Theory]
		[InlineData(4f, 0f, 1f, true)]
		[InlineData(-4.1f, 0f, -3f, true)]
		[InlineData(2f, 0f, 4f, true)]
		[InlineData(4f, 0f, -4f, true)]
		[InlineData(-4f, 1.5f, 0f, true)]
		[InlineData(0f, 0f, 0f, false)]
		[InlineData(3f, 0f, 2f, false)]
		[InlineData(5f, 0f, 0f, false)]
		[InlineData(4f, 0f, 5f, false)]
		[InlineData(4f, -1f, 0f, false)]
		[InlineData(4f, 3f, 0f, false)]
		public void OnFenceFindsThePensFence(float x, float y, float z, bool expected)
		{
			FarmPens.Pen pen = new FarmPens.Pen { Center = new Vector3(10f, 30f, -20f), Yaw = 0f, Animal = "Hen" };
			Assert.Equal(expected, FarmPens.OnFence(pen, pen.Center + new Vector3(x, y, z)));
		}

		/// <summary>
		/// Checks that a turned pen's fence turns with it - a point on its turned side is on it, while the same distance
		/// out along the world's axis isn't
		/// </summary>
		[Fact]
		public void OnFenceFollowsThePensTurn()
		{
			FarmPens.Pen pen = new FarmPens.Pen { Center = Vector3.zero, Yaw = 30f, Animal = "Lox" };
			Assert.True(FarmPens.OnFence(pen, FarmPens.ToWorld(pen, new Vector2(6f, 2f))));
			Assert.False(FarmPens.OnFence(pen, new Vector3(6f, 0f, 2f)));
		}

		/// <summary>
		/// Checks that an animal as wide as the game's wanders its own pen with its whole body inside the fence, clear of
		/// the gate's doorway, and still has a few meters to wander
		/// </summary>
		/// <param name="animal">The animal's prefab name</param>
		/// <param name="radius">Its collider's radius, in meters</param>
		[Theory]
		[InlineData("Boar", 0.5f)]
		[InlineData("Deer", 0.8f)]
		[InlineData("Wolf", 0.65f)]
		[InlineData("Lox", 1.5f)]
		[InlineData("Hen", 0.34f)]
		[InlineData("Hare", 0.47f)]
		[InlineData("Asksvin", 1.08f)]
		[InlineData("Moose", 0.77f)]
		[InlineData("Seal", 0.44f)]
		public void AnimalsWanderInsideTheirPen(string animal, float radius)
		{
			Vector2 half = FarmPens.Half(animal);
			float range = FarmPens.RoamRange(half, radius);
			Assert.True(range + radius <= half.x - FarmPens.RoamMargin + 0.001f);
			Assert.True(range < half.x - 0.6f);
			Assert.True(range >= 2.5f);
		}

		/// <summary>
		/// Checks that an animal too big for a pen still wanders a little way around its middle, and that the shorter side
		/// of a pen sets how far
		/// </summary>
		[Fact]
		public void RoamRangeNeverFallsBelowTheLeast()
		{
			Assert.Equal(FarmPens.RoamLeast, FarmPens.RoamRange(new Vector2(4f, 4f), 3f));
			Assert.Equal(3f, FarmPens.RoamRange(new Vector2(6f, 4f), 0.5f), 3);
		}

		/// <summary>
		/// Checks that a pen contains what's inside its fence as it's turned, up to the slack past it, and nothing far
		/// above or below it
		/// </summary>
		[Fact]
		public void ContainsFollowsThePensTurn()
		{
			FarmPens.Pen pen = new FarmPens.Pen { Center = new Vector3(10f, 30f, -20f), Yaw = 45f, Animal = "Hen" };
			Assert.True(FarmPens.Contains(pen, FarmPens.ToWorld(pen, new Vector2(3.9f, -3.9f)), 0f));
			Assert.False(FarmPens.Contains(pen, pen.Center + new Vector3(3.9f, 0f, 3.9f), 0f));
			Assert.False(FarmPens.Contains(pen, FarmPens.ToWorld(pen, new Vector2(4.3f, 0f)), 0f));
			Assert.True(FarmPens.Contains(pen, FarmPens.ToWorld(pen, new Vector2(4.3f, 0f)), 0.5f));
			Assert.False(FarmPens.Contains(pen, FarmPens.ToWorld(pen, new Vector2(4.6f, 0f)), 0.5f));
			Assert.False(FarmPens.Contains(pen, pen.Center + Vector3.up * 3f, 0f));
		}

		/// <summary>
		/// Checks that each of a pen's spawners stands in it, so the animals it spawns are matched to it
		/// </summary>
		/// <param name="animal">The animal's prefab name</param>
		[Theory]
		[InlineData("Hen")]
		[InlineData("Lox")]
		public void PensContainTheirSpawners(string animal)
		{
			FarmPens.Pen pen = new FarmPens.Pen { Center = new Vector3(10f, 30f, -20f), Yaw = 30f, Animal = animal };
			Assert.All(FarmPens.SpawnerSpots(animal), (Vector2 spot) => Assert.True(FarmPens.Contains(pen, FarmPens.ToWorld(pen, spot), 0f)));
		}

		/// <summary>
		/// Checks that a turned pen's footprint turns with it - a spot along its turned length is in it, while the same
		/// distance along the world's axis past its corner is out
		/// </summary>
		[Fact]
		public void EnclosureReachFollowsThePensTurn()
		{
			FarmPens.Pen pen = new FarmPens.Pen { Center = Vector3.zero, Yaw = 45f, Animal = "Hen" };
			Vector3 along = FarmPens.ToWorld(pen, new Vector2(0f, 3.9f));
			Assert.True(FarmPens.EnclosureReach(pen, along) > 0f);
			Assert.Equal(0f, FarmPens.EnclosureReach(pen, new Vector3(3.9f, 0f, 3.9f)));
		}
	}
}
