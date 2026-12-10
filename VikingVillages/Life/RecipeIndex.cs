using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The game's recipes grouped by the prefab name of the item each makes, in ObjectDB's order, so looking up an
	/// item's recipes doesn't go through every recipe the game has. Grouped again whenever ObjectDB changes or its
	/// count of recipes does, as when another mod adds its own
	/// </summary>
	internal static class RecipeIndex
	{
		/// <summary>
		/// The recipes for each item's prefab name
		/// </summary>
		private static readonly Dictionary<string, List<Recipe>> byItem = new Dictionary<string, List<Recipe>>();

		/// <summary>
		/// What an item with no recipe gets, never added to
		/// </summary>
		private static readonly List<Recipe> none = new List<Recipe>();

		/// <summary>
		/// The ObjectDB and its count of recipes when they were last grouped
		/// </summary>
		private static ObjectDB indexedFor;
		private static int indexedCount = -1;

		/// <summary>
		/// Gets the recipes that make an item, in ObjectDB's order, whether the game has turned them on or not
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>The recipes, empty when there are none - not to be changed</returns>
		public static List<Recipe> For(string prefab)
		{
			ObjectDB db = ObjectDB.instance;
			if (db == null || prefab == null)
			{
				return(none);
			}
			if (!ReferenceEquals(db, indexedFor) || db.m_recipes.Count != indexedCount)
			{
				Index(db);
			}
			return(byItem.TryGetValue(prefab, out List<Recipe> recipes) ? recipes : none);
		}

		/// <summary>
		/// Groups an ObjectDB's recipes by the item each makes
		/// </summary>
		/// <param name="db">The ObjectDB</param>
		private static void Index(ObjectDB db)
		{
			byItem.Clear();
			foreach (Recipe recipe in db.m_recipes)
			{
				if (recipe == null || recipe.m_item == null)
				{
					continue;
				}
				string name = recipe.m_item.gameObject.name;
				if (!byItem.TryGetValue(name, out List<Recipe> recipes))
				{
					recipes = new List<Recipe>();
					byItem[name] = recipes;
				}
				recipes.Add(recipe);
			}
			indexedFor = db;
			indexedCount = db.m_recipes.Count;
		}
	}
}
