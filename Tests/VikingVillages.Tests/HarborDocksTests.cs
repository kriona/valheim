using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the harbor's two docks - the berths they mark, each boat's way out, and that they stand
	/// </summary>
	public class HarborDocksTests
	{
		private const string CityDock = "City_Dock";
		private const string VisitorsDock = "Visitors_Dock";

		/// <summary>
		/// Gives the water a boat needs, out from the deck by x and along it either way by y, in meters, as
		/// MISTLANDS_CITIES.md lists it
		/// </summary>
		/// <param name="text">A sign's text</param>
		/// <returns>The water, or null when it names no boat</returns>
		private static Vector2? Room(string text)
		{
			switch (text)
			{
				case "Karve":
				{
					return(new Vector2(9f, 5f));
				}
				case "Longship":
				{
					return(new Vector2(10f, 11.5f));
				}
				case "Drakkar":
				{
					return(new Vector2(16f, 18f));
				}
			}
			return(null);
		}

		/// <summary>
		/// Lays out a dock alone, with the start of a bridge at each place it marks for one
		/// </summary>
		/// <param name="name">The blueprint</param>
		/// <returns>The layout</returns>
		private static HarborTryLayout Layout(string name)
		{
			return(HarborTryLayout.Alone(HarborTryCommand.ReadParts(name), HarborTryCommand.ReadParts("Bridge"), (string text) => Room(text) != null));
		}

		/// <summary>
		/// Checks that each dock marks its berths, with a way out for every boat between the pieces themselves
		/// </summary>
		/// <param name="name">The blueprint</param>
		/// <param name="karves">How many karves it has berths for</param>
		/// <param name="longships">How many longships</param>
		/// <param name="drakkars">How many drakkars</param>
		[Theory]
		[InlineData(CityDock, 8, 2, 0)]
		[InlineData(VisitorsDock, 0, 2, 1)]
		public void EveryBoatHasAWayOut(string name, int karves, int longships, int drakkars)
		{
			HarborTryLayout layout = Layout(name);
			Assert.Equal(karves, layout.Berths.Count((HarborTryLayout.Berth berth) => berth.Boat == "Karve"));
			Assert.Equal(longships, layout.Berths.Count((HarborTryLayout.Berth berth) => berth.Boat == "Longship"));
			Assert.Equal(drakkars, layout.Berths.Count((HarborTryLayout.Berth berth) => berth.Boat == "Drakkar"));
			Assert.DoesNotContain(layout.Parts, (VillageBlueprints.Part part) => part.Prefab == "sign" || part.Prefab == "wood_pole2");
			Assert.Empty(layout.Lanes(Room, (Vector3 spot) => true).ShutIn());
		}

		/// <summary>
		/// Checks that each dock covers whole tiles on the harbor's grid whichever way it's turned, with every place it
		/// marks for a bridge clear and every boat a way out
		/// </summary>
		/// <param name="name">The blueprint</param>
		/// <param name="east">How many tiles of the grid it takes along the blueprint's x</param>
		/// <param name="north">How many along its z</param>
		/// <param name="doors">How many bridges can join it</param>
		[Theory]
		[InlineData(CityDock, 11, 2, 2)]
		[InlineData(VisitorsDock, 7, 2, 2)]
		public void FitsTheHarborsGrid(string name, int east, int north, int doors)
		{
			HarborDeck deck = HarborDeck.Find(HarborTryCommand.ReadParts(name));
			for (int quarters = 0; quarters < 4; quarters++)
			{
				HarborPlot plot = new HarborPlot(deck, Vector2Int.zero, quarters, Room);
				Assert.Equal(((quarters % 2 == 0) ? new Vector2Int(east, north) : new Vector2Int(north, east)), plot.Size);
				Assert.Equal(doors, plot.Doors(0).Count);
				Assert.Empty(HarborLanes.For(new List<HarborPlot> { plot }).ShutIn());
			}
		}

		/// <summary>
		/// Checks that each dock's beams and poles all hold, alone and with bridges started from it
		/// </summary>
		/// <param name="name">The blueprint</param>
		[Theory]
		[InlineData(CityDock)]
		[InlineData(VisitorsDock)]
		public void Stands(string name)
		{
			Assert.Empty(HarborSupport.Breaking(HarborTryCommand.ReadParts(name)));
			Assert.Empty(HarborSupport.Breaking(Layout(name).Parts));
		}

		/// <summary>
		/// Checks that no pillar stands in the water a boat lies in, 1 meter out from the deck
		/// </summary>
		/// <param name="name">The blueprint</param>
		[Theory]
		[InlineData(CityDock)]
		[InlineData(VisitorsDock)]
		public void KeepsPillarsOutOfTheBerths(string name)
		{
			HarborTryLayout layout = Layout(name);
			foreach (HarborTryLayout.Berth berth in layout.Berths)
			{
				Vector3 along = HarborDeck.SideOf(berth.Outward);
				foreach (Vector3 foot in layout.Feet)
				{
					bool beside = Mathf.Abs(Vector3.Dot(foot - berth.Edge, along)) < Room(berth.Boat).Value.y + 0.99f;
					Assert.False(beside && Vector3.Dot(foot - berth.Edge, berth.Outward) > -0.99f, "A pillar at " + foot + " is in the way of the " + berth.Boat);
				}
			}
		}
	}
}
