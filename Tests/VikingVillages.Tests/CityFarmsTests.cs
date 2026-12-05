using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the farms outside a city's gates are laid out
	/// </summary>
	public class CityFarmsTests
	{
		/// <summary>
		/// Checks that each gate gets a farm with everything it has - a farmhouse, every field, a pen, a windmill, a ward,
		/// two carts and a signpost - and that nothing on it overlaps anything else, the path or the other farm, or lies
		/// on the moat's side of where the farm starts
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(7)]
		[InlineData(42)]
		[InlineData(99)]
		public void LaysFarmsClearOfEachOther(int seed)
		{
			CityPlan plan = CityPlanTests.Make(seed);
			Assert.Equal(2, plan.Farms.Count);
			List<CityLayout.Box> all = new List<CityLayout.Box>();
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				Assert.Single(farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Farmhouse));
				Assert.Equal(CityFarms.Fields.Length, farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Field).Count);
				Assert.Single(farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Pen));
				Assert.Single(farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Windmill));
				Assert.Single(farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Ward));
				Assert.Equal(2, farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Cart).Count);
				Assert.Single(farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Signpost));
				float start = CityLayout.Reach(plan.Walls.Line, farm.Side) + plan.MoatTo;
				foreach (CityFarms.Thing thing in farm.Things)
				{
					Assert.False(thing.Box.Overlaps(farm.Path), thing.Kind + " is on the path");
					Assert.True(Mathf.Min(Vector2.Dot(thing.Box.Min, farm.Out), Vector2.Dot(thing.Box.Max, farm.Out)) >= start, thing.Kind + " is in the moat");
					foreach (CityLayout.Box other in all)
					{
						Assert.False(thing.Box.Overlaps(other), thing.Kind + " overlaps another thing");
					}
					all.Add(thing.Box);
				}
			}
		}

		/// <summary>
		/// Checks that each field has the plants the design asks for, inside its fence, and that a field's fence is sized
		/// so its gate falls on a section
		/// </summary>
		[Fact]
		public void PlantsFields()
		{
			CityPlan plan = CityPlanTests.Make(7);
			int onions = plan.Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Plant && item.Prefab == "Onion").Count;
			int barley = plan.Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Plant && item.Prefab == "Barley").Count;
			Assert.Equal(2 * (19 * 19 + 19 * 20 + 20 * 20 + 20 * 20), onions);
			Assert.Equal(2 * 18 * 19, barley);
			foreach (CityPlan.Item plant in plan.Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Plant))
			{
				Assert.True(plan.InField(new Vector2(plant.Position.x, plant.Position.z)));
			}
			foreach (CityFarms.FieldSize field in CityFarms.Fields)
			{
				Vector2 half = CityFarms.FenceHalf(field, CityPlanTests.Spacing);
				Assert.Equal(0f, half.y % 2f);
				Assert.True(half.x * 2f >= field.Columns * CityPlanTests.Spacing && half.y * 2f >= field.Rows * CityPlanTests.Spacing);
			}
		}

		/// <summary>
		/// Checks that a city's ground stays small enough to load at once around a player in its middle, farms and all,
		/// and that the farms' ground is level with the city's
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(42)]
		public void KeepsFarmsLevel(int seed)
		{
			CityPlan plan = CityPlanTests.Make(seed);
			float reach = Mathf.Max(-plan.Site.Min.x, plan.Site.Max.x, -plan.Site.Min.y, plan.Site.Max.y);
			// The zones within two of a player's own load, so 128 meters each way at the least
			Assert.True(reach <= 128f, "the site reaches " + reach);
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				foreach (CityFarms.Thing thing in farm.Things)
				{
					Assert.Equal(0f, plan.GroundAt(thing.Center, 5f));
				}
			}
		}

		/// <summary>
		/// Checks that a dirt path leads from each farmhouse, field, pen and windmill to its farm's stone path, ending on it,
		/// and that the dirt stops at a field's and pen's fence
		/// </summary>
		[Fact]
		public void LaysFarmPaths()
		{
			CityPlan plan = CityPlanTests.Make(42);
			int wanted = 0;
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				wanted += farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Farmhouse || thing.Kind == CityFarms.Kind.Field || thing.Kind == CityFarms.Kind.Pen || thing.Kind == CityFarms.Kind.Windmill).Count;
				foreach (CityFarms.Thing thing in farm.Things)
				{
					if (thing.Kind == CityFarms.Kind.Field)
					{
						Assert.False(plan.OnFarmPath(thing.Center));
					}
				}
			}
			Assert.Equal(wanted, plan.FarmPaths.Count);
			foreach (KeyValuePair<Vector2, Vector2> path in plan.FarmPaths)
			{
				Assert.True(plan.Farms.Exists((CityFarms.Farm farm) => farm.Path.Grow(0.01f).Contains(path.Value)));
			}
		}

		/// <summary>
		/// Checks that the fields noted on a city's anchor read back as written
		/// </summary>
		[Fact]
		public void WritesFields()
		{
			List<CityFarms.FieldRecord> fields = new List<CityFarms.FieldRecord>
			{
				new CityFarms.FieldRecord { Center = new Vector3(1f, 2f, 3f), Yaw = 90f, Crop = "Onion", Columns = 19, Rows = 20, Spacing = 0.75f, Side = 2 },
				new CityFarms.FieldRecord { Center = new Vector3(-4f, 5f, 6f), Yaw = 270f, Crop = "Flax", Columns = 5, Rows = 10, Spacing = 1f, Side = 1 }
			};
			List<CityFarms.FieldRecord> read = CityFarms.ReadFields(CityFarms.WriteFields(fields));
			Assert.Equal(fields, read);
			Assert.Empty(CityFarms.ReadFields(null));
		}
	}
}
