using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// One of a Dvergr envoy's rogues and mages talking to a player near it - greeting them as they come up, chatting now
	/// and then and saying goodbye as they walk off, with the envoy's lines and as often as the game's own Dvergr do (see
	/// NpcTalk). Its Dvergr vikings greet players themselves (see DvergrLife)
	/// </summary>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// How near a player has to be for it to notice them, and for it to greet them, and how far off they have to get
		/// for it to say goodbye, in meters - the game's Dvergr's own reaches
		/// </summary>
		private const float ChatReach = 15f;
		private const float ChatGreetReach = 10f;

		/// <summary>
		/// How often it looks for a player, how often it chats to one, and the least time between two of the envoy
		/// speaking up, in seconds
		/// </summary>
		private const float ChatLook = 1f;
		private const float ChatInterval = 10f;
		private const float ChatGap = 1.5f;

		/// <summary>
		/// When one of any envoy last spoke up, in Time.time seconds
		/// </summary>
		private static float lastChat = float.NegativeInfinity;

		/// <summary>
		/// The player it noticed last, whether it has greeted them, when it next looks for one, and when it next chats, in
		/// Time.time seconds
		/// </summary>
		private Player chatWith;
		private bool chatGreeted;
		private float nextChatLook;
		private float nextChat = -1f;

		/// <summary>
		/// Greets, chats to or says goodbye to the player nearest it, on its owner - while it isn't talking with someone
		/// already
		/// </summary>
		private void UpdateChat()
		{
			if (!VikingCore.IsVillageDvergr(character) || talk != null || Time.time < nextChatLook)
			{
				return;
			}
			nextChatLook = Time.time + ChatLook;
			if (nextChat < 0f)
			{
				nextChat = Time.time + Random.Range(ChatInterval / 5f, ChatInterval);
			}
			if (Time.time - lastChat < ChatGap)
			{
				return;
			}
			bool ambassador = IsAmbassador();
			if (chatGreeted && (chatWith == null || chatWith.IsDead() || Vector3.Distance(chatWith.transform.position, transform.position) > ChatReach))
			{
				bool left = (chatWith != null && !chatWith.IsDead());
				chatGreeted = false;
				chatWith = null;
				if (left)
				{
					Chat((ambassador ? EnvoySpeech.AmbassadorGoodbyes : EnvoySpeech.DvergrGoodbyes), true);
				}
				return;
			}
			Player near = Player.GetClosestPlayer(transform.position, ChatReach);
			if (near == null || !ai.CanSeeTarget(near))
			{
				return;
			}
			if (near != chatWith)
			{
				chatWith = near;
				chatGreeted = false;
			}
			if (!chatGreeted && Vector3.Distance(near.transform.position, transform.position) < ChatGreetReach)
			{
				chatGreeted = true;
				Chat((ambassador ? EnvoySpeech.AmbassadorGreets : EnvoySpeech.DvergrGreets), true);
				return;
			}
			if (Time.time >= nextChat)
			{
				nextChat = Time.time + ChatInterval;
				Chat((ambassador ? EnvoySpeech.AmbassadorIdleTalk : EnvoySpeech.DvergrIdleTalk), false);
			}
		}

		/// <summary>
		/// Says one of some lines that fits the village it visits, waving when it's a greeting or a goodbye and it isn't
		/// sitting
		/// </summary>
		/// <param name="lines">The lines, as the Mistlands' Dvergr say them (see Own)</param>
		/// <param name="waves">Whether it waves</param>
		private void Chat(string[] lines, bool waves)
		{
			bool city = (village != null && village.IsCity());
			Dictionary<string, string> values = WithJarl(EnvoySpeech.Values("", ((village != null) ? VillageNames.Get(village) ?? "" : ""), "", "", FromAshlands()));
			string line = EnvoySpeech.Pick(CityLines.All(Own(lines), city), values);
			if (line == null)
			{
				return;
			}
			lastChat = Time.time;
			Say(line, VikingSpeech.TalkTime);
			if (waves && !seated)
			{
				Wave();
			}
		}

		/// <summary>
		/// Has it say a line over its head, as one of the Dvergr with words of the envoy's (see
		/// VillageDvergrSpeech.SayLine)
		/// </summary>
		/// <param name="line">The line, filled in, or null for none</param>
		/// <param name="time">How long it shows, in seconds</param>
		private void Say(string line, float time)
		{
			VillageDvergrSpeech.SayLine(character, line, time, VikingSpeech.TalkCull);
		}
	}
}
