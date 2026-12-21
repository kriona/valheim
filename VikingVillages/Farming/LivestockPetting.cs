using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lets players pet a village's livestock, the way they pet their own tamed animals - its tamed boars, hens, lox and
	/// the rest, and its calm deer, hares and seals, which have no Tameable of their own - but never rename or command it,
	/// since it's the vikings'
	/// </summary>
	internal static class LivestockPetting
	{
		/// <summary>
		/// What a player's use of a village's livestock does
		/// </summary>
		internal enum Use
		{
			/// <summary>Nothing, like holding the use key down</summary>
			None,
			/// <summary>Pets it</summary>
			Pet,
			/// <summary>Would rename it, which is the vikings' to do</summary>
			Rename
		}

		/// <summary>
		/// The animal whose Tameable a calm animal's petting borrows its effect and words from
		/// </summary>
		private const string PetLike = "Boar";

		/// <summary>
		/// The least time between two pets of the same animal, in seconds, the game's own
		/// </summary>
		private const float PetInterval = 1f;

		/// <summary>
		/// How long a calm animal's hearts and sound are kept before they're removed, in seconds, since they aren't
		/// networked
		/// </summary>
		private const float CalmPetLifetime = 5f;

		/// <summary>
		/// The animal last petted and when, for PetInterval
		/// </summary>
		private static Character lastPetted;
		private static float lastPetAt;

		/// <summary>
		/// Works out what a player's use of a village's livestock does, the way Tameable.Interact reads its keys
		/// </summary>
		/// <param name="hold">Whether the use key is held down</param>
		/// <param name="alt">Whether the alternate key is held with it</param>
		/// <returns>What it does</returns>
		internal static Use UseOf(bool hold, bool alt)
		{
			if (hold)
			{
				return(Use.None);
			}
			return(alt ? Use.Rename : Use.Pet);
		}

		/// <summary>
		/// Gets what's said as an animal is petted, the way Tameable.Interact words it - its words after its name, or
		/// alone
		/// </summary>
		/// <param name="name">The animal's name</param>
		/// <param name="tameText">The words, like $hud_tamelove</param>
		/// <param name="nameBefore">Whether the name goes before the words</param>
		/// <returns>The message</returns>
		internal static string PetMessage(string name, string tameText, bool nameBefore)
		{
			return(nameBefore ? name + " " + tameText : tameText);
		}

		/// <summary>
		/// Gets the prompt shown under a village's livestock for petting it
		/// </summary>
		/// <returns>The prompt, localized, starting on a line of its own</returns>
		public static string Prompt()
		{
			return(Localization.instance.Localize("\n[<color=yellow><b>$KEY_Use</b></color>] $hud_pet"));
		}

		/// <summary>
		/// Gets the boar's Tameable, which a calm animal's petting borrows its effect and words from
		/// </summary>
		/// <returns>The Tameable, or null when the boar's prefab isn't loaded</returns>
		internal static Tameable Borrowed()
		{
			GameObject like = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(PetLike) : null);
			return((like != null) ? like.GetComponent<Tameable>() : null);
		}

		/// <summary>
		/// Pets a village's livestock - playing its pet effect and showing the player its words, from its own Tameable
		/// or, for a calm animal with none, a boar's, with its own sound (see ShowCalmPet) - at most once every
		/// PetInterval seconds, without commanding it the way petting a commandable animal of your own does. Follows
		/// Tameable.Interact
		/// </summary>
		/// <param name="animal">The livestock</param>
		/// <param name="user">The player petting it</param>
		/// <returns>True when it was petted</returns>
		public static bool Pet(Character animal, Humanoid user)
		{
			if (animal == null || user == null || animal.m_nview == null || !animal.m_nview.IsValid())
			{
				return(false);
			}
			if (animal == lastPetted && Time.time - lastPetAt <= PetInterval)
			{
				return(false);
			}
			Tameable words = animal.GetComponent<Tameable>();
			if (words == null)
			{
				words = Borrowed();
			}
			if (words == null)
			{
				return(false);
			}
			lastPetted = animal;
			lastPetAt = Time.time;
			if (animal.GetComponent<Tameable>() == null)
			{
				VillageSignals.SendEffect(VillageSignals.PetEffect, animal.GetZDOID());
			}
			else
			{
				words.m_petEffect.Create(animal.transform.position, animal.transform.rotation);
			}
			if (Game.instance != null)
			{
				Game.instance.IncrementPlayerStat(PlayerStatType.TamedPetting);
			}
			user.Message(MessageHud.MessageType.Center, PetMessage(animal.GetHoverName(), words.m_tameText, words.m_nameBeforeText));
			return(true);
		}

		/// <summary>
		/// Shows a calm animal being petted on this client only, since every client is sent the pet - the hearts of the
		/// boar's pet effect with the animal's PetSound in place of the boar's grunt, or with the grunt when its sound
		/// isn't loaded
		/// </summary>
		/// <param name="animal">The calm animal</param>
		public static void ShowCalmPet(GameObject animal)
		{
			Tameable like = Borrowed();
			if (like == null)
			{
				return;
			}
			Livestock.Animal kind = Livestock.Find(Utils.GetPrefabName(animal));
			GameObject sound = ((kind != null && kind.PetSound != null) ? ZNetScene.instance.GetPrefab(kind.PetSound) : null);
			Vector3 position = animal.transform.position;
			Quaternion rotation = animal.transform.rotation;
			foreach (EffectList.EffectData effect in like.m_petEffect.m_effectPrefabs)
			{
				if (!effect.m_enabled || effect.m_prefab == null)
				{
					continue;
				}
				GameObject shown = GamePrefabs.SpawnLocal(effect.m_prefab, position, rotation);
				Object.Destroy(shown, CalmPetLifetime);
				if (sound == null)
				{
					continue;
				}
				// The boar's pet effect holds its hearts and its grunt as children of one object, so the grunt is
				// turned off before it plays and the animal's sound spawned beside the hearts
				foreach (ZSFX grunt in shown.GetComponentsInChildren<ZSFX>())
				{
					grunt.gameObject.SetActive(false);
					Object.Destroy(GamePrefabs.SpawnLocal(sound, grunt.transform.position, rotation), CalmPetLifetime);
				}
			}
		}
	}
}
