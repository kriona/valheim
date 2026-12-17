using System.Collections.Generic;
using System.Text;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What debug mode shows on looking at a piece of a village's field or pen fence - the field's crops, size and how
	/// many of its spots grow, are tilled or stand empty, or the pen's animal, its spawners and the animals in it, in
	/// debug mode's gray with each line's header darker (see DebugText and FarmDebugHoverPatch)
	/// </summary>
	internal static class FarmDebug
	{
		/// <summary>
		/// How far either side of a fence's line a piece can stand and still be part of it, in meters
		/// </summary>
		internal const float FenceBand = 1f;

		/// <summary>
		/// How long the text for a piece is kept before it's worked out again, in seconds
		/// </summary>
		private const float KeepFor = 1f;

		/// <summary>
		/// The piece last described, its text and when it was worked out, in Time.time
		/// </summary>
		private static Piece lastPiece;
		private static string lastText = "";
		private static float lastAt = float.MinValue;

		/// <summary>
		/// Checks whether a point in a field's or pen's frame stands on its fence - within FenceBand of the edge of the
		/// ground inside it, on either side
		/// </summary>
		/// <param name="local">The point, across and along it</param>
		/// <param name="half">Half its size inside its fence, across and along it, in meters</param>
		/// <param name="band">How far either side of the fence's line it can be, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool OnFence(Vector2 local, Vector2 half, float band)
		{
			float x = Mathf.Abs(local.x);
			float y = Mathf.Abs(local.y);
			if (x > half.x + band || y > half.y + band)
			{
				return(false);
			}
			return(x >= half.x - band || y >= half.y - band);
		}

		/// <summary>
		/// Gets a point's place in a field's or pen's frame
		/// </summary>
		/// <param name="point">The point in the world</param>
		/// <param name="center">The field's or pen's middle</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		/// <returns>The point, across and along it</returns>
		internal static Vector2 ToLocal(Vector3 point, Vector3 center, float yaw)
		{
			Vector3 local = FarmPlots.Turn(point - center, -yaw);
			return(new Vector2(local.x, local.z));
		}

		/// <summary>
		/// Describes the field or pen whose fence a piece is part of, kept for KeepFor seconds while the same piece is
		/// looked at
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>The text, or "" when it's part of no field's or pen's fence</returns>
		public static string Describe(Piece piece)
		{
			if (piece == lastPiece && Time.time < lastAt + KeepFor)
			{
				return(lastText);
			}
			lastPiece = piece;
			lastAt = Time.time;
			lastText = Work(piece);
			return(lastText);
		}

		/// <summary>
		/// Describes every field and pen of a village, for the test log's snapshot (see TestLog.Snapshot), the plots,
		/// the city's fields and the pens each timed for its timing line (see SnapshotClock)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>A line for each, or "" for a village with none</returns>
		public static string DescribeFarm(Village village)
		{
			if (village == null || village.Zdo == null)
			{
				return("");
			}
			StringBuilder text = new StringBuilder();
			int was = SnapshotClock.Switch(SnapshotClock.VillageFarmPlots);
			foreach (FarmPlots.Plot plot in FarmPlots.Of(village.Zdo))
			{
				text.Append(DebugText.Plain(Field(plot)).Replace("\n", " - ") + "\n");
			}
			SnapshotClock.Switch(SnapshotClock.VillageCityFields);
			foreach (CityFarms.FieldRecord field in CityFields.Fields(village))
			{
				text.Append(DebugText.Plain(CityField(village, field)).Replace("\n", " - ") + "\n");
			}
			SnapshotClock.Switch(SnapshotClock.VillagePens);
			foreach (FarmPens.Pen pen in FarmPens.Of(village.Zdo))
			{
				text.Append(DebugText.Plain(Pen(pen)).Replace("\n", " - ") + "\n");
			}
			SnapshotClock.Switch(was);
			return(text.ToString());
		}

		/// <summary>
		/// Works out the text for a piece (see Describe)
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>The text, or ""</returns>
		private static string Work(Piece piece)
		{
			Vector3 position = piece.transform.position;
			Village village = Village.Find(position);
			if (village == null || village.Zdo == null)
			{
				return("");
			}
			foreach (FarmPlots.Plot plot in FarmPlots.Of(village.Zdo))
			{
				if (OnFence(ToLocal(position, plot.Center, plot.Yaw), FarmPlots.FenceHalf(plot.Beds.Count), FenceBand))
				{
					return(Field(plot));
				}
			}
			foreach (CityFarms.FieldRecord field in CityFields.Fields(village))
			{
				if (OnFence(ToLocal(position, field.Center, field.Yaw), CityFields.FenceHalf(field), FenceBand))
				{
					return(CityField(village, field));
				}
			}
			foreach (FarmPens.Pen pen in FarmPens.Of(village.Zdo))
			{
				if (OnFence(ToLocal(position, pen.Center, pen.Yaw), FarmPens.Half(pen.Animal), FenceBand))
				{
					return(Pen(pen));
				}
			}
			return("");
		}

		/// <summary>
		/// Describes a field - its crops, where it stands, its size, and how many of its spots grow something, how many
		/// stand empty and how many of those aren't tilled
		/// </summary>
		/// <param name="plot">The field</param>
		/// <returns>The text</returns>
		private static string Field(FarmPlots.Plot plot)
		{
			Vector2 half = FarmPlots.FenceHalf(plot.Beds.Count);
			List<FarmPlots.Spot> spots = FarmPlots.Spots(plot);
			int growing = 0;
			int seeds = 0;
			int untilled = 0;
			foreach (FarmPlots.Spot spot in spots)
			{
				if (spot.Seed)
				{
					seeds++;
				}
				if (FarmFields.Growing(spot))
				{
					growing++;
				}
				else if (!FarmFields.Tilled(spot.Position))
				{
					untilled++;
				}
			}
			StringBuilder text = new StringBuilder();
			text.Append("Field: " + string.Join(", ", plot.Beds));
			text.Append("\nAt: " + Coords.Of(plot.Center, "F1") + ", turned " + plot.Yaw.ToString("F0") + ", " + (half.x * 2f).ToString("F0") + "x" + (half.y * 2f).ToString("F0") + "m inside its fence");
			text.Append("\nSpots: " + spots.Count + " (" + seeds + " for seeds), " + growing + " growing, " + (spots.Count - growing) + " empty, " + untilled + " of them not tilled");
			return(DebugText.Gray(text.ToString()));
		}

		/// <summary>
		/// Describes one of a city's fields - its crop, where it stands, its size, how many of its spots grow something,
		/// how many stand empty and how many of those aren't tilled, and the same for the quarter ready today (see
		/// CityFields)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="field">The field</param>
		/// <returns>The text</returns>
		private static string CityField(Village village, CityFarms.FieldRecord field)
		{
			Vector2 half = CityFields.FenceHalf(field);
			Crops.Crop crop = Crops.Find(field.Crop);
			bool grownFromSeeds = (crop != null && crop.SeedSapling != null);
			int ready = CityFields.ReadyToday(village);
			int spots = 0;
			int seeds = 0;
			int growing = 0;
			int untilled = 0;
			int readySpots = 0;
			int readyGrowing = 0;
			for (int quarter = 0; quarter < CityFields.Quarters; quarter++)
			{
				foreach (FarmPlots.Spot spot in CityFields.PlantSpots(field, quarter, grownFromSeeds))
				{
					spots++;
					bool grows = FarmFields.Growing(spot);
					if (spot.Seed)
					{
						seeds++;
					}
					if (grows)
					{
						growing++;
					}
					else if (!FarmFields.Tilled(spot.Position))
					{
						untilled++;
					}
					if (quarter == ready)
					{
						readySpots++;
						readyGrowing += (grows ? 1 : 0);
					}
				}
			}
			StringBuilder text = new StringBuilder();
			text.Append("Field: " + field.Crop + ", the city's");
			text.Append("\nAt: " + Coords.Of(field.Center, "F1") + ", turned " + field.Yaw.ToString("F0") + ", " + (half.x * 2f).ToString("F0") + "x" + (half.y * 2f).ToString("F0") + "m inside its fence");
			text.Append("\nSpots: " + spots + " (" + seeds + " for seeds), " + growing + " growing, " + (spots - growing) + " empty, " + untilled + " of them not tilled");
			text.Append("\nToday: " + ((ready >= 0) ? "quarter " + ready + " ready - " + readySpots + " spots, " + readyGrowing + " growing, " + (readySpots - readyGrowing) + " empty" : "its crops not planted yet"));
			return(DebugText.Gray(text.ToString()));
		}

		/// <summary>
		/// Describes a pen - its animal, where it stands, its size, its spawners standing out of those it was built with,
		/// and the animals of its kind inside it, how many are tamed and how many are the village's livestock
		/// </summary>
		/// <param name="pen">The pen</param>
		/// <returns>The text</returns>
		private static string Pen(FarmPens.Pen pen)
		{
			Vector2 half = FarmPens.Half(pen.Animal);
			Livestock.Animal kind = Livestock.Find(pen.Animal);
			int spawnerHash = Livestock.SpawnerPrefab.GetStableHashCode();
			int spawners = 0;
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				if (instance.Key.GetPrefab() == spawnerHash && Inside(instance.Key.GetPosition(), pen, half))
				{
					spawners++;
				}
			}
			int animals = 0;
			int tamed = 0;
			int livestock = 0;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead() || Utils.GetPrefabName(character.gameObject) != pen.Animal || !Inside(character.transform.position, pen, half))
				{
					continue;
				}
				animals++;
				if (character.IsTamed())
				{
					tamed++;
				}
				if (FarmSpawns.IsLivestock(character))
				{
					livestock++;
				}
			}
			StringBuilder text = new StringBuilder();
			text.Append("Pen: " + pen.Animal + ((kind != null && kind.Calm) ? " (calm, kept while UntameableLivestock is on)" : ""));
			text.Append("\nAt: " + Coords.Of(pen.Center, "F1") + ", turned " + pen.Yaw.ToString("F0") + ", " + (half.x * 2f).ToString("F0") + "x" + (half.y * 2f).ToString("F0") + "m inside its fence");
			text.Append("\nSpawners: " + spawners + " of " + FarmPens.SpawnerSpots(pen.Animal).Count);
			text.Append("\nAnimals inside: " + animals + ", " + tamed + " tamed, " + livestock + " the village's livestock");
			return(DebugText.Gray(text.ToString()));
		}

		/// <summary>
		/// Checks whether a point stands inside a pen's fence
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="pen">The pen</param>
		/// <param name="half">Half its size inside its fence, across and along it, in meters</param>
		/// <returns>True when it does</returns>
		private static bool Inside(Vector3 point, FarmPens.Pen pen, Vector2 half)
		{
			Vector2 local = ToLocal(point, pen.Center, pen.Yaw);
			return(Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y);
		}
	}
}
