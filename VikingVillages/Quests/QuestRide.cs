using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a village's viking sailing out on a quest needs to leave on it once it's past its village's reach - the
	/// quest as it boarded the boat, the name of its village, where the village stands and its biome - kept on the viking
	/// from the moment it gets on board (see VillageLife.StartQuestBoarding), since a player riding along can take the
	/// boat all the way to the far shore, where its village is no longer loaded
	/// </summary>
	internal class QuestRide
	{
		public QuestRecord Record;
		public string Village = "";
		public Vector3 Farm;
		public int Biome;

		/// <summary>
		/// The version of how a ride is written, which a reader skips a ride written another way by
		/// </summary>
		private const int FormatVersion = 1;

		/// <summary>
		/// Writes the ride as bytes
		/// </summary>
		/// <returns>The bytes</returns>
		public byte[] Encode()
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(FormatVersion);
			pkg.Write(Record.Encode());
			pkg.Write(Village);
			pkg.Write(Farm);
			pkg.Write(Biome);
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads a ride from the bytes it's written as
		/// </summary>
		/// <param name="bytes">The bytes, or null</param>
		/// <returns>The ride, or null when there's none or it can't be read</returns>
		public static QuestRide Decode(byte[] bytes)
		{
			if (bytes == null || bytes.Length == 0)
			{
				return(null);
			}
			try
			{
				ZPackage pkg = new ZPackage(bytes);
				if (pkg.ReadInt() != FormatVersion)
				{
					return(null);
				}
				QuestRide ride = new QuestRide();
				ride.Record = QuestRecord.Decode(pkg.ReadByteArray());
				ride.Village = pkg.ReadString();
				ride.Farm = pkg.ReadVector3();
				ride.Biome = pkg.ReadInt();
				return((ride.Record != null) ? ride : null);
			}
			catch (System.Exception)
			{
				return(null);
			}
		}
	}
}
