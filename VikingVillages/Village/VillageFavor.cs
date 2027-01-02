using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Whether a village or city welcomes a player - never while any of its vikings is angry (see BaseAI.IsAggravated),
	/// always in a village they started, in any other village or a city past the Plains once they've introduced themselves
	/// to MetTenths tenths of its vikings, its Dvergr included, rounded up, and in a Plains city, which has a Player House,
	/// only once they own it (see CityPlayerHouse). A player it doesn't welcome can only look in a city's own chests and
	/// its vikings' inventories (see ViewOnlyChests), can't close its doors and chests to the vikings (see
	/// VillageChestUse.Closable), rename it or its vikings, take its carts and boats (see VikingVehicles), have its
	/// vikings come to them, fight an enemy they point out or come to their help (see VillageLife.WontHelp), and can't
	/// build or take down anything in a city but what they build back (see CityBuilding). Only the player who started a
	/// village can disband it
	/// </summary>
	internal static class VillageFavor
	{
		/// <summary>
		/// On a started village's anchor, the ID of the player who started it
		/// </summary>
		public static readonly int FounderKey = "kriona.VikingVillages.villageFounder".GetStableHashCode();

		/// <summary>
		/// How many tenths of a village's vikings a player has to have introduced themselves to for it to welcome them
		/// </summary>
		internal const int MetTenths = 9;

		/// <summary>
		/// How long a village's answer is kept before it's worked out again, in seconds, since hover text and the
		/// placement ghost ask every frame
		/// </summary>
		private const float RecheckTime = 1f;

		/// <summary>
		/// A village's last answer for a player - when it was worked out, and why the village doesn't welcome them, or null
		/// when it does
		/// </summary>
		private class Verdict
		{
			public float At;
			public string Why;
		}

		/// <summary>
		/// The last answer of each village asked about each player, by the village's anchor's ZDO and the player's ID
		/// </summary>
		private static readonly Dictionary<(ZDOID, long), Verdict> verdicts = new Dictionary<(ZDOID, long), Verdict>();

		/// <summary>
		/// Why a village doesn't welcome a player, for the messages and hover text that say so
		/// </summary>
		internal const string AngryNote = "Some of the Vikings here are angry with you";
		internal const string DvergrAngryNote = "Some of the Vikings and Dvergr here are angry with you";
		internal const string HouseNote = "Buy the city's house from the Jarl to be welcome here";
		internal const string OwnedNote = "This city only welcomes the owner of its house";

		/// <summary>
		/// Notes on a started village's anchor the player who started it
		/// </summary>
		/// <param name="anchor">The anchor's ZDO, owned by this client</param>
		/// <param name="playerId">The player's ID</param>
		public static void NoteFounder(ZDO anchor, long playerId)
		{
			anchor.Set(FounderKey, playerId);
		}

		/// <summary>
		/// Checks whether a player started a village - the only one who may disband it
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="player">The player, or null</param>
		/// <returns>True when they did</returns>
		public static bool IsFounder(Village village, Player player)
		{
			return(village != null && player != null && village.IsFounded() && village.Zdo.GetLong(FounderKey, 0L) == player.GetPlayerID());
		}

		/// <summary>
		/// Checks whether a village welcomes the local player - any village does while there's no local player
		/// </summary>
		/// <param name="village">The village, or null for none, which welcomes everyone</param>
		/// <returns>True when it does</returns>
		public static bool LikesLocal(Village village)
		{
			return(WhyNotLocal(village) == null);
		}

		/// <summary>
		/// Says why a village doesn't welcome the local player (see WhyNot)
		/// </summary>
		/// <param name="village">The village, or null for none, which welcomes everyone</param>
		/// <returns>Why not, or null when it does welcome them or there's no local player</returns>
		public static string WhyNotLocal(Village village)
		{
			return(WhyNot(village, Player.m_localPlayer));
		}

		/// <summary>
		/// Says why a village doesn't welcome a player - any player, so a viking's owner can ask it for whoever emotes at
		/// the viking - worked out again once the last answer is RecheckTime old
		/// </summary>
		/// <param name="village">The village, or null for none, which welcomes everyone</param>
		/// <param name="player">The player, or null</param>
		/// <returns>Why not, or null when it does welcome them or there's no player</returns>
		public static string WhyNot(Village village, Player player)
		{
			if (village == null || village.Zdo == null || player == null)
			{
				return(null);
			}
			long playerId = player.GetPlayerID();
			(ZDOID, long) key = (village.Zdo.m_uid, playerId);
			if (!verdicts.TryGetValue(key, out Verdict verdict))
			{
				verdict = new Verdict { At = -1f };
				verdicts[key] = verdict;
			}
			if (verdict.At < 0f || Time.time - verdict.At >= RecheckTime)
			{
				verdict.At = Time.time;
				verdict.Why = WorkOut(village, playerId);
			}
			return(verdict.Why);
		}

		/// <summary>
		/// Finds the village a viking lives in - the one its ZDO notes
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>The village, or null when it has none or it isn't loaded</returns>
		public static Village HomeOf(Character viking)
		{
			ZNetView view = ((viking != null) ? viking.m_nview : null);
			if (view == null || !view.IsValid())
			{
				return(null);
			}
			Vector3 farm = view.GetZDO().GetVec3(Village.VillageKey, Vector3.zero);
			return((farm != Vector3.zero) ? Village.ForFarm(farm) : null);
		}

		/// <summary>
		/// Finds the village whose welcome decides whether a viking's inventory opens only to look at - the one it visits,
		/// for a traveler, a trader's party or a Dvergr envoy, or else the one it lives in
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>The village, or null when it has none or it isn't loaded</returns>
		public static Village HostOrHomeOf(Character viking)
		{
			if (Traveler.Is(viking))
			{
				return(Village.ForFarm(Traveler.HostOf(viking.m_nview.GetZDO())));
			}
			if (Envoy.Is(viking))
			{
				return(Village.ForFarm(Envoy.HostOf(viking.m_nview.GetZDO())));
			}
			return(HomeOf(viking));
		}

		/// <summary>
		/// Works out why a village doesn't welcome a player, from its vikings this client has (see
		/// VillageAcquaintances.Residents), its anchor and, for a city, its Player House
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="playerId">The player's ID</param>
		/// <returns>Why not, or null when it welcomes them</returns>
		private static string WorkOut(Village village, long playerId)
		{
			List<ZDO> residents = VillageAcquaintances.Residents(village);
			bool angry = residents.Exists((ZDO zdo) => zdo.GetBool(ZDOVars.s_aggravated));
			int met = residents.FindAll((ZDO zdo) => VikingSpeech.Knows(zdo, playerId)).Count;
			bool founder = (village.IsFounded() && playerId != 0L && village.Zdo.GetLong(FounderKey, 0L) == playerId);
			long owner = 0L;
			bool city = village.IsCity();
			bool dvergr = CityKind.BaseOf(village).HasDvergr;
			if (city && !dvergr && CityPlayerHouse.Find(village, out VillagePaths.House house))
			{
				owner = CityPlayerHouse.OwnerOf(village, house);
			}
			return(WhyNot(angry, city, dvergr, owner, founder, met, residents.Count, playerId));
		}

		/// <summary>
		/// Says why a village doesn't welcome a player - angry vikings first, then a Plains city's house, then the vikings
		/// they have yet to meet in any other city or a village they didn't start
		/// </summary>
		/// <param name="angry">Whether any of its vikings is angry</param>
		/// <param name="city">Whether it's a city</param>
		/// <param name="dvergr">Whether Dvergr live in that city too, which then has no Player House</param>
		/// <param name="houseOwner">The ID of the player who owns a city's Player House, or 0 while no one does</param>
		/// <param name="founder">Whether the player started the village</param>
		/// <param name="met">How many of its vikings the player has introduced themselves to</param>
		/// <param name="living">How many vikings live there</param>
		/// <param name="playerId">The player's ID</param>
		/// <returns>Why not, or null when it welcomes them</returns>
		internal static string WhyNot(bool angry, bool city, bool dvergr, long houseOwner, bool founder, int met, int living, long playerId)
		{
			if (angry)
			{
				return(dvergr ? DvergrAngryNote : AngryNote);
			}
			if (city && !dvergr)
			{
				if (houseOwner == playerId && playerId != 0L)
				{
					return(null);
				}
				return((houseOwner != 0L) ? OwnedNote : HouseNote);
			}
			if (founder)
			{
				return(null);
			}
			int unmet = MetNeeded(living) - met;
			if (unmet <= 0)
			{
				return(null);
			}
			return("Introduce yourself to " + unmet + " more of the " + (dvergr ? "Vikings and Dvergr" : "Vikings") + " here to be welcome");
		}

		/// <summary>
		/// Works out how many of a village's vikings a player has to have introduced themselves to - MetTenths tenths of
		/// them, rounded up
		/// </summary>
		/// <param name="living">How many vikings live there</param>
		/// <returns>How many</returns>
		internal static int MetNeeded(int living)
		{
			return((Mathf.Max(0, living) * MetTenths + 9) / 10);
		}

		/// <summary>
		/// Tells the local player why a village doesn't welcome them, as they try something it doesn't let them do
		/// </summary>
		/// <param name="why">Why not</param>
		public static void Refuse(string why)
		{
			Player player = Player.m_localPlayer;
			if (player != null && why != null)
			{
				player.Message(MessageHud.MessageType.Center, why);
			}
		}

		/// <summary>
		/// Forgets every village's answer, as the world is left or the mod turned off
		/// </summary>
		public static void Forget()
		{
			verdicts.Clear();
		}
	}
}
