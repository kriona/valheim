using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Petting one of the village's animals (see PetJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Finds one of the village's livestock to pet - in a pen or out of one, since petting is one of the few things
		/// a viking goes into a pen for - or an animal a traveler brought, or left to the village, in it or waiting at
		/// its edge (see TravelerPets.PettableIn) - in a city only where the viking's profession lets it walk (see
		/// CityReaches), and not past the gates at night (see PastGatesTonight)
		/// </summary>
		/// <returns>The animal, or null</returns>
		private Character FindPetAnimal()
		{
			List<Character> animals = new List<Character>();
			foreach (Character character in Character.GetAllCharacters())
			{
				bool livestock = (character != null && !character.IsDead() && character.IsTamed() && FarmSpawns.IsLivestock(character) && village.Contains(character.transform.position));
				if (!livestock && !TravelerPets.PettableIn(character, village))
				{
					continue;
				}
				if (!CityReaches(character.transform.position) || PastGatesTonight(character.transform.position))
				{
					continue;
				}
				animals.Add(character);
			}
			return((animals.Count > 0) ? animals[Random.Range(0, animals.Count)] : null);
		}

		/// <summary>
		/// Walking up to one of the village's animals and petting it, one viking of the village at a time
		/// </summary>
		private class PetJob : Job
		{
			private readonly Character pet;
			private float pettedAt = -1f;
			private float nextRenew;

			/// <summary>
			/// Finds the animal it's petting
			/// </summary>
			/// <returns>The animal</returns>
			public override Character Focus()
			{
				return(pet);
			}

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="animal">The animal</param>
			public PetJob(VillageLife owner, Character animal) : base(owner)
			{
				pet = animal;
			}

			/// <summary>
			/// Notes that the viking is petting an animal, so no other viking of the village starts to
			/// </summary>
			public override void Begin()
			{
				life.SetDoing(PettingKey, true);
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Walks to the animal, reaches out to pet it and shows the hearts, then stands a moment
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's done, or the animal has gone</returns>
			public override bool Tick(float dt)
			{
				if (pet == null || pet.IsDead())
				{
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					life.SetDoing(PettingKey, true);
					nextRenew = Time.time + ClaimRenew;
				}
				if (pettedAt >= 0f)
				{
					life.Face(pet.transform.position);
					return(Time.time - pettedAt >= 2.5f);
				}
				if (Utils.DistanceXZ(pet.transform.position, life.transform.position) > 1.6f)
				{
					life.Go(dt, pet.transform.position, 1.6f, false);
					return(life.moveFailed);
				}
				life.Face(pet.transform.position);
				VikingPoses.Interact(life.humanoid);
				VillageSignals.SendEffect(VillageSignals.PetEffect, pet.GetZDOID());
				pettedAt = Time.time;
				return(false);
			}

			/// <summary>
			/// Notes it's no longer petting an animal
			/// </summary>
			public override void End()
			{
				life.SetDoing(PettingKey, false);
			}
		}
	}
}
