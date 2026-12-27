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
	/// Only the client that runs the city hands a place on, so two clients never pick the same viking to marry. An
	/// unmarried dead viking's is handed on at once while that client has the city loaded, and otherwise noted on the
	/// city's anchor until it next looks after the city. A married one is noted there wherever it died, and its place
	/// handed on once CoupleWait has passed and no raid is on, so a spouse who dies in the same fight, raid or quest is
	/// settled together with it (see TakeCouple). One whose spouse isn't in the city then stays noted, until the spouse is
	/// back or dies as well
	/// </remarks>
	internal static class CityDeaths
	{
		/// <summary>
		/// On a city's anchor, its dead still to be settled
		/// </summary>
		private static readonly int DeadKey = "kriona.VikingVillages.cityDead".GetStableHashCode();

		/// <summary>
		/// The RPC every client is sent a city's dead by, with where the city's anchor stands and the dead viking's ZDO, for
		/// the anchor's owner to hand on their places or note them
		/// </summary>
		private const string DeadRpc = Plugin.PluginGuid + ".CityDead";

		/// <summary>
		/// The most dead a city keeps, the latest to die
		/// </summary>
		internal const int MaxKept = 32;

		/// <summary>
		/// How long a married viking's place waits to be handed on, in case its spouse dies too, in seconds
		/// </summary>
		internal const float CoupleWait = 180f;

		/// <summary>
		/// What a city needs to know of a dead viking of it - its profession, kind and people, its name as it's shown, the
		/// tags of it and of its spouse, or 0 for none (see ZdoLink), when its death was noted, in ZNet time ticks, and
		/// whether its place has been handed on
		/// </summary>
		internal struct Dead
		{
			public CityProfessions.Profession Profession;
			public bool NPC;
			public bool Dvergr;
			public string Name;
			public long Tag;
			public long SpouseTag;
			public long Time;
			public bool HandedOn;
		}

		/// <summary>
		/// Registers the RPC with a world's routed RPC
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<Vector3, ZDOID, ZPackage>(DeadRpc, OnDead);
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
				NPC = VikingCore.IsNPCPrefab(viking.GetPrefab()),
				Dvergr = PCDvergr.Is(viking),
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
				NPC = VikingCore.IsNPCPrefab(VillageDeparted.PrefabIn(values)),
				Dvergr = VikingCore.IsVillageDvergrPrefab(VillageDeparted.PrefabIn(values)),
				Name = name,
				Tag = ZdoLink.CarriedTag(values),
				SpouseTag = CityMarriage.Spouse.TagOn(values)
			});
		}

		/// <summary>
		/// Has a city's anchor's owner hand on a dead viking's place (see OnDead). Does nothing for a viking that isn't a
		/// city's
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
			dead.Time = NetTime.Now();
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, DeadRpc, farm, ((body != null) ? body.m_uid : ZDOID.None), new ZPackage(Encode(new List<Dead> { dead })));
		}

		/// <summary>
		/// Checks whether a dead viking's place is handed on at once where the city is loaded - when the viking was
		/// unmarried, or the city is still getting its first vikings, who fill any place left empty as they come
		/// </summary>
		/// <param name="dead">The dead viking</param>
		/// <param name="populated">Whether the city has had every viking it starts with</param>
		/// <returns>True when it is</returns>
		internal static bool AtOnce(Dead dead, bool populated)
		{
			return(!dead.HandedOn && (dead.SpouseTag == 0L || !populated));
		}

		/// <summary>
		/// Hands on the places of a city's dead at once when this client owns its anchor (see AtOnce), noting on the anchor
		/// those that wait (see Settle) - or, on the server, when no one owns it, taking it over
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="farm">Where the city's anchor stands</param>
		/// <param name="bodyId">The dead viking's ZDO, or none when it died out of the world</param>
		/// <param name="pkg">The dead (see Encode)</param>
		private static void OnDead(long sender, Vector3 farm, ZDOID bodyId, ZPackage pkg)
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
			Village village = Village.ForFarm(farm);
			ZDO body = ZDOMan.instance.GetZDO(bodyId);
			List<Dead> kept = Decode(anchor.GetByteArray(DeadKey));
			bool noted = false;
			foreach (Dead one in Decode(pkg.GetArray()))
			{
				Dead dead = one;
				if (village != null && AtOnce(dead, anchor.GetBool(VillageRespawn.PopulatedKey)))
				{
					dead.HandedOn = true;
					if (CitySuccession.OnDeath(village, dead, body))
					{
						continue;
					}
				}
				Note(kept, dead);
				noted = true;
				Plugin.Log.LogInfo("City: noted that " + Label(dead) + ", " + CityProfessions.NameWithArticle(dead.Profession) + ", died" + (dead.HandedOn ? " while their spouse is away" : ", their place still to be handed on"));
			}
			if (noted)
			{
				anchor.Set(DeadKey, Encode(kept));
			}
		}

		/// <summary>
		/// Settles a city's dead noted on its anchor, as the city is looked after (see VillageRespawn.Update) - the couples
		/// who both died together, then the places of the others once they've waited long enough (see Waits), and having
		/// those back from a quest hear that their spouse died. A wedding is called off as soon as one of its couple is
		/// among the dead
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
			foreach (Dead dead in waiting)
			{
				CityCelebration.CallOffWeddingOf(village, dead.Tag);
			}
			while (TakeCouple(waiting, out Dead first, out Dead second))
			{
				changed = true;
				CitySuccession.OnCoupleDeath(village, first, second);
			}
			long now = NetTime.Now();
			bool raid = VillageRaids.On(village);
			foreach (Dead one in waiting)
			{
				Dead dead = one;
				bool settled;
				if (Waits(dead, now, raid))
				{
					settled = false;
				}
				else if (dead.HandedOn)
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
		/// Checks whether any place of a city's dead is still to be handed on, so no new viking comes to take it first
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>True when one is</returns>
		public static bool AnyWaiting(Village village)
		{
			return(Decode(village.Zdo.GetByteArray(DeadKey)).Exists((Dead dead) => !dead.HandedOn));
		}

		/// <summary>
		/// Checks whether a dead viking's place waits to be handed on, in case its spouse dies too - a married one's, for
		/// CoupleWait after its death and until no raid is on
		/// </summary>
		/// <param name="dead">The dead viking</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		/// <param name="raid">Whether a raid is on at the city</param>
		/// <returns>True while it waits</returns>
		internal static bool Waits(Dead dead, long now, bool raid)
		{
			return(!dead.HandedOn && dead.SpouseTag != 0L && (raid || now - dead.Time < NetTime.Ticks(CoupleWait)));
		}

		/// <summary>
		/// Checks whether two of a city's dead were a couple whose places are settled together - neither's handed on yet,
		/// or only that of the Jarl's spouse, which is left empty until a new viking comes
		/// </summary>
		/// <param name="one">One of them</param>
		/// <param name="other">The other</param>
		/// <returns>True when they were</returns>
		internal static bool DiedTogether(Dead one, Dead other)
		{
			if (!ZdoLinkRules.Matches(one.SpouseTag, other.Tag) && !ZdoLinkRules.Matches(other.SpouseTag, one.Tag))
			{
				return(false);
			}
			return((!one.HandedOn && (!other.HandedOn || one.Profession == CityProfessions.Profession.Jarl)) || (!other.HandedOn && other.Profession == CityProfessions.Profession.Jarl));
		}

		/// <summary>
		/// Takes the first couple who died together out of a city's dead (see DiedTogether)
		/// </summary>
		/// <param name="waiting">The city's dead, changed</param>
		/// <param name="first">One of the couple</param>
		/// <param name="second">The other</param>
		/// <returns>False when there's none</returns>
		internal static bool TakeCouple(List<Dead> waiting, out Dead first, out Dead second)
		{
			for (int i = 0; i < waiting.Count; i++)
			{
				for (int j = i + 1; j < waiting.Count; j++)
				{
					if (DiedTogether(waiting[i], waiting[j]))
					{
						first = waiting[i];
						second = waiting[j];
						waiting.RemoveAt(j);
						waiting.RemoveAt(i);
						return(true);
					}
				}
			}
			first = default(Dead);
			second = default(Dead);
			return(false);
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
				pkg.Write(one.Dvergr);
				pkg.Write(one.Name);
				pkg.Write(one.Tag);
				pkg.Write(one.SpouseTag);
				pkg.Write(one.Time);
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
					dead.Add(new Dead { Profession = (CityProfessions.Profession)pkg.ReadInt(), NPC = pkg.ReadBool(), Dvergr = pkg.ReadBool(), Name = pkg.ReadString(), Tag = pkg.ReadLong(), SpouseTag = pkg.ReadLong(), Time = pkg.ReadLong(), HandedOn = pkg.ReadBool() });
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
