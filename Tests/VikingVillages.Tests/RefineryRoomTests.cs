using System.Globalization;
using System.IO;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the shape of the refinery's room and the rules the vikings keep in it (see RefineryRoom)
	/// </summary>
	public class RefineryRoomTests
	{
		/// <summary>
		/// Finds a piece of Refinery.blueprint in its refinery's frame, which faces the blueprint's back
		/// </summary>
		/// <param name="prefab">The piece's prefab name</param>
		/// <returns>Where it stands</returns>
		private static Vector3 Placed(string prefab)
		{
			return(Turned(Read(prefab) - Read("eitrrefinery")));
		}

		/// <summary>
		/// Turns an offset half way around, between the blueprint's frame and the refinery's
		/// </summary>
		/// <param name="offset">The offset</param>
		/// <returns>The offset turned</returns>
		private static Vector3 Turned(Vector3 offset)
		{
			return(new Vector3(-offset.x, offset.y, -offset.z));
		}

		/// <summary>
		/// Reads where the first of a piece stands in Refinery.blueprint
		/// </summary>
		/// <param name="prefab">The piece's prefab name</param>
		/// <returns>Its position in the blueprint</returns>
		private static Vector3 Read(string prefab)
		{
			using (Stream stream = typeof(VillageLife).Assembly.GetManifestResourceStream(ResourceName()))
			using (StreamReader reader = new StreamReader(stream))
			{
				string line;
				while ((line = reader.ReadLine()) != null)
				{
					string[] fields = line.Split(';');
					if (fields[0] == prefab)
					{
						return(new Vector3(float.Parse(fields[2], CultureInfo.InvariantCulture), float.Parse(fields[3], CultureInfo.InvariantCulture), float.Parse(fields[4], CultureInfo.InvariantCulture)));
					}
				}
			}
			throw new InvalidDataException("No " + prefab + " in Refinery.blueprint");
		}

		/// <summary>
		/// Finds the name Refinery.blueprint is embedded under
		/// </summary>
		/// <returns>The name</returns>
		private static string ResourceName()
		{
			return(System.Array.Find(typeof(VillageLife).Assembly.GetManifestResourceNames(), (string name) => name.EndsWith("Refinery.blueprint")));
		}

		/// <summary>
		/// Checks that the blueprint's gate is found and its fire is inside the room
		/// </summary>
		[Fact]
		public void FitsTheBlueprint()
		{
			Assert.True(RefineryRoom.IsGate(Placed("iron_grate")));
			Assert.False(RefineryRoom.Contains(Placed("iron_grate")));
			Assert.True(RefineryRoom.Contains(Placed("fire_pit_iron")));
			Assert.False(RefineryRoom.Contains(RefineryRoom.GateStand));
		}

		/// <summary>
		/// Checks which points are inside the room, from the refinery's frame
		/// </summary>
		/// <param name="x">To the refinery's side</param>
		/// <param name="y">Above its base</param>
		/// <param name="z">Ahead of it</param>
		/// <param name="inside">Whether it's inside</param>
		[Theory]
		[InlineData(0f, 0f, 0f, true)]
		[InlineData(3.9f, 0f, -3.9f, true)]
		[InlineData(-3.9f, 0f, 1.9f, true)]
		[InlineData(4.5f, 0f, 0f, false)]
		[InlineData(0f, 0f, -4.5f, false)]
		[InlineData(0f, 0f, 2.5f, false)]
		[InlineData(0f, 6f, 0f, false)]
		[InlineData(0f, -4f, 0f, false)]
		public void KnowsItsInside(float x, float y, float z, bool inside)
		{
			Assert.Equal(inside, RefineryRoom.Contains(new Vector3(x, y, z)));
		}

		/// <summary>
		/// Checks that the fire waits for a running refinery until it's down to 2 wood
		/// </summary>
		/// <param name="running">Whether the refinery runs</param>
		/// <param name="wood">The wood in the fire</param>
		/// <param name="leaves">Whether the vikings leave the fire</param>
		[Theory]
		[InlineData(true, 5f, true)]
		[InlineData(true, 2.1f, true)]
		[InlineData(true, 2f, false)]
		[InlineData(true, 0f, false)]
		[InlineData(false, 5f, false)]
		public void FireWaitsForTheRefinery(bool running, float wood, bool leaves)
		{
			Assert.Equal(leaves, RefineryRoom.LeavesFire(running, wood));
		}

		/// <summary>
		/// Checks that sparks, and the poison they leave, are shrugged off only above half health
		/// </summary>
		/// <param name="inside">Whether the viking is inside</param>
		/// <param name="poisoned">Whether it was poison</param>
		/// <param name="sinceInside">Seconds since it was last hurt inside</param>
		/// <param name="health">Its share of health</param>
		/// <param name="shrugs">Whether it shrugs it off</param>
		[Theory]
		[InlineData(true, false, 0f, 0.51f, true)]
		[InlineData(true, false, 0f, 0.5f, false)]
		[InlineData(false, true, 10f, 0.8f, true)]
		[InlineData(false, true, 10f, 0.4f, false)]
		[InlineData(false, true, 30f, 0.8f, false)]
		[InlineData(false, false, 1f, 0.8f, false)]
		public void ShrugsOffSparks(bool inside, bool poisoned, float sinceInside, float health, bool shrugs)
		{
			Assert.Equal(shrugs, RefineryRoom.ShrugsOff(inside, poisoned, sinceInside, health));
		}

		/// <summary>
		/// Checks that the gate's time starts once it's open with nobody inside, and starts over when someone goes in
		/// </summary>
		[Fact]
		public void GateIsLeftOpenOnceEmptyLongEnough()
		{
			float since = RefineryRoom.OpenSince(true, true, -1f, 100f);
			Assert.False(RefineryRoom.LeftOpen(since, 200f));
			since = RefineryRoom.OpenSince(true, false, since, 200f);
			since = RefineryRoom.OpenSince(true, false, since, 210f);
			Assert.False(RefineryRoom.LeftOpen(since, 219f));
			Assert.True(RefineryRoom.LeftOpen(since, 220f));
			since = RefineryRoom.OpenSince(true, true, since, 221f);
			Assert.False(RefineryRoom.LeftOpen(since, 300f));
			Assert.False(RefineryRoom.LeftOpen(RefineryRoom.OpenSince(false, false, 200f, 300f), 300f));
		}
	}
}
