using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Archers meeting out of reach of a monster that throws vikings far, like a lox, and going in to shoot it together
	/// once enough of them are there, rather than one at a time - and when enough vikings charge one that's weak
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What an archer does about a monster that throws vikings far and isn't after anyone while too few archers are
		/// there to take it on (see ToughDecision)
		/// </summary>
		internal const string MeetDecision = "waits out of its reach for the rest before going after it";

		/// <summary>
		/// The share of its health at or below which a monster that throws vikings far is weak enough to charge - about 2
		/// swings each for 3 vikings of the Plains against a lox - and the fewest vikings that charge one together
		/// </summary>
		internal const float FlingWeakShare = 1f / 3f;
		internal const int FlingChargeLeast = 2;

		/// <summary>
		/// How far past a monster's reach the archers meeting against it wait, in meters - out of sight of a lox, and near
		/// enough to count as gathered (see GatherReach)
		/// </summary>
		private const float MeetKeep = 20f;

		/// <summary>
		/// How long an archer that went in against a monster stays in the fight after the monster was last after someone
		/// or enough archers were last there, in seconds, so it doesn't go back and forth between waiting and going in
		/// </summary>
		private const float WentInTime = 15f;

		/// <summary>
		/// How much nearer a monster than ever before an archer on its way to meet the rest has to get for it to count as
		/// getting somewhere, in meters (see GivesUpOn)
		/// </summary>
		private const float NearerBy = 5f;

		/// <summary>
		/// The monster the archer waits for the rest to go after, or null, and the one it went in against, or null, and
		/// until when it stays in that fight at least, in Time.time seconds (see WeighGoingIn)
		/// </summary>
		private Character meetingFor;
		private Character wentIn;
		private float wentInUntil;

		/// <summary>
		/// The nearest the viking has been to the tough monster it waits on since its wait last started over, in meters
		/// (see GivesUpOn)
		/// </summary>
		private float keptClearNearest;

		/// <summary>
		/// Checks whether an archer waits out of a monster's reach for the rest to go in with it, noting it for its
		/// fellows (see GoesInWith). It goes in once enough archers are there or the monster is after anyone, and stays in
		/// for WentInTime seconds after neither holds. One that started waiting keeps waiting until then. One the monster
		/// outruns goes in only to charge it, so it waits for enough to charge and goes back to waiting once neither holds
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <param name="able">Whether the viking is an archer of use against it - it throws vikings far, and the viking
		/// could shoot it from out of its reach or it's weak enough to charge (see ShootsOrCharges)</param>
		/// <param name="outrun">Whether the monster outruns the viking (see Outruns)</param>
		/// <param name="needed">How many vikings it takes to fight the monster together</param>
		/// <param name="archers">How many archers there go in with it, the viking among them</param>
		/// <param name="expects">Whether it has others to wait for (see ExpectsOthers)</param>
		/// <returns>True when it waits</returns>
		private bool WeighGoingIn(Character monster, bool able, bool outrun, int needed, int archers, bool expects)
		{
			if (!able)
			{
				ForgetGoingIn();
				return(false);
			}
			bool enough = (outrun ? ChargesFlinger(true, needed, archers, wentIn == monster) : Charges(needed, archers, wentIn == monster));
			if (HasTarget(monster) || enough)
			{
				wentIn = monster;
				wentInUntil = Time.time + (outrun ? 0f : WentInTime);
			}
			bool goingIn = (wentIn == monster && Time.time <= wentInUntil);
			if (!goingIn)
			{
				wentIn = null;
			}
			bool waits = Meets(goingIn, meetingFor == monster, expects);
			meetingFor = (waits ? monster : null);
			return(waits);
		}

		/// <summary>
		/// Checks whether an archer that could shoot a monster from out of its reach waits for the rest first - when it
		/// isn't already going in, and it was waiting before or has others to wait for
		/// </summary>
		/// <param name="goingIn">Whether it's going in (see WeighGoingIn)</param>
		/// <param name="waiting">Whether it was already waiting</param>
		/// <param name="expects">Whether it has others to wait for (see ExpectsOthers)</param>
		/// <returns>True when it waits</returns>
		internal static bool Meets(bool goingIn, bool waiting, bool expects)
		{
			return(!goingIn && (waiting || expects));
		}

		/// <summary>
		/// Checks whether an archer has others to wait for before going after a monster - it was sent to clear its city's
		/// way (see UpdateClearWay), a fellow is waiting already, or enough of them are after the monster
		/// </summary>
		/// <param name="sent">Whether it was sent after the monster</param>
		/// <param name="fellowWaits">Whether a fellow waits for the rest</param>
		/// <param name="coming">How many are after the monster, the viking among them</param>
		/// <param name="needed">How many it takes to fight the monster together</param>
		/// <returns>True when it has</returns>
		internal static bool ExpectsOthers(bool sent, bool fellowWaits, int coming, int needed)
		{
			return(sent || fellowWaits || coming >= needed);
		}

		/// <summary>
		/// Forgets the monster the viking waits for the rest to go after and the one it went in against
		/// </summary>
		private void ForgetGoingIn()
		{
			meetingFor = null;
			wentIn = null;
		}

		/// <summary>
		/// Checks whether the viking is after a monster, for its fellows. What one whose life runs on another client is
		/// after isn't known here
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it is</returns>
		private bool IsAfter(Character monster)
		{
			return(active && ai != null && ai.m_targetCreature == monster);
		}

		/// <summary>
		/// Checks whether the viking is an archer waiting to go in against a monster or already in against it, for its
		/// fellows (see WeighGoingIn)
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it is</returns>
		private bool GoesInWith(Character monster)
		{
			return(IsAfter(monster) && (meetingFor == monster || wentIn == monster));
		}

		/// <summary>
		/// Checks whether a monster's AI is after a creature or a piece. One no game runs (see RunByNobody) is after none,
		/// whatever its AI last held, as it stands frozen
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it is</returns>
		private static bool HasTarget(Character monster)
		{
			BaseAI theirs = monster.GetBaseAI();
			if (theirs == null || RunByNobody(monster))
			{
				return(false);
			}
			return(theirs.GetTargetCreature() != null || (theirs is MonsterAI monsterAI && monsterAI.m_targetStatic != null));
		}

		/// <summary>
		/// Checks whether a monster that throws vikings far is weak enough to charge - down to FlingWeakShare of its health
		/// </summary>
		/// <param name="health">Its health</param>
		/// <param name="maxHealth">Its max health</param>
		/// <returns>True when it is</returns>
		internal static bool WeakEnough(float health, float maxHealth)
		{
			return(health <= maxHealth * FlingWeakShare);
		}

		/// <summary>
		/// Checks whether a viking charges a monster that throws vikings far with its fellows - only a weak one (see
		/// WeakEnough), once enough are there (see Charges), and never alone
		/// </summary>
		/// <param name="weak">Whether the monster is weak enough</param>
		/// <param name="needed">How many vikings it takes to fight it hand to hand together</param>
		/// <param name="gathered">How many are there and after it, the viking among them</param>
		/// <param name="charging">Whether the viking is already charging it, and isn't badly hurt</param>
		/// <returns>True when it charges</returns>
		internal static bool ChargesFlinger(bool weak, int needed, int gathered, bool charging)
		{
			return(weak && gathered >= FlingChargeLeast && Charges(needed, gathered, charging));
		}

		/// <summary>
		/// Checks whether an archer walking to meet the rest got nearer the monster than it had been, by at least NearerBy,
		/// so its walk there doesn't count as waiting (see GivesUpOn)
		/// </summary>
		/// <param name="distance">How far off the monster is, in meters</param>
		/// <param name="nearest">The nearest it had been, in meters</param>
		/// <returns>True when it did</returns>
		internal static bool GotNearer(float distance, float nearest)
		{
			return(distance <= nearest - NearerBy);
		}
	}
}
