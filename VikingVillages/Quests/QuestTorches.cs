using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// How long a viking holds a torch out on a quest, where no one sees it, and what's left of its torches after -
	/// worked out apart from the game, so it can be tested
	/// </summary>
	internal static class QuestTorches
	{
		/// <summary>
		/// The shares of a day by the world's clock that night ends at and falls at - the game stretches its day fraction
		/// so 0.15 of the clock is its dawn at 0.25 and 0.85 its dusk at 0.75, between which it's night (see
		/// EnvMan.RescaleDayFraction and EnvMan.CalculateNight)
		/// </summary>
		public const double NightEnds = 0.15;
		public const double NightFalls = 0.85;

		/// <summary>
		/// Works out how much of a stretch of the world's time falls at night
		/// </summary>
		/// <param name="from">When it starts, in the world's seconds</param>
		/// <param name="to">When it ends, in the world's seconds</param>
		/// <param name="dayLength">How long a game day is, in seconds, or 0 when it isn't known</param>
		/// <returns>How long, in seconds, or 0 when the day's length isn't known</returns>
		public static float NightSeconds(double from, double to, float dayLength)
		{
			if (dayLength <= 0f || to <= from)
			{
				return(0f);
			}
			double total = 0.0;
			long first = (long)System.Math.Floor(from / dayLength);
			long last = (long)System.Math.Floor(to / dayLength);
			for (long day = first; day <= last; day++)
			{
				double start = day * (double)dayLength;
				total += Overlap(from, to, start, start + dayLength * NightEnds);
				total += Overlap(from, to, start + dayLength * NightFalls, start + dayLength);
			}
			return((float)total);
		}

		/// <summary>
		/// Works out how much two stretches of time overlap
		/// </summary>
		/// <param name="from">When the first starts</param>
		/// <param name="to">When the first ends</param>
		/// <param name="start">When the second starts</param>
		/// <param name="end">When the second ends</param>
		/// <returns>How long they overlap, or 0 when they don't</returns>
		private static double Overlap(double from, double to, double start, double end)
		{
			return(System.Math.Max(0.0, System.Math.Min(to, end) - System.Math.Max(from, start)));
		}

		/// <summary>
		/// Works out how long a viking holds a torch out on a quest - all through the work on one that goes underground,
		/// and otherwise only while it's out at night, the way it pulls one out at night outside its village (see
		/// VikingCore.UpdateTorch). The work is between the road there and back, taken as alike, the way the quest's harm
		/// is (see QuestGame.OutcomeFor)
		/// </summary>
		/// <param name="setOut">When the quest sets out, in the world's seconds</param>
		/// <param name="seconds">How long it's gone, in seconds</param>
		/// <param name="active">How long its work takes, in seconds</param>
		/// <param name="underground">Whether the work is underground</param>
		/// <param name="dayLength">How long a game day is, in seconds, or 0 when it isn't known</param>
		/// <returns>How long, in seconds</returns>
		public static float BurnSeconds(double setOut, float seconds, float active, bool underground, float dayLength)
		{
			float total = System.Math.Max(0f, seconds);
			float work = System.Math.Min(System.Math.Max(0f, active), total);
			double workStart = setOut + (total - work) / 2.0;
			double workEnd = workStart + work;
			float road = NightSeconds(setOut, workStart, dayLength) + NightSeconds(workEnd, setOut + total, dayLength);
			return(road + (underground ? work : NightSeconds(workStart, workEnd, dayLength)));
		}

		/// <summary>
		/// Works out how long torches burn between them
		/// </summary>
		/// <param name="durability">Each torch's durability</param>
		/// <param name="drain">How much each burns down a second, at the world's durability rate</param>
		/// <returns>How long, in seconds, or float.MaxValue when one never burns down</returns>
		public static float Lasts(List<float> durability, List<float> drain)
		{
			float total = 0f;
			for (int i = 0; i < durability.Count; i++)
			{
				if (drain[i] <= 0f)
				{
					return(float.MaxValue);
				}
				total += System.Math.Max(0f, durability[i]) / drain[i];
			}
			return(total);
		}

		/// <summary>
		/// Burns torches down one at a time for a while, the most burnt first, the way a viking pulls out the one burnt
		/// down the most (see VikingCore.FindTorch)
		/// </summary>
		/// <param name="durability">Each torch's durability</param>
		/// <param name="drain">How much each burns down a second, at the world's durability rate</param>
		/// <param name="seconds">How long they burn, in seconds</param>
		/// <param name="unlit">Set to how long they were all burnt out for, in seconds</param>
		/// <returns>Each torch's durability left, in the order given, 0 for one that burnt out</returns>
		public static List<float> Burn(List<float> durability, List<float> drain, float seconds, out float unlit)
		{
			List<float> left = new List<float>(durability);
			List<int> order = new List<int>();
			for (int i = 0; i < durability.Count; i++)
			{
				order.Add(i);
			}
			order.Sort((int a, int b) => durability[a].CompareTo(durability[b]));
			float remaining = System.Math.Max(0f, seconds);
			foreach (int i in order)
			{
				if (remaining <= 0f)
				{
					break;
				}
				if (drain[i] <= 0f)
				{
					remaining = 0f;
					break;
				}
				float lasts = System.Math.Max(0f, left[i]) / drain[i];
				if (lasts > remaining)
				{
					left[i] -= remaining * drain[i];
					remaining = 0f;
				}
				else
				{
					left[i] = 0f;
					remaining -= lasts;
				}
			}
			unlit = remaining;
			return(left);
		}
	}
}
