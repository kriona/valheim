using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Muffles a city's music (see CityMusic) when building pieces stand between it and the player's ears - a wall, floor
	/// or roof, or a closed door - cutting its highs and lowering it, more for two than one, and easing in and out.
	/// Furniture, poles, beams and pillars don't count, so a table in the room or a pole in the way doesn't muffle it
	/// </summary>
	internal class CityMusicMuffle : MonoBehaviour
	{
		/// <summary>
		/// How high above the music object, at its sign's pole's foot, the music is heard from, so the floor it stands on
		/// doesn't block it, in meters
		/// </summary>
		private const float HeardFrom = 1.2f;

		/// <summary>
		/// How often it checks for pieces in the way, in seconds
		/// </summary>
		private const float CheckEvery = 0.25f;

		/// <summary>
		/// How far it moves toward muffling for one more piece, or one fewer, each second
		/// </summary>
		private const float EaseRate = 2f;

		/// <summary>
		/// The low-pass filter's cutoff and the music's volume with no piece in the way, one, and two or more, in hertz and
		/// as a share of the volume the game's MusicLocation gives it
		/// </summary>
		internal static readonly float[] Cutoffs = { 22000f, 900f, 450f };
		internal static readonly float[] Volumes = { 1f, 0.6f, 0.35f };

		/// <summary>
		/// The building pieces that block the music, by their category in the build menu
		/// </summary>
		private static readonly HashSet<Piece.PieceCategory> Blocking = new HashSet<Piece.PieceCategory> { Piece.PieceCategory.BuildingWorkbench, Piece.PieceCategory.BuildingStonecutter };

		/// <summary>
		/// Words in the prefab names of the building pieces that hold others up without closing off a room - poles,
		/// beams and pillars - which don't block the music. Their names find them where their shapes can't, since log
		/// walls and slanted roof walls are made of colliders as thin as a pole's
		/// </summary>
		internal static readonly string[] Supports = { "pole", "beam", "pillar", "column" };

		/// <summary>
		/// The layers a piece's colliders sit on, once worked out
		/// </summary>
		private static int pieceMask;

		/// <summary>
		/// What a check's ray hits, reused
		/// </summary>
		private static readonly RaycastHit[] hits = new RaycastHit[32];
		private static readonly HashSet<Piece> blockers = new HashSet<Piece>();

		/// <summary>
		/// The object's audio source and its filter
		/// </summary>
		private AudioSource source;
		private AudioLowPassFilter filter;

		/// <summary>
		/// How muffled the music is now, from 0 to the last of Cutoffs, how muffled it's moving toward, and when it next
		/// checks for pieces in the way
		/// </summary>
		private float muffle;
		private float target;
		private float nextCheck;

		/// <summary>
		/// Finds the object's parts, standing by on a dedicated server
		/// </summary>
		private void Awake()
		{
			source = GetComponent<AudioSource>();
			filter = GetComponent<AudioLowPassFilter>();
			filter.enabled = false;
			enabled = !CityMusic.Headless();
		}

		/// <summary>
		/// Checks for pieces in the way now and then while the music plays, eases toward muffling it that much, and sets
		/// the filter and the volume - after the MusicLocation, or CityMusicSource as it fades the music out, sets the
		/// volume each frame in its Update
		/// </summary>
		private void LateUpdate()
		{
			if (!source.isPlaying || Player.m_localPlayer == null || AudioMan.instance == null)
			{
				return;
			}
			AudioListener listener = AudioMan.instance.GetActiveAudioListener();
			if (listener == null)
			{
				return;
			}
			if (Time.time >= nextCheck)
			{
				nextCheck = Time.time + CheckEvery;
				target = Mathf.Min(PiecesBetween(listener.transform.position, transform.position + Vector3.up * HeardFrom), Cutoffs.Length - 1);
			}
			muffle = Mathf.MoveTowards(muffle, target, EaseRate * Time.deltaTime);
			filter.enabled = (muffle > 0.001f);
			filter.cutoffFrequency = Cutoff(muffle);
			source.volume *= Volume(muffle);
		}

		/// <summary>
		/// Counts the building pieces a straight line passes through, each once however many colliders it has
		/// </summary>
		/// <param name="from">Where the line starts, the player's ears</param>
		/// <param name="to">Where it ends, where the music is heard from</param>
		/// <returns>How many pieces block it</returns>
		private static int PiecesBetween(Vector3 from, Vector3 to)
		{
			if (pieceMask == 0)
			{
				pieceMask = LayerMask.GetMask("Default", "piece", "static_solid");
			}
			Vector3 line = to - from;
			int count = Physics.RaycastNonAlloc(from, line.normalized, hits, line.magnitude, pieceMask, QueryTriggerInteraction.Ignore);
			blockers.Clear();
			for (int i = 0; i < count; i++)
			{
				Piece piece = hits[i].collider.GetComponentInParent<Piece>();
				if (piece != null && Blocking.Contains(piece.m_category) && !blockers.Contains(piece) && !IsSupport(Utils.GetPrefabName(piece.gameObject)))
				{
					blockers.Add(piece);
				}
			}
			return(blockers.Count);
		}

		/// <summary>
		/// Checks whether a building piece is a pole, beam or pillar by its prefab name
		/// </summary>
		/// <param name="prefab">The piece's prefab name</param>
		/// <returns>Whether it's one of Supports</returns>
		internal static bool IsSupport(string prefab)
		{
			foreach (string word in Supports)
			{
				if (prefab.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out the filter's cutoff for how muffled the music is, eased between Cutoffs' steps by pitch rather than
		/// by hertz, so it sounds even
		/// </summary>
		/// <param name="muffle">How muffled it is, from 0 to the last of Cutoffs</param>
		/// <returns>The cutoff, in hertz</returns>
		internal static float Cutoff(float muffle)
		{
			int step = Mathf.Clamp(Mathf.FloorToInt(muffle), 0, Cutoffs.Length - 2);
			float t = Mathf.Clamp01(muffle - step);
			return(Mathf.Exp(Mathf.Lerp(Mathf.Log(Cutoffs[step]), Mathf.Log(Cutoffs[step + 1]), t)));
		}

		/// <summary>
		/// Works out the share of its volume the music keeps for how muffled it is, eased between Volumes' steps
		/// </summary>
		/// <param name="muffle">How muffled it is, from 0 to the last of Volumes</param>
		/// <returns>The share, from 0 to 1</returns>
		internal static float Volume(float muffle)
		{
			int step = Mathf.Clamp(Mathf.FloorToInt(muffle), 0, Volumes.Length - 2);
			return(Mathf.Lerp(Volumes[step], Volumes[step + 1], muffle - step));
		}
	}
}
