using System;
using System.Collections.Generic;
using Kriona.Shared;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the mod's routed RPCs from running while it's turned off (see ModSwitch)
	/// </summary>
	/// <remarks>
	/// The game has no way to take back a routed RPC once it's registered, and registering one twice throws, so the
	/// mod's stay registered from the world's start whether it's on or off, and those that arrive while it's off are
	/// dropped as they come in - both those for the whole world and those sent to one of the objects it adds itself to,
	/// like a portal or a boat. Those that carry the only copy of something, like the vikings handed between the server
	/// and a village's owner as they come off the road, are kept and run as usual (see Keep)
	/// </remarks>
	internal static class SwitchRpcs
	{
		/// <summary>
		/// The hashes of the mod's RPCs
		/// </summary>
		private static readonly HashSet<int> hashes = new HashSet<int>();

		/// <summary>
		/// The hashes of the mod's RPCs that run while it's off too
		/// </summary>
		private static readonly HashSet<int> kept = new HashSet<int>();

		/// <summary>
		/// Registers RPCs with the world's routed RPC, noting each one it adds as the mod's
		/// </summary>
		/// <param name="register">Registers them</param>
		public static void Track(Action register)
		{
			ZRoutedRpc routed = ZRoutedRpc.instance;
			if (routed == null)
			{
				register();
				return;
			}
			HashSet<int> before = new HashSet<int>(routed.m_functions.Keys);
			register();
			foreach (int hash in routed.m_functions.Keys)
			{
				if (!before.Contains(hash))
				{
					hashes.Add(hash);
				}
			}
		}

		/// <summary>
		/// Notes an RPC the mod registers on an object's network view as the mod's
		/// </summary>
		/// <param name="name">The RPC's name</param>
		public static void Note(string name)
		{
			hashes.Add(name.GetStableHashCode());
		}

		/// <summary>
		/// Has RPCs of the mod's run while it's off too - those carrying the only copy of what they hand over, whose
		/// handlers only store it until the mod is back on
		/// </summary>
		/// <param name="names">The RPCs' names</param>
		public static void Keep(params string[] names)
		{
			foreach (string name in names)
			{
				kept.Add(name.GetStableHashCode());
			}
		}

		/// <summary>
		/// Checks whether an RPC that came in is dropped - one of the mod's, while it's off, that isn't kept
		/// </summary>
		/// <param name="methodHash">The hash of the RPC's name</param>
		/// <returns>True when it is</returns>
		public static bool Drops(int methodHash)
		{
			return(!ModSwitch.IsOn && hashes.Contains(methodHash) && !kept.Contains(methodHash));
		}
	}
}
