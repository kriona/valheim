using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Talk;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Has a valkyrie say something, shown over her head in a speech bubble on every client nearby (see SpeechBubbles) -
	/// the same bubbles Viking Villages' vikings speak in
	/// </summary>
	internal static class ValkyrieSpeech
	{
		/// <summary>
		/// How long her lines show and how far off they're seen - an answer, a quick word, and a call that has to be seen
		/// </summary>
		public const float TalkTime = 6f;
		public const float TalkCull = 20f;
		public const float QuickTime = 3f;
		public const float CallTime = 8f;
		public const float CallCull = 40f;

		/// <summary>
		/// The routed RPC a line is said with, to every client, with her ZDO, the line, how long it shows and how far off
		/// it's seen
		/// </summary>
		private const string SayRpc = Plugin.PluginGuid + ".Say";

		/// <summary>
		/// Until when each valkyrie's line that has to be seen shows, in Time.time seconds, so nothing else she says
		/// covers it (see SayFirst)
		/// </summary>
		private static readonly Dictionary<Character, float> heldUntil = new Dictionary<Character, float>();

		/// <summary>
		/// Listens for her lines in a world, once its routed RPC is up
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance?.Register<ZDOID, string, float, float>(SayRpc, OnSay);
			heldUntil.Clear();
		}

		/// <summary>
		/// Has a valkyrie say something, over her head on every client nearby, unless a line that has to be seen still
		/// shows
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="text">What she says</param>
		/// <param name="time">How long it shows, in seconds</param>
		/// <param name="cull">How far away it can be seen, in meters</param>
		public static void Say(Character valkyrie, string text, float time, float cull)
		{
			if (ZRoutedRpc.instance == null || valkyrie == null || string.IsNullOrEmpty(text))
			{
				return;
			}
			if (heldUntil.TryGetValue(valkyrie, out float until) && Time.time < until)
			{
				return;
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, SayRpc, valkyrie.GetZDOID(), text, time, cull);
		}

		/// <summary>
		/// Has a valkyrie say a line that has to be seen - a call - over her head on every client nearby, holding off
		/// anything else she'd say over it until it has shown
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="text">What she says</param>
		/// <param name="time">How long it shows, in seconds</param>
		/// <param name="cull">How far away it can be seen, in meters</param>
		public static void SayFirst(Character valkyrie, string text, float time, float cull)
		{
			if (valkyrie == null || string.IsNullOrEmpty(text))
			{
				return;
			}
			if (heldUntil.Count > 64)
			{
				heldUntil.Clear();
			}
			heldUntil.Remove(valkyrie);
			Say(valkyrie, text, time, cull);
			heldUntil[valkyrie] = Time.time + time;
		}

		/// <summary>
		/// Shows what a valkyrie says, when this client has her loaded and the mod is on
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="id">Her ZDO</param>
		/// <param name="text">What she says</param>
		/// <param name="time">How long it shows, in seconds</param>
		/// <param name="cull">How far away it can be seen, in meters</param>
		private static void OnSay(long sender, ZDOID id, string text, float time, float cull)
		{
			if (!ModSwitch.IsOn)
			{
				return;
			}
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(id) : null);
			Character valkyrie = ((found != null) ? found.GetComponent<Character>() : null);
			if (valkyrie != null)
			{
				SpeechBubbles.Show(valkyrie, text, time, cull);
			}
		}
	}
}
