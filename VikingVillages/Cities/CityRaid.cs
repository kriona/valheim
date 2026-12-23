using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Where a city's PC Vikings, its guests and a Dvergr envoy stand through a raid (see CITIES.md's Raids) - the
	/// gate's guards, 3 Adventurers, a Dvergr envoy's support mages and those with nothing to shoot with hold the gate
	/// nearest the raid, and every other archer and the rest of the envoy go up on the walls on the raid's side to shoot
	/// down at it
	/// </summary>
	internal static class CityRaid
	{
		/// <summary>
		/// How many of a city's Adventurers hold the gate
		/// </summary>
		internal const int GateAdventurers = 3;

		/// <summary>
		/// Where one of a Dvergr envoy stands through a raid on a city
		/// </summary>
		internal enum EnvoyPlace
		{
			Gate,
			Walls,
			Plaza
		}

		/// <summary>
		/// Works out where one of a Dvergr envoy stands through a raid on a city - clustered together in the plaza against
		/// fliers, as every one of them does, holding the gate for a support mage, and up on the walls for the rest
		/// </summary>
		/// <param name="supportMage">Whether it's a support mage, who heals and shields rather than fights</param>
		/// <param name="fliers">Whether the raid sends fliers</param>
		/// <returns>Its place</returns>
		internal static EnvoyPlace PlaceOfEnvoy(bool supportMage, bool fliers)
		{
			if (fliers)
			{
				return(EnvoyPlace.Plaza);
			}
			return(supportMage ? EnvoyPlace.Gate : EnvoyPlace.Walls);
		}

		/// <summary>
		/// Checks whether one of a Dvergr envoy's rogues and mages is alert, its weapon drawn, for a raid - all through a
		/// raid on the city they visit, with an enemy in sight or not, unless it's sitting, as a mage does with the Jarl
		/// until the two are up
		/// </summary>
		/// <param name="city">Whether they visit a city</param>
		/// <param name="guest">Whether it's a Dvergr traveler or of a wandering trader's party, rather than of an
		/// envoy</param>
		/// <param name="seated">Whether it's sitting</param>
		/// <param name="raid">Whether a raid is on the city</param>
		/// <returns>True when it is</returns>
		internal static bool EnvoyAlert(bool city, bool guest, bool seated, bool raid)
		{
			return(city && !guest && !seated && raid);
		}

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
		/// How far past the moat's far bank those going out to fight head, in meters
		/// </summary>
		internal const float SallyPast = 8f;

		/// <summary>
		/// The ZDO keys a PC viking notes through a raid on its city - that it carries a bow, and that it has run out of
		/// arrows with none to take or craft - and the city's anchor notes once every archer has, and its gates are open
		/// for its vikings to go out and fight
		/// </summary>
		public static readonly int BowKey = "kriona.VikingVillages.cityRaidBow".GetStableHashCode();
		public static readonly int NoArrowsKey = "kriona.VikingVillages.cityRaidNoArrows".GetStableHashCode();
		public static readonly int SallyKey = "kriona.VikingVillages.cityRaidSally".GetStableHashCode();

		/// <summary>
		/// Checks whether a city's archers have all run out of arrows, so its vikings go out to fight
		/// </summary>
		/// <param name="archers">How many of its PC vikings carry a bow</param>
		/// <param name="outOfArrows">How many of them have run out with none to take or craft</param>
		/// <returns>True when they all have</returns>
		internal static bool AllOutOfArrows(int archers, int outOfArrows)
		{
			return(archers > 0 && outOfArrows >= archers);
		}

		/// <summary>
		/// How often a city's viking looks through a raid for a food it carries to eat, in seconds - long enough for it to
		/// fight on between two foods, since the eating animation holds it still
		/// </summary>
		internal const float EatInterval = 5f;

		/// <summary>
		/// Checks whether a viking eats what it carries through a raid once one of its foods runs low (see
		/// VikingFood.TopUpAt), hurt or not and in the middle of a fight too - any of a city's own vikings, PC or NPC, up
		/// and aware of the raid. A guest eats what it carries at any time, raid or not
		/// </summary>
		/// <param name="city">Whether its village is a city</param>
		/// <param name="guest">Whether it's a traveler staying there</param>
		/// <param name="noticed">Whether a raid is on and it has noticed it</param>
		/// <param name="inBed">Whether it's in bed</param>
		/// <param name="attacking">Whether it's in the middle of an attack, which it finishes first</param>
		/// <returns>True when it does</returns>
		internal static bool EatsCarried(bool city, bool guest, bool noticed, bool inBed, bool attacking)
		{
			return(city && !guest && noticed && !inBed && !attacking);
		}

		/// <summary>
		/// Works out where those going out to fight head - straight out of the gate, SallyPast beyond the moat
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="gate">Where the gate stands on the line</param>
		/// <param name="moatTo">How far out from the line the moat's far bank is, in meters</param>
		/// <returns>The spot, in the city's coordinates</returns>
		internal static Vector2 SallyPoint(CityLayout.Box line, Vector2 gate, float moatTo)
		{
			int side = CityMoat.SideOf(line, gate);
			Vector2 outward = ((side >= 0) ? CityLayout.Sides[side] : (gate - line.Center).normalized);
			return(gate + outward * (moatTo + SallyPast));
		}

		/// <summary>
		/// Works out where a Viking falls in a spread, the same for it every time - its number scrambled first, since the
		/// Vikings a client makes together have ZDOs numbered one after another, whose low bits barely differ
		/// </summary>
		/// <param name="hash">A number of the Viking's own, from its ZDO</param>
		/// <returns>Where it falls, from 0 to 1</returns>
		internal static float Spread(int hash)
		{
			return((FarmSpawns.Mix((uint)hash) >> 8) / 16777215f);
		}

		/// <summary>
		/// Works out how far a Viking stands from the middle of its spot's spread, the same for it every time (see
		/// Spread)
		/// </summary>
		/// <param name="hash">A number of the Viking's own, from its ZDO</param>
		/// <param name="width">How wide the spread is, in meters</param>
		/// <returns>How far along, from minus half the width to half of it, in meters</returns>
		internal static float Shift(int hash, float width)
		{
			return((Spread(hash) - 0.5f) * width);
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
		/// Checks whether a spot is up on a city's walls, towers or gates - up top, within depth inside the walls' line or
		/// out to the moat's near bank, where the towers jut out
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="moatFrom">How far out from the line the moat's near bank is, in meters</param>
		/// <param name="depth">How far in from the line still counts as on the walls, in meters</param>
		/// <param name="point">The spot, in the city's coordinates</param>
		/// <param name="rise">How far above the city's ground it is, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool OnWalls(CityLayout.Box line, float moatFrom, float depth, Vector2 point, float rise)
		{
			return(rise >= CityWallTops.MinRise && line.Grow(moatFrom).Contains(point) && !line.Grow(-depth).Contains(point));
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
