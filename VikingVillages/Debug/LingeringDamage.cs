using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Whose burning, spirit or poison damage is on a creature, for the test log (see FightDamage) - the game deals it a
	/// tick at a time from no one, so each tick counts toward everyone who added some, by how much they added
	/// </summary>
	/// <typeparam name="T">What tells those who added some apart</typeparam>
	internal class LingeringDamage<T> where T : class
	{
		/// <summary>
		/// How much each has added
		/// </summary>
		private readonly Dictionary<T, double> added = new Dictionary<T, double>();

		/// <summary>
		/// Counts damage someone adds
		/// </summary>
		/// <param name="who">Who</param>
		/// <param name="amount">How much</param>
		public void Add(T who, double amount)
		{
			if (amount > 0.0)
			{
				added.TryGetValue(who, out double before);
				added[who] = before + amount;
			}
		}

		/// <summary>
		/// Forgets everyone, as the damage on the creature starts over
		/// </summary>
		public void Clear()
		{
			added.Clear();
		}

		/// <summary>
		/// Splits health a tick took between those who added the damage
		/// </summary>
		/// <param name="lost">The health</param>
		/// <returns>Each one's part, none when no one added any</returns>
		public List<KeyValuePair<T, double>> Split(double lost)
		{
			double all = 0.0;
			foreach (double amount in added.Values)
			{
				all += amount;
			}
			List<KeyValuePair<T, double>> parts = new List<KeyValuePair<T, double>>();
			foreach (KeyValuePair<T, double> one in added)
			{
				parts.Add(new KeyValuePair<T, double>(one.Key, lost * one.Value / all));
			}
			return(parts);
		}

		/// <summary>
		/// Finds who added the most
		/// </summary>
		/// <returns>Who, or null when no one added any</returns>
		public T Most()
		{
			T most = null;
			double amount = 0.0;
			foreach (KeyValuePair<T, double> one in added)
			{
				if (one.Value > amount)
				{
					most = one.Key;
					amount = one.Value;
				}
			}
			return(most);
		}
	}
}
