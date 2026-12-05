using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's plan worked out from its designs - its pieces, the trees its designs mark, its stakes and its
	/// ground
	/// </summary>
	public class CityPlanTests
	{
		/// <summary>
		/// The city's building designs with a file now
		/// </summary>
		private static readonly string[] BuildingNames = { "Bakery", "Barracks", "Brewery", "Cookhouse", "Jarl", "Player_House", "Portal_Hub", "Shop", "Smith", "Storage_Hall", "Tavern", "Weaver" };

		/// <summary>
		/// Checks whether a design's piece is a door, by its prefab's name, since the tests have no prefabs
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>True when it is</returns>
		private static bool IsDoor(VillageBlueprints.Part part)
		{
			return(part.Prefab.Contains("door") || part.Prefab == "darkwood_gate");
		}

		/// <summary>
		/// How far apart the tests space every crop's plants, in meters
		/// </summary>
		internal const float Spacing = 1f;

		/// <summary>
		/// Works out a city from its designs, its plants a meter apart
		/// </summary>
		/// <param name="seed">The city's seed</param>
		/// <returns>The plan</returns>
		internal static CityPlan Make(int seed)
		{
			return(CityPlan.Make(Designs(), seed, IsDoor, (string crop) => Spacing));
		}

		/// <summary>
		/// Reads the city's designs and measures them the way the game does, marking the fires by their prefabs' names
		/// </summary>
		/// <returns>The designs</returns>
		internal static CityDesigns Designs()
		{
			CityDesigns designs = new CityDesigns();
			designs.Plaza = Fires(CityLayoutTests.Design("Plaza"));
			designs.Farmhouse = Fires(CityLayoutTests.Design("Farmhouse"));
			designs.Wall = Fires(CityLayoutTests.Design("Wall_Segment"));
			designs.Gate = Fires(CityLayoutTests.Design("Gate"));
			designs.Tower = Fires(CityLayoutTests.Design("Tower"));
			foreach (string name in BuildingNames)
			{
				designs.Buildings.Add(Fires(CityLayoutTests.Design(name)));
			}
			Assert.True(CityParts.MeasureWall(designs.Wall.Parts, out designs.WallPiece));
			Assert.True(CityParts.MeasureGate(designs.Gate.Parts, IsDoor, out designs.GatePiece));
			Assert.True(CityParts.MeasureTower(designs.Tower.Parts, out designs.TowerPiece));
			return(designs);
		}

		/// <summary>
		/// Marks a design's fires by their prefabs' names and takes out its ground markers, the way the game reads it
		/// </summary>
		/// <param name="design">The design</param>
		/// <returns>The design</returns>
		private static VillageBlueprints.Design Fires(VillageBlueprints.Design design)
		{
			foreach (VillageBlueprints.Part part in design.Parts)
			{
				part.IsFire = VillageBlueprints.IsFireName(part.Prefab);
			}
			CityDesigns.TakeGroundMarkers(design);
			return(design);
		}

		/// <summary>
		/// Checks that campfires and bonfires are a design's fires, set on the ground when they aren't on a floor, and
		/// that hearths, torches, sconces and braziers aren't, so they stand where the design puts them
		/// </summary>
		/// <param name="prefab">The fireplace's prefab</param>
		/// <param name="fire">Whether it's a fire</param>
		[Theory]
		[InlineData("fire_pit", true)]
		[InlineData("fire_pit_iron", true)]
		[InlineData("bonfire", true)]
		[InlineData("hearth", false)]
		[InlineData("piece_groundtorch", false)]
		[InlineData("piece_groundtorch_wood", false)]
		[InlineData("piece_walltorch", false)]
		[InlineData("piece_brazierfloor01", false)]
		[InlineData("piece_brazierceiling01", false)]
		public void FiresAreCampfires(string prefab, bool fire)
		{
			Assert.Equal(fire, VillageBlueprints.IsFireName(prefab));
		}

		/// <summary>
		/// Checks that the lowest layer of a design's 2x2 wood floors is taken out as its ground markers, setting the
		/// design on the ground at their height, even where its poles and stone walls reach below them, and that its
		/// higher floors stay, and that the 1x1 wood floors in that layer are taken out as its dirt markers
		/// </summary>
		/// <param name="name">The design's file name</param>
		/// <param name="markers">How many ground markers it has</param>
		/// <param name="dirt">How many dirt markers it has</param>
		[Theory]
		[InlineData("Bakery", 15, 0)]
		[InlineData("Jarl", 8, 0)]
		[InlineData("Plaza", 41, 260)]
		[InlineData("Portal_Hub", 16, 55)]
		[InlineData("Wall_Segment", 6, 0)]
		[InlineData("Gate", 19, 0)]
		[InlineData("Tower", 5, 0)]
		public void TakesGroundMarkers(string name, int markers, int dirt)
		{
			VillageBlueprints.Design design = CityLayoutTests.Design(name);
			int floors = design.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == CityDesigns.GroundMarker).Count;
			int smallFloors = design.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == CityDesigns.DirtMarker).Count;
			Assert.Equal(markers + dirt, CityDesigns.TakeGroundMarkers(design));
			Assert.Equal(dirt, design.DirtMarkers.Count);
			Assert.Equal(floors - markers, design.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == CityDesigns.GroundMarker).Count);
			Assert.Equal(smallFloors - dirt, design.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == CityDesigns.DirtMarker).Count);
			Assert.Equal(0, CityDesigns.TakeGroundMarkers(design));
			if (markers > 0)
			{
				Assert.All(design.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == CityDesigns.GroundMarker), (VillageBlueprints.Part part) => Assert.True(part.Position.y > 0.05f));
			}
		}

		/// <summary>
		/// Checks that the 1x1 wood floors in a design's ground marker layer are taken out as dirt markers and the higher
		/// ones stay, and that once laid out turned, the squares they mark are painted dirt where they land and nowhere
		/// else
		/// </summary>
		[Fact]
		public void TakesDirtMarkers()
		{
			VillageBlueprints.Design design = new VillageBlueprints.Design { Name = "Test" };
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.GroundMarker, Position = new Vector3(0f, 1f, 0f), Rotation = Quaternion.identity });
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.DirtMarker, Position = new Vector3(1.5f, 1f, 0.5f), Rotation = Quaternion.identity });
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.DirtMarker, Position = new Vector3(2.5f, 1.02f, 0.5f), Rotation = Quaternion.identity });
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.DirtMarker, Position = new Vector3(0f, 3f, 0f), Rotation = Quaternion.identity });
			Assert.Equal(3, CityDesigns.TakeGroundMarkers(design));
			Assert.Equal(2, design.DirtMarkers.Count);
			VillageBlueprints.Part upper = Assert.Single(design.Parts);
			Assert.Equal(2f, upper.Position.y, 3);
			Assert.All(design.DirtMarkers, (VillageBlueprints.Part part) => Assert.True(Mathf.Abs(part.Position.y) < 0.05f));
			CityPlan plan = new CityPlan();
			plan.AddDesign(design, new Vector2(10f, 20f), 90f, 0f, -1, null);
			Assert.Equal(2, plan.DirtSquares.Count);
			// Turned 90 degrees, the design's east is the city's south
			Assert.True(plan.OnDirtSquare(new Vector2(10.5f, 18.5f)));
			Assert.True(plan.OnDirtSquare(new Vector2(10.9f, 17.1f)));
			Assert.True(plan.OnDirtSquare(new Vector2(10.5f, 17.5f)));
			Assert.False(plan.OnDirtSquare(new Vector2(10.5f, 16.8f)));
			Assert.False(plan.OnDirtSquare(new Vector2(11.2f, 18.5f)));
			Assert.False(plan.OnDirtSquare(new Vector2(10f, 20f)));
		}

		/// <summary>
		/// Checks that a design's tree markers are found - the plaza's three Birch signs and the poles under them - and
		/// that neither is built
		/// </summary>
		[Fact]
		public void FindsTreeMarkers()
		{
			VillageBlueprints.Design plaza = CityLayoutTests.Design("Plaza");
			HashSet<VillageBlueprints.Part> markers = CityPlan.TreeMarkers(plaza.Parts, out List<KeyValuePair<VillageBlueprints.Part, string>> trees);
			Assert.Equal(3, trees.Count);
			Assert.All(trees, (KeyValuePair<VillageBlueprints.Part, string> tree) => Assert.Equal("Birch", tree.Value));
			Assert.Equal(6, markers.Count);
			Assert.All(trees, (KeyValuePair<VillageBlueprints.Part, string> tree) => Assert.StartsWith(CityPlan.PolePrefab, tree.Key.Prefab));
		}

		/// <summary>
		/// Checks that the pieces shared where wall pieces, gates and towers meet are built once, and every other piece
		/// of theirs is
		/// </summary>
		[Theory]
		[InlineData(1)]
		[InlineData(7)]
		[InlineData(42)]
		public void BuildsSharedPiecesOnce(int seed)
		{
			CityPlan plan = Make(seed);
			Dictionary<string, List<CityPlan.Item>> seen = new Dictionary<string, List<CityPlan.Item>>();
			foreach (CityPlan.Item item in plan.Items)
			{
				if (item.Kind != CityPlan.ItemKind.Piece || item.Building >= 0)
				{
					continue;
				}
				Assert.True(CityPlan.Share(seen, item.Part, item.Position, item.Rotation), item.Part.Prefab + " at " + item.Position + " is built twice");
			}
		}

		/// <summary>
		/// Checks the city's ground - within the reach its site is picked for, each of its areas loading around one of
		/// its load points, level inside the moat, dug down in it and back to the world's own past the bank
		/// </summary>
		[Theory]
		[InlineData(1)]
		[InlineData(7)]
		[InlineData(42)]
		public void ShapesGround(int seed)
		{
			CityPlan plan = Make(seed);
			AssertLoads(plan);
			float reach = Mathf.Max(-plan.Site.Min.x, plan.Site.Max.x, -plan.Site.Min.y, plan.Site.Max.y);
			Assert.True(reach <= CitySites.SiteReach, "the site reaches " + reach);
			float walled = Mathf.Max(-plan.Walls.Line.Min.x, plan.Walls.Line.Max.x, -plan.Walls.Line.Min.y, plan.Walls.Line.Max.y);
			Assert.True(walled <= CitySites.WalledReach, "the walls reach " + walled);
			Assert.Equal(0f, plan.GroundAt(Vector2.zero, 5f));
			Vector2 moat = new Vector2(plan.Walls.Line.Max.x + (plan.MoatFrom + plan.MoatTo) / 2f, 0f);
			Assert.Equal(-CityPlan.MoatDepth, plan.GroundAt(moat, 5f));
			Assert.Equal(5f, plan.GroundAt(plan.Site.Max + Vector2.one, 5f));
		}

		/// <summary>
		/// The least distance each way from a point that the ground loads around it - the zones within two of the
		/// point's own, in meters
		/// </summary>
		internal const float LoadReach = 128f;

		/// <summary>
		/// Asserts that every area of a city's ground loads around one of its load points, and that every load point but
		/// the city's middle is within LoadReach of the middle, so a player there reaches them
		/// </summary>
		/// <param name="plan">The city's plan</param>
		internal static void AssertLoads(CityPlan plan)
		{
			List<Vector2> points = plan.LoadPoints();
			foreach (Vector2 point in points)
			{
				Assert.True(Mathf.Max(Mathf.Abs(point.x), Mathf.Abs(point.y)) <= LoadReach, "the load point " + point + " is out of reach of the city's middle");
			}
			foreach (CityLayout.Box area in plan.Areas)
			{
				Assert.True(points.Exists((Vector2 point) => area.Min.x >= point.x - LoadReach && area.Max.x <= point.x + LoadReach && area.Min.y >= point.y - LoadReach && area.Max.y <= point.y + LoadReach), "the area " + area.Min + " to " + area.Max + " loads around none of the load points");
			}
		}

		/// <summary>
		/// Checks that the stakes stand along the strip outside the walls, never in front of a gate, and that the plaza's
		/// bonfire is found as the city's fire
		/// </summary>
		[Theory]
		[InlineData(1)]
		[InlineData(42)]
		public void SetsStakesAndFire(int seed)
		{
			CityPlan plan = Make(seed);
			List<CityPlan.Item> stakes = plan.Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Stake);
			Assert.NotEmpty(stakes);
			foreach (CityPlan.Item stake in stakes)
			{
				Vector2 spot = new Vector2(stake.Position.x, stake.Position.z);
				Assert.False(plan.Walls.Line.Grow(plan.StakesFrom - 0.01f).Contains(spot));
				Assert.True(plan.Walls.Line.Grow(plan.MoatFrom + 0.01f).Contains(spot));
				foreach (Vector2 gate in plan.Walls.Gates)
				{
					Assert.True(Vector2.Distance(spot, gate) > CityPlan.StakeGateClear - 0.01f || Mathf.Abs(Vector2.Dot(spot - gate, CityWalls.AxisOf(0))) + Mathf.Abs(Vector2.Dot(spot - gate, CityWalls.AxisOf(1))) > CityPlan.StakeGateClear);
				}
			}
			Assert.True(plan.Fire.sqrMagnitude > 0f || plan.Items.Exists((CityPlan.Item item) => item.Part != null && item.Part.IsFire && item.Building < 0));
		}

		/// <summary>
		/// Checks that the build order puts every piece after those lower down
		/// </summary>
		[Fact]
		public void BuildsLowestFirst()
		{
			CityPlan plan = Make(3);
			List<int> order = CityBuilder.BuildOrder(plan);
			Assert.Equal(plan.Items.Count, order.Count);
			for (int i = 1; i < order.Count; i++)
			{
				Assert.True(plan.Items[order[i - 1]].Position.y <= plan.Items[order[i]].Position.y);
			}
		}

		/// <summary>
		/// Checks that the hub's four portals are found in the plan, one for each biome they lead to, inside the hub
		/// </summary>
		[Fact]
		public void FindsHubPortals()
		{
			CityPlan plan = Make(11);
			List<Vector3> spots = CityHub.PortalSpots(plan);
			Assert.Equal(CityHub.Biomes.Length, spots.Count);
			CityPlan.Building hub = plan.Buildings.Find((CityPlan.Building building) => building.Design.File.Contains(CityHub.HubDesign));
			foreach (Vector3 spot in spots)
			{
				Assert.True(hub.Placed.Box.Contains(new Vector2(spot.x, spot.z)));
			}
		}

		/// <summary>
		/// Checks that each building's chests are given what they start with in the order they stand, bottom up, and
		/// that the chests of a design with no roles, and those past its roles, start empty
		/// </summary>
		/// <param name="name">The design's file name</param>
		/// <param name="stocked">How many of its chests start with something</param>
		/// <param name="first">What its first chest that starts with something starts with</param>
		[Theory]
		[InlineData("Bakery", 6, "Cloudberry")]
		[InlineData("Cookhouse", 6, "Onion")]
		[InlineData("Farmhouse", 8, "Onion")]
		[InlineData("Storage_Hall", 6, "Wood")]
		[InlineData("Jarl", 1, "HelmetMidsummerCrown")]
		[InlineData("Barracks", 3, "ArrowNeedle")]
		[InlineData("Brewery", 5, "Honey")]
		[InlineData("Shop", 2, "Coins")]
		[InlineData("Smith", 4, "Copper")]
		[InlineData("Tavern", 2, "Bread")]
		[InlineData("Weaver", 4, "LinenThread")]
		[InlineData("Player_House", 0, "")]
		[InlineData("Plaza", 0, "")]
		public void StocksChests(string name, int stocked, string first)
		{
			VillageBlueprints.Design design = CityLayoutTests.Design(name);
			Dictionary<VillageBlueprints.Part, CityStock.Chest> chests = CityStock.ChestsOf(design);
			Assert.Equal(stocked, new List<CityStock.Chest>(chests.Values).FindAll((CityStock.Chest chest) => chest.Entries.Count > 0).Count);
			Assert.All(chests.Values, (CityStock.Chest chest) => Assert.StartsWith(name, chest.Label));
			if (stocked == 0)
			{
				return;
			}
			List<VillageBlueprints.Part> parts = design.Parts.FindAll(CityStock.IsChest);
			parts.Sort(CityStock.Compare);
			Assert.Equal(first, chests[parts.Find((VillageBlueprints.Part part) => chests[part].Entries.Count > 0)].Entries[0].Item);
			for (int i = 1; i < parts.Count; i++)
			{
				Assert.True(parts[i - 1].Position.y <= parts[i].Position.y + 0.1f);
			}
		}

		/// <summary>
		/// Checks that the Shop's 2 coin chests, and no other chest, are the city's treasury
		/// </summary>
		[Fact]
		public void KeepsTreasuryInShop()
		{
			foreach (string name in BuildingNames)
			{
				List<CityStock.Chest> chests = new List<CityStock.Chest>(CityStock.ChestsOf(CityLayoutTests.Design(name)).Values);
				List<CityStock.Chest> treasury = chests.FindAll((CityStock.Chest chest) => chest.Treasury);
				Assert.Equal(((name == "Shop") ? 2 : 0), treasury.Count);
				Assert.All(treasury, (CityStock.Chest chest) => Assert.True(chest.Entries.Count == 0 || chest.Entries[0].Item == "Coins"));
			}
		}

		/// <summary>
		/// Checks where a city's viking may sleep - its home, or a tavern when its home is full, but never another's
		/// house or the Player House, even as its home - and that only the barracks' beds are shared
		/// </summary>
		/// <param name="design">The design of the building the bed is in, or null for none</param>
		/// <param name="inHome">Whether the bed is in the viking's home</param>
		/// <param name="may">Whether it may sleep there</param>
		/// <param name="shared">Whether the bed is shared</param>
		[Theory]
		[InlineData("Barracks", true, true, true)]
		[InlineData("Barracks", false, false, true)]
		[InlineData("Tavern", false, true, false)]
		[InlineData("Tavern_2", true, true, false)]
		[InlineData("Bakery", true, true, false)]
		[InlineData("Bakery", false, false, false)]
		[InlineData("Player_House", false, false, false)]
		[InlineData("Player_House", true, false, false)]
		[InlineData(null, false, false, false)]
		public void PicksBeds(string design, bool inHome, bool may, bool shared)
		{
			Assert.Equal(may, CityHomes.MaySleepIn(design, inHome));
			Assert.Equal(shared, CityHomes.SharedBed(design));
		}

		/// <summary>
		/// Checks that each profession calls the building of its blueprint home - PC vikings the barracks, NPC vikings
		/// a tavern - and that every home but the barracks and taverns has a blueprint
		/// </summary>
		[Fact]
		public void HomesHaveBlueprints()
		{
			Assert.Equal("Barracks", CityHomes.DesignFor(CityProfessions.Profession.Hunter, false));
			Assert.Equal("Tavern", CityHomes.DesignFor(CityProfessions.Profession.Farmer, true));
			foreach (CityProfessions.Profession profession in System.Enum.GetValues(typeof(CityProfessions.Profession)))
			{
				string design = CityHomes.DesignFor(profession, true);
				Assert.Contains(design, BuildingNames);
			}
		}

		/// <summary>
		/// Checks that the plan's chests carry what they start with, once for each building that has them
		/// </summary>
		[Fact]
		public void PlansChestStock()
		{
			CityPlan plan = Make(5);
			int bakery = plan.Items.FindAll((CityPlan.Item item) => item.Stock != null && item.Stock.Entries.Exists((CityStock.Entry entry) => entry.Item == "Cloudberry")).Count;
			Assert.Equal(1, bakery);
			int farmTools = plan.Items.FindAll((CityPlan.Item item) => item.Stock != null && item.Stock.Entries.Exists((CityStock.Entry entry) => entry.Item == "Scythe")).Count;
			Assert.Equal(plan.Farms.Count, farmTools);
		}

		/// <summary>
		/// Checks that each new city gets a color scheme no other has until all are taken, and that only banners are
		/// swapped for the scheme's, and not by a scheme with none
		/// </summary>
		[Fact]
		public void PicksColors()
		{
			System.Func<int, int> pick = CityLayoutTests.Seeded(5);
			List<int> taken = new List<int>();
			for (int i = 0; i < CityColors.Schemes.Length; i++)
			{
				int color = CityColors.Pick(taken, pick);
				Assert.DoesNotContain(color, taken);
				taken.Add(color);
			}
			int again = CityColors.Pick(taken, pick);
			Assert.InRange(again, 0, CityColors.Schemes.Length - 1);
			CityColors.Scheme red = CityColors.Schemes[0];
			Assert.Equal(red.Banner, CityColors.BannerFor("piece_banner09", red));
			Assert.Equal("guard_stone", CityColors.BannerFor("guard_stone", red));
			CityColors.Scheme green = System.Array.Find(CityColors.Schemes, (CityColors.Scheme scheme) => scheme.Name == "green");
			Assert.Equal("piece_banner09", CityColors.BannerFor("piece_banner09", green));
		}

		/// <summary>
		/// Checks that a city's NPC vikings besides its Jarl come spread through the rest, as many as wanted
		/// </summary>
		[Theory]
		[InlineData(13)]
		[InlineData(5)]
		public void SpreadsNPCs(int wanted)
		{
			int npcs = 0;
			int longestRun = 0;
			int run = 0;
			int total = CityBuilder.Population - 1;
			for (int vikings = 0; vikings < total; vikings++)
			{
				if (CityFolk.NextIsNPC(vikings, npcs, wanted, total))
				{
					npcs++;
					run = 0;
				}
				else
				{
					run++;
					longestRun = Mathf.Max(longestRun, run);
				}
			}
			Assert.Equal(wanted, npcs);
			Assert.True(longestRun <= total / wanted + 1);
		}
	}
}
