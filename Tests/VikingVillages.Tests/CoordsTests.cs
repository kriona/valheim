using Kriona.Shared;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests that positions are written for the log in the order the game's goto command takes them (see Coords)
	/// </summary>
	public class CoordsTests
	{
		/// <summary>
		/// Checks that a position is written as x, z, then the height, rounded to whole meters by default
		/// </summary>
		[Fact]
		public void WritesXZThenHeight()
		{
			Assert.Equal("(2411 -2595 38)", Coords.Of(new Vector3(2410.8f, 37.9f, -2594.9f)));
		}

		/// <summary>
		/// Checks that a format given is used for every coordinate
		/// </summary>
		[Fact]
		public void UsesTheFormatGiven()
		{
			Assert.Equal("(2410.8 -2594.9 37.9)", Coords.Of(new Vector3(2410.8f, 37.9f, -2594.9f), "F1"));
		}
	}
}
