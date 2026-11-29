using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Has a viking near a portal say something as someone comes through it - a player stepping through on this client,
	/// once they're out the other side, or a group of vikings brought out of it here (see VillageTravel.OnEmerge) -
	/// whatever the portal's cooldown, which it starts again (see PortalRemarks). Never one who came through
	/// </summary>
	internal static class PortalArrivals
	{
		/// <summary>
		/// Someone coming through a portal - where its far end is, who came through, the player when it's a player, and
		/// when they're out and the vikings near it have seen them, in Time.time seconds, or -1 until they're out
		/// </summary>
		private class Arrival
		{
			public Vector3 Portal;
			public readonly HashSet<ZDOID> Who = new HashSet<ZDOID>();
			public Player Player;
			public float Since;
			public float SeenAt = -1f;
		}

		/// <summary>
		/// How long after someone is out of a portal a viking near it says something, in seconds, so the vikings near it
		/// have loaded for a player who came from far away, and how long a player is waited for before they're given up
		/// on
		/// </summary>
		private const float SeenDelay = 1.5f;
		private const float GiveUp = 30f;

		/// <summary>
		/// How near the far end of the portal a player has to be to be out of it, how near it a viking has to be to say
		/// something, and how near it the portal noted as talked about can be, in meters
		/// </summary>
		private const float OutReach = 8f;
		private const float SpeakReach = 20f;
		private const float PortalReach = 5f;

		/// <summary>
		/// Those coming through portals on this client
		/// </summary>
		private static readonly List<Arrival> arrivals = new List<Arrival>();

		/// <summary>
		/// Notes a player of this client stepping through a portal, for a viking near its far end to say something once
		/// they're out
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="portal">Where the portal at the far end stands</param>
		public static void ExpectPlayer(Player player, Vector3 portal)
		{
			Arrival arrival = new Arrival { Portal = portal, Player = player, Since = Time.time };
			arrival.Who.Add(player.GetZDOID());
			arrivals.Add(arrival);
		}

		/// <summary>
		/// Notes a group of vikings brought out of a portal on this client, for a viking near it to say something
		/// </summary>
		/// <param name="portal">Where they came out</param>
		/// <param name="vikings">Their ZDOs</param>
		public static void ExpectVikings(Vector3 portal, IEnumerable<ZDOID> vikings)
		{
			Arrival arrival = new Arrival { Portal = portal, Since = Time.time, SeenAt = Time.time + SeenDelay };
			arrival.Who.UnionWith(vikings);
			arrivals.Add(arrival);
		}

		/// <summary>
		/// Has a viking near each portal someone came through say something, once they're out and SeenDelay has passed -
		/// call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (arrivals.Count == 0)
			{
				return;
			}
			if (ZNet.instance == null || !ServerCheck.Active)
			{
				arrivals.Clear();
				return;
			}
			float now = Time.time;
			for (int i = arrivals.Count - 1; i >= 0; i--)
			{
				Arrival arrival = arrivals[i];
				if (arrival.SeenAt < 0f)
				{
					if (arrival.Player == null || now - arrival.Since > GiveUp)
					{
						arrivals.RemoveAt(i);
					}
					else if (!arrival.Player.IsTeleporting() && Vector3.Distance(arrival.Player.transform.position, arrival.Portal) <= OutReach)
					{
						arrival.SeenAt = now + SeenDelay;
					}
					continue;
				}
				if (now >= arrival.SeenAt)
				{
					arrivals.RemoveAt(i);
					Greet(arrival);
				}
			}
		}

		/// <summary>
		/// Has the viking nearest the far end of a portal, among those who'd say something (see PortalRemarks.CanRemark)
		/// and didn't come through, say something about who did - and notes the portal as talked about
		/// </summary>
		/// <param name="arrival">Who came through</param>
		private static void Greet(Arrival arrival)
		{
			List<Character> near = new List<Character>();
			Character.GetCharactersInRange(arrival.Portal, SpeakReach, near);
			Character speaker = null;
			float nearest = float.MaxValue;
			foreach (Character viking in near)
			{
				if (arrival.Who.Contains(viking.GetZDOID()) || !PortalRemarks.CanRemark(viking))
				{
					continue;
				}
				float distance = Vector3.Distance(viking.transform.position, arrival.Portal);
				if (distance < nearest)
				{
					speaker = viking;
					nearest = distance;
				}
			}
			if (speaker == null)
			{
				return;
			}
			string player = ((arrival.Player != null && VikingSpeech.Knows(speaker, arrival.Player.GetPlayerID())) ? arrival.Player.GetPlayerName() : "");
			// The line is picked for the viking saying it, so it doesn't say the same as last time (see LineMemory)
			Character before = VikingSpeech.Speaker;
			VikingSpeech.Speaker = speaker;
			try
			{
				VikingSpeech.Say(speaker, PortalSpeech.Arrival(arrival.Player == null, player, Random.value), VikingSpeech.CallTime, VikingSpeech.CallCull);
			}
			finally
			{
				VikingSpeech.Speaker = before;
			}
			PortalRemarks.Remarked(arrival.Portal, PortalReach);
		}
	}
}
