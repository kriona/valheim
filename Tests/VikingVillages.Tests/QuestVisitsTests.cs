using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the stand-ins shown where a trading quest trades - where they walk in from and off to along their road, and
	/// what they say
	/// </summary>
	public class QuestVisitsTests
	{
		/// <summary>
		/// Checks that a walk along a road stops 35 meters along it, partway along a leg
		/// </summary>
		[Fact]
		public void WalksStop35MetersAlong()
		{
			List<Vector3> points = new List<Vector3> { Vector3.zero, new Vector3(20f, 0f, 0f), new Vector3(20f, 0f, 40f) };
			Vector3 reached = QuestVisits.Walk(points, Vector3.zero);
			Assert.True(Vector3.Distance(reached, new Vector3(20f, 0f, 15f)) < 0.001f);
		}

		/// <summary>
		/// Checks that a walk along a road shorter than 35 meters ends at its end, and one with no road goes north
		/// </summary>
		[Fact]
		public void ShortRoadsEndAtTheirEnd()
		{
			List<Vector3> points = new List<Vector3> { Vector3.zero, new Vector3(10f, 0f, 0f) };
			Assert.Equal(new Vector3(10f, 0f, 0f), QuestVisits.Walk(points, Vector3.zero));
			Assert.Equal(new Vector3(5f, 0f, 35f), QuestVisits.Walk(new List<Vector3>(), new Vector3(5f, 0f, 0f)));
		}

		/// <summary>
		/// Checks that a line names the trader or village, or leaves the name and its comma out when it isn't known
		/// </summary>
		[Fact]
		public void LinesNameWhereTheyTrade()
		{
			Assert.Equal("Hail, Eikvik! We've come.", VisitSpeech.Named("Hail, {trader}! We've come.", "Eikvik"));
			Assert.Equal("We have amber for you, and we know.", VisitSpeech.Named("We have amber for you, {trader}, and we know.", ""));
		}

		/// <summary>
		/// Checks that every trading quest has lines for getting there and for staying
		/// </summary>
		[Fact]
		public void EveryTradeHasLines()
		{
			foreach (QuestKind kind in System.Enum.GetValues(typeof(QuestKind)))
			{
				if (ResourceBook.IsTrade(kind))
				{
					Assert.True(VisitSpeech.ArrivalLines.ContainsKey(kind), kind + " has no arrival lines");
					Assert.True(VisitSpeech.StayLines.ContainsKey(kind), kind + " has no lines for its stay");
				}
			}
		}
	}
}
