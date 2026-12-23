using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The dead of a city whose places are to be handed on (see CitySuccession), wherever they died - at home, on a
	/// quest off screen, or past the sea with the city not loaded - and those whose widow or widower is out on a quest,
	/// who hears of it once they're home
	/// </summary>
	/// <remarks>
	/// A dead viking's place is handed on at once where its city is loaded. One who died where it isn't is noted on the
	/// city's anchor, for the client that runs the city to hand on as it next looks after it. One whose spouse isn't in
	/// the city is noted there too, until the spouse is back or dies as well
	/// </remarks>
	internal static class CityDeaths
	{
		/// <summary>
		/// On a city's anchor, its dead still to be settled
		/// </summary>
		private static readonly int DeadKey = "kriona.VikingVillages.cityDead".GetStableHashCode();

		/// <summary>
		/// The RPC every client is sent a city's dead by, with where the city's anchor stands, for its owner to note
		/// </summary>
		private const string DeadRpc = Plugin.PluginGuid + ".CityDead";

		/// <summary>
		/// The most dead a city keeps, the latest to die
		/// </summary>
		internal const int MaxKept = 32;

		/// <summary>
		/// What a city needs to know of a dead viking of it - its profession and kind, its name as it's shown, the tags of
		/// it and of its spouse, or 0 for none (see ZdoLink), and whether its place has been handed on
		/// </summary>
		internal struct Dead
		{
			public CityProfessions.Profession Profession;
			public bool NPC;
			public string Name;
			public long Tag;
			public long SpouseTag;
			public bool HandedOn;
		}

		/// <summary>
		/// Registers the RPC with a world's routed RPC
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<Vector3, ZPackage>(DeadRpc, OnDead);
		}

		/// <summary>
		/// Reads what a city needs to know of a dead viking from its ZDO
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <returns>The dead viking</returns>
		public static Dead Of(ZDO viking)
		{
			return(new Dead
			{
				Profession = CityProfessions.OwnOf(viking),
				NPC = (viking.GetPrefab() == VikingCore.NPCPrefabHash),
				Name = VikingNames.Get(viking),
				Tag = ZdoLink.CarriedTag(viking),
				SpouseTag = CityMarriage.Spouse.TagOn(viking)
			});
		}

		/// <summary>
		/// Reads what a city needs to know of a dead viking from the values it was kept as while out of the world
		/// </summary>
		/// <param name="values">The values (see VillageDeparted.Decode)</param>
		/// <param name="name">Its name as it's shown, or ""</param>
		/// <returns>The dead viking</returns>
		internal static Dead Of(VillageDeparted.VikingValues values, string name)
		{
			KeyValuePair<int, int> profession = values.Ints.Find((KeyValuePair<int, int> entry) => entry.Key == CityProfessions.ProfessionKey);
			return(new Dead
			{
				Profession = (CityProfessions.Profession)profession.Value,
				NPC = (VillageDeparted.PrefabIn(values) == VikingCore.NPCPrefabHash),
				Name = name,
				Tag = ZdoLink.CarriedTag(values),
				SpouseTag = CityMarriage.Spouse.TagOn(values)
			});
		}

		/// <summary>
		/// Has a city hand on a dead viking's place - at once when the city is loaded here, and otherwise by its anchor's
		/// owner, who also hears of one whose spouse is away. Does nothing for a viking that isn't a city's
		/// </summary>
		/// <param name="farm">Where the city's anchor stands</param>
		/// <param name="village">The city, or null when it isn't loaded here</param>
		/// <param name="dead">The dead viking</param>
		/// <param name="body">Its ZDO, or null when it died out of the world</param>
		public static void OnDeath(Vector3 farm, Village village, Dead dead, ZDO body)
		{
			if (dead.Profession == CityProfessions.Profession.None || (village != null && !village.IsCity()))
			{
				return;
			}
			if (village != null)
			{
				dead.HandedOn = true;
				if (CitySuccession.OnDeath(village, dead, body))
				{
					return;
				}
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, DeadRpc, farm, new ZPackage(Encode(new List<Dead> { dead })));
		}

		/// <summary>
		/// Notes a city's dead on its anchor when this client owns it - or, on the server, when no one does, taking it
		/// over to note them
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="farm">Where the city's anchor stands</param>
		/// <param name="pkg">The dead (see Encode)</param>
		private static void OnDead(long sender, Vector3 farm, ZPackage pkg)
		{
			ZDO anchor = VillageRespawn.FindGenerator(farm);
			if (anchor == null || !CityAnchor.IsAnchor(anchor.GetPrefab()))
			{
				return;
			}
			if (!anchor.IsOwner())
			{
				if (!ZNet.instance.IsServer() || anchor.HasOwner())
				{
					return;
				}
				anchor.SetOwner(ZDOMan.GetSessionID());
			}
			List<Dead> kept = Decode(anchor.GetByteArray(DeadKey));
			foreach (Dead dead in Decode(pkg.GetArray()))
			{
				Note(kept, dead);
				Plugin.Log.LogInfo("City: noted that " + Label(dead) + ", " + CityProfessions.NameWithArticle(dead.Profession) + ", died" + (dead.HandedOn ? " while their spouse is away" : " far from the city"));
			}
			anchor.Set(DeadKey, Encode(kept));
		}

		/// <summary>
		/// Settles a city's dead noted on its anchor, as the city is looked after (see VillageRespawn.Update) - handing on
		/// the places of those who died where it wasn't loaded, and having those back from a quest hear that their spouse
		/// died
		/// </summary>
		/// <param name="village">The village, whose anchor this client owns</param>
		/// <param name="vikings">Its vikings' ZDOs</param>
		public static void Settle(Village village, List<ZDO> vikings)
		{
			byte[] bytes = (village.IsCity() ? village.Zdo.GetByteArray(DeadKey) : null);
			if (bytes == null || bytes.Length == 0)
			{
				return;
			}
			List<Dead> waiting = Decode(bytes);
			List<Dead> kept = new List<Dead>();
			bool changed = false;
			foreach (Dead one in waiting)
			{
				Dead dead = one;
				bool settled;
				if (dead.HandedOn)
				{
					ZDO spouse = vikings.Find((ZDO zdo) => CityMarriage.Spouse.PointsAt(zdo, dead.Tag));
					settled = (spouse != null);
					if (settled)
					{
						CitySuccession.OnWidowedHome(village, dead, spouse);
					}
				}
				else
				{
					changed = true;
					dead.HandedOn = true;
					settled = CitySuccession.OnDeath(village, dead, null);
				}
				if (!settled)
				{
					Note(kept, dead);
				}
			}
			if (changed || kept.Count != waiting.Count)
			{
				village.Zdo.Set(DeadKey, Encode(kept));
			}
		}

		/// <summary>
		/// Adds a dead viking to a city's dead - or, when its spouse is among them and both their places are handed on,
		/// takes the spouse out, as neither is left to hear of the other. Keeps the latest MaxKept to be added
		/// </summary>
		/// <param name="kept">The city's dead, changed</param>
		/// <param name="dead">The dead viking</param>
		internal static void Note(List<Dead> kept, Dead dead)
		{
			if (dead.HandedOn && kept.RemoveAll((Dead other) => other.HandedOn && ZdoLinkRules.Matches(other.SpouseTag, dead.Tag)) > 0)
			{
				return;
			}
			kept.Add(dead);
			if (kept.Count > MaxKept)
			{
				kept.RemoveRange(0, kept.Count - MaxKept);
			}
		}

		/// <summary>
		/// Names a dead viking for the log
		/// </summary>
		/// <param name="dead">The dead viking</param>
		/// <returns>Its name, or "a viking" when it had none</returns>
		internal static string Label(Dead dead)
		{
			return((dead.Name.Length > 0) ? dead.Name : "a viking");
		}

		/// <summary>
		/// Writes a city's dead as bytes
		/// </summary>
		/// <param name="dead">The dead</param>
		/// <returns>The bytes</returns>
		internal static byte[] Encode(List<Dead> dead)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(dead.Count);
			foreach (Dead one in dead)
			{
				pkg.Write((int)one.Profession);
				pkg.Write(one.NPC);
				pkg.Write(one.Name);
				pkg.Write(one.Tag);
				pkg.Write(one.SpouseTag);
				pkg.Write(one.HandedOn);
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads a city's dead from the bytes they're written as (see Encode)
		/// </summary>
		/// <param name="bytes">The bytes, or null</param>
		/// <returns>The dead, none when there are none or they can't be read</returns>
		internal static List<Dead> Decode(byte[] bytes)
		{
			List<Dead> dead = new List<Dead>();
			if (bytes == null || bytes.Length == 0)
			{
				return(dead);
			}
			try
			{
				ZPackage pkg = new ZPackage(bytes);
				int count = pkg.ReadInt();
				for (int i = 0; i < count; i++)
				{
					dead.Add(new Dead { Profession = (CityProfessions.Profession)pkg.ReadInt(), NPC = pkg.ReadBool(), Name = pkg.ReadString(), Tag = pkg.ReadLong(), SpouseTag = pkg.ReadLong(), HandedOn = pkg.ReadBool() });
				}
			}
			catch (System.Exception)
			{
				dead.Clear();
			}
			return(dead);
		}
	}
}
