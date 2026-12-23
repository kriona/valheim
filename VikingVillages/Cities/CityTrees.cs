using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Leaves the trees and bushes inside a city's walls standing when a living Viking or a valkyrie hits them - swings,
	/// power attacks, arrows and spells all land on whatever stands in their way, in training and fights alike, and an
	/// axe's, or a valkyrie's claws, swoop or spin, would fell a tree (see CityTreePatch, CityLogPatch and
	/// CitySmallTreePatch). Players and monsters can still cut them
	/// </summary>
	internal static class CityTrees
	{
		/// <summary>
		/// Checks whether a hit on a tree, log, stump or bush leaves it whole - a living Viking's or a valkyrie's on one
		/// inside a loaded city's walls. Asked on the client the hit comes from, which runs the attacker. A valkyrie is
		/// the attacker on every hit of hers, her feathers' and those her rider has her make included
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
			if (attacker == null || (!VikingCore.IsLivingViking(attacker) && !ValkyrieLink.IsValkyrie(attacker)) || CityBounds.CityAround(target.transform.position) == null)
			{
				return(false);
			}
			TestLog.Count("City trees and bushes spared from Vikings' and valkyries' hits", Utils.GetPrefabName(target.gameObject));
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
	}
}
