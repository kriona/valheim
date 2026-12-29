using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_tryharbor console command, for trying out harbor buildings before there are harbors - the Gate and the Roost
	/// joined by a bridge, or the blueprint named alone (see HarborTryLayout), the Gate on the shore when the player is
	/// near one (see HarborSite) and the rest over the water, the seabed raised under their pillars (see RaisedGround), a
	/// boat moored where a sign names one and the waves around them kept small (see CalmWater) - and taking them all away
	/// again
	/// </summary>
	internal static class HarborTryCommand
	{
		private const string Command = "vv_tryharbor";
		private const string ClearWord = "clear";
		private const string LayoutWord = "layout";
		private const string Options = "[<blueprint>|" + LayoutWord + "|" + ClearWord + "]";

		/// <summary>
		/// The blueprints of the two buildings, the one LayoutWord builds with them, the bridge and the crossroads, in
		/// Blueprints\Cities\Mistlands
		/// </summary>
		internal const string FirstBuilding = "Gate";
		internal const string SecondBuilding = "Roost";
		internal const string PlainBuilding = "Base_3x3";
		internal const string BridgeTile = "Bridge";
		internal const string Crossroads = "Bridge_Crossroads";
		private const string Folder = "/Mistlands/";
		private const string Extension = ".blueprint";

		/// <summary>
		/// On every piece and boat the command placed, that it did
		/// </summary>
		private static readonly int TriedKey = "kriona.VikingVillages.tryHarbor".GetStableHashCode();

		/// <summary>
		/// How far in front of the player the buildings start, and how far from the player clear reaches, in meters
		/// </summary>
		private const float Ahead = 10f;
		private const float ClearReach = 150f;

		/// <summary>
		/// How far around a pillar's middle the seabed is raised, and how far up the pillar it comes, in meters
		/// </summary>
		private const float MoundRadius = 2.5f;
		private const float MoundOver = 0.5f;

		/// <summary>
		/// How far past the buildings the water is kept calm for the boats moored at them, in meters
		/// </summary>
		private const float BoatRoom = 6f;

		/// <summary>
		/// The most tiles LayoutWord's buildings go farther apart to leave room for both their boats' ways out and bridges
		/// </summary>
		private const int MostSpread = 3;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, Options + " - builds the Gate on the shore near you and the Roost out over the water, joined by a bridge, with the seabed raised under their pillars and the waves kept small. Away from a shore, builds them over the water in front of you. With the name of a Mistlands blueprint, like " + PlainBuilding + ", builds that one alone. " + LayoutWord + " builds five buildings with bridges planned between them all. Run it again facing elsewhere to build more. " + ClearWord + " takes them all away, lets the seabed back down and brings the waves back", Run, isCheat: true, optionsFetcher: Words);
		}

		/// <summary>
		/// Lists the words the command takes - the Mistlands' blueprints by name, the one that builds several joined by
		/// bridges and the one that clears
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
			words.Add(LayoutWord);
			words.Add(ClearWord);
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
				message = "Usage: " + Command + " " + Options + ". The blueprints are " + string.Join(", ", Words().FindAll((string name) => name != ClearWord && name != LayoutWord));
			}
			else if (word == ClearWord)
			{
				message = Clear(player.transform.position);
			}
			else
			{
				message = Build(player, word);
			}
			Plugin.Log.LogInfo("Harbor: " + message);
			args.Context.AddString(message);
		}

		/// <summary>
		/// Builds the buildings, bridge and boats - with their stairs down on the shore when the player is near one they
		/// fit on, or else in front of the player, the side with the boats facing away from them
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="alone">The blueprint to build alone, LayoutWord for several joined by bridges, or null for the two
		/// test buildings</param>
		/// <returns>What was built, or why nothing was</returns>
		private static string Build(Player player, string alone)
		{
			string problem = LayOut(alone, out HarborTryLayout layout, out string joined);
			if (problem != null)
			{
				return(problem);
			}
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
			bool shore = HarborSite.OnShore(layout, Ground, Solid, taken, player.transform.position, facing, water, water + HarborDeck.DeckAbove, out Vector3 origin, out Quaternion turn);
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
			if (problem != null)
			{
				return(problem);
			}
			bool hasStairs = HarborStairs.Find(layout.Parts).Count > 0;
			problem = StairsProblem(layout, origin, turn, out int stairs);
			if (problem != null)
			{
				return(problem);
			}
			List<Vector3> moorings = new List<Vector3>();
			foreach (HarborTryLayout.Berth berth in layout.Berths)
			{
				string boat = TravelTime.BoatPrefab(TravelTime.BiomeOfBoat(berth.Boat));
				VillageDocks.HalfSize(boat, out float halfBeam, out float halfLength);
				Vector3 spot = berth.Edge + berth.Outward * (VillageDocks.Gap + halfBeam);
				Vector3 half = new Vector3(Mathf.Abs(berth.Outward.x) * halfBeam + Mathf.Abs(berth.Bow.x) * halfLength, 0f, Mathf.Abs(berth.Outward.z) * halfBeam + Mathf.Abs(berth.Bow.z) * halfLength);
				problem = BuiltProblem(origin, turn, spot - half, spot + half) ?? GroundProblem(origin, turn, spot - half, spot + half, water - VillageShoreBoat.Draft(boat), "The " + berth.Boat + " needs");
				if (problem != null)
				{
					return(problem);
				}
				moorings.Add(spot);
			}
			if (layout.Berths.Count > 0)
			{
				float floor = water;
				foreach (HarborTryLayout.Berth berth in layout.Berths)
				{
					floor = Mathf.Min(floor, water - VillageShoreBoat.Draft(TravelTime.BoatPrefab(TravelTime.BiomeOfBoat(berth.Boat))));
				}
				// Water too far off to have loaded counts as deep
				HarborLanes lanes = layout.Lanes(BerthRoom, (Vector3 spot) => !(Ground(origin + turn * spot) > floor));
				List<int> shut = lanes.ShutIn();
				if (shut.Count > 0)
				{
					return("The " + layout.Berths[shut[0]].Boat + " at " + Coords.Of(origin + turn * moorings[shut[0]]) + " would be shut in, with no way out to open water between the buildings, bridges, other boats and shallows - face open water, or move its sign in the blueprint");
				}
				layout.PointBows(lanes);
			}
			List<RaisedGround.Mound> mounds = new List<RaisedGround.Mound>();
			foreach (Vector3 foot in layout.Feet)
			{
				Vector3 spot = origin + turn * foot;
				mounds.Add(new RaisedGround.Mound { Center = spot, Radius = MoundRadius, Height = spot.y + MoundOver });
			}
			float raised = RaisedGround.Raise(mounds);
			if (raised < 0f)
			{
				// Clearing goes by whole zones, so it would take the ground from under buildings placed before
				if (Placed(origin).Count == 0)
				{
					RaisedGround.Clear(origin, ClearReach);
				}
				return("Couldn't raise the seabed there - try again in a moment");
			}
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
			string boats = "";
			for (int i = 0; i < moorings.Count; i++)
			{
				boats += Moor(layout.Berths[i], origin, turn, moorings[i], water);
			}
			Vector3 size = layout.Max - layout.Min;
			CalmWater.Add(origin + turn * ((layout.Min + layout.Max) / 2f), turn * Vector3.right, new Vector2(size.x / 2f + BoatRoom, size.z / 2f + BoatRoom));
			string message = "Built " + ((alone == null || alone == LayoutWord) ? "the test harbor" : alone) + " at " + Coords.Of(origin) + " from " + built + " pieces" + joined + ", its decks " + HarborDeck.DeckAbove.ToString("F0") + " meters over the water, the waves around it kept to " + (CalmWater.WaveShare * 100f).ToString("F0") + "% and the seabed raised up to " + raised.ToString("F1") + " meters under its pillars" + ((stairs > 0) ? ", with " + stairs + " more stairs down into the ground" : "") + boats + ((hasStairs && !shore) ? ". Its stairs don't come down on land, since no shore within " + HarborSite.Reach.ToString("F0") + " meters of you has room for it and flat enough ground past the stairs" : "");
			if (missing.Count > 0)
			{
				List<string> left = new List<string>();
				foreach (KeyValuePair<string, int> entry in missing)
				{
					left.Add(entry.Key + " x" + entry.Value);
				}
				message += ". Left out pieces neither the game nor the installed Dvergr Build Pieces could place: " + string.Join(", ", left);
			}
			return(message);
		}

		/// <summary>
		/// Lays out what the command builds
		/// </summary>
		/// <param name="alone">The blueprint to build alone, LayoutWord for several joined by bridges, or null for the two
		/// test buildings</param>
		/// <param name="layout">Set to the layout</param>
		/// <param name="joined">Set to how the bridges join the buildings, for the command's message</param>
		/// <returns>What's wrong, or null when nothing is</returns>
		private static string LayOut(string alone, out HarborTryLayout layout, out string joined)
		{
			layout = null;
			joined = "";
			bool several = alone == LayoutWord;
			string[] names = (several ? new[] { FirstBuilding, SecondBuilding, PlainBuilding, BridgeTile, Crossroads } : ((alone == null) ? new[] { FirstBuilding, SecondBuilding, BridgeTile } : new[] { alone, BridgeTile }));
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
			if (several)
			{
				layout = HarborTryLayout.Joined(Plots(parts, BerthRoom), parts[BridgeTile], parts[Crossroads], isBoat, out HarborBridges bridges);
				int posts = bridges.Tiles.FindAll((HarborBridges.Tile spot) => spot.Post).Count;
				joined = ", with " + (bridges.Tiles.Count - posts) + " tiles of bridge and " + posts + " crossroads" + ((bridges.Unreached.Count > 0) ? ", and " + bridges.Unreached.Count + " buildings no bridge reaches without shutting a boat in or crossing something" : "");
			}
			else if (alone == null)
			{
				layout = HarborTryLayout.Make(parts[FirstBuilding], parts[SecondBuilding], parts[BridgeTile], isBoat);
			}
			else
			{
				layout = HarborTryLayout.Alone(parts[alone], ((alone == BridgeTile) ? null : parts[BridgeTile]), isBoat);
			}
			return(null);
		}

		/// <summary>
		/// Places the buildings of the harbor LayoutWord builds on the grid - the Gate with its stairs to land, a Base in
		/// front of it with two more to its sides farther out, turned each a different way, and the Roost out past them -
		/// each turned on from there when a boat would be shut in otherwise (see HarborPlot.Beside), and all of them farther
		/// apart when that isn't enough
		/// </summary>
		/// <param name="parts">The blueprints' pieces, by name</param>
		/// <param name="berth">Gives how much water a boat a sign names needs (see HarborPlot)</param>
		/// <returns>The buildings, the Gate first</returns>
		internal static List<HarborPlot> Plots(Dictionary<string, List<VillageBlueprints.Part>> parts, System.Func<string, Vector2?> berth)
		{
			HarborDeck gate = HarborDeck.Find(parts[FirstBuilding]);
			HarborDeck plain = HarborDeck.Find(parts[PlainBuilding]);
			Vector3 inland = HarborStairs.Find(gate.Parts)[0].Outward;
			int quarters = 0;
			while (Vector3.Dot(HarborTryLayout.Turn(Vector3.forward, HarborPlot.WayOf(quarters)) * inland, Vector3.forward) < 0.5f)
			{
				quarters++;
			}
			List<HarborPlot> plots = null;
			for (int more = 0; more <= MostSpread; more++)
			{
				plots = new List<HarborPlot> { new HarborPlot(gate, new Vector2Int(0, 0), quarters, berth) };
				plots.Add(HarborPlot.Beside(plots, plain, new Vector2Int(0, -5 - more), 0, berth));
				plots.Add(HarborPlot.Beside(plots, plain, new Vector2Int(-5 - more, -7 - more), 1, berth));
				plots.Add(HarborPlot.Beside(plots, plain, new Vector2Int(5 + more, -7 - more), 2, berth));
				plots.Add(HarborPlot.Beside(plots, HarborDeck.Find(parts[SecondBuilding]), new Vector2Int(0, -10 - more * 2), 3, berth));
				if (HarborLanes.For(plots).ShutIn().Count == 0 && HarborPlot.Bridges(plots).Unreached.Count == 0)
				{
					break;
				}
			}
			return(plots);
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
		/// Moors a boat at its berth
		/// </summary>
		/// <param name="berth">The berth</param>
		/// <param name="origin">Where the layout stands</param>
		/// <param name="turn">How it's turned</param>
		/// <param name="spot">Where the boat's middle goes in the layout</param>
		/// <param name="water">The sea's level</param>
		/// <returns>What was moored, for the end of the command's message</returns>
		private static string Moor(HarborTryLayout.Berth berth, Vector3 origin, Quaternion turn, Vector3 spot, float water)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(TravelTime.BoatPrefab(TravelTime.BiomeOfBoat(berth.Boat)));
			if (prefab == null)
			{
				return(", with no " + berth.Boat + ", as the game has none");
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
			return(", with a " + prefab.name + " moored at it");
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
		/// Finds the ground's height
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>The height there, or null when the ground there hasn't loaded</returns>
		private static float? Ground(Vector3 point)
		{
			return((ZoneSystem.instance.IsZoneLoaded(point) && Heightmap.GetHeight(point, out float height)) ? height : (float?)null);
		}

		/// <summary>
		/// Finds the height of the ground, or of the rock standing on it
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>The height there, or null when the ground there hasn't loaded</returns>
		private static float? Solid(Vector3 point)
		{
			float? ground = Ground(point);
			if (ground == null)
			{
				return(null);
			}
			return(ZoneSystem.instance.GetStaticSolidHeight(new Vector3(point.x, ground.Value, point.z), out float height, out _) ? Mathf.Max(ground.Value, height) : ground);
		}

		/// <summary>
		/// Words the problem of ground that hasn't loaded
		/// </summary>
		/// <param name="point">Where</param>
		/// <returns>The problem</returns>
		private static string NotLoaded(Vector3 point)
		{
			return("The ground at " + Coords.Of(point) + " hasn't loaded yet - try again in a moment");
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
			return(needs + " water at least " + (ZoneSystem.instance.m_waterLevel - highest).ToString("F1") + " meters deep, and it's too shallow at " + Coords.Of(high.Value) + " - face open water, farther out");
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
				VillageBlueprints.Part part = (line.StartsWith("#") ? null : VillageBlueprints.ReadPart(line));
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
		private static void Mark(GameObject placed)
		{
			ZNetView view = placed.GetComponent<ZNetView>();
			if (view != null && view.GetZDO() != null)
			{
				view.GetZDO().Set(TriedKey, true);
			}
		}

		/// <summary>
		/// Finds what the command placed within ClearReach of a point
		/// </summary>
		/// <param name="from">The point</param>
		/// <returns>The pieces and boats</returns>
		private static List<ZDO> Placed(Vector3 from)
		{
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(from, ClearReach, zdos);
			return(zdos.FindAll((ZDO zdo) => zdo.GetBool(TriedKey) && Utils.DistanceXZ(zdo.GetPosition(), from) <= ClearReach));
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
			RaisedGround.Clear(from, ClearReach);
			CalmWater.Clear(from, ClearReach);
			return("Took away " + placed.Count + " pieces and boats of the test harbor within " + ClearReach.ToString("F0") + " meters, let the seabed back down and brought the waves back");
		}
	}
}
