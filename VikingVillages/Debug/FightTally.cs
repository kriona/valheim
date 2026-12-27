using System;
using System.Collections.Generic;
using System.Globalization;

namespace VikingVillages
{
	/// <summary>
	/// Adds up how fights go for the test log (see FightLog) - how enemies' attacks on Vikings and Vikings' swings at
	/// enemies end, and how long each side fights - and describes them beside the shares QuestFight takes, so those can
	/// be set by what happens in the world
	/// </summary>
	internal class FightTally
	{
		/// <summary>
		/// How an attack ended - it hit, broke through a block by staggering the blocker, was blocked, was parried, hit
		/// no one, never got to strike, its attacker staggered, killed or stopped first, would have hit, but was dodged
		/// with a roll, or was soaked up by a Staff of Protection's shield
		/// </summary>
		internal enum Ending
		{
			Hit,
			Broke,
			Blocked,
			Parried,
			Missed,
			CutShort,
			Dodged,
			Absorbed
		}

		/// <summary>
		/// One kind of attacker's fighting - how long it fought, in seconds, how many attacks QuestFight would give it in
		/// that time, how many it began, how many ended each way, by Ending, and how many more were caught by an attack
		/// that had landed on someone already. Then the health its attacks took, with how much of it was burning, spirit
		/// or poison damage after the hit, how many hits took some at once, and how many it killed
		/// </summary>
		internal class Side
		{
			public double Seconds;
			public double Expected;
			public int Begun;
			public int Others;
			public readonly int[] Ended = new int[Enum.GetValues(typeof(Ending)).Length];
			public double Damage;
			public double Lingering;
			public int Hits;
			public int Kills;

			/// <summary>
			/// Gets how many of its attacks reached someone, blocked, soaked up or not
			/// </summary>
			/// <returns>How many</returns>
			public int Landed()
			{
				return(Ended[(int)Ending.Hit] + Ended[(int)Ending.Broke] + Ended[(int)Ending.Absorbed] + Stopped());
			}

			/// <summary>
			/// Counts health its attacks took
			/// </summary>
			/// <param name="lost">How much</param>
			/// <param name="lingering">Whether it was burning, spirit or poison damage after the hit</param>
			public void Hurt(double lost, bool lingering)
			{
				Damage += lost;
				if (lingering)
				{
					Lingering += lost;
				}
				else
				{
					Hits++;
				}
			}

			/// <summary>
			/// Gets how many of its attacks a block stopped, parries included
			/// </summary>
			/// <returns>How many</returns>
			public int Stopped()
			{
				return(Ended[(int)Ending.Blocked] + Ended[(int)Ending.Parried]);
			}

			/// <summary>
			/// Adds another side's numbers to this one's
			/// </summary>
			/// <param name="other">The other side</param>
			public void Add(Side other)
			{
				Seconds += other.Seconds;
				Expected += other.Expected;
				Begun += other.Begun;
				Others += other.Others;
				Damage += other.Damage;
				Lingering += other.Lingering;
				Hits += other.Hits;
				Kills += other.Kills;
				for (int i = 0; i < Ended.Length; i++)
				{
					Ended[i] += other.Ended[i];
				}
			}
		}

		/// <summary>
		/// Why a Viking's melee swing hit no one - its enemy was dead before it struck, was out of its reach, was off to
		/// the side of it, or was within reach and ahead, so something stood in the way or it passed over or under
		/// </summary>
		internal enum Miss
		{
			Dead,
			OutOfReach,
			Aside,
			Ahead
		}

		/// <summary>
		/// Why a Viking's melee swing never got to strike - the Viking staggered, rolled, died, started another attack
		/// or just stopped
		/// </summary>
		internal enum Cut
		{
			Staggered,
			Rolled,
			Died,
			Replaced,
			Stopped
		}

		/// <summary>
		/// Where an enemy is from a Viking swinging at it - how far its edge is, in meters, how far its
		/// middle is to the side of where the Viking faces, in degrees, and how big around it is, as a radius in meters
		/// </summary>
		internal struct Aim
		{
			public float Distance;
			public float Angle;
			public float Radius;
		}

