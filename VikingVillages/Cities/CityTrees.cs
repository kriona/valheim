using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Looks after the trees and bushes inside a city's walls - a valkyrie's claws, swoop and spin leave them whole (see
	/// CityTreePatch, CityLogPatch and CitySmallTreePatch), and a living Viking fighting hand to hand avoids cutting them
	/// (see VillageLife.TurnFromTrees, VillageLife.UpdateTreeStep and VillageLife.SpinCuts), though a swing of theirs that
	/// lands on one cuts it as a player's does
	/// </summary>
	internal static class CityTrees
	{
		/// <summary>
		/// The thickest a trunk is taken to be from its middle, in meters, since a leaning one's bounds are wider than it is
		/// </summary>
		private const float ThicknessMost = 1f;

		/// <summary>
		/// Checks whether a hit on a tree, log, stump or bush leaves it whole - a valkyrie's on one inside a loaded city's
		/// walls. Asked on the client the hit comes from, which runs the attacker. A valkyrie is the attacker on every hit
		/// of hers, her feathers' and those her rider has her make included
		/// </summary>
		/// <param name="target">The tree, log, stump or bush hit</param>
		/// <param name="hit">The hit</param>
		/// <returns>True when it takes no damage</returns>
		public static bool Spares(Component target, HitData hit)
		{
			if (target == null || hit == null)
			{
				return(false);
			}
			Character attacker = hit.GetAttacker();
			if (attacker == null || !ValkyrieLink.IsValkyrie(attacker) || CityBounds.CityAround(target.transform.position) == null)
			{
				return(false);
			}
			TestLog.Count("City trees and bushes spared from valkyries' hits", Utils.GetPrefabName(target.gameObject));
			return(true);
		}

		/// <summary>
		/// Checks whether something the game breaks as a Destructible is a small tree, stump or bush, rather than a rock,
		/// a creature's nest or anything else - the game marks small trees and stumps as trees, but not bushes
		/// </summary>
		/// <param name="type">What the game takes it for</param>
		/// <param name="name">Its prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool IsTreeOrBush(DestructibleType type, string name)
		{
			return(type == DestructibleType.Tree || VillagePaths.IsBush(name));
		}

		/// <summary>
		/// Checks whether a living viking has to mind the trees and bushes around it as it swings a weapon - inside a loaded
		/// city's walls, with any weapon but one that only hurts tamed animals
		/// </summary>
		/// <param name="weapon">The weapon, or null</param>
		/// <param name="position">Where the viking stands</param>
		/// <returns>True when it does</returns>
		public static bool Minds(ItemDrop.ItemData weapon, Vector3 position)
		{
			return(weapon != null && !weapon.m_shared.m_tamedOnly && CityBounds.CityAround(position) != null);
		}

		/// <summary>
		/// Works out how bad a weapon's blow landing on something is for the city's trees and bushes (see
		/// CityTreeRules.Harm). A small tree or stump counts as a bush does
		/// </summary>
		/// <param name="weapon">The weapon</param>
		/// <param name="met">What it lands on</param>
		/// <returns>How bad it is, 0 when it's no tree or bush or the weapon can't cut it</returns>
		public static int Harm(ItemDrop.ItemData weapon, GameObject met)
		{
			if (met.TryGetComponent(out TreeBase tree))
			{
				return(CityTreeRules.Harm((Cuts(weapon, tree.m_damageModifiers, tree.m_minToolTier, true) ? 1 : 0), 0));
			}
			if (!met.TryGetComponent(out Destructible bush) || !IsTreeOrBush(bush.m_destructibleType, Utils.GetPrefabName(met)))
			{
				return(0);
			}
			return(CityTreeRules.Harm(0, (Cuts(weapon, bush.m_damages, bush.m_minToolTier, false) ? 1 : 0)));
		}

		/// <summary>
		/// Checks whether a weapon's blow would cut a tree or bush, through its resistances and by how hard an axe it
		/// takes, the way the game works it out (see TreeBase.RPC_Damage and Destructible.RPC_Damage)
		/// </summary>
		/// <param name="weapon">The weapon</param>
		/// <param name="resistances">The tree's or bush's resistances</param>
		/// <param name="toolTier">The lowest tool tier that cuts it</param>
		/// <param name="grown">Whether it's a grown tree, which the game lets any weapon at its lowest tier cut</param>
		/// <returns>True when it would</returns>
		private static bool Cuts(ItemDrop.ItemData weapon, HitData.DamageModifiers resistances, int toolTier, bool grown)
		{
			HitData hit = new HitData();
			hit.m_damage = weapon.GetDamage();
			hit.m_toolTier = (short)weapon.m_shared.m_toolTier;
			hit.m_itemWorldLevel = (byte)weapon.m_worldLevel;
			hit.ApplyResistance(resistances, out HitData.DamageModifier _);
			return(hit.GetTotalDamage() > 0f && hit.CheckToolTier(toolTier, grown));
		}

		/// <summary>
		/// Measures how far a tree's trunk or a bush's stem reaches from its middle
		/// </summary>
		/// <param name="tree">The tree or bush</param>
		/// <returns>The distance, in meters, ThicknessMost at most</returns>
		public static float Thickness(GameObject tree)
		{
			Collider trunk = tree.GetComponentInChildren<Collider>();
			if (trunk == null)
			{
				return(0f);
			}
			Vector3 extents = trunk.bounds.extents;
			return(Mathf.Min(extents.x, extents.z, ThicknessMost));
		}
	}
}
