using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Where a harbor's Watch stand and walk (see MISTLANDS_CITIES.md) - the spots its Gate marks with Idle signs, on its
	/// deck and upstairs, and a round past every building by the bridges that join them. A harbor has no walls or towers,
	/// so CityWatch asks this for the spots of its roles
	/// </summary>
	/// <remarks>
	/// Everything is in the harbor's coordinates, as HarborPlot.At gives them, with heights up from its decks' tops
	/// </remarks>
	internal class HarborWatch
	{
		/// <summary>
		/// The spots its Gate marks on its deck and upstairs, each facing the way its sign does
		/// </summary>
		internal readonly List<CityPlan.Mark> OnDeck = new List<CityPlan.Mark>();
		internal readonly List<CityPlan.Mark> Upstairs = new List<CityPlan.Mark>();

		/// <summary>
		/// The points of the patrols' round in turn - the middles of tiles of the bridges, which nothing stands on, one by
		/// each building
		/// </summary>
		internal readonly List<Vector2> Round = new List<Vector2>();

		/// <summary>
		/// How far behind a spot on the deck a guard who can't get upstairs stands, so it doesn't share it with the guard
		/// there, in meters - in under the Gate, along the way through
		/// </summary>
		internal const float BelowBehind = 2f;

		/// <summary>
		/// Works out a harbor's posts and round
		/// </summary>
		/// <param name="plots">Its buildings, the Gate first</param>
		/// <param name="bridges">The bridges joining them (see HarborPlot.Bridges)</param>
		internal HarborWatch(List<HarborPlot> plots, HarborBridges bridges)
		{
			HarborPlot gate = plots[0];
			foreach (KeyValuePair<Vector3, Quaternion> idle in gate.Deck.IdleSpots)
			{
				CityPlan.Mark mark = new CityPlan.Mark { Position = gate.At(idle.Key), Yaw = CityPlan.SignYaw(gate.Turn * idle.Value, 0f), Building = 0, Wall = -1 };
				(CityWallTops.IsUpTop(mark.Position.y, 0f) ? Upstairs : OnDeck).Add(mark);
			}
			foreach (Vector2Int stop in RoundOf(plots.Count, bridges))
			{
				Round.Add(new Vector2(stop.x + 0.5f, stop.y + 0.5f) * HarborDeck.Tile);
			}
		}

		/// <summary>
		/// Lists the spot marked for a guard of the Gate, one each - upstairs for a role that keeps watch up top (see
		/// CityWatch.UpTop), or else on the deck
		/// </summary>
		/// <param name="role">The role</param>
		/// <returns>The spot, or none for a patrol or a guard the Gate marks no spot for</returns>
		internal List<CityPlan.Mark> MarksFor(CityWatch.Role role)
		{
			List<CityPlan.Mark> marks = (CityWatch.UpTop(role) ? Upstairs : OnDeck);
			int spot = role.Index / 2;
			return((role.Kind == CityWatch.Kind.Gate && spot < marks.Count) ? new List<CityPlan.Mark> { marks[spot] } : new List<CityPlan.Mark>());
		}

		/// <summary>
		/// Works out where a role stands or walks on the decks - a guard at its spot on the Gate's deck, or behind one for a
		/// guard whose spot is upstairs, for when it finds no way up there, and a patrol on its round, the second going the
		/// opposite way from halfway around, so the two pass each other
		/// </summary>
		/// <param name="role">The role</param>
		/// <returns>The spot to stand at, or the points to patrol around in turn, or none for a role a harbor doesn't
		/// have</returns>
		internal List<Vector2> PointsFor(CityWatch.Role role)
		{
			List<Vector2> points = new List<Vector2>();
			if (role.Kind == CityWatch.Kind.Gate && OnDeck.Count > 0)
			{
				CityPlan.Mark mark = OnDeck[(role.Index / 2) % OnDeck.Count];
				Vector2 spot = new Vector2(mark.Position.x, mark.Position.z);
				if (CityWatch.UpTop(role))
				{
					float yaw = mark.Yaw * Mathf.Deg2Rad;
					spot -= new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)) * BelowBehind;
				}
				points.Add(spot);
			}
			else if (role.Kind == CityWatch.Kind.Streets)
			{
				for (int i = 0; i < Round.Count; i++)
				{
					points.Add(Round[(role.Index % 2 == 0) ? i : (Round.Count / 2 - i + Round.Count) % Round.Count]);
				}
			}
			return(points);
		}

		/// <summary>
		/// Picks the tiles of the patrols' round and their order - one joined to each building the bridges reach, a tile
		/// between two buildings standing for both, going on from the Gate's to the nearest left each time, then turning
		/// around any stretch of the round that makes it shorter
		/// </summary>
		/// <param name="buildings">How many buildings there are</param>
		/// <param name="bridges">The bridges</param>
		/// <returns>The tiles' spots, in turn</returns>
		internal static List<Vector2Int> RoundOf(int buildings, HarborBridges bridges)
		{
			List<int> stops = new List<int>();
			for (int building = 0; building < buildings; building++)
			{
				if (!stops.Exists((int stop) => bridges.Tiles[stop].Buildings.Contains(building)))
				{
					int tile = bridges.Tiles.FindIndex((HarborBridges.Tile one) => one.Buildings.Contains(building));
					if (tile >= 0)
					{
						stops.Add(tile);
					}
				}
			}
			int[,] apart = Distances(bridges.Tiles);
			for (int i = 1; i < stops.Count; i++)
			{
				int nearest = i;
				for (int j = i + 1; j < stops.Count; j++)
				{
					nearest = ((apart[stops[i - 1], stops[j]] < apart[stops[i - 1], stops[nearest]]) ? j : nearest);
				}
				int next = stops[nearest];
				stops[nearest] = stops[i];
				stops[i] = next;
			}
			bool shorter = true;
			while (shorter)
			{
				shorter = false;
				for (int from = 1; from < stops.Count - 1; from++)
				{
					for (int to = from + 1; to < stops.Count; to++)
					{
						int before = stops[from - 1];
						int after = stops[(to + 1) % stops.Count];
						if (apart[before, stops[to]] + apart[stops[from], after] < apart[before, stops[from]] + apart[stops[to], after])
						{
							stops.Reverse(from, to - from + 1);
							shorter = true;
						}
					}
				}
			}
			return(stops.ConvertAll((int stop) => bridges.Tiles[stop].Spot));
		}

		/// <summary>
		/// How far apart tiles with no way between them count as, in tiles - far enough to be the last picked
		/// </summary>
		private const int NoWay = 10000;

		/// <summary>
		/// Works out how far it is to walk between every two tiles of the bridges, along them and across the decks they
		/// join
		/// </summary>
		/// <param name="tiles">The tiles</param>
		/// <returns>The distances, in tiles, by the tiles' places in the list</returns>
		internal static int[,] Distances(List<HarborBridges.Tile> tiles)
		{
			int[,] apart = new int[tiles.Count, tiles.Count];
			for (int i = 0; i < tiles.Count; i++)
			{
				for (int j = 0; j < tiles.Count; j++)
				{
					Vector2Int way = tiles[j].Spot - tiles[i].Spot;
					int across = Mathf.Abs(way.x) + Mathf.Abs(way.y);
					int side = System.Array.IndexOf(HarborBridges.Ways, way);
					bool walks = (i == j || (side >= 0 && tiles[i].Joined[side]) || tiles[i].Buildings.Exists(tiles[j].Buildings.Contains));
					apart[i, j] = (walks ? across : NoWay);
				}
			}
			for (int by = 0; by < tiles.Count; by++)
			{
				for (int i = 0; i < tiles.Count; i++)
				{
					for (int j = 0; j < tiles.Count; j++)
					{
						apart[i, j] = Mathf.Min(apart[i, j], apart[i, by] + apart[by, j]);
					}
				}
			}
			return(apart);
		}
	}
}
