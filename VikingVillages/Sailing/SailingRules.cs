using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules the Sailing event goes by, worked out apart from the game so they can be tested - its daily chance and
	/// cooldown, where in the world a ship comes, how many Vikings sail on one and from which biome, when an event put
	/// off tries again, and which biomes a player on board is safe in (see SailingEvent)
	/// </summary>
	internal static class SailingRules
	{
		/// <summary>
		/// The chance the event happens on a day, and how many days after the day a ship comes another can - two, so a day
		/// always passes between ships
		/// </summary>
		internal const float Chance = 0.15f;
		internal const int CooldownDays = 2;

		/// <summary>
		/// How far from the middle of the world the water ends, in meters (see WorldGenerator.waterEdge), and how far in
		/// from there no ship comes to a player
		/// </summary>
		internal const float WaterEdge = 10500f;
		internal const float EdgeBand = 2000f;

		/// <summary>
		/// How far from the middle of the world a player can be for a ship to come to them, in meters
		/// </summary>
		internal const float FarthestOut = WaterEdge - EdgeBand;

		/// <summary>
		/// How far from the middle of the world the game takes a player in the water, or a ship, over the edge, in meters
		/// (see Player.EdgeOfWorldKill and Ship.UpdateUpsideDmg)
		/// </summary>
		internal const float EdgeKill = 10420f;

		/// <summary>
		/// The fewest and most Vikings who sail on a ship, the one at the helm among them
		/// </summary>
		internal const int CrewMin = 5;
		internal const int CrewMax = 10;

		/// <summary>
		/// The biomes a ship's Vikings come from, by VikingGear's order - the Mountains through the Deep North
		/// </summary>
		internal const int FirstBiome = 3;
		internal const int LastBiome = 7;

		/// <summary>
		/// How soon after an unseen ship another tries again at the earliest, in game hours
		/// </summary>
		internal const float RetrySoonestHours = 1f;

		/// <summary>
		/// Checks whether the event's roll for a day has it happen
		/// </summary>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>True when it happens</returns>
		internal static bool Happens(float roll)
		{
			return(EventRules.Happens(Chance, roll));
		}

		/// <summary>
		/// Checks whether the world rolls for the event on a day - it hasn't yet that day, no ship is waiting to come, and
		/// the event is off its cooldown
		/// </summary>
		/// <param name="rolledDay">The day it last rolled, or -1</param>
		/// <param name="lastDay">The day a ship last came, or -1</param>
		/// <param name="pending">Whether a ship is waiting to come</param>
		/// <param name="today">The day</param>
		/// <returns>True when it rolls</returns>
		internal static bool Rolls(long rolledDay, long lastDay, bool pending, long today)
		{
			return(!pending && rolledDay != today && EventRules.OffCooldown(lastDay, CooldownDays, today));
		}

		/// <summary>
		/// Checks whether a ship may come to a player at a spot - within FarthestOut of the middle of the world, and out
		/// of the Ashlands and the Deep North
		/// </summary>
		/// <param name="x">The spot's x</param>
		/// <param name="z">The spot's z</param>
		/// <param name="ashlands">Whether the spot is in the Ashlands' part of the world</param>
		/// <param name="deepNorth">Whether it's in the Deep North's</param>
		/// <returns>True when one may</returns>
		internal static bool AllowedAt(float x, float z, bool ashlands, bool deepNorth)
		{
			return(!ashlands && !deepNorth && x * x + z * z <= FarthestOut * FarthestOut);
		}

		/// <summary>
		/// Picks how many Vikings sail on a ship - CrewMin to CrewMax, each as likely
		/// </summary>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>How many</returns>
		internal static int CrewSize(float roll)
		{
			return(PickBetween(CrewMin, CrewMax, roll));
		}

		/// <summary>
		/// Picks the biome a ship's Vikings come from - FirstBiome to LastBiome, each as likely
		/// </summary>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int PickBiome(float roll)
		{
			return(PickBetween(FirstBiome, LastBiome, roll));
		}

		/// <summary>
		/// Picks a whole number from one to another, both included, each as likely
		/// </summary>
		/// <param name="first">The lowest</param>
		/// <param name="last">The highest</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The number</returns>
		private static int PickBetween(int first, int last, float roll)
		{
			int picked = first + Mathf.FloorToInt(Mathf.Clamp01(roll) * (last - first + 1));
			return(Mathf.Min(picked, last));
		}

		/// <summary>
		/// Works out when the event tries again after a ship sailed by unseen - at a time picked at random from
		/// RetrySoonestHours from now to the end of the next day
		/// </summary>
		/// <param name="now">The world's time, in seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>When it tries again, in world seconds</returns>
		internal static double RetryAt(double now, long dayLength, float roll)
		{
			double soonest = now + RetrySoonestHours / 24.0 * dayLength;
			double latest = (System.Math.Floor(now / dayLength) + 2.0) * dayLength;
			if (latest <= soonest)
			{
				return(soonest);
			}
			return(soonest + (latest - soonest) * Mathf.Clamp01(roll));
		}

		/// <summary>
		/// Works out when the next day starts, for an event that found no way for a ship to sail and tries again tomorrow
		/// </summary>
		/// <param name="now">The world's time, in seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>The start of the next day, in world seconds</returns>
		internal static double Tomorrow(double now, long dayLength)
		{
			return((System.Math.Floor(now / dayLength) + 1.0) * dayLength);
		}

		/// <summary>
		/// The armor the Vikings' gear tables leave out, with the biome each belongs to, by VikingGear's order
		/// </summary>
		private static readonly Dictionary<string, int> ArmorExtras = new Dictionary<string, int>
		{
			{ "CapeWolf", 3 },
			{ "HelmetDrake", 3 },
			{ "ArmorWolfChest", 3 },
			{ "ArmorWolfLegs", 3 },
			{ "ArmorMageChest", 5 },
			{ "ArmorMageLegs", 5 },
			{ "HelmetMage", 5 },
			{ "ArmorMageChest_Ashlands", 6 },
			{ "ArmorMageLegs_Ashlands", 6 },
			{ "HelmetMage_Ashlands", 6 }
		};

		/// <summary>
		/// Works out which biome a piece of armor belongs to - the first whose Vikings wear it (see VikingGear), or one of
		/// ArmorExtras
		/// </summary>
		/// <param name="prefab">The piece's prefab name</param>
		/// <returns>The biome, by VikingGear's order, or -1 for a piece of no biome</returns>
		internal static int ArmorBiome(string prefab)
		{
			if (string.IsNullOrEmpty(prefab))
			{
				return(-1);
			}
			for (int i = 0; i < VikingGear.Biomes.Length; i++)
			{
				foreach (ArmorSet set in VikingGear.Biomes[i].Armor)
				{
					if (set.Chest == prefab || set.Legs == prefab || set.Helmet == prefab || set.Cape == prefab)
					{
						return(i);
					}
				}
			}
			return(ArmorExtras.TryGetValue(prefab, out int biome) ? biome : -1);
		}

		/// <summary>
		/// Works out the hardest biome a player is safe in by the best piece of armor they wear - the biome of their
		/// hardest piece, or the Meadows wearing none of any biome
		/// </summary>
		/// <param name="worn">The prefab names of the pieces they wear</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int SafeBiome(IEnumerable<string> worn)
		{
			int best = 0;
			foreach (string prefab in worn)
			{
				best = Mathf.Max(best, ArmorBiome(prefab));
			}
			return(best);
		}

		/// <summary>
		/// How much of the distance a player could swim on their stamina counts when weighing whether they can reach a
		/// shore or a boat - the rest is kept back for swimming a less than straight line, and waves
		/// </summary>
		internal const float SwimMargin = 0.8f;

		/// <summary>
		/// Works out how much stamina a player uses a second swimming, the way the game's Player.OnSwimming does before
		/// status effects and the world's stamina rate - from the most at no swim skill to the least at its top, raised or
		/// lowered by what they wear
		/// </summary>
		/// <param name="atNoSkill">The use a second at no swim skill</param>
		/// <param name="atTopSkill">The use a second at the top of the swim skill</param>
		/// <param name="skill">The swim skill, from 0 to 1</param>
		/// <param name="equipment">What their equipment adds to it, as a fraction</param>
		/// <returns>The stamina a second</returns>
		internal static float SwimDrain(float atNoSkill, float atTopSkill, float skill, float equipment)
		{
			float drain = Mathf.Lerp(atNoSkill, atTopSkill, skill);
			return(drain + drain * equipment);
		}

		/// <summary>
		/// Works out how far a player can swim on their stamina, which doesn't come back while they swim - as long as it
		/// lasts at the stamina they use a second, at their swimming speed
		/// </summary>
		/// <param name="stamina">The stamina they have</param>
		/// <param name="drain">The stamina they use a second swimming</param>
		/// <param name="speed">How fast they swim, in meters a second</param>
		/// <returns>The distance, in meters</returns>
		internal static float SwimReach(float stamina, float drain, float speed)
		{
			if (drain <= 0.001f)
			{
				return(float.MaxValue);
			}
			return(Mathf.Max(0f, stamina) / drain * speed);
		}

		/// <summary>
		/// Checks whether a player swimming is stranded - the nearest shore or boat farther than they can swim on their
		/// stamina, less SwimMargin
		/// </summary>
		/// <param name="refuge">How far the nearest shore or boat is, in meters, or float.MaxValue when there's none</param>
		/// <param name="reach">How far they can swim, in meters</param>
		/// <returns>True when they are</returns>
		internal static bool Stranded(float refuge, float reach)
		{
			return(refuge > reach * SwimMargin);
		}

		/// <summary>
		/// How long the player a rescue ship came for has to be out of the water before it gives up on them, in seconds
		/// </summary>
		internal const float OutOfWaterFor = 5f;

		/// <summary>
		/// Checks whether the player a rescue ship came for has been out of the water OutOfWaterFor seconds without a
		/// break, so a moment above the waves doesn't count
		/// </summary>
		/// <param name="inWater">Whether they're in the water</param>
		/// <param name="now">The time, in seconds</param>
		/// <param name="since">Since when they've been out of it, or -1, kept up to date</param>
		/// <returns>True when they have</returns>
		internal static bool OutOfWater(bool inWater, float now, ref float since)
		{
			if (inWater)
			{
				since = -1f;
				return(false);
			}
			since = ((since < 0f) ? now : since);
			return(now - since >= OutOfWaterFor);
		}

		/// <summary>
		/// How far a rescue ship's ladder is from the player it came for when it counts as stopped beside them, in meters,
		/// and how slow it has to be going by then, in meters a second
		/// </summary>
		internal const float LadderReach = 4f;
		internal const float StoppedSpeed = 0.6f;

		/// <summary>
		/// How near the player a rescue ship's ladder comes to a standstill, in meters, and how fast it may be going for
		/// each meter farther, in meters a second
		/// </summary>
		internal const float ArriveAt = 2f;
		internal const float ArriveRate = 0.4f;

		/// <summary>
		/// How far a rescue ship's ladder is from the player when it takes its sail down to Slow, and down altogether to
		/// glide in, in meters
		/// </summary>
		internal const float SlowSailFrom = 60f;
		internal const float GlideFrom = 25f;

		/// <summary>
		/// Works out the fastest a rescue ship may go by how far its ladder still is from the player it came for, slowing
		/// evenly to a standstill ArriveAt from them
		/// </summary>
		/// <param name="distance">How far the ladder is from them, in meters</param>
		/// <returns>The speed, in meters a second</returns>
		internal static float ArriveSpeed(float distance)
		{
			return(Mathf.Max(0f, (distance - ArriveAt) * ArriveRate));
		}

		/// <summary>
		/// Picks how much sail a rescue ship carries by how far its ladder is from the player it came for - half sail far
		/// off, Slow nearer, and none within GlideFrom, where it glides in, but for Slow again when it has lost so much way
		/// it would stop short of them
		/// </summary>
		/// <param name="distance">How far the ladder is from them, in meters</param>
		/// <param name="speed">How fast the ship goes, in meters a second</param>
		/// <returns>The sail</returns>
		internal static Ship.Speed ArriveSail(float distance, float speed)
		{
			if (distance > SlowSailFrom)
			{
				return(Ship.Speed.Half);
			}
			if (distance > GlideFrom)
			{
				return(Ship.Speed.Slow);
			}
			bool stalling = (distance > LadderReach && speed < ArriveSpeed(distance) * 0.5f);
			return(stalling ? Ship.Speed.Slow : Ship.Speed.Stop);
		}

		/// <summary>
		/// The turns off the way it wants to go a ship tries, in degrees, to get around something in its way - narrowest
		/// first, each to the side it last turned to first
		/// </summary>
		internal static readonly float[] AvoidTurns = { 20f, 40f, 60f, 80f, 110f };

		/// <summary>
		/// Picks how far a ship turns off the way it wants to go to get around what's in its way - not at all when the way
		/// is clear, otherwise the narrowest turn of AvoidTurns that's clear, trying the side given first, and with none
		/// clear, the turn it can sail farthest along
		/// </summary>
		/// <param name="straight">How far it can sail straight along the way it wants to go before it meets something, in
		/// meters</param>
		/// <param name="free">How far it can sail at a turn, in degrees, before it meets something, in meters</param>
		/// <param name="reach">How far a way has to be clear to count as clear, in meters</param>
		/// <param name="side">Which side it tries first - 1 or -1</param>
		/// <param name="clear">Set to how far it can sail at the turn picked, in meters</param>
		/// <returns>The turn, in degrees</returns>
		internal static float PickTurn(float straight, System.Func<float, float> free, float reach, int side, out float clear)
		{
			clear = straight;
			if (straight >= reach)
			{
				return(0f);
			}
			float best = 0f;
			foreach (float turn in AvoidTurns)
			{
				for (int i = 0; i < 2; i++)
				{
					float angle = turn * ((i == 0) ? side : -side);
					float at = free(angle);
					if (at >= reach)
					{
						clear = at;
						return(angle);
					}
					if (at > clear)
					{
						clear = at;
						best = angle;
					}
				}
			}
			return(best);
		}

		/// <summary>
		/// Works out where a rescue ship makes for so its ladder comes up beside the player - their spot, less how far the
		/// ladder is from the ship's middle, all on the flat
		/// </summary>
		/// <param name="player">Where the player is</param>
		/// <param name="middle">Where the ship's middle is</param>
		/// <param name="ladder">Where its ladder nearest them is</param>
		/// <returns>The point</returns>
		internal static Vector3 LadderTarget(Vector3 player, Vector3 middle, Vector3 ladder)
		{
			Vector3 offset = ladder - middle;
			offset.y = 0f;
			return(new Vector3(player.x - offset.x, middle.y, player.z - offset.z));
		}

		/// <summary>
		/// Picks the biome a rescue ship's Vikings come from - any from the Mountains on whose ship isn't a drakkar, which
		/// takes nobody aboard (see SailingShip.OffLimits), each as likely
		/// </summary>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int RescueBiome(float roll)
		{
			List<int> biomes = new List<int>();
			for (int biome = FirstBiome; biome <= LastBiome; biome++)
			{
				if (!TravelTime.BoatSurvivesAshlands(biome))
				{
					biomes.Add(biome);
				}
			}
			return(biomes[PickBetween(0, biomes.Count - 1, roll)]);
		}

		/// <summary>
		/// Works out where in the water beside a ship a player who got on it is put - off the side they're nearest, or the
		/// other, as far along the ship as they stand
		/// </summary>
		/// <param name="middle">The ship's middle</param>
		/// <param name="forward">Which way it points</param>
		/// <param name="player">Where the player is</param>
		/// <param name="aside">How far to the side of its middle they're put, in meters</param>
		/// <param name="halfLength">How far the ship reaches from its middle to its bow, in meters</param>
		/// <param name="otherSide">Whether to use the side they're farther from</param>
		/// <returns>The spot, at the height of the ship's middle</returns>
		internal static Vector3 AsideSpot(Vector3 middle, Vector3 forward, Vector3 player, float aside, float halfLength, bool otherSide)
		{
			forward.y = 0f;
			forward = ((forward.sqrMagnitude > 0.0001f) ? forward.normalized : Vector3.forward);
			Vector3 right = Vector3.Cross(Vector3.up, forward);
			Vector3 from = player - middle;
			from.y = 0f;
			float side = (((Vector3.Dot(from, right) >= 0f) != otherSide) ? 1f : -1f);
			float along = Mathf.Clamp(Vector3.Dot(from, forward), -halfLength, halfLength);
			return(middle + right * (side * aside) + forward * along);
		}

		/// <summary>
		/// How far from the middle of the world a ship's Vikings start cheering the edge of the world, and call out to see
		/// everyone in Valhalla, in meters
		/// </summary>
		internal const float CheerFrom = EdgeKill - 400f;
		internal const float ValhallaFrom = EdgeKill - 40f;

		/// <summary>
		/// How near the last land a player is safe in a ship's way has to pass for it to let them off there, in meters
		/// </summary>
		internal const float LastLandReach = 1000f;

		/// <summary>
		/// Lists points along a way, every step along it, each with how far along the way it is - the way's first point
		/// first and its last point last
		/// </summary>
		/// <param name="way">The way's points</param>
		/// <param name="step">How far apart the points are, in meters</param>
		/// <returns>The points, flat, with how far along each is</returns>
		internal static List<KeyValuePair<float, Vector3>> Along(List<Vector3> way, float step)
		{
			List<KeyValuePair<float, Vector3>> points = new List<KeyValuePair<float, Vector3>>();
			if (way.Count == 0)
			{
				return(points);
			}
			float travelled = 0f;
			float next = 0f;
			for (int i = 1; i < way.Count; i++)
			{
				Vector3 from = way[i - 1];
				Vector3 to = way[i];
				from.y = 0f;
				to.y = 0f;
				float length = Vector3.Distance(from, to);
				while (next <= travelled + length)
				{
					float t = ((length > 0f) ? (next - travelled) / length : 0f);
					points.Add(new KeyValuePair<float, Vector3>(next, Vector3.Lerp(from, to, t)));
					next += step;
				}
				travelled += length;
			}
			Vector3 last = way[way.Count - 1];
			last.y = 0f;
			if (points.Count == 0 || points[points.Count - 1].Key < travelled)
			{
				points.Add(new KeyValuePair<float, Vector3>(travelled, last));
			}
			return(points);
		}
	}
}
