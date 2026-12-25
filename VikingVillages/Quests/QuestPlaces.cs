using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The places a quest could go (see QuestTargets.FindAll), each noted with where it was looked for from - around the
	/// village, or for a city, around the far end of one of its joined portals (see CityHub.FarEnds)
	/// </summary>
	internal class QuestPlaces
	{
		/// <summary>
		/// One place - where it is, the biome it was looked for as ground of, by VikingGear's order, or -1 for any other
		/// kind of place, and the index of the far end it was found from, or -1 for the village itself
		/// </summary>
		internal struct Place
		{
			public Vector3 Spot;
			public int Biome;
			public int End;
		}

		/// <summary>
		/// How near each other two places are to be the same one, in meters
		/// </summary>
		internal const float SamePlace = 32f;

		/// <summary>
		/// The places, those found from the village first, and where each stands, in the same order
		/// </summary>
		public readonly List<Place> Places;
		public readonly List<Vector3> Spots;

		/// <summary>
		/// The far ends of the city's portals they were looked for from, or null for a village that isn't a city
		/// </summary>
		private readonly List<CityHub.FarEnd> ends;

		/// <summary>
		/// Notes the places a quest could go
		/// </summary>
		/// <param name="places">The places</param>
		/// <param name="farEnds">The far ends they were looked for from, or null for a village that isn't a city</param>
		public QuestPlaces(List<Place> places, List<CityHub.FarEnd> farEnds)
		{
			Places = places;
			Spots = places.ConvertAll((Place place) => place.Spot);
			ends = farEnds;
		}

		/// <summary>
		/// Leaves out each place that's the same as one before it (see SamePlace)
		/// </summary>
		/// <param name="places">The places</param>
		/// <returns>The rest, in the same order</returns>
		internal static List<Place> WithoutDoubles(List<Place> places)
		{
			List<Place> kept = new List<Place>();
			foreach (Place place in places)
			{
				if (!kept.Exists((Place other) => TravelRoad.Flat(other.Spot, place.Spot) < SamePlace))
				{
					kept.Add(place);
				}
			}
			return(kept);
		}

		/// <summary>
		/// Has foragers going to the Meadows use the city's portal to a Meadows village - while there's Meadows ground by
		/// its far end, leaving out all other Meadows ground, and of the ground by it, any that could be got to sooner
		/// without the portal, unless that's all there is
		/// </summary>
		/// <param name="places">The places a foraging quest could go</param>
		/// <param name="farEnds">The far ends of the city's portals</param>
		/// <param name="from">Where the city stands</param>
		/// <param name="boatSpeed">How fast its vikings cross the sea, in meters a second</param>
		/// <returns>The places left, all of them with no Meadows ground by such a portal's far end</returns>
		internal static List<Place> PreferMeadowsPortal(List<Place> places, List<CityHub.FarEnd> farEnds, Vector3 from, float boatSpeed)
		{
			List<Place> through = places.FindAll((Place place) => place.Biome == ResourceBook.Meadows && place.End >= 0 && farEnds[place.End].Meadows);
			if (through.Count == 0)
			{
				return(places);
			}
			List<Place> sooner = through.FindAll((Place place) => SoonerThrough(farEnds[place.End], from, place.Spot, boatSpeed));
			List<Place> kept = ((sooner.Count > 0) ? sooner : through);
			return(places.FindAll((Place place) => place.Biome != ResourceBook.Meadows || kept.Contains(place)));
		}

		/// <summary>
		/// Works out whether a place is got to sooner through a portal, on foot on both sides of it, than directly from the
		/// city at the fastest the vikings travel, leaving out what's in the way of either
		/// </summary>
		/// <param name="end">The portal's far end</param>
		/// <param name="from">Where the city stands</param>
		/// <param name="spot">The place</param>
		/// <param name="boatSpeed">How fast its vikings cross the sea, in meters a second</param>
		/// <returns>True when it is</returns>
		internal static bool SoonerThrough(CityHub.FarEnd end, Vector3 from, Vector3 spot, float boatSpeed)
		{
			float walk = TravelTime.Seconds(1f);
			float through = (TravelRoad.Flat(from, end.Entry) + TravelRoad.Flat(end.Exit, spot)) * walk + TravelTime.PortalSeconds;
			return(through < TravelRoad.Flat(from, spot) * Mathf.Min(walk, 1f / Mathf.Max(0.1f, boatSpeed)));
		}

		/// <summary>
		/// Writes to the log which end the place a city's quest goes to was found from, and counts it
		/// </summary>
		/// <param name="label">What the quest is, for the log</param>
		/// <param name="answer">The road there</param>
		/// <param name="settingOut">Whether the quest is setting out, rather than having its road worked out ahead</param>
		public void NoteFound(string label, TravelPlanner.Answer answer, bool settingOut)
		{
			if (ends == null || !answer.Found)
			{
				return;
			}
			int index = Places.FindIndex((Place place) => place.Spot == answer.Destination);
			if (index < 0)
			{
				return;
			}
			int end = Places[index].End;
			int portals = answer.Road.PortalCount();
			string counted = ((end >= 0) ? "found from a portal's far end" : "found from the city") + ((portals > 0) ? ", gone to through a portal" : ", gone to with no portal");
			TestLog.Count((settingOut ? "City quests setting out, by place" : "City quest roads worked out, by place"), counted);
			if (TestLog.On || Player.m_debugMode)
			{
				string from = ((end >= 0) ? "the far end at " + Coords.Of(ends[end].Exit) + " of the portal at " + Coords.Of(ends[end].Entry) : "the city");
				int far = Places.FindAll((Place place) => place.End >= 0).Count;
				Plugin.Log.LogInfo("Quest: " + label + (settingOut ? " sets out for " : " has its road worked out to ") + Coords.Of(answer.Destination) + ", found from " + from + ", by " + TravelPlanner.DescribeRoad(answer.Road) + " - of " + (Places.Count - far) + " places found from the city and " + far + " from the far ends of " + ends.Count + " portals");
			}
		}
	}
}
