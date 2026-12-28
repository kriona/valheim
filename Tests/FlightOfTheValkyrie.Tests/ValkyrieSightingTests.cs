using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests what the server tells clients about the valkyrie from the end of the game, and how her marker shows it
	/// </summary>
	public class ValkyrieSightingTests
	{
		/// <summary>
		/// Makes a sighting of a valkyrie known by one player
		/// </summary>
		/// <param name="x">How far east she is, in meters</param>
		/// <returns>The sighting</returns>
		private static ValkyrieSighting Make(float x)
		{
			return(new ValkyrieSighting { Id = new ZDOID(5L, 7u), Position = new Vector3(x, 40f, -20f), Color = 3, Name = "Hrist", Known = new List<long> { 11L } });
		}

		[Fact]
		public void ASightingIsReadAsItWasWritten()
		{
			ZPackage pkg = new ZPackage();
			ValkyrieSighting.Write(pkg, Make(100f));
			ValkyrieSighting read = ValkyrieSighting.Read(new ZPackage(pkg.GetArray()));
			Assert.True(ValkyrieSighting.Same(Make(100f), read));
			Assert.Equal(new Vector3(100f, 40f, -20f), read.Position);
		}

		[Fact]
		public void AnAddedColorIsSentByItsId()
		{
			ValkyrieSighting teal = Make(0f);
			teal.AddedColor = "mymod.teal";
			ZPackage pkg = new ZPackage();
			ValkyrieSighting.Write(pkg, teal);
			ValkyrieSighting read = ValkyrieSighting.Read(new ZPackage(pkg.GetArray()));
			Assert.Equal("mymod.teal", read.AddedColor);
			Assert.Equal("Hrist", read.Name);
			Assert.False(ValkyrieSighting.Same(Make(0f), teal));
		}

		[Fact]
		public void NoValkyrieIsReadAsNone()
		{
			ZPackage pkg = new ZPackage();
			ValkyrieSighting.Write(pkg, null);
			Assert.Null(ValkyrieSighting.Read(new ZPackage(pkg.GetArray())));
		}

		[Fact]
		public void OnlyAChangeThatShowsIsTold()
		{
			Assert.True(ValkyrieSighting.Same(null, null));
			Assert.False(ValkyrieSighting.Same(Make(0f), null));
			Assert.False(ValkyrieSighting.Same(null, Make(0f)));
			Assert.True(ValkyrieSighting.Same(Make(0f), Make(0.5f)));
			Assert.False(ValkyrieSighting.Same(Make(0f), Make(2f)));
			ValkyrieSighting met = Make(0f);
			met.Known.Add(12L);
			Assert.False(ValkyrieSighting.Same(Make(0f), met));
		}

		[Fact]
		public void OnlyPlayersShesToldSeeHerName()
		{
			Assert.Equal("Hrist", Make(0f).Label(11L));
			Assert.Equal(ValkyriePrefab.DisplayName, Make(0f).Label(12L));
		}

		[Fact]
		public void TheMarkerGlidesNearAndJumpsFar()
		{
			Assert.Equal(20f, ValkyrieSighting.Glide(Vector3.zero, new Vector3(100f, 0f, 0f), 0.1f).x, 3);
			Assert.Equal(100f, ValkyrieSighting.Glide(Vector3.zero, new Vector3(100f, 0f, 0f), 1f).x, 3);
			Assert.Equal(5000f, ValkyrieSighting.Glide(Vector3.zero, new Vector3(5000f, 0f, 0f), 0.1f).x, 3);
		}
	}
}
