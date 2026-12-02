using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the barrels outside a village's houses - which villages have them, what one takes to build back, how many
	/// purchases buy the hoops, how a cluster is laid out, and which sides of a house it can stand by - and the quests
	/// that buy the hoops and the coins for them
	/// </summary>
	public class VillageBarrelsTests
	{
		/// <summary>
		/// Checks that villages from the Black Forest on have barrels, and the Meadows' don't
		/// </summary>
		[Fact]
		public void BarrelsFromTheBlackForestOn()
		{
			Assert.False(VillageBarrels.GetsBarrels(ResourceBook.Meadows));
			Assert.True(VillageBarrels.GetsBarrels(ResourceBook.BlackForest));
			Assert.True(VillageBarrels.GetsBarrels(ResourceBook.DeepNorth));
		}

		/// <summary>
		/// Checks that a barrel takes a barrel hoop to build back, and any other piece nothing besides its wood
		/// </summary>
		[Fact]
		public void BarrelTakesAHoopToBuildBack()
		{
			List<KeyValuePair<string, int>> needs = VillageBarrels.RebuildNeeds(VillageBarrels.BarrelPrefab.GetStableHashCode());
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(ResourceBook.BarrelHoops, 1) }, needs);
			Assert.Empty(VillageBarrels.RebuildNeeds("wood_wall".GetStableHashCode()));
			Assert.False(VillageBarrels.IsBarrel("piece_chest_wood".GetStableHashCode()));
		}

		/// <summary>
		/// Checks that every item a piece takes to build back besides its wood counts as one, so the vikings keep it
		/// rather than carry it out, and that other items and none don't
		/// </summary>
		[Fact]
		public void RebuildNeedsAreKept()
		{
			foreach (KeyValuePair<string, int> need in VillageBarrels.RebuildNeeds(VillageBarrels.BarrelPrefab.GetStableHashCode()))
			{
				Assert.True(VillageBarrels.IsRebuildNeed(need.Key), need.Key + " isn't kept to build back");
			}
			Assert.False(VillageBarrels.IsRebuildNeed("Resin"));
			Assert.False(VillageBarrels.IsRebuildNeed(null));
		}

		/// <summary>
		/// Checks that enough purchases are made for the hoops wanted, each bringing a stack
		/// </summary>
		[Theory]
		[InlineData(0, 3, 0)]
		[InlineData(1, 3, 1)]
		[InlineData(3, 3, 1)]
		[InlineData(4, 3, 2)]
		[InlineData(2, 0, 2)]
		public void BuysEnoughForTheHoops(int hoops, int stack, int expected)
		{
			Assert.Equal(expected, VillageBarrels.PurchasesFor(hoops, stack));
		}

		/// <summary>
		/// Checks that two barrels stand side by side against the wall, three with the third in front between them, every
		/// barrel as far from its neighbor as two barrels' middles are apart, and none of them overlapping
		/// </summary>
		[Fact]
		public void ClustersStandTogetherAgainstTheWall()
		{
			List<Vector2> two = VillageBarrels.ClusterOffsets(2, 1f);
			Assert.Equal(2, two.Count);
			Assert.Equal(1f, Vector2.Distance(two[0], two[1]), 3);
			Assert.All(two, (Vector2 offset) => Assert.Equal(0f, offset.y, 3));
			List<Vector2> three = VillageBarrels.ClusterOffsets(3, 1f);
			Assert.Equal(3, three.Count);
			Assert.Equal(0f, three[0].y, 3);
			Assert.Equal(0f, three[1].y, 3);
			Assert.True(three[2].y > 0f, "the third barrel stands against the wall rather than in front");
			for (int i = 0; i < three.Count; i++)
			{
				for (int j = i + 1; j < three.Count; j++)
				{
					Assert.InRange(Vector2.Distance(three[i], three[j]), 0.999f, 1.001f);
				}
			}
		}

		/// <summary>
		/// Checks that a point is on the side of a house it's farthest past, by the house's width and depth
		/// </summary>
		[Fact]
		public void PointIsOnTheSideItsPast()
		{
			Vector2 half = new Vector2(4f, 2f);
			Assert.Equal(0, VillageBarrels.SideOf(new Vector2(4.5f, 1f), half));
			Assert.Equal(1, VillageBarrels.SideOf(new Vector2(-4.5f, -1f), half));
			Assert.Equal(2, VillageBarrels.SideOf(new Vector2(3f, 2.5f), half));
			Assert.Equal(3, VillageBarrels.SideOf(new Vector2(0f, -2.2f), half));
			for (int side = 0; side < 4; side++)
			{
				Vector2 normal = VillageBarrels.SideNormal(side);
				Assert.Equal(side, VillageBarrels.SideOf(new Vector2(normal.x * (half.x + 1f), normal.y * (half.y + 1f)), half));
			}
		}

		/// <summary>
		/// Checks that a cluster never stands by a side with a door, or the side a cart is beside
		/// </summary>
		[Fact]
		public void NoClusterByADoorOrTheCart()
		{
			Vector2 half = new Vector2(4f, 3f);
			List<int> sides = VillageBarrels.OpenSides(half, new List<Vector2> { new Vector2(4f, 0.5f) }, new Vector2(0.5f, -5f));
			Assert.Equal(new List<int> { 1, 2 }, sides);
			Assert.Equal(new List<int> { 0, 1, 2, 3 }, VillageBarrels.OpenSides(half, new List<Vector2>(), null));
			Assert.Equal(new List<int> { 0, 1, 3 }, VillageBarrels.OpenSides(half, new List<Vector2> { new Vector2(0f, 3f), new Vector2(-1f, 3.2f) }, null));
		}

		/// <summary>
		/// Checks that a point seen from a house's middle as it's turned comes back to where it started, however the house
		/// is turned
		/// </summary>
		[Theory]
		[InlineData(0f)]
		[InlineData(37f)]
		[InlineData(90f)]
		[InlineData(-145f)]
		public void HouseWorldUndoesHouseLocal(float yaw)
		{
			VillagePaths.House house = new VillagePaths.House { Center = new Vector3(10f, 5f, -3f), HalfSize = 4f, Half = new Vector2(4f, 3f), Yaw = yaw };
			Vector2 local = new Vector2(5.2f, -1.4f);
			Vector3 world = VillageBarrels.HouseWorld(house, local);
			Vector2 back = Village.HouseLocal(house, world);
			Assert.Equal(local.x, back.x, 3);
			Assert.Equal(local.y, back.y, 3);
			Assert.Equal(house.Center.y, world.y, 3);
		}

		/// <summary>
		/// Checks that Haldor's barrel hoops are bought from the Black Forest on, like his other wares
		/// </summary>
		[Fact]
		public void HoopsAreBoughtFromHaldor()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			Assert.Equal(ResourceBook.BarrelHoops, ResourceBook.Bought(QuestKind.BuyBarrelHoops));
			Assert.Equal(QuestKind.BuyBarrelHoops, ResourceBook.PurchaseOf(ResourceBook.BarrelHoops));
			Assert.Equal(ResourceBook.BarrelHoops, ResourceBook.BoughtItem(QuestKind.BuyBarrelHoops));
			Assert.False(ResourceBook.BuysPockets(QuestKind.BuyBarrelHoops));
			Assert.Equal(ResourceBook.BlackForest, book.RuleOf(QuestKind.BuyBarrelHoops).MinBiome);
			Assert.Contains(book.SourcesOf(ResourceBook.BarrelHoops), (ResourceSource source) => source.Quest == QuestKind.BuyBarrelHoops && source.MinBiome == ResourceBook.BlackForest);
			Assert.True(NPCQuests.Allows(QuestKind.BuyBarrelHoops));
			Assert.True(NPCQuests.Buys(QuestKind.BuyBarrelHoops));
		}

		/// <summary>
		/// Checks that every quest a village goes on for coins brings them home, from no easier a biome than the quest
		/// itself, the one bringing the most first
		/// </summary>
		[Fact]
		public void EveryCoinQuestBringsCoins()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			Assert.Equal(QuestKind.RaidFrostCaves, ResourceBook.CoinQuests[0]);
			foreach (QuestKind kind in ResourceBook.CoinQuests)
			{
				ResourceSource source = book.SourcesOf(ResourceBook.Coins).Find((ResourceSource candidate) => candidate.Quest == kind);
				Assert.True(source != null, kind + " brings no coins");
				Assert.Equal(book.RuleOf(kind).MinBiome, source.MinBiome);
			}
		}
	}
}
