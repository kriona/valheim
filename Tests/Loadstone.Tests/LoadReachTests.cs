using System.Collections.Generic;
using Loadstone.Wards;
using UnityEngine;
using Xunit;

namespace Loadstone.Tests
{
	/// <summary>
	/// Tests which wards a game runs the areas around (see LoadReach) and how a ward's mode cycles (see LoadModes)
	/// </summary>
	public class LoadReachTests
	{
		/// <summary>
		/// The links of a world where no portal loads a ward
		/// </summary>
		private static readonly List<KeyValuePair<Vector3, Vector3>> NoLinks = new List<KeyValuePair<Vector3, Vector3>>();

		/// <summary>
		/// Checks whether a point is within 100 meters of another, standing in for the game's area around a point
		/// </summary>
		/// <param name="from">The point the area is around</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		private static bool Within100(Vector3 from, Vector3 point)
		{
			return(Vector3.Distance(from, point) <= 100f);
		}

		/// <summary>
		/// Makes a ward
		/// </summary>
		/// <param name="x">Where it stands, east of the player</param>
		/// <param name="mode">What it keeps loaded</param>
		/// <returns>The ward</returns>
		private static LoadReach.Ward Ward(float x, LoadMode mode)
		{
			return(new LoadReach.Ward { Position = new Vector3(x, 0f, 0f), Mode = mode });
		}

		/// <summary>
		/// Checks that the server's own game runs every ward kept always loaded wherever it is, and a player's game only
		/// those kept loaded when a player is near that they reach, through each other
		/// </summary>
		[Fact]
		public void RunsAlwaysOnTheServerAndNearForPlayers()
		{
			List<LoadReach.Ward> wards = new List<LoadReach.Ward> { Ward(5000f, LoadMode.Always), Ward(80f, LoadMode.Near), Ward(170f, LoadMode.Near), Ward(400f, LoadMode.Near) };
			List<Vector3> server = LoadReach.Centers(Vector3.zero, false, true, wards, NoLinks, 600f, Within100);
			Assert.Equal(new List<Vector3> { new Vector3(5000f, 0f, 0f) }, server);
			List<Vector3> player = LoadReach.Centers(Vector3.zero, true, false, wards, NoLinks, 600f, Within100);
			Assert.Equal(new List<Vector3> { new Vector3(80f, 0f, 0f), new Vector3(170f, 0f, 0f) }, player);
			List<Vector3> host = LoadReach.Centers(Vector3.zero, true, true, wards, NoLinks, 600f, Within100);
			Assert.Equal(3, host.Count);
		}

		/// <summary>
		/// Checks that a ward kept loaded through a portal is loaded, however far away, while the portal joined to one in
		/// its circle is near the player or a ward they reach - not through a portal outside its circle, a second pair of
		/// portals, or by the server's own game
		/// </summary>
		[Fact]
		public void LoadsThroughAPortal()
		{
			LoadReach.Ward farm = new LoadReach.Ward { Position = new Vector3(5000f, 0f, 0f), Mode = LoadMode.Portal, Radius = 32f };
			LoadReach.Ward next = new LoadReach.Ward { Position = new Vector3(9000f, 0f, 0f), Mode = LoadMode.Portal, Radius = 32f };
			List<LoadReach.Ward> wards = new List<LoadReach.Ward> { Ward(80f, LoadMode.Near), farm, next };
			Vector3 home = new Vector3(170f, 0f, 0f);
			List<KeyValuePair<Vector3, Vector3>> portals = new List<KeyValuePair<Vector3, Vector3>>
			{
				new KeyValuePair<Vector3, Vector3>(home, new Vector3(5010f, 0f, 0f)),
				new KeyValuePair<Vector3, Vector3>(new Vector3(5010f, 0f, 0f), home),
				new KeyValuePair<Vector3, Vector3>(new Vector3(5040f, 0f, 0f), new Vector3(0f, 0f, 10f)),
				new KeyValuePair<Vector3, Vector3>(new Vector3(9000f, 0f, 5f), new Vector3(5020f, 0f, 0f))
			};
			List<KeyValuePair<Vector3, Vector3>> links = LoadReach.PortalLinks(wards, portals);
			Assert.Equal(2, links.Count);
			Assert.Equal(home, links[0].Key);
			Assert.Equal(new List<Vector3> { wards[0].Position, farm.Position }, LoadReach.Centers(Vector3.zero, true, false, wards, links, 600f, Within100));
			Assert.Empty(LoadReach.Centers(new Vector3(0f, 0f, 400f), true, false, wards, links, 600f, Within100));
			Assert.Empty(LoadReach.Centers(Vector3.zero, false, true, wards, links, 600f, Within100));
		}

		/// <summary>
		/// Checks that a ward near a player isn't reached past the farthest reach
		/// </summary>
		[Fact]
		public void StopsAtTheFarthestReach()
		{
			List<LoadReach.Ward> wards = new List<LoadReach.Ward> { Ward(80f, LoadMode.Near), Ward(160f, LoadMode.Near) };
			Assert.Single(LoadReach.Centers(Vector3.zero, true, false, wards, NoLinks, 100f, Within100));
		}

		/// <summary>
		/// Checks that a changed ward replaces the one noted where it stands, and one turned off is taken out
		/// </summary>
		[Fact]
		public void NotesChangedWards()
		{
			List<LoadReach.Ward> wards = new List<LoadReach.Ward> { Ward(80f, LoadMode.Near) };
			LoadReach.Note(wards, new Vector3(80f, 0f, 0f), LoadMode.Always, 32f);
			Assert.Single(wards);
			Assert.Equal(LoadMode.Always, wards[0].Mode);
			LoadReach.Note(wards, new Vector3(80f, 0f, 0f), LoadMode.Off, 32f);
			Assert.Empty(wards);
		}

		/// <summary>
		/// Checks that the modes cycle Off, Near, Portal, Always and back, and an unknown saved value reads as Off
		/// </summary>
		[Fact]
		public void CyclesModes()
		{
			Assert.Equal(LoadMode.Near, LoadModes.Next(LoadMode.Off));
			Assert.Equal(LoadMode.Portal, LoadModes.Next(LoadMode.Near));
			Assert.Equal(LoadMode.Always, LoadModes.Next(LoadMode.Portal));
			Assert.Equal(LoadMode.Off, LoadModes.Next(LoadMode.Always));
			Assert.Equal(LoadMode.Always, LoadModes.Read(2));
			Assert.Equal(LoadMode.Portal, LoadModes.Read(3));
			Assert.Equal(LoadMode.Off, LoadModes.Read(4));
			Assert.Equal(LoadMode.Off, LoadModes.Read(7));
			Assert.Equal(LoadMode.Off, LoadModes.Read(-1));
		}

		/// <summary>
		/// Checks that a ward that's off keeps nothing loaded, and its description says it waits for the ward to be on
		/// </summary>
		[Fact]
		public void WardsOffKeepNothing()
		{
			Assert.Equal(LoadMode.Always, LoadModes.Effective(LoadMode.Always, true));
			Assert.Equal(LoadMode.Off, LoadModes.Effective(LoadMode.Always, false));
			Assert.Equal(LoadMode.Off, LoadModes.Effective(LoadMode.Near, false));
			Assert.Equal("Always loaded", LoadModes.Describe(LoadMode.Always, true));
			Assert.Equal("Always loaded once the ward is on", LoadModes.Describe(LoadMode.Always, false));
			Assert.Equal("Not kept loaded", LoadModes.Describe(LoadMode.Off, false));
		}
	}
}
