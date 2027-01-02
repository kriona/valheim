using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_tryharbor console command, for trying out harbor buildings before there are harbors - every building made so
	/// far joined by bridges, a few of them, or the blueprint named alone (see HarborTryLayout), the Gate on the shore when
	/// the player is near one (see HarborSite) and the rest over the water, the seabed raised under them (see
	/// RaisedGround), a boat moored where a sign names one and the waves around them kept small (see CalmWater) - and
	/// taking them all away again
	/// </summary>
	internal static class HarborTryCommand
	{
		internal const string Command = "vv_tryharbor";
		internal const string ClearWord = "clear";
		internal const string LayoutWord = "layout";
		internal const string PairWord = "pair";
		internal const string SailWord = "sail";
		internal const string AllWord = "all";
		internal const string FishWord = "fish";
		internal const string ValkyriesWord = "valkyries";
		internal const string FlyWord = "fly";
		private const string Options = "[<blueprint>|" + PairWord + "|" + LayoutWord + "|" + SailWord + " [" + AllWord + "]|" + FishWord + "|" + ValkyriesWord + "|" + FlyWord + " [" + AllWord + "]|" + ClearWord + "]";

		/// <summary>
		/// The words that aren't blueprints' names
		/// </summary>
		internal static readonly string[] OtherWords = { PairWord, LayoutWord, SailWord, FishWord, ValkyriesWord, FlyWord, ClearWord };

		/// <summary>
		/// The blueprints of the two buildings PairWord builds, the one LayoutWord builds with them, the bridge and the
		/// crossroads, in Blueprints\Cities\Mistlands
		/// </summary>
		internal const string FirstBuilding = "Gate";
		internal const string SecondBuilding = "Roost";
		internal const string PlainBuilding = "Base_3x3";
		internal const string BridgeTile = "Bridge";
		internal const string Crossroads = "Bridge_Crossroads";
		private const string Folder = "/Mistlands/";
		private const string Extension = ".blueprint";

		/// <summary>
		/// On every piece, boat, Fisher, valkyrie, rider and Viking of a boat's crew the command placed, that it did
		/// </summary>
		private static readonly int TriedKey = "kriona.VikingVillages.tryHarbor".GetStableHashCode();

		/// <summary>
		/// How far in front of the player the buildings start, and how far from the player clear reaches, in meters
		/// </summary>
		private const float Ahead = 10f;
		internal const float ClearReach = 200f;

		/// <summary>
		/// How far past the buildings the water is kept calm for the boats moored at them, in meters
		/// </summary>
		private const float BoatRoom = 6f;

		/// <summary>
		/// How many Vikings SailWord puts on a boat, as many as go on a quest at most, and how many on each when they all
		/// sail, and how far past the end of its way out of the harbor a boat turns around, in meters - the farthest and
		/// the nearest, and in what steps it's looked for
		/// </summary>
		private const int SailCrew = 5;
		private const int SailCrewEach = 2;
		private const float SailFarthest = 80f;
		private const float SailNearest = 40f;
		private const float SailStep = 5f;

		/// <summary>
		/// How far from the player FishWord looks for spots to fish from along the decks, in meters, when no sign marks one
		/// within ClearReach
		/// </summary>
		private const float FishReach = 40f;

		/// <summary>
		/// The most times a harbor's buildings go farther apart to leave room for both their boats' ways out and bridges
		/// </summary>
		private const int MostSpread = 3;

		/// <summary>
		/// Where a building of a harbor goes on the grid - its blueprint, the tile its deck's low corner goes on, how far
		/// that moves each time the buildings go farther apart, and how many quarter turns clockwise it's turned, seen from
		/// above
		/// </summary>
		internal struct Place
		{
			public string Building;
			public Vector2Int Low;
			public Vector2Int Apart;
			public int Quarters;
		}

		/// <summary>
		/// The harbor built with no word given, every building made so far - the Gate, whose quarter turns are worked out
		/// from its stairs, the Visitors' Dock out past it with the drakkar's end to the sea, the City Dock off to one side
		/// and the rest off to the other. All of it is near enough to the Gate that the ground there is loaded for a player
		/// on the shore
		/// </summary>
		internal static readonly Place[] FullHarbor =
		{
			new Place { Building = FirstBuilding },
			new Place { Building = "Visitors_Dock", Low = new Vector2Int(0, -13), Apart = new Vector2Int(0, -1), Quarters = 1 },
			new Place { Building = "City_Dock", Low = new Vector2Int(5, -6), Apart = new Vector2Int(1, 0), Quarters = 2 },
			new Place { Building = "Smithy", Low = new Vector2Int(-6, -9), Apart = new Vector2Int(-1, 0), Quarters = 1 },
			new Place { Building = SecondBuilding, Low = new Vector2Int(-12, -5), Apart = new Vector2Int(-1, 0) },
			new Place { Building = "Refinery", Low = new Vector2Int(-12, -11), Apart = new Vector2Int(-1, 0) }
		};

		/// <summary>
		/// The harbor LayoutWord builds, for trying the bridges - the Gate, a Base in front of it with two more to its sides
		/// farther out, turned each a different way, and the Roost out past them
		/// </summary>
		internal static readonly Place[] PlainHarbor =
		{
			new Place { Building = FirstBuilding },
			new Place { Building = PlainBuilding, Low = new Vector2Int(0, -5), Apart = new Vector2Int(0, -1) },
			new Place { Building = PlainBuilding, Low = new Vector2Int(-5, -7), Apart = new Vector2Int(-1, -1), Quarters = 1 },
			new Place { Building = PlainBuilding, Low = new Vector2Int(5, -7), Apart = new Vector2Int(1, -1), Quarters = 2 },
			new Place { Building = SecondBuilding, Low = new Vector2Int(0, -10), Apart = new Vector2Int(0, -2), Quarters = 3 }
		};

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, Options + " - builds a harbor with every building made so far, the Gate on the shore near you and the rest out over the water, joined by bridges, with their boats moored, the seabed raised under them and the waves kept small. Away from a shore, builds it over the water in front of you. With the name of a Mistlands blueprint, like " + PlainBuilding + ", builds that one alone. " + PairWord + " builds only the Gate and the Roost. " + LayoutWord + " builds the Gate, the Roost and three plain decks. Run it again facing elsewhere to build more. " + SailWord + " has the boat nearest you sail out of the harbor with a crew and back in to its berth, and " + SailWord + " " + AllWord + " every boat. " + FishWord + " has a Viking and a Dvergr fish from its decks. " + ValkyriesWord + " puts a valkyrie on each of the Roost's perches, and " + FlyWord + " has the one nearest you carry a rider out over the sea and back, or " + FlyWord + " " + AllWord + " every one. " + ClearWord + " takes them all away, lets the seabed back down and brings the waves back", Run, isCheat: true, optionsFetcher: Words);
		}

		/// <summary>
		/// Lists the words the command takes - the Mistlands' blueprints by name, those that build a few joined by bridges
		/// and the one that clears
		/// </summary>
		/// <returns>The words</returns>
		internal static List<string> Words()
		{
			List<string> words = new List<string>();
			foreach (string name in VillageBlueprints.ResourceNames(VillageBlueprints.CitiesFolder))
			{
				string path = name.Replace('\\', '/');
				int start = path.LastIndexOf(Folder, System.StringComparison.OrdinalIgnoreCase);
				if (start >= 0)
				{
					start += Folder.Length;
					words.Add(path.Substring(start, path.Length - Extension.Length - start));
				}
			}
			words.AddRange(OtherWords);
			return(words);
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZNetScene.instance == null || ZoneSystem.instance == null || ZDOMan.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			string message;
			string word = ((args.Length > 1) ? Words().Find((string name) => string.Equals(name, args[1], System.StringComparison.OrdinalIgnoreCase)) : null);
			if (args.Length > 1 && word == null)
			{
				message = "Usage: " + Command + " " + Options + ". The blueprints are " + string.Join(", ", Words().FindAll((string name) => System.Array.IndexOf(OtherWords, name) < 0));
			}
			else if (word == ValkyriesWord)
			{
				message = HarborTryRoost.Settle(player.transform.position);
			}
			else if (word == FlyWord)
			{
				message = HarborTryRoost.Fly(player.transform.position, args.Length > 2 && string.Equals(args[2], AllWord, System.StringComparison.OrdinalIgnoreCase));
			}
			else if (word == FishWord)
			{
				message = StartFishing(player.transform.position);
			}
			else if (word == SailWord)
			{
				message = SailOut(player.transform.position, args.Length > 2 && string.Equals(args[2], AllWord, System.StringComparison.OrdinalIgnoreCase));
			}
			else if (word == ClearWord)
			{
				message = Clear(player.transform.position);
			}
			else if (!DvergrPiecesLink.CanPlace())
			{
				// Every harbor blueprint's deck is made of its pieces
				message = "Harbors need the latest version of Dvergr Build Pieces, so nothing was built";
			}
			else
			{
				message = Build(player, word);
			}
			Plugin.Log.LogInfo("Harbor: " + message);
			args.Context.AddString(message);
		}

		/// <summary>
		/// Builds the buildings, bridges and boats - with their stairs down on the shore when the player is near one they
		/// fit on, or else in front of the player, the side with the boats facing away from them
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="word">The blueprint to build alone, PairWord or LayoutWord for a few joined by bridges, or null for
		/// all of them</param>
		/// <returns>What was built, or why nothing was</returns>
		private static string Build(Player player, string word)
		{
			string problem = LayOut(word, out HarborTryLayout layout, out string joined);
			if (problem != null)
			{
				return(problem);
			}
			List<Vector3> moorings = Moorings(layout);
			float water = ZoneSystem.instance.m_waterLevel;
			Vector3 facing = HarborTryLayout.HammerWay(player.transform.forward);
			List<Vector3> taken = new List<Vector3> { player.transform.position };
			foreach (Piece piece in Piece.s_allPieces)
			{
				if (IsBuilt(piece))
				{
					taken.Add(piece.transform.position);
				}
			}
			bool shore = HarborSite.OnShore(layout, Ground, Solid, taken, player.transform.position, facing, water, water + HarborDeck.DeckAbove, out Vector3 origin, out Quaternion turn, (Vector3 at, Quaternion way) => Sails(layout, at, way, water, Ground));
			if (!shore)
			{
				turn = Quaternion.LookRotation(-facing);
				origin = player.transform.position + facing * (Ahead + layout.Max.z) - turn * Vector3.right * ((layout.Min.x + layout.Max.x) / 2f);
				origin.y = water + HarborDeck.DeckAbove;
			}
			problem = BuiltProblem(origin, turn, layout.Min, layout.Max);
			foreach (HarborTryLayout.Box box in layout.InWater)
			{
				problem = problem ?? GroundProblem(origin, turn, box.Min, box.Max, water, "The buildings need");
			}
			foreach (HarborTryLayout.Box box in layout.OnLand)
			{
				problem = problem ?? GroundProblem(origin, turn, box.Min, box.Max, origin.y, null);
			}
			bool hasStairs = HarborStairs.Find(layout.Parts).Count > 0;
			bool noShore = hasStairs && !shore;
			if (problem != null)
			{
				return(noShore ? NoShore(problem, layout.Room()) : problem);
			}
			problem = StairsProblem(layout, origin, turn, out int stairs);
			if (problem != null)
			{
				return(noShore ? NoShore(problem, layout.Room()) : problem);
			}
			for (int i = 0; i < layout.Moored.Count; i++)
			{
				HarborTryLayout.Hull hull = layout.Moored[i];
				problem = BuiltProblem(origin, turn, hull.Min, hull.Max) ?? GroundProblem(origin, turn, hull.Min, hull.Max, water - hull.Draft, "The " + layout.Berths[i].Boat + " needs");
				if (problem != null)
				{
					return(noShore ? NoShore(problem, layout.Room()) : problem);
				}
			}
			HarborLanes lanes = LanesAt(layout, origin, turn, water, Ground);
			if (lanes != null)
			{
				List<int> shut = lanes.ShutIn();
				if (shut.Count > 0)
				{
					return("The " + layout.Berths[shut[0]].Boat + " at " + Coords.Of(origin + turn * moorings[shut[0]]) + " would be shut in, with no way out to open water between the buildings, bridges, other boats and shallows - face open water, or move its sign in the blueprint");
				}
				layout.PointBows(lanes);
			}
			float raised = RaisedGround.Raise(layout.Mounds(origin, turn));
			if (raised < 0f)
			{
				// Clearing goes by whole zones, so it would take the ground from under buildings placed before
				if (Placed(origin).Count == 0)
				{
					RaisedGround.Clear(origin, ClearReach);
				}
				return("Couldn't raise the seabed there - try again in a moment");
			}
			int rocks = HarborRocks.Clear(layout, lanes, origin, turn, water);
			int buried = HarborBuried.TakeOut(layout.Parts, SizeOf, (Vector3 spot) => Ground(origin + turn * spot) - origin.y);
			Dictionary<string, int> missing = new Dictionary<string, int>();
			int built = 0;
			foreach (VillageBlueprints.Part part in layout.Parts)
			{
				Vector3 position = origin + turn * part.Position;
				Quaternion rotation = turn * part.Rotation;
				GameObject prefab = VillageBlueprints.PieceFor(part.Prefab);
				GameObject[] pieces = ((prefab != null) ? VillageBlueprints.Place(prefab, position, rotation) : new GameObject[0]);
				if (pieces.Length == 0)
				{
					missing[part.Prefab] = (missing.TryGetValue(part.Prefab, out int count) ? count : 0) + 1;
					continue;
				}
				foreach (GameObject piece in pieces)
				{
					Mark(piece);
					ZNetView view = piece.GetComponent<ZNetView>();
					if (part.Text.Length > 0 && view != null && view.GetZDO() != null && piece.GetComponent<Sign>() != null)
					{
						view.GetZDO().Set(ZDOVars.s_text, part.Text);
					}
				}
				built++;
			}
			Physics.SyncTransforms();
			foreach (HarborTryLayout.FishingSpot spot in layout.Fishing)
			{
				FishingSpots.Note(new FishingSpots.Spot { Stand = origin + turn * spot.Stand, Way = turn * spot.Outward });
			}
			foreach (DeckSpots.Spot perch in layout.Perches)
			{
				HarborPerches.NotePerch(origin + turn * perch.Stand, turn * perch.Way);
			}
			foreach (DeckSpots.Spot landing in layout.Landings)
			{
				HarborPerches.NoteLanding(origin + turn * landing.Stand, turn * landing.Way);
			}
			Dictionary<string, int> moored = new Dictionary<string, int>();
			int tight = 0;
			for (int i = 0; i < moorings.Count; i++)
			{
				string boat = layout.Berths[i].Boat;
				HarborSail way = WayFor(layout.Berths[i], lanes, i, moorings[i]);
				if (Moor(layout.Berths[i], origin, turn, moorings[i], water, way))
				{
					tight += ((way == null) ? 1 : 0);
					moored[boat] = (moored.TryGetValue(boat, out int count) ? count : 0) + 1;
				}
				else
				{
					missing[boat] = (missing.TryGetValue(boat, out int count) ? count : 0) + 1;
				}
			}
			string boats = ((moored.Count > 0) ? ", with " + Counted(moored) + " moored at it" : "") + ((tight > 0) ? ", " + tight + " of them without room to sail out" : "");
			Vector3 size = layout.Max - layout.Min;
			CalmWater.Add(origin + turn * ((layout.Min + layout.Max) / 2f), turn * Vector3.right, new Vector2(size.x / 2f + BoatRoom, size.z / 2f + BoatRoom));
			string message = "Built " + ((word == null || word == PairWord || word == LayoutWord) ? "the test harbor" : word) + " at " + Coords.Of(origin) + " from " + built + " pieces" + joined + ", its decks " + HarborDeck.DeckAbove.ToString("F0") + " meters over the water, the waves around it kept to " + (CalmWater.WaveShare * 100f).ToString("F0") + "% and the seabed raised up to " + raised.ToString("F1") + " meters under its buildings" + ((stairs > 0) ? ", with " + stairs + " more stairs down into the ground" : "") + ((buried > 0) ? ", " + buried + " marble pieces left out underground" : "") +((rocks > 0) ? ", " + rocks + " rocks in the way taken away" : "") + boats + ((hasStairs && !shore) ? ". Its stairs don't come down on land, since no shore within " + HarborSite.Reach.ToString("F0") + " meters of you has room for it and flat enough ground past the stairs" : "");
			if (missing.Count > 0)
			{
				message += ". Left out what neither the game nor the installed Dvergr Build Pieces could place: " + Counted(missing);
			}
			return(message);
		}

		/// <summary>
		/// Writes out how many there are of each thing
		/// </summary>
		/// <param name="counts">The counts by name</param>
		/// <returns>The text, like "Karve x8, Longship x4"</returns>
		internal static string Counted(Dictionary<string, int> counts)
		{
			List<string> texts = new List<string>();
			foreach (KeyValuePair<string, int> entry in counts)
			{
				texts.Add(entry.Key + " x" + entry.Value);
			}
			return(string.Join(", ", texts));
		}

		/// <summary>
		/// Lays out what the command builds
		/// </summary>
		/// <param name="word">The blueprint to build alone, PairWord or LayoutWord for a few joined by bridges, or null for
		/// all of them</param>
		/// <param name="layout">Set to the layout</param>
		/// <param name="joined">Set to how the bridges join the buildings, for the command's message</param>
		/// <returns>What's wrong, or null when nothing is</returns>
		private static string LayOut(string word, out HarborTryLayout layout, out string joined)
		{
			layout = null;
			joined = "";
			Place[] places = ((word == null) ? FullHarbor : ((word == LayoutWord) ? PlainHarbor : null));
			HashSet<string> names = new HashSet<string> { BridgeTile };
			if (places != null)
			{
				names.Add(Crossroads);
				foreach (Place place in places)
				{
					names.Add(place.Building);
				}
			}
			else if (word == PairWord)
			{
				names.Add(FirstBuilding);
				names.Add(SecondBuilding);
			}
			else
			{
				names.Add(word);
			}
			Dictionary<string, List<VillageBlueprints.Part>> parts = new Dictionary<string, List<VillageBlueprints.Part>>();
			foreach (string name in names)
			{
				parts[name] = ReadParts(name);
				if (parts[name] == null)
				{
					return("Couldn't find the blueprint " + name);
				}
				if (HarborDeck.Find(parts[name]) == null)
				{
					return(name + " has no large Dvergr beams under its deck");
				}
			}
			System.Func<string, bool> isBoat = (string text) => TravelTime.BiomeOfBoat(text) >= 0;
			if (places != null)
			{
				layout = HarborTryLayout.Joined(Plots(parts, places, BerthRoom), parts[BridgeTile], parts[Crossroads], isBoat, out HarborBridges bridges);
				int posts = bridges.Tiles.FindAll((HarborBridges.Tile spot) => spot.Post).Count;
				joined = ", with " + (bridges.Tiles.Count - posts) + " tiles of bridge and " + posts + " crossroads" + ((bridges.Unreached.Count > 0) ? ", and " + bridges.Unreached.Count + " buildings no bridge reaches without shutting a boat in or crossing something" : "");
			}
			else if (word == PairWord)
			{
				layout = HarborTryLayout.Make(parts[FirstBuilding], parts[SecondBuilding], parts[BridgeTile], isBoat);
			}
			else
			{
				layout = HarborTryLayout.Alone(parts[word], ((word == BridgeTile) ? null : parts[BridgeTile]), isBoat);
			}
			return(null);
		}

		/// <summary>
		/// Places a harbor's buildings on the grid - the Gate with its stairs to land, and the rest where they go, each
		/// turned on from there when a boat would be shut in otherwise (see HarborPlot.Beside), and all of them farther
		/// apart when that isn't enough
		/// </summary>
		/// <param name="parts">The blueprints' pieces, by name</param>
		/// <param name="places">Where the buildings go, the Gate first</param>
		/// <param name="berth">Gives how much water a boat a sign names needs (see HarborPlot)</param>
		/// <returns>The buildings, in the same order</returns>
		internal static List<HarborPlot> Plots(Dictionary<string, List<VillageBlueprints.Part>> parts, Place[] places, System.Func<string, Vector2?> berth)
		{
			HarborDeck gate = HarborDeck.Find(parts[places[0].Building]);
			Vector3 inland = HarborStairs.Find(gate.Parts)[0].Outward;
			int quarters = 0;
			while (Vector3.Dot(HarborTryLayout.Turn(Vector3.forward, HarborPlot.WayOf(quarters)) * inland, Vector3.forward) < 0.5f)
			{
				quarters++;
			}
			List<HarborPlot> plots = null;
			for (int more = 0; more <= MostSpread; more++)
			{
				plots = new List<HarborPlot> { new HarborPlot(gate, places[0].Low, quarters, berth) };
				for (int i = 1; i < places.Length; i++)
				{
					plots.Add(HarborPlot.Beside(plots, HarborDeck.Find(parts[places[i].Building]), places[i].Low + places[i].Apart * more, places[i].Quarters, berth));
				}
				if (HarborLanes.For(plots).ShutIn().Count == 0 && HarborPlot.Bridges(plots).Unreached.Count == 0)
				{
					break;
				}
			}
			return(plots);
		}

		/// <summary>
		/// Lays out the harbor built with no word given, with its boats' water in Moored, for finding it a place in the
		/// world (see HarborSiteScan)
		/// </summary>
		/// <param name="layout">Set to the layout</param>
		/// <returns>What's wrong, or null when nothing is</returns>
		internal static string LayOutFull(out HarborTryLayout layout)
		{
			string problem = LayOut(null, out layout, out string _);
			if (problem == null)
			{
				Moorings(layout);
			}
			return(problem);
		}

		/// <summary>
		/// Works out where a layout's boats lie, noting the water each needs in its Moored
		/// </summary>
		/// <param name="layout">The layout</param>
		/// <returns>The boats' middles, in the order of its Berths</returns>
		private static List<Vector3> Moorings(HarborTryLayout layout)
		{
			List<Vector3> moorings = new List<Vector3>();
			foreach (HarborTryLayout.Berth berth in layout.Berths)
			{
				string boat = TravelTime.BoatPrefab(TravelTime.BiomeOfBoat(berth.Boat));
				VillageDocks.HalfSize(boat, out float halfBeam, out float halfLength);
				Vector3 spot = berth.Edge + berth.Outward * (VillageDocks.Gap + halfBeam);
				Vector3 half = new Vector3(Mathf.Abs(berth.Outward.x) * halfBeam + Mathf.Abs(berth.Bow.x) * halfLength, 0f, Mathf.Abs(berth.Outward.z) * halfBeam + Mathf.Abs(berth.Bow.z) * halfLength);
				moorings.Add(spot);
				layout.Moored.Add(new HarborTryLayout.Hull { Min = spot - half, Max = spot + half, Draft = VillageShoreBoat.Draft(boat) });
			}
			return(moorings);
		}

		/// <summary>
		/// Plans how a layout's boat sails out of its berth (see HarborLanes.Sail)
		/// </summary>
		/// <param name="berth">The berth, its bow already pointing the way its lane leaves</param>
		/// <param name="lanes">The layout's lanes</param>
		/// <param name="number">The berth's number</param>
		/// <param name="spot">Where the boat's middle goes in the layout</param>
		/// <returns>The way in the layout, or null when the boat has no room to sail it</returns>
		private static HarborSail WayFor(HarborTryLayout.Berth berth, HarborLanes lanes, int number, Vector3 spot)
		{
			VillageDocks.HalfSize(TravelTime.BoatPrefab(TravelTime.BiomeOfBoat(berth.Boat)), out float halfBeam, out float halfLength);
			HarborSail.Pose moored = new HarborSail.Pose { At = new Vector2(spot.x, spot.z), Yaw = HarborSail.YawOf(new Vector2(berth.Bow.x, berth.Bow.z)) };
			return(lanes.Sail(number, moored, new Vector2(berth.Outward.x, berth.Outward.z), halfBeam, halfLength));
		}

		/// <summary>
		/// Finds the ways out to open water of a layout's boats where it stands. Where the ground hasn't loaded, its height
		/// is the world's plan's
		/// </summary>
		/// <param name="layout">The layout, its boats' water in Moored</param>
		/// <param name="origin">Where it stands</param>
		/// <param name="turn">How it's turned</param>
		/// <param name="water">The sea's level</param>
		/// <param name="ground">Gives the ground's height at a spot in the world, or null where it hasn't loaded</param>
		/// <returns>The ways out, or null when it has no boats</returns>
		private static HarborLanes LanesAt(HarborTryLayout layout, Vector3 origin, Quaternion turn, float water, System.Func<Vector3, float?> ground)
		{
			if (layout.Berths.Count == 0)
			{
				return(null);
			}
			float floor = water - layout.Deepest();
			return(layout.Lanes(BerthRoom, (Vector3 spot) =>
			{
				Vector3 point = origin + turn * spot;
				return((ground(point) ?? WorldGenerator.instance.GetHeight(point.x, point.z)) <= floor);
			}));
		}

		/// <summary>
		/// Finds the ways out of a layout's boats with nothing but deep water around it, for checking many places against
		/// them (see HarborLanes.Open)
		/// </summary>
		/// <param name="layout">The layout</param>
		/// <returns>The ways out</returns>
		internal static HarborLanes OpenLanes(HarborTryLayout layout)
		{
			return(layout.Lanes(BerthRoom, (Vector3 spot) => true));
		}

		/// <summary>
		/// Checks whether every boat of a layout has a way out to open water where it stands (see LanesAt)
		/// </summary>
		/// <param name="layout">The layout, its boats' water in Moored</param>
		/// <param name="origin">Where it stands</param>
		/// <param name="turn">How it's turned</param>
		/// <param name="water">The sea's level</param>
		/// <param name="ground">Gives the ground's height at a spot in the world, or null where it hasn't loaded</param>
		/// <returns>True when they all have one, or it has no boats</returns>
		private static bool Sails(HarborTryLayout layout, Vector3 origin, Quaternion turn, float water, System.Func<Vector3, float?> ground)
		{
			HarborLanes lanes = LanesAt(layout, origin, turn, water, ground);
			return(lanes == null || lanes.ShutIn().Count == 0);
		}

		/// <summary>
		/// Works out how much water a boat needs beside a deck
		/// </summary>
		/// <param name="text">A sign's text</param>
		/// <returns>How far out from the deck by x, and how far along it either way by y, in meters, or null when the text
		/// names no boat</returns>
		private static Vector2? BerthRoom(string text)
		{
			int biome = TravelTime.BiomeOfBoat(text);
			if (biome < 0)
			{
				return(null);
			}
			VillageDocks.HalfSize(TravelTime.BoatPrefab(biome), out float halfBeam, out float halfLength);
			return(new Vector2(VillageDocks.Gap + halfBeam * 2f, halfLength));
		}

		/// <summary>
		/// Moors a boat at its berth, noting on it that it's its home and how it sails out of it
		/// </summary>
		/// <param name="berth">The berth</param>
		/// <param name="origin">Where the layout stands</param>
		/// <param name="turn">How it's turned</param>
		/// <param name="spot">Where the boat's middle goes in the layout</param>
		/// <param name="water">The sea's level</param>
		/// <param name="way">How it sails out, in the layout, or null when it has no room to</param>
		/// <returns>False when the game has no such boat</returns>
		private static bool Moor(HarborTryLayout.Berth berth, Vector3 origin, Quaternion turn, Vector3 spot, float water, HarborSail way)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(TravelTime.BoatPrefab(TravelTime.BiomeOfBoat(berth.Boat)));
			if (prefab == null)
			{
				return(false);
			}
			Vector3 position = origin + turn * spot;
			position.y = water;
			GameObject boat = Object.Instantiate(prefab, position, Quaternion.LookRotation(turn * berth.Bow));
			WearNTear wear = boat.GetComponent<WearNTear>();
			if (wear != null)
			{
				wear.OnPlaced();
			}
			Mark(boat);
			ZNetView view = boat.GetComponent<ZNetView>();
			if (view != null && view.GetZDO() != null)
			{
				BoatHomes.SetHome(view.GetZDO(), position, turn * berth.Bow);
				way?.Placed(origin, turn).Note(view.GetZDO());
			}
			return(true);
		}

		/// <summary>
		/// Has the moored boats of the test harbor sail out to sea with a crew and back in to their berths, taking away the
		/// crews of earlier trips that got off
		/// </summary>
		/// <param name="from">Where the player stands</param>
		/// <param name="all">Whether all of them do, or the nearest to the player</param>
		/// <returns>What sets off, or why nothing does</returns>
		private static string SailOut(Vector3 from, bool all)
		{
			List<Ship> ships = new List<Ship>(VikingBoat.Ships()).FindAll((Ship ship) => ship.m_nview != null && ship.m_nview.IsValid() && Placed(ship.m_nview.GetZDO()) && HarborBoat.Usable(ship) && Utils.DistanceXZ(ship.transform.position, from) <= ClearReach);
			if (ships.Count == 0)
			{
				return("No boat of the test harbor lies moored within " + ClearReach.ToString("F0") + " meters with nobody on board - build one with " + Command);
			}
			GameObject viking = ZNetScene.instance.GetPrefab(VikingCore.PCPrefabHash);
			if (viking == null)
			{
				return("Couldn't find the Viking's prefab");
			}
			foreach (ZDO zdo in Placed(from).FindAll((ZDO one) => one.GetPrefab() == VikingCore.PCPrefabHash && VikingBoat.BoardOf(one) == Crossing.None && !HarborFlights.IsRider(one)))
			{
				Remove(zdo);
			}
			ships.Sort((Ship a, Ship b) => Utils.DistanceXZ(a.transform.position, from).CompareTo(Utils.DistanceXZ(b.transform.position, from)));
			if (!all)
			{
				ships.RemoveRange(1, ships.Count - 1);
			}
			Dictionary<string, int> sailing = new Dictionary<string, int>();
			int kept = 0;
			foreach (Ship ship in ships)
			{
				if (!SetSail(ship, viking, (all ? SailCrewEach : SailCrew)))
				{
					kept++;
					continue;
				}
				string name = Utils.GetPrefabName(ship.gameObject);
				sailing[name] = (sailing.TryGetValue(name, out int count) ? count : 0) + 1;
			}
			string stay = ((kept > 0) ? kept + " with no room to sail out of the berth, or not lying in it" : "");
			if (sailing.Count == 0)
			{
				return("Nothing sails: " + stay);
			}
			return(Counted(sailing) + " set out to sea and back, waiting up to 20 seconds for you to come aboard" + ((kept > 0) ? ". Left moored: " + stay : ""));
		}

		/// <summary>
		/// Has a Viking and a Dvergr fish from the test harbor's decks, in place of any already doing it - from the spots
		/// its blueprints' signs mark, or with none, some picked along the deck edges near the player
		/// </summary>
		/// <param name="from">Where the player stands</param>
		/// <returns>Who fishes and from how many spots, or why no one does</returns>
		private static string StartFishing(Vector3 from)
		{
			List<ZDO> placed = Placed(from);
			if (placed.Count == 0)
			{
				return("No test harbor stands within " + ClearReach.ToString("F0") + " meters - build one with " + Command);
			}
			foreach (ZDO zdo in placed.FindAll((ZDO one) => one.GetBool(VillageLife.FishesKey)))
			{
				Remove(zdo);
			}
			List<FishingSpots.Spot> spots = FishingSpots.Near(from, ClearReach);
			bool picked = (spots.Count == 0);
			if (picked)
			{
				spots = FishingSpots.Along(from, FishReach).FindAll(FishingSpots.Note);
			}
			if (spots.Count == 0)
			{
				return("Found no deck edge with open water in front of it within " + FishReach.ToString("F0") + " meters - stand on the harbor's decks");
			}
			int[] prefabs = { VikingCore.NPCPrefabHash, VikingCore.NPCDvergrPrefabHash };
			int fishing = 0;
			for (int i = 0; i < prefabs.Length && i < spots.Count; i++)
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(prefabs[i]);
				if (prefab == null)
				{
					continue;
				}
				// A little in from the edge, so it walks up to its first spot
				GameObject fisher = Object.Instantiate(prefab, spots[i].Stand - spots[i].Way + Vector3.up * 0.1f, Quaternion.LookRotation(spots[i].Way));
				Mark(fisher);
				fisher.GetComponent<ZNetView>().GetZDO().Set(VillageLife.FishesKey, true);
				fishing++;
			}
			return(fishing + " Fishers fish from " + spots.Count + " spots " + (picked ? "picked along the deck edges near you, as no sign reading " + FishingSpots.SignText + " marks one" : "marked by signs or picked before") +". They wait 15 seconds for a bite and move on after each catch" + ((spots.Count <= fishing) ? ", but there's no free spot to move to" : ""));
		}

		/// <summary>
		/// Puts a crew on board a moored boat and has it sail out of the harbor, past the end of its way there and back in
		/// </summary>
		/// <param name="ship">The boat</param>
		/// <param name="viking">The PC Viking's prefab</param>
		/// <param name="count">How many come on board</param>
		/// <returns>False when it has no way out, or doesn't lie in its berth</returns>
		private static bool SetSail(Ship ship, GameObject viking, int count)
		{
			HarborSail way = HarborSail.Of(ship.m_nview.GetZDO());
			if (way == null || !BoatHomes.HomeOf(ship.m_nview.GetZDO(), out Vector3 home, out Vector3 _) || Utils.DistanceXZ(home, ship.transform.position) > BoatHomes.HomeReach)
			{
				return(false);
			}
			HarborSail.Pose last = way.Poses[way.Poses.Count - 1];
			Vector3 end = VikingBoat.PlaceOf(last);
			TravelRoad road = new TravelRoad();
			road.Add(home, TravelLeg.Foot);
			if (TurnOutAtSea(end, last.Yaw, ship, out Vector3 around))
			{
				road.Add(around, TravelLeg.Sea);
			}
			road.Add(end, TravelLeg.Sea);
			VikingBoat boat = VikingBoat.Enlist(ship, "tryharbor" + ship.m_nview.GetZDO().m_uid.ID + "x" + NetTime.Now(), 0, new List<string>(), road, end, "", Vector3.zero, Vector3.zero);
			if (boat == null)
			{
				return(false);
			}
			boat.SetBerth(home);
			boat.SetKept(true);
			List<string> crew = new List<string>();
			for (int i = 0; i < Mathf.Min(count, boat.SeatCount); i++)
			{
				Transform seat = boat.Seat(i);
				GameObject instance = Object.Instantiate(viking, seat.position, seat.rotation);
				ZNetView view = instance.GetComponent<ZNetView>();
				string id = VikingIdentity.Ensure(view);
				if (id.Length == 0)
				{
					continue;
				}
				Mark(instance);
				ZDO zdo = view.GetZDO();
				zdo.Set(VillageTravel.ConfusedKey, false);
				zdo.Set(VillageTravel.GroupKey, boat.Group);
				zdo.Set(VikingBoat.BoatKey, boat.Key);
				zdo.Set(VikingBoat.BoardKey, (int)Crossing.Aboard);
				crew.Add(id);
				VillageLife life = instance.GetComponent<VillageLife>();
				if (life != null)
				{
					life.SeatAt(boat, crew.Count - 1);
				}
			}
			boat.SetCrew(crew);
			return(true);
		}

		/// <summary>
		/// Finds where a boat turns around out at sea, past the end of its way out of the harbor, as far as the water is
		/// deep enough for it and the ground has loaded
		/// </summary>
		/// <param name="end">The end of its way out</param>
		/// <param name="yaw">Which way it faces there, in degrees</param>
		/// <param name="ship">The boat</param>
		/// <param name="around">Set to the spot</param>
		/// <returns>False when it can't go as far as SailNearest</returns>
		private static bool TurnOutAtSea(Vector3 end, float yaw, Ship ship, out Vector3 around)
		{
			Vector2 way = HarborSail.Forward(yaw);
			float floor = end.y - VillageShoreBoat.Draft(Utils.GetPrefabName(ship.gameObject));
			around = end;
			float far = 0f;
			for (float past = SailStep; past <= SailFarthest; past += SailStep)
			{
				Vector3 point = end + new Vector3(way.x, 0f, way.y) * past;
				if (!(Ground(point) <= floor))
				{
					break;
				}
				around = point;
				far = past;
			}
			return(far >= SailNearest);
		}

		/// <summary>
		/// Checks that nothing the command or a player built stands where part of the layout goes
		/// </summary>
		/// <param name="origin">Where the layout stands</param>
		/// <param name="turn">How it's turned</param>
		/// <param name="min">The part's low corner in the layout</param>
		/// <param name="max">Its high corner</param>
		/// <returns>What's wrong, or null when nothing is</returns>
		private static string BuiltProblem(Vector3 origin, Quaternion turn, Vector3 min, Vector3 max)
		{
			foreach (Piece piece in Piece.s_allPieces)
			{
				if (IsBuilt(piece) && HarborTryLayout.Covers(piece.transform.position, origin, turn, min, max))
				{
					return("There's already something built at " + Coords.Of(piece.transform.position) + " - face open water with nothing in it, starting " + Ahead.ToString("F0") + " meters ahead of you");
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a piece is one the command or a player built
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True when it is</returns>
		private static bool IsBuilt(Piece piece)
		{
			return(piece != null && piece.m_nview != null && piece.m_nview.IsValid() && (piece.IsPlacedByPlayer() || piece.m_nview.GetZDO().GetBool(TriedKey)));
		}

		/// <summary>
		/// Carries the layout's stairs on down into the ground (see HarborStairs), checking that nothing built is in the
		/// way. Over water too deep for them to reach the seabed, they stay as drawn
		/// </summary>
		/// <param name="layout">The layout, the stairs added to it</param>
		/// <param name="origin">Where the layout stands</param>
		/// <param name="turn">How it's turned</param>
		/// <param name="stairs">How many stairs were added</param>
		/// <returns>What's wrong, or null when nothing is</returns>
		private static string StairsProblem(HarborTryLayout layout, Vector3 origin, Quaternion turn, out int stairs)
		{
			Vector3? stopped = layout.CarryStairsOn((Vector3 spot) => Ground(origin + turn * spot) - origin.y, out List<VillageBlueprints.Part> added);
			stairs = ((stopped == null) ? added.Count / 2 : 0);
			if (stopped != null)
			{
				Vector3 point = origin + turn * stopped.Value;
				return((Ground(point) != null) ? null : NotLoaded(point));
			}
			Vector3 half = new Vector3(HarborStairs.HalfWidth, 0f, HarborStairs.HalfWidth);
			foreach (VillageBlueprints.Part part in added.FindAll(HarborTryLayout.IsPillar))
			{
				string problem = BuiltProblem(origin, turn, part.Position - half, part.Position + half);
				if (problem != null)
				{
					return(problem);
				}
			}
			return(null);
		}

		/// <summary>
		/// Measures a piece. Dvergr Build Pieces' copy of the tall pillar is placed as the game's, so it's measured as that
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>Its size around its origin before it's turned, or null when the game has no such piece</returns>
		private static Bounds? SizeOf(VillageBlueprints.Part part)
		{
			string prefab = (HarborTryLayout.IsPillar(part) ? HarborTryLayout.PillarPrefab : part.Prefab);
			return(VillageFurnishing.Footprint(prefab, out Bounds size) ? size : (Bounds?)null);
		}

		/// <summary>
		/// Finds the ground's height
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>The height there, or null when the ground there hasn't loaded</returns>
		private static float? Ground(Vector3 point)
		{
			return((ZoneSystem.instance.IsZoneLoaded(point) && Heightmap.GetHeight(point, out float height)) ? height : (float?)null);
		}

		/// <summary>
		/// Finds the height of the ground, or of what stands on it that can't be cleared away (see HarborRocks)
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>The height there, or null when the ground there hasn't loaded</returns>
		private static float? Solid(Vector3 point)
		{
			float? ground = Ground(point);
			return((ground != null) ? HarborRocks.KeptHeight(point, ground.Value) : (float?)null);
		}

		/// <summary>
		/// Words the problem of ground that hasn't loaded
		/// </summary>
		/// <param name="point">Where</param>
		/// <returns>The problem</returns>
		private static string NotLoaded(Vector3 point)
		{
			return("The ground at " + Coords.Of(point) + " isn't loaded - try again in a moment, stand nearer to it, or raise the simulation distance in the graphics settings");
		}

		/// <summary>
		/// Checks that the ground under part of the layout has loaded and is low enough
		/// </summary>
		/// <param name="origin">Where the layout stands</param>
		/// <param name="turn">How it's turned</param>
		/// <param name="min">The part's low corner in the layout</param>
		/// <param name="max">Its high corner</param>
		/// <param name="highest">How high the ground can be</param>
		/// <param name="needs">Who needs the water, for the start of the problem, or null for a part that can stand on
		/// land under the deck's height</param>
		/// <returns>What's wrong, or null when nothing is</returns>
		private static string GroundProblem(Vector3 origin, Quaternion turn, Vector3 min, Vector3 max, float highest, string needs)
		{
			Vector3? high = HarborSite.TooHigh(Ground, origin, turn, min, max, highest);
			if (high == null)
			{
				return(null);
			}
			if (Ground(high.Value) == null)
			{
				return(NotLoaded(high.Value));
			}
			if (needs == null)
			{
				return("The shore is higher than the deck at " + Coords.Of(high.Value) + " - face the water from lower ground");
			}
			float depth = ZoneSystem.instance.m_waterLevel - highest;
			return(needs + " water" + ((depth > 0f) ? " at least " + depth.ToString("F1") + " meters deep, and it's too shallow at " : ", and there's land at ") + Coords.Of(high.Value) + " - face open water, farther out");
		}

		/// <summary>
		/// Adds to a problem with building a layout in front of the player that no shore near them had room for it, and how
		/// much it needs
		/// </summary>
		/// <param name="problem">The problem</param>
		/// <param name="room">The water the layout needs, along the shore by x and out from it by y, in meters</param>
		/// <returns>The problem with that before it</returns>
		internal static string NoShore(string problem, Vector2 room)
		{
			return("No shore within " + HarborSite.Reach.ToString("F0") + " meters of you has room for it. It needs about " + room.x.ToString("F0") + " meters of water along the shore and " + room.y.ToString("F0") + " out from it, deep enough for its boats, and flat enough ground past its stairs - stand at the water's edge where the sea is wide open. It doesn't fit in front of you either: " + problem);
		}

		/// <summary>
		/// Reads a blueprint's pieces where the blueprint has them, leaving out PlanBuild's markers
		/// </summary>
		/// <param name="name">The blueprint's file name, without its extension</param>
		/// <returns>The pieces, or null when there's no such blueprint</returns>
		internal static List<VillageBlueprints.Part> ReadParts(string name)
		{
			string resource = VillageBlueprints.ResourceNames(VillageBlueprints.CitiesFolder).Find((string path) => path.Replace('\\', '/').EndsWith(Folder + name + Extension, System.StringComparison.OrdinalIgnoreCase));
			if (resource == null)
			{
				return(null);
			}
			List<VillageBlueprints.Part> parts = new List<VillageBlueprints.Part>();
			foreach (string line in VillageBlueprints.ReadResource(resource))
			{
				VillageBlueprints.Part part = (line.StartsWith("#") ? null : VillageBlueprints.ReadPart(line, CityKind.Mistlands.Folder));
				if (part != null && !part.Prefab.StartsWith(VillageBlueprints.MarkerPrefix, System.StringComparison.OrdinalIgnoreCase))
				{
					parts.Add(part);
				}
			}
			return(parts);
		}

		/// <summary>
		/// Notes that the command placed something
		/// </summary>
		/// <param name="placed">The piece or boat</param>
		internal static void Mark(GameObject placed)
		{
			ZNetView view = placed.GetComponent<ZNetView>();
			if (view != null && view.GetZDO() != null)
			{
				view.GetZDO().Set(TriedKey, true);
			}
		}

		/// <summary>
		/// Checks whether the command placed something
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it did</returns>
		internal static bool Placed(ZDO zdo)
		{
			return(zdo.GetBool(TriedKey));
		}

		/// <summary>
		/// Takes something the command placed out of the world
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		internal static void Remove(ZDO zdo)
		{
			zdo.SetOwner(ZDOMan.GetSessionID());
			ZNetView view = ZNetScene.instance.FindInstance(zdo);
			if (view != null)
			{
				view.Destroy();
			}
			else
			{
				ZDOMan.instance.DestroyZDO(zdo);
			}
		}

		/// <summary>
		/// Finds what the command placed within ClearReach of a point
		/// </summary>
		/// <param name="from">The point</param>
		/// <returns>The pieces, boats, valkyries and everyone it brought</returns>
		internal static List<ZDO> Placed(Vector3 from)
		{
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(from, ClearReach, zdos);
			return(zdos.FindAll((ZDO zdo) => Placed(zdo) && Utils.DistanceXZ(zdo.GetPosition(), from) <= ClearReach));
		}

		/// <summary>
		/// Takes away what the command placed within ClearReach of the player, lets the seabed back down and brings the
		/// waves back
		/// </summary>
		/// <param name="from">Where the player stands</param>
		/// <returns>What was taken away</returns>
		private static string Clear(Vector3 from)
		{
			List<ZDO> placed = Placed(from);
			foreach (ZDO zdo in placed)
			{
				Remove(zdo);
			}
			RaisedGround.Clear(from, ClearReach);
			CalmWater.Clear(from, ClearReach);
			return("Took away " + placed.Count + " pieces, boats, valkyries and Vikings of the test harbor within " + ClearReach.ToString("F0") + " meters, let the seabed back down and brought the waves back");
		}
	}
}
