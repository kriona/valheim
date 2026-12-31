using Kriona.Vikings;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// A valkyrie defending one of Viking Villages' cities - with no rider, she fights everything from the air there,
	/// out of reach of what doesn't fly (see ValkyrieSkirmish.StandOff), and once she's badly hurt she flies in over the
	/// walls to rest on a roof until she's healed, fighting only what comes in through the gates (see
	/// ValkyrieFlight.ThinkAI)
	/// </summary>
	/// <remarks>
	/// Whether she's resting is kept in her ZDO, so a new owner carries on with it. Without Viking Villages there are no
	/// cities, and she fights as she does anywhere else
	/// </remarks>
	internal class ValkyrieDefense : MonoBehaviour
	{
		/// <summary>
		/// The ZDO key holding whether she's withdrawn into the city to rest
		/// </summary>
		private static readonly int RetreatKey = "fv_valkyrie_retreat".GetStableHashCode();

		/// <summary>
		/// The share of her health below which she withdraws into the city, and the share she goes back to the fight at
		/// </summary>
		internal const float RetreatHealth = 0.3f;
		internal const float HealedHealth = 1f;

		/// <summary>
		/// How long resting in the city takes to heal her from nothing to full, on top of the healing she always does, and
		/// how often she heals as she rests, in seconds - as often as the game heals a creature
		/// </summary>
		internal const float RestHealTime = 300f;
		internal const float RestHealInterval = 2f;

		/// <summary>
		/// How often she looks again whether she's at a city, and for enemies inside its walls as she rests, in seconds
		/// </summary>
		private const float CityCheckInterval = 1f;
		private const float InsideLookInterval = 1f;

		private Character body;
		private ZNetView nview;
		private Tameable tameable;
		private ValkyrieFlight flight;

		/// <summary>
		/// Whether she was at a city when last looked, and when she looks again, by the game's time
		/// </summary>
		private bool atCity;
		private float nextCityCheck;

		/// <summary>
		/// When she next looks for enemies inside the walls, and last healed as she rested, by the game's time
		/// </summary>
		private float nextInsideLook;
		private float lastRestHeal;

		/// <summary>
		/// Finds her parts
		/// </summary>
		private void Awake()
		{
			body = GetComponent<Character>();
			nview = GetComponent<ZNetView>();
			tameable = GetComponent<Tameable>();
			flight = GetComponent<ValkyrieFlight>();
		}

		/// <summary>
		/// Works out whether she withdraws into the city or goes back to the fight - below RetreatHealth she withdraws,
		/// and once she's back to HealedHealth she goes back, staying as she is in between
		/// </summary>
		/// <param name="retreating">Whether she's withdrawn already</param>
		/// <param name="health">Her share of her health, from 0 to 1</param>
		/// <returns>True when she's withdrawn</returns>
		internal static bool Retreats(bool retreating, float health)
		{
			if (health < RetreatHealth)
			{
				return(true);
			}
			if (health >= HealedHealth)
			{
				return(false);
			}
			return(retreating);
		}

		/// <summary>
		/// How much resting heals her over a while (see RestHealTime)
		/// </summary>
		/// <param name="maxHealth">Her full health</param>
		/// <param name="seconds">How long she rests, in seconds</param>
		/// <returns>The health she gets back</returns>
		internal static float RestHeal(float maxHealth, float seconds)
		{
			return(maxHealth / RestHealTime * seconds);
		}

		/// <summary>
		/// Checks whether she's at one of Viking Villages' cities - inside its walls or out on its farms (see
		/// VillageLink.AtCity) - or anywhere she guards from her home perch (see ValkyriePerch.Guards), looked at again
		/// every CityCheckInterval seconds
		/// </summary>
		/// <returns>True when she is</returns>
		public bool AtCity()
		{
			float now = Time.time;
			if (now >= nextCityCheck)
			{
				nextCityCheck = now + CityCheckInterval;
				atCity = ((ValkyriePerch.Find(nview, out Vector3 perch, out Vector3 _) && ValkyriePerch.Guards(perch, transform.position)) || VillageLink.AtCity(transform.position));
			}
			return(atCity);
		}

		/// <summary>
		/// Checks whether an enemy is where she fights it while she's withdrawn to rest - inside a city's walls, or near
		/// her home perch (see ValkyriePerch.GuardsResting)
		/// </summary>
		/// <param name="point">Where the enemy is</param>
		/// <returns>True when it is</returns>
		private bool Inside(Vector3 point)
		{
			return((ValkyriePerch.Find(nview, out Vector3 perch, out Vector3 _) && ValkyriePerch.GuardsResting(perch, point)) || VillageLink.InCity(point));
		}

		/// <summary>
		/// Checks whether she's withdrawn into the city to rest, on the client that owns her, noting it in her ZDO as it
		/// changes (see Retreats) - never with a rider, who decides for her, nor away from a city
		/// </summary>
		/// <returns>True when she has</returns>
		public bool Retreating()
		{
			if (nview == null || !nview.IsValid())
			{
				return(false);
			}
			ZDO zdo = nview.GetZDO();
			bool was = zdo.GetBool(RetreatKey);
			bool now = (flight != null && flight.Free() && AtCity() && Retreats(was, body.GetHealthPercentage()));
			if (now != was && nview.IsOwner())
			{
				zdo.Set(RetreatKey, now);
			}
			return(now);
		}

		/// <summary>
		/// Checks whether she's withdrawn into the city to rest, as the client that owns her last noted it, on every client
		/// (see Retreating)
		/// </summary>
		/// <returns>True when she has</returns>
		public bool Resting()
		{
			return(nview != null && nview.IsValid() && nview.GetZDO().GetBool(RetreatKey));
		}

		/// <summary>
		/// Checks whether she'd fight an enemy - anything while she's out defending the city, and only what's inside its
		/// walls while she's withdrawn to rest
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when she would</returns>
		public bool Allows(Character enemy)
		{
			return(enemy == null || !Retreating() || Inside(enemy.transform.position));
		}

		/// <summary>
		/// While she's withdrawn to rest, drops a target outside the walls, and takes up the nearest enemy inside them
		/// within ValkyrieHelp.Reach when she has no target, looked for every InsideLookInterval seconds - so whatever
		/// comes in through the gates she fights, and nothing outside draws her back out
		/// </summary>
		/// <param name="ai">Her AI</param>
		public void Screen(MonsterAI ai)
		{
			if (!Retreating())
			{
				return;
			}
			if (ai.m_targetCreature != null && !Inside(ai.m_targetCreature.transform.position))
			{
				ai.m_targetCreature = null;
			}
			if (ai.m_targetStatic != null && !Inside(ai.m_targetStatic.transform.position))
			{
				ai.m_targetStatic = null;
			}
			if (ai.m_targetCreature != null || ai.m_targetStatic != null || Time.time < nextInsideLook)
			{
				return;
			}
			nextInsideLook = Time.time + InsideLookInterval;
			Character inside = NearestInside();
			if (inside != null)
			{
				// Taken up the way a call for help is answered (see ValkyrieHelp.Answer)
				ai.SetAlerted(true);
				ai.SetTarget(inside);
				ai.m_timeSinceSensedTargetCreature = 0f;
			}
		}

		/// <summary>
		/// Finds the nearest living enemy inside the city's walls within ValkyrieHelp.Reach of her
		/// </summary>
		/// <returns>The enemy, or null when there's none</returns>
		private Character NearestInside()
		{
			Character nearest = null;
			float nearestDistance = ValkyrieHelp.Reach;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character == body || character.IsDead() || !BaseAI.IsEnemy(body, character))
				{
					continue;
				}
				float distance = Vector3.Distance(character.transform.position, transform.position);
				if (distance < nearestDistance && Inside(character.transform.position))
				{
					nearest = character;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Heals her as she rests in the city, on the client that owns her, every RestHealInterval seconds - but not while
		/// she's tamed and hungry, when the game doesn't heal a creature either (see BaseAI.UpdateRegeneration), showing
		/// what she gets back as the game does for a tamed creature
		/// </summary>
		public void Rest()
		{
			float now = Time.time;
			if (now - lastRestHeal < RestHealInterval)
			{
				return;
			}
			lastRestHeal = now;
			bool tamed = (tameable != null && body.IsTamed());
			if (tamed && tameable.IsHungry())
			{
				return;
			}
			body.Heal(RestHeal(body.GetMaxHealth(), RestHealInterval), tamed);
		}
	}
}
