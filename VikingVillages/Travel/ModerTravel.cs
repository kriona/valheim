using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How much faster Moder's power gets a group of vikings out of every player's reach along a road - on foot by the
	/// power's own speed, and at sea by the wind it turns to blow from behind the boat whenever that fills the sail more
	/// (see BoatRules.ModerHelps), the way the vikings of a boat in the world use it
	/// </summary>
	internal static class ModerTravel
	{
		/// <summary>
		/// How many times as fast a viking goes on foot under Moder's power - the power's 10% more speed (GP_Moder's
		/// m_speedModifier)
		/// </summary>
		public const float FootBoost = 1.1f;

		/// <summary>
		/// How many times as fast a boat goes under Moder's power, over every way the wind can blow (see BoatBoost)
		/// </summary>
		public static readonly float SeaBoost = BoatBoost(360);

		/// <summary>
		/// How many times as fast a group goes on a road under Moder's power, taken as all on foot, for a trip whose legs
		/// aren't known
		/// </summary>
		public const float TripBoost = FootBoost;

		/// <summary>
		/// Works out how many times as fast a boat goes under Moder's power - its sail's push from the wind (see
		/// BoatRules.SailWind) averaged over every way the wind can blow from, with the power used whenever it helps,
		/// against the push without it, the boat's speed going with the push the way the sim's boat speeds take it
		/// </summary>
		/// <param name="steps">How many ways the wind blows from, spread evenly around</param>
		/// <returns>The boost</returns>
		internal static float BoatBoost(int steps)
		{
			float behind = BoatRules.WindAngle(-1f);
			float without = 0f;
			float with = 0f;
			for (int i = 0; i < steps; i++)
			{
				float dot = Mathf.Cos(2f * Mathf.PI * (i + 0.5f) / steps);
				float push = Mathf.Max(BoatRules.WindAngle(dot), BoatRules.HeadwindFloor);
				without += push;
				with += (BoatRules.ModerHelps(dot) ? Mathf.Max(behind, BoatRules.HeadwindFloor) : push);
			}
			return((without > 0f) ? with / without : 1f);
		}

		/// <summary>
		/// Works out how long a road takes a group, a leg at a time, with Moder's power used as soon as one of them who
		/// knows it is ready whenever it isn't on them (see PowerTimeline.Stretch) - on foot at FootBoost, at sea at
		/// SeaBoost, and through a portal no faster
		/// </summary>
		/// <param name="timeline">The group's powers, used along the road</param>
		/// <param name="from">When they set out on it, on the timeline</param>
		/// <param name="road">The road</param>
		/// <param name="boatSpeed">How fast their boat goes, in meters a second</param>
		/// <returns>How long it takes, in seconds</returns>
		public static float Road(PowerTimeline timeline, float from, TravelRoad road, float boatSpeed)
		{
			float at = from;
			for (int w = 1; w < road.Count; w++)
			{
				float seconds = road.LegSeconds(w, boatSpeed);
				switch (road.LegTo(w))
				{
					case TravelLeg.Foot:
						at += timeline.Stretch(VikingPowers.Moder, at, seconds, FootBoost);
						break;
					case TravelLeg.Sea:
						at += timeline.Stretch(VikingPowers.Moder, at, seconds, SeaBoost);
						break;
					default:
						at += seconds;
						break;
				}
			}
			return(at - from);
		}
	}
}
