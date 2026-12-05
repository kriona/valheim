using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of a city's Watch keep watch up on the walls and where (see CityWatch.TopPointsFor), and the probes
	/// that find the walkway around a spot (see CityWallTops)
	/// </summary>
	public class CityWallTopsTests
	{
		/// <summary>
		/// Checks that the towers' lookouts, the second of each gate's two and the walls' patrol go up top, while the
		/// first of each gate's and the streets' patrol stay on the ground
		/// </summary>
		[Fact]
		public void PicksWhoGoesUpTop()
		{
			Assert.True(CityWatch.UpTop(new CityWatch.Role(CityWatch.Kind.Tower, 2)));
			Assert.True(CityWatch.UpTop(new CityWatch.Role(CityWatch.Kind.Walls, 0)));
			Assert.True(CityWatch.UpTop(new CityWatch.Role(CityWatch.Kind.Gate, 1)));
			Assert.False(CityWatch.UpTop(new CityWatch.Role(CityWatch.Kind.Gate, 2)));
			Assert.False(CityWatch.UpTop(new CityWatch.Role(CityWatch.Kind.Streets, 1)));
		}

		/// <summary>
		/// Checks that a tower's lookout stands at its corner of the walls, a gate's on the walls' line by its gate, and
		/// the walls' patrol goes from corner to corner, while those on the ground have no spot up top
		/// </summary>
		[Fact]
		public void PutsThemOnTheWalls()
		{
			CityPlan plan = CityPlanTests.Make(1);
			CityLayout.Box line = plan.Walls.Line;
			List<Vector2> tower = CityWatch.TopPointsFor(plan, new CityWatch.Role(CityWatch.Kind.Tower, 0));
			Assert.Single(tower);
			Assert.Equal(line.Min, tower[0]);
			List<Vector2> gate = CityWatch.TopPointsFor(plan, new CityWatch.Role(CityWatch.Kind.Gate, 1));
			Assert.Single(gate);
			Assert.True(Vector2.Distance(gate[0], plan.Walls.Gates[0]) < 3f);
			Assert.Equal(0f, CityPlan.DistanceOutside(line, gate[0]), 3);
			List<Vector2> round = CityWatch.TopPointsFor(plan, new CityWatch.Role(CityWatch.Kind.Walls, 1));
			Assert.Equal(4, round.Count);
			Assert.Contains(line.Max, round);
			Assert.Empty(CityWatch.TopPointsFor(plan, new CityWatch.Role(CityWatch.Kind.Gate, 0)));
		}

		/// <summary>
		/// Checks that a tower-top post jutting out past the walls stays in a Watch Viking's range, and the moat doesn't
		/// </summary>
		[Fact]
		public void KeepsTowerTopsInRange()
		{
			CityPlan plan = CityPlanTests.Make(1);
			Vector2 corner = plan.Walls.Line.Max;
			Assert.True(CityRange.Allows(plan, CityRange.Range.City, corner + new Vector2(3f, 3f)));
			Assert.False(CityRange.Allows(plan, CityRange.Range.City, corner + Vector2.one * (plan.MoatFrom + 1f)));
		}

		/// <summary>
		/// Checks that the walkway is looked for at the spot first, then in rings around it
		/// </summary>
		[Fact]
		public void ProbesOutward()
		{
			List<Vector2> probes = CityWallTops.Probes();
			Assert.Equal(17, probes.Count);
			Assert.Equal(Vector2.zero, probes[0]);
			Assert.Equal(1.5f, probes[1].magnitude, 3);
			Assert.Equal(3f, probes[16].magnitude, 3);
		}
	}
}
