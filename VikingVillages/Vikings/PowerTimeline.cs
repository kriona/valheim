using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The forsaken powers a group of vikings out of every player's reach uses over a stretch of time, worked out apart
	/// from the game - each viking's powers and when its cooldown ends, each use giving its power to the whole group for
	/// Lasts seconds and starting the cooldown of the one who used it, the way a power used in the world reaches everyone
	/// near (see VikingPowers.Use). Times are in seconds from whenever the caller counts from
	/// </summary>
	internal class PowerTimeline
	{
		/// <summary>
		/// One of the group - the powers it knows, one bit for each in the order of VikingPowers.Names, and when its
		/// cooldown ends
		/// </summary>
		internal class User
		{
			public int Known;
			public float Ready;
		}

		/// <summary>
		/// A power used - which, by index in VikingPowers.Names, by whom, by index in Users, and when
		/// </summary>
		internal struct Use
		{
			public int Power;
			public int User;
			public float At;
		}

		/// <summary>
		/// How long a power lasts and its cooldown, in seconds - the same for every power in the game
		/// </summary>
		public const float Lasts = 300f;
		public const float Cooldown = 1200f;

		/// <summary>
		/// The group, and the powers used so far, in the order they're used
		/// </summary>
		public List<User> Users = new List<User>();
		public List<Use> Uses = new List<Use>();

		/// <summary>
		/// When each power last used runs out, by index in VikingPowers.Names
		/// </summary>
		private readonly float[] until;

		/// <summary>
		/// Makes a timeline for a group
		/// </summary>
		/// <param name="users">The group</param>
		public PowerTimeline(List<User> users)
		{
			Users = users;
			until = new float[VikingPowers.Names.Length];
			for (int i = 0; i < until.Length; i++)
			{
				until[i] = float.NegativeInfinity;
			}
		}

		/// <summary>
		/// Gets when a power last used runs out
		/// </summary>
		/// <param name="power">The power, by index in VikingPowers.Names</param>
		/// <returns>The time, or negative infinity when it hasn't been used</returns>
		public float Until(int power)
		{
			return(until[power]);
		}

		/// <summary>
		/// Gets the powers used so far
		/// </summary>
		/// <returns>The powers, one bit for each in the order of VikingPowers.Names</returns>
		public int Felt()
		{
			int felt = 0;
			foreach (Use use in Uses)
			{
				felt |= 1 << use.Power;
			}
			return(felt);
		}

		/// <summary>
		/// Works out how long some work or road takes the group with a power that speeds it up - the power used as soon as
		/// one who knows it is ready whenever it isn't on them, so those who know it take turns, and each stretch under it
		/// going boost times as fast
		/// </summary>
		/// <param name="power">The power, by index in VikingPowers.Names</param>
		/// <param name="from">When the work starts</param>
		/// <param name="work">How long it takes without the power, in seconds</param>
		/// <param name="boost">How many times as fast it goes under the power</param>
		/// <returns>How long it takes, in seconds</returns>
		public float Stretch(int power, float from, float work, float boost)
		{
			float at = from;
			float left = System.Math.Max(0f, work);
			float pace = System.Math.Max(1f, boost);
			List<int> wanted = new List<int> { power };
			while (left > 0f)
			{
				if (until[power] > at)
				{
					float window = until[power] - at;
					if (left <= window * pace)
					{
						return(at + left / pace - from);
					}
					left -= window * pace;
					at = until[power];
					continue;
				}
				int user = PickUser(power, at, wanted);
				if (user >= 0)
				{
					UseAt(power, user, at);
					continue;
				}
				float next = NextReady(power, at);
				if (float.IsPositiveInfinity(next) || left <= next - at)
				{
					return(at + left - from);
				}
				left -= next - at;
				at = next;
			}
			return(at - from);
		}

		/// <summary>
		/// Uses some powers through a stretch of time - each, most wanted first, as soon as one who knows it is ready
		/// whenever it isn't on the group, those who know it taking turns - and works out the share of the stretch each
		/// is on them, counting a use from before it that hasn't run out
		/// </summary>
		/// <param name="powers">The powers, by index in VikingPowers.Names, most wanted first</param>
		/// <param name="from">When the stretch starts</param>
		/// <param name="to">When it ends</param>
		/// <returns>The share of the stretch each power is on them, from 0 to 1, in the order given</returns>
		public float[] UseThrough(List<int> powers, float from, float to)
		{
			float at = from;
			while (at < to)
			{
				foreach (int power in powers)
				{
					if (until[power] <= at)
					{
						int user = PickUser(power, at, powers);
						if (user >= 0)
						{
							UseAt(power, user, at);
						}
					}
				}
				float next = to;
				foreach (int power in powers)
				{
					next = System.Math.Min(next, (until[power] > at) ? until[power] : NextReady(power, at));
				}
				if (next <= at)
				{
					break;
				}
				at = next;
			}
			float[] shares = new float[powers.Count];
			for (int i = 0; i < powers.Count; i++)
			{
				shares[i] = ((to > from) ? Covered(powers[i], from, to) / (to - from) : 0f);
			}
			return(shares);
		}

		/// <summary>
		/// Works out how much of a stretch of time a power is on the group
		/// </summary>
		/// <param name="power">The power, by index in VikingPowers.Names</param>
		/// <param name="from">When the stretch starts</param>
		/// <param name="to">When it ends</param>
		/// <returns>How long, in seconds</returns>
		public float Covered(int power, float from, float to)
		{
			float covered = 0f;
			foreach (KeyValuePair<float, float> window in Windows(power, from, to))
			{
				covered += window.Value - window.Key;
			}
			return(covered);
		}

		/// <summary>
		/// Lists the stretches of a stretch of time a power is on the group, one for each use, cut to the stretch
		/// </summary>
		/// <param name="power">The power, by index in VikingPowers.Names</param>
		/// <param name="from">When the stretch starts</param>
		/// <param name="to">When it ends</param>
		/// <returns>Each stretch's start and end</returns>
		public List<KeyValuePair<float, float>> Windows(int power, float from, float to)
		{
			List<KeyValuePair<float, float>> windows = new List<KeyValuePair<float, float>>();
			foreach (Use use in Uses)
			{
				float start = System.Math.Max(from, use.At);
				float end = System.Math.Min(to, use.At + Lasts);
				if (use.Power == power && end > start)
				{
					windows.Add(new KeyValuePair<float, float>(start, end));
				}
			}
			return(windows);
		}

		/// <summary>
		/// Picks who uses a power - of those who know it and are ready, the one who knows the fewest of the other powers
		/// wanted, so those stay free for them, and the first of the group among those alike
		/// </summary>
		/// <param name="power">The power, by index in VikingPowers.Names</param>
		/// <param name="at">The time</param>
		/// <param name="wanted">The powers wanted, by index in VikingPowers.Names</param>
		/// <returns>The user's index in Users, or -1 when no one can</returns>
		private int PickUser(int power, float at, List<int> wanted)
		{
			int best = -1;
			int bestOthers = int.MaxValue;
			for (int i = 0; i < Users.Count; i++)
			{
				User user = Users[i];
				if ((user.Known & (1 << power)) == 0 || user.Ready > at)
				{
					continue;
				}
				int others = 0;
				foreach (int other in wanted)
				{
					if (other != power && (user.Known & (1 << other)) != 0)
					{
						others++;
					}
				}
				if (others < bestOthers)
				{
					best = i;
					bestOthers = others;
				}
			}
			return(best);
		}

		/// <summary>
		/// Finds when the next of those who know a power is ready, after a time
		/// </summary>
		/// <param name="power">The power, by index in VikingPowers.Names</param>
		/// <param name="at">The time</param>
		/// <returns>The time, or positive infinity when no one who knows it will be</returns>
		private float NextReady(int power, float at)
		{
			float next = float.PositiveInfinity;
			foreach (User user in Users)
			{
				if ((user.Known & (1 << power)) != 0 && user.Ready > at)
				{
					next = System.Math.Min(next, user.Ready);
				}
			}
			return(next);
		}

		/// <summary>
		/// Has one of the group use a power
		/// </summary>
		/// <param name="power">The power, by index in VikingPowers.Names</param>
		/// <param name="user">The user's index in Users</param>
		/// <param name="at">The time</param>
		private void UseAt(int power, int user, float at)
		{
			Users[user].Ready = at + Cooldown;
			until[power] = at + Lasts;
			Uses.Add(new Use { Power = power, User = user, At = at });
		}
	}
}
