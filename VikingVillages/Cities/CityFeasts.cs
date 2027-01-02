using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The feasts of a city on the feast diet (see CITYFOOD.md), a Plains city's Plains feasts, a harbor's Mistlands feasts,
	/// an Ashlands city's Ashlands feasts and a Deep North city's Deep North feasts (see Kind) - made by the Baker, kept in
	/// the Bakery's chest and set out in the barracks and taverns where the city's designs have one, each with Servings
	/// servings for those whose diet has it to eat a day's of. The Mountains feast in the Jarl's house is decoration, which
	/// no one eats and nothing counts
	/// </summary>
	internal static class CityFeasts
	{
		/// <summary>
		/// The Plains, Mistlands, Ashlands and Deep North feasts as they're carried and kept in a chest, and the Serving Tray
		/// one is set out with
		/// </summary>
		internal const string Item = "FeastPlains_Material";
		internal const string MistlandsItem = "FeastMistlands_Material";
		internal const string AshlandsItem = "FeastAshlands_Material";
		internal const string DeepNorthItem = "FeastDeepNorth_Material";
		internal const string TrayPrefab = "Feaster";

		/// <summary>
		/// How many servings a feast has
		/// </summary>
		internal const int Servings = 10;

		/// <summary>
		/// The chest the feasts, what's made only for them and their spice are kept in (see CityChests.Roles), and how many
		/// feasts and lox meat pies a Plains city's keeps
		/// </summary>
		internal const string Chest = "Bakery:2";
		internal const int Kept = 29;
		internal const int PiesKept = 20;

		/// <summary>
		/// How many feasts a harbor's chest keeps, 5 days of them at 2 a day, and how much of what the Baker and Chef make
		/// for them - a stack of each, which is 5 days of Misthare Supreme and Yggdrasil porridge and 3 of cooked seeker
		/// meat
		/// </summary>
		internal const int MistlandsKept = 10;
		internal const int MistlandsMisthareKept = 10;
		internal const int MistlandsPorridgeKept = 10;
		internal const int MistlandsSeekerKept = 20;

		/// <summary>
		/// How many feasts an Ashlands city's chest keeps, 5 days of them at 2 a day, and how much of what the Chefs make
		/// for them - 3 days of cooked asksvin tails and 5 of Scorching Medleys
		/// </summary>
		internal const int AshlandsKept = 10;
		internal const int AshlandsAsksvinKept = 20;
		internal const int AshlandsMedleyKept = 20;

		/// <summary>
		/// How many feasts a Deep North city's chest keeps, 5 days of them at 2 a day, and how much cooked moose meat for
		/// them, 3 days of it
		/// </summary>
		internal const int DeepNorthKept = 10;
		internal const int DeepNorthMooseKept = 20;

		/// <summary>
		/// How many feasts a new city's Bakery starts with, beside the ones set out - 3 days of them, for the 50 vikings
		/// of a Plains city on the PC vikings' diet or for the 20 vikings of a harbor, an Ashlands city or a Deep North
		/// city
		/// </summary>
		internal const int StartingFeasts = 15;
		internal const int MistlandsStartingFeasts = 6;
		internal const int AshlandsStartingFeasts = 6;
		internal const int DeepNorthStartingFeasts = 6;

		/// <summary>
		/// The feast a kind of city sets out - its prefab in a chest, its prefab once it's set out, whose food a serving is,
		/// with that prefab's hash, and how many a new city's Bakery starts with
		/// </summary>
		internal sealed class Kind
		{
			public readonly string Item;
			public readonly string Served;
			public readonly int ServedHash;
			public readonly int Starting;

			/// <summary>
			/// Makes a kind of feast
			/// </summary>
			/// <param name="item">Its prefab in a chest</param>
			/// <param name="served">Its prefab once it's set out</param>
			/// <param name="starting">How many a new city's Bakery starts with</param>
			public Kind(string item, string served, int starting)
			{
				Item = item;
				Served = served;
				ServedHash = served.GetStableHashCode();
				Starting = starting;
			}
		}

		/// <summary>
		/// A Plains city's feast, a harbor's, an Ashlands city's and a Deep North city's
		/// </summary>
		internal static readonly Kind Plains = new Kind(Item, CityFood.PlainsFeast, StartingFeasts);
		internal static readonly Kind Mistlands = new Kind(MistlandsItem, CityFood.MistlandsFeast, MistlandsStartingFeasts);
		internal static readonly Kind Ashlands = new Kind(AshlandsItem, CityFood.AshlandsFeast, AshlandsStartingFeasts);
		internal static readonly Kind DeepNorth = new Kind(DeepNorthItem, CityFood.DeepNorthFeast, DeepNorthStartingFeasts);

		/// <summary>
		/// Gets the feast a kind of city sets out
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The feast</returns>
		internal static Kind For(CityKind city)
		{
			if (city == CityKind.Ashlands)
			{
				return(Ashlands);
			}
			if (city == CityKind.DeepNorth)
			{
				return(DeepNorth);
			}
			return((city == CityKind.Mistlands) ? Mistlands : Plains);
		}

		/// <summary>
		/// Gets the feast a city sets out
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The feast</returns>
		internal static Kind Of(Village village)
		{
			return(For(CityKind.BaseOf(village)));
		}

		/// <summary>
		/// Checks whether a prefab is a feast some kind of city sets out
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>True when it is</returns>
		internal static bool IsServed(int prefab)
		{
			return(System.Array.Exists(CityKind.All, (CityKind city) => For(city).ServedHash == prefab));
		}

		/// <summary>
		/// Checks whether a chest is a city's chest of feasts holding less of an item than it keeps for them (see
		/// CityChests.CountShort), so what's put away fills it ahead of any other chest
		/// </summary>
		/// <param name="role">The chest's role's name (see CityChests.RoleName)</param>
		/// <param name="keeps">What the chest keeps</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="held">How many of it the chest holds</param>
		/// <returns>True when it is</returns>
		internal static bool ShortOf(string role, CityChests.Kept[] keeps, string item, int held)
		{
			return(role == Chest && CityChests.CountShort(keeps, item, held) > 0);
		}

		/// <summary>
		/// How near a spot a feast stands to be the one set out there, in meters
		/// </summary>
		internal const float SpotReach = 0.5f;

		/// <summary>
		/// On a feast of a city's, that it's the city's own rather than one a player put down
		/// </summary>
		public static readonly int FeastKey = "kriona.VikingVillages.cityFeast".GetStableHashCode();

		/// <summary>
		/// A place in a city's barracks or taverns a feast is set out at - where it stands, how it's turned and which of
		/// the city's buildings it's in
		/// </summary>
		internal struct Spot
		{
			public Vector3 Position;
			public Quaternion Rotation;
			public int Building;
		}

		/// <summary>
		/// A feast set out, for picking the one a viking eats from (see Pick) - the servings left once those on their way
		/// to it have eaten, the building it's in, whether the viking lives there and how far off it is, in meters
		/// </summary>
		internal struct Stand
		{
			public int Left;
			public int Building;
			public bool Home;
			public float Distance;
		}

		/// <summary>
		/// Picks the feast a viking eats from - in the building they live in while it has any left, and otherwise in the
		/// building of the nearest with any. Of a building's feasts it's the one with the fewest servings left, so at most
		/// one in each is partly eaten, and of those alike the nearest
		/// </summary>
		/// <param name="stands">The feasts set out</param>
		/// <returns>The feast's index in the list, or -1 when none has a serving left</returns>
		internal static int Pick(List<Stand> stands)
		{
			int first = -1;
			for (int i = 0; i < stands.Count; i++)
			{
				if (stands[i].Left <= 0)
				{
					continue;
				}
				if (first < 0 || (stands[i].Home && !stands[first].Home) || (stands[i].Home == stands[first].Home && stands[i].Distance < stands[first].Distance))
				{
					first = i;
				}
			}
			int best = first;
			for (int i = 0; first >= 0 && i < stands.Count; i++)
			{
				if (stands[i].Left <= 0 || stands[i].Building != stands[first].Building)
				{
					continue;
				}
				if (stands[i].Left < stands[best].Left || (stands[i].Left == stands[best].Left && stands[i].Distance < stands[best].Distance))
				{
					best = i;
				}
			}
			return(best);
		}

		/// <summary>
		/// Works out the servings a city has - those of its feasts set out and those in its chests and its vikings' hands
		/// </summary>
		/// <param name="setOut">The servings left on the feasts set out</param>
		/// <param name="feasts">How many whole feasts it has</param>
		/// <returns>The servings</returns>
		internal static int ServingsIn(int setOut, int feasts)
		{
			return(Mathf.Max(0, setOut) + Mathf.Max(0, feasts) * Servings);
		}

		/// <summary>
		/// Lists the places in a city's plan its feasts are set out at, from its anchor across the ground and from its
		/// level in height
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="feast">The feast it sets out (see Of)</param>
		/// <returns>The places</returns>
		internal static List<Spot> SpotsIn(CityPlan plan, Kind feast)
		{
			List<Spot> spots = new List<Spot>();
			foreach (CityPlan.Item item in plan.Items)
			{
				if (item.Kind == CityPlan.ItemKind.Piece && item.Part != null && item.Part.Prefab == feast.Served)
				{
					spots.Add(new Spot { Position = item.Position, Rotation = item.Rotation, Building = item.Building });
				}
			}
			return(spots);
		}

		/// <summary>
		/// The places SpotsIn last found, and the plan it found them in, since a city's plan has thousands of items
		/// </summary>
		private static CityPlan spotsPlan;
		private static List<Spot> planSpots;

		/// <summary>
		/// Lists where in the world a city's feasts are set out
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The places, none when its plan can't be made</returns>
		internal static List<Spot> Spots(Village village)
		{
			CityPlan plan = ((village != null && village.IsCity()) ? CityBuilder.PlanOf(village.Zdo) : null);
			if (plan == null)
			{
				return(new List<Spot>());
			}
			if (!ReferenceEquals(plan, spotsPlan))
			{
				planSpots = SpotsIn(plan, Of(village));
				spotsPlan = plan;
			}
			Vector3 anchor = village.Zdo.GetPosition();
			Vector3 origin = new Vector3(anchor.x, village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y), anchor.z);
			return(planSpots.ConvertAll((Spot spot) => new Spot { Position = origin + spot.Position, Rotation = spot.Rotation, Building = spot.Building }));
		}

		/// <summary>
		/// Marks a feast as a city's own and has the game count it as a piece, so it wears and can be repaired like one -
		/// nothing changes for a piece that's no feast
		/// </summary>
		/// <param name="instance">The piece just built, owned by this client</param>
		internal static void Mark(GameObject instance)
		{
			ZNetView view = instance.GetComponent<ZNetView>();
			if (instance.GetComponent<Feast>() == null || view == null || !view.IsValid())
			{
				return;
			}
			view.GetZDO().Set(FeastKey, true);
			ItemDrop drop = instance.GetComponent<ItemDrop>();
			if (drop != null)
			{
				drop.MakePiece();
			}
		}

		/// <summary>
		/// Checks whether a feast is a city's own (see Mark), its Jarl's Mountains feast among them
		/// </summary>
		/// <param name="view">The feast's networked object, or null</param>
		/// <returns>True when it is</returns>
		internal static bool IsCitys(ZNetView view)
		{
			return(view != null && view.IsValid() && view.GetZDO().GetBool(FeastKey));
		}

		/// <summary>
		/// Lists the loaded feasts a city has set out for its vikings to eat, the empty ones among them
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The feasts</returns>
		internal static List<Feast> SetOut(Village village)
		{
			List<Feast> feasts = new List<Feast>();
			int served = Of(village).ServedHash;
			foreach (Feast feast in LoadedObjects.Feasts.Loaded())
			{
				if (IsCitys(feast.m_nview) && feast.m_nview.GetZDO().GetPrefab() == served && village.OwnsPiece(feast.transform.position))
				{
					feasts.Add(feast);
				}
			}
			return(feasts);
		}

		/// <summary>
		/// Counts the servings left on the feasts a city has set out
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>How many</returns>
		internal static int ServingsSetOut(Village village)
		{
			int servings = 0;
			foreach (Feast feast in SetOut(village))
			{
				servings += Mathf.Max(0, feast.GetStack());
			}
			return(servings);
		}

		/// <summary>
		/// Checks whether all of a city's feasts are loaded, so a count of them is of every one (see
		/// VillageLife.CountDiet) - each place one is set out at, and the Bakery's chest of them
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="chests">Its loaded chests</param>
		/// <returns>True when they are</returns>
		internal static bool Loaded(Village village, List<Container> chests)
		{
			if (!chests.Exists((Container chest) => CityChests.RoleNameOf(chest) == Chest))
			{
				return(false);
			}
			List<Feast> feasts = SetOut(village);
			return(AllLoaded(Spots(village), (Vector3 at) => VillageLife.FeastAt(feasts, at) != null, ZNetScene.instance.IsAreaReady));
		}

		/// <summary>
		/// Checks whether each place a city's feasts are set out at is loaded - one with its feast there is, and any other
		/// once everything around it is, which takes going through every object there, so it's asked only of those
		/// </summary>
		/// <param name="spots">The places</param>
		/// <param name="feastThere">Whether a feast stands at a place, empty or not</param>
		/// <param name="ready">Whether everything around a place is loaded</param>
		/// <returns>True when they all are, false with no places</returns>
		internal static bool AllLoaded(List<Spot> spots, System.Predicate<Vector3> feastThere, System.Predicate<Vector3> ready)
		{
			return(spots.Count > 0 && spots.TrueForAll((Spot spot) => feastThere(spot.Position) || ready(spot.Position)));
		}

		/// <summary>
		/// Checks whether a profession keeps a Serving Tray in its pack - the Baker, who comes with one
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>True when it does</returns>
		internal static bool KeepsTray(CityProfessions.Profession profession)
		{
			return(profession == CityProfessions.Profession.Baker);
		}

		/// <summary>
		/// Sets a feast out at a place, taking away the empty one there
		/// </summary>
		/// <param name="feast">The feast (see Of)</param>
		/// <param name="spot">The place</param>
		/// <param name="old">The empty feast there, or null when there's none</param>
		/// <returns>False when the game has no such feast</returns>
		internal static bool Place(Kind feast, Spot spot, Feast old)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(feast.Served);
			if (prefab == null)
			{
				return(false);
			}
			if (old != null)
			{
				old.m_nview.ClaimOwnership();
				ZNetScene.instance.Destroy(old.gameObject);
			}
			GameObject instance = Object.Instantiate(prefab, spot.Position, spot.Rotation);
			VillageRecords.MarkBuilt(instance);
			Mark(instance);
			WearNTear wear = instance.GetComponent<WearNTear>();
			if (wear != null)
			{
				wear.OnPlaced();
			}
			Piece piece = instance.GetComponent<Piece>();
			if (piece != null)
			{
				piece.m_placeEffect.Create(spot.Position, spot.Rotation, instance.transform);
			}
			return(true);
		}

		/// <summary>
		/// The routed RPCs - a viking asking the game that owns a feast for a serving, with the feast and the viking, and
		/// the answer, with the viking and whether it got one
		/// </summary>
		private const string AskRpc = Plugin.PluginGuid + ".CityFeastServing";
		private const string AnswerRpc = Plugin.PluginGuid + ".CityFeastServed";

		/// <summary>
		/// Registers the RPCs with a world's routed RPC
		/// </summary>
		internal static void Register()
		{
			ZRoutedRpc.instance.Register<ZDOID, ZDOID>(AskRpc, OnAsk);
			ZRoutedRpc.instance.Register<ZDOID, bool>(AnswerRpc, OnAnswer);
		}

		/// <summary>
		/// Asks for a serving of a feast for a viking, which eats it once the answer comes (see VillageLife.FeastAnswered)
		/// </summary>
		/// <param name="feast">The feast</param>
		/// <param name="viking">The viking's ZDO</param>
		internal static void Ask(Feast feast, ZDOID viking)
		{
			ZDO zdo = feast.m_nview.GetZDO();
			// Sent to no one, a routed RPC goes to every game, so a feast no game owns is taken over first
			if (!zdo.HasOwner())
			{
				feast.m_nview.ClaimOwnership();
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), AskRpc, zdo.m_uid, viking);
		}

		/// <summary>
		/// Takes a serving from a feast this game owns, the way Feast.RPC_TryEat does for a player, showing every game the
		/// feast eaten from, and answers the game that asked
		/// </summary>
		/// <param name="sender">The game that asked</param>
		/// <param name="id">The feast's ZDO</param>
		/// <param name="viking">The viking's ZDO</param>
		private static void OnAsk(long sender, ZDOID id, ZDOID viking)
		{
			GameObject thing = ZNetScene.instance.FindInstance(id);
			Feast feast = ((thing != null) ? thing.GetComponent<Feast>() : null);
			bool served = (feast != null && IsCitys(feast.m_nview) && feast.m_nview.IsOwner() && feast.GetStack() > 0);
			if (served)
			{
				feast.m_nview.GetZDO().Set(ZDOVars.s_value, LeftAfter(feast.GetStack()));
				feast.m_nview.InvokeRPC(ZNetView.Everybody, "RPC_OnEat");
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(sender, AnswerRpc, viking, served);
		}

		/// <summary>
		/// Works out what a feast's servings are saved as once one is eaten - the last one leaving -1, as the game saves
		/// it, since an unset 0 would read as a whole feast
		/// </summary>
		/// <param name="servings">How many it had, at least 1</param>
		/// <returns>What to save</returns>
		internal static int LeftAfter(int servings)
		{
			return((servings <= 1) ? -1 : servings - 1);
		}

		/// <summary>
		/// Has the viking that asked eat the serving it got
		/// </summary>
		/// <param name="sender">The game that owns the feast</param>
		/// <param name="viking">The viking's ZDO</param>
		/// <param name="served">Whether it got one</param>
		private static void OnAnswer(long sender, ZDOID viking, bool served)
		{
			VillageLife.FeastAnswered(viking, served);
		}

		/// <summary>
		/// What a player is told when they try to eat or take one of a city's feasts
		/// </summary>
		private const string RefusedNote = "The feast is for the city's Vikings";

		/// <summary>
		/// Tells the local player a city's feast isn't theirs to eat or take
		/// </summary>
		internal static void Refuse()
		{
			if (Player.m_localPlayer != null)
			{
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, RefusedNote);
			}
		}

		/// <summary>
		/// Checks whether an item in a chest is a feast the city keeps there for its vikings
		/// </summary>
		/// <param name="chest">The chest, or null</param>
		/// <param name="item">The item, or null</param>
		/// <returns>True when it is - never in a chest with no role, like the Player House's</returns>
		internal static bool KeptFromPlayers(Container chest, ItemDrop.ItemData item)
		{
			string prefab = ((chest != null && item != null && item.m_dropPrefab != null) ? PrefabNames.Of(item.m_dropPrefab) : null);
			return(prefab != null && System.Array.Exists(CityKind.All, (CityKind city) => For(city).Item == prefab) && CityChests.RoleNameOf(chest).Length > 0);
		}
	}
}
