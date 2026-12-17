namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which spawners the Vikings take out, by the faction of the creatures they spawn
	/// </summary>
	public class HostileSpawnersTests
	{
		/// <summary>
		/// Checks that a spawner of monsters counts as hostile, and one of animals, the Dvergr's side, like the Bog
		/// Witch's Kvastur, or the players' side doesn't
		/// </summary>
		/// <param name="faction">The spawned creatures' faction</param>
		/// <param name="hostile">Whether the spawner counts as hostile</param>
		[Theory]
		[InlineData(Character.Faction.ForestMonsters, true)]
		[InlineData(Character.Faction.Undead, true)]
		[InlineData(Character.Faction.Demon, true)]
		[InlineData(Character.Faction.MountainMonsters, true)]
		[InlineData(Character.Faction.PlainsMonsters, true)]
		[InlineData(Character.Faction.MistlandsMonsters, true)]
		[InlineData(Character.Faction.DeepNorth, true)]
		[InlineData(Character.Faction.Players, false)]
		[InlineData(Character.Faction.AnimalsVeg, false)]
		[InlineData(Character.Faction.Dverger, false)]
		[InlineData(Character.Faction.PlayerSpawned, false)]
		[InlineData(Character.Faction.TrainingDummy, false)]
		public void SpawnersOfMonstersAreHostile(Character.Faction faction, bool hostile)
		{
			Assert.Equal(hostile, HostileSpawners.IsHostile(faction));
		}
	}
}
