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
		/// no one, never got to strike, its attacker staggered, killed or stopped first, or would have hit, but was
		/// dodged with a roll
		/// </summary>
		internal enum Ending
		{
			Hit,
			Broke,
			Blocked,
			Parried,
			Missed,
			CutShort,
			Dodged
		}

		/// <summary>
		/// One kind of attacker's fighting - how long it fought, in seconds, how many attacks QuestFight would give it in
		/// that time, how many it began, how many ended each way, by Ending, and how many more were caught by an attack
		/// that had landed on someone already
		/// </summary>
		internal class Side
		{
			public double Seconds;
			public double Expected;
			public int Begun;
			public int Others;
			public readonly int[] Ended = new int[Enum.GetValues(typeof(Ending)).Length];

			/// <summary>
			/// Gets how many of its attacks reached someone, blocked or not
			/// </summary>
			/// <returns>How many</returns>
			public int Landed()
			{
				return(Ended[(int)Ending.Hit] + Ended[(int)Ending.Broke] + Stopped());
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
				for (int i = 0; i < Ended.Length; i++)
				{
					Ended[i] += other.Ended[i];
				}
			}
		}

		/// <summary>
		/// The enemies' fighting, by the enemy and the kind of Vikings it's after, and the Vikings', by their kind and
		/// weapon
		/// </summary>
		private readonly SortedDictionary<string, SortedDictionary<string, Side>> enemies = new SortedDictionary<string, SortedDictionary<string, Side>>(StringComparer.Ordinal);
		private readonly SortedDictionary<string, Side> vikings = new SortedDictionary<string, Side>(StringComparer.Ordinal);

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
		/// against that kind when there's more than one, then a line for each kind of Vikings and weapon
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
			return(text);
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
			return(text);
		}

		/// <summary>
		/// Lists how a side's attacks ended, leaving out the ways none did
		/// </summary>
		/// <param name="side">The side</param>
		/// <returns>The list, like "12 hit, 3 blocked", or "none ended"</returns>
		private static string Endings(Side side)
		{
			List<string> parts = new List<string>();
			for (int i = 0; i < side.Ended.Length; i++)
			{
				if (side.Ended[i] > 0)
				{
					parts.Add(side.Ended[i] + " " + EndingName((Ending)i));
				}
			}
			return((parts.Count > 0) ? string.Join(", ", parts) : "none ended");
		}

		/// <summary>
		/// Names a way an attack ends
		/// </summary>
		/// <param name="ending">The way</param>
		/// <returns>The name, like "broke the block"</returns>
		internal static string EndingName(Ending ending)
		{
			string[] names = { "hit", "broke the block", "blocked", "parried", "missed", "cut short", "dodged" };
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
