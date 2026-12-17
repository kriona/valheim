using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the dvergr - dvergr vikings and the game's own dvergr and their mages - out of fires' flames inside a
	/// village, the way the PC and NPC vikings keep out of them: their paths bend around a lit fire (see
	/// FireSafety.BendPath), and when one gets too near a fire's flames, it runs straight out of them (see FlameEscape)
	/// </summary>
	internal static class FireDodge
	{
		/// <summary>
		/// What the dvergr are called in the log
		/// </summary>
		private const string Who = "dvergr";

		/// <summary>
		/// The most creatures whose kind is remembered before all are forgotten (see IsDvergr)
		/// </summary>
		private const int KindsMax = 1024;

		/// <summary>
		/// Whether each creature is one of the dvergr, worked out once
		/// </summary>
		private static readonly Dictionary<Character, bool> kinds = new Dictionary<Character, bool>();

		/// <summary>
		/// Whether the dvergr keep out of the flames standing at a spot - inside a village
		/// </summary>
		private static readonly System.Func<Vector3, bool> InVillage = (Vector3 position) => Village.Find(position) != null;

		/// <summary>
		/// Checks whether a creature keeps out of the flames where it stands now, for bending its path (see
		/// FireSafety.BendPath)
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True for one of the dvergr in a village</returns>
		public static bool Avoids(Character character)
		{
			return(IsDvergr(character) && InVillage(character.transform.position));
		}

		/// <summary>
		/// Works out whether a creature is one of the dvergr or a dvergr viking, remembered once worked out
		/// </summary>
		/// <param name="character">The creature, or null</param>
		/// <returns>True when it is</returns>
		private static bool IsDvergr(Character character)
		{
			if (character == null)
			{
				return(false);
			}
			if (kinds.TryGetValue(character, out bool dvergr))
			{
				return(dvergr);
			}
			if (character.m_nview == null || !character.m_nview.IsValid())
			{
				return(false);
			}
			dvergr = (VikingCore.IsDvergrViking(character) || DvergrVikingSpawnRules.IsDvergrName(Utils.GetPrefabName(character.gameObject)));
			if (kinds.Count >= KindsMax)
			{
				kinds.Clear();
			}
			kinds[character] = dvergr;
			return(dvergr);
		}

		/// <summary>
		/// Runs one of the dvergr in a village out of a fire's flames it has got too near, before its AI's update (see
		/// FlameEscape.Update)
		/// </summary>
		/// <param name="ai">The creature's AI</param>
		/// <returns>True while it's running out, so the AI's own update is skipped</returns>
		public static bool Update(BaseAI ai)
		{
			return(IsDvergr(ai.m_character) && FlameEscape.Update(ai, Who, InVillage));
		}

		/// <summary>
		/// Writes what a creature does about a fire's flames, in test or debug mode, and counts it by its kind and what it
		/// did (see FlameEscape.Logged)
		/// </summary>
		/// <param name="character">The creature</param>
		/// <param name="who">What kind of creature it is</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="reach">How far the fire's flames reach from its middle, in meters</param>
		/// <param name="what">What it does, written</param>
		/// <param name="counted">What it does, counted</param>
		public static void Log(Character character, string who, Vector3 middle, float reach, string what, string counted)
		{
			TestLog.Count("Flames, dvergr, by what they did", who + " - " + counted);
			if (!(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			Plugin.Log.LogInfo("Flames: " + TestLog.Name(character, "F1") + " " + what + " - standing " + Utils.DistanceXZ(character.transform.position, middle).ToString("F2") + "m from the middle of the fire at " + Coords.Of(middle, "F1") + ", its flames reaching " + reach.ToString("F1") + "m");
		}

		/// <summary>
		/// Forgets every creature's kind and how each was running from the flames
		/// </summary>
		public static void Clear()
		{
			kinds.Clear();
			FlameEscape.Forget();
		}
	}
}
