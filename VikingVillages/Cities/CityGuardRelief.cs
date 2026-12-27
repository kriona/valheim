using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The rules of a city's Watch and Farm Guards going to Haldor for their own pockets, the only quests they go on, and
	/// of the Adventurers who take over their work meanwhile (see CITIES.md's Watch) - one guard away at a time, only
	/// while an Adventurer is free to take over, never during a raid or while food is very low. The Adventurer works the
	/// guard's whole profession, a Watch viking's shift and post or a Farm Guard's farm, until the guard is home, or a
	/// new viking has taken the place of one who died
	/// </summary>
	internal static class CityGuardRelief
	{
		/// <summary>
		/// The place of a guard in the city - the guard's GUID (see VikingIdentity), profession and, for the Watch, shift,
		/// with whether a guard away is a Dvergr and a mage
		/// </summary>
		internal struct Post
		{
			public string Guard;
			public CityProfessions.Profession Profession;
			public CityProfessions.Shift Shift;
			public bool Dvergr;
			public bool Mage;
		}

		/// <summary>
		/// What the plan needs to know of a city viking
		/// </summary>
		internal struct Reliever
		{
			/// <summary>
			/// The guard's place it has taken over, its Guard null or empty for none, and whether it may go on
			/// </summary>
			public Post Holding;
			public bool Keeps;

			/// <summary>
			/// Whether it's an Adventurer free to take over a guard's work
			/// </summary>
			public bool Free;
		}

		/// <summary>
		/// A change the plan makes to one viking - the guard's place it takes over, or none to stop, and why it stops
		/// </summary>
		internal struct Change
		{
			public int Index;
			public bool Starts;
			public Post To;
			public CityStandIns.Reason Why;
		}

		/// <summary>
		/// Checks whether a profession guards the city, staying home from every quest but one for its own pockets
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>True for the Watch and the Farm Guards</returns>
		internal static bool IsGuard(CityProfessions.Profession profession)
		{
			return(profession == CityProfessions.Profession.Watch || profession == CityProfessions.Profession.FarmGuard);
		}

		/// <summary>
		/// Checks whether a guard may leave the city now, an Adventurer free to take over aside
		/// </summary>
		/// <param name="raid">Whether a raid is on at the city</param>
		/// <param name="veryLow">Whether the city's food is very low</param>
		/// <param name="otherAway">Whether another guard is picked for a trip for pockets, or away on one</param>
		/// <returns>True when one may</returns>
		internal static bool MayLeave(bool raid, bool veryLow, bool otherAway)
		{
			return(!raid && !veryLow && !otherAway);
		}

		/// <summary>
		/// Works out who is left in line for a trip for pockets - every viking but the guards, with the first guard who
		/// lacks the pockets kept in their place when one may leave, the coins reach them past those who lack them ahead
		/// in line, and an Adventurer with nothing to buy is free to take over, the last in line, who is left out to stay
		/// home for it
		/// </summary>
		/// <typeparam name="T">The vikings</typeparam>
		/// <param name="line">The vikings fit to go, in the city's order</param>
		/// <param name="guard">Whether a viking is a guard (see IsGuard)</param>
		/// <param name="lacks">Whether a viking lacks the pockets</param>
		/// <param name="free">Whether a viking is an Adventurer free to take over a guard's work</param>
		/// <param name="mayLeave">Whether a guard may leave now (see MayLeave)</param>
		/// <param name="pays">How many pockets the city's coins and treasure pay for</param>
		/// <returns>Those left in line, in the same order</returns>
		internal static List<T> InLine<T>(List<T> line, System.Predicate<T> guard, System.Predicate<T> lacks, System.Predicate<T> free, bool mayLeave, int pays) where T : class
		{
			List<T> others = line.FindAll((T viking) => !guard(viking));
			int first = (mayLeave ? line.FindIndex((T viking) => guard(viking) && lacks(viking)) : -1);
			if (first < 0)
			{
				return(others);
			}
			T goes = line[first];
			int ahead = line.GetRange(0, first).FindAll((T viking) => !guard(viking) && lacks(viking)).Count;
			T reliever = ((ahead < System.Math.Max(1, pays)) ? others.FindLast((T viking) => !lacks(viking) && free(viking)) : null);
			if (reliever == null)
			{
				return(others);
			}
			return(line.FindAll((T viking) => viking == goes || (viking != reliever && !guard(viking))));
		}

		/// <summary>
		/// Checks whether two guards' places are of the same kind, so a new viking may take up either - the same
		/// profession and, for the Watch, the same shift
		/// </summary>
		/// <param name="a">A place</param>
		/// <param name="b">Another</param>
		/// <returns>True when they are</returns>
		private static bool Alike(Post a, Post b)
		{
			return(a.Profession == b.Profession && (a.Profession != CityProfessions.Profession.Watch || a.Shift == b.Shift));
		}

		/// <summary>
		/// Checks whether a guard's place is among some
		/// </summary>
		/// <param name="posts">The places</param>
		/// <param name="post">The place</param>
		/// <returns>True when it is</returns>
		private static bool Holds(List<Post> posts, Post post)
		{
			return(posts.Exists((Post other) => other.Guard == post.Guard));
		}

		/// <summary>
		/// Counts the places of a guard's kind a city has - a shift of the Watch, or its Farm Guards
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="profession">The guard's profession</param>
		/// <returns>How many</returns>
		internal static int PlacesOf(CityKind city, CityProfessions.Profession profession)
		{
			return((profession == CityProfessions.Profession.Watch) ? city.PerShift : city.CountOf(profession, false));
		}

		/// <summary>
		/// Works out who takes over the work of which guard - one who has it keeps it while its guard is away, and for a
		/// guard who died while the city has no new viking in their place. A place whose reliever has died or can't go on
		/// is taken over by the first Adventurer free, as is that of a guard who just left
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="vikings">The city's vikings</param>
		/// <param name="away">The guards leaving or out on a trip for pockets</param>
		/// <param name="here">The city's guards at home, one still on their way out included</param>
		/// <returns>The changes, a viking at most once</returns>
		internal static List<Change> Plan(CityKind city, List<Reliever> vikings, List<Post> away, List<Post> here)
		{
			List<Change> changes = new List<Change>();
			// The places filled - by the guards at home and away, and then by those standing in for one who died
			List<Post> filled = new List<Post>(here);
			filled.AddRange(away.FindAll((Post post) => !Holds(here, post)));
			List<Post> kept = new List<Post>();
			List<Post> open = new List<Post>(away);
			for (int i = 0; i < vikings.Count; i++)
			{
				Post post = vikings[i].Holding;
				if (string.IsNullOrEmpty(post.Guard))
				{
					continue;
				}
				bool guardAway = Holds(away, post);
				bool vacant = (!guardAway && !Holds(here, post) && filled.FindAll((Post other) => Alike(other, post)).Count < PlacesOf(city, post.Profession));
				if ((!guardAway && !vacant) || Holds(kept, post))
				{
					changes.Add(new Change { Index = i, Why = CityStandIns.Reason.Replaced });
				}
				else if (!vikings[i].Keeps)
				{
					changes.Add(new Change { Index = i, Why = CityStandIns.Reason.Unfit });
					if (!guardAway)
					{
						open.Add(post);
						filled.Add(post);
					}
				}
				else
				{
					kept.Add(post);
					if (!guardAway)
					{
						filled.Add(post);
					}
				}
			}
			open.RemoveAll((Post post) => Holds(kept, post));
			int next = 0;
			foreach (Post post in open)
			{
				while (next < vikings.Count && !vikings[next].Free)
				{
					next++;
				}
				if (next >= vikings.Count)
				{
					break;
				}
				changes.Add(new Change { Index = next, Starts = true, To = post });
				next++;
			}
			return(changes);
		}

		/// <summary>
		/// Puts the places of the guards at home and of those Adventurers have taken over in order, each once, so a guard
		/// and their reliever share one, and everyone keeps their post or farm while a guard is away and once they're
		/// back
		/// </summary>
		/// <param name="places">The guards' GUIDs (see CityStandIns.PlaceOf), in any order</param>
		/// <returns>The places, in the order posts and farms are given out by</returns>
		internal static List<string> InOrder(List<string> places)
		{
			List<string> order = new List<string>(new HashSet<string>(places));
			order.Sort(System.StringComparer.Ordinal);
			return(order);
		}
	}
}
