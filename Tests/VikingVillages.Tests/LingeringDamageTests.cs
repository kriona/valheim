using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the test log shares out burning, spirit and poison damage between those who caused it
	/// </summary>
	public class LingeringDamageTests
	{
		/// <summary>
		/// Checks that a tick is split by how much each added, and that who added the most is known
		/// </summary>
		[Fact]
		public void ATickIsSplitByWhatEachAdded()
		{
			LingeringDamage<string> left = new LingeringDamage<string>();
			left.Add("Alice", 50.0);
			left.Add("Jane", 25.0);
			left.Add("Alice", 25.0);
			Dictionary<string, double> parts = new Dictionary<string, double>();
			foreach (KeyValuePair<string, double> part in left.Split(20.0))
			{
				parts[part.Key] = part.Value;
			}
			Assert.Equal(2, parts.Count);
			Assert.Equal(15.0, parts["Alice"], 6);
			Assert.Equal(5.0, parts["Jane"], 6);
			Assert.Equal("Alice", left.Most());
		}

		/// <summary>
		/// Checks that damage no one's known to have caused, or that has started over, goes to no one
		/// </summary>
		[Fact]
		public void NoOnesDamageIsSplitBetweenNoOne()
		{
			LingeringDamage<string> left = new LingeringDamage<string>();
			left.Add("Alice", 0.0);
			Assert.Empty(left.Split(20.0));
			left.Add("Alice", 10.0);
			left.Clear();
			Assert.Empty(left.Split(20.0));
			Assert.Null(left.Most());
		}
	}
}
