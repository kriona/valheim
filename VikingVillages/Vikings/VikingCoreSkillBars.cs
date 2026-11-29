using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// The skill a viking last trained, noted in its ZDO for every client's skill bars (see VikingSkillBars)
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// Notes the skill the viking trained, its level now and when, in its ZDO, on the client that owns it
		/// </summary>
		/// <param name="skill">The skill</param>
		/// <param name="raised">Its own level now, with how far it has come toward the next</param>
		partial void OnSkillTrained(Skills.SkillType skill, float raised)
		{
			VikingSkillBars.Note(nview.GetZDO(), skill, raised);
		}
	}
}
