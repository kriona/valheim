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

		private const string LabelColor = "#7A7A7A";
		private const string WorldColor = "#D8D8D8";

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
		/// on a server, then when it was last played when that's known - each line led by its label in a darker gray,
		/// with the names kept from being read as tags
		/// </summary>
		/// <remarks>
		/// A server's world is left out, as dedicated servers mostly keep the name they're given by default, "Dedicated"
		/// </remarks>
		/// <param name="login">The login</param>
		/// <param name="now">The time now, in UTC</param>
		/// <returns>The card's text</returns>
		public static string Card(Login login, DateTime now)
		{
			string text = Label(PlayerLabel) + Plain(login.CharacterName) + "\n<size=" + DetailSize + ">";
			if (login.IsLocal)
			{
				text += Label(WorldLabel) + "<color=" + WorldColor + ">" + Plain(WorldShown(login)) + "</color>";
			}
			else
			{
				text += Label(ServerLabel) + "<color=" + WorldColor + ">" + Plain(login.ServerName) + "</color>";
			}
			if (login.LastPlayed != DateTime.MinValue)
			{
				text += "\n" + Label(LastPlayedLabel) + "<color=" + WorldColor + ">" + Ago(login.LastPlayed, now) + "</color>";
			}
			return(text + "</size>");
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
		private static string WorldShown(Login login)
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
		/// Wraps a name so the text shows any tags in it as they're written
		/// </summary>
		/// <param name="name">The name, or null</param>
		/// <returns>The name inside noparse tags, or empty for no name</returns>
		internal static string Plain(string name)
		{
			if (string.IsNullOrEmpty(name))
			{
				return("");
			}
			return("<noparse>" + name + "</noparse>");
		}
	}
}
