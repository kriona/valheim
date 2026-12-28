using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How far a city may reach - the usual size, which every city the mod's own designs lay out fits, or up to MostRoom
	/// meters more each way for one with larger buildings other mods and content packs add. Its site is measured, its
	/// farms are laid out and its world is run by the same size, which its anchor and ground markers keep (see
	/// CityAnchor.RoomKey), since every client lays the city out again from them
	/// </summary>
	internal sealed class CitySize
	{
		/// <summary>
		/// The most a city can reach past the usual size, in whole meters - as far as the bank past its moat still loads
		/// around the city's middle before it's built (see CityPlan.LoadReach)
		/// </summary>
		internal const int MostRoom = 8;

		/// <summary>
		/// Every size, by how far it reaches past the usual one
		/// </summary>
		private static readonly CitySize[] sizes = MakeAll();

		/// <summary>
		/// The size of a city with none of the larger buildings others add, and the largest there is
		/// </summary>
		internal static readonly CitySize Usual = sizes[0];
		internal static readonly CitySize Largest = sizes[MostRoom];

		/// <summary>
		/// How far it reaches past the usual size, in meters
		/// </summary>
		internal readonly int Room;

		/// <summary>
		/// How far from its plaza a city's ground reaches, how far its walls reach, how far out all of its ground has to
		/// be Plains, how far out the ground around its walls is checked and how far its square ground's corners reach, in
		/// meters (see the same reaches of the usual size in CitySites)
		/// </summary>
		internal readonly float Site;
		internal readonly float Walls;
		internal readonly float Plains;
		internal readonly float Bank;
		internal readonly float SiteRadius;

		/// <summary>
		/// The points the ground under a spot's walls and moat is read at, from the spot - the middle and the corners
		/// first, so most spots are turned down after a few looks, then every CitySites.SampleStep out to Plains
		/// </summary>
		internal readonly List<Vector2> SamplePoints;

		/// <summary>
		/// The points the ground around a spot's walls is read at, from the spot - every CitySites.SampleStep past Walls
		/// out to Bank
		/// </summary>
		internal readonly List<Vector2> BankPoints;

		/// <summary>
		/// How far from a spot, along x and z, the heights inside its walls are read (see CitySites.LevelAt)
		/// </summary>
		internal readonly List<float> LevelSteps;

		/// <summary>
		/// Where the ground past each side is read for a gate with a farm and for one without, by side (see
		/// CityGateSides.MakeSidePoints and MakeWayPoints)
		/// </summary>
		internal readonly List<Vector2>[] SidePoints;
		internal readonly List<Vector2>[] WayPoints;

		/// <summary>
		/// Works out a size
		/// </summary>
		/// <param name="room">How far it reaches past the usual size, in meters</param>
		private CitySize(int room)
		{
			Room = room;
			Site = CitySites.SiteReach + room;
			Walls = CitySites.WalledReach + room;
			Plains = CitySites.PlainsReach + room;
			Bank = CitySites.BankReach + room;
			SiteRadius = Site * 1.42f;
			SamplePoints = MakeSamplePoints(Plains);
			BankPoints = MakeBankPoints(Walls, Bank);
			LevelSteps = Steps(-Walls, Walls);
			SidePoints = new List<Vector2>[CityLayout.Sides.Length];
			WayPoints = new List<Vector2>[CityLayout.Sides.Length];
			for (int side = 0; side < CityLayout.Sides.Length; side++)
			{
				SidePoints[side] = CityGateSides.MakeSidePoints(side, Site);
				WayPoints[side] = CityGateSides.MakeWayPoints(side, Bank + CityGateSides.WayPast);
			}
		}

		/// <summary>
		/// Works out every size there is
		/// </summary>
		/// <returns>The sizes, by how far each reaches past the usual one</returns>
		private static CitySize[] MakeAll()
		{
			CitySize[] all = new CitySize[MostRoom + 1];
			for (int room = 0; room < all.Length; room++)
			{
				all[room] = new CitySize(room);
			}
			return(all);
		}

		/// <summary>
		/// Gets the size reaching a number of meters past the usual one, from the usual size up to the largest
		/// </summary>
		/// <param name="room">How far past it, in meters</param>
		/// <returns>The size</returns>
		internal static CitySize Of(int room)
		{
			return(sizes[Mathf.Clamp(room, 0, MostRoom)]);
		}

		/// <summary>
		/// Gets a city's size
		/// </summary>
		/// <param name="zdo">Its anchor, or one of its ground markers</param>
		/// <returns>The size</returns>
		internal static CitySize Of(ZDO zdo)
		{
			return(Of(zdo.GetInt(CityAnchor.RoomKey)));
		}

		/// <summary>
		/// Notes the size on a city's anchor or one of its ground markers, leaving the usual size unset
		/// </summary>
		/// <param name="zdo">The anchor or marker</param>
		internal void Note(ZDO zdo)
		{
			if (Room > 0)
			{
				zdo.Set(CityAnchor.RoomKey, Room);
			}
		}

		/// <summary>
		/// Gets the smallest size a city's walls fit, or the largest there is when they fit none
		/// </summary>
		/// <param name="walls">How far the walls reach from the city's middle, in meters</param>
		/// <returns>The size</returns>
		internal static CitySize ForWalls(float walls)
		{
			return(Of(Mathf.CeilToInt(walls - CitySites.WalledReach - 0.001f)));
		}

		/// <summary>
		/// Gets how far apart the middles of two cities keep so a player running one never runs the other too (see
		/// CitySites.RunGap)
		/// </summary>
		/// <param name="a">One city's size</param>
		/// <param name="b">The other's</param>
		/// <returns>The distance, in meters</returns>
		internal static float RunGap(CitySize a, CitySize b)
		{
			return(CitySites.RunGap + a.Room + b.Room);
		}

		/// <summary>
		/// Lists how far out ground is read along a line, every CitySites.SampleStep, with the line's end too when the
		/// last step falls well short of it
		/// </summary>
		/// <param name="from">Where the line starts, in meters</param>
		/// <param name="to">Where it ends</param>
		/// <returns>The distances</returns>
		internal static List<float> Steps(float from, float to)
		{
			List<float> steps = new List<float>();
			for (float at = from; at <= to + 0.001f; at += CitySites.SampleStep)
			{
				steps.Add(at);
			}
			if (to - steps[steps.Count - 1] > CitySites.SampleStep / 4f)
			{
				steps.Add(to);
			}
			return(steps);
		}

		/// <summary>
		/// Lists the points the ground under a spot's walls and moat is read at (see SamplePoints)
		/// </summary>
		/// <param name="reach">How far out they go, in meters</param>
		/// <returns>The points, from the spot</returns>
		private static List<Vector2> MakeSamplePoints(float reach)
		{
			List<Vector2> points = new List<Vector2>();
			points.Add(Vector2.zero);
			foreach (Vector2 corner in new[] { new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -1f) })
			{
				points.Add(corner * reach);
			}
			List<float> steps = Steps(-reach, reach);
			foreach (float x in steps)
			{
				foreach (float z in steps)
				{
					points.Add(new Vector2(x, z));
				}
			}
			return(points);
		}

		/// <summary>
		/// Lists the points the ground around a spot's walls is read at (see BankPoints)
		/// </summary>
		/// <param name="walls">How far out the walls reach, in meters</param>
		/// <param name="reach">How far out the points go</param>
		/// <returns>The points, from the spot</returns>
		private static List<Vector2> MakeBankPoints(float walls, float reach)
		{
			List<Vector2> points = new List<Vector2>();
			List<float> steps = Steps(-reach, reach);
			foreach (float x in steps)
			{
				foreach (float z in steps)
				{
					if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) > walls)
					{
						points.Add(new Vector2(x, z));
					}
				}
			}
			return(points);
		}
	}
}
