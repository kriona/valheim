using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Eternal Pyre of a village of the Deep North, put up with its paths on open ground near its fire, off the
	/// paths - it draws embers to it, which the vikings pick for the ember charges that blast gold (see GoldBlasts)
	/// </summary>
	/// <remarks>
	/// Where it goes is worked out before the ground is reshaped, on the village's ground with its paths marked, and it's
	/// put up once it has been, standing on the ground as it ends up. It's one of the village's own pieces, like those it
	/// was generated with - it breaks into what it's built of, and the vikings build it back, as long as it stands within
	/// the village
	/// </remarks>
	internal static class VillagePyre
	{
		/// <summary>
		/// How much room the pyre needs around it, how far from the fire it stands at the least, and how far it's looked
		/// for, in meters
		/// </summary>
		private const float PyreRoom = 1.5f;
		private const float PyreLeast = 8f;
		private const float PyreSearch = 30f;

		/// <summary>
		/// Where a village's pyre goes, and whether the ground under it is flattened for it
		/// </summary>
		internal class Plan
		{
			public Vector3 Spot;
			public bool Flatten;
		}

		/// <summary>
		/// Checks whether a village gets an Eternal Pyre - one of the Deep North
		/// </summary>
		/// <param name="biome">The village's biome (see VillageCooking.GameBiomeAt)</param>
		/// <returns>True when it does</returns>
		public static bool GetsPyre(Heightmap.Biome biome)
		{
			return(biome == Heightmap.Biome.DeepNorth);
		}

		/// <summary>
		/// Works out where a village's pyre goes - on the open ground nearest the fire, at least PyreLeast from it -
		/// keeping the ground around it clear of what's found after
		/// </summary>
		/// <param name="grid">The village's ground, with its paths marked</param>
		/// <param name="fire">Where the village's fire stands or goes</param>
		/// <returns>Where it goes, or null when there's no ground for it</returns>
		public static Plan Find(VillagePaths.Grid grid, Vector3 fire)
		{
			if (!VillagePaths.FindLevelSpot(grid, fire, PyreRoom, PyreLeast, PyreSearch, out Vector3 spot, out bool flatten))
			{
				return(null);
			}
			grid.Mark(new List<VillagePaths.Blocker> { new VillagePaths.Blocker { Center = spot, Radius = PyreRoom, Kind = VillagePaths.Kind.Avoid } });
			return(new Plan { Spot = spot, Flatten = flatten });
		}

		/// <summary>
		/// Puts a village's pyre up where it goes, on the ground as it ends up - flattening it first when it needs it -
		/// and notes it among the village's pieces when it stands within the village, for its vikings to build back. Its
		/// pieces are usually noted after this, along with the rest, and are only noted here when they were noted before
		/// </summary>
		/// <param name="plan">Where it goes</param>
		/// <param name="farm">Where the farm's generator stands</param>
		public static void Build(Plan plan, Vector3 farm)
		{
			Vector3 at = plan.Spot;
			if (plan.Flatten)
			{
				VillagePaths.Flatten(at);
			}
			else
			{
				at.y = ZoneSystem.instance.GetGroundHeight(at);
			}
			List<PieceRecord> placed = new List<PieceRecord>();
			VillageWisps.Place(ResourceBook.EmberPyre, at, placed);
			Village village = Village.ForFarm(farm);
			if (village != null)
			{
				VillageRecords.Add(village, placed.FindAll((PieceRecord piece) => village.OwnsPiece(piece.Position)));
			}
			Plugin.Log.LogInfo("Put up an Eternal Pyre in the village at " + Coords.Of(farm));
		}
	}
}
