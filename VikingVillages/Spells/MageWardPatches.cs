using HarmonyLib;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Has a mage's shield hold as much as a player's of its Blood Magic skill
	/// </summary>
	/// <remarks>
	/// The game reads the skill a spell's effect goes by from Character.GetSkills, which only a player has, so any other
	/// caster's shield holds the least it can
	/// </remarks>
	[HarmonyPatch(typeof(Character), nameof(Character.Damage))]
	public static class MageWardSkillPatch
	{
		/// <summary>
		/// Gives the hit that carries the shield the mage's skill, on the client that casts it
		/// </summary>
		/// <param name="hit">The hit</param>
		private static void Prefix(HitData hit)
		{
			if (hit != null && hit.m_skillLevel <= 0f && MageWards.IsWard(hit) && hit.GetAttacker().TryGetComponent(out VikingCore core))
			{
				hit.m_skillLevel = UnityEngine.Mathf.Max(0f, core.SkillLevel(Skills.SkillType.BloodMagic));
			}
		}
	}
}
