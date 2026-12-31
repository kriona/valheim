namespace Subtitles
{
	/// <summary>
	/// What a subtitle is about, which sets its color, whether it's shown and which lines make way for it - numbered
	/// like the game's ClosedCaptions.CaptionType. Bosses share the enemies' settings, but keep their lines longest
	/// </summary>
	public enum SubtitleKind
	{
		General = 0,
		Wildlife = 1,
		Enemy = 2,
		Boss = 3
	}
}
