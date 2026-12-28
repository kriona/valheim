using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How a viking fighting hand to hand inside a city keeps from cutting its trees and bushes (see CityTrees.Minds) -
	/// turning its swing aside while it still lands on the enemy, and otherwise stepping around the enemy first, for
	/// CityTreeRules.StepMost seconds at most. With no better way, or fighting for its life (see FightsForLife), it swings
	/// and the tree or bush takes the blow
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near a spot around its enemy the viking has to get, in meters
		/// </summary>
		private const float TreeStepReach = 0.4f;

		/// <summary>
		/// The spot the viking is stepping to, how bad a swing from there is for the trees and bushes (see
		/// CityTreeRules.Harm), when it swings from wherever it has got to, or 0 while it isn't stepping, and when it may
		/// step around an enemy again and next looks at what its swing would cut, in Time.time seconds
		/// </summary>
		private Vector3 treeStepSpot;
		private int treeStepHarm;
		private float treeStepUntil;
		private float nextTreeStep;
		private float nextTreeLook;

		/// <summary>
		/// What's found around an enemy, and the trees and bushes among it
		/// </summary>
		private static readonly Collider[] treeHits = new Collider[128];
		private static readonly List<GameObject> treesNear = new List<GameObject>();

		/// <summary>
		/// Turns a swing that would cut a city's trees or bushes to the way that's least bad for them (see
		/// CityTreeRules.Harm) while hitting as many enemies, the viking's own among them - turned the least it takes
		/// </summary>
		/// <param name="attack">The swing</param>
		/// <param name="weapon">The weapon it's made with</param>
		/// <param name="start">Where it starts from</param>
		/// <param name="target">The viking's enemy</param>
		/// <param name="direction">The way it swings, changed here when a turned one is better</param>
		/// <returns>How bad the swing still is for them, 0 when it cuts none</returns>
		private int TurnFromTrees(Attack attack, ItemDrop.ItemData weapon, Vector3 start, Character target, ref Vector3 direction)
		{
			int enemies = TrySwing(attack, start, direction, target, null, out Collider _);
			int least = SwingHarm(weapon);
			if (least == 0)
			{
				return(0);
			}
			foreach (Vector3 tried in SwingRules.WeakSpotTries(direction, direction, 90f))
			{
				if (TrySwing(attack, start, tried, target, null, out Collider part) < enemies || part == null)
				{
					continue;
				}
				int harm = SwingHarm(weapon);
				if (harm < least)
				{
					least = harm;
					direction = tried;
				}
				if (least == 0)
				{
					break;
				}
			}
			return(least);
		}

		/// <summary>
		/// Works out how bad the swing last tried (see TrySwing) is for the trees and bushes it met
		/// </summary>
		/// <param name="weapon">The weapon</param>
		/// <returns>How bad it is, 0 when it cuts none</returns>
		private static int SwingHarm(ItemDrop.ItemData weapon)
		{
			int harm = 0;
			foreach (GameObject met in swingMet)
			{
				if (met != null)
				{
					harm += CityTrees.Harm(weapon, met);
				}
			}
			return(harm);
		}

		/// <summary>
		/// Has a viking within reach of its enemy, whose every swing at it would cut a city's tree or bush, step around the
		/// enemy to a spot where it would cut less
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy</param>
		/// <returns>True while it steps, so the AI's own update is skipped</returns>
		private bool UpdateTreeStep(float dt, Character target)
		{
			if (treeStepUntil > 0f && Time.time >= treeStepUntil)
			{
				EndTreeStep();
			}
			bool stepping = (treeStepUntil > 0f);
			ItemDrop.ItemData weapon = humanoid.GetCurrentWeapon();
			if ((!stepping && Time.time < Mathf.Max(nextTreeStep, nextTreeLook)) || target == null || target.IsDead() || target.IsFlying() || viking == null || weapon == null || FightsForLife(target))
			{
				return(false);
			}
			Attack attack = weapon.m_shared.m_attack;
			float distance = Vector3.Distance(target.transform.position, transform.position) - target.GetRadius();
			// Holding its swing to block or roll, it's left to face what it blocks
			if (distance > viking.SwingReach() || !Sweeps(attack) || humanoid.InAttack() || viking.HoldsSwing(target))
			{
				return(false);
			}
			if (Time.time >= nextTreeLook)
			{
				nextTreeLook = Time.time + CityTreeRules.LookInterval;
				int harm = LeastHarm(attack, weapon, target);
				if (harm == 0 || (stepping && harm <= treeStepHarm))
				{
					if (stepping)
					{
						EndTreeStep();
					}
					return(false);
				}
				if (!stepping)
				{
					if (!FindTreeStep(attack, weapon, target, harm))
					{
						nextTreeStep = Time.time + CityTreeRules.StepRest;
						return(false);
					}
					treeStepUntil = Time.time + CityTreeRules.StepMost;
					TestLog.Count("Fights", "steps around an enemy to spare a city's " + ((harm >= CityTreeRules.TreeHarm) ? "tree" : "bush"));
				}
			}
			mover = "stepping around " + target.GetHoverName() + " to spare a tree or bush";
			if (Go(dt, treeStepSpot, TreeStepReach, true))
			{
				moveFailed = false;
				EndTreeStep();
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Ends the viking's step around an enemy, so it fights on from where it is for CityTreeRules.StepRest seconds at
		/// least
		/// </summary>
		private void EndTreeStep()
		{
			treeStepUntil = 0f;
			nextTreeStep = Time.time + CityTreeRules.StepRest;
		}

		/// <summary>
		/// Checks whether an attack is a swing along an arc, rather than a shot or a blow all around a point
		/// </summary>
		/// <param name="attack">The attack</param>
		/// <returns>True when it is</returns>
		private static bool Sweeps(Attack attack)
		{
			return(attack.m_attackType == Attack.AttackType.Horizontal || attack.m_attackType == Attack.AttackType.Vertical);
		}

		/// <summary>
		/// Checks whether the power attack of the weapon the viking holds swings all the way around it, like an atgeir's
		/// spin, and would cut one of a city's trees or bushes, which no turn keeps it off - never while it fights for its
		/// life (see FightsForLife)
		/// </summary>
		/// <param name="target">The enemy it attacks</param>
		/// <returns>True when it would</returns>
		public bool SpinCuts(Character target)
		{
			if (FightsForLife(target))
			{
				return(false);
			}
			ItemDrop.ItemData weapon = humanoid.GetCurrentWeapon();
			Attack spin = weapon?.m_shared.m_secondaryAttack;
			if (spin == null || !Sweeps(spin) || !PowerAttackRules.Wide(spin.m_attackAngle) || !CityTrees.Minds(weapon, transform.position))
			{
				return(false);
			}
			FindTreesNear(transform.position + Vector3.up * spin.m_attackHeight, weapon, spin.m_attackRange);
			return(treesNear.Count > 0);
		}

		/// <summary>
		/// Finds the trees and bushes a weapon cuts around a point, into treesNear
		/// </summary>
		/// <param name="center">The point</param>
		/// <param name="weapon">The weapon</param>
		/// <param name="reach">How far from it to look, in meters</param>
		private static void FindTreesNear(Vector3 center, ItemDrop.ItemData weapon, float reach)
		{
			treesNear.Clear();
			int count = Physics.OverlapSphereNonAlloc(center, reach, treeHits, Attack.m_attackMask, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < count; i++)
			{
				GameObject met = Projectile.FindHitObject(treeHits[i]);
				if (met != null && !treesNear.Contains(met) && CityTrees.Harm(weapon, met) > 0)
				{
					treesNear.Add(met);
				}
			}
		}

		/// <summary>
		/// Works out how bad a swing at an enemy from where the viking stands is for the city's trees and bushes, turned
		/// the best way (see TurnFromTrees), and finds those around them into treesNear
		/// </summary>
		/// <param name="attack">The weapon's attack</param>
		/// <param name="weapon">The weapon</param>
		/// <param name="target">The enemy</param>
		/// <returns>How bad it is, 0 when it cuts none or the viking isn't inside a city's walls</returns>
		private int LeastHarm(Attack attack, ItemDrop.ItemData weapon, Character target)
		{
			if (!CityTrees.Minds(weapon, transform.position))
			{
				return(0);
			}
			FindTreesNear(target.transform.position, weapon, Vector3.Distance(target.transform.position, transform.position) + attack.m_attackRange);
			Vector3 direction = target.transform.position - transform.position;
			direction.y = 0f;
			if (treesNear.Count == 0 || direction.sqrMagnitude < 0.0001f)
			{
				return(0);
			}
			direction = direction.normalized;
			Vector3 start = transform.position + Vector3.up * attack.m_attackHeight + transform.right * attack.m_attackOffset;
			return(TurnFromTrees(attack, weapon, start, target, ref direction));
		}

		/// <summary>
		/// Finds the spot around an enemy a swing at it is least bad from for the trees and bushes in treesNear (see
		/// CityTreeRules.Spots), the nearest of those as good, on ground the viking can walk to - into treeStepSpot and
		/// treeStepHarm
		/// </summary>
		/// <param name="attack">The weapon's attack</param>
		/// <param name="weapon">The weapon</param>
		/// <param name="target">The enemy</param>
		/// <param name="harm">How bad a swing from where the viking stands is</param>
		/// <returns>False when none is better than where it stands</returns>
		private bool FindTreeStep(Attack attack, ItemDrop.ItemData weapon, Character target, int harm)
		{
			if (Pathfinding.instance == null)
			{
				return(false);
			}
			Vector3 enemy = target.transform.position;
			float halfArc = ((attack.m_attackType == Attack.AttackType.Horizontal) ? attack.m_attackAngle / 2f : 0f);
			treeStepHarm = harm;
			foreach (Vector3 tried in CityTreeRules.Spots(transform.position, enemy))
			{
				if (!Pathfinding.instance.FindValidPoint(out Vector3 ground, tried, TreeStepReach, ai.m_pathAgentType))
				{
					continue;
				}
				int there = 0;
				foreach (GameObject tree in treesNear)
				{
					if (CityTreeRules.Meets(ground, enemy, tree.transform.position, CityTrees.Thickness(tree) + attack.m_attackRayWidth, attack.m_attackRange, halfArc))
					{
						there += CityTrees.Harm(weapon, tree);
					}
				}
				if (there < treeStepHarm && ai.HavePath(ground))
				{
					treeStepSpot = ground;
					treeStepHarm = there;
				}
				if (treeStepHarm == 0)
				{
					break;
				}
			}
			return(treeStepHarm < harm);
		}
	}
}
