using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Times a quest flown there and back on valkyries, and works out whether its vikings fly it or go by road
	/// </summary>
	/// <remarks>
	/// They fly in one line there and one back, over seas, mountains and harder biomes alike, through no portal, at
	/// TravelTime.FlySpeed. Only legs on foot are foraged along and only those by foot or sea get Moder's wind, so a
	/// flight has neither (see TravelJourney.FootLegs and ModerTravel)
	/// </remarks>
	internal static class QuestFlight
	{
		/// <summary>
		/// How much longer a quest that flies from its village takes to set out, in seconds - for each valkyrie to land in
		/// turn, her rider to get on and all of them to fly out of sight
		/// </summary>
		public const float FlyOffSeconds = 60f;

		/// <summary>
		/// A quest's flight - the place it goes to, and the ways there and back
		/// </summary>
		internal class Trip
		{
			public Vector3 Target;
			public TravelRoad There;
			public TravelRoad Back;

			/// <summary>
			/// How long the flight there takes, in seconds
			/// </summary>
			public float ThereSeconds
			{
				get
				{
					return(There.TotalSeconds(0f));
				}
			}

			/// <summary>
			/// How long the flight back takes, in seconds
			/// </summary>
			public float BackSeconds
			{
				get
				{
					return(Back.TotalSeconds(0f));
				}
			}
		}

		/// <summary>
		/// Plans a quest's flight to whichever place it could go to is soonest there and back
		/// </summary>
		/// <param name="from">Where the village stands</param>
		/// <param name="targets">The places it could go to</param>
		/// <param name="onward">Lists the places it could go on to after one, or null when it goes on nowhere</param>
		/// <returns>The flight, or null when there's nowhere to go</returns>
		internal static Trip Plan(Vector3 from, List<Vector3> targets, System.Func<Vector3, List<Vector3>> onward)
		{
			Vector3 target = Nearest(targets, (Vector3 spot) => TravelRoad.Flat(from, spot), out bool found);
			if (!found)
			{
				return(null);
			}
			TravelRoad there = new TravelRoad();
			there.Add(from, TravelLeg.Foot);
			there.Add(target, TravelLeg.Flight);
			Vector3 last = target;
			List<Vector3> after = ((onward != null) ? onward(target) : new List<Vector3>());
			Vector3 second = Nearest(after, (Vector3 spot) => TravelRoad.Flat(target, spot) + TravelRoad.Flat(spot, from), out bool goesOn);
			if (goesOn)
			{
				there.Add(second, TravelLeg.Flight);
				last = second;
			}
			TravelRoad back = new TravelRoad();
			back.Add(last, TravelLeg.Foot);
			back.Add(from, TravelLeg.Flight);
			return(new Trip { Target = target, There = there, Back = back });
		}

		/// <summary>
		/// Finds the spot that measures the least
		/// </summary>
		/// <param name="spots">The spots</param>
		/// <param name="meters">Measures one, in meters</param>
		/// <param name="found">Set to whether there's any</param>
		/// <returns>The spot</returns>
		private static Vector3 Nearest(List<Vector3> spots, System.Func<Vector3, float> meters, out bool found)
		{
			found = false;
			Vector3 best = Vector3.zero;
			float least = 0f;
			foreach (Vector3 spot in spots)
			{
				float far = meters(spot);
				if (!found || far < least)
				{
					found = true;
					best = spot;
					least = far;
				}
			}
			return(best);
		}

		/// <summary>
		/// Plans the flight from one place to another, as the server answers for a road
		/// </summary>
		/// <param name="from">Where it starts</param>
		/// <param name="to">Where it goes</param>
		/// <returns>The flight</returns>
		internal static TravelPlanner.Answer Fly(Vector3 from, Vector3 to)
		{
			TravelRoad road = new TravelRoad();
			road.Add(from, TravelLeg.Foot);
			road.Add(to, TravelLeg.Flight);
			return(new TravelPlanner.Answer { Found = true, Destination = to, Road = road, Length = TravelRoad.Flat(from, to), Seconds = road.TotalSeconds(0f) });
		}

		/// <summary>
		/// Checks whether a quest goes only on valkyries, as no road reaches where it goes - the top of a rock spire
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>True when it does</returns>
		internal static bool OnlyFlies(QuestKind kind)
		{
			return(kind == QuestKind.FetchHook);
		}

		/// <summary>
		/// Checks whether a quest can be flown at all - not one that brings back heavy loads, like wood, stone and
		/// whatever no portal takes, nor a hunt for serpents, which are fought from a boat, nor one for sap, which goes on
		/// foot and leaves the valkyries to the quests that need them
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="teleportable">Whether a portal takes what it's for (see TravelPlanner.Teleportable)</param>
		/// <returns>True when it can</returns>
		internal static bool CanFly(QuestKind kind, bool teleportable)
		{
			switch (kind)
			{
				case QuestKind.ChopTrees:
				case QuestKind.MineStone:
				case QuestKind.MineCopper:
				case QuestKind.MineTin:
				case QuestKind.MineSilver:
				case QuestKind.HuntSerpents:
				case QuestKind.CollectSap:
					return(false);
				default:
					return(teleportable);
			}
		}

		/// <summary>
		/// Works out whether a quest's vikings fly - when there's a valkyrie for each of them, as they never split up, and
		/// flying is sooner than the road, with the time each takes to set out. In the Mistlands they go on foot, or sail
		/// where there's no way by land, leaving the valkyries to help on the hunts for food - but for the quests that only
		/// fly, which don't ask this (see OnlyFlies)
		/// </summary>
		/// <param name="trip">The flight, or null when there's none</param>
		/// <param name="vikings">How many vikings go</param>
		/// <param name="valkyries">How many valkyries are home to ride</param>
		/// <param name="roadThere">How long the road there takes, in seconds</param>
		/// <param name="roadBack">How long the road back takes, in seconds</param>
		/// <param name="sails">Whether the road sets out by sea from the village</param>
		/// <param name="biome">The biome it goes to, by VikingGear's order</param>
		/// <returns>True when they fly</returns>
		internal static bool Flies(Trip trip, int vikings, int valkyries, float roadThere, float roadBack, bool sails, int biome)
		{
			if (trip == null || vikings <= 0 || vikings > valkyries || biome == ResourceBook.Mistlands)
			{
				return(false);
			}
			float road = roadThere + roadBack + (sails ? QuestRules.SailOffSeconds : 0f);
			return(trip.ThereSeconds + trip.BackSeconds + FlyOffSeconds < road);
		}
	}
}
