using System.Collections.Generic;

namespace Kriona.Vikings
{
	/// <summary>
	/// The players a viking or valkyrie knows, as they're kept in its ZDO - their count, then each player's ID, the one
	/// it met longest ago first
	/// </summary>
	internal static class KnownPlayers
	{
		/// <summary>
		/// Reads the players it knows
		/// </summary>
		/// <param name="bytes">What's under its key, or null</param>
		/// <returns>Their IDs, the one it met longest ago first</returns>
		internal static List<long> Read(byte[] bytes)
		{
			List<long> known = new List<long>();
			if (bytes == null)
			{
				return(known);
			}
			ZPackage pkg = new ZPackage(bytes);
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				known.Add(pkg.ReadLong());
			}
			return(known);
		}

		/// <summary>
		/// Writes the players it knows, for its key
		/// </summary>
		/// <param name="known">Their IDs, the one it met longest ago first</param>
		/// <returns>The bytes</returns>
		internal static byte[] Write(List<long> known)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(known.Count);
			foreach (long id in known)
			{
				pkg.Write(id);
			}
			return(pkg.GetArray());
		}
	}
}
