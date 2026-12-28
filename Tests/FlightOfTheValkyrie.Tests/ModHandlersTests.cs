using System;
using System.Collections.Generic;
using Kriona.Modding;
using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests calling what other mods give an API, like ValkyrieApi
	/// </summary>
	public class ModHandlersTests
	{
		[Fact]
		public void OneModsExceptionDoesntStopTheOthers()
		{
			List<string> called = new List<string>();
			List<Exception> failures = new List<Exception>();
			Action<string> handlers = (string word) => called.Add("first " + word);
			handlers += (string word) => throw new InvalidOperationException("broken");
			handlers += (string word) => called.Add("last " + word);
			ModHandlers.Call(handlers, (Action<string> handler) => handler("landed"), failures.Add);
			Assert.Equal(new[] { "first landed", "last landed" }, called);
			Assert.Equal("broken", Assert.Single(failures).Message);
		}

		[Fact]
		public void AnEventNothingListensToIsLetBe()
		{
			ModHandlers.Call((Action<string>)null, (Action<string> handler) => handler("landed"), (Exception e) => throw e);
		}
	}
}
