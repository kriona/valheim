namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which creatures count as animals at a door, with each one's ground tilt and flying as the game's prefab has
	/// them
	/// </summary>
	public class AnimalCheckTests
	{
		/// <summary>
		/// Checks that livestock, their young and wild animals are animals
		/// </summary>
		/// <param name="prefab">The creature's prefab name</param>
		/// <param name="tilt">How the game tilts its body with the ground</param>
		/// <param name="flying">Whether it flies</param>
		[Theory]
		[InlineData("Boar", Character.GroundTiltType.Pitch, false)]
		[InlineData("Boar_piggy", Character.GroundTiltType.Pitch, false)]
		[InlineData("Hen", Character.GroundTiltType.Pitch, false)]
		[InlineData("Chicken", Character.GroundTiltType.Pitch, false)]
		[InlineData("Wolf", Character.GroundTiltType.Pitch, false)]
		[InlineData("Wolf_cub", Character.GroundTiltType.Pitch, false)]
		[InlineData("Lox", Character.GroundTiltType.FullRaycast, false)]
		[InlineData("Lox_Calf", Character.GroundTiltType.FullRaycast, false)]
		[InlineData("Asksvin", Character.GroundTiltType.FullRaycast, false)]
		[InlineData("Asksvin_hatchling", Character.GroundTiltType.FullRaycast, false)]
		[InlineData("Moose", Character.GroundTiltType.FullRaycast, false)]
		[InlineData("Moose_calf", Character.GroundTiltType.FullRaycast, false)]
		[InlineData("Deer", Character.GroundTiltType.Pitch, false)]
		[InlineData("Hare", Character.GroundTiltType.Pitch, false)]
		[InlineData("Seal", Character.GroundTiltType.Pitch, false)]
		[InlineData("Bjorn", Character.GroundTiltType.FullRaycast, false)]
		[InlineData("Neck", Character.GroundTiltType.None, false)]
		[InlineData("Bat", Character.GroundTiltType.None, true)]
		public void AnimalsAreAnimals(string prefab, Character.GroundTiltType tilt, bool flying)
		{
			Assert.True(AnimalCheck.IsAnimal(prefab.GetStableHashCode(), tilt, flying));
		}

		/// <summary>
		/// Checks that players, vikings, Dvergr and the monsters on two legs aren't animals
		/// </summary>
		/// <param name="prefab">The creature's prefab name</param>
		/// <param name="tilt">How the game tilts its body with the ground</param>
		[Theory]
		[InlineData("Player", Character.GroundTiltType.None)]
		[InlineData("Greyling", Character.GroundTiltType.None)]
		[InlineData("Greydwarf", Character.GroundTiltType.None)]
		[InlineData("Troll", Character.GroundTiltType.None)]
		[InlineData("Skeleton", Character.GroundTiltType.None)]
		[InlineData("Draugr", Character.GroundTiltType.None)]
		[InlineData("Fenring", Character.GroundTiltType.None)]
		[InlineData("Goblin", Character.GroundTiltType.None)]
		[InlineData("Goblin_Gem", Character.GroundTiltType.Pitch)]
		[InlineData("Dverger", Character.GroundTiltType.None)]
		[InlineData("Charred_Melee", Character.GroundTiltType.None)]
		public void ThoseOnTwoLegsAreNot(string prefab, Character.GroundTiltType tilt)
		{
			Assert.False(AnimalCheck.IsAnimal(prefab.GetStableHashCode(), tilt, false));
		}
	}
}
