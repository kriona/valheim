using System;
using System.Globalization;
using RecentLogins.Logins;

namespace RecentLogins.Menu
{
	/// <summary>
	/// The text on a login's card: the character, with the world or the server beneath, then when it was last played
	/// </summary>
	internal static class LoginText
	{
		public const string Title = "Recent Logins";

		/// <summary>
		/// Header of the popup asking whether to remove a login from the list
		/// </summary>
		public const string RemoveHeader = "Remove Login";

		public const string PlayerLabel = "Player: ";
		public const string WorldLabel = "World: ";
		public const string ServerLabel = "Server: ";
		public const string LastPlayedLabel = "Last played: ";

		/// <summary>
		/// What the line under when a login was last played says when its character was in Kriona Dev Tools' dev mode, and
		/// when they had natural spawning off, in parentheses and split by a comma when it says both (see DevMode)
		/// </summary>
		public const string DevModeLine = "Dev Mode";
		public const string NoSpawnLine = "No Spawn";

		/// <summary>
		/// Name of the game's server icon in the cards' sprite asset (see ServerIcon), and the tag that shows it before a
		/// server's name, tinted the name's color
		/// </summary>
		public const string ServerIconName = "server";
		public const string ServerIconTag = "<sprite name=\"" + ServerIconName + "\" tint=1> ";

		private const string LabelColor = "#7A7A7A";
		private const string WorldColor = "#D8D8D8";
		private const string DevModeColor = "#FFE033";

		/// <summary>
		/// Size of the lines beneath the character's
		/// </summary>
		private const string DetailSize = "80%";

		/// <summary>
		/// Format of a last played time more than a month ago, e.g. "Mar 4, 2026"
		/// </summary>
		private const string DateFormat = "MMM d, yyyy";

		/// <summary>
		/// The card's rich text - the character, then the world for one of the player's own or the server's name for one
		/// on a server, then when it was last played when that's known - each line led by its label in a darker gray and
		/// its value in bold, with the names kept from being read as tags - and a line in yellow under them all with
		/// DevModeLine when the character was in Kriona Dev Tools' dev mode and NoSpawnLine when they had natural spawning
		/// off, while they can still use Kriona Dev Tools. A server's name is led by the game's server icon when the card's
		/// text has it
		/// </summary>
		/// <remarks>
		/// A server's world is left out, as dedicated servers mostly keep the name they're given by default, "Dedicated"
		/// </remarks>
		/// <param name="login">The login</param>
		/// <param name="now">The time now, in UTC</param>
		/// <param name="serverIcon">Whether the card's text has the server icon (see ServerIcon)</param>
		/// <param name="devAllowed">Whether the character can use Kriona Dev Tools (see DevTools)</param>
		/// <returns>The card's text</returns>
		public static string Card(Login login, DateTime now, bool serverIcon, bool devAllowed = true)
		{
			string text = Label(PlayerLabel) + "<b>" + Plain(login.CharacterName) + "</b>\n<size=" + DetailSize + ">";
			if (login.IsLocal)
			{
				text += Label(WorldLabel) + Detail(Plain(WorldShown(login)));
			}
			else
			{
				text += Label(ServerLabel) + Detail((serverIcon ? ServerIconTag : "") + Plain(login.ServerName));
			}
			if (login.LastPlayed != DateTime.MinValue)
			{
				text += "\n" + Label(LastPlayedLabel) + Detail(Ago(login.LastPlayed, now));
			}
			if (devAllowed && (login.DevMode || login.NoSpawn))
			{
				string modes = (login.DevMode ? DevModeLine : "") + ((login.DevMode && login.NoSpawn) ? ", " : "") + (login.NoSpawn ? NoSpawnLine : "");
				text += "\n<color=" + DevModeColor + "><b>(" + modes + ")</b></color>";
			}
			return(text + "</size>");
		}

		/// <summary>
		/// Puts a value on a line beneath the character's in bold, in the lighter gray that sets it apart from its label
		/// </summary>
		/// <param name="value">The value's rich text</param>
		/// <returns>The value's rich text, bold and colored</returns>
		private static string Detail(string value)
		{
			return("<color=" + WorldColor + "><b>" + value + "</b></color>");
		}

		/// <summary>
		/// The question asking whether to remove a login from the list - the character, then the world for one of the
		/// player's own or the server's name for one on a server, with the names kept from being read as tags
		/// </summary>
		/// <param name="login">The login</param>
		/// <returns>The question's rich text</returns>
		public static string RemoveQuestion(Login login)
		{
			string place = (login.IsLocal ? " in " + Plain(WorldShown(login)) : " on " + Plain(login.ServerName));
			return("Remove " + Plain(login.CharacterName) + place + " from " + Title + "?");
		}

		/// <summary>
		/// The name shown for a world of the player's own - its name, or its file when it has none
		/// </summary>
		/// <param name="login">The login</param>
		/// <returns>The world's name</returns>
		internal static string WorldShown(Login login)
		{
			return(string.IsNullOrEmpty(login.WorldName) ? login.WorldFile : login.WorldName);
		}

		/// <summary>
		/// How long ago a time was - "just now", minutes, hours, "yesterday" or days, and the date once it's more than
		/// a month ago
		/// </summary>
		/// <param name="time">The time, in UTC</param>
		/// <param name="now">The time now, in UTC</param>
		/// <returns>The time in words</returns>
		internal static string Ago(DateTime time, DateTime now)
		{
			TimeSpan since = now - time;
			if (since.TotalMinutes < 1)
			{
				return("just now");
			}
			else if (since.TotalHours < 1)
			{
				return(Count((int)since.TotalMinutes, "minute") + " ago");
			}
			else if (since.TotalDays < 1)
			{
				return(Count((int)since.TotalHours, "hour") + " ago");
			}
			else if (since.TotalDays < 2)
			{
				return("yesterday");
			}
			else if (since.TotalDays < 31)
			{
				return(Count((int)since.TotalDays, "day") + " ago");
			}
			return(DateTime.SpecifyKind(time, DateTimeKind.Utc).ToLocalTime().ToString(DateFormat, CultureInfo.InvariantCulture));
		}

		/// <summary>
		/// A number with its unit, plural when it isn't one
		/// </summary>
		/// <param name="number">The number</param>
		/// <param name="unit">The unit, singular</param>
		/// <returns>The number and unit, e.g. "1 hour" or "5 hours"</returns>
		private static string Count(int number, string unit)
		{
			return(number + " " + unit + (number == 1 ? "" : "s"));
		}

		/// <summary>
		/// Colors a line's label in the darker gray that sets it apart from the name after it
		/// </summary>
		/// <param name="label">The label</param>
		/// <returns>The label's rich text</returns>
		private static string Label(string label)
		{
			return("<color=" + LabelColor + ">" + label + "</color>");
		}

		/// <summary>
		/// Wraps a name so the text shows any tags in it as they're written, with its tabs and line breaks as spaces so it
		/// keeps to its line
		/// </summary>
		/// <param name="name">The name, or null</param>
		/// <returns>The name inside noparse tags, or empty for no name</returns>
		internal static string Plain(string name)
		{
			if (string.IsNullOrEmpty(name))
			{
				return("");
			}
			return("<noparse>" + name.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ') + "</noparse>");
		}
	}
}
