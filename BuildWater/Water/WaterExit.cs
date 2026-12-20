using UnityEngine;

namespace BuildWater
{
	/// <summary>
	/// Lets a player swimming in built water climb out onto the pool's edge by jumping - the game lets a swimmer jump
	/// only while they touch something solid, and not high enough to clear a pool's edge, and the water holds them back
	/// until they're out of it
	/// </summary>
	/// <remarks>
	/// A jump from built water with an edge within reach ahead starts a climb, made by the game's own jump when it
	/// allows one, or else here. Every physics step after keeps the player rising fast enough to reach above the edge,
	/// so the water's pull on a swimmer, which the game applies on each step, can't take them back, until they're above
	/// it, and carries them forward until they're onto it. Then the climb ends and the game moves them as usual
	/// </remarks>
	internal static class WaterExit
	{
		/// <summary>
		/// How far ahead the edge is looked for - a few distances, since the nearest may be inside a thick wall, whose
		/// top a line starting inside it doesn't find - and how far ahead a wall counts as within reach, in meters
		/// </summary>
		private static readonly float[] Ahead = { 0.6f, 1f, 1.5f };
		private const float Reach = 1.2f;

		/// <summary>
		/// How far above the edge the climb reaches, and the highest edge it climbs, in meters
		/// </summary>
		private const float Clearance = 0.6f;
		private const float MostClimb = 4f;

		/// <summary>
		/// How fast the climb carries the player forward onto the edge, in meters a second, how far forward from where
		/// they jumped it carries them, in meters, and the longest it lasts, in seconds
		/// </summary>
		private const float Forward = 3f;
		private const float Onto = 1.5f;
		private const float ClimbSeconds = 1f;

		/// <summary>
		/// How long the game keeps a character swimming after they leave the water, in seconds (Character.IsSwimming)
		/// </summary>
		private const float SwimLinger = 0.5f;

		/// <summary>
		/// The layers of what a player can stand on
		/// </summary>
		private static int solidMask;

		/// <summary>
		/// The player climbing out, the height they climb to, where they jumped from, the way they climb, when the climb
		/// ends, by Time.time, and whether they've risen above the edge
		/// </summary>
		private static Character climber;
		private static float top;
		private static Vector3 start;
		private static Vector3 ahead;
		private static float until;
		private static bool risen;

		/// <summary>
		/// Whether a character about to jump is the local player swimming in built water
		/// </summary>
		/// <param name="character">The character</param>
		/// <returns>True when it is</returns>
		public static bool Swimming(Character character)
		{
			return(character == Player.m_localPlayer && character.InLiquidSwimDepth() && WaterBlock.UnderWater(character.transform.position + (Vector3.up * 0.1f)));
		}

		/// <summary>
		/// Starts a climb out after a jump from built water, when an edge is within reach ahead - jumping here when the
		/// game didn't, as it doesn't while the player isn't touching the edge
		/// </summary>
		/// <param name="character">The player, after the game's jump</param>
		/// <param name="jumped">Whether the game made them jump</param>
		public static void Start(Character character, bool jumped)
		{
			if (solidMask == 0)
			{
				solidMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
			Vector3 feet = character.transform.position;
			float level = character.GetLiquidLevel();
			Vector3 way = new Vector3(character.m_moveDir.x, 0f, character.m_moveDir.z);
			if (way.sqrMagnitude < 0.01f)
			{
				way = new Vector3(character.transform.forward.x, 0f, character.transform.forward.z);
			}
			way.Normalize();
			if (!jumped && !WallAhead(feet, level, way))
			{
				return;
			}
			float edge = level;
			float above = Mathf.Max(0f, level - feet.y) + MostClimb;
			if (Physics.Raycast(feet + Vector3.up, Vector3.up, out RaycastHit roof, above, solidMask, QueryTriggerInteraction.Ignore))
			{
				above = Mathf.Max(0f, roof.point.y - 0.1f - feet.y);
			}
			foreach (float distance in Ahead)
			{
				Vector3 from = feet + (way * distance) + (Vector3.up * above);
				if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, above + 1f, solidMask, QueryTriggerInteraction.Ignore))
				{
					edge = Mathf.Max(edge, hit.point.y);
				}
			}
			climber = character;
			top = Mathf.Min(edge, feet.y + MostClimb);
			start = feet;
			ahead = way;
			risen = false;
			until = Time.time + ClimbSeconds;
			if (!jumped)
			{
				character.ForceJump(character.m_body.linearVelocity);
			}
			Keep(character);
		}

		/// <summary>
		/// Keeps a climb going for a physics step, after the game has moved the player - rising fast enough to reach
		/// above the edge until they first get there, and carried forward onto it once level with it, until they're
		/// Onto past where they jumped
		/// </summary>
		/// <param name="character">The character just moved</param>
		public static void Keep(Character character)
		{
			if (climber == null || character != climber)
			{
				return;
			}
			if (!character.InLiquidSwimDepth())
			{
				// The game keeps a character swimming for SwimLinger after they leave the water, which would show them
				// swimming in the air and pull them as a swimmer, so a climber stops swimming as soon as they're out
				character.m_swimTimer = Mathf.Max(character.m_swimTimer, SwimLinger);
			}
			Rigidbody body = character.m_body;
			if (body == null || Time.time > until || character.IsDead())
			{
				climber = null;
				return;
			}
			Vector3 position = character.transform.position;
			float y = position.y;
			float progress = Vector3.Dot(position - start, ahead);
			if (progress >= Onto || (y > top && character.IsOnGround()))
			{
				climber = null;
				return;
			}
			risen = (risen || y >= top + (Clearance * 0.5f));
			Vector3 velocity = body.linearVelocity;
			float rise = top + Clearance - y;
			if (!risen && rise > 0f)
			{
				float gravity = Mathf.Max(1f, -Physics.gravity.y);
				velocity.y = Mathf.Max(velocity.y, Mathf.Sqrt(2f * gravity * rise));
			}
			if (y > top - 0.3f)
			{
				Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
				float along = Vector3.Dot(flat, ahead);
				// The speed along the way out is set rather than added to, so it never builds up past Forward
				velocity = (flat - (ahead * along)) + (ahead * Forward) + (Vector3.up * velocity.y);
			}
			body.linearVelocity = velocity;
		}

		/// <summary>
		/// Whether something solid stands within reach ahead of a swimmer, between their feet and just under the water's
		/// surface - the side of the pool they'd climb out over
		/// </summary>
		/// <param name="feet">The swimmer's feet</param>
		/// <param name="level">The water's surface</param>
		/// <param name="way">The way they're heading, flat</param>
		/// <returns>True when it does</returns>
		private static bool WallAhead(Vector3 feet, float level, Vector3 way)
		{
			float[] heights = { feet.y + 0.3f, (feet.y + level) * 0.5f, level - 0.1f };
			foreach (float height in heights)
			{
				Vector3 from = new Vector3(feet.x, height, feet.z);
				if (Physics.Raycast(from, way, Reach, solidMask, QueryTriggerInteraction.Ignore))
				{
					return(true);
				}
			}
			return(false);
		}
	}
}
