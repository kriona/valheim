using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests how a spiral staircase base lays the spiral's outer steps out straight - the bottom step landing on the
	/// side across from the top step, the top step staying where it is, surfaces turning with them and faces keeping
	/// their side - how the steps between the spiral and the flight fill the space between them, and how the wood of
	/// both lies in the texture
	/// </summary>
	public class SpiralBaseLayoutTests
	{
		/// <summary>
		/// Checks that a step's angle runs on past the top step rather than jumping back
		/// </summary>
		[Fact]
		public void AnglesRunOnPastTheTopStep()
		{
			Assert.Equal(90f, SpiralBaseLayout.Angle(new Vector3(0f, 0f, 1.5f)), 3);
			Assert.Equal(180f, SpiralBaseLayout.Angle(new Vector3(-1.5f, 0f, 0f)), 3);
			Assert.Equal(190f, SpiralBaseLayout.Angle(OnSpiral(1.5f, 190f, 0f)), 3);
		}

		/// <summary>
		/// Checks that the bottom of the flight lands on the square's side across from the top step, the top step stays
		/// where it is, halfway between lands halfway along, and each keeps its height and distance from the pole
		/// </summary>
		[Fact]
		public void LaysTheStepsOutStraight()
		{
			float bottom = SpiralBaseLayout.BottomAngle;
			float top = SpiralBaseLayout.TopAngle;
			AssertSame(new Vector3(-1.5f, 0.1f, SpiralBaseLayout.Run), SpiralBaseLayout.Straighten(OnSpiral(1.5f, bottom, 0.1f)));
			AssertSame(new Vector3(-1.8f, 1f, 0f), SpiralBaseLayout.Straighten(OnSpiral(1.8f, top, 1f)));
			AssertSame(new Vector3(-1.6f, 0.5f, SpiralBaseLayout.Run * 0.5f), SpiralBaseLayout.Straighten(OnSpiral(1.6f, (bottom + top) * 0.5f, 0.5f)));
		}

		/// <summary>
		/// Checks that the snap point at the straight flight's bottom step is on the square's side, just in front of the
		/// step
		/// </summary>
		[Fact]
		public void SnapPointIsInFrontOfTheFlightsBottomStep()
		{
			Assert.Equal(SpiralBaseLayout.Run, SpiralBaseLayout.BottomEdge.z, 4);
			float front = SpiralBaseLayout.Straighten(OnSpiral(-SpiralBaseLayout.BottomEdge.x, 81f, 0f)).z;
			Assert.True(front <= SpiralBaseLayout.Run && front > SpiralBaseLayout.Run - 0.15f, "the bottom step's front is at " + front);
		}

		/// <summary>
		/// Checks that nothing of the bottom step reaches past the square's sides - the band's end and the step's front laid
		/// out, the steps between the spiral and the flight, and the spiral's bottom step past the post
		/// </summary>
		[Fact]
		public void BottomStepStaysInTheSquare()
		{
			foreach (float radius in new[] { 1.2f, 1.6f, 1.9f, 2f })
			{
				Assert.True(SpiralBaseLayout.Straighten(OnSpiral(radius, 78.7f, 0f)).z <= SpiralBaseLayout.Run);
			}
			for (int step = 0; step < SpiralBaseLayout.Steps; step++)
			{
				foreach (Vector2 point in SpiralBaseLayout.Step(step))
				{
					Assert.True(point.x <= 0.0001f && point.y <= SpiralBaseLayout.Run, "step " + step + " reaches " + point.ToString("F3"));
				}
			}
			foreach (Vector2 point in SpiralBaseLayout.BottomFlight())
			{
				Assert.True(point.x >= -SpiralBaseLayout.Outer && point.y <= SpiralBaseLayout.Run, "the bottom step reaches " + point.ToString("F3"));
			}
			List<FloorCut.Edge[]> pieces = SpiralBaseLayout.SpiralPieces(true);
			foreach (Vector2 point in new[] { new Vector2(0.24f, 0.6f), new Vector2(0.2f, 0.98f), new Vector2(0.05f, 0.5f) })
			{
				Assert.Equal(0, Holding(pieces, point));
			}
			Assert.Equal(1, Holding(pieces, new Vector2(0.2f, 0.25f)));
			Assert.Equal(1, Holding(pieces, new Vector2(-0.005f, 0.6f)));
		}

		/// <summary>
		/// Checks that the bottom step reaches the square's side all the way across, from the square's side through the
		/// pole out to the flight's outer edge, and reaches under the flight's next step so no gap shows in front of it
		/// </summary>
		[Fact]
		public void BottomStepFillsToTheSquaresEdge()
		{
			List<Vector2> middle = SpiralBaseLayout.Step(0);
			List<Vector2> flight = SpiralBaseLayout.BottomFlight();
			Assert.Contains(middle, (Vector2 point) => Vector2.Distance(point, new Vector2(0f, SpiralBaseLayout.Run)) < 0.0001f);
			Assert.Contains(middle, (Vector2 point) => Vector2.Distance(point, new Vector2(-SpiralBaseLayout.Inner, SpiralBaseLayout.Run)) < 0.0001f);
			Assert.Contains(flight, (Vector2 point) => Vector2.Distance(point, new Vector2(-SpiralBaseLayout.Inner, SpiralBaseLayout.Run)) < 0.0001f);
			Assert.Contains(flight, (Vector2 point) => Vector2.Distance(point, new Vector2(-SpiralBaseLayout.Outer, SpiralBaseLayout.Run)) < 0.0001f);
			float back = Mathf.Min(flight[0].y, flight[3].y);
			Assert.True(back < SpiralBaseLayout.FlightCorner(1).y, "the bottom step's back is at " + back);
			float outerFront = SpiralBaseLayout.Straighten(OnSpiral(SpiralBaseLayout.Outer, 97f, 0f)).z;
			Assert.True(back < outerFront, "the bottom step's back is at " + back + ", the next step's front at " + outerFront);
		}

		/// <summary>
		/// Checks that the next step's front on the flight runs from where the flight starts out to its steps' outer ends,
		/// in front of the bottom step's back, so the side carried down below it stands on the bottom step
		/// </summary>
		[Fact]
		public void NextStepsFrontRunsAcrossTheFlight()
		{
			List<Vector2> front = SpiralBaseLayout.FlightFront(1);
			Assert.True(Vector2.Distance(front[0], SpiralBaseLayout.FlightCorner(1)) < 0.0001f);
			Assert.Equal(-SpiralBaseLayout.Outer, front[front.Count - 1].x, 4);
			float back = SpiralBaseLayout.BottomFlight()[3].y;
			for (int i = 0; i < front.Count; i++)
			{
				Assert.True(front[i].y > back && front[i].y < SpiralBaseLayout.Run, "point " + i + " at " + front[i].ToString("F3"));
				if (i > 0)
				{
					Assert.True(front[i].x < front[i - 1].x);
				}
			}
			Assert.True(SpiralBaseLayout.BottomHeight < SpiralBaseLayout.Height(0));
		}

		/// <summary>
		/// Checks that the bottom step's top is at its height across each board and dips into a groove where two boards
		/// meet, as the Dvergr wood floor's boards do, and that its bends run from the lowest
		/// </summary>
		[Fact]
		public void BottomStepHasGroovesBetweenItsBoards()
		{
			float height = SpiralBaseLayout.BottomHeight;
			float width = SpiralBaseLayout.GrooveWidth;
			foreach (float x in new[] { 0f, -0.25f, -0.75f, -1.25f, -1.75f, -2f, -0.5f - width, -0.5f + width })
			{
				Assert.Equal(height, SpiralBaseLayout.BottomTop(x), 5);
			}
			foreach (float x in new[] { -0.5f, -1f, -1.5f })
			{
				Assert.Equal(height - SpiralBaseLayout.GrooveDepth, SpiralBaseLayout.BottomTop(x), 5);
				Assert.True(SpiralBaseLayout.BottomNormal(x - (width * 0.5f)).x > 0f);
				Assert.True(SpiralBaseLayout.BottomNormal(x + (width * 0.5f)).x < 0f);
			}
			AssertSame(Vector3.up, SpiralBaseLayout.BottomNormal(-0.25f));
			List<float> bends = SpiralBaseLayout.BottomBends();
			Assert.Equal(9, bends.Count);
			for (int i = 1; i < bends.Count; i++)
			{
				Assert.True(bends[i] > bends[i - 1]);
			}
			Assert.Equal(height - SpiralBaseLayout.GrooveDepth, SpiralBaseLayout.LowestTop(0), 5);
			Assert.Equal(SpiralBaseLayout.Height(3), SpiralBaseLayout.LowestTop(3), 5);
		}

		/// <summary>
		/// Checks that each of the bottom step's boards shows the Dvergr wood floor's board across its width, its grain
		/// along z from the square's side, at the game's scale
		/// </summary>
		[Fact]
		public void BottomStepsBoardsShowTheFloorsBoard()
		{
			float scale = SpiralBaseLayout.TexturePerMeter;
			float start = SpiralBaseLayout.BoardStart;
			Vector2 edge = SpiralBaseLayout.BoardUv(new Vector3(-0.5f, 0.1f, SpiralBaseLayout.Run), -0.505f);
			Assert.Equal(SpiralBaseLayout.WoodStart, edge.x, 4);
			Assert.Equal(start, edge.y, 4);
			Assert.Equal(start + (scale * SpiralBaseLayout.BoardWidth), SpiralBaseLayout.BoardUv(new Vector3(-0.5f, 0.1f, 1f), -0.495f).y, 4);
			Assert.Equal(SpiralBaseLayout.WoodStart + scale, SpiralBaseLayout.BoardUv(new Vector3(-1.75f, 0.1f, SpiralBaseLayout.Run - 1f), -1.75f).x, 4);
			Assert.Equal(start + (scale * 0.25f), SpiralBaseLayout.BoardUv(new Vector3(-1.75f, 0.1f, 1.5f), -1.75f).y, 4);
		}

		/// <summary>
		/// Checks that the side of the spiral's bottom step runs along the square's side from inside the post to where the
		/// bottom step between the spiral and the flight starts, so the side under the bottom steps has no gap
		/// </summary>
		[Fact]
		public void BottomSideRunsFromThePostToTheSteps()
		{
			Vector2[] side = SpiralBaseLayout.BottomSide();
			Assert.Equal(0f, side[0].x, 4);
			Assert.Equal(0f, side[1].x, 4);
			Assert.True(side[0].y < SpiralBaseLayout.PostReach);
			Assert.Contains(SpiralBaseLayout.Step(0), (Vector2 point) => Vector2.Distance(point, side[1]) < 0.0001f);
		}

		/// <summary>
		/// Checks that a surface facing away from the pole faces along -x once laid out, one facing up the spiral faces
		/// along -z, toward the top step, and one facing up still faces up
		/// </summary>
		[Theory]
		[InlineData(100f)]
		[InlineData(135f)]
		[InlineData(175f)]
		public void SurfacesTurnWithTheSteps(float angle)
		{
			float radians = angle * Mathf.Deg2Rad;
			Vector3 point = OnSpiral(1.6f, angle, 0.3f);
			AssertSame(Vector3.left, SpiralBaseLayout.StraightenNormal(point, new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians))));
			AssertSame(Vector3.back, SpiralBaseLayout.StraightenNormal(point, new Vector3(-Mathf.Sin(radians), 0f, Mathf.Cos(radians))));
			AssertSame(Vector3.up, SpiralBaseLayout.StraightenNormal(point, Vector3.up));
		}

		/// <summary>
		/// Checks that a triangle on the spiral still winds the same way seen from above once laid out, so its face stays
		/// on the same side
		/// </summary>
		[Fact]
		public void FacesKeepTheirSide()
		{
			List<Vector2> before = new List<Vector2> { Ground(OnSpiral(1.4f, 120f, 0f)), Ground(OnSpiral(1.9f, 121f, 0f)), Ground(OnSpiral(1.6f, 123f, 0f)) };
			List<Vector2> after = before.ConvertAll((Vector2 point) => Ground(SpiralBaseLayout.Straighten(new Vector3(point.x, 0f, point.y))));
			Assert.True(FloorCut.Area(before) * FloorCut.Area(after) > 0f);
		}

		/// <summary>
		/// Checks that the flight keeps what's past Inner from the pole along -x and nothing nearer
		/// </summary>
		[Fact]
		public void FlightStartsAtInner()
		{
			FloorCut.Edge flight = SpiralBaseLayout.FlightEdge();
			Assert.True(Vector2.Dot(flight.Normal, new Vector2(-SpiralBaseLayout.Inner - 0.1f, 1f)) >= flight.Offset);
			Assert.True(Vector2.Dot(flight.Normal, new Vector2(-SpiralBaseLayout.Inner + 0.1f, 1f)) < flight.Offset);
		}

		/// <summary>
		/// Checks that the spiral keeps everything near the pole once, all the way around, everything inside the square
		/// out to Spiral from it, and none of its steps farther - its steps above the bottom one keeping their ends beside
		/// the post, outside the square
		/// </summary>
		[Fact]
		public void SpiralKeepsWhatsNearThePole()
		{
			foreach (bool bottomStep in new[] { true, false })
			{
				List<FloorCut.Edge[]> pieces = SpiralBaseLayout.SpiralPieces(bottomStep);
				foreach (float angle in new[] { 10.5f, 80.3f, 97.1f, 125.4f, 150.8f, 172.2f, 200.6f, 260.1f, 330.7f })
				{
					Assert.Equal(1, Holding(pieces, Ground(OnSpiral(0.25f, angle, 0f))));
				}
				foreach (float angle in new[] { 90.4f, 97.1f, 125.4f, 150.8f, 172.2f, 200.6f, 260.1f })
				{
					Assert.Equal(1, Holding(pieces, Ground(OnSpiral(SpiralBaseLayout.Spiral * 0.97f, angle, 0f))));
				}
				foreach (float angle in new[] { 97.1f, 125.4f, 150.8f, 172.2f, 190.4f })
				{
					Assert.Equal(0, Holding(pieces, Ground(OnSpiral(SpiralBaseLayout.Spiral * 1.03f, angle, 0f))));
				}
			}
			Assert.Equal(1, Holding(SpiralBaseLayout.SpiralPieces(false), new Vector2(0.15f, 0.6f)));
			Assert.Equal(0, Holding(SpiralBaseLayout.SpiralPieces(true), Ground(OnSpiral(SpiralBaseLayout.Spiral * 1.03f, 80.3f, 0f))));
		}

		/// <summary>
		/// Checks that the steps between the spiral and the flight cover everything between the two once, inside the
		/// spiral's curve and short of the top step's back
		/// </summary>
		[Fact]
		public void StepsFillBetweenSpiralAndFlightOnce()
		{
			List<List<Vector2>> steps = new List<List<Vector2>>();
			for (int step = 0; step < SpiralBaseLayout.Steps; step++)
			{
				steps.Add(SpiralBaseLayout.Step(step));
				Assert.True(steps[step].Count >= 3, "step " + step + " has no top");
			}
			int checkedPoints = 0;
			for (float x = -SpiralBaseLayout.Inner + 0.013f; x < 0f; x += 0.047f)
			{
				for (float z = -0.2f; z < 1.95f; z += 0.031f)
				{
					Vector2 point = new Vector2(x, z);
					float radius = point.magnitude;
					if (radius < SpiralBaseLayout.Spiral * 1.01f || radius > 1.95f)
					{
						continue;
					}
					Assert.Single(steps.FindAll((List<Vector2> outline) => Inside(outline, point)));
					checkedPoints++;
				}
			}
			Assert.True(checkedPoints > 300);
		}

		/// <summary>
		/// Checks that each step between the spiral and the flight meets the flight's edge between its front and the next
		/// step's, rising step by step
		/// </summary>
		[Fact]
		public void StepsMeetTheFlightAtItsSteps()
		{
			for (int step = 0; step < SpiralBaseLayout.Steps; step++)
			{
				float front = SpiralBaseLayout.FlightCorner(step).y;
				float back = SpiralBaseLayout.FlightCorner(step + 1).y;
				Assert.True(back < front);
				Vector2 between = new Vector2(-SpiralBaseLayout.Inner + 0.001f, (front + back) * 0.5f);
				Assert.True(Inside(SpiralBaseLayout.Step(step), between), "step " + step + " doesn't reach the flight");
				if (step > 0)
				{
					Assert.True(SpiralBaseLayout.Height(step) > SpiralBaseLayout.Height(step - 1));
				}
			}
		}

		/// <summary>
		/// Checks that each step between the spiral and the flight shares one side with the next step up, on that step's
		/// front
		/// </summary>
		[Fact]
		public void StepsShareTheirFronts()
		{
			for (int step = 0; step + 1 < SpiralBaseLayout.Steps; step++)
			{
				Assert.Equal(2, SpiralBaseLayout.Step(step).FindAll((Vector2 point) => SpiralBaseLayout.OnFront(step + 1, point)).Count);
				Assert.Equal(2, SpiralBaseLayout.Step(step + 1).FindAll((Vector2 point) => SpiralBaseLayout.OnFront(step + 1, point)).Count);
			}
		}

		/// <summary>
		/// Checks that the wedges cover every angle the steps reach once each, from Inner outward, and nothing nearer the
		/// pole
		/// </summary>
		[Fact]
		public void WedgesCoverTheOuterSteps()
		{
			List<FloorCut.Edge[]> wedges = SpiralBaseLayout.Wedges();
			foreach (float angle in new[] { 60.5f, 76.2f, 90.4f, 112.8f, 135.6f, 150.2f, 178.4f, 192.6f })
			{
				Assert.Equal(1, Holding(wedges, Ground(OnSpiral(1.7f, angle, 0f))));
				Assert.Equal(0, Holding(wedges, Ground(OnSpiral(SpiralBaseLayout.Inner * 0.9f, angle, 0f))));
			}
		}

		/// <summary>
		/// Checks that each step is found by its top's height, and by a height near it
		/// </summary>
		[Fact]
		public void FindsTheStepAtAHeight()
		{
			for (int step = 0; step < SpiralBaseLayout.Steps; step++)
			{
				Assert.Equal(step, SpiralBaseLayout.StepAt(SpiralBaseLayout.Height(step)));
				Assert.Equal(step, SpiralBaseLayout.StepAt(SpiralBaseLayout.Height(step) - 0.03f));
			}
		}

		/// <summary>
		/// Checks that the hull closing a cut tread goes around its outer corners counterclockwise, leaving out corners
		/// inside it, repeated or in a straight line between two others
		/// </summary>
		[Fact]
		public void HullGoesAroundTheOuterCorners()
		{
			List<Vector2> points = new List<Vector2>
			{
				new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.2f), new Vector2(1f, 0.3f),
				new Vector2(0.5f, 0f), new Vector2(0f, 0.3f), new Vector2(1f, 0.3f), new Vector2(0.9f, 0.1f)
			};
			List<Vector2> hull = SpiralBaseLayout.Hull(points).ConvertAll((int index) => points[index]);
			Assert.Equal(4, hull.Count);
			Assert.Equal(new HashSet<Vector2> { points[0], points[1], points[3], points[5] }, new HashSet<Vector2>(hull));
			Assert.Equal(0.3f, FloorCut.Area(hull), 4);
			Assert.True(SpiralBaseLayout.Hull(new List<Vector2> { new Vector2(0f, 0f) }).Count < 3);
			Assert.True(SpiralBaseLayout.Hull(new List<Vector2> { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(2f, 0f) }).Count < 3);
		}

		/// <summary>
		/// Checks that a meter of wood reaches as far across the texture as on the game's spiral staircase, along the grain
		/// and across it, on tops, fronts and ends
		/// </summary>
		[Fact]
		public void WoodKeepsTheGamesScale()
		{
			Vector3 point = new Vector3(-1.5f, SpiralBaseLayout.Height(4), 1f);
			float scale = SpiralBaseLayout.TexturePerMeter;
			Vector2 top = SpiralBaseLayout.WoodUv(point, Vector3.up, 4, 0.3f);
			Assert.Equal(scale, SpiralBaseLayout.WoodUv(point + Vector3.left, Vector3.up, 4, 0.3f).x - top.x, 4);
			Assert.Equal(scale, SpiralBaseLayout.WoodUv(point + Vector3.back, Vector3.up, 4, 0.3f).y - top.y, 4);
			Vector2 front = SpiralBaseLayout.WoodUv(point, Vector3.forward, 4, 0.3f);
			Assert.Equal(scale, SpiralBaseLayout.WoodUv(point + Vector3.left, Vector3.forward, 4, 0.3f).x - front.x, 4);
			Assert.Equal(scale, SpiralBaseLayout.WoodUv(point + Vector3.down, Vector3.forward, 4, 0.3f).y - front.y, 4);
			Vector2 end = SpiralBaseLayout.WoodUv(point, Vector3.left, 4, 0.3f);
			Assert.Equal(scale, SpiralBaseLayout.WoodUv(point + Vector3.back, Vector3.left, 4, 0.3f).x - end.x, 4);
			Assert.Equal(scale, SpiralBaseLayout.WoodUv(point + Vector3.down, Vector3.left, 4, 0.3f).y - end.y, 4);
		}

		/// <summary>
		/// Checks that a step's wood runs on over its nose, from its top down its front
		/// </summary>
		[Fact]
		public void WoodRunsOnOverAStepsNose()
		{
			for (int step = 0; step < SpiralBaseLayout.Steps; step++)
			{
				Vector2 nose = SpiralBaseLayout.FlightCorner(step);
				Vector3 point = new Vector3(nose.x - 0.4f, SpiralBaseLayout.Height(step), nose.y);
				Vector2 top = SpiralBaseLayout.WoodUv(point, Vector3.up, step, 0.2f);
				Vector2 front = SpiralBaseLayout.WoodUv(point, Vector3.forward, step, 0.2f);
				Assert.True(Vector2.Distance(top, front) < 0.0001f, "step " + step + " top " + top.ToString("F4") + " front " + front.ToString("F4"));
			}
		}

		/// <summary>
		/// Checks that every face of the steps between the spiral and the flight, and of the flight's steps, takes its
		/// wood from inside the texture, wherever its wood starts across the grain
		/// </summary>
		[Fact]
		public void WoodStaysInTheTexture()
		{
			Vector3[] facings = { Vector3.up, Vector3.down, Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
			for (int step = 0; step < SpiralBaseLayout.Steps; step++)
			{
				List<Vector2> places = new List<Vector2>(SpiralBaseLayout.Step(step));
				foreach (float x in new[] { -SpiralBaseLayout.Inner, -SpiralBaseLayout.Outer })
				{
					places.Add(new Vector2(x, SpiralBaseLayout.FlightCorner(step).y));
					places.Add(new Vector2(x, SpiralBaseLayout.FlightCorner(step + 1).y));
				}
				foreach (Vector2 place in places)
				{
					foreach (float height in new[] { 0f, SpiralBaseLayout.Height(step) })
					{
						foreach (float start in new[] { SpiralBaseLayout.WoodStart, SpiralBaseLayout.LastWoodStart })
						{
							foreach (Vector3 facing in facings)
							{
								Vector2 uv = SpiralBaseLayout.WoodUv(new Vector3(place.x, height, place.y), facing, step, start);
								Assert.True(uv.x >= SpiralBaseLayout.WoodStart - 0.0001f && uv.x <= SpiralBaseLayout.WoodEnd && uv.y >= 0f && uv.y <= 1f, "step " + step + " at " + place.ToString("F3") + " facing " + facing + " found " + uv.ToString("F3"));
							}
						}
					}
				}
			}
		}

		/// <summary>
		/// A point on the spiral
		/// </summary>
		/// <param name="radius">How far it is from the pole</param>
		/// <param name="angle">Its angle around the pole, in degrees</param>
		/// <param name="height">Its height</param>
		/// <returns>The point</returns>
		private static Vector3 OnSpiral(float radius, float angle, float height)
		{
			float radians = angle * Mathf.Deg2Rad;
			return(new Vector3(radius * Mathf.Cos(radians), height, radius * Mathf.Sin(radians)));
		}

		/// <summary>
		/// Where a point is on the ground, as the cuts take it
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>Its x and z</returns>
		private static Vector2 Ground(Vector3 point)
		{
			return(new Vector2(point.x, point.z));
		}

		/// <summary>
		/// How many wedges hold a point
		/// </summary>
		/// <param name="wedges">The wedges</param>
		/// <param name="point">The point on the ground</param>
		/// <returns>How many keep it on every edge</returns>
		private static int Holding(List<FloorCut.Edge[]> wedges, Vector2 point)
		{
			int count = 0;
			foreach (FloorCut.Edge[] wedge in wedges)
			{
				bool inside = true;
				foreach (FloorCut.Edge edge in wedge)
				{
					if (Vector2.Dot(edge.Normal, point) < edge.Offset)
					{
						inside = false;
					}
				}
				if (inside)
				{
					count++;
				}
			}
			return(count);
		}

		/// <summary>
		/// Whether a point is inside a convex polygon
		/// </summary>
		/// <param name="outline">The polygon's corners in order</param>
		/// <param name="point">The point</param>
		/// <returns>True when it's inside or on a side</returns>
		private static bool Inside(List<Vector2> outline, Vector2 point)
		{
			float way = Mathf.Sign(FloorCut.Area(outline));
			for (int i = 0; i < outline.Count; i++)
			{
				Vector2 from = outline[i];
				Vector2 to = outline[(i + 1) % outline.Count];
				float turn = ((to.x - from.x) * (point.y - from.y)) - ((to.y - from.y) * (point.x - from.x));
				if (turn * way < 0f)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks that two points are within a tenth of a millimeter of each other
		/// </summary>
		/// <param name="expected">The point expected</param>
		/// <param name="actual">The point found</param>
		private static void AssertSame(Vector3 expected, Vector3 actual)
		{
			Assert.True(Vector3.Distance(expected, actual) < 0.0001f, "expected " + expected.ToString("F4") + " but found " + actual.ToString("F4"));
		}
	}
}
