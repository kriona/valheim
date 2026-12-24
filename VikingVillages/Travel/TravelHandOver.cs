using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The server's copy of a group it handed to another player's game to bring into the world, down to the vikings that
	/// haven't come in yet - so those still owed can be put back when that player leaves (see TravelHandOvers)
	/// </summary>
	internal class TravelHandOver
	{
		/// <summary>
		/// The hand-over's number, higher than every earlier one's, and the session of the player it went to
		/// </summary>
		public readonly long Number;
		public readonly long Peer;

		/// <summary>
		/// The group, with only the vikings still owed
		/// </summary>
		public readonly TravelEntry Entry;

		/// <summary>
		/// The GUIDs of the group's vikings (see VikingIdentity), in the group's order, "" for one with none
		/// </summary>
		private readonly List<string> ids;

		/// <summary>
		/// Notes a group handed over
		/// </summary>
		/// <param name="number">The hand-over's number</param>
		/// <param name="peer">The session of the player it goes to</param>
		/// <param name="entry">The server's own copy of the group, changed as its vikings come in</param>
		/// <param name="ids">The GUIDs of its vikings, in its order, "" for one with none</param>
		public TravelHandOver(long number, long peer, TravelEntry entry, List<string> ids)
		{
			Number = number;
			Peer = peer;
			Entry = entry;
			this.ids = new List<string>(ids);
		}

		/// <summary>
		/// The GUIDs of the vikings still owed, "" for one with none
		/// </summary>
		public IReadOnlyList<string> Owed
		{
			get
			{
				return(ids);
			}
		}

		/// <summary>
		/// Works out which vikings are still owed once some have come in - each that came in accounts for one owed viking
		/// with its GUID, and one with no GUID only for one with none
		/// </summary>
		/// <param name="owed">The GUIDs of the vikings owed</param>
		/// <param name="arrived">The GUIDs of those that came in, any of them not owed left out</param>
		/// <returns>The indexes in owed of those still owed, in order</returns>
		internal static List<int> StillOwed(IReadOnlyList<string> owed, IEnumerable<string> arrived)
		{
			List<string> left = new List<string>(arrived);
			List<int> still = new List<int>();
			for (int i = 0; i < owed.Count; i++)
			{
				if (!left.Remove(owed[i]))
				{
					still.Add(i);
				}
			}
			return(still);
		}

		/// <summary>
		/// Takes the vikings that came in, or were handed back, off the copy
		/// </summary>
		/// <param name="arrived">Their GUIDs, "" for one with none</param>
		public void Strike(IEnumerable<string> arrived)
		{
			List<int> still = StillOwed(ids, arrived);
			for (int i = ids.Count - 1; i >= 0; i--)
			{
				if (!still.Contains(i))
				{
					ids.RemoveAt(i);
					Entry.Vikings.RemoveAt(i);
				}
			}
		}

		/// <summary>
		/// Takes vikings handed back off the copy
		/// </summary>
		/// <param name="handedBack">Their GUIDs, "" for one with none</param>
		/// <returns>The indexes in handedBack of those that were still owed, in order - the rest are accounted for already</returns>
		public List<int> TakeBack(List<string> handedBack)
		{
			List<int> unknown = StillOwed(handedBack, ids);
			Strike(handedBack);
			List<int> taken = new List<int>();
			for (int i = 0; i < handedBack.Count; i++)
			{
				if (!unknown.Contains(i))
				{
					taken.Add(i);
				}
			}
			return(taken);
		}

		/// <summary>
		/// Takes the vikings found somewhere else off every copy - in the world, back on the road, or in a later copy,
		/// which they can only be in once they came in and went out again
		/// </summary>
		/// <param name="copies">The copies, the earliest first</param>
		/// <param name="elsewhere">The GUIDs found in the world and on the road, added to</param>
		internal static void Settle(List<TravelHandOver> copies, HashSet<string> elsewhere)
		{
			for (int i = copies.Count - 1; i >= 0; i--)
			{
				// A viking with no GUID can't be told from another, so finding one says nothing of those owed
				copies[i].Strike(copies[i].ids.FindAll((string id) => id.Length > 0 && elsewhere.Contains(id)));
				elsewhere.UnionWith(copies[i].ids);
			}
		}
	}
}
