using Xunit;

namespace LightColor.Tests
{
	/// <summary>
	/// Tests mixing the colors around a portal into PortalPreview's fingerprint of its surroundings
	/// </summary>
	public class ColorFingerprintTests
	{
		private const ulong Measured = 0x1234_5678_9ABC_DEF0UL;

		[Fact]
		public void NoColorsLeaveTheFingerprintAlone()
		{
			Assert.Equal(Measured, new ColorFingerprint().MixInto(Measured));
		}

		[Fact]
		public void AColorChangesTheFingerprint()
		{
			ColorFingerprint colors = new ColorFingerprint();
			colors.Add(1, 2, "blue");
			Assert.NotEqual(Measured, colors.MixInto(Measured));
		}

		[Fact]
		public void OrderDoesntMatter()
		{
			ColorFingerprint first = new ColorFingerprint();
			first.Add(1, 2, "blue");
			first.Add(3, 4, "red 150%");
			ColorFingerprint second = new ColorFingerprint();
			second.Add(3, 4, "red 150%");
			second.Add(1, 2, "blue");
			Assert.Equal(first.MixInto(Measured), second.MixInto(Measured));
		}

		[Fact]
		public void ChangingAColorChangesTheFingerprint()
		{
			Assert.NotEqual(Fingerprint("blue", "red"), Fingerprint("blue", "green"));
		}

		[Fact]
		public void SwappingColorsBetweenObjectsChangesTheFingerprint()
		{
			Assert.NotEqual(Fingerprint("blue", "red"), Fingerprint("red", "blue"));
		}

		[Fact]
		public void AddingAColoredObjectChangesTheFingerprint()
		{
			ColorFingerprint colors = new ColorFingerprint();
			colors.Add(1, 2, "blue");
			ulong one = colors.MixInto(Measured);
			colors.Add(1, 3, "blue");
			Assert.NotEqual(one, colors.MixInto(Measured));
		}

		/// <summary>
		/// The fingerprint of two objects with the given colors
		/// </summary>
		/// <param name="firstColor">The first object's color text</param>
		/// <param name="secondColor">The second object's color text</param>
		/// <returns>The measured fingerprint with the colors mixed in</returns>
		private static ulong Fingerprint(string firstColor, string secondColor)
		{
			ColorFingerprint colors = new ColorFingerprint();
			colors.Add(7, 1, firstColor);
			colors.Add(7, 2, secondColor);
			return(colors.MixInto(Measured));
		}
	}
}
