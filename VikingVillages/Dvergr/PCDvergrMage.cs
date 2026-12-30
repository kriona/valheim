using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The PC Dvergr who are mages - which kind each is, the suit it wears, the staff it holds and the spells it casts.
	/// They cast the game's Dvergr mages' own spells (see VillageLife.UpdateMageSpells) with a player's staff in their
	/// hands, and those from the Ashlands and the Deep North cast the Ashlands mage's (see AshlandsMage)
	/// </summary>
	internal static class PCDvergrMage
	{
		/// <summary>
		/// On a PC Dvergr who's a mage, and on its corpse, its kind of mage, by the values below - missing on a rogue. A
		/// mage from the Ashlands or the Deep North casts every kind of magic, and its kind is only the suit it wears
		/// </summary>
		public static readonly int Key = "kriona.VikingVillages.pcDvergrMage".GetStableHashCode();
		internal const int None = 0;
		internal const int Fire = 1;
		internal const int Ice = 2;
		internal const int Support = 3;

		/// <summary>
		/// The game's mage of each kind
		/// </summary>
		internal const string FireMage = "DvergerMageFire";
		internal const string IceMage = "DvergerMageIce";
		internal const string SupportMage = "DvergerMageSupport";

		/// <summary>
		/// The staff a mage from past the Mistlands holds, the Staff of the Wild
		/// </summary>
		private const string AshlandsStaff = "StaffGreenRoots";

		/// <summary>
		/// How fast a mage runs, in meters a second, as slowly as the game's Dvergr mages
		/// </summary>
		internal const float RunSpeed = 4f;

		/// <summary>
		/// The player's staff casts each spell is shown with, since a viking's animator has none of the Dvergr's - the
		/// Staff of Embers' first fireball for a spell thrown at an enemy, and the Dead Raiser's summoning for one let go
		/// around the mage
		/// </summary>
		internal const string ThrowAnimation = "staff_fireball0";
		internal const string BurstAnimation = "staff_summon";

		/// <summary>
		/// The Dvergr's casts for the spells let go around the mage - nova, healing and the war blessing
		/// </summary>
		private static readonly HashSet<string> Bursts = new HashSet<string> { "attack_nova", "attack_heal", "attack_protect" };

		/// <summary>
		/// Gets the kind of mage a PC Dvergr or its corpse is
		/// </summary>
		/// <param name="zdo">Its ZDO, or null</param>
		/// <returns>The kind, None for a rogue or anyone else</returns>
		public static int Of(ZDO zdo)
		{
			return((zdo != null) ? zdo.GetInt(Key, None) : None);
		}

		/// <summary>
		/// Gets the kind of mage a PC Dvergr from the Mistlands is, by the magic it casts
		/// </summary>
		/// <param name="zdo">Its ZDO, or null</param>
		/// <returns>The kind, None for a rogue, a mage from past the Mistlands, who casts every kind, or anyone else</returns>
		public static int MistlandsKind(ZDO zdo)
		{
			return(PCDvergr.PastMistlands(zdo) ? None : Of(zdo));
		}

		/// <summary>
		/// Checks whether a creature is a PC Dvergr who's a mage
		/// </summary>
		/// <param name="character">The creature, or null</param>
		/// <returns>True when it is</returns>
		public static bool Is(Character character)
		{
			return(character is PCDvergrBody && character.m_nview != null && character.m_nview.IsValid() && Of(character.m_nview.GetZDO()) != None);
		}

		/// <summary>
		/// Picks a kind of mage, each as likely
		/// </summary>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The kind</returns>
		internal static int Pick(float roll)
		{
			return(Mathf.Clamp(Fire + (int)(roll * 3f), Fire, Support));
		}

		/// <summary>
		/// Gets the game's mage of a kind, or the Ashlands' mage
		/// </summary>
		/// <param name="kind">The kind</param>
		/// <param name="pastMistlands">Whether the mage is from past the Mistlands</param>
		/// <returns>The prefab's name</returns>
		internal static string GameMage(int kind, bool pastMistlands)
		{
			if (pastMistlands)
			{
				return(AshlandsMage.PrefabName);
			}
			if (kind == Fire)
			{
				return(FireMage);
			}
			return((kind == Ice) ? IceMage : SupportMage);
		}

		/// <summary>
		/// Gets the suit a mage wears - the Ashlands' own yellow and orange ones for the ice and support mages from there,
		/// and the Mistlands' for any other, which one from the Deep North wears dyed (see DvergrSuits)
		/// </summary>
		/// <param name="kind">The mage's kind</param>
		/// <param name="home">The index of the biome it's from (see PCDvergr.Home)</param>
		/// <returns>The suit's prefab name</returns>
		internal static string Suit(int kind, int home)
		{
			if (kind != Fire && PCDvergr.PastMistlands(home) && !PCDvergr.OfDeepNorth(home))
			{
				return((kind == Ice) ? AshlandsMage.YellowSuit : AshlandsMage.OrangeSuit);
			}
			return(MistlandsSuit(kind));
		}

		/// <summary>
		/// Gets the suit a mage of the Mistlands wears
		/// </summary>
		/// <param name="kind">The mage's kind</param>
		/// <returns>The suit's prefab name</returns>
		internal static string MistlandsSuit(int kind)
		{
			if (kind == Fire)
			{
				return("DvergerSuitFire");
			}
			return((kind == Ice) ? "DvergerSuitIce" : "DvergerSuitSupport");
		}

		/// <summary>
		/// Gets the player's staff a mage holds - the Staff of Embers, Frost or Protection, or the Staff of the Wild from
		/// past the Mistlands
		/// </summary>
		/// <param name="kind">The mage's kind</param>
		/// <param name="pastMistlands">Whether the mage is from past the Mistlands</param>
		/// <returns>The staff's prefab name</returns>
		internal static string Staff(int kind, bool pastMistlands)
		{
			if (pastMistlands)
			{
				return(AshlandsStaff);
			}
			if (kind == Fire)
			{
				return("StaffFireball");
			}
			return((kind == Ice) ? "StaffIceShards" : "StaffShield");
		}

		/// <summary>
		/// Checks whether an item is one of the staffs mages hold
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool IsStaff(string prefab)
		{
			return(prefab == AshlandsStaff || prefab == Staff(Fire, false) || prefab == Staff(Ice, false) || prefab == Staff(Support, false));
		}

		/// <summary>
		/// Lists the spells a mage casts, by their items' prefab names - its kind's from the Mistlands, with the Mistile a
		/// fire or ice mage only has at a city (see CastsMistile), and all of the Ashlands mage's from past the Mistlands
		/// </summary>
		/// <param name="kind">The mage's kind</param>
		/// <param name="pastMistlands">Whether the mage is from past the Mistlands</param>
		/// <returns>The spells</returns>
		internal static string[] Spells(int kind, bool pastMistlands)
		{
			if (pastMistlands)
			{
				return(AshlandsMage.SpellNames);
			}
			if (kind == Fire)
			{
				return(new[] { AshlandsMage.FireballSpell, CityDvergr.ClusterbombItem, CityDvergr.MistileItem });
			}
			if (kind == Ice)
			{
				return(new[] { AshlandsMage.IceboltSpell, AshlandsMage.NovaSpell, CityDvergr.MistileItem });
			}
			return(new[] { AshlandsMage.HealSpell, AshlandsMage.BlessingSpell, CityDvergr.MistileItem });
		}

		/// <summary>
		/// Checks whether a mage casts Mistiles - a support mage and one from past the Mistlands anywhere, and a fire or ice
		/// mage only at a city (see CityDvergr)
		/// </summary>
		/// <param name="kind">The mage's kind</param>
		/// <param name="pastMistlands">Whether the mage is from past the Mistlands</param>
		/// <param name="atCity">Whether it's at a city</param>
		/// <returns>True when it does</returns>
		internal static bool CastsMistile(int kind, bool pastMistlands, bool atCity)
		{
			return(pastMistlands || atCity || kind == Support);
		}

		/// <summary>
		/// Gets the player's animation a spell is cast with
		/// </summary>
		/// <param name="dvergrAnimation">The Dvergr's animation for it</param>
		/// <returns>The player's</returns>
		internal static string Animation(string dvergrAnimation)
		{
			return(Bursts.Contains(dvergrAnimation) ? BurstAnimation : ThrowAnimation);
		}

		/// <summary>
		/// A spell a mage could cast now
		/// </summary>
		internal struct Choice
		{
			/// <summary>
			/// Whether it's cast ahead of the rest
			/// </summary>
			public bool Prioritized;
		}

		/// <summary>
		/// Picks which of the spells a mage could cast now it casts, as the game's own AI does (see
		/// Humanoid.EquipBestWeapon) - the first cast ahead of the rest, or any of them, each as likely
		/// </summary>
		/// <param name="choices">The spells</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>Its place among them, or -1 with none</returns>
		internal static int PickSpell(List<Choice> choices, float roll)
		{
			if (choices.Count == 0)
			{
				return(-1);
			}
			int first = choices.FindIndex((Choice choice) => choice.Prioritized);
			return((first >= 0) ? first : Mathf.Clamp((int)(roll * choices.Count), 0, choices.Count - 1));
		}

		/// <summary>
		/// Makes a mage as hard to hurt with fire and frost as the game's Dvergr mages are
		/// </summary>
		/// <param name="body">The PC Dvergr, on any client</param>
		public static void Toughen(Character body)
		{
			if (Is(body))
			{
				body.m_damageModifiers.m_fire = HitData.DamageModifier.Resistant;
				body.m_damageModifiers.m_frost = HitData.DamageModifier.Resistant;
			}
		}

		/// <summary>
		/// Makes a mage's own copies of its spells, each with its own time since it was last cast, and shown with a
		/// player's staff cast
		/// </summary>
		/// <param name="kind">The mage's kind</param>
		/// <param name="pastMistlands">Whether the mage is from past the Mistlands</param>
		/// <returns>The spells, leaving out any the game doesn't have</returns>
		public static List<ItemDrop.ItemData> MakeSpells(int kind, bool pastMistlands)
		{
			List<ItemDrop.ItemData> made = new List<ItemDrop.ItemData>();
			foreach (string name in Spells(kind, pastMistlands))
			{
				GameObject prefab = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(name) : null);
				ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
				if (drop == null)
				{
					Plugin.Log.LogWarning("PC Dvergr mages can't cast " + name + ", which wasn't found");
					continue;
				}
				ItemDrop.ItemData spell = drop.m_itemData.Clone();
				spell.m_dropPrefab = prefab;
				// The game's Dvergr start with every spell ready
				spell.m_lastAttackTime = float.MinValue;
				made.Add(spell);
			}
			return(made);
		}

		/// <summary>
		/// Casts a spell, starting its attack the way Humanoid.StartAttack starts the one of the weapon in a creature's
		/// hands - the player's staff cast lets it go
		/// </summary>
		/// <param name="mage">The mage, owned by this client</param>
		/// <param name="spell">The spell, one of its own (see MakeSpells)</param>
		/// <returns>The attack, or null when it couldn't start</returns>
		public static Attack Cast(Humanoid mage, ItemDrop.ItemData spell)
		{
			if (mage.m_currentAttack != null)
			{
				mage.m_currentAttack.Stop();
				mage.m_previousAttack = mage.m_currentAttack;
				mage.m_currentAttack = null;
			}
			Attack attack = spell.m_shared.m_attack.Clone();
			attack.m_attackAnimation = Animation(attack.m_attackAnimation);
			attack.m_attackChainLevels = 0;
			attack.m_attackRandomAnimations = 0;
			if (!attack.Start(mage, mage.m_body, mage.m_zanim, mage.m_animEvent, mage.m_visEquipment, spell, mage.m_previousAttack, mage.m_timeSinceLastAttack, 0f))
			{
				return(null);
			}
			mage.ClearActionQueue();
			mage.m_currentAttack = attack;
			mage.m_currentAttackIsSecondary = false;
			mage.m_lastCombatTimer = 0f;
			return(attack);
		}
	}
}
