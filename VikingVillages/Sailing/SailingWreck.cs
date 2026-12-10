using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A Sailing ship wrecked at sea (see EVENTS.md) - one of its Vikings swims ashore with what the ship was, kept on
	/// their ZDO, builds it again at the water's edge and sails back for the rest, who tread water where it went down
	/// until it comes for them, along with any player who was on board, then goes on its way to the edge of the world
	/// </summary>
	internal static class SailingWreck
	{
		/// <summary>
		/// On the Viking who builds the ship again, what it was (see Record), and on each of its crew, when it was wrecked,
		/// in ZNet time ticks
		/// </summary>
		public static readonly int WreckKey = "kriona.VikingVillages.sailingWreck".GetStableHashCode();
		public static readonly int WreckedAtKey = "kriona.VikingVillages.sailingWreckedAt".GetStableHashCode();

		/// <summary>
		/// The longest the crew treads water for the ship to come back for them, in seconds, before they swim for the
		/// shore like any Vikings wrecked at sea
		/// </summary>
		internal const float TreadMost = 600f;

		/// <summary>
		/// How near a player swimming has to be to a Viking treading water after a wreck for no rescue ship to come for
		/// them, as the rebuilt ship comes for them both, in meters
		/// </summary>
		private const float AwaitReach = 150f;

		/// <summary>
		/// What a wrecked ship was, for building it again - what it came for, its Vikings' biome, the server's token, the
		/// world's cities, whether it was seen, which seats hold torches at night, when Moder's power is next used, whether
		/// it let players off already, its group and index, its crew's IDs, helm first, and ZDOs, where it went down, the
		/// rest of its way to the edge of the world and the players on board, by player ID
		/// </summary>
		internal class Record
		{
			public int Kind;
			public int Biome;
			public long Token;
			public string Cities = "";
			public bool Seen;
			public string TorchSeats = "";
			public long NextModer;
			public bool Dropped;
			public string Group = "";
			public int Index;
			public List<string> Crew = new List<string>();
			public List<ZDOID> CrewZdos = new List<ZDOID>();
			public Vector3 At;
			public List<Vector3> Way = new List<Vector3>();
			public List<long> Riders = new List<long>();

			/// <summary>
			/// Writes the record
			/// </summary>
			/// <returns>Its bytes</returns>
			public byte[] Write()
			{
				ZPackage package = new ZPackage();
				package.Write(Kind);
				package.Write(Biome);
				package.Write(Token);
				package.Write(Cities);
				package.Write(Seen);
				package.Write(TorchSeats);
				package.Write(NextModer);
				package.Write(Dropped);
				package.Write(Group);
				package.Write(Index);
				package.Write(Crew.Count);
				foreach (string id in Crew)
				{
					package.Write(id);
				}
				package.Write(CrewZdos.Count);
				foreach (ZDOID id in CrewZdos)
				{
					package.Write(id);
				}
				package.Write(At);
				package.Write(Way.Count);
				foreach (Vector3 point in Way)
				{
					package.Write(point);
				}
				package.Write(Riders.Count);
				foreach (long rider in Riders)
				{
					package.Write(rider);
				}
				return(package.GetArray());
			}

			/// <summary>
			/// Reads a record
			/// </summary>
			/// <param name="bytes">Its bytes, or null</param>
			/// <returns>The record, or null when there's none</returns>
			public static Record Read(byte[] bytes)
			{
				if (bytes == null || bytes.Length == 0)
				{
					return(null);
				}
				ZPackage package = new ZPackage(bytes);
				Record record = new Record
				{
					Kind = package.ReadInt(),
					Biome = package.ReadInt(),
					Token = package.ReadLong(),
					Cities = package.ReadString(),
					Seen = package.ReadBool(),
					TorchSeats = package.ReadString(),
					NextModer = package.ReadLong(),
					Dropped = package.ReadBool(),
					Group = package.ReadString(),
					Index = package.ReadInt()
				};
				int crew = package.ReadInt();
				for (int i = 0; i < crew; i++)
				{
					record.Crew.Add(package.ReadString());
				}
				int zdos = package.ReadInt();
				for (int i = 0; i < zdos; i++)
				{
					record.CrewZdos.Add(package.ReadZDOID());
				}
				record.At = package.ReadVector3();
				int way = package.ReadInt();
				for (int i = 0; i < way; i++)
				{
					record.Way.Add(package.ReadVector3());
				}
				int riders = package.ReadInt();
				for (int i = 0; i < riders; i++)
				{
					record.Riders.Add(package.ReadLong());
				}
				return(record);
			}
		}

		/// <summary>
		/// Checks whether a Viking builds a wrecked ship again
		/// </summary>
		/// <param name="zdo">Their ZDO</param>
		/// <returns>True when they do</returns>
		public static bool Builds(ZDO zdo)
		{
			byte[] bytes = zdo.GetByteArray(WreckKey);
			return(bytes != null && bytes.Length > 0);
		}

		/// <summary>
		/// Checks whether a Viking of a wrecked ship still treads water for it to come back for them - for TreadMost
		/// seconds after the wreck
		/// </summary>
		/// <param name="zdo">Their ZDO</param>
		/// <returns>True when they do</returns>
		public static bool Treads(ZDO zdo)
		{
			long at = zdo.GetLong(WreckedAtKey, 0L);
			return(at != 0L && NetTime.Now() < at + NetTime.Ticks(TreadMost));
		}

		/// <summary>
		/// Stops a Viking building a wrecked ship again, as it's built or can't be
		/// </summary>
		/// <param name="zdo">Their ZDO</param>
		public static void Built(ZDO zdo)
		{
			zdo.Set(WreckKey, new byte[0]);
		}

		/// <summary>
		/// Checks whether a player swimming waits for a wrecked ship to be built again and come for them - with one of its
		/// crew treading water within AwaitReach - so no rescue ship comes for them (see SailingStranded)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>True when they do</returns>
		public static bool Awaits(Player player)
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				ZDO zdo = ((character != null && character.m_nview != null && character.m_nview.IsValid()) ? character.m_nview.GetZDO() : null);
				if (zdo != null && !character.IsDead() && Treads(zdo) && VikingBoat.BoardOf(zdo) == Crossing.Overboard && Utils.DistanceXZ(character.transform.position, player.transform.position) <= AwaitReach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Picks who of a wrecked ship's crew builds it again - the one at the helm, or the first of the rest loaded here
		/// </summary>
		/// <param name="aboard">Whether each seat's Viking is loaded here and alive, helm first</param>
		/// <returns>The seat, or -1 when there's none</returns>
		internal static int PickBuilder(List<bool> aboard)
		{
			return(aboard.IndexOf(true));
		}

		/// <summary>
		/// Works out the way a ship built again sails - from where it's put in the water, back to where it went down for
		/// its crew, then on along the rest of its way
		/// </summary>
		/// <param name="launch">Where it's put in the water</param>
		/// <param name="record">What it was</param>
		/// <returns>The way's points</returns>
		internal static List<Vector3> WayBack(Vector3 launch, Record record)
		{
			List<Vector3> way = new List<Vector3> { launch, record.At };
			way.AddRange(record.Way);
			return(way);
		}
	}
}
