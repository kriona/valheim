namespace VikingVillages
{
	/// <summary>
	/// How long vikings take on the road between villages, and how that's said to a player - roughly, in the game's own
	/// hours and days, like "in a couple of hours" or "tomorrow"
	/// </summary>
	internal static class TravelTime
	{
		/// <summary>
		/// How fast a viking covers ground on the road, running over hills, around trees and through shallow water, in
		/// meters a second
		/// </summary>
		public const float Speed = 5f;

		/// <summary>
		/// How fast a viking swims across a river or lake on the road, in meters a second - a character's swim speed
		/// (see Character.m_swimSpeed)
		/// </summary>
		public const float SwimSpeed = 2f;

		/// <summary>
		/// How many times as long ground in the Mistlands takes on foot, with its cliffs and spires to go around - for
		/// vikings who climb and jump them, and for a party who each carry a grappling hook (see VikingGear.HookPrefab)
		/// </summary>
		public const float MistPace = 1.5f;
		public const float HookPace = 1.1f;

		/// <summary>
		/// How fast a viking flies on a valkyrie, in meters a second - her fast flying speed, as she's ridden (see
		/// Character.m_flyFastSpeed)
		/// </summary>
		public const float FlySpeed = 15f;

		/// <summary>
		/// The boats vikings cross the sea in - by the first biome, by VikingGear's order, each is the best boat of - how
		/// fast each goes on average with the wind as it comes, in meters a second, each one's prefab, and whether it
		/// holds up in the Ashlands' boiling sea (see Ship.m_ashlandsReady), for when its prefab can't be read
		/// </summary>
		private static readonly string[] Boats = { "raft", "karve", "longship", "drakkar" };
		private static readonly int[] BoatFrom = { 0, 1, 3, 6 };
		private static readonly float[] BoatSpeeds = { 3f, 6f, 7.5f, 8.5f };
		private static readonly string[] BoatPrefabs = { "Raft", "Karve", "VikingShip", "VikingShip_Ashlands" };
		private static readonly bool[] BoatFireproof = { false, false, false, true };

		/// <summary>
		/// The Deep North, by VikingGear's order, and the boat its vikings sail, by its index into Boats - the longship
		/// </summary>
		private const int DeepNorthBiome = 7;
		private const int DeepNorthBoat = 2;

		/// <summary>
		/// How many vikings each boat carries, the one at the helm included - each seat laid out in BoatSeats
		/// </summary>
		private static readonly int[] BoatCrews = { 6, 10, 25, 44 };

		/// <summary>
		/// How long stepping through a portal takes, in seconds - the walk into it and out the other side
		/// </summary>
		public const float PortalSeconds = 5f;

		/// <summary>
		/// How many game hours a game day has
		/// </summary>
		private const double DayHours = 24.0;

		/// <summary>
		/// Works out how long a viking takes to cover a stretch of road
		/// </summary>
		/// <param name="meters">How long the road is, in meters</param>
		/// <returns>How long it takes, in seconds</returns>
		public static float Seconds(float meters)
		{
			return(System.Math.Max(0f, meters) / Speed);
		}

		/// <summary>
		/// Works out how many times as long a stretch on foot takes for how much of it is in the Mistlands
		/// </summary>
		/// <param name="mist">The share of the stretch in the Mistlands, from 0 to 1</param>
		/// <param name="hooks">Whether every viking of the party has a grappling hook</param>
		/// <returns>How many times as long, 1 outside the Mistlands</returns>
		public static float FootPace(float mist, bool hooks)
		{
			return(1f + System.Math.Min(1f, System.Math.Max(0f, mist)) * ((hooks ? HookPace : MistPace) - 1f));
		}

		/// <summary>
		/// Works out how much sooner a party who each carry a grappling hook crosses a stretch of the Mistlands on foot
		/// </summary>
		/// <param name="mistMeters">How much of the way is on foot in the Mistlands, in meters</param>
		/// <returns>The time saved, in seconds</returns>
		public static float HookSeconds(float mistMeters)
		{
			return(Seconds(mistMeters) * (MistPace - HookPace));
		}

		/// <summary>
		/// Finds the best boat vikings of a biome have - a raft in the Meadows, a karve in the Black Forest and the Swamp,
		/// a longship from the Mountains to the Mistlands and in the Deep North, and a drakkar in the Ashlands, whose sea
		/// boils
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <returns>The boat's index into Boats</returns>
		private static int Boat(int biome)
		{
			if (biome >= DeepNorthBiome)
			{
				return(DeepNorthBoat);
			}
			int boat = 0;
			for (int i = 0; i < BoatFrom.Length; i++)
			{
				if (biome >= BoatFrom[i])
				{
					boat = i;
				}
			}
			return(boat);
		}

		/// <summary>
		/// Picks which of two biomes' vikings have the better boat, for a group of both to sail in
		/// </summary>
		/// <param name="one">One biome, by VikingGear's order</param>
		/// <param name="other">The other</param>
		/// <returns>The biome whose best boat is better, or the harder one when it's the same boat</returns>
		public static int BetterBoat(int one, int other)
		{
			int boat = Boat(one);
			int otherBoat = Boat(other);
			if (boat == otherBoat)
			{
				return(System.Math.Max(one, other));
			}
			return((boat > otherBoat) ? one : other);
		}

		/// <summary>
		/// Gets how fast vikings of a biome cross the sea, in the best boat they have
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <returns>The speed, in meters a second</returns>
		public static float BoatSpeed(int biome)
		{
			return(BoatSpeeds[Boat(biome)]);
		}

		/// <summary>
		/// Gets the name of the best boat vikings of a biome have, as they say it
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <returns>The name, like "longship"</returns>
		public static string BoatName(int biome)
		{
			return(Boats[Boat(biome)]);
		}

		/// <summary>
		/// Gets the prefab of the best boat vikings of a biome have
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <returns>The prefab's name, like "VikingShip"</returns>
		public static string BoatPrefab(int biome)
		{
			return(BoatPrefabs[Boat(biome)]);
		}

		/// <summary>
		/// The boat a viking crossing alone takes, by its index into Boats - the karve, enough for one, rather than a
		/// longship or drakkar
		/// </summary>
		private const int SoloBoat = 1;

		/// <summary>
		/// Gets the biome the boats for a crossing are picked by - the best boat of its vikings' biome, or for a viking
		/// crossing alone, a karve when the best is bigger than that, unless the sea it crosses boils and only its best
		/// boat holds up in it
		/// </summary>
		/// <param name="best">The biome of the best boat its vikings have, by VikingGear's order</param>
		/// <param name="crew">How many vikings cross</param>
		/// <param name="burning">Whether the sea it crosses boils (see Ship.m_ashlandsReady)</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int CrossingBoatBiome(int best, int crew, bool burning)
		{
			if (crew > 1 || burning || Boat(best) <= SoloBoat)
			{
				return(best);
			}
			return(BoatFrom[SoloBoat]);
		}

		/// <summary>
		/// Finds the slowest of the boats a group sails in, which the whole group is timed by as they sail together
		/// </summary>
		/// <param name="prefabs">The boats' prefabs, like "Karve"</param>
		/// <param name="fallback">The biome to go by when none of them is a boat vikings sail</param>
		/// <returns>The biome whose best boat it is, by VikingGear's order</returns>
		internal static int SlowestBoat(System.Collections.Generic.IEnumerable<string> prefabs, int fallback)
		{
			int slowest = -1;
			foreach (string prefab in prefabs)
			{
				int biome = BiomeOfBoat(prefab);
				if (biome >= 0 && (slowest < 0 || BoatSpeed(biome) < BoatSpeed(slowest)))
				{
					slowest = biome;
				}
			}
			return((slowest >= 0) ? slowest : fallback);
		}

		/// <summary>
		/// Works out how much longer a stretch of sea takes in one boat than in another
		/// </summary>
		/// <param name="meters">How long the stretch is, in meters</param>
		/// <param name="planned">The biome whose best boat it was timed in, by VikingGear's order</param>
		/// <param name="sailed">The biome whose best boat it's sailed in</param>
		/// <returns>The time to add, in seconds - less than 0 when the boat it's sailed in is faster</returns>
		internal static float ExtraSeaSeconds(float meters, int planned, int sailed)
		{
			return(System.Math.Max(0f, meters) / BoatSpeed(sailed) - System.Math.Max(0f, meters) / BoatSpeed(planned));
		}

		/// <summary>
		/// Finds the first biome whose best boat is the one given - by its prefab, like "VikingShip", or its name as the
		/// vikings say it, like "longship"
		/// </summary>
		/// <param name="boat">The boat's prefab or name, in any case</param>
		/// <returns>The biome, by VikingGear's order, or -1 for no such boat</returns>
		public static int BiomeOfBoat(string boat)
		{
			for (int i = 0; i < Boats.Length; i++)
			{
				if (string.Equals(BoatPrefabs[i], boat, System.StringComparison.OrdinalIgnoreCase) || string.Equals(Boats[i], boat, System.StringComparison.OrdinalIgnoreCase))
				{
					return(BoatFrom[i]);
				}
			}
			return(-1);
		}

		/// <summary>
		/// Gets the names of the boats vikings cross the sea in, as they say them
		/// </summary>
		/// <returns>The names, from the raft up</returns>
		public static string[] BoatNames()
		{
			return((string[])Boats.Clone());
		}

		/// <summary>
		/// Gets the prefabs of the boats vikings cross the sea in
		/// </summary>
		/// <returns>The prefabs' names, from the raft up</returns>
		public static string[] BoatPrefabNames()
		{
			return((string[])BoatPrefabs.Clone());
		}

		/// <summary>
		/// Gets how many vikings the best boat of a biome carries, the one at the helm included
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <returns>How many</returns>
		public static int BoatCrew(int biome)
		{
			return(BoatCrews[Boat(biome)]);
		}

		/// <summary>
		/// Checks whether the best boat vikings of a biome have holds up in the Ashlands' boiling sea, by the game's boats
		/// as they are - only the drakkar does
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <returns>True when it does</returns>
		public static bool BoatSurvivesAshlands(int biome)
		{
			return(BoatFireproof[Boat(biome)]);
		}

		/// <summary>
		/// Says roughly when something is due, in game time - within the next few hours by the hour, later on by the day
		/// it falls on (see EnvMan.GetDay)
		/// </summary>
		/// <param name="now">The time now, in seconds of world time</param>
		/// <param name="due">When it's due, in seconds of world time</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>The phrase, like "in a couple of hours" or "tomorrow", or "now" when it's due already</returns>
		internal static string Phrase(double now, double due, double dayLength)
		{
			if (due <= now)
			{
				return("now");
			}
			double hours = (due - now) / dayLength * DayHours;
			if (hours < 0.75)
			{
				return("in roughly half an hour");
			}
			if (hours < 1.5)
			{
				return("in about an hour");
			}
			if (hours < 3.5)
			{
				return("in a couple of hours");
			}
			if (hours < 8.0)
			{
				return("in a few hours");
			}
			long days = (long)System.Math.Floor(due / dayLength) - (long)System.Math.Floor(now / dayLength);
			if (days <= 0)
			{
				return("later today");
			}
			if (days == 1)
			{
				return("tomorrow");
			}
			if (hours < 36.0)
			{
				return("in a day");
			}
			if (days <= 3)
			{
				return("in a couple of days");
			}
			if (days <= 6)
			{
				return("in a few days");
			}
			return((days <= 9) ? "in about a week" : "in more than a week");
		}
	}
}
