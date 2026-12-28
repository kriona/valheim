using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Which of a city's buildings each profession calls home (see CITIES.md's Homes and Beds) - the Jarl the Jarl's
	/// house, each shopkeeper their shop's house, the Tavernkeepers and the other NPC vikings a tavern, and the PC
	/// vikings the barracks, those of professions other mods add too, for the food and gear kept there - and where each
	/// sleeps: in their home, or a tavern when it has no bed free, with the barracks' beds shared. A harbor's Maintenance
	/// Worker lives with the Smith, both Dvergr. A viking whose building the city doesn't have calls home the house the
	/// fewest do, as a village's viking does
	/// </summary>
	internal static class CityHomes
	{
		/// <summary>
		/// How far a recorded house's middle can be from its building's, in meters
		/// </summary>
		internal const float Match = 1f;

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
					return(SmithName);
				case CityProfessions.Profession.Weaver:
					return(WeaverName);
				default:
					return(npc ? CityDesigns.TavernName : CityDesigns.BarracksName);
			}
		}

		/// <summary>
		/// Names the design of the building a profession calls home in a kind of city - as DesignFor has it, but the Smith's
		/// for the Maintenance Worker of a city whose Smith is a Dvergr
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="profession">The profession</param>
		/// <param name="npc">Whether the viking is an NPC viking</param>
		/// <returns>The design's file name</returns>
		internal static string HomeFor(CityKind city, CityProfessions.Profession profession, bool npc)
		{
			bool lodges = (profession == CityProfessions.Profession.MaintenanceWorker && city.SharesHome(CityProfessions.Profession.Smith));
			return(lodges ? SmithName : DesignFor(profession, npc));
		}

		/// <summary>
		/// Checks whether a house is the building of a profession's own - a shopkeeper's shop, or a tavern for a
		/// Tavernkeeper - rather than one it was put up in until the city has its own
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="house">The house</param>
		/// <param name="profession">The profession</param>
		/// <returns>True when it is</returns>
		internal static bool IsOwnBuilding(Village village, VillagePaths.House house, CityProfessions.Profession profession)
		{
			string design = DesignFor(profession, true);
			foreach (Place place in Places(village))
			{
				if (Utils.DistanceXZ(place.House.Center, house.Center) <= Match)
				{
					return(CityDesigns.Is(place.Design, design));
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a profession is the one that works in a building of a design - the Jarl in the Jarl's house, a
		/// Tavernkeeper in a tavern, a shopkeeper in its shop and one another mod added in the building its mod says - whose
		/// bed a sign in the design can mark (see CityPlan.BedSign). An added one helping in one of the city's usual
		/// buildings isn't, so the bed there stays its keeper's
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="design">The design's file name, or null</param>
		/// <returns>True when it is</returns>
		internal static bool WorksIn(CityProfessions.Profession profession, string design)
		{
			if (design == null)
			{
				return(false);
			}
			if (AddedProfessions.IsAdded(profession))
			{
				return(AddedProfessions.All.WorksIn(profession, design) && !HasOwnWorker(design));
			}
			bool runs = (profession == CityProfessions.Profession.Jarl || profession == CityProfessions.Profession.Tavernkeeper || CityProfessions.KeepsShop(profession));
			return(runs && CityDesigns.Is(design, DesignFor(profession, true)));
		}

		/// <summary>
		/// Checks whether a viking is the one who works in one of the city's buildings - of the profession that works
		/// there (see WorksIn), calling it home, or of one another mod added, which lives in a tavern or the barracks
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <param name="place">The building</param>
		/// <returns>True when it is</returns>
		internal static bool WorksIn(ZDO viking, Place place)
		{
			CityProfessions.Profession profession = CityProfessions.OwnOf(viking);
			return(WorksIn(profession, place.Design) && (AddedProfessions.IsAdded(profession) || Utils.DistanceXZ(viking.GetVec3(Village.HomeKey, Vector3.zero), place.House.Center) <= Match));
		}

		/// <summary>
		/// Finds a city's building by its name, the first of a city with more
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="name">The name, like "Bakery", which a design's file name is or starts with (see CityDesigns.Is)</param>
		/// <param name="found">Set to the building</param>
		/// <returns>False when the city has none</returns>
		internal static bool Find(Village village, string name, out Place found)
		{
			foreach (Place place in Places(village))
			{
				if (CityDesigns.Is(place.Design, name))
				{
					found = place;
					return(true);
				}
			}
			found = default(Place);
			return(false);
		}

		/// <summary>
		/// Checks whether any profession works in a building of a design (see WorksIn)
		/// </summary>
		/// <param name="design">The design's file name, or null</param>
		/// <returns>True when one does</returns>
		internal static bool HasWorker(string design)
		{
			return(HasOwnWorker(design) || (design != null && AddedProfessions.All.HasWorker(design)));
		}

		/// <summary>
		/// Checks whether one of the city's own professions works in a building of a design (see WorksIn)
		/// </summary>
		/// <param name="design">The design's file name, or null</param>
		/// <returns>True when one does</returns>
		private static bool HasOwnWorker(string design)
		{
			foreach (CityProfessions.Profession profession in System.Enum.GetValues(typeof(CityProfessions.Profession)))
			{
				if (WorksIn(profession, design))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// The file names of the Smith's and Weaver's buildings, and of the Player House, which is no viking's home
		/// </summary>
		internal const string SmithName = "Smithy";
		internal const string WeaverName = "Weaver";
		internal const string PlayerHouseName = "Player_House";

		/// <summary>
		/// One of a city's buildings, with its design's file name and the village's house for it
		/// </summary>
		internal struct Place
		{
			public string Design;
			public VillagePaths.House House;
		}

		/// <summary>
		/// Lists a city's buildings that the village has houses for, each with its design's file name
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The buildings, none when it has no plan</returns>
		internal static List<Place> Places(Village village)
		{
			List<Place> places = new List<Place>();
			CityPlan plan = ((village != null && village.IsCity()) ? CityBuilder.PlanOf(village.Zdo) : null);
			if (plan == null)
			{
				return(places);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			foreach (CityPlan.Building building in plan.Buildings)
			{
				string file = DesignName(building);
				Vector3 center = anchor + new Vector3(building.Placed.Center.x, 0f, building.Placed.Center.y);
				foreach (VillagePaths.House house in village.Houses)
				{
					if (Utils.DistanceXZ(house.Center, center) <= Match)
					{
						places.Add(new Place { Design = file, House = house });
						break;
					}
				}
			}
			return(places);
		}

		/// <summary>
		/// Finds the village's house for the building an NPC viking of a profession calls home (see Places)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="profession">The profession</param>
		/// <param name="house">The house</param>
		/// <returns>False when the city has none</returns>
		internal static bool HouseOf(Village village, CityProfessions.Profession profession, out VillagePaths.House house)
		{
			house = default(VillagePaths.House);
			string design = DesignFor(profession, true);
			foreach (Place place in Places(village))
			{
				if (CityDesigns.Is(place.Design, design))
				{
					house = place.House;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Gets the file name of a city's building's design, or its name when it has no file
		/// </summary>
		/// <param name="building">The building</param>
		/// <returns>The name, like "Smithy"</returns>
		internal static string DesignName(CityPlan.Building building)
		{
			return((building.Design.File != null) ? System.IO.Path.GetFileNameWithoutExtension(building.Design.File) : building.Design.Name);
		}

		/// <summary>
		/// Finds the design of the city's building a point is inside
		/// </summary>
		/// <param name="places">The city's buildings (see Places)</param>
		/// <param name="point">The point</param>
		/// <param name="padding">How far past the walls still counts, in meters</param>
		/// <returns>The design's file name, or null when it's in none</returns>
		internal static string DesignAt(List<Place> places, Vector3 point, float padding)
		{
			foreach (Place place in places)
			{
				if (Village.InHouse(place.House, point, padding))
				{
					return(place.Design);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a city's viking may sleep in a bed - in the building it calls home, or in a tavern when its home
		/// has no bed free, as the Adventurers do when the barracks has none to spare (see SparesBarracksBed), but never in
		/// another's house or the Player House
		/// </summary>
		/// <param name="bedDesign">The design of the building the bed is in, or null</param>
		/// <param name="inHome">Whether the bed is in the viking's home</param>
		/// <returns>True when it may</returns>
		internal static bool MaySleepIn(string bedDesign, bool inHome)
		{
			if (bedDesign != null && CityDesigns.Is(bedDesign, PlayerHouseName))
			{
				return(false);
			}
			return(inHome || (bedDesign != null && CityDesigns.Is(bedDesign, CityDesigns.TavernName)));
		}

		/// <summary>
		/// Checks whether the barracks has a bed to spare for an Adventurer, who takes its beds last (see CITIES.md's Homes
		/// and Beds) - one left over from the most its other vikings need at once while the Adventurer sleeps, whether or
		/// not they're in bed yet, and from those other Adventurers hold
		/// </summary>
		/// <param name="beds">How many beds the barracks has</param>
		/// <param name="adventurers">How many of them other Adventurers hold</param>
		/// <param name="others">The profession and shift of each viking living in the barracks who isn't an Adventurer</param>
		/// <param name="hour">The hour of the day now, 0 to 24</param>
		/// <param name="hours">How long the Adventurer sleeps from now, in hours</param>
		/// <returns>True when it has</returns>
		internal static bool SparesBarracksBed(int beds, int adventurers, List<KeyValuePair<CityProfessions.Profession, CityProfessions.Shift>> others, float hour, float hours)
		{
			return(beds - adventurers > CitySchedule.MostAsleep(others, hour, hours));
		}

		/// <summary>
		/// Checks whether a bed in a building is shared - the barracks' and the taverns', which no viking calls its own, so
		/// the barracks' shifts sleep in them in turn, and a tavern's beds are free again each morning for whoever sleeps
		/// there next, the city's guests and vikings with no bed free at home alike. A tavern's bed a sign marks for its
		/// Tavernkeeper is still only theirs (see CityMarks.WorkBeds)
		/// </summary>
		/// <param name="bedDesign">The design of the building the bed is in, or null</param>
		/// <returns>True when it's shared</returns>
		internal static bool SharedBed(string bedDesign)
		{
			return(bedDesign != null && (CityDesigns.Is(bedDesign, CityDesigns.BarracksName) || CityDesigns.Is(bedDesign, CityDesigns.TavernName)));
		}

		/// <summary>
		/// Checks whether a bed is one no player can claim (see PlayerMayClaim) - any in a city but those in its Player
		/// House once it's sold
		/// </summary>
		/// <param name="bed">The bed's ZDO</param>
		/// <param name="village">The village the bed belongs to (see Village.Find), or null</param>
		/// <param name="position">Where the bed stands</param>
		/// <returns>True when it is</returns>
		internal static bool Unclaimable(ZDO bed, Village village, Vector3 position)
		{
			bool city = (village != null && village.IsCity() && village.Contains(position));
			bool soldHouse = (city && CityPlayerHouse.HasBed(Places(village), bed) && CityPlayerHouse.IsSold(village));
			return(!PlayerMayClaim(city, soldHouse));
		}

		/// <summary>
		/// Checks whether a player may claim a bed - any outside a city, and in a city only one in its Player House once
		/// it's sold, whether the city was built with it or a player built it
		/// </summary>
		/// <param name="city">Whether the bed is in a city</param>
		/// <param name="soldHouse">Whether it's in the city's Player House, sold to a player</param>
		/// <returns>True when they may</returns>
		internal static bool PlayerMayClaim(bool city, bool soldHouse)
		{
			return(!city || soldHouse);
		}

		/// <summary>
		/// Finds the house a city's viking calls home by its profession - of a city with two taverns, the one the fewest
		/// vikings call home, and for a Tavernkeeper, who works there, the one the fewest Tavernkeepers do first (see
		/// PickHome), so each tavern has one to mind it and to sleep in its marked bed
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The viking's ZDO, with its profession</param>
		/// <param name="vikings">The city's vikings, counted to spread them across buildings of the same design, or null
		/// for the first</param>
		/// <returns>The house, or null when the city has no building for it</returns>
		internal static VillagePaths.House? For(Village village, ZDO zdo, List<ZDO> vikings = null)
		{
			CityProfessions.Profession profession = CityProfessions.OwnOf(zdo);
			if (profession == CityProfessions.Profession.None)
			{
				return(null);
			}
			bool npc = Kriona.Vikings.VikingCore.IsNPCPrefab(zdo.GetPrefab());
			if (vikings == null)
			{
				return(For(village, profession, npc));
			}
			string design = HomeFor(CityKind.Of(village), profession, npc);
			List<Place> places = Places(village).FindAll((Place place) => CityDesigns.Is(place.Design, design));
			List<(int Workers, int Vikings)> claims = places.ConvertAll((Place place) =>
			{
				List<ZDO> living = vikings.FindAll((ZDO other) => other != zdo && Utils.DistanceXZ(other.GetVec3(Village.HomeKey, Vector3.zero), place.House.Center) <= Match);
				int workers = (WorksIn(profession, place.Design) ? living.FindAll((ZDO other) => WorksIn(other, place)).Count : 0);
				return(workers, living.Count);
			});
			int best = PickHome(claims);
			return((best >= 0) ? places[best].House : (VillagePaths.House?)null);
		}

		/// <summary>
		/// Picks which of the buildings of its design a viking calls home - the one the fewest vikings who work there call
		/// home, then the one the fewest vikings do, then the first
		/// </summary>
		/// <param name="claims">How many others call each building home - those who work there, 0 for a viking who doesn't
		/// work in the building itself, and all of them</param>
		/// <returns>The building's index, or -1 with none</returns>
		internal static int PickHome(List<(int Workers, int Vikings)> claims)
		{
			int best = -1;
			for (int i = 0; i < claims.Count; i++)
			{
				if (best < 0 || claims[i].Workers < claims[best].Workers || (claims[i].Workers == claims[best].Workers && claims[i].Vikings < claims[best].Vikings))
				{
					best = i;
				}
			}
			return(best);
		}

		/// <summary>
		/// Finds the house a profession calls home, the first of a city with two
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="profession">The profession</param>
		/// <param name="npc">Whether it's an NPC viking's</param>
		/// <returns>The house, or null when the city has no building for it</returns>
		internal static VillagePaths.House? For(Village village, CityProfessions.Profession profession, bool npc)
		{
			string design = HomeFor(CityKind.Of(village), profession, npc);
			foreach (Place place in Places(village))
			{
				if (CityDesigns.Is(place.Design, design))
				{
					return(place.House);
				}
			}
			return(null);
		}
	}
}
