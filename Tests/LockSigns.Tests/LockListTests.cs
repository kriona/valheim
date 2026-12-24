using System.Collections.Generic;
using LockSigns.Locking;
using UnityEngine;
using Xunit;

namespace LockSigns.Tests
{
	/// <summary>
	/// Tests how locked signs are named by position and how the list of names is read and written
	/// </summary>
	public class LockListTests
	{
		[Fact]
		public void KeyIsThePositionInCentimeters()
		{
			Assert.Equal("1234,-56,7", LockList.Key(new Vector3(12.34f, -0.56f, 0.07f)));
		}

		[Fact]
		public void NearbyPositionsWithinACentimeterShareAKey()
		{
			Assert.Equal(LockList.Key(new Vector3(10f, 20f, 30f)), LockList.Key(new Vector3(10.004f, 19.996f, 30f)));
			Assert.NotEqual(LockList.Key(new Vector3(10f, 20f, 30f)), LockList.Key(new Vector3(10.02f, 20f, 30f)));
		}

		[Fact]
		public void JoinedKeysParseBack()
		{
			HashSet<string> keys = new HashSet<string> { "1,2,3", "-4,5,-6" };
			Assert.Equal(keys, LockList.Parse(LockList.Join(keys)));
		}

		[Fact]
		public void JoinIsSortedSoTheSameKeysGiveTheSameText()
		{
			Assert.Equal("1,2,3;4,5,6", LockList.Join(new List<string> { "4,5,6", "1,2,3" }));
		}

		[Fact]
		public void ParseSkipsBlanksAndHandlesMissingText()
		{
			Assert.Empty(LockList.Parse(null));
			Assert.Empty(LockList.Parse(""));
			Assert.Equal(new HashSet<string> { "1,2,3" }, LockList.Parse(";1,2,3; ;"));
		}
	}
}