		/// <summary>
		/// A weapon's normal swings or power attacks at one kind of enemy - how they ended, why those that missed or were
		/// cut short did, and where the enemy was as those that missed it alive started and struck, added up
		/// </summary>
		internal class Blows : Side
		{
			public readonly int[] Misses = new int[Enum.GetValues(typeof(Miss)).Length];
			public readonly int[] Cuts = new int[Enum.GetValues(typeof(Cut)).Length];
			private double startDistance;
			private double startAngle;
			private double strikeDistance;
			private double strikeAngle;

			/// <summary>
			/// Counts why a swing missed, and where its enemy was when it was still alive
			/// </summary>
			/// <param name="why">Why it missed</param>
			/// <param name="start">Where the enemy was as the swing started</param>
			/// <param name="strike">Where it was as the swing struck</param>
			public void AddMiss(Miss why, Aim start, Aim strike)
			{
				Misses[(int)why]++;
				if (why == Miss.Dead)
				{
					return;
				}
				startDistance += start.Distance;
				startAngle += start.Angle;
				strikeDistance += strike.Distance;
				strikeAngle += strike.Angle;
			}

			/// <summary>
			/// Describes where the enemy was, on average, as the swings that missed it alive started and struck
			/// </summary>
			/// <returns>The text, or "" when none did</returns>
			public string Aims()
			{
				int count = Misses[(int)Miss.OutOfReach] + Misses[(int)Miss.Aside] + Misses[(int)Miss.Ahead];
				if (count == 0)
				{
					return("");
				}
				return("; living enemies missed were " + Number(startDistance / count) + "m off and " + Number(startAngle / count) + " degrees aside as the swing began, " + Number(strikeDistance / count) + "m and " + Number(strikeAngle / count) + " degrees as it struck");
			}
		}

		/// <summary>
		/// The enemies' fighting, by the enemy and the kind of Vikings it's after, and the Vikings', by their kind and
		/// weapon
		/// </summary>
		private readonly SortedDictionary<string, SortedDictionary<string, Side>> enemies = new SortedDictionary<string, SortedDictionary<string, Side>>(StringComparer.Ordinal);
		private readonly SortedDictionary<string, Side> vikings = new SortedDictionary<string, Side>(StringComparer.Ordinal);

		/// <summary>
		/// The Vikings' melee swings, by weapon, normal or power attack, and enemy
		/// </summary>
		private readonly SortedDictionary<string, Blows> blows = new SortedDictionary<string, Blows>(StringComparer.Ordinal);

		/// <summary>
		/// What hurts enemies apart from a weapon in hand, by its name - each of the Dvergr mages' spells, and spells cast
		/// with no staff
		/// </summary>
		private readonly SortedDictionary<string, Side> spells = new SortedDictionary<string, Side>(StringComparer.Ordinal);

		/// <summary>
		/// Gets the numbers of a spell
		/// </summary>
		/// <param name="name">The spell and who casts it, like "DvergerStaffNova cast by Mistlands PC Dvergr mages"</param>
		/// <returns>Its numbers, made when it has none yet</returns>
		public Side SpellOf(string name)
		{
			return(Of(spells, name));
		}

		/// <summary>
		/// Gets an enemy's fighting against a kind of Vikings
		/// </summary>
		/// <param name="enemy">The enemy's prefab name</param>
		/// <param name="against">The kind of Vikings, like "Plains PC Vikings with a shield"</param>
		/// <returns>Its numbers, made when it has none yet</returns>
		public Side Enemy(string enemy, string against)
		{
			if (!enemies.TryGetValue(against, out SortedDictionary<string, Side> byEnemy))
			{
				byEnemy = new SortedDictionary<string, Side>(StringComparer.Ordinal);
				enemies[against] = byEnemy;
			}
			return(Of(byEnemy, enemy));
		}

