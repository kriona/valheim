using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What the Dvergr of the Deep North say in place of the other Dvergr's lines. A set of lines or talks with none here
	/// falls back to the Ashlands' (see AshlandsDvergrSpeech), so they can be written a set at a time
	/// </summary>
	/// <remarks>
	/// What PC and NPC Dvergr say as villagers goes in the North lines of VillageDvergrSpeech instead. Every line here is
	/// listed in the mod's DIALOG.md, which changes along with them
	/// </remarks>
	internal static class DeepNorthDvergrSpeech
	{
		/// <summary>
		/// The Deep North's lines, by the Mistlands' lines they take the place of
		/// </summary>
		internal static readonly Dictionary<string[], string[]> Lines = new Dictionary<string[], string[]>();

		/// <summary>
		/// The Deep North's talks, by the Mistlands' talks they take the place of
		/// </summary>
		internal static readonly Dictionary<string[][], string[][]> Talks = new Dictionary<string[][], string[][]>();
	}
}
