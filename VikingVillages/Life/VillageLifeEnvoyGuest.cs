using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A PC Dvergr who came with a Dvergr envoy (see Envoy) - it belongs to no village, and EnvoyLife runs its day once
	/// the AI has had its update, so only what keeps any PC viking alive runs here
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The PC Dvergr's day with its envoy, once found
		/// </summary>
		private EnvoyLife envoyDay;

		/// <summary>
		/// Checks whether it came with a Dvergr envoy
		/// </summary>
		/// <returns>True when it did</returns>
		private bool OfEnvoy()
		{
			return(nview != null && nview.IsValid() && Envoy.Is(nview.GetZDO()));
		}

		/// <summary>
		/// Finds its day with its envoy
		/// </summary>
		/// <returns>Its day, or null for one that came with none</returns>
		private EnvoyLife EnvoyDay()
		{
			if (envoyDay == null && OfEnvoy())
			{
				envoyDay = GetComponent<EnvoyLife>();
			}
			return(envoyDay);
		}

		/// <summary>
		/// Checks whether it sits in a chair as one of a Dvergr envoy
		/// </summary>
		/// <returns>True when it does</returns>
		private bool SeatedWithEnvoy()
		{
			EnvoyLife day = EnvoyDay();
			return(day != null && day.Seated());
		}

		/// <summary>
		/// Checks whether a raid on the city its envoy visits has it alert, its weapon drawn
		/// </summary>
		/// <returns>True when one does</returns>
		private bool EnvoyInRaid()
		{
			EnvoyLife day = EnvoyDay();
			return(day != null && day.AlertInRaid());
		}

		/// <summary>
		/// Runs ahead of the AI for one of a Dvergr envoy, on its owner - drinking a healing mead when it's badly hurt,
		/// eating what it carries for its wounds, jumping where its path does, running out of a fire's flames and casting a
		/// mage's spells. One sitting in a chair gets up first (see EnvoyLife)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True to skip the AI's own update</returns>
		private bool UpdateEnvoyGuest(float dt)
		{
			if (!nview.IsOwner() || humanoid.IsDead() || ZombieState.IsRising(humanoid) || SeatedWithEnvoy())
			{
				return(false);
			}
			VikingMeads.DrinkIfHurt(humanoid, "by one of a Dvergr envoy");
			if (Time.time >= nextTravelerEat)
			{
				nextTravelerEat = Time.time + TravelerEatInterval;
				EatCarried("Eaten by Dvergr envoys");
			}
			if (UpdateHop() || (StartLinkJump() && UpdateHop()))
			{
				return(true);
			}
			return(UpdateFlames(dt) || UpdateMageSpells(ai.m_targetCreature));
		}
	}
}
