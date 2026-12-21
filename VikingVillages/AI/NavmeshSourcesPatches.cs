using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Counts each rebuild of a ground collision mesh, which the game changes in place as the ground is dug or raised,
	/// so a navmesh tile built from it again tells the ground changed (see NavmeshSources)
	/// </summary>
	[HarmonyPatch(typeof(Heightmap), nameof(Heightmap.RebuildCollisionMesh))]
	public static class HeightmapCollisionPatch
	{
		/// <summary>
		/// Counts the rebuild of the heightmap's collision mesh
		/// </summary>
		/// <param name="__instance">The heightmap</param>
		private static void Postfix(Heightmap __instance)
		{
			NavmeshSources.GroundChanged(__instance.m_collisionMesh);
		}
	}
}
