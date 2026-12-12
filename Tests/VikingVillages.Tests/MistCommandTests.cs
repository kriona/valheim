using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of a weather's particle systems kri_vv_mist hides as mist or fog
	/// </summary>
	public class MistCommandTests
	{
		/// <summary>
		/// Checks that particle systems named for mist or fog are hidden, whatever their case
		/// </summary>
		[Fact]
		public void MistAndFogAreHidden()
		{
			Assert.True(MistCommand.IsMistSystem("mist"));
			Assert.True(MistCommand.IsMistSystem("Mistlands_Mist"));
			Assert.True(MistCommand.IsMistSystem("GroundFog"));
		}

		/// <summary>
		/// Checks that a weather's other particle systems, and a missing name, are left alone
		/// </summary>
		[Fact]
		public void RainSnowAndAshAreLeft()
		{
			Assert.False(MistCommand.IsMistSystem("ash"));
			Assert.False(MistCommand.IsMistSystem("zinder"));
			Assert.False(MistCommand.IsMistSystem("rain"));
			Assert.False(MistCommand.IsMistSystem(null));
		}
	}
}
