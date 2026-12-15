using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where the main menu's Viking sits - on the far side of the fire from the player's character
	/// </summary>
	public class MenuVikingTests
	{
		/// <summary>
		/// Checks that the sitting log stands LogDistance from the fire across the ground, directly across it from the
		/// player's character and at the fire's height
		/// </summary>
		[Fact]
		public void SitsAcrossTheFire()
		{
			Vector3 fire = new Vector3(-165.35f, 54.46f, 229.09f);
			Vector3 character = new Vector3(-165.5f, 54.42f, 231.21f);
			Vector3 spot = MenuViking.LogSpot(fire, character);
			Vector2 fromFire = new Vector2(spot.x - fire.x, spot.z - fire.z);
			Vector2 toCharacter = new Vector2(character.x - fire.x, character.z - fire.z);
			Assert.Equal(MenuViking.LogDistance, fromFire.magnitude, 3);
			Assert.Equal(-1f, Vector2.Dot(fromFire.normalized, toCharacter.normalized), 3);
			Assert.Equal(fire.y, spot.y, 3);
		}

		/// <summary>
		/// Checks that a character standing at the fire's middle still leaves the log a spot beside it
		/// </summary>
		[Fact]
		public void FindsASpotWithTheCharacterOnTheFire()
		{
			Vector3 fire = new Vector3(1f, 2f, 3f);
			Vector3 spot = MenuViking.LogSpot(fire, fire);
			Assert.Equal(MenuViking.LogDistance, Vector3.Distance(fire, spot), 3);
		}
	}
}
