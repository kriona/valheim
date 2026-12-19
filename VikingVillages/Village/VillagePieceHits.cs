using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Leaves a village's pieces whole when a living viking or a farm's livestock hits them - a viking's swings, a power
	/// attack's spin and its arrows all land on whatever stands in their way, as a player's do, and so do the livestock's
	/// bites as it fights off what comes at its pen, along with the game's trample damage a lox deals to whatever it
	/// touches while moving faster than 5 m/s (see MovementDamage), falling or running. They would otherwise wear down the
	/// walls, gates, fences and beehives the vikings fight and slaughter among and the livestock is kept among (see
	/// VillagePieceHitPatch)
	/// </summary>
	internal static class VillagePieceHits
	{
		/// <summary>
		/// How long the test log waits between lines for one attacker's hits on a village's pieces, in seconds
		/// </summary>
		private const float LogGap = 10f;

		/// <summary>
		/// When the test log next writes a line for each attacker's hits on a village's pieces
		/// </summary>
		private static readonly Dictionary<Character, float> nextLog = new Dictionary<Character, float>();

		/// <summary>
		/// Checks whether a hit on a building piece leaves it whole - a living viking's or a farm's livestock's hit on a
		/// piece in a loaded village, all but a wild beehive, which PC vikings take out (see WildHiveJob). Asked on the
		/// client the hit comes from, which runs the viking or the animal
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
			if (attacker == null || Utils.GetPrefabName(piece.gameObject) == WildHives.Prefab)
			{
				return(false);
			}
			if (!VikingCore.IsLivingViking(attacker) && !FarmSpawns.IsLivestock(attacker))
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
				ReportSpared(piece, attacker, life, village);
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Writes to the log, in test or debug mode, a living viking's or a farm's livestock's hit on a village's piece,
		/// which leaves it whole - who hit it, at what job and after whom, for livestock whether it was attacking or how
		/// fast it was moving, which tells a bite from the game's trample damage, and the piece - at most once every LogGap
		/// seconds for each attacker, and counts every one by the piece's prefab
		/// </summary>
		/// <param name="piece">The piece hit</param>
		/// <param name="attacker">The viking or the livestock</param>
		/// <param name="life">The viking's village life, or null</param>
		/// <param name="village">The village the piece stands in</param>
		private static void ReportSpared(WearNTear piece, Character attacker, VillageLife life, Village village)
		{
			if (!(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			string name = Utils.GetPrefabName(piece.gameObject);
			bool livestock = !VikingCore.IsLivingViking(attacker);
			TestLog.Count((livestock ? "Village pieces spared from livestock's hits" : "Village pieces spared from vikings' hits"), name);
			if (nextLog.TryGetValue(attacker, out float next) && Time.time < next)
			{
				return;
			}
			List<Character> gone = new List<Character>();
			foreach (Character hitter in nextLog.Keys)
			{
				if (hitter == null)
				{
					gone.Add(hitter);
				}
			}
			foreach (Character hitter in gone)
			{
				nextLog.Remove(hitter);
			}
			nextLog[attacker] = Time.time + LogGap;
			string job = ((life != null) ? life.LogJob() : (livestock ? "livestock, " + Motion(attacker) : "not a village's"));
			BaseAI ai = attacker.GetBaseAI();
			Character target = ((ai != null) ? ai.GetTargetCreature() : null);
			string after = ((target != null) ? "after " + TestLog.Name(target) : "after no one");
			Plugin.Log.LogInfo("Piece hit: " + TestLog.Name(attacker, "F1") + " (" + job + ", " + after + ") hits the " + name + " at " + Coords.Of(piece.transform.position, "F1") + " of the village at " + Coords.Of(village.Farm) + ", which is spared and left whole");
		}

		/// <summary>
		/// Describes for the log whether a creature hitting a piece was attacking, or else how fast it was moving - a hit
		/// from one moving faster than its MovementDamage's threshold, like a lox's over 5 m/s, is the game's trample
		/// damage rather than an attack
		/// </summary>
		/// <param name="attacker">Who hit the piece</param>
		/// <returns>The words, like "attacking" or "not attacking - moving at 6.2 m/s"</returns>
		internal static string Motion(Character attacker)
		{
			if (attacker.InAttack())
			{
				return("attacking");
			}
			return("not attacking - moving at " + attacker.GetVelocity().magnitude.ToString("F1") + " m/s");
		}
	}
}
