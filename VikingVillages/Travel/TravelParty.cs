using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a group of vikings setting out together can do on the road - the easiest biome among them, which the road
	/// keeps to and the village they go to is no harder than, the one with the best boat, which they all sail in, whether
	/// any of them carries something a portal won't take, like ore, how far the weakest swimmer among them swims,
	/// whether any of them pulls a cart, whether they all have a grappling hook, and how many of them are PC and NPC
	/// vikings, which a city needs places for (see CityJoining)
	/// </summary>
	internal class TravelParty
	{
		/// <summary>
		/// The easiest biome among them, and the one with the best boat, by VikingGear's order - the hardest, but for the
		/// Ashlands over the Deep North (see TravelTime.BetterBoat)
		/// </summary>
		public int Easiest;
		public int Hardest;

		/// <summary>
		/// Whether any of them carries something a portal won't take (see ItemDrop.ItemData.SharedData.m_teleportable)
		/// </summary>
		public bool Unteleportable;

		/// <summary>
		/// How far the weakest swimmer among them swims before its stamina runs out, in meters (see BoatRules.SwimMeters),
		/// or 0 when it isn't known, which lets the road swim across one square of water at a time (see
		/// TravelRoute.SwimSquares)
		/// </summary>
		public float SwimMeters;

		/// <summary>
		/// Whether any of them pulls a cart, so the road keeps off rough ground where it can (see CartRules.Rough)
		/// </summary>
		public bool Cart;

		/// <summary>
		/// Whether every one of them has a grappling hook, so the Mistlands slow them less (see UsesHooks)
		/// </summary>
		public bool Hooks;

		/// <summary>
		/// Whether their road is timed with grappling hooks - never while they pull a cart, which no hook gets up a cliff
		/// </summary>
		public bool UsesHooks
		{
			get
			{
				return(Hooks && !Cart);
			}
		}

		/// <summary>
		/// How many of them are PC vikings and how many NPC vikings, or 0 of each when it isn't known, which keeps them
		/// from setting out for a city
		/// </summary>
		public int PCs;
		public int NPCs;

		/// <summary>
		/// Where the village they're already on their way to stands, or zero when they aren't on the road
		/// </summary>
		public Vector3 GoingTo;

		/// <summary>
		/// Counts a viking of the party by its kind
		/// </summary>
		/// <param name="npc">Whether it's an NPC viking</param>
		public void Count(bool npc)
		{
			PCs += (npc ? 0 : 1);
			NPCs += (npc ? 1 : 0);
		}

		/// <summary>
		/// Notes how far a viking of the party swims - the first one noted setting it, and each after only shortening it
		/// </summary>
		/// <param name="meters">How far it swims, in meters</param>
		/// <param name="first">Whether it's the first one noted</param>
		public void AddSwimmer(float meters, bool first)
		{
			SwimMeters = (first ? meters : System.Math.Min(SwimMeters, meters));
		}

		/// <summary>
		/// Notes whether a viking of the party has a grappling hook - the first one noted setting it, and any after
		/// without one leaving the party without
		/// </summary>
		/// <param name="has">Whether it has one</param>
		/// <param name="first">Whether it's the first one noted</param>
		public void AddHook(bool has, bool first)
		{
			Hooks = (has && (first || Hooks));
		}

		/// <summary>
		/// Makes a party of vikings all of one biome, carrying nothing a portal won't take
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <returns>The party</returns>
		public static TravelParty Of(int biome)
		{
			return(new TravelParty { Easiest = biome, Hardest = biome });
		}

		/// <summary>
		/// Adds a viking to the party - the first one added setting both biomes
		/// </summary>
		/// <param name="biome">Its biome, by VikingGear's order</param>
		/// <param name="unteleportable">Whether it carries something a portal won't take</param>
		/// <param name="first">Whether it's the first one added</param>
		public void Add(int biome, bool unteleportable, bool first)
		{
			Easiest = (first ? biome : System.Math.Min(Easiest, biome));
			Hardest = (first ? biome : TravelTime.BetterBoat(Hardest, biome));
			Unteleportable |= unteleportable;
		}

		/// <summary>
		/// Gets the biome whose best boat the party's road is timed in - its own best boat, or for one viking on its own
		/// that's setting out, the boat it takes across a sea that doesn't boil (see TravelTime.CrossingBoatBiome)
		/// </summary>
		/// <param name="quest">Whether it's out on a quest, whose boats are picked already (see
		/// VillageQuests.PickBoats)</param>
		/// <returns>The biome, by VikingGear's order</returns>
		public int SailBiome(bool quest)
		{
			// One already on the road may have others of its group along, who aren't counted
			bool alone = (PCs + NPCs == 1 && GoingTo == Vector3.zero);
			return((quest || !alone) ? Hardest : TravelTime.CrossingBoatBiome(Hardest, 1, false));
		}

		/// <summary>
		/// Describes the party for the log
		/// </summary>
		/// <param name="quest">Whether it's out on a quest</param>
		/// <returns>The description, like "biomes 1-3, sails a karve, swimming 50m, carrying what no portal takes" - the
		/// boat it would sail where its road crosses the sea, whether or not it does</returns>
		public string Describe(bool quest = false)
		{
			return("biomes " + Easiest + ((Hardest != Easiest) ? "-" + Hardest : "") + ", sails a " + TravelTime.BoatName(SailBiome(quest)) + ((SwimMeters > 0f) ? ", swimming " + SwimMeters.ToString("F0") + "m" : "") + (Unteleportable ? ", carrying what no portal takes" : "") + (Cart ? ", pulling a cart" : "") + (Hooks ? ", with grappling hooks" : ""));
		}

		/// <summary>
		/// Writes the party to a package
		/// </summary>
		/// <param name="pkg">The package</param>
		public void Write(ZPackage pkg)
		{
			pkg.Write(Easiest);
			pkg.Write(Hardest);
			pkg.Write(Unteleportable);
			pkg.Write(SwimMeters);
			pkg.Write(Cart);
			pkg.Write(Hooks);
			pkg.Write(PCs);
			pkg.Write(NPCs);
			pkg.Write(GoingTo);
		}

		/// <summary>
		/// Reads a party from a package
		/// </summary>
		/// <param name="pkg">The package</param>
		/// <returns>The party</returns>
		public static TravelParty Read(ZPackage pkg)
		{
			TravelParty party = new TravelParty();
			party.Easiest = pkg.ReadInt();
			party.Hardest = pkg.ReadInt();
			party.Unteleportable = pkg.ReadBool();
			party.SwimMeters = pkg.ReadSingle();
			party.Cart = pkg.ReadBool();
			party.Hooks = pkg.ReadBool();
			party.PCs = pkg.ReadInt();
			party.NPCs = pkg.ReadInt();
			party.GoingTo = pkg.ReadVector3();
			return(party);
		}
	}
}
