using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which names a village's sign can be given (see VillageSigns.Open), and which signs name a village its portals
	/// lead to (see VillageSigns.NamesLinked)
	/// </summary>
	public class VillageSignsTests
	{
		/// <summary>
		/// Checks that the names on the other boards of a signpost are passed over, in any case
		/// </summary>
		[Fact]
		public void PassesOverTheNamesOnItsPost()
		{
			List<string> choices = new List<string> { "Valhalla", "Elder", "Jotunheim", "Mjodby" };
			HashSet<string> taken = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase) { "jotunheim", "Elder" };
			Assert.Equal(new List<int> { 0, 3 }, VillageSigns.Open(choices, taken));
		}

		/// <summary>
		/// Checks that every name is open when the signpost's other boards have them all
		/// </summary>
		[Fact]
		public void OpensEveryNameWhenAllAreTaken()
		{
			List<string> choices = new List<string> { "Valhalla", "Elder" };
			HashSet<string> taken = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase) { "Valhalla", "Elder" };
			Assert.Equal(new List<int> { 0, 1 }, VillageSigns.Open(choices, taken));
		}

		/// <summary>
		/// Checks that a sign naming a village the portals lead to is found, in any case and with spaces around it, but
		/// not one a player wrote, nor one with another name
		/// </summary>
		[Fact]
		public void FindsSignsNamingLinkedVillages()
		{
			HashSet<string> linked = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase) { "Mjodby", "Ravnholt" };
			Assert.True(VillageSigns.NamesLinked("Mjodby", "", linked));
			Assert.True(VillageSigns.NamesLinked(" ravnholt ", null, linked));
			Assert.False(VillageSigns.NamesLinked("Mjodby", "Astrid", linked));
			Assert.False(VillageSigns.NamesLinked("Valhalla", "", linked));
			Assert.False(VillageSigns.NamesLinked("Mjodby", "", new HashSet<string>()));
			Assert.False(VillageSigns.NamesLinked(null, "", linked));
		}
	}
}
