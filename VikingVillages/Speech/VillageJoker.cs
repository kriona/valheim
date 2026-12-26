using System;
using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The one viking in each village who tells the others bad puns when it starts a talk with them (see Talk) - picked
	/// at random from the village's vikings this client runs, by the client that runs the village, never an Elsa or an
	/// Anna, and noted on the viking's ZDO so it stays the joker through world loads, renames and trips away, with the
	/// village noting it has one. The village picks another once its joker dies or joins another village. The puns are
	/// in DIALOG.md too
	/// </summary>
	internal static class VillageJoker
	{
		/// <summary>
		/// On a viking, whether it's its village's joker, and on a village's generator, whether it has one
		/// </summary>
		private static readonly int JokerKey = "kriona.VikingVillages.joker".GetStableHashCode();
		private static readonly int HasJokerKey = "kriona.VikingVillages.villageHasJoker".GetStableHashCode();

		/// <summary>
		/// The routed RPC that tells the client running a village its joker is gone, with where its farm stands
		/// </summary>
		private const string GoneRpc = Plugin.PluginGuid + ".JokerGone";

		/// <summary>
		/// The first names of the vikings never picked as a village's joker
		/// </summary>
		private static readonly string[] NeverJokers = { "Elsa", "Anna" };

		/// <summary>
		/// How likely a talk the joker starts is one of its puns, and how often the villages are looked at for one with
		/// no joker, in seconds
		/// </summary>
		internal const float JokeChance = 0.5f;
		private const float CheckInterval = 5f;

		/// <summary>
		/// When the villages are next looked at, in Time.time seconds
		/// </summary>
		private static float nextCheck;

		/// <summary>
		/// The puns, a line each in turn between the joker and the one it talks to, "{name}" being the one spoken to
		/// </summary>
		internal static readonly string[][] Talks =
		{
			new[] { "Why don't skeletons fight in the Black Forest, {name}?", "Why?", "They haven't got the guts.", "I walked right into that." },
			new[] { "I tried to catch some fog this morning, {name}.", "And?", "Mist.", "Go to bed." },
			new[] { "What's a draugr's least favorite room, {name}?", "Go on.", "The living room.", "...I'll allow it." },
			new[] { "What do you call a boar that's been to the Ashlands, {name}?", "What?", "Bacon.", "Now I'm hungry and annoyed." },
			new[] { "Why do seekers make terrible friends, {name}?", "Why?", "They're always bugging you.", "So are you." },
			new[] { "What did the wolf say when it stubbed its toe, {name}?", "What?", "Owwwooo.", "Never do that again." },
			new[] { "Why is Moder never stressed, {name}?", "Why?", "She just chills.", "Ice joke. Terrible, but ice." },
			new[] { "What do you call a Dvergr who's lost their lantern, {name}?", "What?", "Mist-placed.", "Don't let the Dvergr hear that." },
			new[] { "How do Vikings send secret messages, {name}?", "How?", "Norse code.", "That's the worst one yet." },
			new[] { "Why did copper and tin get married, {name}?", "Why?", "They made the perfect alloy.", "Ally. I get it. I wish I didn't." },
			new[] { "Why was the torch so sad, {name}?", "Why?", "It was feeling put out.", "Go put yourself out." },
			new[] { "Why did someone climb onto the roof of the mead hall, {name}?", "Why?", "Heard the drinks were on the house.", "Get down from there." },
			new[] { "Why did the smith get thrown out of the forge, {name}?", "Why?", "Kept making forge-ries.", "Get out of my sight." },
			new[] { "Why can't you trust a Viking with a map, {name}?", "Why?", "They always head Norse.", "Not even close." },
			new[] { "Time flies like an arrow. Fruit flies like a banana.", "...like a banana?", "Yeah. A fruit fly loves a banana.", "Ugh. I'm going to need more mead." }
		};

		/// <summary>
		/// Registers the RPC with a world's routed RPC
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<Vector3>(GoneRpc, OnGone);
		}

		/// <summary>
		/// Checks whether a viking is its village's joker
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>True when it is</returns>
		public static bool IsJoker(Character viking)
		{
			return(viking != null && viking.m_nview != null && viking.m_nview.IsValid() && viking.m_nview.GetZDO().GetBool(JokerKey));
		}

		/// <summary>
		/// Picks a pun for a talk a viking starts, JokeChance of the time when it's its village's joker, never the one it
		/// told last when there are others (see LineMemory)
		/// </summary>
		/// <param name="leader">The viking starting the talk</param>
		/// <returns>The pun's lines, or null for a talk about anything else</returns>
		public static string[] Talk(Character leader)
		{
			if (!IsJoker(leader) || UnityEngine.Random.value >= JokeChance)
			{
				return(null);
			}
			return(LineMemory.ChooseFor(leader, Talks, VikingSpeech.FirstLine));
		}

		/// <summary>
		/// Has each village this client runs with no joker pick one - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			foreach (Village village in Village.Loaded())
			{
				if (village.Zdo != null && village.Zdo.IsOwner() && !village.Zdo.GetBool(HasJokerKey))
				{
					Pick(village);
				}
			}
		}

		/// <summary>
		/// Picks a village's joker at random from its living vikings this client runs that could be one (see CanJoke),
		/// never a PC or NPC Dvergr
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		private static void Pick(Village village)
		{
			List<Character> candidates = village.Vikings().FindAll((Character viking) => viking != null && !viking.IsDead() && viking.m_nview != null && viking.m_nview.IsValid() && viking.m_nview.IsOwner() && !VillageDvergrSpeech.Is(viking) && CanJoke(VikingNames.CallName(VikingNames.Get(viking))));
			if (candidates.Count == 0)
			{
				return;
			}
			Character joker = candidates[UnityEngine.Random.Range(0, candidates.Count)];
			joker.m_nview.GetZDO().Set(JokerKey, true);
			village.Zdo.Set(HasJokerKey, true);
			Plugin.Log.LogInfo(VikingNames.Get(joker) + " is the village at " + Coords.Of(village.Farm) + "'s joker");
		}

		/// <summary>
		/// Checks whether a viking with a first name could be its village's joker - anyone but an Elsa or an Anna
		/// </summary>
		/// <param name="firstName">The viking's first name</param>
		/// <returns>True when it could</returns>
		internal static bool CanJoke(string firstName)
		{
			return(!Array.Exists(NeverJokers, (string never) => string.Equals(never, firstName, StringComparison.OrdinalIgnoreCase)));
		}

		/// <summary>
		/// Tells the client running a dying joker's village it needs another, as the joker dies on its owner
		/// </summary>
		/// <param name="viking">The dying creature</param>
		public static void OnVikingDeath(Character viking)
		{
			if (ZRoutedRpc.instance == null || !IsJoker(viking) || !viking.m_nview.IsOwner() || !VillageRespawn.FarmOf(viking, out Vector3 farm))
			{
				return;
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, GoneRpc, farm);
		}

		/// <summary>
		/// Tells the client running a village it needs another joker when a viking that died out of the world was its joker
		/// </summary>
		/// <param name="farm">Where the village's farm stands</param>
		/// <param name="values">The dead viking's values (see VillageDeparted.Decode)</param>
		public static void OnDeathAway(Vector3 farm, VillageDeparted.VikingValues values)
		{
			// A bool is kept as an int
			if (values.Ints.Exists((KeyValuePair<int, int> entry) => entry.Key == JokerKey && entry.Value != 0))
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, GoneRpc, farm);
			}
		}

		/// <summary>
		/// Has a joker joining another village stop being one, telling the client running the village it came from that
		/// it needs another
		/// </summary>
		/// <param name="viking">The viking's ZDO, owned by this client</param>
		/// <param name="from">Where the farm of the village it came from stands, or zero for none</param>
		public static void Joining(ZDO viking, Vector3 from)
		{
			if (!viking.GetBool(JokerKey))
			{
				return;
			}
			viking.Set(JokerKey, false);
			if (from != Vector3.zero && ZRoutedRpc.instance != null)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, GoneRpc, from);
			}
		}

		/// <summary>
		/// Notes a village's joker is gone when this client owns its generator - or, on the server, when no one does,
		/// taking it over to note it - so it picks another
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="farm">Where the village's farm stands</param>
		private static void OnGone(long sender, Vector3 farm)
		{
			ZDO generator = VillageRespawn.FindGenerator(farm);
			if (generator == null)
			{
				return;
			}
			if (!generator.IsOwner())
			{
				if (!ZNet.instance.IsServer() || generator.HasOwner())
				{
					return;
				}
				generator.SetOwner(ZDOMan.GetSessionID());
			}
			generator.Set(HasJokerKey, false);
		}
	}
}
