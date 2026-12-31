using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The valkyries that live at a harbor (see MISTLANDS_CITIES.md's Valkyries) - which they are, how many can carry a
	/// quest, and what the harbor feeds one that's hurt, hungry and out of food, so she heals (see
	/// VillageLife.ValkyrieFeedJob)
	/// </summary>
	internal static class HarborValkyries
	{
		/// <summary>
		/// On a valkyrie, the farm of the harbor she lives at (see Village.Farm), unset for any other valkyrie
		/// </summary>
		public static readonly int HomeKey = "kriona.VikingVillages.valkyrieHome".GetStableHashCode();

		/// <summary>
		/// What a harbor feeds its valkyries, by prefab name, the first its chests hold - hare meat, which its Hunters bring
		/// more of than it eats, then raw fish. Seeker meat is left out, being the harbor's tightest food
		/// </summary>
		internal static readonly string[] Foods = { "HareMeat", "FishRaw" };

		/// <summary>
		/// The name a valkyrie ready to carry a quest goes by among what a village has (see VillageHoldings.AddStation), so
		/// a quest that only flies takes one the way others take a station
		/// </summary>
		internal const string Station = "valkyrie at home";

		/// <summary>
		/// The least share of her health a valkyrie carries a quest at
		/// </summary>
		internal const float LeastHealth = 0.3f;

		/// <summary>
		/// Counts a harbor's valkyries that are home, well enough to carry a quest and not already carrying someone
		/// </summary>
		/// <param name="harbor">The harbor</param>
		/// <returns>How many</returns>
		public static int Ready(Village harbor)
		{
			return(Character.GetAllCharacters().FindAll((Character character) => LivesAt(character, harbor) && !character.IsDead() && CanCarry(character.GetHealthPercentage()) && HarborFlights.PhaseOf(character.m_nview.GetZDO()) == HarborFlightRules.Phase.None && harbor.Contains(character.transform.position)).Count);
		}

		/// <summary>
		/// Checks whether a valkyrie is well enough to carry a quest
		/// </summary>
		/// <param name="health">The share of her health she has</param>
		/// <returns>True when she is</returns>
		internal static bool CanCarry(float health)
		{
			return(health >= LeastHealth);
		}

		/// <summary>
		/// Checks whether a creature is a valkyrie that lives at a harbor
		/// </summary>
		/// <param name="character">The creature</param>
		/// <param name="harbor">The harbor</param>
		/// <returns>True when she does</returns>
		public static bool LivesAt(Character character, Village harbor)
		{
			if (character == null || character.m_nview == null || !character.m_nview.IsValid())
			{
				return(false);
			}
			return(IsHome(character.m_nview.GetZDO().GetVec3(HomeKey, Vector3.zero), harbor.Farm) && ValkyrieLink.IsValkyrie(character));
		}

		/// <summary>
		/// Checks whether the home a valkyrie holds is a harbor
		/// </summary>
		/// <param name="home">The farm she holds, or zero for none</param>
		/// <param name="farm">The harbor's farm</param>
		/// <returns>True when it is</returns>
		internal static bool IsHome(Vector3 home, Vector3 farm)
		{
			return(home != Vector3.zero && Utils.DistanceXZ(home, farm) <= Village.FarmReach);
		}

		/// <summary>
		/// Picks what to feed a valkyrie
		/// </summary>
		/// <param name="stored">Counts how many of a food the chests hold, by its prefab name</param>
		/// <returns>The food's prefab name, or null when the chests hold none of Foods</returns>
		internal static string PickFood(System.Func<string, int> stored)
		{
			foreach (string food in Foods)
			{
				if (stored(food) > 0)
				{
					return(food);
				}
			}
			return(null);
		}
	}
}
