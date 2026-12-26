using System.Collections.Generic;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Marks the valkyrie who stands in for the game's own at its end (see ValkyrieEnd) - a befriended one like any
	/// other, who also carries players to Valhalla (see ValkyrieJourney). A global key notes that the world has one, which
	/// is taken away as she dies so another comes
	/// </summary>
	/// <remarks>
	/// Players can fly her anywhere, and a client only knows the objects near it, so the key is what tells every client
	/// she's out there. The server puts it right as it loads the world (see Check)
	/// </remarks>
	internal class ValkyrieEnding : MonoBehaviour
	{
		/// <summary>
		/// The ZDO key marking her, and the global key noting the world has her - lowercase, as the game keeps them
		/// </summary>
		private static readonly int EndingKey = "fv_valkyrie_ending".GetStableHashCode();
		private const string WorldKey = "fv_valkyrie_ending";

		private Character character;

		/// <summary>
		/// Whether the world has one, wherever she is
		/// </summary>
		public static bool InWorld => (ZoneSystem.instance != null && ZoneSystem.instance.GetGlobalKey(WorldKey));

		/// <summary>
		/// Watches for her death
		/// </summary>
		private void Awake()
		{
			character = GetComponent<Character>();
			if (character != null)
			{
				character.m_onDeath += OnDeath;
			}
		}

		/// <summary>
		/// Has her drop no feathers, since another comes whenever she dies - on every client, as any of them may own her
		/// when she does
		/// </summary>
		private void Start()
		{
			if (Is(character) && TryGetComponent(out CharacterDrop drop))
			{
				drop.m_drops = new List<CharacterDrop.Drop>();
			}
		}

		/// <summary>
		/// Checks whether a creature is the valkyrie from the end of the game
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when she is</returns>
		public static bool Is(Character character)
		{
			return(character != null && character.m_nview != null && character.m_nview.IsValid() && character.GetComponent<ValkyrieEnding>() != null && character.m_nview.GetZDO().GetBool(EndingKey));
		}

		/// <summary>
		/// Checks whether she's alive and loaded on this client, which knows of her before the server's global key arrives
		/// </summary>
		/// <returns>True when she is</returns>
		public static bool Loaded()
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				if (Is(character) && !character.IsDead())
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Spawns her, befriended, and notes that the world has her
		/// </summary>
		/// <param name="position">Where she stands</param>
		/// <param name="facing">Which way she faces</param>
		/// <param name="color">Her color's index, or -1 for the one she picks herself</param>
		/// <returns>True when she was spawned</returns>
		public static bool Spawn(Vector3 position, Quaternion facing, int color)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(ValkyriePrefab.PrefabName);
			if (prefab == null)
			{
				return(false);
			}
			Character valkyrie = Instantiate(prefab, position, facing).GetComponent<Character>();
			if (valkyrie == null || valkyrie.m_nview == null || !valkyrie.m_nview.IsValid())
			{
				return(false);
			}
			ZDO zdo = valkyrie.m_nview.GetZDO();
			zdo.Set(EndingKey, true);
			if (color >= 0)
			{
				zdo.Set(ValkyrieColor.ColorKey, color);
			}
			valkyrie.SetTamed(true);
			ZoneSystem.instance.SetGlobalKey(WorldKey);
			ValkyrieMarker.Tell(zdo.m_uid);
			return(true);
		}

		/// <summary>
		/// Matches the global key to whether she's among a loaded world's objects, on the server - a world played without
		/// the mod loses her but keeps the key - and has her marker on the map follow her (see ValkyrieMarker)
		/// </summary>
		public static void Check()
		{
			if (ZDOMan.instance == null || ZoneSystem.instance == null)
			{
				return;
			}
			bool found = false;
			foreach (ZDO zdo in ZDOMan.instance.m_objectsByID.Values)
			{
				if (zdo.GetPrefab() == ValkyriePrefab.PrefabHash && zdo.GetBool(EndingKey))
				{
					found = true;
					ValkyrieMarker.Follow(zdo.m_uid);
					break;
				}
			}
			if (found && !InWorld)
			{
				ZoneSystem.instance.GlobalKeyAdd(WorldKey);
			}
			else if (!found && InWorld)
			{
				ZoneSystem.instance.GlobalKeyRemove(WorldKey);
			}
		}

		/// <summary>
		/// Notes that the world has lost her as she dies, on the client that owns her
		/// </summary>
		private void OnDeath()
		{
			if (Is(character) && character.m_nview.IsOwner() && ZoneSystem.instance != null)
			{
				ZoneSystem.instance.RemoveGlobalKey(WorldKey);
			}
		}
	}
}
