using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a city's farm in the Meadows is laid out, where it can stand and how its fields join the city's
	/// </summary>
	public class CityOutpostTests
	{
		private const float Water = 30f;

		/// <summary>
		/// Lays out a farm with the spacing its crops have in the game, about
		/// </summary>
		/// <returns>The layout</returns>
		private static CityOutpost.Layout Lay()
		{
			return(CityOutpost.Lay((string crop) => (crop == "Kale") ? 1f : 0.85f));
		}

		/// <summary>
		/// Gets the ground a field takes, its fence included
		/// </summary>
		/// <param name="bed">The field</param>
		/// <returns>Its ground, from the farm's middle</returns>
		private static Rect Ground(CityOutpost.Bed bed)
		{
			// Turned a quarter, a field lies along the aisle
			Vector2 half = new Vector2(bed.Half.y, bed.Half.x) + Vector2.one * FarmPlots.FenceReach;
			return(new Rect(bed.Center - half, half * 2f));
		}

		/// <summary>
		/// Makes a world that's flat Meadows everywhere, 5 meters over the water
		/// </summary>
		/// <returns>The world</returns>
		private static CityOutpostSites.World Flat()
		{
			return(new CityOutpostSites.World
			{
				Water = Water,
				Height = (float x, float z) => Water + 5f,
				Biome = (float x, float z) => Heightmap.Biome.Meadows
			});
		}

		/// <summary>
		/// Checks that the fields, the portal, the building's ground and the aisle keep clear of each other, inside the
		/// ground that's leveled
		/// </summary>
		[Fact]
		public void KeepsEverythingApart()
		{
			CityOutpost.Layout layout = Lay();
			List<Rect> grounds = layout.Beds.ConvertAll(Ground);
			grounds.Add(new Rect(layout.Building - Vector2.one * CityOutpost.BuildingSize / 2f, Vector2.one * CityOutpost.BuildingSize));
			grounds.Add(new Rect(layout.Portal - Vector2.one * 1.5f, Vector2.one * 3f));
			Assert.Equal(CityOutpost.Fields.Length + 2, grounds.Count);
			for (int i = 0; i < grounds.Count; i++)
			{
				Assert.InRange(grounds[i].xMin, -layout.Half.x, layout.Half.x);
				Assert.InRange(grounds[i].xMax, -layout.Half.x, layout.Half.x);
				Assert.InRange(grounds[i].yMin, -layout.Half.y, layout.Half.y);
				Assert.InRange(grounds[i].yMax, -layout.Half.y, layout.Half.y);
				for (int j = i + 1; j < grounds.Count; j++)
				{
					Assert.False(grounds[i].Overlaps(grounds[j]), i + " overlaps " + j);
				}
			}
			foreach (CityOutpost.Bed bed in layout.Beds)
			{
				Assert.True(Mathf.Abs(bed.Center.y) - bed.Half.x - FarmPlots.FenceReach >= CityOutpost.AisleWidth / 2f - 0.01f);
			}
		}

		/// <summary>
		/// Checks that each field's gate opens onto the aisle
		/// </summary>
		[Fact]
		public void GatesFaceTheAisle()
		{
			foreach (CityOutpost.Bed bed in Lay().Beds)
			{
				FarmPlots.Section gate = FarmPlots.Fence(bed.Half).Find((FarmPlots.Section section) => section.Gate);
				Assert.True(gate.Gate);
				Vector3 at = FarmPlots.Turn(new Vector3(gate.Local.x, 0f, gate.Local.y), bed.Yaw);
				Assert.Equal(CityOutpost.AisleWidth / 2f + FarmPlots.FenceReach, Mathf.Abs(bed.Center.y + at.z), 3);
			}
		}

		/// <summary>
		/// Checks that the fields grow as many plants as the plan has, each inside its fence
		/// </summary>
		[Fact]
		public void GrowsThePlansPlants()
		{
			Vector3 site = new Vector3(1000f, 35f, -500f);
			Dictionary<string, int> plants = new Dictionary<string, int>();
			CityOutpost.Layout layout = Lay();
			List<CityFarms.FieldRecord> records = CityOutpost.Records(layout, site);
			for (int i = 0; i < records.Count; i++)
			{
				Rect ground = Ground(layout.Beds[i]);
				for (int quarter = 0; quarter < CityFields.Quarters; quarter++)
				{
					List<Vector3> spots = CityFields.SpotsIn(records[i], quarter);
					Assert.NotEmpty(spots);
					plants.TryGetValue(records[i].Crop, out int count);
					plants[records[i].Crop] = count + spots.Count;
					Assert.All(spots, (Vector3 spot) => Assert.True(ground.Contains(new Vector2(spot.x - site.x, spot.z - site.z))));
				}
			}
			Assert.Equal(49, plants["Poteitr"]);
			Assert.Equal(49, plants["Oats"]);
			Assert.Equal(72, plants["Kale"]);
		}

		/// <summary>
		/// Checks that the farm's fields go in beside the city's own, in place of any it had before
		/// </summary>
		[Fact]
		public void NotesItsFieldsBesideTheCitys()
		{
			List<CityFarms.FieldRecord> farm = CityOutpost.Records(Lay(), new Vector3(10f, 35f, 20f));
			List<CityFarms.FieldRecord> city = new List<CityFarms.FieldRecord> { new CityFarms.FieldRecord { Crop = "Onion", Side = 2 } };
			List<CityFarms.FieldRecord> all = CityOutpost.WithFarm(CityOutpost.WithFarm(city, farm), farm);
			Assert.Equal(1 + farm.Count, all.Count);
			Assert.Equal("Onion", all[0].Crop);
		}

		/// <summary>
		/// Checks that a farm built on any day of the rotation has the quarter ready that day grown, and the one ready the
		/// next day the oldest of the rest
		/// </summary>
		[Fact]
		public void StartsInStepWithTheCity()
		{
			for (int day = 0; day < CityFields.Quarters * 2; day++)
			{
				int ready = CityFields.ReadyQuarter(day, 0);
				Assert.True(CityFields.GrownAtStart(CityOutpost.StartsLike(ready, ready)));
				float age = float.MaxValue;
				for (int later = 1; later < CityFields.Quarters; later++)
				{
					int like = CityOutpost.StartsLike(CityFields.ReadyQuarter(day + later, 0), ready);
					Assert.False(CityFields.GrownAtStart(like));
					Assert.True(CityFields.StartAge(like) < age);
					age = CityFields.StartAge(like);
				}
			}
		}

		/// <summary>
		/// Checks what counts as at the farm, and that a city with none has nothing at it
		/// </summary>
		[Fact]
		public void KnowsWhatsAtTheFarm()
		{
			Vector3 site = new Vector3(1000f, 35f, 0f);
			Assert.True(CityOutpost.IsAt(site, new Vector3(1020f, 90f, 10f)));
			Assert.False(CityOutpost.IsAt(site, new Vector3(1000f + CityOutpost.Reach + 1f, 35f, 0f)));
			Assert.False(CityOutpost.IsAt(Vector3.zero, Vector3.zero));
		}

		/// <summary>
		/// Checks that flat Meadows takes a farm
		/// </summary>
		[Fact]
		public void TakesFlatMeadows()
		{
			CityOutpostSites.Survey survey = CityOutpostSites.Measure(new Vector2(700f, 0f), Lay().Half, Flat());
			Assert.True(survey.Fits);
			Assert.Equal(Water + 5f, survey.Level, 3);
			Assert.Equal(0f, survey.Rise, 3);
		}

		/// <summary>
		/// Checks that nobody sets out for the farm too late to work there before it's time to go home
		/// </summary>
		[Fact]
		public void KeepsTheWorkToTheDay()
		{
			Assert.True(CityOutpost.SetsOut(7f));
			Assert.False(CityOutpost.DayOver(7f));
			Assert.False(CityOutpost.SetsOut(CityOutpost.LastTripHour));
			Assert.False(CityOutpost.DayOver(CityOutpost.LastTripHour));
			Assert.True(CityOutpost.DayOver(CityOutpost.HomeHour));
		}

		/// <summary>
		/// Checks that seeds are brought to the farm's chest only once it's low, and fill it up
		/// </summary>
		/// <param name="held">How many the farm's chest holds</param>
		/// <param name="brought">How many are brought</param>
		[Theory]
		[InlineData(0, 50)]
		[InlineData(19, 31)]
		[InlineData(20, 0)]
		[InlineData(80, 0)]
		public void BringsSeedsWhenLow(int held, int brought)
		{
			Assert.Equal(brought, CityOutpost.SeedsToBring(held));
		}

		/// <summary>
		/// Checks that seeds are left at the farm until its chest has enough, and the rest go home
		/// </summary>
		/// <param name="held">How many the farm's chest holds</param>
		/// <param name="carried">How many are carried</param>
		/// <param name="left">How many are left</param>
		[Theory]
		[InlineData(0, 30, 30)]
		[InlineData(40, 30, 10)]
		[InlineData(50, 30, 0)]
		[InlineData(70, 30, 0)]
		public void LeavesSeedsTheFarmNeeds(int held, int carried, int left)
		{
			Assert.Equal(left, CityOutpost.SeedsToLeave(held, carried));
		}

		/// <summary>
		/// Checks that the portal's spares are topped up in the farm's chest, and nothing it doesn't keep is left there
		/// </summary>
		/// <param name="kept">How many the farm's chest keeps</param>
		/// <param name="held">How many it holds</param>
		/// <param name="carried">How many are carried</param>
		/// <param name="left">How many are left</param>
		[Theory]
		[InlineData(20, 0, 20, 20)]
		[InlineData(20, 15, 20, 5)]
		[InlineData(20, 20, 20, 0)]
		[InlineData(0, 0, 20, 0)]
		public void LeavesSparesTheFarmKeeps(int kept, int held, int carried, int left)
		{
			Assert.Equal(left, CityOutpost.ToLeave(kept, held, carried));
		}

		/// <summary>
		/// Checks that adding a sign's price to a portal's lists each item once
		/// </summary>
		[Fact]
		public void AddsCostsUp()
		{
			List<KeyValuePair<string, int>> portal = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("FineWood", 20), new KeyValuePair<string, int>("Wood", 1) };
			List<KeyValuePair<string, int>> sign = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Wood", 2), new KeyValuePair<string, int>("Coal", 1) };
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("FineWood", 20), new KeyValuePair<string, int>("Wood", 3), new KeyValuePair<string, int>("Coal", 1) }, PieceCosts.Sum(portal, sign));
			Assert.Equal(2, portal.Count);
		}

		/// <summary>
		/// Checks that a farm stays out of the water, off steep ground and out of other biomes
		/// </summary>
		[Fact]
		public void TurnsDownBadGround()
		{
			Vector2 half = Lay().Half;
			CityOutpostSites.World low = Flat();
			low.Height = (float x, float z) => Water + ((x > 10f) ? 1f : 2.5f);
			Assert.False(CityOutpostSites.Measure(Vector2.zero, half, low).Fits);
			CityOutpostSites.World steep = Flat();
			steep.Height = (float x, float z) => Water + 20f + x * 0.3f;
			Assert.False(CityOutpostSites.Measure(Vector2.zero, half, steep).Fits);
			CityOutpostSites.World edge = Flat();
			edge.Biome = (float x, float z) => ((x > half.x - 1f) ? Heightmap.Biome.BlackForest : Heightmap.Biome.Meadows);
			Assert.False(CityOutpostSites.Measure(Vector2.zero, half, edge).Fits);
		}

		/// <summary>
		/// Checks that the flattest free spot is picked
		/// </summary>
		[Fact]
		public void PicksTheFlattestFreeSpot()
		{
			List<CityOutpostSites.Survey> found = new List<CityOutpostSites.Survey>
			{
				new CityOutpostSites.Survey { Spot = new Vector2(1f, 0f), Fits = true, Rise = 1.5f },
				new CityOutpostSites.Survey { Spot = new Vector2(2f, 0f), Fits = true, Rise = 0.2f },
				new CityOutpostSites.Survey { Spot = new Vector2(3f, 0f), Fits = true, Rise = 0.7f }
			};
			Assert.True(CityOutpostSites.Pick(found, (Vector2 spot) => spot.x != 2f, out CityOutpostSites.Survey picked));
			Assert.Equal(3f, picked.Spot.x);
			Assert.False(CityOutpostSites.Pick(found, (Vector2 spot) => false, out picked));
		}
	}
}
