using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// What a viking's core does as it sits down, of any kind of viking Viking Villages has
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// Has a viking lying in bed, or sitting on a chair, a bench, a boat's seat or the floor, sheathe its weapon and
		/// shield, wherever it is - the way a player sitting down puts theirs away (see Player.AttachStart) - drawing them
		/// again once it's up, if there's danger. A rider keeps them in the saddle, which isn't a seat here, since it
		/// shoots from there, and a viking on a boat stands up before it shoots (see DefendBoat)
		/// </summary>
		/// <param name="sheathes">Whether it sheathes them, false until set</param>
		partial void SeatSheathes(ref bool sheathes)
		{
			sheathes = VikingPoses.SettledDown(humanoid, out bool _);
		}
	}
}
