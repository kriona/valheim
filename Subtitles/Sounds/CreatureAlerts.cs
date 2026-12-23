using UnityEngine;

namespace Subtitles
{
	/// <summary>
	/// Finds the creature whose alert a sound is, since many are alerted with a sound they also make at other times
	/// </summary>
	internal class CreatureAlerts
	{
		/// <summary>
		/// How often the creatures are looked over, in seconds
		/// </summary>
		private const float Interval = 0.25f;

		/// <summary>
		/// How far a creature may be from its alert sound, which plays where it was when it became alert, in meters
		/// </summary>
		private const float MaxDistance = 3f;

		private readonly AlertTimes<BaseAI> times = new AlertTimes<BaseAI>();
		private float nextUpdate;

		/// <summary>
		/// Notes which creatures around are alert - call it every frame
		/// </summary>
		public void Update()
		{
			if (Time.time < nextUpdate)
			{
				return;
			}
			nextUpdate = Time.time + Interval;
			times.Forget((BaseAI creature) => creature == null);
			foreach (BaseAI creature in BaseAI.BaseAIInstances)
			{
				times.Note(creature, IsAlert(creature), Time.time);
			}
		}

		/// <summary>
		/// Forgets every creature, for when the mod is turned off
		/// </summary>
		public void Clear()
		{
			times.Forget((BaseAI creature) => true);
			nextUpdate = 0f;
		}

		/// <summary>
		/// Finds the creature that a sound says has just become alert
		/// </summary>
		/// <param name="sfx">The sound, about to play</param>
		/// <returns>The nearest such creature, or null when the sound is no creature's alert</returns>
		public Character Find(ZSFX sfx)
		{
			// Alert effects are created with no parent, so the root is the effect the sound is part of
			string effect = Utils.GetPrefabName(sfx.transform.root.gameObject);
			Vector3 position = sfx.transform.position;
			Character found = null;
			float nearest = MaxDistance;
			foreach (BaseAI creature in BaseAI.BaseAIInstances)
			{
				float distance = Vector3.Distance(creature.transform.position, position);
				if (distance < nearest && times.IsNew(creature, IsAlert(creature), Time.time) && HasEffect(creature.m_alertedEffects, effect))
				{
					found = creature.m_character;
					nearest = distance;
				}
			}
			return(found);
		}

		/// <summary>
		/// Checks whether a creature is alert, by what its owner's game last sent, which is there as soon as its sound is
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <returns>True when it is</returns>
		private static bool IsAlert(BaseAI creature)
		{
			ZNetView view = creature.m_nview;
			return(view != null && view.IsValid() && view.GetZDO().GetBool(ZDOVars.s_alert));
		}

		/// <summary>
		/// Checks whether an effect is one of a list's
		/// </summary>
		/// <param name="effects">The list</param>
		/// <param name="name">The effect's prefab name</param>
		/// <returns>True when it is</returns>
		private static bool HasEffect(EffectList effects, string name)
		{
			foreach (EffectList.EffectData effect in effects.m_effectPrefabs)
			{
				if (effect.m_enabled && effect.m_prefab != null && effect.m_prefab.name == name)
				{
					return(true);
				}
			}
			return(false);
		}
	}
}
