using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What stands around a village to forage, grouped by the prefab name of what each gives, so a look for one thing
	/// goes through only what gives it - kept a while and listed again once it's too old (see VillageLife.ForageNear)
	/// </summary>
	/// <typeparam name="T">What's noted of each</typeparam>
	internal sealed class ForageGroups<T>
	{
		private readonly Dictionary<string, List<T>> groups = new Dictionary<string, List<T>>();

		/// <summary>
		/// When it was last listed, in seconds, and whether it has been
		/// </summary>
		private float listedAt;
		private bool listed;

		/// <summary>
		/// Checks whether it has to be listed again
		/// </summary>
		/// <param name="now">The time now, in seconds</param>
		/// <param name="maxAge">How old it may be, in seconds</param>
		/// <returns>True when it hasn't been listed yet, or was that long ago or longer</returns>
		public bool Outdated(float now, float maxAge)
		{
			return(!listed || now - listedAt >= maxAge);
		}

		/// <summary>
		/// Empties it to be listed again
		/// </summary>
		/// <param name="now">The time now, in seconds</param>
		public void Restart(float now)
		{
			foreach (List<T> group in groups.Values)
			{
				group.Clear();
			}
			listedAt = now;
			listed = true;
		}

		/// <summary>
		/// Adds one to the group of what it gives
		/// </summary>
		/// <param name="gives">The prefab name of what it gives</param>
		/// <param name="item">The one to add</param>
		public void Add(string gives, T item)
		{
			if (!groups.TryGetValue(gives, out List<T> group))
			{
				group = new List<T>();
				groups[gives] = group;
			}
			group.Add(item);
		}

		/// <summary>
		/// Gets those a look goes through - the group giving the one thing it's for, or every group but one left out
		/// </summary>
		/// <param name="only">The prefab name of the one thing, or null for anything</param>
		/// <param name="leftOut">The prefab name of what a look for anything leaves out, or null for nothing</param>
		/// <returns>The groups, empty ones left out - not to be changed</returns>
		public List<KeyValuePair<string, List<T>>> For(string only, string leftOut)
		{
			List<KeyValuePair<string, List<T>>> found = new List<KeyValuePair<string, List<T>>>();
			if (only != null)
			{
				if (groups.TryGetValue(only, out List<T> one) && one.Count > 0)
				{
					found.Add(new KeyValuePair<string, List<T>>(only, one));
				}
				return(found);
			}
			foreach (KeyValuePair<string, List<T>> group in groups)
			{
				if (group.Value.Count > 0 && group.Key != leftOut)
				{
					found.Add(group);
				}
			}
			return(found);
		}
	}
}
