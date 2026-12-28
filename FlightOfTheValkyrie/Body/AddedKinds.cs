using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// The kinds of valkyrie other mods add (see ValkyrieApi.AddKind), each a copy of the valkyrie's prefab that its mod
	/// changes
	/// </summary>
	internal class AddedKinds
	{
		/// <summary>
		/// A kind another mod adds
		/// </summary>
		internal class Kind
		{
			/// <summary>
			/// Its prefab's name, and what changes the copy into it
			/// </summary>
			public string PrefabName;
			public Action<GameObject> Change;

			/// <summary>
			/// Its prefab, once it's built, and whether it couldn't be
			/// </summary>
			public GameObject Prefab;
			public bool Failed;
		}

		/// <summary>
		/// The kinds, in the order they were added
		/// </summary>
		public readonly List<Kind> All = new List<Kind>();

		/// <summary>
		/// Adds a kind
		/// </summary>
		/// <param name="prefabName">Its prefab's name</param>
		/// <param name="change">Changes a copy of the valkyrie's prefab into it</param>
		/// <returns>Why it can't be added, or null once it's added</returns>
		public string Add(string prefabName, Action<GameObject> change)
		{
			if (string.IsNullOrEmpty(prefabName))
			{
				return("it has no prefab name");
			}
			if (!prefabName.All((char letter) => char.IsLetterOrDigit(letter) || letter == '_'))
			{
				// The game cuts a prefab's name off at a space or a parenthesis
				return("its prefab name can only have letters, digits and underscores");
			}
			if (prefabName == ValkyriePrefab.PrefabName || prefabName == ValkyrieCorpse.PrefabName || Has(prefabName))
			{
				return("there's already a prefab with its name");
			}
			if (change == null)
			{
				return("nothing changes it from the usual valkyrie");
			}
			All.Add(new Kind { PrefabName = prefabName, Change = change });
			return(null);
		}

		/// <summary>
		/// Checks whether a prefab is one of the kinds
		/// </summary>
		/// <param name="prefabName">The prefab's name</param>
		/// <returns>True when it is</returns>
		public bool Has(string prefabName)
		{
			return(All.Exists((Kind kind) => kind.PrefabName == prefabName));
		}

		/// <summary>
		/// Lists the kinds' prefab names
		/// </summary>
		/// <returns>The names</returns>
		public List<string> Names()
		{
			return(All.ConvertAll((Kind kind) => kind.PrefabName));
		}

		/// <summary>
		/// Lists the prefab names of the kinds that were built, which are the ones in the world
		/// </summary>
		/// <returns>The names</returns>
		public List<string> BuiltNames()
		{
			return(All.FindAll((Kind kind) => kind.Prefab != null).ConvertAll((Kind kind) => kind.PrefabName));
		}

		/// <summary>
		/// Compares a joining player's kinds with the server's, whatever order they were added in
		/// </summary>
		/// <param name="server">The server's kinds</param>
		/// <param name="client">The player's kinds</param>
		/// <returns>What the player is told, naming each kind only one of them has, or null when they're the same</returns>
		public static string Difference(ICollection<string> server, ICollection<string> client)
		{
			string[] missing = server.Except(client).ToArray();
			string[] extra = client.Except(server).ToArray();
			List<string> problems = new List<string>();
			if (missing.Length > 0)
			{
				problems.Add("This server requires the mod that adds " + string.Join(", ", missing) + ", and you don't have it");
			}
			if (extra.Length > 0)
			{
				problems.Add("This server doesn't have the mod that adds " + string.Join(", ", extra) + ", and you do");
			}
			return(((problems.Count > 0) ? string.Join("\n", problems) : null));
		}
	}
}
