using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The city's watch (see PLAINS_CITIES.md's Watch) - the 12 roles of those on watch at any hour, a lookout by each of
	/// the 4 towers, 2 at each gate, and with 2 gates 2 patrolling the walls and 2 the streets, each gate past the second
	/// taking one of each for its guards - and where each stands or walks. Two shifts are
	/// on watch at any hour, the Morning or Afternoon shift with the Day or Night shift, so each pair takes half of the
	/// roles, given out at random each day and kept all shift. A harbor has 6 roles, 4 at its Gate and 2 patrolling its
	/// decks, with their spots from its HarborWatch, and an Ashlands city 6, 2 at each gate, one on the walls and one in
	/// the streets
	/// </summary>
	/// <remarks>
	/// For now the lookouts stand on the ground inside the towers and gates, and the wall patrol walks the ring road
	/// under the walls
	/// </remarks>
	internal static class CityWatch
	{
		/// <summary>
		/// What a Watch viking does on watch
		/// </summary>
		internal enum Kind
		{
			Tower,
			Gate,
			Walls,
			Streets
		}

		/// <summary>
		/// One role - what it is and which tower or gate, or which of the two patrols
		/// </summary>
		internal struct Role
		{
			public Kind Kind;
			public int Index;

			/// <summary>
			/// Makes a role
			/// </summary>
			/// <param name="kind">What it is</param>
			/// <param name="index">Which tower, gate place or patrol</param>
			public Role(Kind kind, int index)
			{
				Kind = kind;
				Index = index;
			}
		}

		/// <summary>
		/// The roles of the Morning and Afternoon shifts, and of the Day and Night shifts, in a city with 2 gates - two
		/// towers' lookouts, the same place at each gate (by Index - gate times 2 plus place), and one of each patrol
		/// </summary>
		private static readonly Role[] FirstHalf = { new Role(Kind.Tower, 0), new Role(Kind.Tower, 1), new Role(Kind.Gate, 0), new Role(Kind.Gate, 2), new Role(Kind.Walls, 0), new Role(Kind.Streets, 0) };
		private static readonly Role[] SecondHalf = { new Role(Kind.Tower, 2), new Role(Kind.Tower, 3), new Role(Kind.Gate, 1), new Role(Kind.Gate, 3), new Role(Kind.Walls, 1), new Role(Kind.Streets, 1) };

		/// <summary>
		/// The roles of the same shifts in a harbor - each has a guard on its Gate's deck, one upstairs and a patrol. All
		/// 4 guards are at the one Gate, and half their Index is their spot there, on the deck or upstairs
		/// </summary>
		private static readonly Role[] MistlandsFirstHalf = { new Role(Kind.Gate, 0), new Role(Kind.Gate, 1), new Role(Kind.Streets, 0) };
		private static readonly Role[] MistlandsSecondHalf = { new Role(Kind.Gate, 2), new Role(Kind.Gate, 3), new Role(Kind.Streets, 1) };

		/// <summary>
		/// The roles of the same shifts in an Ashlands or Deep North city, which has 2 gates and half a Plains city's Watch -
		/// each has a guard at each gate, and one patrols the walls while the other patrols the streets
		/// </summary>
		private static readonly Role[] AshlandsFirstHalf = { new Role(Kind.Gate, 0), new Role(Kind.Gate, 2), new Role(Kind.Walls, 0) };
		private static readonly Role[] AshlandsSecondHalf = { new Role(Kind.Gate, 1), new Role(Kind.Gate, 3), new Role(Kind.Streets, 1) };

		/// <summary>
		/// The patrols each gate past the first two takes the guards of, by the gate past the second and the half - the
		/// third gate the first half's patrol of the walls and the second half's of the streets, the fourth the other two,
		/// so a city with 4 gates has no patrols
		/// </summary>
		private static readonly Role[,] GuardsFrom =
		{
			{ new Role(Kind.Walls, 0), new Role(Kind.Streets, 1) },
			{ new Role(Kind.Streets, 0), new Role(Kind.Walls, 1) }
		};

		/// <summary>
		/// Lists the roles of one half of the watch in a city with a number of gates - those of a city with 2 (see
		/// FirstHalf and SecondHalf), with a patrol of each half turned into a guard of each gate past the second (see
		/// GuardsFrom), in the place at the gate that half keeps
		/// </summary>
		/// <param name="second">True for the Day and Night shifts' half, false for the Morning and Afternoon's</param>
		/// <param name="gates">How many gates the city has</param>
		/// <returns>The roles, 6 of them</returns>
		internal static Role[] HalfFor(bool second, int gates)
		{
			Role[] half = (Role[])(second ? SecondHalf : FirstHalf).Clone();
			int place = (second ? 1 : 0);
			for (int gate = CityLayout.GateCount; gate < Mathf.Min(gates, CityLayout.MostGates); gate++)
			{
				Role patrol = GuardsFrom[gate - CityLayout.GateCount, place];
				int at = System.Array.FindIndex(half, (Role role) => role.Kind == patrol.Kind && role.Index == patrol.Index);
				half[at] = new Role(Kind.Gate, gate * 2 + place);
			}
			return(half);
		}

		/// <summary>
		/// Gets the roles of one half of the watch in a kind of city whose roles don't go by how many gates it has
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <param name="second">True for the Day and Night shifts' half, false for the Morning and Afternoon's</param>
		/// <returns>The roles, only read, or null for a Plains city's, which do (see HalfFor)</returns>
		private static Role[] OwnHalf(CityKind city, bool second)
		{
			if (city == CityKind.Mistlands)
			{
				return(second ? MistlandsSecondHalf : MistlandsFirstHalf);
			}
			if (city == CityKind.Ashlands || city == CityKind.DeepNorth)
			{
				return(second ? AshlandsSecondHalf : AshlandsFirstHalf);
			}
			return(null);
		}

		/// <summary>
		/// How far in from a tower's corner or a gate a lookout stands, and how far apart a gate's two stand, in meters
		/// </summary>
		private const float TowerIn = 7f;
		private const float GateIn = 6f;
		private const float GateApart = 4f;

		/// <summary>
		/// How far in from a gate its guard stands to open or close the gates, in meters - just past where its Darkwood
		/// Gates' ends swing to
		/// </summary>
		internal const float GateWorkIn = 3.5f;

		/// <summary>
		/// Picks a Watch viking's role for a day's shift - the roles of its shift's half shuffled by the day, the shift's
		/// vikings taking them in order
		/// </summary>
		/// <param name="shift">The shift</param>
		/// <param name="index">The viking's place among its shift's (see MatesOf)</param>
		/// <param name="day">The game's day the shift started</param>
		/// <param name="gates">How many gates the city has</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), of which only a Plains city's roles go by its gates, or
		/// null for a Plains city</param>
		/// <returns>The role</returns>
		internal static Role RoleFor(CityProfessions.Shift shift, int index, int day, int gates, CityKind city = null)
		{
			bool second = (shift != CityProfessions.Shift.Morning && shift != CityProfessions.Shift.Afternoon);
			Role[] half = OwnHalf(city, second) ?? HalfFor(second, gates);
			List<int> order = new List<int>();
			for (int i = 0; i < half.Length; i++)
			{
				order.Add(i);
			}
			// A shuffle of the day's own, the same on every client
			uint seed = (uint)(day * 7919 + (int)shift * 104729 + 1);
			for (int i = order.Count - 1; i > 0; i--)
			{
				seed = seed * 1664525u + 1013904223u;
				int j = (int)(seed % (uint)(i + 1));
				int swap = order[i];
				order[i] = order[j];
				order[j] = swap;
			}
			return(half[order[((index % half.Length) + half.Length) % half.Length]]);
		}

		/// <summary>
		/// Works out where a role stands or walks, in the city's coordinates on its level ground
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="role">The role</param>
		/// <returns>The spot to stand at, or the points to patrol around in turn</returns>
		internal static List<Vector2> PointsFor(CityPlan plan, Role role)
		{
			if (plan.Harbor != null)
			{
				return(plan.Harbor.PointsFor(role));
			}
			List<Vector2> points = new List<Vector2>();
			switch (role.Kind)
			{
				case Kind.Tower:
					{
						CityLayout.Box line = plan.Walls.Line;
						Vector2[] corners = { line.Min, new Vector2(line.Max.x, line.Min.y), line.Max, new Vector2(line.Min.x, line.Max.y) };
						Vector2 corner = corners[role.Index % corners.Length];
						points.Add(corner + (line.Center - corner).normalized * TowerIn);
						break;
					}
				case Kind.Gate:
					{
						int gate = role.Index / 2;
						if (gate >= plan.Walls.Gates.Length)
						{
							break;
						}
						points.Add(GatePoint(plan.Walls.Line, plan.Walls.Gates[gate], role.Index % 2, GateIn));
						break;
					}
				case Kind.Walls:
					points.AddRange(Loop(Middle(plan.Walls.RingInner, plan.Walls.RingOuter), role.Index));
					break;
				case Kind.Streets:
					points.AddRange(Loop(Middle(plan.Layout.Plaza, plan.Layout.PlazaRoad), role.Index));
					break;
			}
			return(points);
		}

		/// <summary>
		/// Checks whether a role keeps watch up on the walls - each tower's lookout, the second of each gate's two, and
		/// the patrol of the walls - while the first of each gate's stands by it, where a player can talk to them, and the
		/// other patrol walks the streets
		/// </summary>
		/// <param name="role">The role</param>
		/// <returns>True when it does</returns>
		internal static bool UpTop(Role role)
		{
			return(role.Kind == Kind.Tower || role.Kind == Kind.Walls || (role.Kind == Kind.Gate && role.Index % 2 == 1));
		}

		/// <summary>
		/// How far from its gate or its tower's corner a lookout up on the walls goes at night for a clear shot, in meters -
		/// a gate's staying near enough to come down and work it
		/// </summary>
		internal const float GateRoam = 15f;
		internal const float TowerRoam = 25f;

		/// <summary>
		/// Gets how far from its post a role that keeps watch up on the walls goes at night for a clear shot
		/// </summary>
		/// <param name="role">The role</param>
		/// <returns>The distance, in meters - without end for the walls' patrol, which has no one post</returns>
		internal static float RoamFor(Role role)
		{
			switch (role.Kind)
			{
				case Kind.Gate:
					return(GateRoam);
				case Kind.Tower:
					return(TowerRoam);
				default:
					return(float.PositiveInfinity);
			}
		}

		/// <summary>
		/// Checks whether a role leaves its post at night for a clear shot - one up on the walls (see UpTop), but not a
		/// gate's while the guard on the ground there is away, as it's the only one left to work the gate
		/// </summary>
		/// <param name="role">The role</param>
		/// <param name="groundGuardAway">Whether the guard on the ground at its gate is away</param>
		/// <returns>True when it does</returns>
		internal static bool MovesForShot(Role role, bool groundGuardAway)
		{
			return(UpTop(role) && !(role.Kind == Kind.Gate && groundGuardAway));
		}

		/// <summary>
		/// Works out where a role that keeps watch up on the walls stands or walks, seen from above, in the city's
		/// coordinates - a tower's lookout on its tower, a gate's on its gate beside the way through, and the patrol of
		/// the walls from tower to tower, the two going opposite ways (see Loop)
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="role">The role</param>
		/// <returns>The spot to stand at, or the points to patrol around in turn, or none for a role that keeps watch on
		/// the ground, or in a harbor, which has no walls</returns>
		internal static List<Vector2> TopPointsFor(CityPlan plan, Role role)
		{
			List<Vector2> points = new List<Vector2>();
			if (!UpTop(role) || plan.Harbor != null)
			{
				return(points);
			}
			CityLayout.Box line = plan.Walls.Line;
			switch (role.Kind)
			{
				case Kind.Tower:
					{
						Vector2[] corners = { line.Min, new Vector2(line.Max.x, line.Min.y), line.Max, new Vector2(line.Min.x, line.Max.y) };
						points.Add(corners[role.Index % corners.Length]);
						break;
					}
				case Kind.Gate:
					{
						int gate = role.Index / 2;
						if (gate >= plan.Walls.Gates.Length)
						{
							break;
						}
						Vector2 at = plan.Walls.Gates[gate];
						Vector2 inward = Inward(line, at);
						points.Add(at + new Vector2(-inward.y, inward.x) * (GateApart / 2f));
						break;
					}
				case Kind.Walls:
					points.AddRange(Loop(line, role.Index));
					break;
			}
			return(points);
		}

		/// <summary>
		/// Finds the piece of the walls a lookout keeps watch in - its tower, the one nearest its corner, or its gate, the
		/// one nearest its opening
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="role">The role</param>
		/// <returns>The piece, an index into the walls' Pieces, or -1 for a patrol or a gate the city doesn't have</returns>
		internal static int PieceFor(CityPlan plan, Role role)
		{
			CityLayout.Box line = plan.Walls.Line;
			CityWalls.Kind kind;
			Vector2 at;
			if (role.Kind == Kind.Tower)
			{
				Vector2[] corners = { line.Min, new Vector2(line.Max.x, line.Min.y), line.Max, new Vector2(line.Min.x, line.Max.y) };
				kind = CityWalls.Kind.Tower;
				at = corners[role.Index % corners.Length];
			}
			else if (role.Kind == Kind.Gate && role.Index / 2 < plan.Walls.Gates.Length)
			{
				kind = CityWalls.Kind.Gate;
				at = plan.Walls.Gates[role.Index / 2];
			}
			else
			{
				return(-1);
			}
			int nearest = -1;
			float nearestDistance = float.MaxValue;
			for (int piece = 0; piece < plan.Walls.Pieces.Count; piece++)
			{
				CityWalls.Placed placed = plan.Walls.Pieces[piece];
				float distance = Vector2.Distance(placed.Position, at);
				if (placed.Kind == kind && distance < nearestDistance)
				{
					nearest = piece;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Lists the spots a lookout's tower or gate marks to stand idle at (see CityPlan.IdleSign) - those up on the walls
		/// for a role that keeps watch up top, and those on the ground for one that keeps it there (see UpTop). In a harbor,
		/// each guard of the Gate has one of them (see HarborWatch.MarksFor)
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="role">The role</param>
		/// <returns>The spots, none for a patrol</returns>
		internal static List<CityPlan.Mark> IdleMarksFor(CityPlan plan, Role role)
		{
			if (plan.Harbor != null)
			{
				return(plan.Harbor.MarksFor(role));
			}
			int piece = PieceFor(plan, role);
			bool upTop = UpTop(role);
			return(plan.IdleSpots.FindAll((CityPlan.Mark mark) => piece >= 0 && mark.Wall == piece && CityWallTops.IsUpTop(mark.Position.y, 0f) == upTop));
		}

		/// <summary>
		/// Works out a spot on one side of the way in from a gate, the side a guard's place there keeps to - its post, or
		/// where it stands to open or close the gates (see GateWorkIn)
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="gate">Where the gate stands on the line</param>
		/// <param name="place">The guard's place at the gate, 0 or 1</param>
		/// <param name="inFrom">How far in from the gate, in meters</param>
		/// <returns>The spot, in the city's coordinates</returns>
		internal static Vector2 GatePoint(CityLayout.Box line, Vector2 gate, int place, float inFrom)
		{
			Vector2 inward = Inward(line, gate);
			Vector2 aside = new Vector2(-inward.y, inward.x) * ((place == 0) ? GateApart / 2f : -GateApart / 2f);
			return(gate + inward * inFrom + aside);
		}

		/// <summary>
		/// Works out the way into the city from a gate - straight in from the side of the walls it's on, wherever along
		/// that side it stands
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="gate">Where the gate stands on the line</param>
		/// <returns>The way in</returns>
		internal static Vector2 Inward(CityLayout.Box line, Vector2 gate)
		{
			int side = CityMoat.SideOf(line, gate);
			return((side >= 0) ? -CityLayout.Sides[side] : (line.Center - gate).normalized);
		}

		/// <summary>
		/// Works out the box halfway between two boxes, one inside the other - the middle of the road between them
		/// </summary>
		/// <param name="inner">The inner box</param>
		/// <param name="outer">The outer box</param>
		/// <returns>The box</returns>
		private static CityLayout.Box Middle(CityLayout.Box inner, CityLayout.Box outer)
		{
			return(CityLayout.Box.Of((inner.Min + outer.Min) / 2f, (inner.Max + outer.Max) / 2f));
		}

		/// <summary>
		/// Lists a box's corners in turn, the second patrol going around the other way from the opposite corner, so the two
		/// pass each other
		/// </summary>
		/// <param name="box">The box</param>
		/// <param name="index">Which patrol</param>
		/// <returns>The corners</returns>
		private static List<Vector2> Loop(CityLayout.Box box, int index)
		{
			Vector2 southEast = new Vector2(box.Max.x, box.Min.y);
			Vector2 northWest = new Vector2(box.Min.x, box.Max.y);
			if (index % 2 == 1)
			{
				return(new List<Vector2> { box.Max, southEast, box.Min, northWest });
			}
			return(new List<Vector2> { box.Min, southEast, box.Max, northWest });
		}

		/// <summary>
		/// Finds a Watch viking's role on today's shift, among the Watch vikings of its shift this client has
		/// </summary>
		/// <param name="village">Its city</param>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="role">Its role</param>
		/// <returns>False for a viking that isn't of the Watch</returns>
		internal static bool RoleOf(Village village, ZDO zdo, out Role role)
		{
			role = new Role(Kind.Streets, 0);
			if (CityProfessions.Of(zdo) != CityProfessions.Profession.Watch || EnvMan.instance == null)
			{
				return(false);
			}
			CityProfessions.Shift shift = CityProfessions.ShiftOf(zdo);
			List<string> mates = MatesOf(village, shift);
			int index = Mathf.Max(0, mates.IndexOf(CityStandIns.PlaceOf(zdo)));
			CityKind city = CityKind.BaseOf(village);
			CityPlan plan = ((village.Zdo != null && city == CityKind.Plains) ? CityBuilder.PlanOf(village.Zdo) : null);
			int gates = ((plan != null) ? plan.Walls.Gates.Length : CityLayout.GateCount);
			role = RoleFor(shift, index, ShiftDay(shift, EnvMan.instance.GetDay(), DayClock.Now()), gates, city);
			return(true);
		}

		/// <summary>
		/// Seconds a city's Watch vikings of a shift are kept before they're found again - their roles are asked for
		/// every update by the Watch and the vikings waiting at the gates, and finding them goes through every object
		/// across the city
		/// </summary>
		private const float MatesInterval = 2f;

		/// <summary>
		/// The places of a city's Watch vikings of a shift as last found, and when
		/// </summary>
		private class Mates
		{
			public float At;
			public List<string> Places = new List<string>();
		}

		/// <summary>
		/// Each city's Watch vikings of each shift as last found, by the city's generator's ZDO and the shift
		/// </summary>
		private static readonly Dictionary<(ZDOID City, CityProfessions.Shift Shift), Mates> matesKept = new Dictionary<(ZDOID City, CityProfessions.Shift Shift), Mates>();

		/// <summary>
		/// The objects across a city as MatesOf gathers them, kept to fill again
		/// </summary>
		private static readonly List<ZDO> matesZdos = new List<ZDO>();

		/// <summary>
		/// Lists the places of a city's Watch vikings of a shift this client has (see CityStandIns.PlaceOf), townsfolk
		/// only, in the order their roles are given out by (see CityGuardRelief.InOrder) - an Adventurer standing in for
		/// one of them has theirs - kept for MatesInterval seconds
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="shift">The shift</param>
		/// <returns>The places, kept for the next callers, so not to be changed</returns>
		private static List<string> MatesOf(Village village, CityProfessions.Shift shift)
		{
			Mates mates;
			if (village.Zdo == null)
			{
				mates = new Mates();
			}
			else if (!matesKept.TryGetValue((village.Zdo.m_uid, shift), out mates))
			{
				mates = new Mates();
				matesKept[(village.Zdo.m_uid, shift)] = mates;
			}
			else if (Time.time - mates.At < MatesInterval)
			{
				return(mates.Places);
			}
			mates.At = Time.time;
			List<string> places = new List<string>();
			matesZdos.Clear();
			VillageRespawn.ZdosNear(village.Middle, village.Radius + VillagePortals.FarmMatch, matesZdos);
			foreach (ZDO other in matesZdos)
			{
				// One of the Watch standing in for another profession keeps its place among them, so the others' roles stay
				// as they were given out
				bool keepsWatch = (CityProfessions.OwnOf(other) == CityProfessions.Profession.Watch || CityProfessions.Of(other) == CityProfessions.Profession.Watch);
				if (keepsWatch && CityProfessions.ShiftOf(other) == shift && CityFolk.IsTownsfolk(other))
				{
					places.Add(CityStandIns.PlaceOf(other));
				}
			}
			matesZdos.Clear();
			mates.Places = CityGuardRelief.InOrder(places);
			return(mates.Places);
		}

		/// <summary>
		/// Forgets the Watch vikings found in the world being left
		/// </summary>
		public static void Forget()
		{
			matesKept.Clear();
		}

		/// <summary>
		/// Works out the day a shift's last watch started - today's, but for the Night and Afternoon shifts before noon
		/// the day before, as they started that evening or afternoon and keep its roles until they're relieved
		/// </summary>
		/// <param name="shift">The shift</param>
		/// <param name="day">The game's day</param>
		/// <param name="dayFraction">How far through the day it is, from 0 at midnight</param>
		/// <returns>The day</returns>
		internal static int ShiftDay(CityProfessions.Shift shift, int day, float dayFraction)
		{
			bool startedYesterday = ((shift == CityProfessions.Shift.Night || shift == CityProfessions.Shift.Afternoon) && dayFraction < 0.5f);
			return(startedYesterday ? day - 1 : day);
		}

		/// <summary>
		/// Gets the shift that relieves another - each of the two shifts sharing half the roles takes over from the other
		/// (see FirstHalf and SecondHalf)
		/// </summary>
		/// <param name="shift">The shift going off watch</param>
		/// <returns>The shift coming on</returns>
		internal static CityProfessions.Shift Relief(CityProfessions.Shift shift)
		{
			switch (shift)
			{
				case CityProfessions.Shift.Morning:
					return(CityProfessions.Shift.Afternoon);
				case CityProfessions.Shift.Afternoon:
					return(CityProfessions.Shift.Morning);
				case CityProfessions.Shift.Day:
					return(CityProfessions.Shift.Night);
				default:
					return(CityProfessions.Shift.Day);
			}
		}
	}
}
