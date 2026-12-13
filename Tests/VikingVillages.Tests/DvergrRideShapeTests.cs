namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the shape a Dvergr takes riding - how high it sits by the animal, and numbers set in place of its own
	/// </summary>
	public class DvergrRideShapeTests
	{
		/// <summary>
		/// Checks that a Dvergr sits lower on an asksvin's saddle than on any other animal's, the rest of the shape the same
		/// </summary>
		[Fact]
		public void LiftGoesByTheAnimal()
		{
			float[] asksvin = DvergrRideShape.Own("Asksvin");
			float[] lox = DvergrRideShape.Own("Lox");
			Assert.Equal(0.2f, asksvin[DvergrRideShape.LiftIndex]);
			Assert.Equal(0.55f, lox[DvergrRideShape.LiftIndex]);
			Assert.Equal(0.55f, DvergrRideShape.Own(null)[DvergrRideShape.LiftIndex]);
			for (int i = 1; i < DvergrRideShape.Count; i++)
			{
				Assert.Equal(lox[i], asksvin[i]);
			}
			Assert.Equal(DvergrRideShape.Count, DvergrRideShape.Names.Length);
		}

		/// <summary>
		/// Checks that numbers set take every animal's place, those not given keep theirs, and clearing puts back their own
		/// </summary>
		[Fact]
		public void TunedNumbersTakeTheirPlace()
		{
			try
			{
				DvergrRideShape.Tune(new float?[] { null, 0.1f });
				Assert.Equal(0.2f, DvergrRideShape.For("Asksvin")[DvergrRideShape.LiftIndex]);
				Assert.Equal(0.1f, DvergrRideShape.For("Asksvin")[1]);
				DvergrRideShape.Tune(new float?[] { 0.3f });
				Assert.Equal(0.3f, DvergrRideShape.For("Asksvin")[DvergrRideShape.LiftIndex]);
				Assert.Equal(0.3f, DvergrRideShape.For("Lox")[DvergrRideShape.LiftIndex]);
				Assert.Equal(0.1f, DvergrRideShape.For("Lox")[1]);
				Assert.StartsWith("lift 0.30 (set); back 0.10 (set); thigh 0.45", DvergrRideShape.Describe());
				DvergrRideShape.Clear();
				Assert.Equal(DvergrRideShape.Own("Asksvin"), DvergrRideShape.For("Asksvin"));
				Assert.StartsWith("lift 0.20 on Asksvin, 0.55 on anything else; back 0.00", DvergrRideShape.Describe());
			}
			finally
			{
				DvergrRideShape.Clear();
			}
		}
	}
}
