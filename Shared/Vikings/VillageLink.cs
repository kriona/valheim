using System;
using UnityEngine;

namespace Kriona.Vikings
{
	/// <summary>
	/// What Zombie Apocalypse and Flight of the Valkyrie ask Viking Villages about the world's villages, through Viking
	/// Villages' Link class - with the mod missing, there are none
	/// </summary>
	/// <remarks>
	/// Each method names a Link method that Viking Villages keeps for as long as it's released (see ModLink), and answers
	/// its fallback when the installed version doesn't have it
	/// </remarks>
	internal static class VillageLink
	{
		/// <summary>
		/// Viking Villages' GUID, which its plugin is found by
		/// </summary>
		public const string Guid = "kriona.VikingVillages";

		private static readonly ModLink link = new ModLink(Guid, "VikingVillages.Link");

		/// <summary>
		/// Checks whether the PC vikings take in an abandoned house being generated, as one near an abandoned farm,
		/// so it's left for them - asked as the house is placed, once Viking Villages has looked at it
		/// </summary>
		/// <param name="position">Where the house stands</param>
		/// <returns>True when they do</returns>
		public static bool ClaimsHouse(Vector3 position)
		{
			Func<Vector3, bool> claims = link.Get<Func<Vector3, bool>>("ClaimsHouse");
			return(claims != null && claims(position));
		}

		/// <summary>
		/// Checks whether a point is within one of the villages loaded here
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool InVillage(Vector3 point)
		{
			Func<Vector3, bool> inVillage = link.Get<Func<Vector3, bool>>("InVillage");
			return(inVillage != null && inVillage(point));
		}

		/// <summary>
		/// Checks whether a point is inside the walls of one of the cities loaded here, out to the moat's near bank
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool InCity(Vector3 point)
		{
			Func<Vector3, bool> inCity = link.Get<Func<Vector3, bool>>("InCity");
			return(inCity != null && inCity(point));
		}

		/// <summary>
		/// Checks whether a point is anywhere a city loaded here holds - inside its walls, or out on its farms
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool AtCity(Vector3 point)
		{
			Func<Vector3, bool> atCity = link.Get<Func<Vector3, bool>>("AtCity");
			return(atCity != null && atCity(point));
		}

		/// <summary>
		/// Finds the middle of the city a point is at - where its plaza stands, inside its walls
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="middle">The city's middle, or the point when it isn't at a city</param>
		/// <returns>True when the point is at a city</returns>
		public static bool CityMiddle(Vector3 point, out Vector3 middle)
		{
			Func<Vector3, Vector3> find = link.Get<Func<Vector3, Vector3>>("CityMiddle");
			middle = ((find != null) ? find(point) : point);
			return(middle != point);
		}

		/// <summary>
		/// Finds the fire of the village a point is in
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The fire, or null when the point isn't in a village or its fire isn't loaded</returns>
		public static Fireplace Fire(Vector3 point)
		{
			Func<Vector3, Fireplace> fire = link.Get<Func<Vector3, Fireplace>>("Fire");
			return(((fire != null) ? fire(point) : null));
		}

		/// <summary>
		/// Checks whether a creature is one of Viking Villages' living vikings, who answer players' emotes
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it is</returns>
		public static bool IsViking(Character character)
		{
			Func<Character, bool> viking = link.Get<Func<Character, bool>>("IsViking");
			return(viking != null && viking(character));
		}

		/// <summary>
		/// Checks whether a creature is still a traveling viking's animal, and not yet the village's to look after - its
		/// traveler alive and still with it
		/// </summary>
		/// <param name="animal">The creature</param>
		/// <returns>True when it is</returns>
		public static bool TravelersAnimal(Character animal)
		{
			Func<Character, bool> travelers = link.Get<Func<Character, bool>>("TravelersAnimal");
			return(travelers != null && travelers(animal));
		}

		/// <summary>
		/// Gets the Viking sitting by the main menu's fire
		/// </summary>
		/// <returns>The Viking, or null when none sits there</returns>
		public static GameObject MenuViking()
		{
			Func<GameObject> viking = link.Get<Func<GameObject>>("MenuViking");
			return((viking != null ? viking() : null));
		}

		/// <summary>
		/// Takes the Viking sitting by the main menu's fire from Viking Villages - they stop sitting, and are the caller's
		/// to carry off and take away
		/// </summary>
		/// <returns>The Viking, or null when none sits there</returns>
		public static GameObject TakeMenuViking()
		{
			Func<GameObject> take = link.Get<Func<GameObject>>("TakeMenuViking");
			return((take != null ? take() : null));
		}
	}
}
