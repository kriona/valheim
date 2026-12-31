using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Subtitles
{
	/// <summary>
	/// Finds the creature that made a sound, since many creatures, mostly other mods', borrow the sounds of another kind
	/// </summary>
	internal class CreatureSounds
	{
		/// <summary>
		/// What's known of a creature that made a sound
		/// </summary>
		internal class Maker
		{
			/// <summary>
			/// Its prefab's name
			/// </summary>
			public string Prefab;

			/// <summary>
			/// Its name, as the game has it
			/// </summary>
			public string Name;

			/// <summary>
			/// The kind of subtitle it has when it's up to something
			/// </summary>
			public SubtitleKind Kind;

			/// <summary>
			/// What another mod says about its subtitles by one of its components, or null for nothing
			/// </summary>
			public SoundRule Rule;
		}

		/// <summary>
		/// A creature that's gone, whose dying sound may still be about to play
		/// </summary>
		private class Gone
		{
			public Maker Maker;
			public HashSet<string> Effects;
			public Vector3 Center;
			public float Radius;
			public float Time;
		}

		/// <summary>
		/// How far outside of a creature's body its sounds can be, in meters - a hit's is where it was struck and an
		/// attack's at its weapon
		/// </summary>
		private const float Reach = 4f;

		/// <summary>
		/// How long a creature that's gone is remembered, in seconds
		/// </summary>
		private const float RememberSeconds = 2f;

		private readonly Func<Character, SubtitleKind> kindOf;
		private readonly Func<Character, SoundRule> ruleOf;
		private readonly List<Gone> gone = new List<Gone>();

		/// <summary>
		/// The names of the effects each kind of creature has, by its prefab's name
		/// </summary>
		private readonly Dictionary<string, HashSet<string>> effectsOf = new Dictionary<string, HashSet<string>>();

		/// <summary>
		/// Creates the finder
		/// </summary>
		/// <param name="kindOf">Gets the kind of subtitle a creature has when it's up to something</param>
		/// <param name="ruleOf">Gets what another mod says about a creature's subtitles by one of its components, or null</param>
		public CreatureSounds(Func<Character, SubtitleKind> kindOf, Func<Character, SoundRule> ruleOf)
		{
			this.kindOf = kindOf;
			this.ruleOf = ruleOf;
		}

		/// <summary>
		/// Finds the creature nearest to a sound among those that have it - the kind the sound is named after and any
		/// other kind with it among its effects
		/// </summary>
		/// <param name="sfx">The sound</param>
		/// <param name="token">The token of the creature it's named after, without its $</param>
		/// <returns>The creature, or null when there's none near</returns>
		public Maker Find(ZSFX sfx, string token)
		{
			Character holder = sfx.GetComponentInParent<Character>();
			if (holder != null && !holder.IsPlayer())
			{
				return(Describe(holder));
			}
			Vector3 position = sfx.transform.position;
			Character nearest = null;
			float best = Reach;
			foreach (Character creature in Character.GetAllCharacters())
			{
				if (creature.IsPlayer())
				{
					continue;
				}
				float distance = Vector3.Distance(creature.GetCenterPoint(), position) - creature.GetRadius();
				if (distance < best && (creature.m_name == "$" + token || Has(EffectsOf(creature), sfx.transform)))
				{
					best = distance;
					nearest = creature;
				}
			}
			Maker maker = ((nearest == null) ? null : Describe(nearest));
			gone.RemoveAll((Gone creature) => Time.time - creature.Time > RememberSeconds);
			foreach (Gone creature in gone)
			{
				float distance = Vector3.Distance(creature.Center, position) - creature.Radius;
				if (distance < best && (creature.Maker.Name == "$" + token || Has(creature.Effects, sfx.transform)))
				{
					best = distance;
					maker = creature.Maker;
				}
			}
			return(maker);
		}

		/// <summary>
		/// Finds the creature whose attack made a sound, which the game notes on the sound's object
		/// </summary>
		/// <remarks>
		/// A projectile's hit has who it hit noted instead, so only a sound among the creature's own effects counts
		/// </remarks>
		/// <param name="sfx">The sound</param>
		/// <returns>The creature, or null when a player made it, it isn't noted or the creature isn't loaded</returns>
		public Maker Attacker(ZSFX sfx)
		{
			ZNetView view = sfx.GetComponentInParent<ZNetView>();
			if (view == null || !view.IsValid())
			{
				return(null);
			}
			ZDOID id = new ZDOID(view.GetZDO().GetLong(ZDOVars.s_ownerZDOUserId, 0L), (uint)view.GetZDO().GetLong(ZDOVars.s_ownerZDOId, 0L));
			GameObject body = (id.IsNone() ? null : ZNetScene.instance.FindInstance(id));
			Character creature = ((body == null) ? null : body.GetComponent<Character>());
			if (creature == null || creature.IsPlayer() || !Has(EffectsOf(creature), sfx.transform))
			{
				return(null);
			}
			return(Describe(creature));
		}

		/// <summary>
		/// Checks whether every creature of a name around is friendly, for a sound that's too far from its maker to tell
		/// which one made it, like a projectile hitting something
		/// </summary>
		/// <param name="token">The token of the name, without its $</param>
		/// <returns>True when there's at least one and none of them is an enemy</returns>
		public bool AllFriendly(string token)
		{
			bool found = false;
			foreach (Character creature in Character.GetAllCharacters())
			{
				if (creature.IsPlayer() || creature.m_name != "$" + token)
				{
					continue;
				}
				if (kindOf(creature) != SubtitleKind.Wildlife)
				{
					return(false);
				}
				found = true;
			}
			foreach (Gone creature in gone)
			{
				if (creature.Maker.Name != "$" + token || Time.time - creature.Time > RememberSeconds)
				{
					continue;
				}
				if (creature.Maker.Kind != SubtitleKind.Wildlife)
				{
					return(false);
				}
				found = true;
			}
			return(found);
		}

		/// <summary>
		/// Remembers a creature that's about to be gone
		/// </summary>
		/// <param name="creature">The creature</param>
		public void Remember(Character creature)
		{
			if (Player.m_localPlayer == null || creature.IsPlayer() || creature.m_collider == null)
			{
				return;
			}
			gone.RemoveAll((Gone other) => Time.time - other.Time > RememberSeconds);
			gone.Add(new Gone
			{
				Maker = Describe(creature),
				Effects = EffectsOf(creature),
				Center = creature.GetCenterPoint(),
				Radius = creature.GetRadius(),
				Time = Time.time
			});
		}

		/// <summary>
		/// Notes what's known of a creature
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <returns>Its prefab, name and kind</returns>
		private Maker Describe(Character creature)
		{
			return(new Maker { Prefab = Utils.GetPrefabName(creature.gameObject), Name = creature.m_name, Kind = kindOf(creature), Rule = ruleOf(creature) });
		}

		/// <summary>
		/// Checks whether a sound is one of a creature's effects or part of one
		/// </summary>
		/// <param name="effects">The names of the creature's effects</param>
		/// <param name="sound">The sound's transform</param>
		/// <returns>True when it is</returns>
		private static bool Has(HashSet<string> effects, Transform sound)
		{
			for (Transform part = sound; part != null; part = part.parent)
			{
				if (effects.Contains(Utils.GetPrefabName(part.gameObject)))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Gets the names of a creature's effects - its body's, its AI's, those of the attacks its prefab gives it and
		/// those its animations play
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <returns>The names</returns>
		private HashSet<string> EffectsOf(Character creature)
		{
			string prefab = Utils.GetPrefabName(creature.gameObject);
			if (effectsOf.TryGetValue(prefab, out HashSet<string> names))
			{
				return(names);
			}
			names = new HashSet<string>();
			effectsOf[prefab] = names;
			foreach (MonoBehaviour part in creature.GetComponents<MonoBehaviour>())
			{
				AddEffects(names, part);
			}
			if (creature is Humanoid humanoid)
			{
				AddItems(names, humanoid.m_defaultItems);
				AddItems(names, humanoid.m_randomWeapon);
				AddItems(names, humanoid.m_randomShield);
				foreach (Humanoid.ItemSet set in humanoid.m_randomSets ?? new Humanoid.ItemSet[0])
				{
					AddItems(names, set.m_items);
				}
			}
			foreach (Animator animator in creature.GetComponentsInChildren<Animator>(true))
			{
				if (animator.runtimeAnimatorController == null)
				{
					continue;
				}
				foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
				{
					foreach (AnimationEvent moment in clip.events)
					{
						if (moment.objectReferenceParameter is GameObject effect)
						{
							names.Add(effect.name);
						}
					}
				}
			}
			return(names);
		}

		/// <summary>
		/// Adds the names of the effects of the attacks items make
		/// </summary>
		/// <param name="names">The names to add to</param>
		/// <param name="items">The items' prefabs, or null for none</param>
		private static void AddItems(HashSet<string> names, GameObject[] items)
		{
			foreach (GameObject prefab in items ?? new GameObject[0])
			{
				ItemDrop item = ((prefab == null) ? null : prefab.GetComponent<ItemDrop>());
				if (item != null)
				{
					ItemDrop.ItemData.SharedData shared = item.m_itemData.m_shared;
					AddEffects(names, shared);
					AddEffects(names, shared.m_attack);
					AddEffects(names, shared.m_secondaryAttack);
				}
			}
		}

		/// <summary>
		/// Adds the names of the effects in every effect list an object has
		/// </summary>
		/// <param name="names">The names to add to</param>
		/// <param name="owner">The object, or null for none</param>
		private static void AddEffects(HashSet<string> names, object owner)
		{
			if (owner == null)
			{
				return;
			}
			foreach (FieldInfo field in owner.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
			{
				if (field.FieldType != typeof(EffectList) || !(field.GetValue(owner) is EffectList list))
				{
					continue;
				}
				foreach (EffectList.EffectData effect in list.m_effectPrefabs)
				{
					if (effect.m_prefab != null)
					{
						names.Add(effect.m_prefab.name);
					}
				}
			}
		}
	}
}
