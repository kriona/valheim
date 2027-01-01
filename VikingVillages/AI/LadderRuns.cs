using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out the runs of ladders a viking climbs in one go - a ladder on its own, or ladders that carry on from each
	/// other up the same slope, stacked end to end or overlapping - where the way up each starts and ends on the floors
	/// at its foot and head, and how a path over one is kept whole (see LadderLinks)
	/// </summary>
	internal static class LadderRuns
	{
		/// <summary>
		/// A ladder, or a run of them - where its foot rests and where its head reaches, in the middle of its width. A
		/// link over one has its foot at the floor below and its head at the floor above
		/// </summary>
		internal struct Ladder
		{
			public Vector3 Foot;
			public Vector3 Head;
		}

		/// <summary>
		/// How alike two ladders' headings have to be to carry on from each other, as the cosine of the angle between
		/// them
		/// </summary>
		internal const float SameHeading = 0.95f;

		/// <summary>
		/// How far off one ladder's line, sideways or in height, another's foot can be and still carry on from it, and
		/// how far past its ends, in meters
		/// </summary>
		internal const float LineReach = 0.3f;

		/// <summary>
		/// How far out from a run's foot the way up it starts, and past its head it ends, in meters - clear of the
		/// ladder's own planks and of the edge the navmesh keeps back from them
		/// </summary>
		internal const float FootClear = 0.6f;
		internal const float HeadClear = 0.6f;

		/// <summary>
		/// How near a run's head the way up it can end where a body has no room HeadClear past it, and how much nearer
		/// each spot tried is than the last, in meters (see AboveWithRoom)
		/// </summary>
		internal const float HeadClearLeast = 0.3f;
		internal const float HeadClearStep = 0.1f;

		/// <summary>
		/// How far a corner of a path can be from the end of a link and still be that end, in meters
		/// </summary>
		internal const float LinkEndReach = 0.5f;

		/// <summary>
		/// How far to the side of a run's middle, and above or below its slope, a viking can be and still be on it, and
		/// how far above its foot it has to be to have left the floor, in meters
		/// </summary>
		internal const float OnRunSide = 0.6f;
		internal const float OnRunSlope = 0.6f;
		internal const float OnRunLift = 0.3f;

		/// <summary>
		/// How far above a run's slope a viking can be and still be over its steps, in meters - as high as it rises as it
		/// hops from step to step (see OverRungs)
		/// </summary>
		internal const float OverRunHop = 1.5f;

		/// <summary>
		/// How hard a viking on a ladder is steered back toward its middle, against the way along it, when it's as far
		/// to the side as OnRunSide
		/// </summary>
		internal const float CenterPull = 0.5f;

		/// <summary>
		/// Gets the way a ladder climbs, seen from above
		/// </summary>
		/// <param name="ladder">The ladder</param>
		/// <returns>The way from its foot toward its head, flat and normalized, or zero for one straight up</returns>
		internal static Vector3 Heading(Ladder ladder)
		{
			Vector3 flat = ladder.Head - ladder.Foot;
			flat.y = 0f;
			return((flat.sqrMagnitude < 0.0001f) ? Vector3.zero : flat.normalized);
		}

		/// <summary>
		/// Gets how far a ladder reaches, seen from above
		/// </summary>
		/// <param name="ladder">The ladder</param>
		/// <returns>The flat distance from its foot to its head, in meters</returns>
		internal static float Length(Ladder ladder)
		{
			Vector3 flat = ladder.Head - ladder.Foot;
			flat.y = 0f;
			return(flat.magnitude);
		}

		/// <summary>
		/// Gets how much a ladder rises for each meter it reaches
		/// </summary>
		/// <param name="ladder">The ladder</param>
		/// <returns>Its rise over its reach, or 0 for one that reaches nowhere</returns>
		internal static float Slope(Ladder ladder)
		{
			float length = Length(ladder);
			return((length < 0.01f) ? 0f : (ladder.Head.y - ladder.Foot.y) / length);
		}

		/// <summary>
		/// Gets how far along a ladder's heading a point lies from its foot, and how far to the side of its line, seen
		/// from above
		/// </summary>
		/// <param name="ladder">The ladder</param>
		/// <param name="point">The point</param>
		/// <param name="side">Set to how far to the side it lies, in meters</param>
		/// <returns>How far along it lies, in meters, below zero when it's behind the foot</returns>
		internal static float Along(Ladder ladder, Vector3 point, out float side)
		{
			Vector3 heading = Heading(ladder);
			Vector3 flat = point - ladder.Foot;
			flat.y = 0f;
			float along = Vector3.Dot(flat, heading);
			side = (flat - heading * along).magnitude;
			return(along);
		}

		/// <summary>
		/// Checks whether one ladder carries on from another - both climbing the same way, the second's foot on the first's
		/// line, sideways and in height, and the two meeting or overlapping along it
		/// </summary>
		/// <param name="first">One ladder</param>
		/// <param name="second">The other</param>
		/// <returns>True when they make one run</returns>
		internal static bool CarriesOn(Ladder first, Ladder second)
		{
			if (Length(first) < 0.01f || Length(second) < 0.01f || Vector3.Dot(Heading(first), Heading(second)) < SameHeading)
			{
				return(false);
			}
			float along = Along(first, second.Foot, out float side);
			float height = second.Foot.y - (first.Foot.y + along * Slope(first));
			return(side <= LineReach && Mathf.Abs(height) <= LineReach && along >= -Length(second) - LineReach && along <= Length(first) + LineReach);
		}

		/// <summary>
		/// Joins ladders into the runs a viking climbs in one go - those that carry on from each other, directly or
		/// through others, from the lowest foot among them to the highest head
		/// </summary>
		/// <param name="ladders">The ladders</param>
		/// <returns>The runs</returns>
		internal static List<Ladder> Join(List<Ladder> ladders)
		{
			int[] group = new int[ladders.Count];
			for (int i = 0; i < group.Length; i++)
			{
				group[i] = i;
			}
			for (int i = 0; i < ladders.Count; i++)
			{
				for (int j = i + 1; j < ladders.Count; j++)
				{
					if (CarriesOn(ladders[i], ladders[j]) || CarriesOn(ladders[j], ladders[i]))
					{
						int a = Root(group, i);
						int b = Root(group, j);
						if (a != b)
						{
							group[b] = a;
						}
					}
				}
			}
			Dictionary<int, Ladder> runs = new Dictionary<int, Ladder>();
			List<int> order = new List<int>();
			for (int i = 0; i < ladders.Count; i++)
			{
				int root = Root(group, i);
				if (!runs.TryGetValue(root, out Ladder run))
				{
					runs[root] = ladders[i];
					order.Add(root);
					continue;
				}
				Ladder reference = ladders[root];
				if (Along(reference, ladders[i].Foot, out _) < Along(reference, run.Foot, out _))
				{
					run.Foot = ladders[i].Foot;
				}
				if (Along(reference, ladders[i].Head, out _) > Along(reference, run.Head, out _))
				{
					run.Head = ladders[i].Head;
				}
				runs[root] = run;
			}
			return(order.ConvertAll((int root) => runs[root]));
		}

		/// <summary>
		/// Finds the first ladder of the group a ladder was joined into
		/// </summary>
		/// <param name="group">Each ladder's group, by another ladder in it</param>
		/// <param name="index">The ladder</param>
		/// <returns>The group's first ladder</returns>
		private static int Root(int[] group, int index)
		{
			while (group[index] != index)
			{
				index = group[index];
			}
			return(index);
		}

		/// <summary>
		/// Gets where the way up a run starts, out from its foot - before it's set down on the floor there
		/// </summary>
		/// <param name="run">The run</param>
		/// <returns>The point</returns>
		internal static Vector3 Below(Ladder run)
		{
			return(run.Foot - Heading(run) * FootClear);
		}

		/// <summary>
		/// Gets where the way up a run ends, past its head - before it's set down on the floor there
		/// </summary>
		/// <param name="run">The run</param>
		/// <returns>The point</returns>
		internal static Vector3 Above(Ladder run)
		{
			return(run.Head + Heading(run) * HeadClear);
		}

		/// <summary>
		/// Gets where the way up a run ends, past its head, with room for a body - HeadClear past it, or nearer, down to
		/// HeadClearLeast, where a wall stands close behind that, as on the narrow landing of a Fuling tower, since the
		/// navmesh keeps a body's width back from it
		/// </summary>
		/// <param name="run">The run</param>
		/// <param name="hasRoom">Checks whether a spot has a floor with room for a body on it</param>
		/// <returns>The first spot with room, or the one HeadClear past the head when none has</returns>
		internal static Vector3 AboveWithRoom(Ladder run, System.Func<Vector3, bool> hasRoom)
		{
			Vector3 heading = Heading(run);
			int tries = Mathf.RoundToInt((HeadClear - HeadClearLeast) / HeadClearStep);
			for (int i = 0; i <= tries; i++)
			{
				Vector3 spot = run.Head + heading * (HeadClear - i * HeadClearStep);
				if (hasRoom(spot))
				{
					return(spot);
				}
			}
			return(Above(run));
		}

		/// <summary>
		/// Gets where a run comes up out of a floor its foot is sunk into - the point on its line where its slope reaches
		/// the floor's height, held to its foot and head
		/// </summary>
		/// <param name="run">The run</param>
		/// <param name="floor">The floor's height</param>
		/// <returns>The point</returns>
		internal static Vector3 OutOfFloor(Ladder run, float floor)
		{
			float rise = run.Head.y - run.Foot.y;
			float part = ((rise < 0.01f) ? 0f : Mathf.Clamp01((floor - run.Foot.y) / rise));
			return(Vector3.Lerp(run.Foot, run.Head, part));
		}

		/// <summary>
		/// Gets where the way up a run starts when its foot is sunk into a floor - FootClear out from where it comes up
		/// out of the floor (see OutOfFloor), at the floor's height, so the way starts on the floor in front of the
		/// steps that stand above it
		/// </summary>
		/// <param name="run">The run</param>
		/// <param name="floor">The floor's height</param>
		/// <returns>The point</returns>
		internal static Vector3 BelowOutOf(Ladder run, float floor)
		{
			Vector3 point = OutOfFloor(run, floor) - Heading(run) * FootClear;
			point.y = Mathf.Max(floor, run.Foot.y);
			return(point);
		}

		/// <summary>
		/// How far above a run's foot a floor out from it has to stand for the foot to count as sunk under it, how near
		/// that floor's height the floor in front of where the steps come up out of it has to be for the floor to carry on
		/// there, how far under a surface the next one down is looked for from, in meters, and how many surfaces are
		/// looked at at most (see SunkUnder)
		/// </summary>
		internal const float SunkLeast = 0.3f;
		internal const float SunkLevel = 0.3f;
		internal const float NextSurface = 0.05f;
		internal const int SunkLooks = 4;

		/// <summary>
		/// Finds the floor a run's foot is sunk under, like a boardwalk or raised ground over it or a stone floor it's set
		/// into - the highest one out from its foot, no higher than its head, that carries on in front of where its steps
		/// come up out of it (see BelowOutOf). Something else over the foot, like a bench beside it, doesn't carry on there
		/// and is looked past to what's under it
		/// </summary>
		/// <param name="run">The run</param>
		/// <param name="surfaceUnder">Gets the height of the highest surface under a point that isn't a ladder's, or
		/// negative infinity when there's none</param>
		/// <param name="floor">Set to where the way up starts on that floor, in front of the steps that stand above
		/// it</param>
		/// <returns>False when its foot isn't sunk under one</returns>
		internal static bool SunkUnder(Ladder run, System.Func<Vector3, float> surfaceUnder, out Vector3 floor)
		{
			floor = run.Foot;
			Vector3 from = Below(run);
			from.y = run.Head.y;
			for (int i = 0; i < SunkLooks; i++)
			{
				float height = surfaceUnder(from);
				if (height - run.Foot.y < SunkLeast)
				{
					return(false);
				}
				Vector3 front = BelowOutOf(run, height);
				float carriesOn = surfaceUnder(front + Vector3.up * SunkLevel);
				if (Mathf.Abs(carriesOn - height) <= SunkLevel)
				{
					floor = new Vector3(front.x, carriesOn, front.z);
					return(true);
				}
				from.y = height - NextSurface;
			}
			return(false);
		}

		/// <summary>
		/// Gets the ends of the links that are in only one of two sets - those added, taken away or with an end moved more
		/// than a distance
		/// </summary>
		/// <param name="before">The links before</param>
		/// <param name="after">The links after</param>
		/// <param name="moved">How far an end can move and its link still be the same, in meters</param>
		/// <returns>The ends, a foot and a head for each link</returns>
		internal static List<Vector3> ChangedEnds(List<Ladder> before, List<Ladder> after, float moved)
		{
			List<Vector3> ends = new List<Vector3>();
			AddMissing(before, after, moved, ends);
			AddMissing(after, before, moved, ends);
			return(ends);
		}

		/// <summary>
		/// Adds the ends of the links of one set that aren't in another (see ChangedEnds)
		/// </summary>
		/// <param name="links">The links</param>
		/// <param name="others">The other set</param>
		/// <param name="moved">How far an end can be from the other's and its link still be the same, in meters</param>
		/// <param name="ends">The ends, added to</param>
		private static void AddMissing(List<Ladder> links, List<Ladder> others, float moved, List<Vector3> ends)
		{
			foreach (Ladder link in links)
			{
				if (!others.Exists((Ladder other) => Vector3.Distance(link.Foot, other.Foot) <= moved && Vector3.Distance(link.Head, other.Head) <= moved))
				{
					ends.Add(link.Foot);
					ends.Add(link.Head);
				}
			}
		}

		/// <summary>
		/// Checks whether a point is on the steps of a link's ladders, off the floor at their foot - over them, seen from
		/// above, between where the ladders start, FootClear in from the link's foot, and where they end, HeadClear short
		/// of its head, and near their slope - leaving out the floors at either end
		/// </summary>
		/// <param name="link">The link, its foot at the floor below and its head at the floor above</param>
		/// <param name="point">Where a viking stands</param>
		/// <returns>True when it's on the steps</returns>
		internal static bool OnRungs(Ladder link, Vector3 point)
		{
			return(WithinRungs(link, point, OnRunSlope));
		}

		/// <summary>
		/// Checks whether a point is on the steps of a link's ladders or in a hop over them (see OnRungs) - up to
		/// OverRunHop above their slope rather than OnRunSlope, so a viking hopping from step to step is still on its way
		/// along them
		/// </summary>
		/// <param name="link">The link, its foot at the floor below and its head at the floor above</param>
		/// <param name="point">Where a viking stands</param>
		/// <returns>True when it's on the steps or over them</returns>
		internal static bool OverRungs(Ladder link, Vector3 point)
		{
			return(WithinRungs(link, point, OverRunHop));
		}

		/// <summary>
		/// Checks whether a point is over a link's ladders, seen from above, between where they start and end, no more
		/// than OnRunSlope below their slope and no more than a height above it, and off the floor at their foot (see
		/// OnRungs)
		/// </summary>
		/// <param name="link">The link, its foot at the floor below and its head at the floor above</param>
		/// <param name="point">Where a viking stands</param>
		/// <param name="above">How far above the slope it can be, in meters</param>
		/// <returns>True when it is</returns>
		private static bool WithinRungs(Ladder link, Vector3 point, float above)
		{
			float along = Along(link, point, out float side);
			float start = FootClear;
			float end = Length(link) - HeadClear;
			if (end <= start || along < start || along > end || side > OnRunSide)
			{
				return(false);
			}
			float slope = link.Foot.y + (along - start) / (end - start) * (link.Head.y - link.Foot.y);
			return(slope - point.y <= OnRunSlope && point.y - slope <= above && point.y - link.Foot.y >= OnRunLift);
		}

		/// <summary>
		/// Gets how far above a run's slope a point lies - above the straight line from its foot to its head, at how far
		/// along it the point lies seen from above, held to the run's ends
		/// </summary>
		/// <param name="run">The run, or its link</param>
		/// <param name="point">The point</param>
		/// <returns>How far above the slope it lies, in meters, below zero under it</returns>
		internal static float HeightOffSlope(Ladder run, Vector3 point)
		{
			float length = Length(run);
			float along = Along(run, point, out _);
			float part = ((length < 0.01f) ? 0f : Mathf.Clamp01(along / length));
			return(point.y - Mathf.Lerp(run.Foot.y, run.Head.y, part));
		}

		/// <summary>
		/// Checks whether a point is near a run - within a reach of its line seen from above, from that far before its
		/// foot to that far past its head, and within a rise above or below its slope (see HeightOffSlope)
		/// </summary>
		/// <param name="run">The run, or its link</param>
		/// <param name="point">The point</param>
		/// <param name="reach">How far from its line and past its ends the point can be, in meters</param>
		/// <param name="rise">How far above or below its slope the point can be, in meters</param>
		/// <returns>True when it's near</returns>
		internal static bool Near(Ladder run, Vector3 point, float reach, float rise)
		{
			float along = Along(run, point, out float side);
			return(along >= -reach && along <= Length(run) + reach && side <= reach && Mathf.Abs(HeightOffSlope(run, point)) <= rise);
		}

		/// <summary>
		/// Finds the run whose foot or head is nearest a point, within a reach of it
		/// </summary>
		/// <param name="runs">The runs</param>
		/// <param name="point">The point</param>
		/// <param name="reach">How far from the point an end can be, in meters</param>
		/// <param name="head">Set to true when the nearest end is the run's head, and false when it's its foot</param>
		/// <param name="distance">Set to how far the end is from the point, in meters</param>
		/// <returns>The index of the run in the list, or -1 when no end is within reach</returns>
		internal static int NearestEnd(IReadOnlyList<Ladder> runs, Vector3 point, float reach, out bool head, out float distance)
		{
			int best = -1;
			head = false;
			distance = reach;
			for (int i = 0; i < runs.Count; i++)
			{
				float foot = Vector3.Distance(runs[i].Foot, point);
				if (foot <= distance)
				{
					best = i;
					head = false;
					distance = foot;
				}
				float top = Vector3.Distance(runs[i].Head, point);
				if (top <= distance)
				{
					best = i;
					head = true;
					distance = top;
				}
			}
			return(best);
		}

		/// <summary>
		/// Turns the way a viking on a link's ladders moves to straight along them - up when it was moving at all toward
		/// their head, and down otherwise, which is the safe way off when it was moving sideways - bent back toward their
		/// middle by how far to the side it is (see CenterPull), so it never steps off a side. Its speed and how it moves
		/// up or down are kept
		/// </summary>
		/// <param name="link">The link, its foot at the floor below and its head at the floor above</param>
		/// <param name="point">Where the viking stands</param>
		/// <param name="dir">The way it moves</param>
		/// <returns>The way it moves along the ladders</returns>
		internal static Vector3 SteerAlong(Ladder link, Vector3 point, Vector3 dir)
		{
			Vector3 heading = Heading(link);
			Vector3 flat = new Vector3(dir.x, 0f, dir.z);
			float speed = flat.magnitude;
			if (speed < 0.0001f || heading == Vector3.zero)
			{
				return(dir);
			}
			Vector3 right = new Vector3(heading.z, 0f, -heading.x);
			Vector3 offset = point - link.Foot;
			offset.y = 0f;
			float side = Vector3.Dot(offset, right);
			float way = ((Vector3.Dot(flat, heading) > 0f) ? 1f : -1f);
			Vector3 steer = (heading * way - right * Mathf.Clamp(side / OnRunSide, -1f, 1f) * CenterPull).normalized * speed;
			return(new Vector3(steer.x, dir.y, steer.z));
		}

		/// <summary>
		/// How nearly a move has to point at a corner, seen from above, to be a move toward it, as the cosine of the angle
		/// between them (see MovesAt)
		/// </summary>
		internal const float AimCos = 0.95f;

		/// <summary>
		/// Checks whether a corner of a path is one of a link's ends (see LinkEndReach) - the way a viking on its ladders
		/// keeps to, up or down
		/// </summary>
		/// <param name="link">The link, its foot at the floor below and its head at the floor above</param>
		/// <param name="corner">The corner</param>
		/// <returns>True when it is</returns>
		internal static bool HeadsForEnd(Ladder link, Vector3 corner)
		{
			return(Vector3.Distance(corner, link.Head) <= LinkEndReach || Vector3.Distance(corner, link.Foot) <= LinkEndReach);
		}

		/// <summary>
		/// Gets the end of a link a viking on its ladders sets off for to get to a spot - its head for a spot higher than
		/// the ladders' middle, its foot for one lower
		/// </summary>
		/// <param name="link">The link, its foot at the floor below and its head at the floor above</param>
		/// <param name="target">The spot</param>
		/// <returns>The end</returns>
		internal static Vector3 EndToward(Ladder link, Vector3 target)
		{
			return((target.y >= (link.Foot.y + link.Head.y) * 0.5f) ? link.Head : link.Foot);
		}

		/// <summary>
		/// How far apart the feet of two runs climbing the same way can be, seen from above, for the runs to stand beside
		/// each other, like the ladders side by side up to a house, and how far apart in height their feet and their heads
		/// can be, in meters (see Beside)
		/// </summary>
		internal const float BesideReach = 4f;
		internal const float BesideRise = 0.5f;

		/// <summary>
		/// Checks whether two links stand beside each other, or are the same - climbing the same way between the same two
		/// heights, with their feet near each other
		/// </summary>
		/// <param name="link">One link</param>
		/// <param name="other">The other</param>
		/// <returns>True when they do</returns>
		internal static bool Beside(Ladder link, Ladder other)
		{
			Vector3 apart = other.Foot - link.Foot;
			apart.y = 0f;
			return(apart.magnitude <= BesideReach && Mathf.Abs(other.Foot.y - link.Foot.y) <= BesideRise && Mathf.Abs(other.Head.y - link.Head.y) <= BesideRise && Vector3.Dot(Heading(link), Heading(other)) >= SameHeading);
		}

		/// <summary>
		/// Checks whether a path from one end of a link turns back to the floor at its other end - going down the link or
		/// one beside it when it starts at the head, or up one when it starts at the foot - so a viking on the ladders
		/// would climb the wrong way first
		/// </summary>
		/// <param name="link">The link, its foot at the floor below and its head at the floor above</param>
		/// <param name="fromHead">True when the path starts at its head, false when it starts at its foot</param>
		/// <param name="path">The path's corners</param>
		/// <param name="links">All the links</param>
		/// <returns>True when it does</returns>
		internal static bool TurnsBack(Ladder link, bool fromHead, List<Vector3> path, List<Ladder> links)
		{
			foreach (Ladder other in links)
			{
				if (!Beside(link, other))
				{
					continue;
				}
				Vector3 near = (fromHead ? other.Head : other.Foot);
				Vector3 far = (fromHead ? other.Foot : other.Head);
				for (int i = 0; i + 1 < path.Count; i++)
				{
					if (Vector3.Distance(path[i], near) <= LinkEndReach && Vector3.Distance(path[i + 1], far) <= LinkEndReach)
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// How much farther from the spot a path from a link's other end can stop and still be taken, in meters (see
		/// GetsAsNear)
		/// </summary>
		internal const float AsNearSlack = 0.5f;

		/// <summary>
		/// Checks whether a path gets as near a spot as another does, since a path the game finds can stop short of it
		/// </summary>
		/// <param name="path">The path's corners</param>
		/// <param name="other">The other's</param>
		/// <param name="target">The spot</param>
		/// <returns>True when it does, and false for a path with no corners</returns>
		internal static bool GetsAsNear(List<Vector3> path, List<Vector3> other, Vector3 target)
		{
			if (path.Count == 0 || other.Count == 0)
			{
				return(path.Count > 0);
			}
			return(Vector3.Distance(path[path.Count - 1], target) <= Vector3.Distance(other[other.Count - 1], target) + AsNearSlack);
		}

		/// <summary>
		/// Checks whether a move points at a corner, seen from above, within AimCos
		/// </summary>
		/// <param name="point">Where the mover stands</param>
		/// <param name="dir">The way it moves</param>
		/// <param name="corner">The corner</param>
		/// <returns>True when it does</returns>
		internal static bool MovesAt(Vector3 point, Vector3 dir, Vector3 corner)
		{
			Vector3 flat = new Vector3(dir.x, 0f, dir.z);
			Vector3 way = new Vector3(corner.x - point.x, 0f, corner.z - point.z);
			if (flat.sqrMagnitude < 0.0001f || way.sqrMagnitude < 0.0001f)
			{
				return(false);
			}
			return(Vector3.Dot(flat.normalized, way.normalized) >= AimCos);
		}

		/// <summary>
		/// How near a link's head, seen from above and in height, a held-up viking has to stand to count as held up at
		/// it, in meters, and how many of its path's next corners are looked through for the link's foot (see
		/// HeldAtHeadGoingDown)
		/// </summary>
		internal const float HeadHeldReach = 1.5f;
		internal const float HeadHeldRise = 1f;
		internal const int DownLook = 4;

		/// <summary>
		/// Checks whether a viking stands at the head of a link with its path going down it - within HeadHeldReach of
		/// the link's head seen from above and HeadHeldRise of its height, with the link's foot among its path's next
		/// DownLook corners
		/// </summary>
		/// <param name="link">The link, its foot at the floor below and its head at the floor above</param>
		/// <param name="feet">Where the viking stands</param>
		/// <param name="path">The corners of the path it's following</param>
		/// <returns>True when it does</returns>
		internal static bool HeldAtHeadGoingDown(Ladder link, Vector3 feet, List<Vector3> path)
		{
			Vector3 flat = feet - link.Head;
			flat.y = 0f;
			if (path == null || flat.magnitude > HeadHeldReach || Mathf.Abs(feet.y - link.Head.y) > HeadHeldRise)
			{
				return(false);
			}
			int look = Mathf.Min(path.Count, DownLook);
			for (int i = 0; i < look; i++)
			{
				if (Vector3.Distance(path[i], link.Foot) <= LinkEndReach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether two corners of a path, one after the other, are the two ends of a link, either way
		/// </summary>
		/// <param name="link">The link, its foot at the floor below and its head at the floor above</param>
		/// <param name="from">The first corner</param>
		/// <param name="to">The next</param>
		/// <returns>True when they are</returns>
		internal static bool IsLink(Ladder link, Vector3 from, Vector3 to)
		{
			bool up = (Vector3.Distance(from, link.Foot) <= LinkEndReach && Vector3.Distance(to, link.Head) <= LinkEndReach);
			bool down = (Vector3.Distance(from, link.Head) <= LinkEndReach && Vector3.Distance(to, link.Foot) <= LinkEndReach);
			return(up || down);
		}

		/// <summary>
		/// How far past a link's foot a viking can be and still be in front of its ladders' steps or pressed against the
		/// lowest, a little over FootClear, how far to the side of the link's middle, and how far above the foot it can hop
		/// there and how far below it the floor can lie, in meters (see PastFoot)
		/// </summary>
		internal const float PastFootReach = 0.75f;
		internal const float PastFootSide = 0.5f;
		internal const float PastFootRise = 1.5f;
		internal const float PastFootDrop = 0.6f;

		/// <summary>
		/// Checks whether a viking whose path goes up a link next has already passed the link's foot - between the foot and
		/// the ladders' lowest step, in front of them - so it can walk on to the link's head. One beside or behind the
		/// ladders, short of the foot, on another floor or on its way down the link hasn't
		/// </summary>
		/// <param name="link">The link, its foot at the floor below and its head at the floor above</param>
		/// <param name="point">Where the viking stands</param>
		/// <param name="corner">Its path's next corner</param>
		/// <param name="after">The corner after that</param>
		/// <returns>True when the corner is the link's foot, the one after is its head, and the viking is past the
		/// foot</returns>
		internal static bool PastFoot(Ladder link, Vector3 point, Vector3 corner, Vector3 after)
		{
			if (Vector3.Distance(corner, link.Foot) > LinkEndReach || Vector3.Distance(after, link.Head) > LinkEndReach)
			{
				return(false);
			}
			float along = Along(link, point, out float side);
			float rise = point.y - link.Foot.y;
			return(along >= 0f && along <= PastFootReach && side <= PastFootSide && rise >= -PastFootDrop && rise <= PastFootRise);
		}

		/// <summary>
		/// How far to the side of a link's middle a viking can be, within the half meter a ladder reaches to each side, and
		/// how far above or below the end it's at, to walk onto the ladders from there, in meters (see LinedUp)
		/// </summary>
		internal const float LinedUpSide = 0.4f;
		internal const float LinedUpRise = 1f;

		/// <summary>
		/// Checks whether a viking at one end of a link, with its path going to the other next, is lined up with the ladders
		/// - near enough their middle that the way from where it stands to the other end leads onto their steps, rather
		/// than off their side or into a rail beside them
		/// </summary>
		/// <param name="link">The link, its foot at the floor below and its head at the floor above</param>
		/// <param name="point">Where the viking stands, near its path's next corner seen from above</param>
		/// <param name="corner">Its path's next corner</param>
		/// <param name="after">The corner after that</param>
		/// <returns>True when the two corners are the link's ends, either way, and the viking is lined up</returns>
		internal static bool LinedUp(Ladder link, Vector3 point, Vector3 corner, Vector3 after)
		{
			if (!IsLink(link, corner, after) || Mathf.Abs(point.y - corner.y) > LinedUpRise)
			{
				return(false);
			}
			Along(link, point, out float side);
			return(side <= LinedUpSide);
		}

		/// <summary>
		/// Keeps the ends of a link in a path the game is cleaning up, which leaves out the corners it can see past on
		/// the navmesh - and can see past a link's foot along the floor under the floor its head is on. Of the corners
		/// from the one it starts at to the one it picked as the next to keep, the first link's foot is kept instead, or
		/// its head when the link starts at the corner it starts at
		/// </summary>
		/// <param name="path">The path's corners</param>
		/// <param name="start">The corner it starts at</param>
		/// <param name="next">The corner it picked as the next to keep</param>
		/// <param name="links">The links, each with its foot at the floor below and its head at the floor above</param>
		/// <returns>The next corner to keep</returns>
		internal static int KeepLinks(List<Vector3> path, int start, int next, List<Ladder> links)
		{
			for (int i = start; i < next && i + 1 < path.Count; i++)
			{
				foreach (Ladder link in links)
				{
					if (IsLink(link, path[i], path[i + 1]))
					{
						return((i == start) ? i + 1 : i);
					}
				}
			}
			return(next);
		}
	}
}
