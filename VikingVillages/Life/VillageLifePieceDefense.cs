using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A viking going after a monster hitting a piece of its village, like a windmill out on a city's farm, from farther
	/// than it hears a call for help when someone's hurt (see Hears), so a monster breaking the village's pieces with
	/// nobody near is still gone after
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Checks whether the viking answers a call for help against a monster hitting a piece of its village from past
		/// DefendRange - inside the village itself, awake and at home, and only after a monster it goes after there: one
		/// it follows that far past the village's edge (see FollowsPastEdge), that it can reach (see OutOfReach), and
		/// one that throws vikings far only with a bow (see GoesAfterHolder). In a village every PC viking does, and in a
		/// city only those who look after it (see DefendsCityPiece)
		/// </summary>
		/// <param name="where">Where the piece stands</param>
		/// <param name="attacker">The monster hitting it</param>
		/// <returns>True when it does</returns>
		private bool DefendsPiece(Vector3 where, Character attacker)
		{
			if (village == null || inBed || dulled || IsTraveler() || !village.Contains(where) || !village.Contains(transform.position))
			{
				return(false);
			}
			if (!GoesAfterHolder(Flings(attacker), HasBow(humanoid)) || !FollowsPastEdge(attacker, true) || OutOfReach(attacker))
			{
				return(false);
			}
			if (!village.IsCity())
			{
				return(true);
			}
			CitySchedule.Activity? activity = CityActivity();
			CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
			QuestRecord quest = VillageQuests.ReadFor(village, VikingIdentity.Get(nview.GetZDO()));
			// One of the Watch or a Farm Guard waiting to leave for pockets keeps to its post or farm
			bool waiting = (quest != null && quest.Phase == QuestPhase.Waiting && !CityGuardRelief.IsGuard(profession));
			bool leaving = (quest != null && quest.Phase != QuestPhase.Waiting);
			bool farmGuard = (profession == CityProfessions.Profession.FarmGuard && activity == CitySchedule.Activity.Work);
			bool farmerForDay = (activity == CitySchedule.Activity.Work && DayProfession() == CityProfessions.Profession.Farmer);
			return(DefendsCityPiece(farmGuard, farmerForDay, profession == CityProfessions.Profession.Adventurer || waiting, leaving, DefendsCityAt(activity)));
		}

		/// <summary>
		/// Works out whether a city's viking goes after a monster hitting a piece of the city from past DefendRange - a
		/// Farm Guard in its work time, and the vikings who go out after an enemy keeping the Farmers in (see
		/// ClearsFarmersWay): one that took up Farmer for the day, in its work time, and an Adventurer at home or one
		/// picked for a quest still waiting to set out, in its work or free time - but not one leaving on a quest
		/// </summary>
		/// <param name="farmGuardAtWork">Whether it's a Farm Guard and it's its work time</param>
		/// <param name="farmerForDay">Whether it took up Farmer for the day and it's its work time</param>
		/// <param name="staysForQuests">Whether it's an Adventurer, or picked for a quest waiting to set out</param>
		/// <param name="leaving">Whether it's on a quest that's setting out</param>
		/// <param name="defends">Whether its schedule leaves it free to (see DefendsCityAt)</param>
		/// <returns>True when it does</returns>
		internal static bool DefendsCityPiece(bool farmGuardAtWork, bool farmerForDay, bool staysForQuests, bool leaving, bool defends)
		{
			return(!leaving && (farmGuardAtWork || ClearsFarmersWay(farmerForDay, staysForQuests, leaving, defends)));
		}

		/// <summary>
		/// Writes to the log that the viking goes after a monster hitting a piece of its village from past DefendRange
		/// (see DefendsPiece), counting it by who went
		/// </summary>
		/// <param name="where">Where the piece stands</param>
		/// <param name="attacker">The monster hitting it</param>
		private void LogPieceDefense(Vector3 where, Character attacker)
		{
			string who = "a Viking of the village";
			if (village.IsCity())
			{
				CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
				who = ((profession == CityProfessions.Profession.FarmGuard) ? "a Farm Guard" : ((profession == CityProfessions.Profession.Adventurer) ? "an Adventurer" : ((DayProfession() == CityProfessions.Profession.Farmer) ? "a Farmer for the day" : "picked for a quest waiting to set out")));
			}
			Plugin.Log.LogInfo("Defend: " + LogName() + ", " + who + ", goes after " + TestLog.Name(attacker) + ", which hits a piece of the " + (village.IsCity() ? "city" : "village") + " at " + Coords.Of(where) + " - the piece " + Vector3.Distance(where, transform.position).ToString("F0") + "m off, the monster " + Vector3.Distance(attacker.transform.position, transform.position).ToString("F0") + "m off");
			TestLog.Count("Went after a monster hitting a piece of the village, from past where a call for help is heard, by who", who);
		}
	}
}
