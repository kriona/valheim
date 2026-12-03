using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lets the people of a village - its PC, NPC and Dvergr Vikings, the dvergr (their rogues and mages) and the players -
	/// squeeze past each other in a crowd. Each keeps its full width from the others as it would anyway, but inside a
	/// village, when it's crowded (see CrowdRules.Crowded), stuck on one of the others or by a doorway, it passes into
	/// their width down to a smaller core of its body (see CrowdRules.Core), so a crowd moves around itself and two of
	/// them fit through a doorway at once. Two who passed into each other are eased apart again (see CrowdRules.Ease) -
	/// a player only from the others' side, so no one shoves them about. Enemies and what's built still bump into them
	/// at their full width
	/// </summary>
	/// <remarks>
	/// The two bodies of a pair where one squeezes pass through each other (Physics.IgnoreCollision), and each client
	/// keeps those it owns out of the others' cores, moving them as they move each physics step (see
	/// CrowdPassingFixedPatch), half the way each when it owns both. A pair bumps into each other again only once they're
	/// apart, so neither is thrown out of the other
	/// </remarks>
	internal static class CrowdPassing
	{
		/// <summary>
		/// How often who's squeezing is looked at again, in seconds
		/// </summary>
		private const float RefreshInterval = 0.25f;

		/// <summary>
		/// How far apart two can be and still pass into each other, level and up and down, in meters
		/// </summary>
		private const float PairRange = 3f;
		private const float PairHeight = 2f;

		/// <summary>
		/// How often what's known about which creatures squeeze is forgotten, so those gone are dropped, in seconds
		/// </summary>
		private const float ForgetKindsInterval = 60f;

		/// <summary>
		/// One of the people of a village loaded here
		/// </summary>
		private class Member
		{
			public Character Character;
			public CapsuleCollider Body;
			public bool Player;
			public bool Owned;
			public bool InVillage;
			public bool Squeezing;
			public int Near;
			public float SqueezeUntil;
			public Vector3 LastPosition;
			public float LastPositionAt;

			/// <summary>
			/// Those it passes into now, which it's kept out of the cores of
			/// </summary>
			public readonly List<Member> Passing = new List<Member>();
		}

		/// <summary>
		/// A pair passing through each other - their two bodies
		/// </summary>
		private class Pair
		{
			public Collider First;
			public Collider Second;
		}

		/// <summary>
		/// The people loaded here, by their creatures
		/// </summary>
		private static readonly Dictionary<Character, Member> members = new Dictionary<Character, Member>();

		/// <summary>
		/// The pairs passing through each other, by their bodies' instance IDs (see PairKey)
		/// </summary>
		private static readonly Dictionary<long, Pair> pairs = new Dictionary<long, Pair>();

		/// <summary>
		/// Whether each creature looked at is one of the people who squeeze, so its prefab is only looked at once
		/// </summary>
		private static readonly Dictionary<Character, bool> kinds = new Dictionary<Character, bool>();

		private static readonly List<Member> list = new List<Member>();
		private static readonly HashSet<long> wanted = new HashSet<long>();
		private static readonly List<long> dropped = new List<long>();
		private static float nextRefresh;
		private static float nextForgetKinds;

		/// <summary>
		/// Looks again at who's loaded, who squeezes and which pairs pass through each other - call it every frame
		/// </summary>
		public static void Update()
		{
			if (Time.time < nextRefresh || ZNet.instance == null)
			{
				return;
			}
			nextRefresh = Time.time + RefreshInterval;
			if (Time.time >= nextForgetKinds)
			{
				nextForgetKinds = Time.time + ForgetKindsInterval;
				kinds.Clear();
			}
			FindMembers();
			CountNear();
			foreach (Member member in list)
			{
				UpdateSqueezing(member);
			}
			UpdatePairs();
		}

		/// <summary>
		/// Keeps someone this client owns out of the cores of those they pass into, and eases them apart - call it each
		/// physics step, after the game sets how fast they walk
		/// </summary>
		/// <param name="character">The creature</param>
		/// <param name="dt">The physics step, in seconds</param>
		public static void FixedStep(Character character, float dt)
		{
			if (!members.TryGetValue(character, out Member member) || member.Passing.Count == 0 || !member.Owned || member.Body == null || character.IsAttached() || character.m_body == null || character.m_body.isKinematic)
			{
				return;
			}
			Vector3 position = character.transform.position;
			Vector3 push = Vector3.zero;
			foreach (Member other in member.Passing)
			{
				if (other.Character == null || other.Body == null)
				{
					continue;
				}
				Vector3 offset = position - other.Character.transform.position;
				offset.y = 0f;
				float bodySum = member.Body.radius + other.Body.radius;
				float coreSum = CrowdRules.Core(member.Body.radius) + CrowdRules.Core(other.Body.radius);
				// Both are moved when this client moves both, unless the other's seated
				float share = ((other.Owned && !other.Character.IsAttached()) ? 0.5f : 1f);
				push += CrowdRules.CorePush(offset, coreSum, share, dt);
				if (!member.Player)
				{
					push += CrowdRules.Ease(offset, bodySum, coreSum, share);
				}
			}
			if (push.sqrMagnitude > 0f)
			{
				character.m_body.linearVelocity += Vector3.ClampMagnitude(push, CrowdRules.MaxPush);
			}
		}

		/// <summary>
		/// Has every pair passing through each other bump into each other again and forgets everyone, as the mod is
		/// turned off
		/// </summary>
		public static void Clear()
		{
			foreach (Pair pair in pairs.Values)
			{
				Restore(pair);
			}
			pairs.Clear();
			members.Clear();
			kinds.Clear();
			list.Clear();
		}

		/// <summary>
		/// Checks whether someone squeezes past the others now, for the debug hover text
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it does</returns>
		public static bool IsSqueezing(Character character)
		{
			return(character != null && members.TryGetValue(character, out Member member) && member.Squeezing);
		}

		/// <summary>
		/// Finds the people loaded here, dropping those gone or dead
		/// </summary>
		private static void FindMembers()
		{
			list.Clear();
			HashSet<Character> seen = new HashSet<Character>();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead() || character.m_collider == null || character.m_nview == null || !character.m_nview.IsValid() || !Squeezes(character))
				{
					continue;
				}
				if (!members.TryGetValue(character, out Member member))
				{
					member = new Member();
					member.Character = character;
					member.Player = (character is Player);
					member.LastPosition = character.transform.position;
					member.LastPositionAt = Time.time;
					members[character] = member;
				}
				member.Body = character.m_collider;
				member.Owned = character.m_nview.IsOwner();
				member.InVillage = (Village.Find(character.transform.position) != null);
				member.Passing.Clear();
				seen.Add(character);
				list.Add(member);
			}
			List<Character> gone = new List<Character>();
			foreach (Character character in members.Keys)
			{
				if (!seen.Contains(character))
				{
					gone.Add(character);
				}
			}
			foreach (Character character in gone)
			{
				members.Remove(character);
			}
		}

		/// <summary>
		/// Checks whether a creature is one of the people who squeeze past each other - a player, a PC, NPC or Dvergr
		/// Viking of either mod, or one of the dvergr
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it is</returns>
		private static bool Squeezes(Character character)
		{
			if (!kinds.TryGetValue(character, out bool squeezes))
			{
				squeezes = (character is Player || VikingCore.IsLivingViking(character) || DvergrVikingSpawnRules.IsDvergrName(Utils.GetPrefabName(character.gameObject)));
				kinds[character] = squeezes;
			}
			return(squeezes);
		}

		/// <summary>
		/// Counts how many of the others are within CrowdRange of each of the people
		/// </summary>
		private static void CountNear()
		{
			foreach (Member member in list)
			{
				member.Near = 0;
			}
			for (int i = 0; i < list.Count; i++)
			{
				Vector3 first = list[i].Character.transform.position;
				for (int j = i + 1; j < list.Count; j++)
				{
					Vector3 second = list[j].Character.transform.position;
					if (Mathf.Abs(first.y - second.y) < PairHeight && Utils.DistanceXZ(first, second) < CrowdRules.CrowdRange)
					{
						list[i].Near++;
						list[j].Near++;
					}
				}
			}
		}

		/// <summary>
		/// Works out whether someone squeezes past the others - inside a village, when it's crowded, by a doorway or, on
		/// this client while it owns them, stuck on one of the others it's trying to walk past
		/// </summary>
		/// <param name="member">Them</param>
		private static void UpdateSqueezing(Member member)
		{
			Character character = member.Character;
			Vector3 position = character.transform.position;
			if (member.Owned && Time.time - member.LastPositionAt >= CrowdRules.StuckTime)
			{
				bool walking = (character.m_moveDir.sqrMagnitude > 0.01f);
				if (CrowdRules.Stuck(Utils.DistanceXZ(position, member.LastPosition), walking) && Blocked(member))
				{
					member.SqueezeUntil = Time.time + CrowdRules.SqueezeHold;
				}
				member.LastPosition = position;
				member.LastPositionAt = Time.time;
			}
			member.Squeezing = (member.InVillage && (CrowdRules.Crowded(member.Near) || Time.time < member.SqueezeUntil || VikingDoors.NearDoorway(position)));
		}

		/// <summary>
		/// Checks whether one of the others is in someone's way, touching them in the way they're trying to walk
		/// </summary>
		/// <param name="member">Them</param>
		/// <returns>True when one is</returns>
		private static bool Blocked(Member member)
		{
			Vector3 position = member.Character.transform.position;
			Vector3 heading = member.Character.m_moveDir;
			heading.y = 0f;
			foreach (Member other in list)
			{
				if (other == member || other.Body == null || member.Body == null)
				{
					continue;
				}
				Vector3 toOther = other.Character.transform.position - position;
				if (Mathf.Abs(toOther.y) >= PairHeight)
				{
					continue;
				}
				toOther.y = 0f;
				if (CrowdRules.InTheWay(toOther, heading, member.Body.radius + other.Body.radius))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Has each pair near each other that this client moves either of pass through each other while either squeezes,
		/// both are in a village and neither is the other's enemy, and bump into each other again once neither does and
		/// they're apart
		/// </summary>
		private static void UpdatePairs()
		{
			wanted.Clear();
			for (int i = 0; i < list.Count; i++)
			{
				Member first = list[i];
				for (int j = i + 1; j < list.Count; j++)
				{
					Member second = list[j];
					if (!first.Owned && !second.Owned)
					{
						continue;
					}
					Vector3 a = first.Character.transform.position;
					Vector3 b = second.Character.transform.position;
					float distance = Utils.DistanceXZ(a, b);
					if (Mathf.Abs(a.y - b.y) >= PairHeight || distance >= PairRange)
					{
						continue;
					}
					long key = PairKey(first.Body, second.Body);
					bool passing = pairs.ContainsKey(key);
					bool wants = (first.InVillage && second.InVillage && (first.Squeezing || second.Squeezing) && !BaseAI.IsEnemy(first.Character, second.Character));
					if (!wants && passing && !CrowdRules.ApartEnough(distance, first.Body.radius + second.Body.radius))
					{
						wants = true;
					}
					if (!wants)
					{
						continue;
					}
					wanted.Add(key);
					if (!passing)
					{
						Pair pair = new Pair();
						pair.First = first.Body;
						pair.Second = second.Body;
						Physics.IgnoreCollision(pair.First, pair.Second, true);
						pairs[key] = pair;
					}
					first.Passing.Add(second);
					second.Passing.Add(first);
				}
			}
			dropped.Clear();
			foreach (KeyValuePair<long, Pair> pair in pairs)
			{
				if (!wanted.Contains(pair.Key))
				{
					dropped.Add(pair.Key);
				}
			}
			foreach (long key in dropped)
			{
				Restore(pairs[key]);
				pairs.Remove(key);
			}
		}

		/// <summary>
		/// Has a pair bump into each other again, when both are still there
		/// </summary>
		/// <param name="pair">The pair</param>
		private static void Restore(Pair pair)
		{
			if (pair.First != null && pair.Second != null)
			{
				Physics.IgnoreCollision(pair.First, pair.Second, false);
			}
		}

		/// <summary>
		/// Works out the key of a pair, the same whichever comes first
		/// </summary>
		/// <param name="first">One's body</param>
		/// <param name="second">The other's</param>
		/// <returns>The key</returns>
		private static long PairKey(Collider first, Collider second)
		{
			return(PairKey(first.GetInstanceID(), second.GetInstanceID()));
		}

		/// <summary>
		/// Works out the key of a pair from their bodies' instance IDs, the same whichever comes first
		/// </summary>
		/// <param name="first">One's</param>
		/// <param name="second">The other's</param>
		/// <returns>The key</returns>
		internal static long PairKey(int first, int second)
		{
			int low = Mathf.Min(first, second);
			int high = Mathf.Max(first, second);
			return(((long)low << 32) | (uint)high);
		}
	}
}
