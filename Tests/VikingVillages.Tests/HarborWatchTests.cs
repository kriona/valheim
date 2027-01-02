using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Xunit;
using Shift = VikingVillages.CityProfessions.Shift;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the roles of a harbor's Watch, and where they stand and walk in the harbor vv_tryharbor builds
	/// </summary>
	public class HarborWatchTests
	{
		/// <summary>
		/// Lays out the harbor with every building made so far, with its Watch
		/// </summary>
		/// <param name="plots">Set to its buildings</param>
		/// <param name="bridges">Set to its bridges</param>
		/// <returns>The harbor's plan, with only its Watch</returns>
		private static CityPlan Harbor(out List<HarborPlot> plots, out HarborBridges bridges)
		{
			HarborTryCommandTests.Harbor(out plots, out bridges);
			return(new CityPlan { Harbor = new HarborWatch(plots, bridges) });
		}

		/// <summary>
		/// Lists the roles of a shift on a day
		/// </summary>
		/// <param name="shift">The shift</param>
		/// <param name="day">The day it started</param>
		/// <returns>The roles, one for each of the shift's vikings</returns>
		private static List<CityWatch.Role> Roles(Shift shift, int day)
		{
			return(Enumerable.Range(0, CityKind.Mistlands.PerShift).Select((int index) => CityWatch.RoleFor(shift, index, day, CityLayout.GateCount, CityKind.Mistlands)).ToList());
		}

		/// <summary>
		/// Checks that each shift has a guard on the Gate's deck, one upstairs and a patrol, the 2 shifts on watch at any
		/// hour hold 6 different roles, and the shift relieving each has the same ones
		/// </summary>
		[Fact]
		public void EachShiftGuardsAndPatrols()
		{
			for (int day = 0; day < 10; day++)
			{
				foreach (Shift shift in new[] { Shift.Morning, Shift.Day, Shift.Afternoon, Shift.Night })
				{
					List<CityWatch.Role> roles = Roles(shift, day);
					Assert.Equal(3, roles.Count);
					Assert.Single(roles, (CityWatch.Role role) => role.Kind == CityWatch.Kind.Gate && !CityWatch.UpTop(role));
					Assert.Single(roles, (CityWatch.Role role) => role.Kind == CityWatch.Kind.Gate && CityWatch.UpTop(role));
					Assert.Single(roles, (CityWatch.Role role) => role.Kind == CityWatch.Kind.Streets);
					Assert.True(new HashSet<CityWatch.Role>(roles).SetEquals(Roles(CityWatch.Relief(shift), day + 1)));
				}
				foreach (Shift first in new[] { Shift.Morning, Shift.Afternoon })
				{
					foreach (Shift second in new[] { Shift.Day, Shift.Night })
					{
						Assert.Equal(6, Roles(first, day).Concat(Roles(second, day)).Distinct().Count());
					}
				}
			}
		}

		/// <summary>
		/// Checks that the 4 guards each have one of the spots the Gate marks, 2 on its deck and 2 upstairs, all facing
		/// land, and none has a spot on any walls
		/// </summary>
		[Fact]
		public void GuardsFillTheGate()
		{
			CityPlan plan = Harbor(out List<HarborPlot> _, out HarborBridges _);
			List<Vector3> spots = new List<Vector3>();
			for (int index = 0; index < 4; index++)
			{
				CityWatch.Role role = new CityWatch.Role(CityWatch.Kind.Gate, index);
				CityPlan.Mark mark = Assert.Single(CityWatch.IdleMarksFor(plan, role));
				if (CityWatch.UpTop(role))
				{
					Assert.InRange(mark.Position.y, 3f, 8f);
				}
				else
				{
					Assert.InRange(mark.Position.y, -0.1f, 0.1f);
				}
				Assert.InRange(Mathf.Abs(Mathf.DeltaAngle(mark.Yaw, 0f)), 0f, 1f);
				Assert.Empty(CityWatch.TopPointsFor(plan, role));
				spots.Add(mark.Position);
			}
			Assert.Equal(4, spots.Distinct().Count());
			Assert.Empty(CityWatch.IdleMarksFor(plan, new CityWatch.Role(CityWatch.Kind.Streets, 0)));
		}

		/// <summary>
		/// Checks that a guard on the deck keeps to its marked spot there, and one who can't get upstairs has a spot on the
		/// deck behind them, clear of the others
		/// </summary>
		[Fact]
		public void GuardsHaveSpotsOnTheDeck()
		{
			CityPlan plan = Harbor(out List<HarborPlot> _, out HarborBridges _);
			List<Vector2> spots = new List<Vector2>();
			for (int index = 0; index < 4; index++)
			{
				CityWatch.Role role = new CityWatch.Role(CityWatch.Kind.Gate, index);
				Vector2 spot = Assert.Single(CityWatch.PointsFor(plan, role));
				Assert.All(spots, (Vector2 other) => Assert.True(Vector2.Distance(other, spot) > HarborWatch.BelowBehind - 0.01f));
				Vector3 marked = CityWatch.IdleMarksFor(plan, new CityWatch.Role(CityWatch.Kind.Gate, index / 2 * 2))[0].Position;
				Assert.Equal((CityWatch.UpTop(role) ? marked.z - HarborWatch.BelowBehind : marked.z), spot.y, 2);
				Assert.Equal(marked.x, spot.x, 2);
				spots.Add(spot);
			}
		}

		/// <summary>
		/// Checks that the patrols' round has a bridge's tile by every building, each once, and is as short as any order of
		/// them makes it
		/// </summary>
		[Fact]
		public void RoundPassesEveryBuilding()
		{
			CityPlan plan = Harbor(out List<HarborPlot> plots, out HarborBridges bridges);
			List<Vector2Int> round = HarborWatch.RoundOf(plots.Count, bridges);
			Assert.Equal(round.Count, round.Distinct().Count());
			List<int> stops = round.ConvertAll((Vector2Int spot) => bridges.Tiles.FindIndex((HarborBridges.Tile tile) => tile.Spot == spot));
			for (int building = 0; building < plots.Count; building++)
			{
				Assert.Contains(stops, (int stop) => bridges.Tiles[stop].Buildings.Contains(building));
			}
			int[,] apart = HarborWatch.Distances(bridges.Tiles);
			Assert.Equal(Shortest(stops[0], stops[0], stops.Skip(1).ToList(), apart), Enumerable.Range(0, stops.Count).Sum((int i) => apart[stops[i], stops[(i + 1) % stops.Count]]));
			List<Vector2> points = CityWatch.PointsFor(plan, new CityWatch.Role(CityWatch.Kind.Streets, 0));
			Assert.Equal(round.ConvertAll((Vector2Int spot) => new Vector2(spot.x + 0.5f, spot.y + 0.5f) * HarborDeck.Tile), points);
		}

		/// <summary>
		/// Works out the shortest way through stops in any order and on to an end
		/// </summary>
		/// <param name="from">Where it starts</param>
		/// <param name="end">Where it ends</param>
		/// <param name="left">The stops</param>
		/// <param name="apart">How far apart each two are</param>
		/// <returns>Its length, in tiles</returns>
		private static int Shortest(int from, int end, List<int> left, int[,] apart)
		{
			return((left.Count == 0) ? apart[from, end] : left.Min((int next) => apart[from, next] + Shortest(next, end, left.Where((int other) => other != next).ToList(), apart)));
		}

		/// <summary>
		/// Checks that the second patrol walks the same points the other way around, from about halfway around
		/// </summary>
		[Fact]
		public void PatrolsGoOppositeWays()
		{
			CityPlan plan = Harbor(out List<HarborPlot> _, out HarborBridges _);
			List<Vector2> first = CityWatch.PointsFor(plan, new CityWatch.Role(CityWatch.Kind.Streets, 0));
			List<Vector2> second = CityWatch.PointsFor(plan, new CityWatch.Role(CityWatch.Kind.Streets, 1));
			Assert.Equal(first.Count, second.Count);
			Assert.Equal(first.Count / 2, first.IndexOf(second[0]));
			for (int i = 0; i < second.Count; i++)
			{
				Assert.Equal(first.IndexOf(second[i]), (first.IndexOf(second[(i + 1) % second.Count]) + 1) % first.Count);
			}
		}

		/// <summary>
		/// Checks that a harbor has no spots for the roles only a walled city has
		/// </summary>
		[Fact]
		public void HasNoTowersOrWalls()
		{
			CityPlan plan = Harbor(out List<HarborPlot> _, out HarborBridges _);
			foreach (CityWatch.Kind kind in new[] { CityWatch.Kind.Tower, CityWatch.Kind.Walls })
			{
				Assert.Empty(CityWatch.PointsFor(plan, new CityWatch.Role(kind, 0)));
				Assert.Empty(CityWatch.IdleMarksFor(plan, new CityWatch.Role(kind, 0)));
				Assert.Empty(CityWatch.TopPointsFor(plan, new CityWatch.Role(kind, 0)));
			}
		}

		/// <summary>
		/// Checks that a patrol starting its round takes the point nearest a spot, whatever their heights
		/// </summary>
		[Fact]
		public void RoundStartsAtTheNearestPoint()
		{
			List<Vector3> points = new List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(20f, 0f, 0f), new Vector3(20f, 0f, 20f) };
			Assert.Equal(0, VillageLife.NearestPoint(points, new Vector3(-5f, 0f, 3f)));
			Assert.Equal(1, VillageLife.NearestPoint(points, new Vector3(18f, 30f, 4f)));
			Assert.Equal(2, VillageLife.NearestPoint(points, new Vector3(12f, 0f, 19f)));
		}
	}
}
