namespace VikingVillages
{
	/// <summary>
	/// Notes a viking's death everywhere Viking Villages keeps track of one - its village bringing another in its place
	/// and remembering its name, a city handing on its place, the watch it kept, the joker it was, the village a
	/// traveler visits, the rest of a Dvergr envoy, the cart it took along on the road and the mods told of it (see
	/// VikingApi.Died)
	/// </summary>
	internal static class VikingDeaths
	{
		/// <summary>
		/// Notes a creature's death, on the client that owns it, while its ZDO still notes its village - each part
		/// leaving alone a creature that isn't its kind of viking
		/// </summary>
		/// <param name="creature">The creature dying</param>
		public static void Note(Character creature)
		{
			VillageRespawn.OnVikingDeath(creature);
			VillageWatch.OnVikingDeath(creature);
			VillageFallen.OnVikingDeath(creature);
			VillageJoker.OnVikingDeath(creature);
			Traveler.OnDeath(creature);
			Envoy.OnDeath(creature);
			RoadCarts.OnVikingDeath(creature);
			VikingApi.OnDied(creature);
		}
	}
}
