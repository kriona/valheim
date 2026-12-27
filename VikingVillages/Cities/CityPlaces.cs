using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A number of a city's places - for PC vikings, for NPC vikings and in all - and the rules for who gets the places
	/// its dead left open (see CityJoining)
	/// </summary>
	internal struct CityPlaces
	{
		public int PCs;
		public int NPCs;

		/// <summary>
		/// The most there are for both kinds together, which can be fewer than the two added up
		/// </summary>
		public int Total;

		/// <summary>
		/// Counts the places a group of vikings takes
		/// </summary>
		/// <param name="pcs">How many PC vikings it has</param>
		/// <param name="npcs">How many NPC vikings it has</param>
		/// <returns>The places</returns>
		internal static CityPlaces For(int pcs, int npcs)
		{
			return(new CityPlaces { PCs = pcs, NPCs = npcs, Total = pcs + npcs });
		}

		/// <summary>
		/// Counts the place a viking takes
		/// </summary>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <returns>The place</returns>
		internal static CityPlaces ForOne(bool npc)
		{
			return(For((npc ? 0 : 1), (npc ? 1 : 0)));
		}

		/// <summary>
		/// Works out how many of a city's places are open - as many of each kind as its professions are short of that
		/// kind, and in all no more than its dead not replaced yet. The Jarl's is never one of them
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="vacancies">How many of its dead aren't replaced yet</param>
		/// <param name="filled">The profession and kind of each of its vikings, those out on quests too</param>
		/// <returns>The places</returns>
		internal static CityPlaces Open(CityKind city, int vacancies, List<(CityProfessions.Profession Profession, bool NPC)> filled)
		{
			int pcs = 0;
			int npcs = 0;
			foreach (CityProfessions.Slot slot in city.Slots)
			{
				int have = filled.FindAll(((CityProfessions.Profession Profession, bool NPC) one) => one.Profession == slot.Profession && one.NPC == slot.NPC).Count;
				int missing = Mathf.Max(0, slot.Count - have);
				pcs += (slot.NPC ? 0 : missing);
				npcs += (slot.NPC ? missing : 0);
			}
			int total = Mathf.Clamp(vacancies, 0, pcs + npcs);
			return(new CityPlaces { PCs = Mathf.Min(total, pcs), NPCs = Mathf.Min(total, npcs), Total = total });
		}

		/// <summary>
		/// Adds other places to these
		/// </summary>
		/// <param name="other">The other places</param>
		/// <returns>The places together</returns>
		internal CityPlaces Plus(CityPlaces other)
		{
			return(new CityPlaces { PCs = PCs + other.PCs, NPCs = NPCs + other.NPCs, Total = Total + other.Total });
		}

		/// <summary>
		/// Works out how many of these places are left once others are taken off - one of a kind with none left takes
		/// nothing from the other kind
		/// </summary>
		/// <param name="other">The places taken off</param>
		/// <returns>The places left</returns>
		internal CityPlaces Less(CityPlaces other)
		{
			int total = Mathf.Max(0, Total - Mathf.Min(PCs, other.PCs) - Mathf.Min(NPCs, other.NPCs));
			return(new CityPlaces { PCs = Mathf.Clamp(PCs - other.PCs, 0, total), NPCs = Mathf.Clamp(NPCs - other.NPCs, 0, total), Total = total });
		}

		/// <summary>
		/// Checks whether there's a place among these for every viking of a group - never for a group whose vikings
		/// aren't known
		/// </summary>
		/// <param name="group">The places the group takes</param>
		/// <returns>True when there is</returns>
		internal bool Fits(CityPlaces group)
		{
			return(group.Total > 0 && group.PCs <= PCs && group.NPCs <= NPCs && group.Total <= Total);
		}

		/// <summary>
		/// Picks the profession a viking from outside a city takes up in one of its open places - the most needed of its
		/// own kind (see CityProfessions.MostNeeded)
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="open">The places open</param>
		/// <param name="filled">The profession and kind of each of the city's vikings, those out on quests too</param>
		/// <param name="npc">Whether the viking is an NPC viking</param>
		/// <returns>The profession, or None when no place is open to its kind</returns>
		internal static CityProfessions.Profession Choose(CityKind city, CityPlaces open, List<(CityProfessions.Profession Profession, bool NPC)> filled, bool npc)
		{
			if (!open.Fits(ForOne(npc)) || !CityProfessions.MostNeeded(city, filled, (CityProfessions.Profession _, bool slotNPC) => slotNPC == npc, out CityProfessions.Slot needed))
			{
				return(CityProfessions.Profession.None);
			}
			return(needed.Profession);
		}

		/// <summary>
		/// Picks which vikings of a group at a city it turns away - those left once the first of each kind have taken the
		/// places open
		/// </summary>
		/// <param name="open">The places open</param>
		/// <param name="npcs">Whether each of the group is an NPC viking</param>
		/// <returns>The indexes of those turned away</returns>
		internal static List<int> TurnedAway(CityPlaces open, List<bool> npcs)
		{
			List<int> turned = new List<int>();
			for (int i = 0; i < npcs.Count; i++)
			{
				CityPlaces one = ForOne(npcs[i]);
				if (open.Fits(one))
				{
					open = open.Less(one);
				}
				else
				{
					turned.Add(i);
				}
			}
			return(turned);
		}
	}
}