		/// <summary>
		/// Gets a kind of Vikings' fighting with a weapon
		/// </summary>
		/// <param name="who">The Vikings and their weapon, like "Plains PC Vikings with SwordBlackmetal"</param>
		/// <returns>Their numbers, made when they have none yet</returns>
		public Side Vikings(string who)
		{
			return(Of(vikings, who));
		}

		/// <summary>
		/// Gets a weapon's melee swings at a kind of enemy
		/// </summary>
		/// <param name="weapon">The weapon's prefab name</param>
		/// <param name="power">Whether they're its power attacks rather than its normal swings</param>
		/// <param name="enemy">The enemy's prefab name</param>
		/// <returns>Their numbers, made when they have none yet</returns>
		public Blows BlowsOf(string weapon, bool power, string enemy)
		{
			string name = weapon + (power ? " power attacks" : " normal swings") + " at " + enemy;
			if (!blows.TryGetValue(name, out Blows found))
			{
				found = new Blows();
				blows[name] = found;
			}
			return(found);
		}

		/// <summary>
		/// Works out why a melee swing that hit no one missed its enemy
		/// </summary>
		/// <param name="dead">Whether the enemy was dead before the swing struck</param>
		/// <param name="aim">Where the enemy was as it struck</param>
		/// <param name="reach">How far the swing reaches, in meters</param>
		/// <param name="sweep">How wide it sweeps from side to side, in degrees - 0 for a chop</param>
		/// <param name="width">How far to each side of its line the swing hits, in meters</param>
		/// <returns>Why</returns>
		internal static Miss WhyMissed(bool dead, Aim aim, float reach, float sweep, float width)
		{
			if (dead)
			{
				return(Miss.Dead);
			}
			if (aim.Distance > reach)
			{
				return(Miss.OutOfReach);
			}
			double middle = aim.Distance + aim.Radius;
			double across = aim.Radius + width;
			// One nearer than it and the swing are wide is met from any side
			if (across >= middle)
			{
				return(Miss.Ahead);
			}
			double covered = sweep / 2.0 + Math.Asin(across / middle) * 180.0 / Math.PI;
			return((aim.Angle > covered) ? Miss.Aside : Miss.Ahead);
		}

		/// <summary>
		/// Sorts a swing another attack replaced by how soon it did, for the totals - the first stretch holds the AI's
		/// very next update, 2 or 3 physics steps on
		/// </summary>
		/// <param name="seconds">How long after the swing started the other attack did, in seconds</param>
		/// <returns>The stretch of time, like "within 0.07s"</returns>
		internal static string ReplacedAfter(float seconds)
		{
			if (seconds <= 0.07f)
			{
				return("within 0.07s");
			}
			if (seconds <= 0.15f)
			{
				return("0.07 to 0.15s");
			}
			return((seconds <= 0.5f) ? "0.15 to 0.5s" : "over 0.5s");
		}

		/// <summary>
		/// Gets a side's numbers by its name
		/// </summary>
		/// <param name="sides">The sides</param>
		/// <param name="name">Its name</param>
		/// <returns>Its numbers, made when it has none yet</returns>
		private static Side Of(SortedDictionary<string, Side> sides, string name)
		{
			if (!sides.TryGetValue(name, out Side side))
			{
				side = new Side();
				sides[name] = side;
			}
			return(side);
		}

		/// <summary>
		/// Describes the fighting so far - a line for each enemy against each kind of Vikings, one for all enemies
		/// against that kind when there's more than one, then a line for each kind of Vikings and weapon, one for each
		/// spell, and one for each weapon's normal swings and power attacks at each enemy
		/// </summary>
		/// <returns>The lines, none when nobody has fought</returns>
		public List<string> Lines()
		{
			List<string> lines = new List<string>();
			foreach (KeyValuePair<string, SortedDictionary<string, Side>> against in enemies)
			{
				Side all = new Side();
				foreach (KeyValuePair<string, Side> enemy in against.Value)
				{
					all.Add(enemy.Value);
					lines.Add(DescribeEnemy(enemy.Key, against.Key, enemy.Value));
				}
				if (against.Value.Count > 1)
				{
					lines.Add(DescribeEnemy("all enemies", against.Key, all));
				}
			}
			foreach (KeyValuePair<string, Side> who in vikings)
			{
				lines.Add(DescribeVikings(who.Key, who.Value));
			}
			foreach (KeyValuePair<string, Side> spell in spells)
			{
				lines.Add(DescribeSpell(spell.Key, spell.Value));
			}
			foreach (KeyValuePair<string, Blows> which in blows)
			{
				lines.Add(DescribeBlows(which.Key, which.Value));
			}
			return(lines);
		}

