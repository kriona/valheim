using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the harbor vv_tryharbor builds with every building made so far
	/// </summary>
	public class HarborTryCommandTests
	{
		/// <summary>
		/// How far the ground is loaded from a player at the least, in meters - two zones past the one they're in, at the
		/// game's original simulation distance
		/// </summary>
		private const float Loaded = 128f;

		/// <summary>
		/// Gives the water a boat needs, out from the deck by x and along it either way by y, in meters, as
		/// MISTLANDS_CITIES.md lists it
		/// </summary>
		/// <param name="text">A sign's text</param>
		/// <returns>The water, or null when it names no boat</returns>
		private static Vector2? Room(string text)
		{
			return((text == "Karve") ? new Vector2(9f, 5f) : ((text == "Longship") ? new Vector2(10f, 11.5f) : ((text == "Drakkar") ? new Vector2(16f, 18f) : (Vector2?)null)));
		}

		/// <summary>
		/// Lays the harbor out
		/// </summary>
		/// <param name="plots">Set to its buildings</param>
		/// <param name="bridges">Set to its bridges</param>
		/// <param name="spare">How much more water each boat gets every way, in meters</param>
		/// <returns>The layout</returns>
		internal static HarborTryLayout Harbor(out List<HarborPlot> plots, out HarborBridges bridges, float spare = 0f)
		{
			Dictionary<string, List<VillageBlueprints.Part>> parts = HarborTryCommand.FullHarbor.Select((HarborTryCommand.Place place) => place.Building).Concat(new[] { "Bridge", "Bridge_Crossroads" }).ToDictionary((string name) => name, HarborTryCommand.ReadParts);
			plots = HarborTryCommand.Plots(parts, HarborTryCommand.FullHarbor, (string text) => Room(text) + Vector2.one * spare);
			return(HarborTryLayout.Joined(plots, parts["Bridge"], parts["Bridge_Crossroads"], (string text) => Room(text) != null, out bridges));
		}

		/// <summary>
		/// Checks that every building stands where it's put, clear of the others, and is reached by bridges that hold up,
		/// even with boats a little larger than they're listed as
		/// </summary>
		/// <param name="spare">How much larger, in meters</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(0.5f)]
		public void JoinsEveryBuilding(float spare)
		{
			HarborTryLayout layout = Harbor(out List<HarborPlot> plots, out HarborBridges bridges, spare);
			for (int i = 1; i < plots.Count; i++)
			{
				HarborTryCommand.Place place = HarborTryCommand.FullHarbor[i];
				Assert.Equal(place.Low, plots[i].Low);
				Assert.True(Vector3.Distance(plots[i].Turn * Vector3.forward, HarborPlot.WayOf(place.Quarters)) < 0.001f, place.Building + " was turned");
				for (int j = 0; j < i; j++)
				{
					Assert.False(plots[i].Covered.Overlaps(plots[j].Covered), place.Building + " is too near " + HarborTryCommand.FullHarbor[j].Building);
				}
			}
			Assert.Empty(bridges.Unreached);
			Assert.Empty(HarborSupport.Breaking(layout.Parts));
		}

		/// <summary>
		/// Checks that losing a tile of a bridge cuts off no building with two places for one, but for a tile by the Gate,
		/// which has one place and cuts off the rest
		/// </summary>
		[Fact]
		public void ReachesBuildingsTwoWays()
		{
			Harbor(out List<HarborPlot> plots, out HarborBridges bridges);
			foreach (HarborBridges.Tile tile in bridges.Tiles)
			{
				List<int> cut = bridges.CutOffWithout(tile.Spot);
				Assert.True(cut.Count == plots.Count - 1 || cut.TrueForAll((int building) => plots[building].Doors(building).Count == 1), "Losing " + tile.Spot + " cuts off " + string.Join(", ", cut.Select((int building) => HarborTryCommand.FullHarbor[building].Building)));
			}
		}

		/// <summary>
		/// Checks that all 13 boats have a way out between the pieces themselves
		/// </summary>
		[Fact]
		public void EveryBoatHasAWayOut()
		{
			HarborTryLayout layout = Harbor(out List<HarborPlot> _, out HarborBridges _);
			Assert.Equal(13, layout.Berths.Count);
			Assert.Empty(layout.Lanes(Room, (Vector3 spot) => true).ShutIn());
		}

		/// <summary>
		/// Checks that the harbor and its boats are all near enough to the end of the Gate's deck by the shore that the
		/// ground there is loaded
		/// </summary>
		[Fact]
		public void StaysOnLoadedGround()
		{
			HarborTryLayout layout = Harbor(out List<HarborPlot> plots, out HarborBridges _);
			Vector3 gate = new Vector3(plots[0].Spot.x, 0f, layout.Shore);
			foreach (VillageBlueprints.Part part in layout.Parts)
			{
				Assert.InRange(new Vector2(part.Position.x - gate.x, part.Position.z - gate.z).magnitude, 0f, Loaded);
			}
			foreach (HarborTryLayout.Berth berth in layout.Berths)
			{
				Vector3 outer = berth.Edge + berth.Outward * Room(berth.Boat).Value.x;
				Assert.InRange(new Vector2(outer.x - gate.x, outer.z - gate.z).magnitude, 0f, Loaded);
			}
		}

		/// <summary>
		/// Checks that a shore is only taken where the water is deep enough for the boats
		/// </summary>
		[Fact]
		public void FindsAShoreDeepEnoughForItsBoats()
		{
			HarborTryLayout layout = HarborTryLayout.Alone(HarborTryCommand.ReadParts("Gate"), null, (string text) => false);
			const float Water = 30f;
			// A beach whose sea bed levels off 3 meters down
			System.Func<Vector3, float?> ground = (Vector3 point) => Water - Mathf.Clamp(point.z * 0.1f, -1.5f, 3f);
			Vector3 player = new Vector3(0f, 0f, -10f);
			bool Fits(float draft)
			{
				layout.Moored.Clear();
				layout.Moored.Add(new HarborTryLayout.Hull { Min = new Vector3(0f, 0f, -60f), Max = new Vector3(5f, 0f, -50f), Draft = draft });
				return(HarborSite.OnShore(layout, ground, ground, new List<Vector3> { player }, player, Vector3.forward, Water, Water + HarborDeck.DeckAbove, out Vector3 _, out Quaternion _));
			}
			Assert.True(Fits(2f));
			Assert.False(Fits(4f));
		}

		/// <summary>
		/// Makes a world with a coast flat enough to walk up along x = 0, the water to its east running north and south to
		/// the ocean
		/// </summary>
		/// <param name="width">How far it is over the water to the land on the other side, in meters</param>
		/// <param name="layout">Set to the harbor, its boats' water in Moored</param>
		/// <returns>The world, with the whole harbor to have room for</returns>
		private static HarborSites.World Coast(float width, out HarborTryLayout layout)
		{
			const float Water = 30f;
			HarborTryLayout harbor = Harbor(out List<HarborPlot> _, out HarborBridges _);
			foreach (HarborTryLayout.Berth berth in harbor.Berths)
			{
				Vector2 room = Room(berth.Boat).Value;
				Vector3 along = new Vector3(Mathf.Abs(berth.Outward.z), 0f, Mathf.Abs(berth.Outward.x)) * room.y;
				Vector3 outer = berth.Edge + berth.Outward * room.x;
				harbor.Moored.Add(new HarborTryLayout.Hull { Min = Vector3.Min(berth.Edge, outer) - along, Max = Vector3.Max(berth.Edge, outer) + along, Draft = 2.5f });
			}
			layout = harbor;
			HarborLanes lanes = harbor.Lanes(Room, (Vector3 spot) => true);
			System.Func<float, float, float> height = (float x, float z) => Water - Mathf.Clamp(Mathf.Min(x, width - x) * 0.1f, -3f, 10f);
			return(new HarborSites.World
			{
				Water = Water,
				Height = height,
				Ground = height,
				Biome = (float x, float z) => ((Mathf.Abs(z) < 400f) ? Heightmap.Biome.Mistlands : Heightmap.Biome.Ocean),
				Boils = (float x, float z) => false,
				Harbor = harbor,
				Sails = (Vector3 origin, Quaternion turn) => lanes.Open((Vector2 at) => IsDeep(height, origin + turn * new Vector3(at.x, 0f, at.y)))
			});
		}

		/// <summary>
		/// Checks whether the water at a point of a test world is deep enough for any of the boats
		/// </summary>
		/// <param name="height">Gives the ground's height, by x and z</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		private static bool IsDeep(System.Func<float, float, float> height, Vector3 point)
		{
			return(height(point.x, point.z) <= 30f - 2.5f);
		}

		/// <summary>
		/// Checks that a boat's lane found in open water only counts where it's deep enough all along
		/// </summary>
		[Fact]
		public void ChecksLanesAgainstOtherWater()
		{
			HarborTryLayout layout = Harbor(out List<HarborPlot> _, out HarborBridges _);
			HarborLanes lanes = layout.Lanes(Room, (Vector3 spot) => true);
			Vector2 end = lanes.Stretches()[0].To;
			Assert.True(lanes.Open((Vector2 at) => true));
			Assert.False(lanes.Open((Vector2 at) => Vector2.Distance(at, end) > 1f));
		}

		/// <summary>
		/// Checks that a place is looked at from the layout's farthest corner in, its boats' water as deep as they need
		/// </summary>
		[Fact]
		public void ProbesTheFarthestFirst()
		{
			Coast(1000f, out HarborTryLayout layout);
			Vector3 foot = HarborSite.StairsFoot(layout).Value;
			foot.y = 0f;
			List<KeyValuePair<Vector3, float>> probes = layout.Probes(foot);
			Assert.Equal((layout.InWater.Count + layout.Moored.Count) * 4, probes.Count);
			Assert.Equal(layout.Moored.Count * 4, probes.Count((KeyValuePair<Vector3, float> probe) => probe.Value == layout.Deepest()));
			for (int i = 1; i < probes.Count; i++)
			{
				Assert.True(Vector3.Distance(probes[i].Key, foot) <= Vector3.Distance(probes[i - 1].Key, foot) + 0.001f);
			}
		}

		/// <summary>
		/// Checks that a spot the scan finds has room for the whole harbor, and that the command builds it there for a
		/// player standing where the scan says to
		/// </summary>
		[Fact]
		public void BuildsWhereTheScanSaysTo()
		{
			HarborSites.World world = Coast(1000f, out HarborTryLayout layout);
			HarborSites.Survey survey = HarborSites.Measure(new Vector2(75f, 0f), HarborSites.DefaultReach, world);
			Assert.Null(survey.Failed);
			Assert.True(Vector2.Distance(survey.Harbor, survey.Spot) <= HarborSites.DefaultReach / 2f);
			System.Func<Vector3, float?> ground = (Vector3 point) => world.Height(point.x, point.z);
			Vector3 player = new Vector3(survey.Stand.x, 0f, survey.Stand.y);
			Assert.Equal(new Vector2(Mathf.Round(player.x), Mathf.Round(player.z)), survey.Stand);
			Assert.True(HarborSite.OnShore(layout, ground, ground, new List<Vector3> { player }, player, Vector3.right, world.Water, world.Water + HarborDeck.DeckAbove, out Vector3 origin, out Quaternion turn, world.Sails));
			Assert.Empty(layout.Lanes(Room, (Vector3 spot) => IsDeep(world.Ground, origin + turn * spot)).ShutIn());
			Assert.False(HarborTryLayout.Covers(player, origin, turn, layout.Min, layout.Max));
			Vector3 stairs = origin + turn * HarborSite.StairsFoot(layout).Value;
			Assert.InRange(new Vector2(stairs.x - player.x, stairs.z - player.z).magnitude, 0f, HarborSite.Reach);
		}

		/// <summary>
		/// Checks that the scan turns down a channel with room for the Gate but not the whole harbor, and a shore where a
		/// boat has no way out
		/// </summary>
		[Fact]
		public void TurnsDownAShoreWithoutRoom()
		{
			HarborSites.World world = Coast(100f, out HarborTryLayout _);
			Vector2 spot = new Vector2(50f, 0f);
			Assert.Contains("room for the whole harbor", HarborSites.Measure(spot, HarborSites.DefaultReach, world).Failed);
			world.Harbor = null;
			Assert.Null(HarborSites.Measure(spot, HarborSites.DefaultReach, world).Failed);
			world = Coast(1000f, out HarborTryLayout _);
			world.Sails = (Vector3 origin, Quaternion turn) => false;
			Assert.Contains("room for the whole harbor", HarborSites.Measure(new Vector2(75f, 0f), HarborSites.DefaultReach, world).Failed);
		}

		/// <summary>
		/// Checks that the ground cleared of rocks past the shore runs from the deck to the end of the way inland
		/// </summary>
		[Fact]
		public void KnowsTheWayInland()
		{
			HarborTryLayout layout = HarborTryLayout.Alone(HarborTryCommand.ReadParts("Gate"), null, (string text) => false);
			HarborTryLayout.Box landing = layout.Landing().Value;
			Vector3 foot = HarborSite.StairsFoot(layout).Value;
			Assert.Equal(layout.Shore, landing.Min.z, 3);
			Assert.Equal(foot.z - HarborStairs.HalfRun + HarborLanding.Inland, landing.Max.z, 3);
			Assert.Equal(foot.x, (landing.Min.x + landing.Max.x) / 2f, 3);
			Assert.Null(HarborTryLayout.Alone(HarborTryCommand.ReadParts("Base_2x2"), null, (string text) => false).Landing());
		}

		/// <summary>
		/// Checks that the boats' lanes are listed whole, each starting at its berth
		/// </summary>
		[Fact]
		public void ListsTheBoatsWaysOut()
		{
			HarborTryLayout layout = Harbor(out List<HarborPlot> _, out HarborBridges _);
			List<HarborLanes.Stretch> stretches = layout.Lanes(Room, (Vector3 spot) => true).Stretches();
			foreach (HarborTryLayout.Berth berth in layout.Berths)
			{
				Vector3 middle = berth.Edge + berth.Outward * (Room(berth.Boat).Value.x / 2f);
				Assert.Contains(stretches, (HarborLanes.Stretch stretch) => Vector2.Distance(stretch.From, new Vector2(middle.x, middle.z)) < 0.01f && stretch.Room > 0f);
			}
		}

		/// <summary>
		/// Checks which of the world's things count as rocks to clear away
		/// </summary>
		/// <param name="prefab">The prefab</param>
		/// <param name="rock">Whether it's a rock</param>
		[Theory]
		[InlineData("cliff_mistlands1", true)]
		[InlineData("cliff_mistlands1_creep", true)]
		[InlineData("rock_mistlands2", true)]
		[InlineData("HeathRockPillar", true)]
		[InlineData("giant_ribs", false)]
		[InlineData("YggaShoot1", false)]
		[InlineData("DvergrWoodPoleLarge", false)]
		public void KnowsRocks(string prefab, bool rock)
		{
			Assert.Equal(rock, HarborRocks.IsRock(prefab));
		}

		/// <summary>
		/// Checks that the ground is blended across a zone whose corners lie in different biomes, and is the biome's own in
		/// any other
		/// </summary>
		[Fact]
		public void BlendsTheGroundBetweenBiomes()
		{
			HarborGround ground = new HarborGround((float x, float z) => ((x < 0f) ? Heightmap.Biome.Mistlands : Heightmap.Biome.Ocean), (Heightmap.Biome biome, float x, float z) => ((biome == Heightmap.Biome.Mistlands) ? 40f : 20f));
			Assert.Equal(40f, ground.Height(-64f, 5f), 3);
			Assert.Equal(20f, ground.Height(64f, 5f), 3);
			Assert.Equal(30f, ground.Height(0f, 5f), 3);
			Assert.Equal(40f, ground.Height(-32f, 5f), 3);
			Assert.InRange(ground.Height(-16f, 5f), 36f, 38f);
		}

		/// <summary>
		/// Checks that the water a layout needs runs from the shore to its farthest boat
		/// </summary>
		[Fact]
		public void MeasuresTheWaterItNeeds()
		{
			HarborTryLayout layout = HarborTryLayout.Alone(HarborTryCommand.ReadParts("Gate"), null, (string text) => false);
			layout.Moored.Add(new HarborTryLayout.Hull { Min = new Vector3(layout.Max.x, 0f, -60f), Max = new Vector3(layout.Max.x + 10f, 0f, -50f) });
			Vector2 room = layout.Room();
			Assert.Equal(layout.Max.x + 10f - layout.Min.x, room.x, 3);
			Assert.Equal(layout.Shore + 60f, room.y, 3);
		}

		/// <summary>
		/// Checks that a layout no shore had room for says how much water it needs, along with what's wrong in front of
		/// the player
		/// </summary>
		[Fact]
		public void SaysHowMuchWaterItNeeds()
		{
			string problem = HarborTryCommand.NoShore("There's land there", new Vector2(179f, 114f));
			Assert.Contains("179 meters of water along the shore and 114 out from it", problem);
			Assert.EndsWith("There's land there", problem);
		}

		/// <summary>
		/// Checks how counts are written out
		/// </summary>
		[Fact]
		public void WritesOutCounts()
		{
			Assert.Equal("Karve x8, Longship x4", HarborTryCommand.Counted(new Dictionary<string, int> { { "Karve", 8 }, { "Longship", 4 } }));
		}
	}
}
