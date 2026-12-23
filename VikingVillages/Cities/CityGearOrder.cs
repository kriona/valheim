using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The order a city's vikings get strength belts and pockets in, by profession (see CITIES.md's Gear). With no
	/// profession, as in a village, it comes down to PC vikings before NPC vikings
	/// </summary>
	internal static class CityGearOrder
	{
		/// <summary>
		/// Works out a viking's place in the order for a strength belt - the professions that start with one, then the
		/// Adventurers, then the other PC vikings, then the other NPC vikings
		/// </summary>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <param name="profession">Its own profession, or None outside a city</param>
		/// <returns>Its place, lowest first, the same for vikings with no order between them</returns>
		internal static int ForBelt(bool npc, CityProfessions.Profession profession)
		{
			if (CityGear.BeltFor(profession, false))
			{
				return(0);
			}
			if (profession == CityProfessions.Profession.Adventurer)
			{
				return(1);
			}
			return(npc ? 3 : 2);
		}

		/// <summary>
		/// Works out a viking's place in the order for wider or deeper pockets - the Adventurers, then the other PC
		/// vikings, then the NPC vikings
		/// </summary>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <param name="profession">Its own profession, or None outside a city</param>
		/// <returns>Its place, lowest first, the same for vikings with no order between them</returns>
		internal static int ForPockets(bool npc, CityProfessions.Profession profession)
		{
			if (profession == CityProfessions.Profession.Adventurer)
			{
				return(0);
			}
			return(npc ? 2 : 1);
		}

		/// <summary>
		/// Works out a viking's place in the order for what a quest to Haldor buys - a circlet going to PC vikings before
		/// a city's NPC Jarl
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <param name="profession">Its own profession, or None outside a city</param>
		/// <returns>Its place, lowest first, the same for vikings with no order between them</returns>
		internal static int For(QuestKind kind, bool npc, CityProfessions.Profession profession)
		{
			if (kind == QuestKind.BuyBelt)
			{
				return(ForBelt(npc, profession));
			}
			if (ResourceBook.BuysPockets(kind))
			{
				return(ForPockets(npc, profession));
			}
			return(npc ? 1 : 0);
		}

		/// <summary>
		/// Sorts vikings by their place in an order, leaving those with the same place in the order they came
		/// </summary>
		/// <typeparam name="T">The vikings</typeparam>
		/// <param name="vikings">The vikings, left as they are</param>
		/// <param name="placeOf">Gets a viking's place, lowest first</param>
		/// <returns>The vikings in order</returns>
		internal static List<T> Sorted<T>(List<T> vikings, System.Func<T, int> placeOf)
		{
			List<KeyValuePair<int, T>> placed = new List<KeyValuePair<int, T>>();
			foreach (T viking in vikings)
			{
				int place = placeOf(viking);
				int at = placed.FindIndex((KeyValuePair<int, T> other) => other.Key > place);
				placed.Insert((at >= 0) ? at : placed.Count, new KeyValuePair<int, T>(place, viking));
			}
			return(placed.ConvertAll((KeyValuePair<int, T> pair) => pair.Value));
		}

		/// <summary>
		/// Lists who goes ahead of a viking for a strength belt it has found or reached in a chest - everyone who lacks
		/// one, in order, up to its own place when it lacks one too, so between vikings of the same place it keeps the belt
		/// </summary>
		/// <typeparam name="T">The vikings</typeparam>
		/// <param name="lacking">Those who lack one, in order (see Sorted)</param>
		/// <param name="finder">The viking who has the belt in hand</param>
		/// <param name="placeOf">Gets a viking's place, lowest first</param>
		/// <returns>Those ahead of it, in order</returns>
		internal static List<T> Ahead<T>(List<T> lacking, T finder, System.Func<T, int> placeOf) where T : class
		{
			if (!lacking.Contains(finder))
			{
				return(new List<T>(lacking));
			}
			int own = placeOf(finder);
			return(lacking.FindAll((T viking) => placeOf(viking) < own));
		}
	}
}