		/// <summary>
		/// Describes an enemy's fighting - how its attacks ended, the share of the attacks QuestFight would give it that
		/// landed or were dodged, which QuestFight takes as EnemyLandShare before any dodging, and the share of those
		/// landing that were blocked, which it takes from BlockShare for a Viking with a shield
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <param name="against">The kind of Vikings it fought</param>
		/// <param name="side">Its numbers</param>
		/// <returns>The line</returns>
		internal static string DescribeEnemy(string enemy, string against, Side side)
		{
			string text = enemy + " against " + against + " - " + side.Begun + " attacks in " + Number(side.Seconds) + "s: " + Endings(side);
			if (side.Others > 0)
			{
				text += ", " + side.Others + " more caught by them";
			}
			text += "; QuestFight gives it " + Number(side.Expected);
			if (side.Expected > 0.0)
			{
				int dodged = side.Ended[(int)Ending.Dodged];
				text += ", " + Percent((side.Landed() + dodged) / side.Expected) + " of them landing" + ((dodged > 0) ? " or dodged" : "");
			}
			if (side.Landed() > 0)
			{
				text += "; " + Percent((double)side.Stopped() / side.Landed()) + " of those landing blocked";
			}
			return(text + DescribeDamage(side, "an attack"));
		}

		/// <summary>
		/// Describes the health a side's attacks took - how much, in how many hits, how much of it came after the hit, how
		/// much for each attack and each second of fighting, and how many they killed
		/// </summary>
		/// <param name="side">The side</param>
		/// <param name="each">What to call one of its attacks, like "a swing"</param>
		/// <returns>The text, or "" when they took none</returns>
		internal static string DescribeDamage(Side side, string each)
		{
			if (side.Damage <= 0.0)
			{
				return("");
			}
			string text = "; " + Number(side.Damage) + " damage in " + side.Hits + ((side.Hits == 1) ? " hit" : " hits");
			if (side.Lingering > 0.0)
			{
				text += " and " + Number(side.Lingering) + " of it burning or poison after";
			}
			if (side.Begun > 0)
			{
				text += ", " + Number(side.Damage / side.Begun) + " " + each;
			}
			if (side.Seconds > 0.0)
			{
				text += ", " + Number(side.Damage / side.Seconds) + " a second";
			}
			return(text + ", " + side.Kills + " killed");
		}

		/// <summary>
		/// Describes a spell - how its casts ended and the share that landed, when casts of it are followed, and the damage
		/// it did
		/// </summary>
		/// <param name="name">The spell and who casts it</param>
		/// <param name="side">Its numbers</param>
		/// <returns>The line</returns>
		internal static string DescribeSpell(string name, Side side)
		{
			string text = name + " - " + side.Begun + " casts followed";
			if (side.Begun > 0)
			{
				text += ": " + Endings(side) + ((side.Others > 0) ? ", " + side.Others + " more caught by them" : "") + "; " + Percent((double)side.Landed() / side.Begun) + " landing";
			}
			return(text + DescribeDamage(side, "a cast"));
		}

