using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What Viking Villages tells Zombie Apocalypse and Flight of the Valkyrie about the world's villages (see
	/// VillageLink there)
	/// </summary>
	/// <remarks>
	/// The other mods find these methods by name and parameters, so each is kept for as long as the mod is released -
	/// a new version can add methods, but never remove one or change its name, parameters or return type, since an older
	/// version of another mod still calls it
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
			return(ZoneSystem.instance != null && FarmSpawns.FarmNear(position));
		}

		/// <summary>
		/// Checks whether a point is within one of the villages loaded here, for a valkyrie looking for a roof to roost on
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool InVillage(Vector3 point)
		{
			Village village = Village.Find(point);
			return(village != null && village.Contains(point));
		}

		/// <summary>
		/// Finds the fire of the village a point is in, for a valkyrie roosting there to face
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The fire, or null when the point isn't in a village or its fire isn't loaded</returns>
		public static Fireplace Fire(Vector3 point)
		{
			Village village = Village.Find(point);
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
			return(VikingCore.IsLivingViking(character));
		}

		/// <summary>
		/// Checks whether a creature is still a traveling viking's animal - its traveler alive and with it - and so not
		/// yet anyone else's to ride or open (see TravelerPet.Orphaned)
		/// </summary>
		/// <param name="animal">The creature</param>
		/// <returns>True when it is</returns>
		public static bool TravelersAnimal(Character animal)
		{
			TravelerPet pet = TravelerPet.Of(animal);
			return(pet != null && !pet.Orphaned());
		}
	}
}
