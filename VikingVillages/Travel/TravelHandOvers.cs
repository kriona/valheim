using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the vikings of a group the server hands to another player's game (see VillageTravel) from being lost when
	/// that player leaves before all of them are in the world, and from coming back twice
	/// </summary>
	/// <remarks>
	/// The server keeps a copy of each group it hands over and takes a viking off it once the player's game confirms it
	/// came in. A new viking's ZDO waits for its turn to be sent while an RPC goes out at once, so a game confirms a
	/// viking only once its ZDO was sent, and the two arrive in that order. When the player leaves, the server looks for
	/// those still on the copy in the world, in case one's ZDO arrived but its confirmation didn't, and the rest go back
	/// on the road. The server's own session needs none of this, since what it holds is saved with the world
	/// </remarks>
	internal static class TravelHandOvers
	{
		/// <summary>
		/// The routed RPC that tells the server which vikings of a group handed over have come in
		/// </summary>
		private const string ArrivedRpc = Plugin.PluginGuid + ".TravelArrived";

		/// <summary>
		/// On the server, the copies of the groups handed over, the earliest first, and the last one's number - 0 is a
		/// group handed to the server's own session, which has no copy
		/// </summary>
		private static readonly List<TravelHandOver> copies = new List<TravelHandOver>();
		private static long lastNumber;

		/// <summary>
		/// A viking brought in on this client, for the server to be told of - the number it was handed over with, its GUID,
		/// the ZDO it's kept in now, its own or for one waiting for a bed its village's, whether that's its own, and the
		/// ZDO's revision once it held the viking
		/// </summary>
		private struct Arrival
		{
			public long Number;
			public string Id;
			public ZDOID Zdo;
			public bool Own;
			public uint Revision;
		}

		/// <summary>
		/// On a client, the vikings brought in whose ZDOs the server hasn't been sent yet
		/// </summary>
		private static readonly List<Arrival> unsent = new List<Arrival>();

		/// <summary>
		/// Registers the RPC with a world's routed RPC, starting the world with nothing handed over
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<long, ZPackage>(ArrivedRpc, OnArrived);
			// A viking that came in would be brought back later if this were dropped while the mod is turned off
			SwitchRpcs.Keep(ArrivedRpc);
			copies.Clear();
			unsent.Clear();
		}

		/// <summary>
		/// Keeps a copy on the server of a group about to be handed over
		/// </summary>
		/// <param name="entry">The group</param>
		/// <param name="peer">The session of the player it goes to</param>
		/// <returns>The hand-over's number, or 0 when it goes to the server's own session</returns>
		public static long Keep(TravelEntry entry, long peer)
		{
			if (peer == ZDOMan.GetSessionID())
			{
				return(0L);
			}
			lastNumber++;
			copies.Add(new TravelHandOver(lastNumber, peer, TravelEntry.Decode(entry.Encode()), entry.Vikings.ConvertAll(VikingIdentity.OfSnapshot)));
			return(lastNumber);
		}

		/// <summary>
		/// Takes a group handed back off the server's copy, leaving in it only the vikings the copy still had, so none is
		/// taken back twice
		/// </summary>
		/// <param name="sender">The player who handed it back</param>
		/// <param name="number">The hand-over's number, or 0 from the server's own session</param>
		/// <param name="entry">The group handed back, changed</param>
		public static void TakeBack(long sender, long number, TravelEntry entry)
		{
			if (number == 0L)
			{
				return;
			}
			TravelHandOver copy = copies.Find((TravelHandOver other) => other.Number == number && other.Peer == sender);
			if (copy == null)
			{
				entry.Vikings.Clear();
				return;
			}
			List<byte[]> handedBack = entry.Vikings;
			entry.Vikings = copy.TakeBack(handedBack.ConvertAll(VikingIdentity.OfSnapshot)).ConvertAll((int index) => handedBack[index]);
			ForgetEmpty();
		}

		/// <summary>
		/// Checks on the server whether a player with vikings still to bring in has left
		/// </summary>
		/// <returns>True when one has</returns>
		public static bool AnyLeft()
		{
			return(copies.Exists(Left));
		}

		/// <summary>
		/// Takes the copies held for players who left, to go back on the road - call Settle first, so only the vikings
		/// still owed are in them
		/// </summary>
		/// <returns>The groups</returns>
		public static List<TravelEntry> TakeLeft()
		{
			List<TravelEntry> left = copies.FindAll(Left).ConvertAll((TravelHandOver copy) => copy.Entry);
			copies.RemoveAll(Left);
			return(left);
		}

		/// <summary>
		/// Checks whether the player a group was handed to has left the server
		/// </summary>
		/// <param name="copy">The server's copy of the group</param>
		/// <returns>True when they have</returns>
		private static bool Left(TravelHandOver copy)
		{
			return(ZNet.instance.GetPeer(copy.Peer) == null);
		}

		/// <summary>
		/// Lists the groups handed over, each with the vikings still owed
		/// </summary>
		/// <returns>The groups</returns>
		public static List<TravelEntry> Owed()
		{
			return(copies.ConvertAll((TravelHandOver copy) => copy.Entry));
		}

		/// <summary>
		/// Takes the vikings that came in without being confirmed yet off the server's copies - those in the world, those
		/// waiting for a bed at the village they were going to, and those that went out again since. It looks through all
		/// of the world's ZDOs once, and only while there are copies
		/// </summary>
		/// <param name="kept">The groups the server keeps on the road or holds itself</param>
		public static void Settle(List<TravelEntry> kept)
		{
			if (copies.Count == 0)
			{
				return;
			}
			HashSet<string> elsewhere = InWorld();
			foreach (TravelEntry entry in kept)
			{
				elsewhere.UnionWith(entry.Vikings.ConvertAll(VikingIdentity.OfSnapshot));
			}
			foreach (TravelHandOver copy in copies)
			{
				ZDO village = (copy.Entry.Returning ? VillageRespawn.FindGenerator(copy.Entry.Destination) : null);
				if (village != null)
				{
					elsewhere.UnionWith(VillageDeparted.ReturningIds(village));
				}
			}
			TravelHandOver.Settle(copies, elsewhere);
			ForgetEmpty();
		}

		/// <summary>
		/// Lists the GUIDs of the PC and NPC vikings in the world (see VikingsAmong)
		/// </summary>
		/// <returns>The GUIDs</returns>
		private static HashSet<string> InWorld()
		{
			return(new HashSet<string>(VikingsAmong(ZDOMan.instance.m_objectsByID.Values).ConvertAll(VikingIdentity.Get)));
		}

		/// <summary>
		/// Finds the PC and NPC vikings among some ZDOs, leaving out those being taken out of the world this moment, a
		/// Dvergr envoy's and the stand-ins for vikings out trading, which carry the GUIDs of the vikings they stand in
		/// for (see QuestVisits)
		/// </summary>
		/// <param name="zdos">The ZDOs</param>
		/// <returns>The vikings' ZDOs</returns>
		internal static List<ZDO> VikingsAmong(IEnumerable<ZDO> zdos)
		{
			List<ZDO> found = new List<ZDO>();
			HashSet<ZDOID> going = new HashSet<ZDOID>(ZDOMan.instance.m_destroySendList);
			foreach (ZDO zdo in zdos)
			{
				if (VikingCore.IsPlayerLikePrefab(zdo.GetPrefab()) && !going.Contains(zdo.m_uid) && !QuestVisits.Is(zdo) && !Envoy.Is(zdo))
				{
					found.Add(zdo);
				}
			}
			return(found);
		}

		/// <summary>
		/// Lists the GUIDs of a quest's vikings handed to another player's game that haven't come into the world yet
		/// </summary>
		/// <param name="questId">The quest's ID</param>
		/// <returns>The GUIDs</returns>
		internal static List<string> OwedOnQuest(string questId)
		{
			List<string> owed = new List<string>();
			foreach (TravelHandOver copy in copies)
			{
				if (copy.Entry.QuestId == questId)
				{
					owed.AddRange(copy.Entry.Vikings.ConvertAll(VikingIdentity.OfSnapshot));
				}
			}
			return(owed);
		}

		/// <summary>
		/// Forgets the copies with no viking still owed
		/// </summary>
		private static void ForgetEmpty()
		{
			copies.RemoveAll((TravelHandOver copy) => copy.Entry.Vikings.Count == 0);
		}

		/// <summary>
		/// Takes the vikings a player's game brought in off the server's copy of their group
		/// </summary>
		/// <param name="sender">The player</param>
		/// <param name="number">The hand-over's number</param>
		/// <param name="pkg">The vikings' GUIDs</param>
		private static void OnArrived(long sender, long number, ZPackage pkg)
		{
			TravelHandOver copy = copies.Find((TravelHandOver other) => other.Number == number && other.Peer == sender);
			if (copy == null)
			{
				return;
			}
			List<string> arrived = new List<string>();
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				arrived.Add(pkg.ReadString());
			}
			copy.Strike(arrived);
			ForgetEmpty();
		}

		/// <summary>
		/// Notes the vikings of a group this client just brought in, for the server to be told of once their ZDOs were
		/// sent - at once for one with no ZDO, like one that died on its quest, whose death is told by RPC
		/// </summary>
		/// <param name="entry">The group</param>
		/// <param name="before">The vikings it had before</param>
		/// <param name="brought">The ZDOs of the vikings that came in</param>
		public static void NoteArrived(TravelEntry entry, List<byte[]> before, List<ZDO> brought)
		{
			if (entry.HandOver == 0L)
			{
				return;
			}
			foreach (byte[] snapshot in before)
			{
				if (entry.Vikings.Contains(snapshot))
				{
					continue;
				}
				string id = VikingIdentity.OfSnapshot(snapshot);
				ZDO zdo = brought.Find((ZDO other) => VikingIdentity.Get(other) == id);
				unsent.Add(new Arrival { Number = entry.HandOver, Id = id, Zdo = ((zdo != null) ? zdo.m_uid : ZDOID.None), Own = true, Revision = ((zdo != null) ? zdo.DataRevision : 0) });
			}
			Update();
		}

		/// <summary>
		/// Notes the vikings of a group this client just added to those waiting for a bed at their village, for the server
		/// to be told of once the village's ZDO was sent
		/// </summary>
		/// <param name="entry">The group</param>
		/// <param name="village">The village's ZDO</param>
		public static void NoteReturning(TravelEntry entry, ZDO village)
		{
			if (entry.HandOver == 0L)
			{
				return;
			}
			foreach (byte[] snapshot in entry.Vikings)
			{
				unsent.Add(new Arrival { Number = entry.HandOver, Id = VikingIdentity.OfSnapshot(snapshot), Zdo = village.m_uid, Own = false, Revision = village.DataRevision });
			}
		}

		/// <summary>
		/// Tells the server of the vikings brought in on this client whose ZDOs it has been sent - call it every update
		/// </summary>
		public static void Update()
		{
			if (unsent.Count == 0)
			{
				return;
			}
			Dictionary<long, List<string>> sent = new Dictionary<long, List<string>>();
			for (int i = 0; i < unsent.Count; i++)
			{
				if (!Sent(unsent[i]))
				{
					continue;
				}
				if (!sent.TryGetValue(unsent[i].Number, out List<string> ids))
				{
					ids = new List<string>();
					sent[unsent[i].Number] = ids;
				}
				ids.Add(unsent[i].Id);
				unsent.RemoveAt(i);
				i--;
			}
			foreach (KeyValuePair<long, List<string>> group in sent)
			{
				ZPackage pkg = new ZPackage();
				pkg.Write(group.Value.Count);
				foreach (string id in group.Value)
				{
					pkg.Write(id);
				}
				ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), ArrivedRpc, group.Key, pkg);
			}
		}

		/// <summary>
		/// Checks whether the server has been sent the ZDO a viking brought in is kept in - or needn't be, as the ZDO is
		/// gone, so the viking came in and died or left again, or the viking's own has another owner, which only the
		/// server gives it
		/// </summary>
		/// <param name="arrival">The viking</param>
		/// <returns>True when it has</returns>
		private static bool Sent(Arrival arrival)
		{
			ZDO zdo = (arrival.Zdo.IsNone() ? null : ZDOMan.instance.GetZDO(arrival.Zdo));
			if (zdo == null || (arrival.Own && !zdo.IsOwner()))
			{
				return(true);
			}
			// A client's only peer is the server
			return(ZDOMan.instance.m_peers.Exists((ZDOMan.ZDOPeer peer) => peer.m_zdos.TryGetValue(arrival.Zdo, out ZDOMan.ZDOPeer.PeerZDOInfo info) && info.m_dataRevision >= arrival.Revision));
		}
	}
}
