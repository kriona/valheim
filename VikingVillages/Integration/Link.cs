using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What Viking Villages tells Zombie Apocalypse and Flight of the Valkyrie about the world's villages (see
	/// VillageLink there), Chest Peek about the chests its vikings couldn't get to (see VillageReach there), Creature
	/// Marker about its vikings and cities (see CityVikings there), and Kriona Dev Tools about the navmesh its vikings
	/// walk on (see VikingNavmesh there)
	/// </summary>
	/// <remarks>
	/// The other mods find these methods by name and parameters, so each is kept for as long as the mod is released -
	/// a new version can add methods, but never remove one or change its name, parameters or return type, since an older
	/// version of another mod still calls it. While the mod is turned off (see ModSwitch), each answers as if there
	/// were no villages and no vikings
	/// </remarks>
	public static class Link
	{
		/// <summary>
		/// Checks whether the PC vikings take in an abandoned house, as one near an abandoned farm (see
		/// FarmSpawns.FarmNear), so zombie vikings leave it to them
		/// </summary>
		/// <param name="position">Where the house stands</param>
		/// <returns>True when they do</returns>
		public static bool ClaimsHouse(Vector3 position)
		{
			return(ModSwitch.IsOn && ZoneSystem.instance != null && FarmSpawns.FarmNear(position));
		}

		/// <summary>
		/// Checks whether a point is within one of the villages loaded here, for a valkyrie looking for a roof to roost on
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool InVillage(Vector3 point)
		{
			Village village = (ModSwitch.IsOn ? Village.Find(point) : null);
			return(village != null && village.Contains(point));
		}

		/// <summary>
		/// Finds the fire of the village a point is in, for a valkyrie roosting there to face
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The fire, or null when the point isn't in a village or its fire isn't loaded</returns>
		public static Fireplace Fire(Vector3 point)
		{
			Village village = (ModSwitch.IsOn ? Village.Find(point) : null);
			return(((village != null && village.Contains(point)) ? village.Fire() : null));
		}

		/// <summary>
		/// Checks whether a creature is one of the living vikings, who answer players' emotes - so a valkyrie beside one
		/// doesn't answer a wave meant for them
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it is</returns>
		public static bool IsViking(Character character)
		{
			return(ModSwitch.IsOn && VikingCore.IsLivingViking(character));
		}

		/// <summary>
		/// Gets the profession the local player sees after a city viking's name (see CityFolk.NameMark) - the Jarl's
		/// always, and another's once it knows them or in debug mode - for Creature Marker to group only the markers of
		/// vikings whose professions look the same
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>The profession as a number, or 0 for none shown or a creature that isn't a city's viking</returns>
		public static int ShownProfession(Character character)
		{
			LivingVikingBody viking = (ModSwitch.IsOn ? character as LivingVikingBody : null);
			ZDO zdo = ((viking != null && viking.m_nview != null && viking.m_nview.IsValid()) ? viking.m_nview.GetZDO() : null);
			if (zdo == null)
			{
				return(0);
			}
			if (CityFolk.IsJarl(zdo))
			{
				return((int)CityProfessions.Profession.Jarl);
			}
			if (!CityFolk.IsTownsfolk(zdo) || (!Player.m_debugMode && viking.Stranger()))
			{
				return(0);
			}
			return((int)CityProfessions.OwnOf(zdo));
		}

		/// <summary>
		/// Checks whether a point is inside the walls of one of the cities loaded here, out to the moat's near bank (see
		/// CityRange), for Creature Marker's distance for the vikings in a city
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool InCity(Vector3 point)
		{
			Village village = (ModSwitch.IsOn ? Village.Find(point) : null);
			if (village == null || !village.IsCity() || village.Zdo == null)
			{
				return(false);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null)
			{
				return(village.Contains(point));
			}
			Vector3 anchor = village.Zdo.GetPosition();
			return(CityRange.Allows(plan, CityRange.Range.City, new Vector2(point.x - anchor.x, point.z - anchor.z)));
		}

		/// <summary>
		/// Checks whether a point is anywhere a city loaded here holds - inside its walls, or out on its farms - for a
		/// valkyrie defending it
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool AtCity(Vector3 point)
		{
			Village village = (ModSwitch.IsOn ? Village.Find(point) : null);
			return(village != null && village.IsCity() && (village.Contains(point) || InCity(point)));
		}

		/// <summary>
		/// Finds the middle of the city a point is at (see AtCity) - its anchor, where its plaza stands - for a valkyrie
		/// badly hurt defending it to fly in over its walls
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The city's middle, or the point when it isn't at a city</returns>
		public static Vector3 CityMiddle(Vector3 point)
		{
			if (!AtCity(point))
			{
				return(point);
			}
			Village village = Village.Find(point);
			return(((village != null && village.Zdo != null) ? village.Zdo.GetPosition() : point));
		}

		/// <summary>
		/// Checks whether a creature is still a traveling viking's animal - its traveler alive and with it - and so not
		/// yet anyone else's to ride or open (see TravelerPet.Orphaned)
		/// </summary>
		/// <param name="animal">The creature</param>
		/// <returns>True when it is</returns>
		public static bool TravelersAnimal(Character animal)
		{
			TravelerPet pet = (ModSwitch.IsOn ? TravelerPet.Of(animal) : null);
			return(pet != null && !pet.Orphaned());
		}

		/// <summary>
		/// Checks whether a viking on this client couldn't get to a chest lately, for Chest Peek to color it in debug
		/// mode - noted only while debug mode or a test run is on (see ChestMisses)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when one couldn't</returns>
		public static bool ChestMissedLately(Container chest)
		{
			return(ModSwitch.IsOn && ChestMisses.Missed(chest, out string _, out float _));
		}

		/// <summary>
		/// Gets the Viking sitting by the main menu's fire, for a valkyrie flying across the main menu to swoop down on
		/// (see MenuViking)
		/// </summary>
		/// <returns>The Viking, or null when none sits there</returns>
		public static GameObject MenuViking()
		{
			return((ModSwitch.IsOn ? VikingVillages.MenuViking.Seated() : null));
		}

		/// <summary>
		/// Hands the Viking sitting by the main menu's fire over to a valkyrie who's grabbed them - they stop sitting, and
		/// are hers to carry off and take away (see MenuViking)
		/// </summary>
		/// <returns>The Viking, or null when none sits there</returns>
		public static GameObject TakeMenuViking()
		{
			return((ModSwitch.IsOn ? VikingVillages.MenuViking.Take() : null));
		}

		/// <summary>
		/// Gets the ends of the links the vikings climb ladders by, for Kriona Dev Tools to draw (see LadderLinks.Links)
		/// </summary>
		/// <returns>Each link's foot followed by its head, empty when there are none</returns>
		public static Vector3[] LadderEnds()
		{
			List<Vector3> ends = new List<Vector3>();
			if (ModSwitch.IsOn)
			{
				foreach (LadderRuns.Ladder ladder in LadderLinks.Links())
				{
					ends.Add(ladder.Foot);
					ends.Add(ladder.Head);
				}
			}
			return(ends.ToArray());
		}

		/// <summary>
		/// Gets the navmesh areas the vikings' paths can cross that no other creature's do - the links up ladders and those
		/// over jumps - for Kriona Dev Tools to work out the way a viking would take
		/// </summary>
		/// <returns>The areas, as a mask, or 0 while the mod is turned off</returns>
		public static int PathAreas()
		{
			return((ModSwitch.IsOn ? LadderLinks.AreaMask | JumpLinks.AreaMask : 0));
		}

		/// <summary>
		/// Describes the ladders within a radius of a spot and whether the vikings can climb them, for Kriona Dev Tools'
		/// navmesh command (see LadderReport)
		/// </summary>
		/// <param name="at">The spot</param>
		/// <param name="radius">How far out from it to look, in meters</param>
		/// <returns>The description, or empty while the mod is turned off or no world is loaded</returns>
		public static string DescribeLadders(Vector3 at, float radius)
		{
			return((ModSwitch.IsOn && Pathfinding.instance != null) ? LadderReport.Describe(at, radius) : "");
		}

		/// <summary>
		/// Describes the floors joined along the navmesh tile edge nearest a spot, for Kriona Dev Tools' navmesh command
		/// (see NavmeshEdgeCheck)
		/// </summary>
		/// <param name="at">The spot</param>
		/// <returns>The description, or empty while the mod is turned off or no world is loaded</returns>
		public static string DescribeTileEdge(Vector3 at)
		{
			return((ModSwitch.IsOn && Pathfinding.instance != null) ? NavmeshEdgeCheck.Describe(at) : "");
		}
	}
}
