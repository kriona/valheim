using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The valkyries that live at a harbor (see MISTLANDS_CITIES.md's Valkyries) - which they are, and what the harbor
	/// feeds one that's hurt, hungry and out of food, so she heals (see VillageLife.ValkyrieFeedJob)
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
