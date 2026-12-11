using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests who has heard of an enemy from the calls for help about it
	/// </summary>
	/// <remarks>
	/// Runs apart from the other tests that make ZDOIDs, since ZDOID keeps a table of user IDs that isn't safe to add to
	/// from tests running at once
	/// </remarks>
	[Collection("ZDOID")]
	public class ThreatHeardTests
	{
		/// <summary>
		/// Enemies in the tests
		/// </summary>
		private static readonly ZDOID Lox = new ZDOID(9L, 1u);
		private static readonly ZDOID Troll = new ZDOID(9L, 2u);

		/// <summary>
		/// Checks that someone within reach of a call has heard of its enemy, and someone beyond it, or near a call about
		/// another enemy, hasn't
		/// </summary>
		[Fact]
		public void HeardWithinReachOfACall()
		{
			Dictionary<ZDOID, List<ThreatHeard.Call>> heard = new Dictionary<ZDOID, List<ThreatHeard.Call>>();
			ThreatHeard.Note(heard, Lox, Vector3.zero, 10f);
			Assert.True(ThreatHeard.Heard(heard, Lox, new Vector3(ThreatHeard.Reach, 0f, 0f), 10f));
			Assert.False(ThreatHeard.Heard(heard, Lox, new Vector3(ThreatHeard.Reach + 1f, 0f, 0f), 10f));
			Assert.False(ThreatHeard.Heard(heard, Troll, Vector3.zero, 10f));
		}

		/// <summary>
		/// Checks that a call is forgotten once Memory seconds have passed
		/// </summary>
		[Fact]
		public void CallsAreForgotten()
		{
			Dictionary<ZDOID, List<ThreatHeard.Call>> heard = new Dictionary<ZDOID, List<ThreatHeard.Call>>();
			ThreatHeard.Note(heard, Lox, Vector3.zero, 10f);
			Assert.True(ThreatHeard.Heard(heard, Lox, Vector3.zero, 10f + ThreatHeard.Memory - 1f));
			Assert.False(ThreatHeard.Heard(heard, Lox, Vector3.zero, 10f + ThreatHeard.Memory));
		}

		/// <summary>
		/// Checks that a later call reaches those near it, and keeps the enemy remembered
		/// </summary>
		[Fact]
		public void LaterCallsSpreadTheNews()
		{
			Dictionary<ZDOID, List<ThreatHeard.Call>> heard = new Dictionary<ZDOID, List<ThreatHeard.Call>>();
			Vector3 far = new Vector3(100f, 0f, 0f);
			ThreatHeard.Note(heard, Lox, Vector3.zero, 10f);
			Assert.False(ThreatHeard.Heard(heard, Lox, far, 20f));
			ThreatHeard.Note(heard, Lox, far, 20f);
			Assert.True(ThreatHeard.Heard(heard, Lox, far, 20f));
			Assert.True(ThreatHeard.Heard(heard, Lox, far, 20f + ThreatHeard.Memory - 1f));
		}

		/// <summary>
		/// Checks that only the latest MostCalls calls about an enemy are kept, and that an enemy with no call in Memory
		/// seconds is forgotten as another call is noted
		/// </summary>
		[Fact]
		public void KeepsOnlyRecentCalls()
		{
			Dictionary<ZDOID, List<ThreatHeard.Call>> heard = new Dictionary<ZDOID, List<ThreatHeard.Call>>();
			for (int i = 0; i <= ThreatHeard.MostCalls; i++)
			{
				ThreatHeard.Note(heard, Lox, new Vector3(i * 100f, 0f, 0f), 10f);
			}
			Assert.Equal(ThreatHeard.MostCalls, heard[Lox].Count);
			Assert.False(ThreatHeard.Heard(heard, Lox, Vector3.zero, 10f));
			ThreatHeard.Note(heard, Troll, Vector3.zero, 10f + ThreatHeard.Memory);
			Assert.False(heard.ContainsKey(Lox));
			Assert.True(heard.ContainsKey(Troll));
		}
	}
}
