using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Watches, for the test log, the village's livestock in the pens of the loaded villages, and writes once when one
	/// gets out of its pen - where it crossed the fence, how near the pen's gate that was, whether the gate stood open
	/// and who opened it last, what the animal was doing, where it was going or whether it was pushed, how fast it was
	/// moving and the other livestock beside it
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
		/// How far above the ground under it an animal in its pen, or on its fence, has to stand to count as up on
		/// something - like the top of its pen's wall - in meters
		/// </summary>
		internal const float PerchRise = 1f;

		/// <summary>
		/// How far below an animal's feet the log looks for what it stands on, in meters
		/// </summary>
		private const float PerchLook = 1f;

		/// <summary>
		/// The village's livestock written to the log as standing up on something in its pen, by its ZDO, until it comes
		/// down again
		/// </summary>
		private static readonly HashSet<ZDOID> perched = new HashSet<ZDOID>();

		/// <summary>
		/// Forgets the livestock seen, for a new run
		/// </summary>
		public static void Clear()
		{
			lastInside.Clear();
			perched.Clear();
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
				NotePerch(village, pen, character, local, half);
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
				Plugin.Log.LogInfo("Livestock: " + TestLog.Name(character, "F1") + " got out of the " + pen.Animal + " pen at " + Coords.Of(pen.Center, "F1") + " of the village at " + Coords.Of(village.Farm) + ", crossing its fence at about " + Coords.Of(crossed, "F1") + " from " + Coords.Of(last, "F1") + " - " + VikingDoors.PenGateNote(pen.Center, half.magnitude + GateMargin, crossed) + "; " + Doing(character) + "; " + Going(character, pen) + "; " + MotionWords(character.GetVelocity()) + "; " + Crowd(character));
			}
		}

		/// <summary>
		/// Writes to the log once when one of the village's livestock in a pen, or on its fence, stands up on something
		/// (see Perched) - how high, whether that's on the line of the pen's fence, what's under its feet, what it was
		/// doing, how fast it was moving and the other livestock beside it - so livestock climbing onto a pen's wall, as a
		/// lox can, shows, and the rest tells whether it was shoved up by another, knocked, fleeing or after something.
		/// Written again only once it has come down
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="pen">The pen</param>
		/// <param name="animal">The animal, of the pen's kind</param>
		/// <param name="local">Where it stands in the pen's frame</param>
		/// <param name="half">Half the pen's size inside its fence, across and along it, in meters</param>
		private static void NotePerch(Village village, FarmPens.Pen pen, Character animal, Vector2 local, Vector2 half)
		{
			if (ZoneSystem.instance == null)
			{
				return;
			}
			ZDOID id = animal.GetZDOID();
			Vector3 position = animal.transform.position;
			float rise = position.y - ZoneSystem.instance.GetGroundHeight(position);
			if (!Perched(rise))
			{
				perched.Remove(id);
				return;
			}
			if (Out(local, half) || !perched.Add(id))
			{
				return;
			}
			TestLog.Count("Livestock up on something in its pen", pen.Animal);
			string fence = (FarmPens.OnFence(pen, position) ? "on the line of its fence" : "away from its fence");
			Plugin.Log.LogInfo("Livestock: " + TestLog.Name(animal, "F1") + " stands " + rise.ToString("F1") + "m above the ground in the " + pen.Animal + " pen at " + Coords.Of(pen.Center, "F1") + " of the village at " + Coords.Of(village.Farm) + ", " + fence + ", on " + StandsOn(animal) + "; " + Doing(animal) + "; " + MotionWords(animal.GetVelocity()) + "; " + Crowd(animal));
		}

		/// <summary>
		/// Checks whether an animal stands high enough above the ground under it to be up on something
		/// </summary>
		/// <param name="rise">How far its feet are above the ground under it, in meters</param>
		/// <returns>True when it's PerchRise or more</returns>
		internal static bool Perched(float rise)
		{
			return(rise >= PerchRise);
		}

		/// <summary>
		/// Names what an animal stands on, for the log - the nearest thing within PerchLook below its feet other than
		/// itself, a building piece by its prefab and where it stands
		/// </summary>
		/// <param name="animal">The animal</param>
		/// <returns>The words, like "the stone_wall_4x2 at (...)", or "nothing within 1m below it"</returns>
		private static string StandsOn(Character animal)
		{
			Vector3 from = animal.transform.position + Vector3.up * 0.2f;
			RaycastHit[] hits = Physics.RaycastAll(from, Vector3.down, PerchLook + 0.2f, ~0, QueryTriggerInteraction.Ignore);
			Collider nearest = null;
			float best = float.MaxValue;
			foreach (RaycastHit hit in hits)
			{
				if (hit.collider == null || hit.distance >= best || hit.collider.GetComponentInParent<Character>() == animal)
				{
					continue;
				}
				nearest = hit.collider;
				best = hit.distance;
			}
			if (nearest == null)
			{
				return("nothing within " + PerchLook.ToString("F0") + "m below it");
			}
			Character other = nearest.GetComponentInParent<Character>();
			if (other != null)
			{
				return(TestLog.Name(other, "F1"));
			}
			WearNTear piece = nearest.GetComponentInParent<WearNTear>();
			if (piece != null)
			{
				return("the " + Utils.GetPrefabName(piece.gameObject) + " at " + Coords.Of(piece.transform.position, "F1"));
			}
			return(nearest.name);
		}

		/// <summary>
		/// Describes for the log what an animal was doing as it got out or up on something - its health, whether it's
		/// alerted, what it's after or running from, and what last hit it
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
		/// Describes for the log where an animal out of its pen was going (see GoingWords), and whether it's set to keep
		/// to its pen - known only to the client that runs it
		/// </summary>
		/// <param name="animal">The animal</param>
		/// <param name="pen">The pen it got out of</param>
		/// <returns>The words, like "walking to a spot in its pen, kept to its pen"</returns>
		private static string Going(Character animal, FarmPens.Pen pen)
		{
			BaseAI ai = animal.GetBaseAI();
			if (ai == null || !animal.m_nview.IsOwner())
			{
				return("run by another player");
			}
			MonsterAI monster = ai as MonsterAI;
			bool chasing = (ai.GetTargetCreature() != null);
			bool eating = (monster != null && monster.m_consumeTarget != null);
			bool home = FarmPens.Contains(pen, ai.m_randomMoveTarget, 0f);
			ZDO zdo = animal.m_nview.GetZDO();
			bool kept = (zdo.GetBool(ZDOVars.s_patrol) && Utils.DistanceXZ(zdo.GetVec3(ZDOVars.s_patrolPoint, Vector3.zero), pen.Center) <= FarmPens.RoamMargin);
			return(GoingWords(chasing, eating, home, animal.GetMoveDir(), animal.GetVelocity()) + (kept ? ", kept to its pen" : ", not kept to its pen"));
		}

		/// <summary>
		/// How fast an animal has to move across the ground, other than the way it's walking, to count as pushed, in
		/// meters a second
		/// </summary>
		internal const float PushedSpeed = 0.5f;

		/// <summary>
		/// Describes for the log where an animal is going - after its target or food, or to a spot in or outside its pen,
		/// or nowhere - and whether it's being pushed, moving while it stands still or against the way it walks
		/// </summary>
		/// <param name="chasing">Whether it's after a creature</param>
		/// <param name="eating">Whether it's going for food</param>
		/// <param name="home">Whether the spot it last set off for is in its pen</param>
		/// <param name="walking">Which way it's walking, zero when it stands still</param>
		/// <param name="velocity">Its velocity</param>
		/// <returns>The words, like "walking to a spot in its pen" or "standing, pushed"</returns>
		internal static string GoingWords(bool chasing, bool eating, bool home, Vector3 walking, Vector3 velocity)
		{
			Vector2 way = new Vector2(walking.x, walking.z);
			Vector2 moving = new Vector2(velocity.x, velocity.z);
			bool still = (way.magnitude < 0.01f);
			bool pushed = (moving.magnitude >= PushedSpeed && (still || Vector2.Dot(way, moving) <= 0f));
			string text = "walking to a spot " + (home ? "in" : "outside") + " its pen";
			if (chasing)
			{
				text = "going after its target";
			}
			else if (eating)
			{
				text = "going for food";
			}
			else if (still)
			{
				text = "standing";
			}
			return(text + (pushed ? ", pushed" : ""));
		}

		/// <summary>
		/// How slow an animal has to move, across and up or down, to count as standing still, in meters a second
		/// </summary>
		internal const float StillSpeed = 0.1f;

		/// <summary>
		/// How near two animals' feet have to be in height to count as level with each other, in meters
		/// </summary>
		internal const float LevelRise = 0.1f;

		/// <summary>
		/// Describes for the log how fast an animal is moving, across the ground and up or down apart, so a lox shoved up
		/// or knocked shows its speed and one climbing its slow rise
		/// </summary>
		/// <param name="velocity">Its velocity</param>
		/// <returns>The words, like "moving 3.1 m/s across and 4.2 m/s down", or "still"</returns>
		internal static string MotionWords(Vector3 velocity)
		{
			float across = new Vector2(velocity.x, velocity.z).magnitude;
			float rise = velocity.y;
			if (across < StillSpeed && Mathf.Abs(rise) < StillSpeed)
			{
				return("still");
			}
			string text = "moving " + across.ToString("F1") + " m/s across";
			if (Mathf.Abs(rise) >= StillSpeed)
			{
				text += " and " + Mathf.Abs(rise).ToString("F1") + " m/s " + ((rise > 0f) ? "up" : "down");
			}
			return(text);
		}

		/// <summary>
		/// Describes for the log the other livestock touching an animal or within a body's width of it - who, how far
		/// off, how much higher or lower it stands and how fast it's moving - so an animal shoved up onto another's back
		/// or over its pen's wall by the crowd in its pen shows who was beside it
		/// </summary>
		/// <param name="animal">The animal</param>
		/// <returns>The words, like "beside it Lox (tamed) at (...), 0.2m off, 1.4m lower, still", or "no other livestock
		/// within 3.0m"</returns>
		private static string Crowd(Character animal)
		{
			float reach = animal.GetRadius() * 2f;
			List<string> near = new List<string>();
			foreach (Character other in Character.GetAllCharacters())
			{
				if (other == null || other == animal || other.IsDead() || other.m_nview == null || !other.m_nview.IsValid() || !FarmSpawns.IsLivestock(other))
				{
					continue;
				}
				float gap = Gap(animal.GetCenterPoint(), animal.GetRadius(), other.GetCenterPoint(), other.GetRadius());
				if (gap > reach)
				{
					continue;
				}
				near.Add(TestLog.Name(other, "F1") + ", " + gap.ToString("F1") + "m off, " + HeightWords(animal.transform.position.y - other.transform.position.y) + ", " + MotionWords(other.GetVelocity()));
			}
			if (near.Count == 0)
			{
				return("no other livestock within " + reach.ToString("F1") + "m");
			}
			return("beside it " + string.Join(" | ", near));
		}

		/// <summary>
		/// Works out the gap between two creatures' bodies, each taken as a ball around its middle as wide as its
		/// collider
		/// </summary>
		/// <param name="center">One's middle</param>
		/// <param name="radius">Its collider's radius</param>
		/// <param name="otherCenter">The other's middle</param>
		/// <param name="otherRadius">Its collider's radius</param>
		/// <returns>The gap in meters, 0 when they touch or overlap</returns>
		internal static float Gap(Vector3 center, float radius, Vector3 otherCenter, float otherRadius)
		{
			return(Mathf.Max(0f, Vector3.Distance(center, otherCenter) - radius - otherRadius));
		}

		/// <summary>
		/// Describes for the log where another animal's feet stand beside an animal's
		/// </summary>
		/// <param name="rise">How far the animal's feet are above the other's, in meters</param>
		/// <returns>The words, like "1.4m lower", "0.6m higher" or "level with it"</returns>
		internal static string HeightWords(float rise)
		{
			if (Mathf.Abs(rise) < LevelRise)
			{
				return("level with it");
			}
			return(Mathf.Abs(rise).ToString("F1") + "m " + ((rise > 0f) ? "lower" : "higher"));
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
