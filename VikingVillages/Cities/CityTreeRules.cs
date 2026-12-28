using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules for how a living viking fighting inside a city steps around its enemy to keep its swing off the trees and
	/// bushes - worked out apart from the game so they can be tested
	/// </summary>
	internal static class CityTreeRules
	{
		/// <summary>
		/// The longest a viking steps around an enemy before it swings from where it is, whatever it cuts, and how long it
		/// then fights on before it steps around one again, in seconds
		/// </summary>
		internal const float StepMost = 2f;
		internal const float StepRest = 10f;

		/// <summary>
		/// How long a viking waits between looks at what its swing would cut, in seconds
		/// </summary>
		internal const float LookInterval = 0.25f;

		/// <summary>
		/// How many bushes cutting one tree is as bad as, more than a swing ever meets
		/// </summary>
		internal const int TreeHarm = 100;

		/// <summary>
		/// Works out how bad a swing is for a city's trees and bushes - one that cuts a tree is worse than one that cuts
		/// only bushes
		/// </summary>
		/// <param name="trees">How many grown trees it cuts</param>
		/// <param name="bushes">How many bushes it cuts</param>
		/// <returns>How bad it is, 0 when it cuts nothing</returns>
		internal static int Harm(int trees, int bushes)
		{
			return(trees * TreeHarm + bushes);
		}

		/// <summary>
		/// How far apart the spots around the enemy it tries are, and the farthest one around it steps to, in degrees
		/// </summary>
		internal const float SpotTurn = 30f;
		internal const float SpotTurnMost = 150f;

		/// <summary>
		/// Lists the spots a viking tries for a swing that cuts less - as far from the enemy as it stands, SpotTurn
		/// apart around it to either side, nearest first
		/// </summary>
		/// <param name="from">Where the viking stands</param>
		/// <param name="enemy">Where the enemy stands</param>
		/// <returns>The spots, at the viking's height - none when it stands right where the enemy does</returns>
		internal static List<Vector3> Spots(Vector3 from, Vector3 enemy)
		{
			List<Vector3> spots = new List<Vector3>();
			Vector3 away = from - enemy;
			away.y = 0f;
			if (away.sqrMagnitude < 0.01f)
			{
				return(spots);
			}
			for (float turn = SpotTurn; turn <= SpotTurnMost; turn += SpotTurn)
			{
				foreach (float way in new float[] { turn, -turn })
				{
					Vector3 spot = enemy + ShotRules.Turn(away, Vector3.up, way);
					spot.y = from.y;
					spots.Add(spot);
				}
			}
			return(spots);
		}

		/// <summary>
		/// Checks whether a swing at an enemy from a spot would meet a tree or bush, looking down on them from above
		/// </summary>
		/// <param name="from">The spot</param>
		/// <param name="enemy">Where the enemy stands</param>
		/// <param name="tree">Where the tree or bush stands</param>
		/// <param name="thickness">How far the trunk reaches from its middle, in meters</param>
		/// <param name="range">How far the swing reaches, in meters</param>
		/// <param name="halfArc">How far to either side of the enemy the swing goes, in degrees - 0 for an overhead
		/// one</param>
		/// <returns>True when it would</returns>
		internal static bool Meets(Vector3 from, Vector3 enemy, Vector3 tree, float thickness, float range, float halfArc)
		{
			Vector3 toTree = tree - from;
			Vector3 toEnemy = enemy - from;
			toTree.y = 0f;
			toEnemy.y = 0f;
			float distance = toTree.magnitude;
			if (distance <= thickness)
			{
				return(true);
			}
			if (distance - thickness > range)
			{
				return(false);
			}
			float trunk = Mathf.Asin(thickness / distance) * Mathf.Rad2Deg;
			return(Vector3.Angle(toEnemy, toTree) <= halfArc + trunk);
		}
	}
}
