using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules of what a viking's stamina goes on - running, rolls and drawing a bow, how much of it a fight leaves for
	/// a roll, and when it rests on the bank before a swim - worked out apart from the game so they can be tested. What
	/// swimming takes and how fast stamina comes back are in BoatRules
	/// </summary>
	/// <remarks>
	/// The costs are the numbers on the game's Player prefab, which differ from the defaults in its code
	/// </remarks>
	internal static class StaminaRules
	{
		/// <summary>
		/// The stamina a second of running takes with no Run skill (see Player.m_runStaminaDrain), and a roll with no
		/// Dodge skill (see Player.m_dodgeStaminaUsage)
		/// </summary>
		internal const float RunDrain = 8f;
		internal const float RollCost = 15f;

		/// <summary>
		/// The share of the stamina running and rolling take that's left at full skill (see Player.CheckRun and
		/// Player.GetDodgeStaminaUse)
		/// </summary>
		private const float SkilledShare = 0.5f;

		/// <summary>
		/// How much less stamina a second of drawing a bow takes at full skill, as a share (see
		/// ItemDrop.ItemData.GetDrawStaminaDrain), and the share of the time a full draw (see
		/// Humanoid.GetAttackDrawPercentage) and a crossbow's reload (see ItemDrop.ItemData.GetWeaponLoadingTime) still
		/// take at full skill
		/// </summary>
		private const float DrawSkillSaving = 0.33f;
		private const float SkilledDrawTime = 0.2f;
		private const float SkilledReloadTime = 0.5f;

		/// <summary>
		/// How much slower stamina comes back while blocking, as a share of the usual (see Player.UpdateStats)
		/// </summary>
		internal const float BlockingRegen = 0.8f;

		/// <summary>
		/// How much more stamina a viking wants before a swim than the swim takes, as a share of it, since the way
		/// across isn't straight
		/// </summary>
		private const float SwimSpare = 1.25f;

		/// <summary>
		/// Works out what running or rolling takes at a skill level
		/// </summary>
		/// <param name="cost">What it takes with no skill</param>
		/// <param name="skillFactor">The viking's skill in it, from 0 to 1</param>
		/// <returns>What it takes</returns>
		internal static float Skilled(float cost, float skillFactor)
		{
			return(cost * Mathf.Lerp(1f, SkilledShare, Mathf.Clamp01(skillFactor)));
		}

		/// <summary>
		/// Works out what a full draw of a bow takes
		/// </summary>
		/// <param name="drain">The stamina a second of drawing takes with no skill</param>
		/// <param name="seconds">How long a full draw takes with no skill</param>
		/// <param name="skillFactor">The viking's skill with the bow, from 0 to 1</param>
		/// <returns>The stamina</returns>
		internal static float DrawCost(float drain, float seconds, float skillFactor)
		{
			float skill = Mathf.Clamp01(skillFactor);
			return(drain * (1f - DrawSkillSaving * skill) * seconds * Mathf.Lerp(1f, SkilledDrawTime, skill));
		}

		/// <summary>
		/// Works out what reloading a crossbow takes
		/// </summary>
		/// <param name="drain">The stamina a second of reloading takes</param>
		/// <param name="seconds">How long a reload takes with no skill</param>
		/// <param name="skillFactor">The viking's skill with the crossbow, from 0 to 1</param>
		/// <returns>The stamina</returns>
		internal static float ReloadCost(float drain, float seconds, float skillFactor)
		{
			return(drain * seconds * Mathf.Lerp(1f, SkilledReloadTime, Mathf.Clamp01(skillFactor)));
		}

		/// <summary>
		/// Works out how much stamina an action uses - what it costs, or as much as there is above what's kept back when
		/// that's less, since it goes ahead either way
		/// </summary>
		/// <param name="stamina">The stamina the viking has</param>
		/// <param name="cost">What the action costs</param>
		/// <param name="kept">The stamina kept back for a roll, or 0 for none</param>
		/// <returns>The stamina used, 0 when there's none to use</returns>
		internal static float Spent(float stamina, float cost, float kept)
		{
			return(Mathf.Clamp(cost, 0f, Mathf.Max(0f, stamina - kept)));
		}

		/// <summary>
		/// Works out the stamina a swim takes
		/// </summary>
		/// <param name="meters">How far the swim is, in meters</param>
		/// <param name="drain">The stamina a second of swimming takes the viking</param>
		/// <param name="speed">How fast it swims, in meters a second</param>
		/// <returns>The stamina</returns>
		internal static float SwimCost(float meters, float drain, float speed)
		{
			return(Mathf.Max(0f, meters) / Mathf.Max(0.1f, speed) * Mathf.Max(0f, drain));
		}

		/// <summary>
		/// Checks whether a viking rests on the bank before a swim - while it has less stamina than the swim takes and
		/// some to spare (see SwimSpare), and can still get more back
		/// </summary>
		/// <param name="stamina">The stamina it has</param>
		/// <param name="maxStamina">The most it can have</param>
		/// <param name="cost">The stamina the swim takes (see SwimCost)</param>
		/// <returns>True when it does</returns>
		internal static bool RestsBeforeSwim(float stamina, float maxStamina, float cost)
		{
			return(stamina < Mathf.Min(cost * SwimSpare, maxStamina));
		}

		/// <summary>
		/// Measures the first stretch of a way that has to be swum, a step at a time from its start
		/// </summary>
		/// <param name="points">The points the way goes through, from where the viking is</param>
		/// <param name="step">How far apart the way is looked at, in meters</param>
		/// <param name="within">How far along the way the swim has to start to count, in meters</param>
		/// <param name="deep">Checks whether a spot on the way has to be swum</param>
		/// <param name="endsInWater">Whether the way ends before the swim does, out in the water</param>
		/// <returns>How long the swim is, in meters, or 0 when none starts that near</returns>
		internal static float SwimAhead(System.Collections.Generic.List<Vector3> points, float step, float within, System.Func<Vector3, bool> deep, out bool endsInWater)
		{
			endsInWater = false;
			float along = 0f;
			float swum = 0f;
			for (int i = 1; i < points.Count; i++)
			{
				float dx = points[i].x - points[i - 1].x;
				float dz = points[i].z - points[i - 1].z;
				float length = Mathf.Sqrt(dx * dx + dz * dz);
				int steps = Mathf.CeilToInt(length / step);
				for (int s = 1; s <= steps; s++)
				{
					along += length / steps;
					if (deep(Vector3.Lerp(points[i - 1], points[i], (float)s / steps)))
					{
						swum += length / steps;
					}
					else if (swum > 0f)
					{
						return(swum);
					}
					else if (along >= within)
					{
						return(0f);
					}
				}
			}
			endsInWater = (swum > 0f);
			return(swum);
		}

		/// <summary>
		/// Checks whether a way comes ashore within a step of its start and stays there, a step at a time - never for one
		/// that leads nowhere, or that goes back into the water before it's gone far enough
		/// </summary>
		/// <param name="points">The points the way goes through, from where the viking is</param>
		/// <param name="step">How far apart the way is looked at, in meters</param>
		/// <param name="within">How far along the way it has to stay ashore, in meters, when it goes on that far</param>
		/// <param name="deep">Checks whether a spot on the way has to be swum</param>
		/// <returns>True when it does</returns>
		internal static bool ComesAshore(System.Collections.Generic.List<Vector3> points, float step, float within, System.Func<Vector3, bool> deep)
		{
			float along = 0f;
			for (int i = 1; i < points.Count && along < within; i++)
			{
				float dx = points[i].x - points[i - 1].x;
				float dz = points[i].z - points[i - 1].z;
				float length = Mathf.Sqrt(dx * dx + dz * dz);
				int steps = Mathf.CeilToInt(length / step);
				for (int s = 1; s <= steps && along < within; s++)
				{
					along += length / steps;
					if (deep(Vector3.Lerp(points[i - 1], points[i], (float)s / steps)))
					{
						return(false);
					}
				}
			}
			return(along > 0f);
		}

		/// <summary>
		/// Works out how far a viking has to be able to swim for a stretch of its way - out and back when the way ends in
		/// the water, where there's no ground to rest on, and once over when it comes out the other side
		/// </summary>
		/// <param name="meters">How long the stretch is, in meters</param>
		/// <param name="endsInWater">Whether the way ends in it</param>
		/// <returns>The distance, in meters</returns>
		internal static float SwimToCover(float meters, bool endsInWater)
		{
			return(endsInWater ? meters * 2f : meters);
		}

		/// <summary>
		/// Works out how far a viking has to be able to swim at once along a whole way, resting on the ground between its
		/// swims - the longest of them, with one the way ends in counted out and back (see SwimToCover)
		/// </summary>
		/// <param name="points">The points the way goes through, from where the viking is</param>
		/// <param name="step">How far apart the way is looked at, in meters</param>
		/// <param name="deep">Checks whether a spot on the way has to be swum</param>
		/// <returns>The distance, in meters, or 0 when nothing on the way has to be swum</returns>
		internal static float LongestSwim(System.Collections.Generic.List<Vector3> points, float step, System.Func<Vector3, bool> deep)
		{
			float longest = 0f;
			float swum = 0f;
			for (int i = 1; i < points.Count; i++)
			{
				float dx = points[i].x - points[i - 1].x;
				float dz = points[i].z - points[i - 1].z;
				float length = Mathf.Sqrt(dx * dx + dz * dz);
				int steps = Mathf.CeilToInt(length / step);
				for (int s = 1; s <= steps; s++)
				{
					swum = (deep(Vector3.Lerp(points[i - 1], points[i], (float)s / steps)) ? swum + length / steps : 0f);
					longest = Mathf.Max(longest, swum);
				}
			}
			return(Mathf.Max(longest, SwimToCover(swum, true)));
		}

		/// <summary>
		/// Checks whether a swim is too far for a viking even with all its stamina, with some to spare (see SwimSpare)
		/// </summary>
		/// <param name="cost">The stamina the swim takes (see SwimCost)</param>
		/// <param name="maxStamina">The most stamina it can have</param>
		/// <returns>True when it is</returns>
		internal static bool SwimTooFar(float cost, float maxStamina)
		{
			return(cost * SwimSpare > maxStamina);
		}

		/// <summary>
		/// Picks the spot with the shortest swim to it, measuring as few as it can, since each takes a path search - none
		/// whose straight distance is already as long as the shortest swim found
		/// </summary>
		/// <param name="straight">How far each spot is in a straight line, in meters, nearest first</param>
		/// <param name="swim">Measures the swim to a spot by its index, in meters, or below 0 when there's no way to it</param>
		/// <param name="meters">How long the swim to the spot picked is, in meters</param>
		/// <returns>The spot's index, or -1 when there's no way to any</returns>
		internal static int ShortestSwim(System.Collections.Generic.List<float> straight, System.Func<int, float> swim, out float meters)
		{
			int best = -1;
			meters = 0f;
			for (int i = 0; i < straight.Count; i++)
			{
				if (best >= 0 && straight[i] >= meters)
				{
					break;
				}
				float swum = swim(i);
				if (swum >= 0f && (best < 0 || swum < meters))
				{
					best = i;
					meters = swum;
				}
			}
			return(best);
		}

		/// <summary>
		/// What a viking does next on its swim for ground as it tires - keeps making for the ground, rests where it is, or
		/// leaves that ground as one it can't stand up at
		/// </summary>
		internal enum TiredStep
		{
			GoOn,
			Rest,
			CantStand
		}

		/// <summary>
		/// Works out what a viking does next on its swim for ground as it tires. Standing, it wades on until the water is
		/// shallow enough for the waves not to lift it, or it has tried for long enough at the ground it made for, unless
		/// it's attacked. Still swimming at that ground, it keeps trying to stand up until its time is up, and not at all
		/// below a deck
		/// </summary>
		/// <param name="standing">Whether it stands rather than swims</param>
		/// <param name="clearOfWaves">Whether its feet are high enough for the waves not to lift it</param>
		/// <param name="attacked">Whether it's attacked or on fire, when it can't rest</param>
		/// <param name="arrived">Whether it's at the ground it made for, seen from above</param>
		/// <param name="deck">Whether that ground is a deck over water too deep to stand in</param>
		/// <param name="timeUp">Whether it has tried to stand up there for long enough</param>
		/// <returns>What it does</returns>
		internal static TiredStep NextTiredStep(bool standing, bool clearOfWaves, bool attacked, bool arrived, bool deck, bool timeUp)
		{
			if (standing)
			{
				return((clearOfWaves || attacked || (arrived && timeUp)) ? TiredStep.Rest : TiredStep.GoOn);
			}
			return((arrived && (deck || timeUp)) ? TiredStep.CantStand : TiredStep.GoOn);
		}

		/// <summary>
		/// Checks whether a viking tiring in a swim makes for ground the waves can lift it from rather than shallower
		/// ground - when it has no way to the shallower, or not the stamina for it while the swim to the deeper is shorter
		/// by more than a step
		/// </summary>
		/// <param name="shallow">How long the swim to the shallower ground is, in meters, or below 0 with no way there</param>
		/// <param name="deep">How long the swim to the deeper ground is, in meters, or below 0 with no way there</param>
		/// <param name="covered">Whether its stamina covers the swim to the shallower ground</param>
		/// <param name="step">How far apart a way is looked at, in meters</param>
		/// <returns>True when it makes for the deeper</returns>
		internal static bool SettlesForDeeper(float shallow, float deep, bool covered, float step)
		{
			if (deep < 0f)
			{
				return(false);
			}
			return(shallow < 0f || (!covered && deep < shallow - step));
		}

		/// <summary>
		/// Picks a spot with no swim on the way to it, or else the one with the shortest, measuring only so many, since
		/// each takes a path search - those with no water straight between first, in order, then the rest
		/// </summary>
		/// <param name="count">How many spots there are</param>
		/// <param name="dry">Checks whether there's no water straight between the viking and a spot by its index, or gives
		/// null when there's no such spot - called once for each at the most</param>
		/// <param name="swim">Measures the swim on the way to a spot by its index, in meters, or below 0 when it can't get
		/// there</param>
		/// <param name="most">How many swims to measure at the most</param>
		/// <param name="meters">How long the swim to the spot picked is, in meters</param>
		/// <returns>The spot's index, or -1 when it can't get to any it measured</returns>
		internal static int DriestSpot(int count, System.Func<int, bool?> dry, System.Func<int, float> swim, int most, out float meters)
		{
			int best = -1;
			meters = 0f;
			int measured = 0;
			System.Collections.Generic.List<int> across = new System.Collections.Generic.List<int>();
			for (int i = 0; i < count + across.Count && measured < most; i++)
			{
				int spot = ((i < count) ? i : across[i - count]);
				if (i < count)
				{
					bool? straight = dry(i);
					if (straight == false)
					{
						across.Add(i);
					}
					if (straight != true)
					{
						continue;
					}
				}
				measured++;
				float swum = swim(spot);
				if (swum >= 0f && (best < 0 || swum < meters))
				{
					best = spot;
					meters = swum;
				}
				if (swum == 0f)
				{
					break;
				}
			}
			return(best);
		}
	}
}
