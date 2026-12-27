using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Dvergr Ambassador, a PC Dvergr mage, kept on the city from one envoy to the next - their name, their look,
	/// the kind of mage they are and the players who know them - so the same Ambassador comes back each visit, still
	/// knowing the players they met. Once the Ambassador dies, it's all forgotten, and the next envoy brings a new one no
	/// one knows (see EVENTS.md)
	/// </summary>
	/// <remarks>
	/// The city's ZDO is only written on the client that owns it, so a player meeting the Ambassador and the Ambassador's
	/// death are sent to every client by routed RPC, and the one that owns the city notes them
	/// </remarks>
	internal static class EnvoyAmbassador
	{
		/// <summary>
		/// On one of an envoy to a city, whether it's the city's Ambassador
		/// </summary>
		public static readonly int MarkKey = "kriona.VikingVillages.ambassador".GetStableHashCode();

		/// <summary>
		/// On a city's farm's generator, the Ambassador's name, whether they're a man or a woman (see PCDvergr.Key), their
		/// kind of mage (see PCDvergrMage.Key), and the players they know - their count, then each player's ID, the one
		/// they met longest ago first (see KnownPlayers)
		/// </summary>
		public static readonly int NameKey = "kriona.VikingVillages.ambassadorName".GetStableHashCode();
		public static readonly int LookKey = "kriona.VikingVillages.ambassadorLook".GetStableHashCode();
		public static readonly int KindKey = "kriona.VikingVillages.ambassadorKind".GetStableHashCode();
		public static readonly int KnownKey = "kriona.VikingVillages.ambassadorKnown".GetStableHashCode();

		/// <summary>
		/// On a city's farm's generator, the script the last visit's talks in the Jarl's house followed (see
		/// EnvoyCouncilSpeech.Scripts), kept whoever the Ambassador is
		/// </summary>
		public static readonly int ScriptKey = "kriona.VikingVillages.ambassadorScript".GetStableHashCode();

		/// <summary>
		/// The routed RPCs that tell the client owning a city that a player met its Ambassador, with the city's farm and the
		/// player's ID, and that its Ambassador died, with the city's farm
		/// </summary>
		private const string KnownRpc = Plugin.PluginGuid + ".AmbassadorKnown";
		private const string LostRpc = Plugin.PluginGuid + ".AmbassadorLost";

		/// <summary>
		/// Registers the RPCs with a world's routed RPC
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<Vector3, long>(KnownRpc, OnKnown);
			ZRoutedRpc.instance.Register<Vector3>(LostRpc, OnLost);
		}

		/// <summary>
		/// Checks whether one of an envoy is a city's Ambassador - the mage keeping with the Jarl
		/// </summary>
		/// <param name="zdo">Its ZDO, or null</param>
		/// <returns>True when it is</returns>
		public static bool Is(ZDO zdo)
		{
			return(zdo != null && zdo.GetBool(MarkKey));
		}

		/// <summary>
		/// Works out the kind of mage a city's Ambassador is - the one kept on the city, or one picked when none is
		/// </summary>
		/// <param name="kept">The kind kept on the city, or PCDvergrMage.None</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The kind</returns>
		internal static int KindOf(int kept, float roll)
		{
			return((kept >= PCDvergrMage.Fire && kept <= PCDvergrMage.Support) ? kept : PCDvergrMage.Pick(roll));
		}

		/// <summary>
		/// Gets the kind of mage the Ambassador a city's envoy brings is, on the client that owns the city - the one they
		/// were last time, or one picked and kept on the city for the visits after
		/// </summary>
		/// <param name="city">The city, owned by this client</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The kind</returns>
		public static int Kind(Village city, float roll)
		{
			int kept = city.Zdo.GetInt(KindKey, PCDvergrMage.None);
			int kind = KindOf(kept, roll);
			if (kind != kept && city.IsOwner())
			{
				city.Zdo.Set(KindKey, kind);
			}
			return(kind);
		}

		/// <summary>
		/// Marks a city's Ambassador, just sent, and gives them the name and the look kept on the city and the players who
		/// know them, on the client that owns the city and the Ambassador - or keeps the name and look they came with (see
		/// PCDvergr.MakeIfNew) on the city for the visits after, when it has none - and the script its talks with the Jarl
		/// follow, a different one from the last visit's, kept on the city for the next (see EnvoyCouncilSpeech.PickScript)
		/// </summary>
		/// <param name="city">The city, owned by this client</param>
		/// <param name="ambassador">The Ambassador's ZDO, owned by this client</param>
		public static void Dress(Village city, ZDO ambassador)
		{
			ambassador.Set(MarkKey, true);
			string name = city.Zdo.GetString(NameKey);
			if (name.Length > 0)
			{
				ambassador.Set(PCDvergr.Key, city.Zdo.GetInt(LookKey, ambassador.GetInt(PCDvergr.Key, 0)));
				VikingNames.Preset(ambassador, name);
			}
			else if (city.IsOwner())
			{
				VikingNames.ReadRaw(ambassador, out name, out string _);
				city.Zdo.Set(NameKey, name);
				city.Zdo.Set(LookKey, ambassador.GetInt(PCDvergr.Key, 0));
			}
			byte[] known = city.Zdo.GetByteArray(KnownKey);
			if (known != null)
			{
				ambassador.Set(VikingName.KnownKey, known);
			}
			int script = EnvoyCouncilSpeech.PickScript(city.Zdo.GetInt(ScriptKey, -1), Random.value);
			ambassador.Set(EnvoyLife.CouncilScriptKey, script);
			if (city.IsOwner())
			{
				city.Zdo.Set(ScriptKey, script);
			}
		}

		/// <summary>
		/// Notes on a city that a player met its Ambassador, through the client that owns the city
		/// </summary>
		/// <param name="city">The city, or null</param>
		/// <param name="playerId">The player's ID</param>
		public static void NoteKnown(Village city, long playerId)
		{
			if (city != null && ZRoutedRpc.instance != null)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, KnownRpc, city.Farm, playerId);
			}
		}

		/// <summary>
		/// Forgets a city's Ambassador as they die, through the client that owns the city, so the next envoy brings a new
		/// one
		/// </summary>
		/// <param name="farm">The city's farm</param>
		public static void Forget(Vector3 farm)
		{
			if (ZRoutedRpc.instance != null)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, LostRpc, farm);
			}
		}

		/// <summary>
		/// Notes on a city this client owns that a player met its Ambassador, forgetting the one met longest ago once the
		/// Ambassador knows DvergrNames.KnownMax
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="farm">The city's farm</param>
		/// <param name="playerId">The player's ID</param>
		private static void OnKnown(long sender, Vector3 farm, long playerId)
		{
			Village city = Village.ForFarm(farm);
			if (city == null || city.Zdo == null || !city.IsOwner() || city.Zdo.GetString(NameKey).Length == 0)
			{
				return;
			}
			List<long> known = KnownPlayers.Read(city.Zdo.GetByteArray(KnownKey));
			if (DvergrNames.AddKnown(known, playerId, DvergrNames.KnownMax))
			{
				city.Zdo.Set(KnownKey, KnownPlayers.Write(known));
			}
		}

		/// <summary>
		/// Forgets the Ambassador of a city this client owns - their name, look, kind of mage and the players who knew them
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="farm">The city's farm</param>
		private static void OnLost(long sender, Vector3 farm)
		{
			Village city = Village.ForFarm(farm);
			if (city == null || city.Zdo == null || !city.IsOwner() || city.Zdo.GetString(NameKey).Length == 0)
			{
				return;
			}
			Plugin.Log.LogInfo("Ambassador " + city.Zdo.GetString(NameKey) + " of " + VillageNames.Get(city) + " died - the next envoy brings a new one");
			city.Zdo.Set(NameKey, "");
			city.Zdo.Set(LookKey, 0);
			city.Zdo.Set(KindKey, PCDvergrMage.None);
			city.Zdo.Set(KnownKey, KnownPlayers.Write(new List<long>()));
		}
	}
}
