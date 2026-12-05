using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Which of a city's buildings each profession calls home (see CITIES.md's Homes and Beds) - the Jarl the Jarl's
	/// house, each shopkeeper their shop's house, the Tavernkeepers and the other NPC vikings a tavern, and the PC
	/// vikings the barracks. A viking whose building the city doesn't have yet calls home the house the fewest do, as a
	/// village's viking does
	/// </summary>
	internal static class CityHomes
	{
		/// <summary>
		/// How far a recorded house's middle can be from its building's, in meters
		/// </summary>
		private const float Match = 1f;

		/// <summary>
		/// Names the design of the building a profession calls home
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="npc">Whether the viking is an NPC viking</param>
		/// <returns>The design's file name</returns>
		internal static string DesignFor(CityProfessions.Profession profession, bool npc)
		{
			switch (profession)
			{
				case CityProfessions.Profession.Jarl:
					return("Jarl");
				case CityProfessions.Profession.Baker:
					return("Bakery");
				case CityProfessions.Profession.Chef:
					return("Cookhouse");
				case CityProfessions.Profession.Brewer:
					return("Brewery");
				case CityProfessions.Profession.Merchant:
					return("Shop");
				case CityProfessions.Profession.Smith:
					return("Blacksmith");
				case CityProfessions.Profession.Weaver:
					return("Weaver_Shop");
				default:
					return(npc ? "Tavern" : "Barracks");
			}
		}

		/// <summary>
		/// Finds the house a city's viking calls home by its profession
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The viking's ZDO, with its profession</param>
		/// <returns>The house, or null when the city has no building for it</returns>
		internal static VillagePaths.House? For(Village village, ZDO zdo)
		{
			CityProfessions.Profession profession = CityProfessions.Of(zdo);
			CityPlan plan = ((profession != CityProfessions.Profession.None) ? CityBuilder.PlanOf(village.Zdo) : null);
			if (plan == null)
			{
				return(null);
			}
			string design = DesignFor(profession, zdo.GetPrefab() == Kriona.Vikings.VikingCore.NPCPrefabHash);
			Vector3 anchor = village.Zdo.GetPosition();
			foreach (CityPlan.Building building in plan.Buildings)
			{
				string file = ((building.Design.File != null) ? System.IO.Path.GetFileNameWithoutExtension(building.Design.File) : building.Design.Name);
				if (!CityDesigns.Is(file, design))
				{
					continue;
				}
				Vector3 center = anchor + new Vector3(building.Placed.Center.x, 0f, building.Placed.Center.y);
				foreach (VillagePaths.House house in village.Houses)
				{
					if (Utils.DistanceXZ(house.Center, center) <= Match)
					{
						return(house);
					}
				}
			}
			return(null);
		}
	}
}
