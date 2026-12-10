using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// What a viking's core does for a handshake, of any kind of viking Viking Villages has
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// Has a viking shaking hands, or taken over to on command, sheathe its weapon and shield, wherever it is (see
		/// HandshakePose and ForcedShake)
		/// </summary>
		/// <param name="sheathes">Whether it sheathes them, false until set</param>
		partial void HandshakeSheathes(ref bool sheathes)
		{
			sheathes = (HandshakePose.Involves(humanoid) || ForcedShake.Has(humanoid));
		}
	}
}
