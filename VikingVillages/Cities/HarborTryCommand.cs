using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_tryharbor console command, for trying out harbor buildings before there are harbors - two buildings over the
	/// water in front of the player joined by a bridge, or the one named alone (see HarborTryLayout), the seabed raised
	/// under their pillars (see RaisedGround), a boat moored where a sign names one and the waves around them kept small
	/// (see CalmWater) - and taking them all away again
	/// </summary>
	internal static class HarborTryCommand
	{
		private const string Command = "vv_tryharbor";
		private const string ClearWord = "clear";
		private const string Options = "[<blueprint>|" + ClearWord + "]";

		/// <summary>
		/// The blueprints of the two buildings and the bridge, in Blueprints\Cities\Mistlands
		/// </summary>
		private const string FirstBuilding = "Harbor_Test_1";
		private const string SecondBuilding = "Harbor_Test_2";
		private const string BridgeTile = "Bridge";
		private const string Folder = "/Mistlands/";
		private const string Extension = ".blueprint";

		/// <summary>
		/// On every piece and boat the command placed, that it did
		/// </summary>
		private static readonly int TriedKey = "kriona.VikingVillages.tryHarbor".GetStableHashCode();

		/// <summary>
		/// How high over the water the decks' tops stand, how far in front of the player the buildings start, and how far
		/// from the player clear reaches, in meters
		/// </summary>
		private const float DeckAbove = 2f;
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
		/// How far apart the ground under the buildings and boats is checked, in meters
		/// </summary>
		private const float CheckStep = 2f;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, Options + " - builds the two test harbor buildings over the water in front of you, joined by a bridge, with the seabed raised under their pillars, a karve moored on the far side and the waves kept small. With the name of a Mistlands blueprint, like Base, builds that one alone. Run it again facing elsewhere to build more. " + ClearWord + " takes them all away, lets the seabed back down and brings the waves back", Run, isCheat: true, optionsFetcher: Words);
		}

		/// <summary>
		/// Lists the words the command takes - the Mistlands' blueprints by name, and the one that clears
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
				message = "Usage: " + Command + " " + Options + ". The blueprints are " + string.Join(", ", Words().FindAll((string name) => name != ClearWord));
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
		/// Builds the buildings, bridge and boats in front of the player, the side with the boats facing away from them
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="alone">The blueprint to build alone, or null for the two test buildings</param>
		/// <returns>What was built, or why nothing was</returns>
		private static string Build(Player player, string alone)
		{
			List<VillageBlueprints.Part> first = ReadParts(alone ?? FirstBuilding);
			List<VillageBlueprints.Part> second = ((alone == null) ? ReadParts(SecondBuilding) : null);
			List<VillageBlueprints.Part> tile = ReadParts(BridgeTile);
			if (first == null || (alone == null && second == null) || tile == null)
			{
				return("Couldn't find the blueprints " + ((alone == null) ? FirstBuilding + ", " + SecondBuilding : alone) + " and " + BridgeTile);
			}
			System.Func<string, bool> isBoat = (string text) => TravelTime.BiomeOfBoat(text) >= 0;
			HarborTryLayout layout = ((alone == null) ? HarborTryLayout.Make(first, second, tile, isBoat) : HarborTryLayout.Alone(first, tile, isBoat));
			if (layout == null)
			{
				return(((alone == null) ? "One of the blueprints" : alone) + " has no large Dvergr beams under its deck");
			}
			float water = ZoneSystem.instance.m_waterLevel;
			Vector3 facing = HarborTryLayout.HammerWay(player.transform.forward);
			Quaternion turn = Quaternion.LookRotation(-facing);
			Vector3 origin = player.transform.position + facing * (Ahead + layout.Max.z) - turn * Vector3.right * ((layout.Min.x + layout.Max.x) / 2f);
			origin.y = water + DeckAbove;
			string problem = BuiltProblem(origin, turn, layout.Min, layout.Max) ?? GroundProblem(origin, turn, layout.Min, layout.Max, water, "The buildings need");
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
			string message = "Built " + (alone ?? "the test harbor") + " at " + Coords.Of(origin) + " from " + built + " pieces, its decks " + DeckAbove.ToString("F0") + " meters over the water, the waves around it kept to " + (CalmWater.WaveShare * 100f).ToString("F0") + "% and the seabed raised up to " + raised.ToString("F1") + " meters under its pillars" + boats;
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
				if (piece == null || piece.m_nview == null || !piece.m_nview.IsValid() || (!piece.IsPlacedByPlayer() && !piece.m_nview.GetZDO().GetBool(TriedKey)))
				{
					continue;
				}
				if (HarborTryLayout.Covers(piece.transform.position, origin, turn, min, max))
				{
					return("There's already something built at " + Coords.Of(piece.transform.position) + " - face open water with nothing in it, starting " + Ahead.ToString("F0") + " meters ahead of you");
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks that the ground under part of the layout has loaded and is low enough
		/// </summary>
		/// <param name="origin">Where the layout stands</param>
		/// <param name="turn">How it's turned</param>
		/// <param name="min">The part's low corner in the layout</param>
		/// <param name="max">Its high corner</param>
		/// <param name="highest">How high the ground can be</param>
		/// <param name="needs">Who needs the water, for the start of the problem</param>
		/// <returns>What's wrong, or null when nothing is</returns>
		private static string GroundProblem(Vector3 origin, Quaternion turn, Vector3 min, Vector3 max, float highest, string needs)
		{
			for (float x = min.x; x < max.x + CheckStep; x += CheckStep)
			{
				for (float z = min.z; z < max.z + CheckStep; z += CheckStep)
				{
					Vector3 point = origin + turn * new Vector3(Mathf.Min(x, max.x), 0f, Mathf.Min(z, max.z));
					if (!ZoneSystem.instance.IsZoneLoaded(point) || !Heightmap.GetHeight(point, out float height))
					{
						return("The ground at " + Coords.Of(point) + " hasn't loaded yet - try again in a moment");
					}
					if (height >= highest)
					{
						return(needs + " water at least " + (ZoneSystem.instance.m_waterLevel - highest).ToString("F1") + " meters deep, and it's too shallow at " + Coords.Of(point) + " - face open water, farther out");
					}
				}
			}
			return(null);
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
