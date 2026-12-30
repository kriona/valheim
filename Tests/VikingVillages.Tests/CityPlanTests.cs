using System.Collections.Generic;
using System.Linq;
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
		private static readonly string[] BuildingNames = { "Bakery", "Barracks", "Brewery", "Cookhouse", "Jarl", "Player_House", "Portal_Hub", "Shop", "Smithy", "Storage_Hall", "Tavern", "Weaver" };

		/// <summary>
		/// Checks whether a design's piece is a door, by its prefab's name, since the tests have no prefabs
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>True when it is</returns>
		internal static bool IsDoor(VillageBlueprints.Part part)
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
		/// <param name="gateRatings">Each side's rating for a gate (see CityGateSides), or null to rate them all open, for
		/// 4 gates</param>
		/// <returns>The plan</returns>
		internal static CityPlan Make(int seed, int[] gateRatings = null)
		{
			return(CityPlan.Make(Designs(), seed, IsDoor, (string crop) => Spacing, gateRatings));
		}

		/// <summary>
		/// Ratings for a city with 3 gates - every side open but the west, which is too steep, so its walls have a side
		/// with no gate, farm or landing, where the bank past the moat runs back to the world's ground
		/// </summary>
		internal static readonly int[] ThreeGates = { CityGateSides.Open, CityGateSides.Open, CityGateSides.Open, CityGateSides.Steeper };

		/// <summary>
		/// Reads the city's designs and measures them the way the game does, marking the fires by their prefabs' names
		/// </summary>
		/// <returns>The designs</returns>
		internal static CityDesigns Designs()
		{
			CityDesigns designs = new CityDesigns();
			designs.Plaza = Fires(CityLayoutTests.Design("Plaza"));
			designs.Farmhouse = Fires(CityLayoutTests.Design("Farmhouse"));
			designs.Apiary = Fires(CityLayoutTests.Design("Apiary"));
			designs.Wall = Fires(CityLayoutTests.Design("Wall_Segment"));
			designs.Gate = Fires(CityLayoutTests.Design("Gate"));
			designs.Tower = Fires(CityLayoutTests.Design("Tower"));
			designs.Stairs = Fires(CityLayoutTests.Design("Wall_Stairs"));
			foreach (string name in BuildingNames)
			{
				designs.Buildings.Add(Fires(CityLayoutTests.Design(name)));
			}
			Assert.True(CityParts.MeasureWall(designs.Wall.Parts, out designs.WallPiece));
			Assert.True(CityParts.MeasureGate(designs.Gate.Parts, IsDoor, out designs.GatePiece));
			Assert.True(CityParts.MeasureTower(designs.Tower.Parts, out designs.TowerPiece));
			Assert.True(CityParts.MeasureStairs(designs.Stairs.Parts, out designs.StairsPiece));
			return(designs);
		}

		/// <summary>
		/// Marks a design's fires by their prefabs' names, takes out its ground markers and stands its lanterns on the
		/// ground, the way the game reads it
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
			CityDesigns.StandLanterns(design);
			return(design);
		}

		/// <summary>
		/// Makes a design part
		/// </summary>
		/// <param name="prefab">Its prefab</param>
		/// <param name="position">Where it stands</param>
		/// <param name="yaw">How far it's turned about the vertical, 0 or 90 degrees</param>
		/// <returns>The part</returns>
		private static VillageBlueprints.Part Part(string prefab, Vector3 position, float yaw)
		{
			Quaternion rotation = ((yaw == 0f) ? Quaternion.identity : new Quaternion(0f, 0.7071068f, 0f, 0.7071068f));
			return(new VillageBlueprints.Part { Prefab = prefab, Position = position, Rotation = rotation });
		}

		/// <summary>
		/// Checks that a Dvergr pole lantern floating over the ground or sunk into it is stood on the ground, one over a
		/// stone fence on its top, turned or not, and one far above both, on something else, is left where it is
		/// </summary>
		[Fact]
		public void StandsLanternsOnTheGround()
		{
			float foot = -CityDesigns.PoleLanternFoot.y;
			VillageBlueprints.Design design = new VillageBlueprints.Design { Name = "Test" };
			VillageBlueprints.Part floating = Part(CityColors.PoleLanternPrefab, new Vector3(0f, foot + 0.4f, 0f), 0f);
			VillageBlueprints.Part sunk = Part(CityColors.PoleLanternPrefab, new Vector3(10f, foot - 0.3f, 0f), 90f);
			VillageBlueprints.Part fenced = Part(CityColors.PoleLanternPrefab, new Vector3(20.2f, foot + 0.6f, 0.8f), 0f);
			VillageBlueprints.Part turned = Part(CityColors.PoleLanternPrefab, new Vector3(30f, foot + 1.3f, 0.6f), 90f);
			VillageBlueprints.Part high = Part(CityColors.PoleLanternPrefab, new Vector3(40f, foot + 3f, 0f), 0f);
			design.Parts.AddRange(new[] { floating, sunk, fenced, turned, high });
			design.Parts.Add(Part(CityDesigns.StoneFence, new Vector3(20f, 0f, 0.5f), 0f));
			design.Parts.Add(Part(CityDesigns.StoneFence, new Vector3(30f, 0f, 0f), 90f));
			Assert.Equal(4, CityDesigns.StandLanterns(design));
			Assert.Equal(foot - CityDesigns.StandSink, floating.Position.y, 3);
			Assert.Equal(foot - CityDesigns.StandSink, sunk.Position.y, 3);
			Assert.Equal(foot + CityDesigns.StoneFenceTop - CityDesigns.StandSink, fenced.Position.y, 3);
			Assert.Equal(foot + CityDesigns.StoneFenceTop - CityDesigns.StandSink, turned.Position.y, 3);
			Assert.Equal(foot + 3f, high.Position.y, 3);
			Assert.Equal(0, CityDesigns.StandLanterns(design));
		}

		/// <summary>
		/// Checks that every Dvergr pole lantern in the city's designs stands on the ground or a stone fence's top once
		/// they're read
		/// </summary>
		[Fact]
		public void StandsEveryDesignsLanternsOnTheGround()
		{
			CityDesigns designs = Designs();
			List<VillageBlueprints.Design> all = new List<VillageBlueprints.Design>(designs.Buildings) { designs.Plaza, designs.Farmhouse, designs.Apiary, designs.Wall, designs.Gate, designs.Tower, designs.Stairs };
			int lanterns = 0;
			foreach (VillageBlueprints.Design design in all)
			{
				foreach (VillageBlueprints.Part part in design.Parts)
				{
					if (part.Prefab != CityColors.PoleLanternPrefab)
					{
						continue;
					}
					lanterns++;
					float foot = (part.Position + part.Rotation * CityDesigns.PoleLanternFoot).y + CityDesigns.StandSink;
					bool ground = Mathf.Abs(foot) < 0.01f;
					bool fence = Mathf.Abs(foot - CityDesigns.StoneFenceTop) < 0.01f;
					Assert.True(ground || fence, design.Name + "'s lantern at " + part.Position + " has its foot at " + foot);
				}
			}
			Assert.True(lanterns > 0);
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
		/// higher floors stay, and that the 1x1 wood floors in that layer are taken out as its dirt markers, or with the
		/// grausten floors under them as its paved markers
		/// </summary>
		/// <param name="name">The design's file name</param>
		/// <param name="markers">How many ground markers it has</param>
		/// <param name="dirt">How many dirt markers it has</param>
		/// <param name="paved">How many paved markers it has, each a dirt marker and the grausten floor under it</param>
		[Theory]
		[InlineData("Bakery", 14, 0, 0)]
		[InlineData("Jarl", 15, 0, 0)]
		[InlineData("Plaza", 41, 260, 0)]
		[InlineData("Portal_Hub", 16, 55, 0)]
		[InlineData("Wall_Segment", 6, 0, 0)]
		[InlineData("Gate", 6, 8, 0)]
		[InlineData("Tower", 2, 0, 20)]
		[InlineData("Wall_Stairs", 5, 2, 4)]
		public void TakesGroundMarkers(string name, int markers, int dirt, int paved)
		{
			VillageBlueprints.Design design = CityLayoutTests.Design(name);
			int floors = design.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == CityDesigns.GroundMarker).Count;
			int smallFloors = design.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == CityDesigns.DirtMarker).Count;
			Assert.Equal(markers + dirt + paved * 2, CityDesigns.TakeGroundMarkers(design));
			Assert.Equal(dirt, design.DirtMarkers.Count);
			Assert.Equal(paved, design.PavedMarkers.Count);
			Assert.Equal(floors - markers, design.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == CityDesigns.GroundMarker).Count);
			Assert.Equal(smallFloors - dirt - paved, design.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == CityDesigns.DirtMarker).Count);
			Assert.Equal(0, CityDesigns.TakeGroundMarkers(design));
			if (markers > 0)
			{
				Assert.All(design.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == CityDesigns.GroundMarker), (VillageBlueprints.Part part) => Assert.True(part.Position.y > 0.05f));
			}
		}

		/// <summary>
		/// Checks that no city design has a 1x1 grausten floor under one of its ground markers, which would be built below
		/// the ground rather than paving it - a mistake saved in PlanBuild, named with where it is
		/// </summary>
		[Fact]
		public void PavesNoGroundUnderItsMarkers()
		{
			List<string> errors = new List<string>();
			foreach (string resource in VillageBlueprints.ResourceNames(VillageBlueprints.CitiesFolder))
			{
				errors.AddRange(CityDesigns.PavingErrors(VillageBlueprints.Parse(resource, VillageBlueprints.ReadResource(resource))));
			}
			Assert.True(errors.Count == 0, string.Join("\n", errors));
		}

		/// <summary>
		/// Checks that a 1x1 grausten floor reaching under a ground marker is found, turned or not, and one under a 1x1 wood
		/// floor marking paving, one only touching a marker's edge, one below a higher floor or too far below are not
		/// </summary>
		[Fact]
		public void FindsGraustenUnderGroundMarkers()
		{
			VillageBlueprints.Design design = new VillageBlueprints.Design { Name = "Test" };
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.GroundMarker, Position = new Vector3(0f, 1f, 0f), Rotation = Quaternion.identity });
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.GroundMarker, Position = new Vector3(10f, 1f, 0f), Rotation = new Quaternion(0f, 0.3826834f, 0f, 0.9238795f) });
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.GroundMarker, Position = new Vector3(20f, 4f, 0f), Rotation = Quaternion.identity });
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.DirtMarker, Position = new Vector3(30f, 1f, 0f), Rotation = Quaternion.identity });
			// Under the first marker, and half under it
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.PavedMarker, Position = new Vector3(0.5f, 0.75f, 0.5f), Rotation = Quaternion.identity });
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.PavedMarker, Position = new Vector3(1f, 0.75f, -0.5f), Rotation = Quaternion.identity });
			// Only touching its edge, and too far below it
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.PavedMarker, Position = new Vector3(-1.5f, 0.75f, 0f), Rotation = Quaternion.identity });
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.PavedMarker, Position = new Vector3(0f, -0.5f, 0f), Rotation = Quaternion.identity });
			// Under the turned marker's corner, which reaches 1.41m along the x axis turned 45 degrees
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.PavedMarker, Position = new Vector3(11.3f, 0.75f, 0f), Rotation = Quaternion.identity });
			// Under a 2x2 wood floor above the marking layer, and under the 1x1 wood floor marking paving
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.PavedMarker, Position = new Vector3(20f, 3.75f, 0f), Rotation = Quaternion.identity });
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.PavedMarker, Position = new Vector3(30f, 0.75f, 0f), Rotation = Quaternion.identity });
			List<string> errors = CityDesigns.PavingErrors(design);
			Assert.Equal(3, errors.Count);
			Assert.Contains("(0.50 0.50 0.75)", errors[0]);
			Assert.Contains("(1.00 -0.50 0.75)", errors[1]);
			Assert.Contains("(11.30 0.00 0.75)", errors[2]);
			CityDesigns.TakeGroundMarkers(design);
			Assert.Empty(CityDesigns.PavingErrors(design));
		}

		/// <summary>
		/// Checks that the wall pieces, gates and towers stand on their ground markers like every other design, their
		/// lowest row of stones sunk into the ground below them, its top at the ground
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		public void StandsWallsOnTheirMarkers(int seed)
		{
			CityPlan plan = Make(seed);
			float lowestTop = float.MaxValue;
			foreach (CityPlan.Item item in plan.Items)
			{
				if (item.Kind == CityPlan.ItemKind.Piece && item.Part.Prefab == CityParts.WallStone)
				{
					lowestTop = Mathf.Min(lowestTop, item.Position.y + CityParts.StoneHeight / 2f);
				}
			}
			Assert.InRange(lowestTop, -0.05f, 0.05f);
			foreach (string name in new[] { CityDesigns.WallName, CityDesigns.GateName, CityDesigns.TowerName })
			{
				VillageBlueprints.Design design = CityLayoutTests.Design(name);
				CityDesigns.TakeGroundMarkers(design);
				CityPlan alone = new CityPlan();
				alone.AddDesign(design, Vector2.zero, 0f, 0f, -1, null);
				float top = float.MaxValue;
				foreach (CityPlan.Item item in alone.Items)
				{
					if (item.Part != null && item.Part.Prefab == CityParts.WallStone)
					{
						top = Mathf.Min(top, item.Position.y + CityParts.StoneHeight / 2f);
					}
				}
				Assert.True(Mathf.Abs(top) <= 0.05f, name + "'s lowest stones reach " + top + " from its ground");
			}
		}

		/// <summary>
		/// Checks that every piece of the walls standing within a stone's height of the ground - each wall piece's, gate's,
		/// tower's and stairs' - lies where the jobs of a city viking kept inside the walls may take it (see CityRange), a
		/// tower's outer corner pillar included, so the Vikings who keep to the city build them back. A tower's upper
		/// storey juts out past that, over the stakes
		/// </summary>
		/// <param name="seed">The city's seed</param>
		/// <param name="threeGates">True for a city with 3 gates (see ThreeGates), false for 4</param>
		[Theory]
		[InlineData(1, false)]
		[InlineData(2, false)]
		[InlineData(7, false)]
		[InlineData(42, false)]
		[InlineData(1, true)]
		[InlineData(3, true)]
		public void KeepsEveryWallPieceInTheCitysRange(int seed, bool threeGates)
		{
			CityDesigns designs = Designs();
			CityPlan plan = CityPlan.Make(designs, seed, IsDoor, (string crop) => Spacing, (threeGates ? ThreeGates : null));
			Assert.NotEmpty(plan.Walls.Pieces);
			List<string> outside = new List<string>();
			foreach (CityWalls.Placed placed in plan.Walls.Pieces)
			{
				VillageBlueprints.Design design = CityPlan.WallDesign(designs, placed.Kind);
				if (placed.Mirrored)
				{
					design = BlueprintMirror.Mirrored(design);
				}
				foreach (VillageBlueprints.Part part in design.Parts)
				{
					Vector3 position = CityPlan.Place(part.Position, placed.Position, placed.Yaw, 0f);
					if (position.y < CityParts.StoneHeight && !CityRange.Allows(plan, CityRange.Range.City, new Vector2(position.x, position.z)))
					{
						outside.Add("the " + part.Prefab + " of the " + placed.Kind + " at " + placed.Position + " lies at " + position);
					}
				}
			}
			Assert.True(outside.Count == 0, "Seed " + seed + ", the walls' line running from " + plan.Walls.Line.Min + " to " + plan.Walls.Line.Max + " and the range " + plan.MoatFrom + "m past it: " + string.Join("; ", outside));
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
		/// Checks that a dirt marker with a 1x1 grausten floor right under it marks ground to pave, both taken out, while
		/// a grausten floor anywhere else is built and the dirt marker beside it stays dirt
		/// </summary>
		[Fact]
		public void TakesPavedMarkers()
		{
			VillageBlueprints.Design design = new VillageBlueprints.Design { Name = "Test" };
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.GroundMarker, Position = new Vector3(0f, 1f, 0f), Rotation = Quaternion.identity });
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.DirtMarker, Position = new Vector3(1.5f, 1f, 0.5f), Rotation = Quaternion.identity });
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.PavedMarker, Position = new Vector3(1.5f, 0.75f, 0.5f), Rotation = Quaternion.identity });
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.DirtMarker, Position = new Vector3(2.5f, 1f, 0.5f), Rotation = Quaternion.identity });
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityDesigns.PavedMarker, Position = new Vector3(5.5f, 0.75f, 0.5f), Rotation = Quaternion.identity });
			Assert.Equal(4, CityDesigns.TakeGroundMarkers(design));
			VillageBlueprints.Part paved = Assert.Single(design.PavedMarkers);
			Assert.Equal(1.5f, paved.Position.x, 3);
			Assert.Equal(2.5f, Assert.Single(design.DirtMarkers).Position.x, 3);
			VillageBlueprints.Part built = Assert.Single(design.Parts);
			Assert.Equal(CityDesigns.PavedMarker, built.Prefab);
			CityPlan plan = new CityPlan();
			plan.AddDesign(design, Vector2.zero, 0f, 0f, -1, null);
			Assert.True(plan.OnPavedSquare(new Vector2(1.5f, 0.5f)));
			Assert.False(plan.OnDirtSquare(new Vector2(1.5f, 0.5f)));
			Assert.True(plan.OnDirtSquare(new Vector2(2.5f, 0.5f)));
			Assert.False(plan.OnPavedSquare(new Vector2(2.5f, 0.5f)));
		}

		/// <summary>
		/// The paint cells a zone has along each side, as Heightmap has them
		/// </summary>
		private const int PaintSize = 65;

		/// <summary>
		/// Half the paint cells a zone has along each side, rounded down
		/// </summary>
		private const int PaintHalf = 32;

		/// <summary>
		/// Checks that a zone's marked paint cells are exactly those whose spots pass the check made at every cell
		/// </summary>
		/// <param name="marked">The marked cells, or null when none is</param>
		/// <param name="check">The check made at every cell</param>
		/// <param name="origin">The zone's middle</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <returns>How many cells are marked</returns>
		private static int AssertMarksMatch(bool[] marked, System.Predicate<Vector2> check, Vector3 origin, Vector3 anchor)
		{
			int count = 0;
			for (int i = 0; i < PaintSize; i++)
			{
				for (int j = 0; j < PaintSize; j++)
				{
					Vector2 spot = CityPlan.CellSpot(origin, anchor, PaintHalf, 1f, i, j);
					bool expected = check(spot);
					Assert.True(expected == (marked != null && marked[i * PaintSize + j]), "the cell at " + spot + " in the zone at " + origin + " is " + (expected ? "unmarked" : "marked"));
					if (expected)
					{
						count++;
					}
				}
			}
			return(count);
		}

		/// <summary>
		/// Checks that across every zone a city's ground reaches, the paint cells marked as on its dirt squares and near
		/// its farms' dirt paths are exactly those checking each cell against all of them finds
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1986592043)]
		[InlineData(1893744840)]
		public void MarksDirtSquaresAndFarmPaths(int seed)
		{
			CityPlan plan = Make(seed);
			// Off the zones' lines and whole meters, as an anchor usually is
			Vector3 anchor = new Vector3(3357.3f, 40f, -426.7f);
			int dirt = 0;
			int farmPaths = 0;
			for (int x = -10; x <= 10; x++)
			{
				for (int z = -10; z <= 10; z++)
				{
					Vector3 origin = new Vector3(Mathf.Round(anchor.x / 64f) * 64f + x * 64f, 0f, Mathf.Round(anchor.z / 64f) * 64f + z * 64f);
					CityLayout.Box ground = CityLayout.Box.Around(new Vector2(origin.x - anchor.x, origin.z - anchor.z), new Vector2(PaintHalf + 1f, PaintHalf + 1f));
					if (!plan.Areas.Exists((CityLayout.Box area) => area.Overlaps(ground)))
					{
						continue;
					}
					dirt += AssertMarksMatch(plan.MarkDirtSquares(origin, anchor, PaintHalf, 1f, PaintSize), plan.OnDirtSquare, origin, anchor);
					farmPaths += AssertMarksMatch(plan.MarkFarmPaths(origin, anchor, PaintHalf, 1f, PaintSize), plan.NearFarmPath, origin, anchor);
				}
			}
			Assert.True(dirt > 0);
			Assert.True(farmPaths > 0);
		}

		/// <summary>
		/// Checks that a dirt square turned 45 degrees marks the cells its corners reach past the square it would cover
		/// unturned, the same as checking each cell, and that a zone out of its reach has none marked
		/// </summary>
		[Fact]
		public void MarksTurnedDirtSquare()
		{
			CityPlan plan = new CityPlan();
			float diagonal = Mathf.Sqrt(0.5f);
			plan.DirtSquares.Add(new CityPlan.GroundSquare { Center = new Vector2(1f, 0.5f), Right = new Vector2(diagonal, diagonal), Forward = new Vector2(-diagonal, diagonal) });
			bool[] marked = plan.MarkDirtSquares(Vector3.zero, Vector3.zero, PaintHalf, 1f, PaintSize);
			Assert.Equal(2, AssertMarksMatch(marked, plan.OnDirtSquare, Vector3.zero, Vector3.zero));
			// The cells with their middles at (0.5, 0.5) and (1.5, 0.5)
			Assert.True(marked[32 * PaintSize + 32]);
			Assert.True(marked[32 * PaintSize + 33]);
			Assert.Null(plan.MarkDirtSquares(new Vector3(640f, 0f, 640f), Vector3.zero, PaintHalf, 1f, PaintSize));
		}

		/// <summary>
		/// Checks that a design's tree markers are found - the plaza's three Birch signs and the poles under them - and
		/// that neither is built
		/// </summary>
		[Fact]
		public void FindsTreeMarkers()
		{
			VillageBlueprints.Design plaza = CityLayoutTests.Design("Plaza");
			HashSet<VillageBlueprints.Part> markers = CityPlan.GrowthMarkers(plaza.Parts, out List<KeyValuePair<VillageBlueprints.Part, string>> trees);
			List<KeyValuePair<VillageBlueprints.Part, string>> birches = trees.FindAll((KeyValuePair<VillageBlueprints.Part, string> tree) => tree.Value == "Birch");
			Assert.Equal(3, birches.Count);
			Assert.All(birches, (KeyValuePair<VillageBlueprints.Part, string> tree) => Assert.StartsWith(CityPlan.PolePrefab, tree.Key.Prefab));
			Assert.True(markers.Count >= 6);
		}

		/// <summary>
		/// Checks that a sign on a pole naming a wild plant marks it the way one naming a tree does - whatever its case
		/// and spacing - neither built, and that it's grown from the pole's spot as the plant's prefab, while a sign
		/// naming nothing that grows is built
		/// </summary>
		[Fact]
		public void FindsWildPlantMarkers()
		{
			VillageBlueprints.Design design = new VillageBlueprints.Design { Name = "Test" };
			VillageBlueprints.Part pole = new VillageBlueprints.Part { Prefab = "wood_pole2", Position = new Vector3(2f, 1f, 3f), Rotation = Quaternion.identity, Text = "" };
			VillageBlueprints.Part sign = new VillageBlueprints.Part { Prefab = CityPlan.SignPrefab, Position = new Vector3(2.2f, 1.8f, 3f), Rotation = Quaternion.identity, Text = " yellow   MUSHROOM " };
			VillageBlueprints.Part other = new VillageBlueprints.Part { Prefab = CityPlan.SignPrefab, Position = new Vector3(-4f, 1.8f, 0f), Rotation = Quaternion.identity, Text = "Welcome" };
			design.Parts.Add(pole);
			design.Parts.Add(sign);
			design.Parts.Add(other);
			Assert.Equal("Yellow Mushroom", CityPlan.WildPlantName(sign));
			Assert.Null(CityPlan.TreeKind(sign));
			Assert.Null(CityPlan.WildPlantName(other));
			Assert.Null(CityPlan.WildPlantName(pole));
			HashSet<VillageBlueprints.Part> markers = CityPlan.GrowthMarkers(design.Parts, out List<KeyValuePair<VillageBlueprints.Part, string>> grown);
			KeyValuePair<VillageBlueprints.Part, string> plant = Assert.Single(grown);
			Assert.Same(pole, plant.Key);
			Assert.Equal(2, markers.Count);
			Assert.DoesNotContain(other, markers);
			CityPlan plan = new CityPlan();
			plan.AddDesign(design, new Vector2(10f, 20f), 0f, 0f, -1, null);
			CityPlan.Item wild = Assert.Single(plan.Items, (CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Wild);
			Assert.Equal("Pickable_Mushroom_yellow", wild.Prefab);
			Assert.Equal(new Vector3(12f, 0f, 23f), wild.Position);
			Assert.Single(plan.Items, (CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Piece && item.Part == other);
		}

		/// <summary>
		/// Checks that a sign reading T.W.I.G. on a pole marks a training dummy - whatever its case and the spaces around
		/// it - neither built, standing at the pole's foot and facing the way the sign's text does, turned with the design,
		/// while one with no pole stands under its sign
		/// </summary>
		[Fact]
		public void FindsDummyMarkers()
		{
			VillageBlueprints.Design design = new VillageBlueprints.Design { Name = "Test" };
			VillageBlueprints.Part pole = new VillageBlueprints.Part { Prefab = "wood_pole2", Position = new Vector3(2f, 5f, 3f), Rotation = Quaternion.identity, Text = "" };
			// Turned so its front faces west, -x
			VillageBlueprints.Part sign = new VillageBlueprints.Part { Prefab = CityPlan.SignPrefab, Position = new Vector3(1.75f, 5.7f, 3f), Rotation = CityPlan.Yaw(-90f), Text = " t.w.i.g. " };
			VillageBlueprints.Part alone = new VillageBlueprints.Part { Prefab = CityPlan.SignPrefab, Position = new Vector3(-6f, 1.5f, 0f), Rotation = Quaternion.identity, Text = "T.W.I.G." };
			VillageBlueprints.Part other = new VillageBlueprints.Part { Prefab = CityPlan.SignPrefab, Position = new Vector3(-4f, 1.8f, 0f), Rotation = Quaternion.identity, Text = "TWIG" };
			design.Parts.Add(pole);
			design.Parts.Add(sign);
			design.Parts.Add(alone);
			design.Parts.Add(other);
			Assert.True(CityPlan.MarksDummy(sign));
			Assert.False(CityPlan.MarksDummy(other));
			Assert.False(CityPlan.MarksDummy(pole));
			HashSet<VillageBlueprints.Part> markers = new HashSet<VillageBlueprints.Part>();
			List<KeyValuePair<Vector3, Quaternion>> dummies = CityPlan.DummyMarkers(design.Parts, markers);
			Assert.Equal(2, dummies.Count);
			Assert.Equal(new Vector3(2f, 4f, 3f), dummies[0].Key);
			Assert.Equal(new Vector3(-6f, 0f, 0f), dummies[1].Key);
			Assert.Equal(3, markers.Count);
			Assert.DoesNotContain(other, markers);
			CityPlan plan = new CityPlan();
			plan.AddDesign(design, new Vector2(10f, 20f), 90f, 1f, -1, null);
			List<CityPlan.Item> built = plan.Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Prefab && item.Prefab == VillageTraining.DummyPrefab);
			Assert.Equal(2, built.Count);
			// Each is noted for the vikings to train on and build back
			Assert.Equal(built.ConvertAll((CityPlan.Item item) => item.Position), plan.DummySpots.ConvertAll((CityPlan.Mark mark) => mark.Position));
			// Turned 90 degrees, the design's west faces north
			Assert.Equal(0f, Mathf.DeltaAngle(plan.DummySpots[0].Yaw, 0f), 3);
			Vector3 front = built[0].Rotation * Vector3.forward;
			Assert.Equal(0f, front.x, 3);
			Assert.Equal(1f, front.z, 3);
			Assert.Equal(5f, built[0].Position.y, 3);
			Assert.Equal(new Vector2(10f, 20f) + CityLayout.Turn(new Vector2(2f, 3f), 90f), new Vector2(built[0].Position.x, built[0].Position.z));
			Assert.Single(plan.Items, (CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Piece && item.Part == other);
			Assert.DoesNotContain(plan.Items, (CityPlan.Item item) => item.Part == pole || item.Part == sign || item.Part == alone);
		}

		/// <summary>
		/// Checks that the Barracks' four T.W.I.G. signs each mark a dummy standing on the stone floor at its pole's foot,
		/// facing out from the pole the way its sign does
		/// </summary>
		[Fact]
		public void BarracksMarksItsDummies()
		{
			VillageBlueprints.Design barracks = CityLayoutTests.Design("Barracks");
			HashSet<VillageBlueprints.Part> markers = CityPlan.GrowthMarkers(barracks.Parts, out List<KeyValuePair<VillageBlueprints.Part, string>> _);
			List<KeyValuePair<Vector3, Quaternion>> dummies = CityPlan.DummyMarkers(barracks.Parts, markers);
			Assert.Equal(4, dummies.Count);
			foreach (KeyValuePair<Vector3, Quaternion> dummy in dummies)
			{
				// The 1m stone floor it stands on
				VillageBlueprints.Part floor = barracks.Parts.Find((VillageBlueprints.Part part) => part.Prefab == "stone_floor_2x2" && Mathf.Abs(part.Position.x - dummy.Key.x) <= 1f && Mathf.Abs(part.Position.z - dummy.Key.z) <= 1f);
				Assert.NotNull(floor);
				Assert.Equal(floor.Position.y + 0.5f, dummy.Key.y, 2);
				VillageBlueprints.Part sign = barracks.Parts.Find((VillageBlueprints.Part part) => CityPlan.MarksDummy(part) && Mathf.Abs(part.Position.z - dummy.Key.z) < 0.5f && Mathf.Abs(part.Position.x - dummy.Key.x) < 0.8f);
				Assert.NotNull(sign);
				Vector3 outward = new Vector3(sign.Position.x - dummy.Key.x, 0f, sign.Position.z - dummy.Key.z);
				Assert.True(Vector3.Dot(dummy.Value * Vector3.forward, outward) > 0f);
			}
		}

		/// <summary>
		/// Checks that signs reading Idle and Bed on poles mark spots, in any case - neither built, each at its pole's
		/// foot, turned and raised with the design, facing the way its sign's text does, noted with the building or wall
		/// piece the design is
		/// </summary>
		[Fact]
		public void FindsIdleAndBedMarkers()
		{
			VillageBlueprints.Design design = new VillageBlueprints.Design { Name = "Test" };
			VillageBlueprints.Part idlePole = new VillageBlueprints.Part { Prefab = "wood_pole2", Position = new Vector3(2f, 5f, 3f), Rotation = Quaternion.identity, Text = "" };
			// Turned so its front faces west, -x
			VillageBlueprints.Part idle = new VillageBlueprints.Part { Prefab = CityPlan.SignPrefab, Position = new Vector3(1.75f, 5.7f, 3f), Rotation = CityPlan.Yaw(-90f), Text = " idle " };
			VillageBlueprints.Part bedPole = new VillageBlueprints.Part { Prefab = "wood_pole", Position = new Vector3(-4f, 0.5f, 1f), Rotation = Quaternion.identity, Text = "" };
			VillageBlueprints.Part bed = new VillageBlueprints.Part { Prefab = CityPlan.SignPrefab, Position = new Vector3(-4f, 0.8f, 1.25f), Rotation = Quaternion.identity, Text = "BED" };
			VillageBlueprints.Part other = new VillageBlueprints.Part { Prefab = CityPlan.SignPrefab, Position = new Vector3(6f, 1.8f, 0f), Rotation = Quaternion.identity, Text = "Idle here" };
			design.Parts.Add(idlePole);
			design.Parts.Add(idle);
			design.Parts.Add(bedPole);
			design.Parts.Add(bed);
			design.Parts.Add(other);
			Assert.True(CityPlan.MarksSign(idle, CityPlan.IdleSign));
			Assert.True(CityPlan.MarksSign(bed, CityPlan.BedSign));
			Assert.False(CityPlan.MarksSign(other, CityPlan.IdleSign));
			CityPlan plan = new CityPlan();
			plan.AddDesign(design, new Vector2(10f, 20f), 90f, 1f, 3, null);
			plan.AddDesign(design, Vector2.zero, 0f, 0f, -1, null, 7);
			Assert.Equal(2, plan.IdleSpots.Count);
			Assert.Equal(2, plan.BedMarks.Count);
			CityPlan.Mark turned = plan.IdleSpots[0];
			Assert.Equal(3, turned.Building);
			Assert.Equal(-1, turned.Wall);
			Assert.Equal(5f, turned.Position.y, 3);
			Assert.Equal(new Vector2(10f, 20f) + CityLayout.Turn(new Vector2(2f, 3f), 90f), new Vector2(turned.Position.x, turned.Position.z));
			// Turned 90 degrees, the design's west faces north
			Assert.Equal(0f, Mathf.DeltaAngle(turned.Yaw, 0f), 3);
			CityPlan.Mark wall = plan.IdleSpots[1];
			Assert.Equal(-1, wall.Building);
			Assert.Equal(7, wall.Wall);
			Assert.Equal(new Vector3(2f, 4f, 3f), wall.Position);
			Assert.Equal(new Vector3(-4f, 0f, 1f), plan.BedMarks[1].Position);
			Assert.Single(plan.Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Piece && item.Part == other && item.Building == 3));
			Assert.DoesNotContain(plan.Items, (CityPlan.Item item) => item.Part == idlePole || item.Part == idle || item.Part == bedPole || item.Part == bed);
		}

		/// <summary>
		/// Checks that a sign's text names a kind of music only as Music, a colon and the kind, in any case and spacing
		/// </summary>
		/// <param name="text">The sign's text</param>
		/// <param name="kind">The kind it names, or null</param>
		[Theory]
		[InlineData("Music: Tavern", "Tavern")]
		[InlineData(" music :  Barracks Hall ", "Barracks Hall")]
		[InlineData("MUSIC:tavern", "tavern")]
		[InlineData("Music", null)]
		[InlineData("Music:", null)]
		[InlineData("Music:  ", null)]
		[InlineData("Musician: Tavern", null)]
		[InlineData("Tavern: Music", null)]
		[InlineData("", null)]
		[InlineData(null, null)]
		public void ReadsMusicKinds(string text, string kind)
		{
			Assert.Equal(kind, CityPlan.MusicKind(text));
		}

		/// <summary>
		/// Checks that a sign naming a kind of music on a pole marks where it plays from - neither built, the music put at
		/// the pole's foot, turned and raised with the design, with its kind
		/// </summary>
		[Fact]
		public void FindsMusicMarkers()
		{
			VillageBlueprints.Design design = new VillageBlueprints.Design { Name = "Test" };
			VillageBlueprints.Part pole = new VillageBlueprints.Part { Prefab = "wood_pole2", Position = new Vector3(2f, 5f, 3f), Rotation = Quaternion.identity, Text = "" };
			VillageBlueprints.Part music = new VillageBlueprints.Part { Prefab = CityPlan.SignPrefab, Position = new Vector3(1.75f, 5.7f, 3f), Rotation = Quaternion.identity, Text = "Music: Tavern" };
			VillageBlueprints.Part plain = new VillageBlueprints.Part { Prefab = CityPlan.SignPrefab, Position = new Vector3(6f, 1.8f, 0f), Rotation = Quaternion.identity, Text = "Music" };
			design.Parts.Add(pole);
			design.Parts.Add(music);
			design.Parts.Add(plain);
			CityPlan plan = new CityPlan();
			plan.AddDesign(design, new Vector2(10f, 20f), 90f, 1f, 3, null);
			CityPlan.Item built = Assert.Single(plan.Items.FindAll((CityPlan.Item item) => item.Prefab == CityMusic.PrefabName));
			Assert.Equal("Tavern", built.Music);
			Assert.Equal(3, built.Building);
			Assert.Equal(5f, built.Position.y, 3);
			Assert.Equal(new Vector2(10f, 20f) + CityLayout.Turn(new Vector2(2f, 3f), 90f), new Vector2(built.Position.x, built.Position.z));
			Assert.Single(plan.Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Piece && item.Part == plain));
			Assert.DoesNotContain(plan.Items, (CityPlan.Item item) => item.Part == pole || item.Part == music);
			CityPlan.Mark musician = Assert.Single(plan.MusicianSpots);
			Assert.Equal(built.Position, musician.Position);
			Assert.Equal(90f, musician.Yaw, 3);
			Assert.Equal(3, musician.Building);
		}

		/// <summary>
		/// Checks that music needing no crowd marks no spot for a musician
		/// </summary>
		[Fact]
		public void OnlyMusicWithACrowdHasAMusician()
		{
			VillageBlueprints.Design design = new VillageBlueprints.Design { Name = "Test" };
			design.Parts.Add(new VillageBlueprints.Part { Prefab = CityPlan.SignPrefab, Position = new Vector3(1f, 1f, 1f), Rotation = Quaternion.identity, Text = "Music: Barracks" });
			CityPlan plan = new CityPlan();
			plan.AddDesign(design, Vector2.zero, 0f, 0f, 0, null);
			Assert.Single(plan.Items.FindAll((CityPlan.Item item) => item.Prefab == CityMusic.PrefabName));
			Assert.Empty(plan.MusicianSpots);
		}

		/// <summary>
		/// Checks that the Tavern marks one spot for its Tavernkeeper to play music at, on its ground floor
		/// </summary>
		[Fact]
		public void TavernMarksItsMusicSpot()
		{
			VillageBlueprints.Design tavern = CityLayoutTests.Design("Tavern");
			CityPlan plan = new CityPlan();
			plan.AddDesign(tavern, Vector2.zero, 0f, 0f, 0, null);
			CityPlan.Mark musician = Assert.Single(plan.MusicianSpots);
			Assert.True(musician.Position.y < CityWallTops.MinRise);
		}

		/// <summary>
		/// Checks that the Tavern marks one spot to stand idle at on its ground floor, and its Tavernkeeper's bed - the
		/// upstairs bed nearest its Bed sign's pole
		/// </summary>
		[Fact]
		public void TavernMarksItsIdleSpotAndBed()
		{
			VillageBlueprints.Design tavern = CityLayoutTests.Design("Tavern");
			HashSet<VillageBlueprints.Part> markers = CityPlan.GrowthMarkers(tavern.Parts, out List<KeyValuePair<VillageBlueprints.Part, string>> _);
			CityPlan.DummyMarkers(tavern.Parts, markers);
			KeyValuePair<Vector3, Quaternion> idle = Assert.Single(CityPlan.SignMarkers(tavern.Parts, markers, CityPlan.IdleSign));
			Assert.True(idle.Key.y < CityWallTops.MinRise);
			KeyValuePair<Vector3, Quaternion> bed = Assert.Single(CityPlan.SignMarkers(tavern.Parts, markers, CityPlan.BedSign));
			List<VillageBlueprints.Part> beds = tavern.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == "bed" || part.Prefab == "piece_bed02");
			VillageBlueprints.Part nearest = beds.OrderBy((VillageBlueprints.Part part) => Vector3.Distance(part.Position, bed.Key)).First();
			Assert.Equal("piece_bed02", nearest.Prefab);
			Assert.True(Vector3.Distance(nearest.Position, bed.Key) < 3f);
		}

		/// <summary>
		/// Checks that every wild plant a design can name grows from a prefab the game has, by its name
		/// </summary>
		[Fact]
		public void WildPlantsAreTheGames()
		{
			Assert.Contains("Cloudberry", CityPlan.WildPlants.Keys);
			Assert.Contains("Thistle", CityPlan.WildPlants.Keys);
			Assert.Contains("Dandelion", CityPlan.WildPlants.Keys);
			Assert.All(CityPlan.WildPlants.Values, (string prefab) => Assert.True(prefab.StartsWith("Pickable_") || prefab.EndsWith("Bush"), prefab));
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
		/// Checks that a city by the water on two sides has its 2 gates and both farms on the dry sides
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(7)]
		[InlineData(42)]
		public void GatesAndFarmsKeepFromTheWater(int seed)
		{
			int[] ratings = { CityGateSides.Water, CityGateSides.Open, CityGateSides.Steep, CityGateSides.Water };
			CityPlan plan = CityPlan.Make(Designs(), seed, IsDoor, (string crop) => Spacing, ratings);
			Assert.Equal(new List<int> { 1, 2 }, plan.Layout.Gates);
			Assert.Equal(2, plan.Farms.Count);
			Assert.Equal(1, plan.Farms[0].Side);
			Assert.Equal(2, plan.Farms[1].Side);
		}

		/// <summary>
		/// Checks that a city with 3 or 4 gates has a gate in its walls for each, solid walls, every building placed, and
		/// still 2 farms, on its first two gates
		/// </summary>
		/// <param name="count">How many gates</param>
		[Theory]
		[InlineData(3)]
		[InlineData(4)]
		public void ExtraGatesKeepTwoFarms(int count)
		{
			foreach (int seed in new[] { 1, 7, 42 })
			{
				CityPlan plan = Make(seed, ((count == 3) ? ThreeGates : null));
				Assert.Equal(count, plan.Layout.Gates.Count);
				Assert.Equal(count, plan.Walls.Gates.Length);
				Assert.Equal(count, plan.Walls.Pieces.FindAll((CityWalls.Placed placed) => placed.Kind == CityWalls.Kind.Gate).Count);
				Assert.False(plan.Walls.Overlapped);
				Assert.Empty(plan.Layout.Unplaced);
				Assert.Equal(CityFarms.FarmCount, plan.Farms.Count);
				Assert.Equal(plan.Layout.Gates[0], plan.Farms[0].Side);
				Assert.Equal(plan.Layout.Gates[1], plan.Farms[1].Side);
			}
		}

		/// <summary>
		/// Checks that a bank runs out 3 meters for each meter it climbs or drops, between its least and most
		/// </summary>
		[Fact]
		public void BanksWidenWithTheirRise()
		{
			Assert.Equal(CityPlan.Blend, CityPlan.BankWidth(2f, CityPlan.Blend, CityPlan.BankMax));
			Assert.Equal(30f, CityPlan.BankWidth(10f, CityPlan.Blend, CityPlan.BankMax));
			Assert.Equal(30f, CityPlan.BankWidth(-10f, CityPlan.Blend, CityPlan.BankMax));
			Assert.Equal(CityPlan.BankMax, CityPlan.BankWidth(40f, CityPlan.Blend, CityPlan.BankMax));
			Assert.Equal(CityPlan.FarmBankMax, CityPlan.BankWidth(10f, CityPlan.FarmBlend, CityPlan.FarmBankMax));
		}

		/// <summary>
		/// Checks that the bank past the moat is never steeper than 1 in 2 up to a hill that rises as far as it can climb
		/// that gently, and that it meets the hill without a step
		/// </summary>
		/// <param name="ground">The world's height past the moat, from the city's</param>
		[Theory]
		[InlineData(4f)]
		[InlineData(10f)]
		[InlineData(12f)]
		public void BanksGently(float ground)
		{
			CityPlan plan = Make(7, ThreeGates);
			float last = plan.GroundAt(CityGroundTests.Bank(plan, 0.01f), ground);
			for (float past = 0.5f; past <= CityPlan.BankMax + 2f; past += 0.5f)
			{
				float height = plan.GroundAt(CityGroundTests.Bank(plan, past), ground);
				Assert.True(height - last <= 0.5f * 0.5f + 0.01f, "the bank climbs from " + last + " to " + height + " at " + past + " past the moat");
				last = height;
			}
			Assert.Equal(ground, last, 0.01f);
		}

		/// <summary>
		/// Checks that what the world grew on the banks' strips is left where the ground hardly moves, and cleared where
		/// the bank reshapes it or inside the banks' least reach
		/// </summary>
		[Fact]
		public void KeepsGrowthPastTheBanks()
		{
			CityPlan plan = Make(7, ThreeGates);
			Vector2 strip = CityGroundTests.Bank(plan, CityPlan.Blend + 4f);
			Assert.True(plan.KeepsGrowth(strip, 0.1f));
			Assert.False(plan.KeepsGrowth(strip, 10f));
			Assert.False(plan.KeepsGrowth(CityGroundTests.Bank(plan, CityPlan.Blend - 4f), 0.1f));
			Assert.False(plan.KeepsGrowth(Vector2.zero, 0f));
		}

		/// <summary>
		/// Checks that the bank past the moat starts at the city's height where the world lies higher, at the world's
		/// height where it lies lower, and at the moat's floor where it lies lower still - never raised above the ground
		/// it drops back down to - and that a farm's ground stays level whatever lies beyond
		/// </summary>
		/// <param name="ground">The world's height, from the city's</param>
		/// <param name="start">Where the bank starts, from the city's height</param>
		[Theory]
		[InlineData(5f, 0f)]
		[InlineData(-3f, -3f)]
		[InlineData(-20f, -CityPlan.MoatDepth)]
		public void BanksFromLowerGround(float ground, float start)
		{
			CityPlan plan = Make(7, ThreeGates);
			Assert.Equal(start, plan.GroundAt(CityGroundTests.Bank(plan, 0.01f), ground), 0.01f);
			float width = CityPlan.BankWidth(ground - start, CityPlan.Blend, CityPlan.BankMax);
			Assert.Equal(ground, plan.GroundAt(CityGroundTests.Bank(plan, width + 1f), ground), 0.01f);
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				Assert.Equal(0f, plan.GroundAt((farm.Box.Min + farm.Box.Max) / 2f, ground));
			}
		}

		/// <summary>
		/// Checks that each farm's stone path out from its gate is paved from the walls' outer face to the moat's near
		/// side and from the moat's far side out, but not on the walls or across the moat's sides and floor
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(7)]
		public void PavesFarmPathsOffTheWallsAndMoat(int seed)
		{
			CityPlan plan = Make(seed);
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				float line = CityLayout.Reach(plan.Walls.Line, farm.Side);
				Vector2 gate = farm.Gate - farm.Out * (Vector2.Dot(farm.Gate, farm.Out) - line);
				Assert.False(plan.OnFarmStonePath(gate + farm.Out * (plan.StakesFrom / 2f)));
				Assert.True(plan.OnFarmStonePath(gate + farm.Out * ((plan.StakesFrom + plan.MoatFrom) / 2f)));
				Assert.False(plan.OnFarmStonePath(gate + farm.Out * (plan.MoatFrom + 0.1f)));
				Assert.False(plan.OnFarmStonePath(gate + farm.Out * ((plan.MoatFrom + plan.MoatTo) / 2f)));
				Assert.False(plan.OnFarmStonePath(gate + farm.Out * (plan.MoatTo - 0.1f)));
				Assert.True(plan.OnFarmStonePath(gate + farm.Out * (plan.MoatTo + 0.5f)));
				Assert.True(plan.OnStoneRoad(gate + farm.Out * (plan.MoatTo + 0.5f)));
			}
		}

		/// <summary>
		/// Checks that each gate with no farm has a stone trail paved from the moat's far side out TrailPastMoat, the
		/// farms' path width across, but not on the walls, across the moat or past its end
		/// </summary>
		[Fact]
		public void PavesTrailsPastGatesWithoutFarms()
		{
			for (int seed = 1; seed < 200; seed++)
			{
				CityPlan plan = Make(seed);
				if (plan.Landings.Count == 0)
				{
					continue;
				}
				Assert.Equal(plan.Landings.Count, plan.Trails.Count);
				foreach (CityFarms.Farm landing in plan.Landings)
				{
					Vector2 along = CityWalls.AxisOf(landing.Side);
					float line = CityLayout.Reach(plan.Walls.Line, landing.Side);
					Vector2 gate = landing.Gate - landing.Out * (Vector2.Dot(landing.Gate, landing.Out) - line);
					Assert.False(plan.OnTrail(gate + landing.Out * (plan.StakesFrom / 2f)));
					Assert.False(plan.OnTrail(gate + landing.Out * ((plan.MoatFrom + plan.MoatTo) / 2f)));
					for (float outAt = plan.MoatTo + 0.5f; outAt < plan.MoatTo + CityFarms.TrailPastMoat; outAt += 0.5f)
					{
						Assert.True(plan.OnStoneRoad(gate + landing.Out * outAt), "Seed " + seed + ": the trail is unpaved " + (outAt - plan.MoatTo) + " past the moat");
					}
					Assert.False(plan.OnStoneRoad(gate + landing.Out * (plan.MoatTo + CityFarms.TrailPastMoat + 0.5f)));
					Vector2 aside = gate + landing.Out * (plan.MoatTo + CityFarms.TrailPastMoat / 2f) + along * (CityFarms.PathWidth / 2f + 0.5f);
					Assert.False(plan.OnStoneRoad(aside));
				}
				return;
			}
			Assert.Fail("no city came out with a gate without a farm");
		}

		/// <summary>
		/// Checks that past each gate with no farm, its landing holds the ground at the city's height across its
		/// drawbridge's width out to where a farm would start, though the world lies lower, and that the ground banks down
		/// from it to the world's own no steeper than 1 in 2
		/// </summary>
		/// <param name="ground">The world's height, from the city's</param>
		[Theory]
		[InlineData(-4f)]
		[InlineData(-6.5f)]
		public void LandsGatesWithoutFarms(float ground)
		{
			for (int seed = 1; seed < 200; seed++)
			{
				CityPlan plan = Make(seed);
				if (plan.Landings.Count == 0)
				{
					continue;
				}
				Assert.Equal(plan.Walls.Gates.Length - CityFarms.FarmCount, plan.Landings.Count);
				foreach (CityFarms.Farm landing in plan.Landings)
				{
					Vector2 along = CityWalls.AxisOf(landing.Side);
					float gateAlong = Vector2.Dot(landing.Gate, along);
					float line = CityLayout.Reach(plan.Walls.Line, landing.Side);
					float end = line + plan.MoatTo + CityFarms.StartPastMoat;
					for (float aside = -CityPlan.DrawbridgeHalf; aside <= CityPlan.DrawbridgeHalf + 0.01f; aside += 0.5f)
					{
						for (float outAt = line + plan.MoatTo + 0.01f; outAt <= end; outAt += 0.5f)
						{
							Vector2 point = along * (gateAlong + aside) + landing.Out * outAt;
							Assert.Equal(0f, plan.GroundAt(point, ground));
						}
					}
					float last = 0f;
					for (float outAt = end; outAt <= end + CityPlan.FarmMargin + CityPlan.FarmBankMax + 2f; outAt += 0.5f)
					{
						float height = plan.GroundAt(along * gateAlong + landing.Out * outAt, ground);
						Assert.True(last - height <= 0.5f * 0.5f + 0.01f, "the landing's bank drops from " + last + " to " + height + " at " + (outAt - end) + " past the landing");
						last = height;
					}
					Assert.Equal(ground, last, 0.01f);
				}
				return;
			}
			Assert.Fail("no city came out with a gate without a farm");
		}

		/// <summary>
		/// The least distance each way from a point that the ground loads around it - the zones within two of the
		/// point's own, in meters
		/// </summary>
		internal const float LoadReach = CityPlan.LoadReach;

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
		/// Checks that the stakes stand flush against the walls' outer face with their spikes pointing out, short of the
		/// moat, which starts StakeStrip past the face, never in the walls' own stones, the nearest to each gate
		/// StakeBridgeGap from its drawbridge, and that the plaza's bonfire is found as the city's fire
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(42)]
		public void SetsStakesAndFire(int seed)
		{
			CityPlan plan = Make(seed);
			Assert.Equal(CityParts.WallFace, plan.StakesFrom, 3);
			Assert.Equal(CityParts.WallFace + CityPlan.StakeStrip, plan.MoatFrom, 3);
			Assert.True(plan.StakesFrom + CityPlan.StakeBack + CityPlan.StakeFront < plan.MoatFrom);
			List<CityPlan.Item> stakes = plan.Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Stake);
			Assert.NotEmpty(stakes);
			List<CityLayout.Box> stones = plan.LowStones();
			float[] nearestToGate = new float[plan.Walls.Gates.Length];
			for (int g = 0; g < nearestToGate.Length; g++)
			{
				nearestToGate[g] = float.MaxValue;
			}
			foreach (CityPlan.Item stake in stakes)
			{
				Vector2 spot = new Vector2(stake.Position.x, stake.Position.z);
				int side = -1;
				for (int i = 0; i < 4; i++)
				{
					float past = Vector2.Dot(spot, CityLayout.Sides[i]) - CityLayout.Reach(plan.Walls.Line, i);
					if (Mathf.Abs(past - (plan.StakesFrom + CityPlan.StakeBack)) < 0.01f)
					{
						side = i;
					}
				}
				Assert.True(side >= 0, "the stake at " + spot + " isn't flush against a wall");
				Vector3 forward = stake.Rotation * Vector3.forward;
				Assert.True(Vector2.Dot(new Vector2(forward.x, forward.z), CityLayout.Sides[side]) < -0.99f);
				Vector2 axis = CityWalls.AxisOf(side);
				CityLayout.Box footprint = CityLayout.Box.Around(spot + CityLayout.Sides[side] * ((CityPlan.StakeFront - CityPlan.StakeBack) / 2f), new Vector2(Mathf.Abs(axis.x), Mathf.Abs(axis.y)) * CityPlan.StakeHalfWidth + new Vector2(Mathf.Abs(axis.y), Mathf.Abs(axis.x)) * ((CityPlan.StakeBack + CityPlan.StakeFront) / 2f));
				Assert.DoesNotContain(stones, (CityLayout.Box stone) => stone.Overlaps(footprint));
				for (int g = 0; g < plan.Walls.Gates.Length; g++)
				{
					Vector2 gate = plan.Walls.Gates[g];
					if (Mathf.Abs(Vector2.Dot(gate, CityLayout.Sides[side]) - CityLayout.Reach(plan.Walls.Line, side)) < 1f)
					{
						float along = Mathf.Abs(Vector2.Dot(spot - gate, axis));
						Assert.True(along >= CityPlan.StakeGateClear - 0.01f);
						nearestToGate[g] = Mathf.Min(nearestToGate[g], along);
					}
				}
			}
			foreach (float nearest in nearestToGate)
			{
				Assert.Equal(CityPlan.DrawbridgeHalf + CityPlan.StakeBridgeGap, nearest - CityPlan.StakeHalfWidth, 2);
			}
			Assert.True(plan.Fire.sqrMagnitude > 0f || plan.Items.Exists((CityPlan.Item item) => item.Part != null && item.Part.IsFire && item.Building < 0));
		}

		/// <summary>
		/// Checks where the stakes along a side stand - out from its gate both ways, StakeGateClear from it and none past
		/// the corners, or with no gate centered between the corners
		/// </summary>
		[Fact]
		public void SpacesStakes()
		{
			List<float> gated = CityPlan.StakeSpots(-20f, 20f, 3f);
			Assert.Contains(3f + CityPlan.StakeGateClear, gated);
			Assert.Contains(3f - CityPlan.StakeGateClear, gated);
			Assert.All(gated, (float at) => Assert.True(Mathf.Abs(at - 3f) >= CityPlan.StakeGateClear - 0.001f && at - CityPlan.StakeHalfWidth >= -20.001f && at + CityPlan.StakeHalfWidth <= 20.001f));
			List<float> open = CityPlan.StakeSpots(-10f, 11f, null);
			Assert.Equal(10, open.Count);
			Assert.Equal(0.5f, (open[0] + open[open.Count - 1]) / 2f, 3);
			Assert.True(open[0] - CityPlan.StakeHalfWidth >= -10.001f);
			Assert.Empty(CityPlan.StakeSpots(0f, 1f, null));
		}

		/// <summary>
		/// Checks where the sections of a farm's fence along the moat stand - whole sections out from MoatFenceClear
		/// beside the gate, none past the farthest either way, and none on a side the fence doesn't reach past the gap
		/// </summary>
		[Fact]
		public void SpacesMoatFence()
		{
			float length = FarmPlots.SegmentLength;
			List<float> spots = CityPlan.MoatFenceSpots(3f, -20f, 20f);
			Assert.Contains(3f + CityPlan.MoatFenceClear + length / 2f, spots);
			Assert.Contains(3f - CityPlan.MoatFenceClear - length / 2f, spots);
			Assert.All(spots, (float at) => Assert.True(Mathf.Abs(at - 3f) - length / 2f >= CityPlan.MoatFenceClear - 0.001f && at - length / 2f >= -20.001f && at + length / 2f <= 20.001f));
			Assert.Equal(Mathf.FloorToInt((20f - 3f - CityPlan.MoatFenceClear) / length) + Mathf.FloorToInt((3f + 20f - CityPlan.MoatFenceClear) / length), spots.Count);
			List<float> oneSide = CityPlan.MoatFenceSpots(0f, -1f, 12f);
			Assert.NotEmpty(oneSide);
			Assert.All(oneSide, (float at) => Assert.True(at > 0f));
			Assert.Empty(CityPlan.MoatFenceSpots(0f, -2f, 2f));
		}

		/// <summary>
		/// Checks each farm's roundpole fence along the moat - running along the walls just past the moat's far side, on
		/// the farm's first terrace, clear of the gate's drawbridge and of the farm's things, and reaching no farther
		/// along the walls than its fields and pens
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(7)]
		[InlineData(42)]
		public void FencesTheMoatAlongEachFarm(int seed)
		{
			CityPlan plan = Make(seed);
			List<CityPlan.Item> fences = plan.Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Prefab && item.Prefab == FarmPens.WoodFencePrefab);
			Assert.NotEmpty(fences);
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				Vector2 along = CityWalls.AxisOf(farm.Side);
				float outAt = CityLayout.Reach(plan.Walls.Line, farm.Side) + plan.MoatTo + CityPlan.MoatFenceOut;
				List<CityFarms.Thing> plots = farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Field || thing.Kind == CityFarms.Kind.Pen);
				float low = plots.Min((CityFarms.Thing thing) => Vector2.Dot(thing.Box.Min, along));
				float high = plots.Max((CityFarms.Thing thing) => Vector2.Dot(thing.Box.Max, along));
				List<CityPlan.Item> own = fences.FindAll((CityPlan.Item item) => Mathf.Abs(Vector2.Dot(new Vector2(item.Position.x, item.Position.z), farm.Out) - outAt) < 0.5f);
				Assert.NotEmpty(own);
				foreach (CityPlan.Item fence in own)
				{
					Vector3 right = fence.Rotation * Vector3.right;
					Assert.True(Mathf.Abs(Vector2.Dot(new Vector2(right.x, right.z), along)) > 0.99f);
					Vector2 spot = new Vector2(fence.Position.x, fence.Position.z);
					float at = Vector2.Dot(spot, along);
					// The prefab's middle stands WoodFenceShift off its section's
					float half = FarmPlots.SegmentLength / 2f;
					float slack = FarmPens.WoodFenceShift + 0.01f;
					Assert.True(Mathf.Abs(at - Vector2.Dot(farm.Gate, along)) - half >= CityPlan.MoatFenceClear - slack);
					Assert.True(at - half >= low - slack && at + half <= high + slack);
					Assert.False(plan.InMoat(spot));
					Assert.Equal(0f, fence.Position.y, 3);
					CityLayout.Box footprint = CityLayout.Box.Around(spot, new Vector2(Mathf.Abs(along.x), Mathf.Abs(along.y)) * FarmPlots.SegmentLength / 2f + new Vector2(Mathf.Abs(along.y), Mathf.Abs(along.x)) * 0.25f);
					Assert.DoesNotContain(farm.Things, (CityFarms.Thing thing) => thing.Box.Overlaps(footprint));
				}
			}
		}

		/// <summary>
		/// Checks that a stone wall's size is read from its prefab name, and that other pieces aren't taken for one
		/// </summary>
		[Fact]
		public void ReadsStoneSizes()
		{
			Assert.True(CityParts.StoneSize("stone_wall_4x2", out float length, out float height));
			Assert.Equal(4f, length);
			Assert.Equal(2f, height);
			Assert.True(CityParts.StoneSize("stone_wall_2x1", out length, out height));
			Assert.Equal(2f, length);
			Assert.Equal(1f, height);
			Assert.False(CityParts.StoneSize("stone_floor_2x2", out _, out _));
			Assert.False(CityParts.StoneSize("stone_wall_arch", out _, out _));
		}

		/// <summary>
		/// Checks that the build order puts every piece after those lower down, and the trees after every piece, lowest
		/// first among them too
		/// </summary>
		[Fact]
		public void BuildsLowestFirst()
		{
			CityPlan plan = Make(3);
			List<int> order = CityBuilder.BuildOrder(plan);
			Assert.Equal(plan.Items.Count, order.Count);
			Assert.Contains(plan.Items, (CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Tree);
			for (int i = 1; i < order.Count; i++)
			{
				CityPlan.Item before = plan.Items[order[i - 1]];
				CityPlan.Item after = plan.Items[order[i]];
				bool treeBefore = (before.Kind == CityPlan.ItemKind.Tree);
				bool treeAfter = (after.Kind == CityPlan.ItemKind.Tree);
				Assert.False(treeBefore && !treeAfter);
				if (treeBefore == treeAfter)
				{
					Assert.True(before.Position.y <= after.Position.y);
				}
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
		[InlineData("Bakery", 7, "Cloudberry")]
		[InlineData("Cookhouse", 7, "Onion")]
		[InlineData("Farmhouse", 8, "Onion")]
		[InlineData("Storage_Hall", 6, "Wood")]
		[InlineData("Jarl", 1, "HelmetMidsummerCrown")]
		[InlineData("Barracks", 7, "ArrowNeedle")]
		[InlineData("Brewery", 5, "Honey")]
		[InlineData("Shop", 2, "Coins")]
		[InlineData("Smithy", 5, "Coal")]
		[InlineData("Tavern", 2, "OnionSoup")]
		[InlineData("Weaver", 5, "LinenThread")]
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
			CityStock.Entry[] firstStocked = System.Array.Find(CityStock.Buildings[name], (CityStock.Entry[] role) => role.Length > 0);
			Assert.Equal(first, firstStocked[0].Item);
			Assert.Contains(chests.Values, (CityStock.Chest chest) => chest.Entries.Count > 0 && chest.Entries[0] == firstStocked[0]);
			for (int i = 1; i < parts.Count; i++)
			{
				Assert.True(parts[i - 1].Position.y <= parts[i].Position.y + 0.1f);
			}
		}

		/// <summary>
		/// Checks that the Cookhouse's design gives each of its chests a role, and without chest signs to say which is the
		/// pantry (see ChestSigns), that it's the chest standing on its own rather than one in the stack of the other six
		/// </summary>
		[Fact]
		public void GivesCookhousePantryItsOwnChest()
		{
			VillageBlueprints.Design design = CityLayoutTests.Design("Cookhouse");
			Dictionary<VillageBlueprints.Part, CityStock.Chest> chests = CityStock.ChestsOf(design);
			Assert.Equal(CityChests.Roles["Cookhouse"].Length, chests.Count);
			Assert.All(chests.Values, (CityStock.Chest chest) => Assert.NotNull(chest.Role));
			VillageBlueprints.Part pantry = new List<VillageBlueprints.Part>(chests.Keys).Find((VillageBlueprints.Part part) => CityChests.StoresBackupFood(CityChests.RoleFrom(chests[part].Role)));
			Assert.NotNull(pantry);
			if (design.Parts.Exists((VillageBlueprints.Part part) => ChestSigns.JobOf(part) != null))
			{
				return;
			}
			foreach (VillageBlueprints.Part other in chests.Keys)
			{
				if (other != pantry)
				{
					Assert.True(Vector2.Distance(new Vector2(other.Position.x, other.Position.z), new Vector2(pantry.Position.x, pantry.Position.z)) > 1f);
				}
			}
		}

		/// <summary>
		/// Checks that the Shop's 3 coin chests, and no other chest, are the city's treasury
		/// </summary>
		[Fact]
		public void KeepsTreasuryInShop()
		{
			foreach (string name in BuildingNames)
			{
				List<CityStock.Chest> chests = new List<CityStock.Chest>(CityStock.ChestsOf(CityLayoutTests.Design(name)).Values);
				List<CityStock.Chest> treasury = chests.FindAll((CityStock.Chest chest) => chest.Treasury);
				Assert.Equal(((name == "Shop") ? 3 : 0), treasury.Count);
				Assert.All(treasury, (CityStock.Chest chest) => Assert.True(chest.Entries.Count == 0 || chest.Entries[0].Item == "Coins"));
			}
		}

		/// <summary>
		/// Checks where a city's viking may sleep - its home, or a tavern when its home is full, but never another's
		/// house or the Player House, even as its home - and that only the barracks' and the taverns' beds are shared
		/// </summary>
		/// <param name="design">The design of the building the bed is in, or null for none</param>
		/// <param name="inHome">Whether the bed is in the viking's home</param>
		/// <param name="may">Whether it may sleep there</param>
		/// <param name="shared">Whether the bed is shared</param>
		[Theory]
		[InlineData("Barracks", true, true, true)]
		[InlineData("Barracks", false, false, true)]
		[InlineData("Tavern", false, true, true)]
		[InlineData("Tavern_2", true, true, true)]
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
			// The Bakery's cloudberry chest, apart from the households' delivered cloudberries
			int bakery = plan.Items.FindAll((CityPlan.Item item) => item.Stock != null && item.Stock.Entries.Exists((CityStock.Entry entry) => entry.Item == "Cloudberry" && !entry.Household)).Count;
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
			Assert.Equal("piece_banner05", CityColors.BannerFor("piece_banner09", green));
		}

		/// <summary>
		/// Checks that green is never picked while a city named Arendelle holds it - not while other schemes are free, nor
		/// once they're all taken - and is picked like any other while none does
		/// </summary>
		[Fact]
		public void KeepsGreenForArendelle()
		{
			Assert.Equal("green", CityColors.Schemes[CityColors.Green].Name);
			for (int seed = 0; seed < 20; seed++)
			{
				System.Func<int, int> pick = CityLayoutTests.Seeded(seed);
				Assert.NotEqual(CityColors.Green, CityColors.Pick(new List<int> { CityColors.Green }, pick, true));
				Assert.NotEqual(CityColors.Green, CityColors.Pick(new List<int> { 0, 1, 2, 3, 4, 5 }, pick, true));
				Assert.NotEqual(CityColors.Green, CityColors.Pick(new List<int> { 0, 1, 3, 4, 5 }, pick, true));
			}
			Assert.Equal(CityColors.Green, CityColors.Pick(new List<int> { 0, 1, 3, 4, 5 }, CityLayoutTests.Seeded(1)));
		}

		/// <summary>
		/// Checks that only Arendelle, in any case and with spaces around it, is the city that's always green
		/// </summary>
		[Fact]
		public void FindsTheGreenCity()
		{
			Assert.True(CityColors.IsGreenCity("Arendelle"));
			Assert.True(CityColors.IsGreenCity(" arendelle "));
			Assert.False(CityColors.IsGreenCity("Arendell"));
			Assert.False(CityColors.IsGreenCity(""));
			Assert.False(CityColors.IsGreenCity(null));
		}

		/// <summary>
		/// Checks that a city's NPC vikings besides its Jarl come spread through the rest, as many as wanted
		/// </summary>
		[Theory]
		[InlineData(15)]
		[InlineData(5)]
		public void SpreadsNPCs(int wanted)
		{
			int npcs = 0;
			int longestRun = 0;
			int run = 0;
			int total = CityKind.Plains.Population - 1;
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

		/// <summary>
		/// Checks which of a design's pieces stand at one of its edges - on its ground, at or just inside the outermost
		/// spot on that side, not a row in or up a floor
		/// </summary>
		[Fact]
		public void TellsAPieceAtTheEdge()
		{
			// The design's edge stands 10 meters out to the east and 6 to the south
			Vector2 east = new Vector2(1f, 0f);
			Vector2 south = new Vector2(0f, -1f);
			Assert.True(CityPlan.AtEdge(new Vector3(10f, 0f, 2f), 10f, east));
			Assert.True(CityPlan.AtEdge(new Vector3(9.5f, 0.11f, 2f), 10f, east));
			Assert.False(CityPlan.AtEdge(new Vector3(8.5f, 0f, 2f), 10f, east));
			Assert.False(CityPlan.AtEdge(new Vector3(10f, 2f, 2f), 10f, east));
			Assert.False(CityPlan.AtEdge(new Vector3(-10f, 0f, 2f), 10f, east));
			Assert.True(CityPlan.AtEdge(new Vector3(0f, 0f, -6f), 6f, south));
			Assert.Equal(0.5f, CityPlan.EdgeHalf("wood_floor_1x1"));
			Assert.Equal(1f, CityPlan.EdgeHalf("stone_stair"));
			Assert.Equal(1f, CityPlan.EdgeHalf("wood_stair"));
			Assert.Equal(0f, CityPlan.EdgeHalf("wood_floor"));
		}

		/// <summary>
		/// Checks that a design's edges stand at its floors, stairs and low walls - not at a roof, beam or arch overhead,
		/// or a pole, sign, lantern or torch standing out past them - so the stairs at the front and back of a hall with
		/// eaves and a signpost are at its edges, while floors behind its side walls aren't
		/// </summary>
		[Fact]
		public void FindsTheEdgesPastWhatsOverhead()
		{
			List<VillageBlueprints.Part> parts = new List<VillageBlueprints.Part>
			{
				new VillageBlueprints.Part { Prefab = "wood_floor", Position = new Vector3(0f, 0f, 0f) },
				new VillageBlueprints.Part { Prefab = "stone_stair", Position = new Vector3(0f, 0f, 7f) },
				new VillageBlueprints.Part { Prefab = "stone_stair", Position = new Vector3(0f, 0f, -7f) },
				new VillageBlueprints.Part { Prefab = "wood_floor_1x1", Position = new Vector3(-5.5f, 0f, 0f) },
				new VillageBlueprints.Part { Prefab = "stone_wall_2x1", Position = new Vector3(-7f, 0.75f, 0f) },
				new VillageBlueprints.Part { Prefab = "stone_wall_2x1", Position = new Vector3(-7f, 2.75f, 0f) },
				new VillageBlueprints.Part { Prefab = "wood_floor_1x1", Position = new Vector3(6f, 3.3f, 0f) },
				new VillageBlueprints.Part { Prefab = "wood_beam_45", Position = new Vector3(0f, 5f, 8f) },
				new VillageBlueprints.Part { Prefab = "wood_beam_45", Position = new Vector3(0f, 5f, -8f) },
				new VillageBlueprints.Part { Prefab = "stone_arch", Position = new Vector3(0f, 5.75f, 7.5f) },
				new VillageBlueprints.Part { Prefab = "wood_wall_roof_top", Position = new Vector3(0f, 9.5f, 8f) },
				new VillageBlueprints.Part { Prefab = "wood_pole2", Position = new Vector3(1f, 1f, 8f) },
				new VillageBlueprints.Part { Prefab = "sign", Position = new Vector3(0.3f, 1.75f, 8f) },
				new VillageBlueprints.Part { Prefab = "piece_dvergr_lantern_pole", Position = new Vector3(-2f, 3f, 8.2f) },
				new VillageBlueprints.Part { Prefab = "piece_walltorch", Position = new Vector3(8f, 1f, 0f) }
			};
			float[] outers = CityPlan.EdgeOuters(parts, new Vector2(10f, 10f));
			Assert.Equal(7f, outers[0]);
			Assert.Equal(7f, outers[2]);
			Assert.Equal(7f, outers[3]);
			// The upper floor and the torch don't bound the east, leaving the ground floor's middle
			Assert.Equal(0f, outers[1]);
			Assert.True(CityPlan.AtEdge(new Vector3(0f, 0f, 7f), outers[0], new Vector2(0f, 1f)));
			Assert.True(CityPlan.AtEdge(new Vector3(0f, 0f, -7f), outers[2], new Vector2(0f, -1f)));
			Assert.False(CityPlan.AtEdge(new Vector3(-5.5f, 0f, 0f), outers[3], new Vector2(-1f, 0f)));
			// A design with nothing bounding its edges goes by its footprint
			float[] bare = CityPlan.EdgeOuters(new List<VillageBlueprints.Part> { new VillageBlueprints.Part { Prefab = "sign", Position = new Vector3(0f, 1f, 0f) } }, new Vector2(4f, 3f));
			Assert.Equal(4f - VillageBlueprints.FootprintMargin, bare[1]);
			Assert.Equal(3f - VillageBlueprints.FootprintMargin, bare[2]);
		}

		/// <summary>
		/// Checks that every path from a floor or stair at a design's edge starts at one of those pieces, ends just onto
		/// a road, and crosses no other building's ground on the way, and that the plaza's floors at its edges have them
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		public void EdgePathsMeetTheRoads(int seed)
		{
			CityPlan plan = Make(seed);
			Assert.NotEmpty(plan.EdgePaths);
			Assert.Contains(plan.EdgePaths, (CityPlan.EdgePath path) => plan.Layout.PlazaRoad.Contains(path.From));
			foreach (CityPlan.EdgePath path in plan.EdgePaths)
			{
				bool piece = plan.Items.Exists((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Piece && CityPlan.EdgeHalf(item.Part.Prefab) == path.Half && Vector2.Distance(new Vector2(item.Position.x, item.Position.z), path.From) < 0.01f);
				bool marked = plan.DirtSquares.Exists((CityPlan.GroundSquare square) => Vector2.Distance(square.Center, path.From) < 0.01f) || plan.PavedSquares.Exists((CityPlan.GroundSquare square) => Vector2.Distance(square.Center, path.From) < 0.01f);
				Assert.True(piece || marked, "Seed " + seed + ": no floor, stair or marked square at " + path.From);
				Assert.True(Vector2.Distance(path.From, path.To) <= CityPlan.EdgePathFarthest + 1f);
				Assert.True(plan.OnStoneRoad(Vector2.MoveTowards(path.To, path.From, 0.5f)), "Seed " + seed + ": the path from " + path.From + " ends off the roads at " + path.To);
				foreach (CityLayout.Placed placed in plan.Layout.Buildings)
				{
					if (placed.Box.Contains(path.From))
					{
						continue;
					}
					for (float t = 0f; t <= 1f; t += 0.05f)
					{
						Assert.False(placed.Box.Contains(Vector2.Lerp(path.From, path.To, t)), "Seed " + seed + ": the path from " + path.From + " crosses the building at " + placed.Center);
					}
				}
			}
		}

		/// <summary>
		/// Checks that a road's lanterns on one side stand every spacing from the start past the offset, none past the
		/// end, and none on a road too short for one
		/// </summary>
		[Fact]
		public void SpacesRoadLanterns()
		{
			Assert.Equal(new List<float> { 20f, 30f, 40f }, CityPlan.RoadLanternSpots(20f, 45f, 10f, 0f));
			Assert.Equal(new List<float> { 25f, 35f, 45f }, CityPlan.RoadLanternSpots(20f, 45f, 10f, 5f));
			Assert.Equal(new List<float> { 20f, 30f }, CityPlan.RoadLanternSpots(20f, 30f, 10f, 0f));
			Assert.Empty(CityPlan.RoadLanternSpots(20f, 24f, 10f, 5f));
			Assert.Empty(CityPlan.RoadLanternSpots(20f, 45f, 0f, 0f));
		}

		/// <summary>
		/// Checks that the gate's roads get Dvergr pole lanterns between the road around the plaza and the ring road,
		/// beside the road rather than on it, outside every building, out from in front of its doors and clear of the
		/// city's other things and lanterns, and that no other road gets any
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		public void LightsTheGateRoads(int seed)
		{
			CityPlan plan = Make(seed);
			List<CityPlan.Item> lanterns = plan.Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Prefab && item.Prefab == CityColors.PoleLanternPrefab);
			List<CityLayout.Road> gateRoads = plan.Walls.Roads.FindAll((CityLayout.Road road) => road.Gate && road.Side >= 0);
			Assert.NotEmpty(gateRoads);
			Assert.NotEmpty(lanterns);
			foreach (CityLayout.Road road in gateRoads)
			{
				Vector2 direction = CityLayout.Sides[road.Side];
				Vector2 across = new Vector2(Mathf.Abs(direction.y), Mathf.Abs(direction.x));
				float from = CityLayout.Reach(plan.Layout.PlazaRoad, road.Side);
				float to = CityLayout.Reach(plan.Walls.RingInner, road.Side);
				List<CityPlan.Item> mine = lanterns.FindAll((CityPlan.Item item) => road.Box.Grow(CityPlan.RoadLanternOut + 0.01f).Contains(new Vector2(item.Position.x, item.Position.z)));
				foreach (CityPlan.Item item in mine)
				{
					Vector2 spot = new Vector2(item.Position.x, item.Position.z);
					float along = Vector2.Dot(spot, direction);
					Assert.InRange(along, from, to);
					Assert.Equal(road.Width / 2f + CityPlan.RoadLanternOut, Mathf.Abs(Vector2.Dot(spot, across) - Vector2.Dot(road.Box.Center, across)), 3);
				}
			}
			foreach (CityPlan.Item lantern in lanterns.FindAll((CityPlan.Item item) => item.Building < 0))
			{
				Vector2 spot = new Vector2(lantern.Position.x, lantern.Position.z);
				Assert.Contains(gateRoads, (CityLayout.Road road) => road.Box.Grow(CityPlan.RoadLanternOut + 0.01f).Contains(spot));
				Assert.False(plan.OnRoad(spot), "Seed " + seed + ": a lantern stands on a road or path at " + spot);
				foreach (KeyValuePair<Vector2, Vector2> path in plan.DoorPaths)
				{
					Assert.False(CityPlan.NearSegment(spot, path.Key, path.Value, CityPlan.RoadLanternEntranceClear - 0.01f), "Seed " + seed + ": a lantern at " + spot + " stands in front of the door at " + path.Key);
				}
				foreach (CityLayout.Placed placed in plan.Layout.Buildings)
				{
					Assert.False(placed.Box.Contains(spot), "Seed " + seed + ": a lantern stands in the building at " + placed.Center);
				}
				foreach (CityPlan.Item other in plan.Items)
				{
					if (other.Position == lantern.Position)
					{
						continue;
					}
					float apart = (CityPlan.IsLantern(other) ? CityPlan.RoadLanternApart : CityPlan.RoadLanternClear);
					Assert.True(Vector2.Distance(new Vector2(other.Position.x, other.Position.z), spot) >= apart - 0.01f, "Seed " + seed + ": a lantern at " + spot + " stands beside a " + (other.Prefab ?? other.Part?.Prefab));
				}
			}
		}
	}
}
