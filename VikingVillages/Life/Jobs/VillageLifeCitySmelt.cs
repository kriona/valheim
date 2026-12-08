using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// A city's Smith smelting the ore its chests hold and keeping its coal stocked (see SmeltJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The Smith's chests of metals and of coal, by their roles' names
		/// </summary>
		private static readonly string MetalChest = CityHomes.SmithName + ":1";
		private static readonly string CoalChest = CityHomes.SmithName + ":0";

		/// <summary>
		/// Finds smelting for a city's Smith beyond the city's goal - each metal the Smith's metal chest keeps that's
		/// smelted from ore the city's chests hold, while that chest has room for it, then coal while the coal chest has
		/// room and the Storage Hall's wood chest is at least half full (see CityWoodToSpare), so the shops' wood comes
		/// first
		/// </summary>
		/// <returns>The job, or null when there's nothing to smelt or no smelter free</returns>
		private Job FindCitySmeltWork()
		{
			if (village == null || !village.IsCity() || OtherDoing(SmeltingKey))
			{
				return(null);
			}
			ResourceBook book = ResourceBookGame.Get();
			if (book == null)
			{
				return(null);
			}
			List<Container> chests = UsableChests();
			CityChests.Kept[] metals = CityChests.RoleFrom(MetalChest);
			foreach (CityChests.Kept kept in metals ?? new CityChests.Kept[0])
			{
				ResourceSource source = SmeltSource(book, kept.Item);
				if (source == null || CraftStock(source.From, chests) <= 0)
				{
					continue;
				}
				int room = RoleRoom(MetalChest, kept.Item, chests);
				Job smelt = ((room > 0 && room != int.MaxValue) ? FindSmeltWork(source, room) : null);
				if (smelt != null)
				{
					return(smelt);
				}
			}
			ResourceSource coal = SmeltSource(book, "Coal");
			int coalRoom = RoleRoom(CoalChest, "Coal", chests);
			if (coal != null && coalRoom > 0 && coalRoom != int.MaxValue && CityWoodToSpare(chests))
			{
				return(FindSmeltWork(coal, coalRoom));
			}
			return(null);
		}

		/// <summary>
		/// Finds how an item is smelted, from the resource book
		/// </summary>
		/// <param name="book">The resource book</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>The smelt, or null when it isn't smelted</returns>
		private static ResourceSource SmeltSource(ResourceBook book, string item)
		{
			List<ResourceSource> sources = book.SourcesOf(item);
			return((sources != null) ? sources.Find((ResourceSource source) => source.Kind == SourceKind.Smelt && source.From != null) : null);
		}

		/// <summary>
		/// Checks whether a city has wood to spare for coal - its Storage Hall's own wood chest at least half full, so it
		/// holds at least as much as it has room for
		/// </summary>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <returns>True when it does</returns>
		private bool CityWoodToSpare(List<Container> chests)
		{
			Container store = chests.Find(WoodStoreChest);
			ItemDrop.ItemData wood = ItemOf("Wood");
			if (store == null || wood == null)
			{
				return(false);
			}
			int held = CityChests.Held(store, "Wood");
			return(held > 0 && held >= CityChests.RoomIn(CityChests.KeepsOf(store), store, wood));
		}
	}
}
