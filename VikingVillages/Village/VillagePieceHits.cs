using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Leaves a village's pieces whole when a living viking hits them - its swings, a power attack's spin and its arrows
	/// all land on whatever stands in their way, as a player's do, which would otherwise wear down the walls, gates and
	/// fences the vikings fight and slaughter among (see VillagePieceHitPatch)
	/// </summary>
	internal static class VillagePieceHits
	{
		/// <summary>
		/// How long the test log waits between lines for one viking's hits on a village's pieces, in seconds
		/// </summary>
		private const float LogGap = 10f;

		/// <summary>
		/// When the test log next writes a line for each viking's hits on a village's pieces
		/// </summary>
		private static readonly Dictionary<Character, float> nextLog = new Dictionary<Character, float>();

		/// <summary>
		/// Checks whether a hit on a building piece leaves it whole - a living viking's hit on a piece in a loaded
		/// village, all but a wild beehive, which PC vikings take out (see WildHiveJob). A viking slaughtering livestock
		/// notes the hit, so it gives the animal up when its swings keep landing on pieces (see
		/// VillageLife.NoteSparedSwing). Asked on the client the hit comes from, which runs the viking
		/// </summary>
		/// <param name="piece">The piece hit</param>
		/// <param name="hit">The hit</param>
		/// <returns>True when the piece takes no damage</returns>
		public static bool SparesPiece(WearNTear piece, HitData hit)
		{
			if (piece == null || hit == null)
			{
				return(false);
			}
			Character attacker = hit.GetAttacker();
			if (!VikingCore.IsLivingViking(attacker) || Utils.GetPrefabName(piece.gameObject) == WildHives.Prefab)
			{
				return(false);
			}
			Vector3 position = piece.transform.position;
			foreach (Village village in Village.Loaded())
			{
				if (village.Zdo == null || !village.OwnsPiece(position))
				{
					continue;
				}
				VillageLife life = attacker.GetComponent<VillageLife>();
				if (life != null)
				{
					life.NoteSparedSwing();
				}
				ReportSpared(piece, attacker, life, village);
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Writes to the log, in test or debug mode, a living viking's hit on a village's piece, which leaves it whole -
		/// who hit it, at what job and after whom, and the piece - at most once every LogGap seconds for each viking, and
		/// counts every one by the piece's prefab
		/// </summary>
		/// <param name="piece">The piece hit</param>
		/// <param name="attacker">The viking</param>
		/// <param name="life">The viking's village life, or null</param>
		/// <param name="village">The village the piece stands in</param>
		private static void ReportSpared(WearNTear piece, Character attacker, VillageLife life, Village village)
		{
			if (!(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			string name = Utils.GetPrefabName(piece.gameObject);
			TestLog.Count("Village pieces spared from vikings' hits", name);
			if (nextLog.TryGetValue(attacker, out float next) && Time.time < next)
			{
				return;
			}
			List<Character> gone = new List<Character>();
			foreach (Character viking in nextLog.Keys)
			{
				if (viking == null)
				{
					gone.Add(viking);
				}
			}
			foreach (Character viking in gone)
			{
				nextLog.Remove(viking);
			}
			nextLog[attacker] = Time.time + LogGap;
			string job = ((life != null) ? life.LogJob() : "not a village's");
			BaseAI ai = attacker.GetBaseAI();
			Character target = ((ai != null) ? ai.GetTargetCreature() : null);
			string after = ((target != null) ? "after " + TestLog.Name(target) : "after no one");
			Plugin.Log.LogInfo("Piece hit: " + TestLog.Name(attacker, "F1") + " (" + job + ", " + after + ") hits the " + name + " at " + Coords.Of(piece.transform.position, "F1") + " of the village at " + Coords.Of(village.Farm) + ", which is spared and left whole");
		}
	}
}
