using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Dvergr Ambassador, kept on the city from one envoy to the next - their name, the kind of mage they are and
	/// the players who know them - so the same Ambassador comes back each visit, still knowing the players they met. Once
	/// the Ambassador dies, it's all forgotten, and the next envoy brings a new one no one knows (see EVENTS.md)
	/// </summary>
	/// <remarks>
	/// The city's ZDO is only written on the client that owns it, so a player meeting the Ambassador and the Ambassador's
	/// death are sent to every client by routed RPC, and the one that owns the city notes them
	/// </remarks>
	internal static class EnvoyAmbassador
	{
		/// <summary>
		/// On a city's farm's generator, the Ambassador's name, their prefab, and the players they know - their count, then
		/// each player's ID, the one they met longest ago first (see KnownPlayers)
		/// </summary>
		public static readonly int NameKey = "kriona.VikingVillages.ambassadorName".GetStableHashCode();
		public static readonly int PrefabKey = "kriona.VikingVillages.ambassadorPrefab".GetStableHashCode();
		public static readonly int KnownKey = "kriona.VikingVillages.ambassadorKnown".GetStableHashCode();

		/// <summary>
		/// On a city's farm's generator, the script the last visit's talks in the Jarl's house followed (see
		/// EnvoyCouncilSpeech.Scripts), kept whoever the Ambassador is
		/// </summary>
		public static readonly int ScriptKey = "kriona.VikingVillages.ambassadorScript".GetStableHashCode();

		/// <summary>
		/// The prefabs an Ambassador from the Mistlands can be - a fire, ice or support mage, one picked for a city's first
		/// Ambassador and each after one dies
		/// </summary>
		internal static readonly string[] Prefabs = { "DvergerMageFire", "DvergerMageIce", "DvergerMageSupport" };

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
		/// Checks whether one of an envoy is a city's Ambassador - its 2-star mage, keeping with the Jarl
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="level">Its level</param>
		/// <returns>True when it is</returns>
		public static bool Is(ZDO zdo, int level)
		{
			return(zdo.GetInt(Envoy.RoleKey) == Envoy.MageRole && zdo.GetInt(Envoy.CityTaskKey, Envoy.CityStroll) == Envoy.CityJarl && level == Envoy.TwoStarLevel);
		}

		/// <summary>
		/// Works out the prefab of a city's Ambassador - the Ashlands' mage from the Ashlands, and from the Mistlands the one
		/// kept on the city, or one of Prefabs picked when none is
		/// </summary>
		/// <param name="kept">The prefab kept on the city, or ""</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <param name="ashlands">Whether the envoy comes from the Ashlands</param>
		/// <returns>The prefab's name</returns>
		internal static string PrefabOf(string kept, float roll, bool ashlands)
		{
			if (ashlands)
			{
				return(AshlandsMage.PrefabName);
			}
			return((System.Array.IndexOf(Prefabs, kept) >= 0) ? kept : Prefabs[Envoy.PickIndex(Prefabs.Length, roll)]);
		}

		/// <summary>
		/// Gets the prefab of the Ambassador a city's envoy brings, on the client that owns the city - the one it had last
		/// time, or one picked and kept on the city for the visits after
		/// </summary>
		/// <param name="city">The city, owned by this client</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <param name="ashlands">Whether the envoy comes from the Ashlands</param>
		/// <returns>The prefab's name</returns>
		public static string Prefab(Village city, float roll, bool ashlands)
		{
			string kept = city.Zdo.GetString(PrefabKey);
			string prefab = PrefabOf(kept, roll, ashlands);
			if (prefab != kept && city.IsOwner())
			{
				city.Zdo.Set(PrefabKey, prefab);
			}
			return(prefab);
		}

		/// <summary>
		/// Gives a city's Ambassador, just sent, the name kept on the city and the players who know them, on the client
		/// that owns the city and the Ambassador - or a name picked and kept on the city for the visits after, when it has
		/// none - and the script its talks with the Jarl follow, a different one from the last visit's, kept on the city
		/// for the next (see EnvoyCouncilSpeech.PickScript)
		/// </summary>
		/// <param name="city">The city, owned by this client</param>
		/// <param name="ambassador">The Ambassador's ZDO, owned by this client</param>
		public static void Dress(Village city, ZDO ambassador)
		{
			string name = city.Zdo.GetString(NameKey);
			if (name.Length == 0)
			{
				name = DvergrNames.Pick(DvergrNames.Names, DvergrNames.TakenNames(), Random.value);
				if (city.IsOwner())
				{
					city.Zdo.Set(NameKey, name);
				}
			}
			ambassador.Set(DvergrNames.NameKey, name);
			byte[] known = city.Zdo.GetByteArray(KnownKey);
			if (known != null)
			{
				ambassador.Set(DvergrNames.KnownKey, known);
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
		/// Forgets the Ambassador of a city this client owns - their name, their prefab and the players who knew them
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
			city.Zdo.Set(PrefabKey, "");
			city.Zdo.Set(KnownKey, KnownPlayers.Write(new List<long>()));
		}
	}
}
