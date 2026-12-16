using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a city's plan is checked against what was built - which of its buildings and gates are missing, and the
	/// warning written for them
	/// </summary>
	public class CityPlanCheckTests
	{
		/// <summary>
		/// Checks that a thing the plan has counts as found within the match of where the plan has it, and missing past it,
		/// in the plan's order
		/// </summary>
		[Fact]
		public void FindsWhatsMissing()
		{
			List<KeyValuePair<string, Vector2>> wanted = new List<KeyValuePair<string, Vector2>>
			{
				new KeyValuePair<string, Vector2>("Shop", new Vector2(10f, 0f)),
				new KeyValuePair<string, Vector2>("Smithy", new Vector2(-20f, 5f)),
				new KeyValuePair<string, Vector2>("Tavern", new Vector2(0f, 30f))
			};
			List<Vector2> found = new List<Vector2> { new Vector2(10.5f, 0.5f), new Vector2(0f, 38f) };
			Assert.Equal(new List<string> { "Smithy", "Tavern" }, CityPlanCheck.Missing(wanted, found, 1f));
			Assert.Equal(new List<string> { "Smithy" }, CityPlanCheck.Missing(wanted, found, 8f));
		}

		/// <summary>
		/// Checks that a plan with nothing found has everything missing, and one with nothing has none
		/// </summary>
		[Fact]
		public void MissesAllWithNothingFound()
		{
			List<KeyValuePair<string, Vector2>> wanted = new List<KeyValuePair<string, Vector2>> { new KeyValuePair<string, Vector2>("Barracks", Vector2.zero) };
			Assert.Equal(new List<string> { "Barracks" }, CityPlanCheck.Missing(wanted, new List<Vector2>(), 1f));
			Assert.Empty(CityPlanCheck.Missing(new List<KeyValuePair<string, Vector2>>(), new List<Vector2> { Vector2.zero }, 1f));
		}

		/// <summary>
		/// Checks that a gate moved by the width of a wall's shift isn't taken for the plan's, while one a gate's width
		/// along the line is
		/// </summary>
		[Fact]
		public void MatchesGatesOnlyNearby()
		{
			List<KeyValuePair<string, Vector2>> gates = new List<KeyValuePair<string, Vector2>> { new KeyValuePair<string, Vector2>("the gate", new Vector2(-58f, 0f)) };
			Assert.Empty(CityPlanCheck.Missing(gates, new List<Vector2> { new Vector2(-58f, 2f) }, CityPlanCheck.GateMatch));
			Assert.Single(CityPlanCheck.Missing(gates, new List<Vector2> { new Vector2(-66f, 0f) }, CityPlanCheck.GateMatch));
		}

		/// <summary>
		/// Checks the warning's text, naming what's missing of each kind and leaving the list off a kind with none missing
		/// </summary>
		[Fact]
		public void DescribesWhatsMissing()
		{
			string text = CityPlanCheck.Describe("(2950, 40, -1100)", 13, new List<string> { "Shop", "Smithy" }, 5, new List<string>());
			Assert.Equal("City: the plan of the city at (2950, 40, -1100) no longer lines up with what was built, likely by an earlier version - 11 of 13 buildings found, missing Shop, Smithy; 5 of 5 gates found", text);
		}
	}
}
