using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Has the vikings below a flying valkyrie - one of Flight of the Valkyrie's - shout their surprise as she passes over
	/// them - one at a time, each at most every ViewerGap seconds, so a village she flies over calls out to her one after
	/// another rather than all at once (see ValkyrieSightSpeech)
	/// </summary>
	/// <remarks>
	/// Runs on the client that owns her, which says the line for every client nearby. Her own traveler, any traveler
	/// from the Mistlands, and vikings asleep, fighting or at odds with her, say nothing
	/// </remarks>
	internal static class ValkyrieSighting
	{
		/// <summary>
		/// Seconds between looks for vikings below each valkyrie
		/// </summary>
		private const float CheckInterval = 0.5f;

		/// <summary>
		/// The least time between two vikings shouting at the same valkyrie, in seconds
		/// </summary>
		private const float ShoutGap = 5f;

		/// <summary>
		/// The least time between two shouts from the same viking, at any valkyrie, in seconds
		/// </summary>
		private const float ViewerGap = 120f;

		/// <summary>
		/// How high above a viking she has to be for them to shout at her, and how far out to the side, in meters
		/// </summary>
		internal const float MinHeight = 3f;
		internal const float MaxHeight = 40f;
		internal const float Radius = 15f;

		/// <summary>
		/// When each viking may next shout at a valkyrie, and when each valkyrie may next be shouted at, by their ZDOs
		/// </summary>
		private static readonly Dictionary<ZDOID, float> nextShout = new Dictionary<ZDOID, float>();
		private static readonly Dictionary<ZDOID, float> nextAny = new Dictionary<ZDOID, float>();

		/// <summary>
		/// When the valkyries were last looked over
		/// </summary>
		private static float nextCheck;

		/// <summary>
		/// Checks whether a viking would see a valkyrie as flying over them - high enough above them, and near enough
		/// overhead
		/// </summary>
		/// <param name="valkyrie">Where she is</param>
		/// <param name="viking">Where the viking is</param>
		/// <returns>True when she's over them</returns>
		internal static bool Overhead(Vector3 valkyrie, Vector3 viking)
		{
			float height = valkyrie.y - viking.y;
			if (height < MinHeight || height > MaxHeight)
			{
				return(false);
			}
			Vector2 across = new Vector2(valkyrie.x - viking.x, valkyrie.z - viking.z);
			return(across.magnitude <= Radius);
		}

		/// <summary>
		/// For each valkyrie flying that this client owns, has one viking below her who hasn't shouted lately shout at her
		/// - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			float now = Time.time;
			if (now < nextCheck || !ServerCheck.Active)
			{
				return;
			}
			nextCheck = now + CheckInterval;
			if (nextShout.Count > 256)
			{
				nextShout.Clear();
			}
			if (nextAny.Count > 64)
			{
				nextAny.Clear();
			}
			foreach (Character valkyrie in Character.GetAllCharacters())
			{
				if (valkyrie == null || valkyrie.IsDead() || !ValkyrieLink.IsValkyrie(valkyrie) || !valkyrie.m_nview.IsOwner() || !valkyrie.IsFlying())
				{
					continue;
				}
				ZDOID id = valkyrie.GetZDOID();
				if (nextAny.TryGetValue(id, out float until) && now < until)
				{
					continue;
				}
				Shout(valkyrie, now);
			}
		}

		/// <summary>
		/// Has one viking below a valkyrie who hasn't shouted lately shout at her
		/// </summary>
		/// <param name="valkyrie">The valkyrie, flying</param>
		/// <param name="now">The time now</param>
		private static void Shout(Character valkyrie, float now)
		{
			Character viking = Viewer(valkyrie, now);
			if (viking == null)
			{
				return;
			}
			nextShout[viking.GetZDOID()] = now + ViewerGap;
			nextAny[valkyrie.GetZDOID()] = now + ShoutGap;
			bool ridden = Rider(valkyrie, out Player player);
			string rider = ((player != null && VikingSpeech.Knows(viking, player.GetPlayerID())) ? player.GetPlayerName() : "");
			// The line is picked for the viking shouting, so it doesn't shout the same as last time (see LineMemory)
			Character before = VikingSpeech.Speaker;
			VikingSpeech.Speaker = viking;
			try
			{
				VikingCore core = viking.GetComponent<VikingCore>();
				bool ashlands = (core != null && VikingCore.IsDvergrViking(viking) && core.OfAshlands());
				string line = ValkyrieSightSpeech.Shout(VikingCore.IsDvergrViking(viking), ashlands, ridden, rider, Random.value);
				VikingSpeech.Say(viking, line, VikingSpeech.CallTime, VikingSpeech.CallCull);
			}
			finally
			{
				VikingSpeech.Speaker = before;
			}
		}

		/// <summary>
		/// Finds a living viking below a valkyrie who'd shout at her - awake, not fighting, not at odds with her, not her
		/// own traveler, any traveler from the Mistlands nor a PC or NPC Dvergr, and not shouted lately
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="now">The time now</param>
		/// <returns>The viking, or null when there's none</returns>
		private static Character Viewer(Character valkyrie, float now)
		{
			Vector3 at = valkyrie.transform.position;
			ZDO valkyrieZdo = valkyrie.m_nview.GetZDO();
			List<Character> near = new List<Character>();
			Character.GetCharactersInRange(at, MaxHeight + Radius, near);
			foreach (Character other in near)
			{
				if (other == valkyrie || other.IsDead() || !VikingCore.IsLivingViking(other) || VillageDvergrSpeech.Is(other) || !Overhead(at, other.transform.position))
				{
					continue;
				}
				ZDOID id = other.GetZDOID();
				if (TravelerPets.OwnerLink.Points(valkyrieZdo, other.m_nview.GetZDO()) || (nextShout.TryGetValue(id, out float until) && now < until) || MistlandsTraveler(other))
				{
					continue;
				}
				BaseAI ai = other.GetBaseAI();
				if (VikingSpeech.Asleep(other) || (ai != null && ai.GetTargetCreature() != null) || BaseAI.IsEnemy(other, valkyrie))
				{
					continue;
				}
				return(other);
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a viking is a traveler from the Mistlands, where travelers fly in on valkyries (see
		/// TravelerPets), so one flying over is nothing to shout about
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>True when it is</returns>
		private static bool MistlandsTraveler(Character viking)
		{
			if (!Traveler.Is(viking))
			{
				return(false);
			}
			VikingCore core = viking.GetComponent<VikingCore>();
			return(core != null && core.BiomeIndex() == VikingGear.IndexOf(Heightmap.Biome.Mistlands));
		}

		/// <summary>
		/// Finds the player riding a valkyrie - her saddle holds the user ID of the client they play on, which their
		/// character's ZDO ID carries
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="player">The player, or null when no one rides her or they aren't loaded here</param>
		/// <returns>True when someone rides her</returns>
		private static bool Rider(Character valkyrie, out Player player)
		{
			player = null;
			Tameable tameable = valkyrie.GetComponent<Tameable>();
			Sadle saddle = ((tameable != null) ? tameable.m_saddle : null);
			if (saddle == null || !saddle.isActiveAndEnabled || !saddle.HaveValidUser())
			{
				return(false);
			}
			long user = saddle.GetUser();
			foreach (Player each in Player.GetAllPlayers())
			{
				if (each.GetZDOID().UserID == user)
				{
					player = each;
				}
			}
			return(true);
		}
	}
}
