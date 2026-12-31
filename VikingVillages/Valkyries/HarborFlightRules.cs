using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules of a harbor's valkyrie carrying a rider out and back (see HarborFlights) - what she does next, and where
	/// she flies to - worked out apart from the game so they can be tested
	/// </summary>
	internal static class HarborFlightRules
	{
		/// <summary>
		/// What a valkyrie is doing - nothing, so she's her own, waiting on her perch for the landing spot to be free, coming
		/// down to it, waiting there for her rider to get on, flying out with them, flying home with them, or coming down
		/// for them to get off
		/// </summary>
		internal enum Phase
		{
			None = 0,
			Called = 1,
			Fetching = 2,
			Boarding = 3,
			Leaving = 4,
			Returning = 5,
			Alighting = 6
		}

		/// <summary>
		/// What a valkyrie's next step goes by - whether her rider is gone or dead and whether they're on her, whether the
		/// landing spot is free of the others, whether she stands on it, whether she's as far out as she goes, whether she's
		/// near home, and how long she's been at what she's doing, in seconds
		/// </summary>
		internal struct State
		{
			public bool RiderGone;
			public bool Aboard;
			public bool LandingFree;
			public bool Landed;
			public bool FarOut;
			public bool NearHome;
			public float Seconds;
		}

		/// <summary>
		/// How long a valkyrie waits for her rider to get on before she goes back to her perch, in seconds
		/// </summary>
		internal const float BoardWait = 60f;

		/// <summary>
		/// Works out what a valkyrie does next. With her rider gone she's done, and flies back to her perch by herself, from
		/// wherever she is
		/// </summary>
		/// <param name="phase">What she's doing</param>
		/// <param name="state">How it's going</param>
		/// <returns>What she does from now on, the same when nothing changes</returns>
		internal static Phase Next(Phase phase, State state)
		{
			if (phase == Phase.None || state.RiderGone)
			{
				return(Phase.None);
			}
			switch (phase)
			{
				case Phase.Called:
					return(state.LandingFree ? Phase.Fetching : phase);
				case Phase.Fetching:
					return(state.Landed ? Phase.Boarding : phase);
				case Phase.Boarding:
					if (state.Aboard)
					{
						return(Phase.Leaving);
					}
					return((state.Seconds > BoardWait) ? Phase.None : phase);
				case Phase.Leaving:
					return(state.FarOut ? Phase.Returning : phase);
				case Phase.Returning:
					return((state.NearHome && state.LandingFree) ? Phase.Alighting : phase);
				default:
					return((state.Landed && !state.Aboard) ? Phase.None : phase);
			}
		}

		/// <summary>
		/// Checks whether a valkyrie has the landing spot to herself while she's doing something
		/// </summary>
		/// <param name="phase">What she's doing</param>
		/// <returns>True when she does</returns>
		internal static bool TakesLanding(Phase phase)
		{
			return(phase == Phase.Fetching || phase == Phase.Boarding || phase == Phase.Alighting);
		}

		/// <summary>
		/// Finds which way a valkyrie flies out - from the landing spot past her own perch, so no two set off the same way
		/// </summary>
		/// <param name="landing">The landing spot</param>
		/// <param name="perch">Her perch</param>
		/// <returns>The way, level and 1 long</returns>
		internal static Vector3 WayOut(Vector3 landing, Vector3 perch)
		{
			Vector3 way = perch - landing;
			way.y = 0f;
			return((way.sqrMagnitude > 0.01f) ? way.normalized : Vector3.forward);
		}

		/// <summary>
		/// Finds where a rider waits for their valkyrie - off to a side of the landing spot, a quarter turn on for each, so
		/// up to 4 stand clear of each other and of where she comes down
		/// </summary>
		/// <param name="landing">The landing spot</param>
		/// <param name="way">Which way its sign faced, level and 1 long</param>
		/// <param name="index">Which rider it is, the first being 0</param>
		/// <param name="off">How far from the landing spot, in meters</param>
		/// <returns>The spot</returns>
		internal static Vector3 WaitSpot(Vector3 landing, Vector3 way, int index, float off)
		{
			for (int i = 0; i < index % 4; i++)
			{
				way = new Vector3(way.z, 0f, -way.x);
			}
			return(landing + way * off);
		}
	}
}
