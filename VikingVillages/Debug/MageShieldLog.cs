using System.Collections.Generic;
using System.Globalization;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// For the test log, follows each shield a mage casts with their Staff of Protection or Northern Vengeance (see
	/// MageWards) - who it covers, and for each of them, the damage it soaks up or the orbs it looses until it ends - and
	/// writes a line once it's over for everyone
	/// </summary>
	internal static class MageShieldLog
	{
		/// <summary>
		/// How a shield ended for someone it covered, for the log and the totals
		/// </summary>
		private const string Broke = "broke";
		private const string RanOut = "ran out";
		private const string Renewed = "was renewed by another cast";
		private const string Gone = "was still up as they died or went out of range";
		private const string StillUp = "was still up as the run ended";

		/// <summary>
		/// How long after a cast it may still reach someone, in seconds
		/// </summary>
		private const float CastReaches = 5f;

		/// <summary>
		/// One cast - whose it is, the staff, when, in Time.time seconds, and those it covered
		/// </summary>
		private class Cast
		{
			public Character Mage;
			public string Name;
			public string Staff;
			public float At;
			public readonly List<Cover> Covers = new List<Cover>();
		}

		/// <summary>
		/// The shield on someone a cast covered - who, its effect, when it went up, in Time.time seconds, and the damage it
		/// had soaked up before, from an earlier cast. The rest is for the log
		/// </summary>
		internal class Cover
		{
			public Character Body;
			public StatusEffect Effect;
			public float Since;
			public float TakenBefore;

			/// <summary>
			/// Who it's on, the damage it has soaked up and how much it could, or -1 when it looses orbs instead, how many
			/// it has loosed, how long it was up, in seconds, and how it ended, or null while it's up
			/// </summary>
			public string Who;
			public float Taken;
			public float Holds = -1f;
			public int Orbs;
			public float Seconds;
			public string Ended;
		}

		private static readonly List<Cast> casts = new List<Cast>();

		/// <summary>
		/// Forgets every shield, as a run begins
		/// </summary>
		public static void Clear()
		{
			casts.Clear();
		}

		/// <summary>
		/// Follows a cast that has started
		/// </summary>
		/// <param name="mage">The mage</param>
		/// <param name="staff">The staff</param>
		public static void Begin(Character mage, ItemDrop.ItemData staff)
		{
			if (TestLog.On)
			{
				casts.Add(new Cast { Mage = mage, Name = TestLog.Label(mage), Staff = staff.m_dropPrefab.name, At = Time.time });
			}
		}

		/// <summary>
		/// Notes whom a cast covers, once the game has given them its effect
		/// </summary>
		/// <param name="victim">Whom the spell reached</param>
		/// <param name="hit">The hit that carries the effect</param>
		public static void Reach(Character victim, HitData hit)
		{
			if (casts.Count == 0 || hit.m_statusEffectHash == 0 || !victim.IsOwner() || !MageWards.IsWard(hit))
			{
				return;
			}
			StatusEffect effect = victim.GetSEMan().GetStatusEffect(hit.m_statusEffectHash);
			Character mage = hit.GetAttacker();
			Cast cast = casts.FindLast((Cast one) => one.Mage == mage);
			if (effect == null || cast == null || cast.Covers.Exists((Cover one) => one.Body == victim))
			{
				return;
			}
			foreach (Cast other in casts)
			{
				foreach (Cover older in other.Covers)
				{
					if (older.Effect == effect && older.Ended == null)
					{
						End(other, older, Renewed);
					}
				}
			}
			Cover cover = new Cover { Body = victim, Effect = effect, Who = TestLog.Label(victim), Since = Time.time };
			if (effect is SE_Shield shield)
			{
				cover.TakenBefore = shield.m_damage;
				cover.Holds = shield.m_totalAbsorbDamage - shield.m_damage;
			}
			cast.Covers.Add(cover);
			TestLog.Count("Covered by mages' shields", (victim == mage) ? "the mages themselves" : (victim.IsPlayer() ? "players" : "others"));
		}

		/// <summary>
		/// Counts an orb Northern Vengeance looses, the way the game decides on one (see SE_React.OnDamaged)
		/// </summary>
		/// <param name="effect">The effect on whom it circles</param>
		/// <param name="hit">The hit that looses it</param>
		/// <param name="attacker">Whose hit it is, or null</param>
		public static void Orb(SE_React effect, HitData hit, Character attacker)
		{
			if (attacker == null || hit.GetTotalDamage() < effect.m_minSpawnDamage)
			{
				return;
			}
			foreach (Cast cast in casts)
			{
				foreach (Cover cover in cast.Covers)
				{
					if (cover.Effect == effect && cover.Ended == null)
					{
						cover.Orbs++;
					}
				}
			}
		}

		/// <summary>
		/// Checks whether Northern Vengeance's orbs circle someone
		/// </summary>
		/// <param name="character">Who</param>
		/// <returns>True when they do</returns>
		public static bool HasOrbs(Character character)
		{
			return(character.GetSEMan().GetStatusEffects().Exists((StatusEffect effect) => effect is SE_React));
		}

		/// <summary>
		/// Ends the shields that are over, and writes the casts that are over for everyone they covered
		/// </summary>
		public static void Update()
		{
			for (int i = casts.Count - 1; i >= 0; i--)
			{
				Cast cast = casts[i];
				bool up = (Time.time - cast.At < CastReaches);
				foreach (Cover cover in cast.Covers)
				{
					if (cover.Ended == null)
					{
						string how = HowEnded(cover);
						if (how != null)
						{
							End(cast, cover, how);
						}
						up |= (how == null);
					}
				}
				if (!up)
				{
					casts.RemoveAt(i);
					TestLog.WriteInfo(Describe(cast.Name, cast.Staff, cast.Covers));
				}
			}
		}

		/// <summary>
		/// Writes the shields still up as the run ends
		/// </summary>
		public static void WriteRest()
		{
			foreach (Cast cast in casts)
			{
				foreach (Cover cover in cast.Covers)
				{
					if (cover.Ended == null)
					{
						End(cast, cover, StillUp);
					}
				}
				TestLog.WriteInfo(Describe(cast.Name, cast.Staff, cast.Covers));
			}
			casts.Clear();
		}

		/// <summary>
		/// Finds how a shield ended
		/// </summary>
		/// <param name="cover">The shield</param>
		/// <returns>How, or null while it's up</returns>
		private static string HowEnded(Cover cover)
		{
			if (cover.Effect is SE_Shield shield && shield.m_damage > shield.m_totalAbsorbDamage)
			{
				return(Broke);
			}
			if (cover.Body == null || cover.Body.IsDead())
			{
				return(Gone);
			}
			return(cover.Body.GetSEMan().GetStatusEffects().Contains(cover.Effect) ? null : RanOut);
		}

		/// <summary>
		/// Ends a shield for someone it covered, and counts it for the totals
		/// </summary>
		/// <param name="cast">The cast</param>
		/// <param name="cover">The shield</param>
		/// <param name="how">How it ended</param>
		private static void End(Cast cast, Cover cover, string how)
		{
			cover.Ended = how;
			cover.Seconds = Time.time - cover.Since;
			if (cover.Effect is SE_Shield shield)
			{
				// The hit that breaks a shield is soaked up whole, however little the shield had left
				cover.Taken = shield.m_damage - cover.TakenBefore;
				TestLog.Count("Damage mages' shields soaked up", cast.Staff, cover.Taken);
			}
			else
			{
				TestLog.Count("Orbs mages' shields loosed", cast.Staff, cover.Orbs);
			}
			TestLog.Count("Mages' shields, by how they ended", cast.Staff + " " + how);
		}

		/// <summary>
		/// Describes a cast that's over - who it covered, and for each, what their shield did, how long it was up and how
		/// it ended
		/// </summary>
		/// <param name="mage">The mage's name</param>
		/// <param name="staff">The staff's prefab name</param>
		/// <param name="covers">The shields on those it covered</param>
		/// <returns>The line</returns>
		internal static string Describe(string mage, string staff, List<Cover> covers)
		{
			string text = "Mage shield: " + mage + "'s " + staff + " covered " + covers.Count;
			List<string> parts = new List<string>();
			foreach (Cover cover in covers)
			{
				string did = ((cover.Holds >= 0f) ? "soaked up " + Number(cover.Taken) + " of " + Number(cover.Holds) + " damage" : "loosed " + cover.Orbs + ((cover.Orbs == 1) ? " orb" : " orbs"));
				parts.Add(cover.Who + "'s " + did + " and " + cover.Ended + " after " + Number(cover.Seconds) + "s");
			}
			return(text + ((parts.Count > 0) ? " - " + string.Join(", ", parts) : ", reaching no one"));
		}

		/// <summary>
		/// Writes a number with no decimals
		/// </summary>
		/// <param name="value">The number</param>
		/// <returns>The text</returns>
		private static string Number(float value)
		{
			return(value.ToString("F0", CultureInfo.InvariantCulture));
		}
	}
}
