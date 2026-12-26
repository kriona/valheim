using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The names of the game's Dvergr - its rogues, the Ashlands' among them, and its mages, but not the Deep North's
	/// imprisoned Dvergr, who keep the game's name, or the Dvergr vikings, who have vikings' names - and the players each
	/// knows. A Dvergr is given its name the first time a player talks to it, and tells them (see
	/// DvergrTalk), and from then on its name shows to them in place of the game's, with what it is after it (see
	/// HoverName). A city's Ambassador keeps the name it had on its last visit (see EnvoyAmbassador)
	/// </summary>
	internal static class DvergrNames
	{
		/// <summary>
		/// On one of the game's Dvergr, its name, and the players it knows - their count, then each player's ID, the one
		/// it met longest ago first (see KnownPlayers)
		/// </summary>
		public static readonly int NameKey = "kriona.VikingVillages.dvergrName".GetStableHashCode();
		public static readonly int KnownKey = "kriona.VikingVillages.dvergrKnown".GetStableHashCode();

		/// <summary>
		/// The most players a Dvergr knows - meeting another forgets the one it met longest ago
		/// </summary>
		internal const int KnownMax = 64;

		/// <summary>
		/// The start of the names of the prefabs of the Dvergr's mages
		/// </summary>
		private const string MagePrefix = "DvergerMage";

		/// <summary>
		/// The prefab of the Deep North's imprisoned Dvergr, who keep the game's name and lines
		/// </summary>
		private const string ImprisonedPrefab = "DvergerDeepNorth";

		/// <summary>
		/// What shows after a Dvergr's name, by what it is - so a mage and a rogue are still told apart by name alone
		/// </summary>
		internal const string MageMark = "(Mage)";
		internal const string RogueMark = "(Rogue)";

		/// <summary>
		/// The names the game's Dvergr are given - the dwarves of the old poems and sagas, leaving out the names vikings
		/// are given and those of the legends and the game's own world
		/// </summary>
		internal static readonly string[] Names =
		{
			"Ái", "Alfrigg", "Alfrikr", "Alius", "Alþjófr", "Án", "Ánarr", "Atvarðr", "Aurvangr", "Austri", "Báfurr", "Bári",
			"Berling", "Bifurr", "Bildr", "Billingr", "Bláinn", "Blindviðr", "Blôvurr", "Bömburr", "Brísingr", "Brokkr",
			"Brúni", "Búinn", "Buri", "Dáinn", "Dáni", "Darri", "Dellingr", "Dolgr", "Dólgþrasir", "Dóri", "Draupnir", "Dúfr",
			"Duneyrr", "Duraþrór", "Durinn", "Dúrnir", "Dvalinn", "Eggmóinn", "Eikinskjaldi", "Eitri", "Fáinn", "Fár",
			"Farli", "Fíli", "Fjǫlsviðr", "Fǫrvi", "Frægr", "Frár", "Fríðr", "Frosti", "Fullangr", "Fundinn", "Gandálfr",
			"Galar", "Ginnarr", "Glói", "Gloni", "Gollmævill", "Grer", "Gud", "Gustr", "Hanarr", "Hár", "Haugspori", "Hepti",
			"Heptifili", "Heri", "Herrauðr", "Herriðr", "Hildingr", "Hleðjolfr", "Hlévangr", "Hljóðolfr", "Hornbori", "Horr",
			"Hreiðmarr", "Hugstari", "Iri", "Ívaldi", "Jaki", "Jari", "Kili", "Líðskjalfr", "Litr", "Ljómi", "Lofarr",
			"Lóinn", "Lóni", "Miðvið", "Mjöðvitnir", "Mjǫklituð", "Moinn", "Mondull", "Mótsognir", "Nabbi", "Næfr", "Náinn",
			"Nali", "Nár", "Nefi", "Niði", "Nípingr", "Norðri", "Nóri", "Nýi", "Nýr", "Nýráðr", "Óinn", "Olius", "Ǫlni",
			"Ónn", "Óri", "Ótr", "Patti", "Ráðspakr", "Ráðsviðr", "Regin", "Rekkr", "Siarr", "Skávær", "Skafiðr", "Skirfir",
			"Suðri", "Svíurr", "Þekkr", "Tigvi", "Þjóðrœrir", "Þjórr", "Þolinn", "Þorin", "Þrasir", "Þrór", "Túta", "Uni",
			"Úri", "Varr", "Veggr", "Veigr", "Vestri", "Viðr", "Vífir", "Viggr", "Vigr", "Vindálfr", "Virwir", "Vitr",
			"Yngvi"
		};

		/// <summary>
		/// The names of the Dvergr women who wear Hildir's model as a wandering trader (see DvergrTraderLook), since the
		/// old poems name no dwarf women - women's names of the old sagas and the settlers' book, in their old spellings,
		/// leaving out the names vikings are given and those of the legends
		/// </summary>
		internal static readonly string[] WomenNames =
		{
			"Álfgerðr", "Arngunnr", "Ásgerðr", "Bjartey", "Dýrfinna", "Geirhildr", "Gjaflaug", "Gullbrá", "Hróðný",
			"Ingveldr", "Járngerðr", "Ketilbjǫrg", "Ljótunn", "Málmfríðr", "Óttkatla", "Rúna", "Þorgríma", "Þórelfr",
			"Úlfeiðr", "Vélaug"
		};

		/// <summary>
		/// Checks whether a creature is one of the game's Dvergr who are named and talked to - a rogue or a mage, and not
		/// an imprisoned Dvergr or a Dvergr viking
		/// </summary>
		/// <param name="character">The creature, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsGameDvergr(Character character)
		{
			if (character == null || character is LivingVikingBody)
			{
				return(false);
			}
			string prefab = Utils.GetPrefabName(character.gameObject);
			return(DvergrVikingSpawnRules.IsDvergrName(prefab) && !IsImprisoned(prefab));
		}

		/// <summary>
		/// Checks whether a prefab is the Deep North's imprisoned Dvergr
		/// </summary>
		/// <param name="prefab">The prefab's name, or null</param>
		/// <returns>True when it is</returns>
		internal static bool IsImprisoned(string prefab)
		{
			return(prefab == ImprisonedPrefab);
		}

		/// <summary>
		/// Checks whether a prefab is one of the Dvergr's mages - fire, ice, support or the plain one
		/// </summary>
		/// <param name="prefab">The prefab's name</param>
		/// <returns>True when it is</returns>
		internal static bool IsMagePrefab(string prefab)
		{
			return(prefab != null && prefab.StartsWith(MagePrefix, System.StringComparison.Ordinal));
		}

		/// <summary>
		/// Checks whether a prefab is one of the Ashlands' Dvergr, its rogue or its mage, who have lines of their own (see
		/// AshlandsDvergrSpeech)
		/// </summary>
		/// <param name="prefab">The prefab's name</param>
		/// <returns>True when it is</returns>
		internal static bool IsAshlandsPrefab(string prefab)
		{
			return(prefab == Envoy.AshlandsRoguePrefab || prefab == AshlandsMage.PrefabName);
		}

		/// <summary>
		/// Gets a Dvergr's name as it shows to a player who knows it - its name and what it is after it
		/// </summary>
		/// <param name="name">Its name</param>
		/// <param name="mage">Whether it's a mage, rather than a rogue</param>
		/// <returns>The name, like "Brokkr (Mage)"</returns>
		internal static string HoverName(string name, bool mage)
		{
			return(name + " " + (mage ? MageMark : RogueMark));
		}

		/// <summary>
		/// Gets a Dvergr's name
		/// </summary>
		/// <param name="zdo">Its ZDO, or null</param>
		/// <returns>The name, or "" while it has none</returns>
		public static string Get(ZDO zdo)
		{
			return((zdo != null) ? zdo.GetString(NameKey) : "");
		}

		/// <summary>
		/// Checks whether a Dvergr knows a player - it has told them its name
		/// </summary>
		/// <param name="zdo">Its ZDO, or null</param>
		/// <param name="playerId">The player's ID</param>
		/// <returns>True when it does</returns>
		public static bool Knows(ZDO zdo, long playerId)
		{
			return(zdo != null && KnownPlayers.Read(zdo.GetByteArray(KnownKey)).Contains(playerId));
		}

		/// <summary>
		/// Notes that a Dvergr knows a player, on the client that owns it, forgetting the one it met longest ago once it
		/// knows KnownMax
		/// </summary>
		/// <param name="zdo">Its ZDO, owned by this client</param>
		/// <param name="playerId">The player's ID</param>
		public static void Meet(ZDO zdo, long playerId)
		{
			List<long> known = KnownPlayers.Read(zdo.GetByteArray(KnownKey));
			if (AddKnown(known, playerId, KnownMax))
			{
				zdo.Set(KnownKey, KnownPlayers.Write(known));
			}
		}

		/// <summary>
		/// Adds a player to the ones known, forgetting the one met longest ago once there are more than the most
		/// </summary>
		/// <param name="known">The players known, the one met longest ago first, added to</param>
		/// <param name="playerId">The player's ID</param>
		/// <param name="most">The most players known</param>
		/// <returns>False when the player was known already, and nothing changed</returns>
		internal static bool AddKnown(List<long> known, long playerId, int most)
		{
			if (known.Contains(playerId))
			{
				return(false);
			}
			known.Add(playerId);
			while (known.Count > most)
			{
				known.RemoveAt(0);
			}
			return(true);
		}

		/// <summary>
		/// Gives a Dvergr a name when it has none, on the client that owns it - one no other Dvergr loaded here goes by,
		/// while there are any left, and a woman's for a trader wearing Hildir's model (see WomenNames)
		/// </summary>
		/// <param name="dvergr">The Dvergr, owned by this client</param>
		public static void GiveName(Character dvergr)
		{
			ZDO zdo = ((dvergr != null && dvergr.m_nview != null && dvergr.m_nview.IsValid()) ? dvergr.m_nview.GetZDO() : null);
			if (zdo == null || Get(zdo).Length > 0)
			{
				return;
			}
			zdo.Set(NameKey, Pick((zdo.GetInt(Merchant.ModelKey, Merchant.NoModel) == Merchant.HildirModel) ? WomenNames : Names, TakenNames(), Random.value));
		}

		/// <summary>
		/// Gathers the names of the Dvergr loaded on this client
		/// </summary>
		/// <returns>The names</returns>
		public static HashSet<string> TakenNames()
		{
			HashSet<string> taken = new HashSet<string>();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (IsGameDvergr(character) && character.m_nview != null && character.m_nview.IsValid())
				{
					string name = Get(character.m_nview.GetZDO());
					if (name.Length > 0)
					{
						taken.Add(name);
					}
				}
			}
			return(taken);
		}

		/// <summary>
		/// Picks a name, each as likely, from those not taken - or from them all once every one is taken
		/// </summary>
		/// <param name="names">The names</param>
		/// <param name="taken">The names taken</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The name</returns>
		internal static string Pick(IList<string> names, ICollection<string> taken, float roll)
		{
			List<string> free = new List<string>();
			foreach (string name in names)
			{
				if (!taken.Contains(name))
				{
					free.Add(name);
				}
			}
			IList<string> from = ((free.Count > 0) ? free : names);
			return(from[Envoy.PickIndex(from.Count, roll)]);
		}
	}
}
