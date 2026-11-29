using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Watches, for the test log, the village's livestock in the pens of the loaded villages, and writes once when one
	/// gets out of its pen - where it crossed the fence, how near the pen's gate that was, whether the gate stood open
	/// and who opened it last, and what the animal was doing
	/// </summary>
	internal static class PenWatch
	{
		/// <summary>
		/// How far past a pen's fence an animal has to be to count as out of it, in meters, so one pressed against the
		/// fence from inside isn't
		/// </summary>
		internal const float OutMargin = 0.75f;

		/// <summary>
		/// How far past the corners of a pen its gate can stand, in meters, when looking for it
		/// </summary>
		private const float GateMargin = 2f;

		/// <summary>
		/// Where each of the village's livestock was last seen inside its pen, by its ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, Vector3> lastInside = new Dictionary<ZDOID, Vector3>();

		/// <summary>
		/// Forgets the livestock seen, for a new run
		/// </summary>
		public static void Clear()
		{
			lastInside.Clear();
		}

		/// <summary>
		/// Notes where each of the village's livestock stands in its pen, and writes to the log when one seen inside its
		/// pen is now out of it - called every tick of the test log
		/// </summary>
		public static void Check()
		{
			foreach (Village village in Village.Loaded())
			{
				if (village == null || village.Zdo == null)
				{
					continue;
				}
				foreach (FarmPens.Pen pen in FarmPens.Of(village.Zdo))
				{
					CheckPen(village, pen);
				}
			}
		}

		/// <summary>
		/// Notes where the village's livestock of a pen's kind stands toward it, writing to the log one that was inside
		/// and is now out of it (see Check)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="pen">One of its pens</param>
		private static void CheckPen(Village village, FarmPens.Pen pen)
		{
			Vector2 half = FarmPens.Half(pen.Animal);
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead() || character.m_nview == null || !character.m_nview.IsValid() || Utils.GetPrefabName(character.gameObject) != pen.Animal || !FarmSpawns.IsLivestock(character))
				{
					continue;
				}
				ZDOID id = character.GetZDOID();
				Vector3 position = character.transform.position;
				Vector2 local = FarmDebug.ToLocal(position, pen.Center, pen.Yaw);
				if (Inside(local, half))
				{
					lastInside[id] = position;
					continue;
				}
				// Only one seen inside this very pen counts as getting out of it, as a village can have two pens of a kind
				if (!Out(local, half) || !lastInside.TryGetValue(id, out Vector3 last))
				{
					continue;
				}
				Vector2 lastLocal = FarmDebug.ToLocal(last, pen.Center, pen.Yaw);
				if (!Inside(lastLocal, half))
				{
					continue;
				}
				lastInside.Remove(id);
				Vector3 crossed = FarmPens.ToWorld(pen, FenceCrossing(lastLocal, local, half));
				crossed.y = last.y;
				TestLog.Count("Livestock out of its pen", pen.Animal);
				Plugin.Log.LogInfo("Livestock: " + TestLog.Name(character, "F1") + " got out of the " + pen.Animal + " pen at " + pen.Center.ToString("F1") + " of the village at " + village.Farm.ToString("F0") + ", crossing its fence at about " + crossed.ToString("F1") + " from " + last.ToString("F1") + " - " + VikingDoors.PenGateNote(pen.Center, half.magnitude + GateMargin, crossed) + "; " + Doing(character));
			}
		}

		/// <summary>
		/// Describes for the log what an animal was doing as it got out - its health, whether it's alerted, what it's
		/// after or running from, and what last hit it
		/// </summary>
		/// <param name="animal">The animal</param>
		/// <returns>The words, like "health 30/30, alerted, its target Goblin at (...)"</returns>
		private static string Doing(Character animal)
		{
			string text = "health " + animal.GetHealth().ToString("F0") + "/" + animal.GetMaxHealth().ToString("F0");
			BaseAI ai = animal.GetBaseAI();
			if (ai == null)
			{
				return(text);
			}
			text += (ai.IsAlerted() ? ", alerted" : ", not alerted");
			Character target = ((ai is AnimalAI animalAI) ? animalAI.m_target : ai.GetTargetCreature());
			text += ((target != null) ? ", its target " + TestLog.Name(target, "F1") : ", no target");
			Character attacker = ((animal.m_lastHit != null) ? animal.m_lastHit.GetAttacker() : null);
			if (attacker != null)
			{
				text += ", last hit by " + TestLog.Name(attacker, "F1");
			}
			return(text);
		}

		/// <summary>
		/// Checks whether a point in a pen's frame lies inside its fence
		/// </summary>
		/// <param name="local">The point, across and along the pen</param>
		/// <param name="half">Half the pen's size inside its fence, across and along it, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool Inside(Vector2 local, Vector2 half)
		{
			return(Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y);
		}

		/// <summary>
		/// Checks whether a point in a pen's frame lies more than OutMargin past its fence
		/// </summary>
		/// <param name="local">The point, across and along the pen</param>
		/// <param name="half">Half the pen's size inside its fence, across and along it, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool Out(Vector2 local, Vector2 half)
		{
			return(Mathf.Abs(local.x) > half.x + OutMargin || Mathf.Abs(local.y) > half.y + OutMargin);
		}

		/// <summary>
		/// Works out where the line from a point inside a pen's fence to one outside it crosses the fence, in the pen's
		/// frame
		/// </summary>
		/// <param name="from">The point inside, across and along the pen</param>
		/// <param name="to">The point outside</param>
		/// <param name="half">Half the pen's size inside its fence, across and along it, in meters</param>
		/// <returns>Where the line meets the fence, or the point outside when it never leaves the fence</returns>
		internal static Vector2 FenceCrossing(Vector2 from, Vector2 to, Vector2 half)
		{
			Vector2 line = to - from;
			float exit = Mathf.Min(ExitTime(from.x, line.x, half.x), ExitTime(from.y, line.y, half.y));
			return(from + line * Mathf.Clamp01(exit));
		}

		/// <summary>
		/// Works out how far along a line, as a fraction of it, it leaves the band between two fences across one of a
		/// pen's axes
		/// </summary>
		/// <param name="start">Where the line starts along the axis</param>
		/// <param name="run">How far the line runs along the axis</param>
		/// <param name="half">Half the pen's size along the axis</param>
		/// <returns>The fraction, or float.MaxValue when the line doesn't move along the axis</returns>
		private static float ExitTime(float start, float run, float half)
		{
			if (Mathf.Abs(run) < 0.0001f)
			{
				return(float.MaxValue);
			}
			return((((run > 0f) ? half : -half) - start) / run);
		}
	}
}
