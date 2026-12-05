using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Where a city's PC Vikings stand through a raid (see CITIES.md's Raids) - the gate's guards, 3 Adventurers and
	/// those with nothing to shoot with hold the gate nearest the raid, and every other archer goes up on the walls on
	/// the raid's side to shoot down at it
	/// </summary>
	internal static class CityRaid
	{
		/// <summary>
		/// How many of a city's Adventurers hold the gate
		/// </summary>
		internal const int GateAdventurers = 3;

		/// <summary>
		/// How far along the walls the archers spread around the point nearest the raid, how far apart along the gate
		/// those holding it stand, and how far in from the gate they stand, in meters
		/// </summary>
		internal const float WallSpread = 30f;
		internal const float GateSpread = 8f;
		internal const float GateIn = 5f;

		/// <summary>
		/// How far from each end of a side of the walls its archers keep, clear of the towers, in meters
		/// </summary>
		internal const float CornerClear = 8f;

		/// <summary>
		/// Works out how far a Viking stands from the middle of its spot's spread, the same for it every time
		/// </summary>
		/// <param name="hash">A number of the Viking's own, from its ZDO</param>
		/// <param name="width">How wide the spread is, in meters</param>
		/// <returns>How far along, from minus half the width to half of it, in meters</returns>
		internal static float Shift(int hash, float width)
		{
			return(((hash & 0xFFFF) / 65535f - 0.5f) * width);
		}

		/// <summary>
		/// Finds the side of the walls a point is nearest, or farthest past
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>The side, as an index into CityLayout.Sides</returns>
		internal static int SideFacing(CityLayout.Box line, Vector2 point)
		{
			int best = 0;
			float bestPast = float.MinValue;
			for (int side = 0; side < 4; side++)
			{
				float past = Vector2.Dot(point, CityLayout.Sides[side]) - CityLayout.Reach(line, side);
				if (past > bestPast)
				{
					best = side;
					bestPast = past;
				}
			}
			return(best);
		}

		/// <summary>
		/// Works out where an archer stands on the walls, seen from above - on the side facing the raid, across from it
		/// and shifted along the side, keeping CornerClear from its ends
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="raid">The raid's middle, in the city's coordinates</param>
		/// <param name="shift">How far along the side from across the raid, in meters</param>
		/// <returns>The point on the walls' line</returns>
		internal static Vector2 WallPoint(CityLayout.Box line, Vector2 raid, float shift)
		{
			int side = SideFacing(line, raid);
			Vector2 axis = CityWalls.AxisOf(side);
			float a = Vector2.Dot(line.Min, axis);
			float b = Vector2.Dot(line.Max, axis);
			float low = Mathf.Min(a, b) + CornerClear;
			float high = Mathf.Max(a, b) - CornerClear;
			float along = ((low <= high) ? Mathf.Clamp(Vector2.Dot(raid, axis) + shift, low, high) : (low + high) / 2f);
			return(CityLayout.Sides[side] * CityLayout.Reach(line, side) + axis * along);
		}

		/// <summary>
		/// Finds the gate nearest the raid
		/// </summary>
		/// <param name="gates">Where each gate stands on the walls' line</param>
		/// <param name="raid">The raid's middle, in the city's coordinates</param>
		/// <returns>Its index, or -1 when the city has none</returns>
		internal static int NearestGate(Vector2[] gates, Vector2 raid)
		{
			int best = -1;
			for (int i = 0; i < gates.Length; i++)
			{
				if (best < 0 || Vector2.Distance(gates[i], raid) < Vector2.Distance(gates[best], raid))
				{
					best = i;
				}
			}
			return(best);
		}

		/// <summary>
		/// Works out where one of those holding a gate stands - GateIn inside it, shifted along it
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="gate">Where the gate stands on the line</param>
		/// <param name="shift">How far along the gate from its middle, in meters</param>
		/// <returns>The spot, in the city's coordinates</returns>
		internal static Vector2 GatePoint(CityLayout.Box line, Vector2 gate, float shift)
		{
			int side = CityMoat.SideOf(line, gate);
			Vector2 inward = ((side >= 0) ? -CityLayout.Sides[side] : (line.Center - gate).normalized);
			return(gate + inward * GateIn + new Vector2(-inward.y, inward.x) * shift);
		}
	}
}