		/// <summary>
		/// Describes a kind of Vikings' fighting with a weapon - how their swings ended, the share that landed, which
		/// QuestFight takes as LandShare, and how far apart they began, which it takes as QuestSim.SwingSeconds
		/// </summary>
		/// <param name="who">The Vikings and their weapon</param>
		/// <param name="side">Their numbers</param>
		/// <returns>The line</returns>
		internal static string DescribeVikings(string who, Side side)
		{
			string text = who + " - " + side.Begun + " swings in " + Number(side.Seconds) + "s: " + Endings(side);
			if (side.Others > 0)
			{
				text += ", " + side.Others + " more caught by them";
			}
			if (side.Begun > 0)
			{
				text += "; " + Percent((double)side.Landed() / side.Begun) + " landing, " + Number(side.Seconds / side.Begun) + "s apart";
			}
			return(text + DescribeDamage(side, "a swing"));
		}

		/// <summary>
		/// Describes a weapon's normal swings or power attacks at a kind of enemy - how they ended, with why for those
		/// that missed or were cut short, the share that landed, and where the enemies missed were
		/// </summary>
		/// <param name="which">The weapon, which of its attacks and the enemy</param>
		/// <param name="blows">Their numbers</param>
		/// <returns>The line</returns>
		internal static string DescribeBlows(string which, Blows blows)
		{
			string text = which + " - " + blows.Begun + ": " + Endings(blows);
			if (blows.Begun > 0)
			{
				text += "; " + Percent((double)blows.Landed() / blows.Begun) + " landing";
			}
			return(text + blows.Aims());
		}

		/// <summary>
		/// Lists how a side's attacks ended, leaving out the ways none did, with why after those that missed or were cut
		/// short when it's known
		/// </summary>
		/// <param name="side">The side</param>
		/// <returns>The list, like "12 hit, 3 blocked", or "none ended"</returns>
		private static string Endings(Side side)
		{
			Blows blows = side as Blows;
			List<string> parts = new List<string>();
			for (int i = 0; i < side.Ended.Length; i++)
			{
				if (side.Ended[i] <= 0)
				{
					continue;
				}
				string part = side.Ended[i] + " " + EndingName((Ending)i);
				if (blows != null && i == (int)Ending.Missed)
				{
					part += Reasons(blows.Misses, "already dead", "out of reach", "off to the side", "in reach and ahead");
				}
				else if (blows != null && i == (int)Ending.CutShort)
				{
					part += Reasons(blows.Cuts, "staggered", "rolled", "died", "started another attack", "stopped");
				}
				parts.Add(part);
			}
			return((parts.Count > 0) ? string.Join(", ", parts) : "none ended");
		}

		/// <summary>
		/// Lists how many swings ended a way for each reason, leaving out the reasons none did
		/// </summary>
		/// <param name="counts">How many, by reason</param>
		/// <param name="names">The reasons' names, in the same order</param>
		/// <returns>The list, like " (5 off to the side, 2 already dead)", or "" when there are none</returns>
		private static string Reasons(int[] counts, params string[] names)
		{
			List<string> parts = new List<string>();
			for (int i = 0; i < counts.Length; i++)
			{
				if (counts[i] > 0)
				{
					parts.Add(counts[i] + " " + names[i]);
				}
			}
			return((parts.Count > 0) ? " (" + string.Join(", ", parts) + ")" : "");
		}

		/// <summary>
		/// Names a way an attack ends
		/// </summary>
		/// <param name="ending">The way</param>
		/// <returns>The name, like "broke the block"</returns>
		internal static string EndingName(Ending ending)
		{
			string[] names = { "hit", "broke the block", "blocked", "parried", "missed", "cut short", "dodged", "soaked up by a Staff of Protection's shield" };
			return(names[(int)ending]);
		}

		/// <summary>
		/// Writes a number to one decimal place
		/// </summary>
		/// <param name="value">The number</param>
		/// <returns>The text</returns>
		private static string Number(double value)
		{
			return(value.ToString("F1", CultureInfo.InvariantCulture));
		}

		/// <summary>
		/// Writes a share as a whole percent
		/// </summary>
		/// <param name="share">The share</param>
		/// <returns>The text</returns>
		private static string Percent(double share)
		{
			return((share * 100.0).ToString("F0", CultureInfo.InvariantCulture) + "%");
		}
	}
}
