using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Notes this game asking for one of the cities' ground markers to be destroyed, with where it was asked from (see
	/// CityGroundAudit)
	/// </summary>
	[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.DestroyZDO))]
	public static class CityGroundDestroyPatch
	{
		/// <summary>
		/// Notes the ZDO before it's put on the list to destroy
		/// </summary>
		/// <param name="zdo">The ZDO</param>
		private static void Prefix(ZDO zdo)
		{
			CityGroundAudit.Destroying(zdo);
		}
	}

	/// <summary>
	/// Notes whose game asked for the objects being taken out of the world, while they are (see CityGroundAudit)
	/// </summary>
	[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.RPC_DestroyZDO))]
	public static class CityGroundDestroyRpcPatch
	{
		/// <summary>
		/// Notes the peer that sent the list
		/// </summary>
		/// <param name="sender">The peer</param>
		private static void Prefix(long sender)
		{
			CityGroundAudit.From = sender;
		}

		/// <summary>
		/// Forgets the peer once the list is done, even when taking one out threw
		/// </summary>
		private static void Finalizer()
		{
			CityGroundAudit.From = 0L;
		}
	}

	/// <summary>
	/// Notes one of the cities' ground markers being taken out of the world (see CityGroundAudit)
	/// </summary>
	[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.HandleDestroyedZDO))]
	public static class CityGroundRemovedPatch
	{
		/// <summary>
		/// Notes the ZDO while it's still in the world
		/// </summary>
		/// <param name="__instance">The game's objects</param>
		/// <param name="uid">The ZDO's ID</param>
		private static void Prefix(ZDOMan __instance, ZDOID uid)
		{
			CityGroundAudit.Removing(__instance.GetZDO(uid));
		}
	}

	/// <summary>
	/// Notes one of the cities' ground markers being moved out of its zone (see CityGroundAudit)
	/// </summary>
	[HarmonyPatch(typeof(ZDO), nameof(ZDO.InternalSetPosition))]
	public static class CityGroundMovedPatch
	{
		/// <summary>
		/// Notes the move before it's made, while the ZDO still has its old position
		/// </summary>
		/// <param name="__instance">The ZDO</param>
		/// <param name="pos">Where it's moved to</param>
		private static void Prefix(ZDO __instance, Vector3 pos)
		{
			if (__instance.m_prefab == CityGround.PrefabHash)
			{
				CityGroundAudit.Moving(__instance, pos);
			}
		}
	}
}
