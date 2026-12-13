using System.Collections.Generic;
using System.Globalization;

namespace VikingVillages
{
	/// <summary>
	/// The shape one of the game's Dvergr takes riding a saddled animal (see DvergrSitPose) - how high above the saddle's
	/// attach point its hips sit and how far back, in meters at its own size, then how far its thighs drop from level,
	/// its shins reach forward from straight down, its feet drop from level and its knees spread apart, each as a share
	/// of the way along - its thighs spread wide around the animal's back and dropping toward its sides, its shins
	/// hanging straight down them, a little back. How high it sits goes by the animal, since each saddle's attach point
	/// sits at its own height
	/// </summary>
	/// <remarks>
	/// vv_dvergrride pose sets numbers in place of these on one client, for trying shapes out, until the game is closed
	/// </remarks>
	internal static class DvergrRideShape
	{
		/// <summary>
		/// How many numbers a shape has, and each one's place among them
		/// </summary>
		internal const int Count = 6;
		internal const int LiftIndex = 0;

		/// <summary>
		/// The names of a shape's numbers, in their order
		/// </summary>
		internal static readonly string[] Names = { "lift", "back", "thigh", "shin", "foot", "spread" };

		/// <summary>
		/// The shape on an animal with no lift of its own in Lifts
		/// </summary>
		private static readonly float[] Default = { 0.55f, 0f, 0.45f, -0.1f, 0.3f, 0.9f };

		/// <summary>
		/// How high the hips sit above the saddle of each animal that has a height of its own, by its prefab
		/// </summary>
		private static readonly Dictionary<string, float> Lifts = new Dictionary<string, float>
		{
			{ "Asksvin", 0.2f }
		};

		/// <summary>
		/// The numbers set in place of an animal's own on this client, each null while it isn't
		/// </summary>
		private static readonly float?[] tuned = new float?[Count];

		/// <summary>
		/// Gets the shape a Dvergr takes riding an animal, with any numbers set in place of its own
		/// </summary>
		/// <param name="prefab">The animal's prefab name</param>
		/// <returns>The shape, a number each in the order of Names</returns>
		internal static float[] For(string prefab)
		{
			float[] shape = Own(prefab);
			for (int i = 0; i < Count; i++)
			{
				if (tuned[i].HasValue)
				{
					shape[i] = tuned[i].Value;
				}
			}
			return(shape);
		}

		/// <summary>
		/// Gets the shape a Dvergr takes riding an animal, leaving out any numbers set in its place
		/// </summary>
		/// <param name="prefab">The animal's prefab name</param>
		/// <returns>The shape, a number each in the order of Names</returns>
		internal static float[] Own(string prefab)
		{
			float[] shape = (float[])Default.Clone();
			if (prefab != null && Lifts.TryGetValue(prefab, out float lift))
			{
				shape[LiftIndex] = lift;
			}
			return(shape);
		}

		/// <summary>
		/// Sets numbers in place of every animal's own, keeping those not given as they are
		/// </summary>
		/// <param name="numbers">The numbers, in the order of Names, each null to keep as it is</param>
		internal static void Tune(float?[] numbers)
		{
			for (int i = 0; i < Count && i < numbers.Length; i++)
			{
				if (numbers[i].HasValue)
				{
					tuned[i] = numbers[i];
				}
			}
		}

		/// <summary>
		/// Puts back every animal's own numbers
		/// </summary>
		internal static void Clear()
		{
			for (int i = 0; i < Count; i++)
			{
				tuned[i] = null;
			}
		}

		/// <summary>
		/// Describes the shape riding Dvergr take - each number set in place of their own, or their own, with the lift of
		/// each animal that has one of its own
		/// </summary>
		/// <returns>The description, like "lift 0.30 (set), back 0.00, ..."</returns>
		internal static string Describe()
		{
			List<string> parts = new List<string>();
			for (int i = 0; i < Count; i++)
			{
				if (tuned[i].HasValue)
				{
					parts.Add(Names[i] + " " + Number(tuned[i].Value) + " (set)");
				}
				else if (i == LiftIndex)
				{
					List<string> lifts = new List<string>();
					foreach (KeyValuePair<string, float> each in Lifts)
					{
						lifts.Add(Number(each.Value) + " on " + each.Key);
					}
					lifts.Add(Number(Default[i]) + " on anything else");
					parts.Add(Names[i] + " " + string.Join(", ", lifts));
				}
				else
				{
					parts.Add(Names[i] + " " + Number(Default[i]));
				}
			}
			return(string.Join("; ", parts));
		}

		/// <summary>
		/// Writes a number of a shape with two places, the same in every language
		/// </summary>
		/// <param name="number">The number</param>
		/// <returns>The number written</returns>
		private static string Number(float number)
		{
			return(number.ToString("F2", CultureInfo.InvariantCulture));
		}
	}
}
