using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Which of a Dvergr's bones each bone of Haldor's and Hildir's models follows while a Dvergr trader wearing one walks
	/// (see DvergrTraderLook) - the hips, spine, head, arms, hands and legs, listed parents first, leaving the fingers,
	/// face, cape and hair to the model's own animator. Hildir's skeleton is a Dvergr's, so each of her bones follows the
	/// bone of the same name, and Haldor's has names of its own and no neck, his head following the Dvergr's
	/// </summary>
	internal static class DvergrTraderBones
	{
		/// <summary>
		/// The Dvergr's bones the models follow, parents first, by name
		/// </summary>
		internal static readonly string[] DvergrBones =
		{
			"hip", "spine1", "spine2", "spine3", "neck", "head",
			"l.shoulder", "l.upperarm", "l.lowerarm", "l.hand",
			"r.shoulder", "r.upperarm", "r.lowerarm", "r.hand",
			"l.upperleg", "l.lowerleg", "l.foot", "l.footfront",
			"r.upperleg", "r.lowerleg", "r.foot", "r.footfront"
		};

		/// <summary>
		/// The bone of Haldor's model each of the Dvergr's follows, in the order of DvergrBones, or null where he has none
		/// </summary>
		private static readonly string[] HaldorBones =
		{
			"Hip", "Spine0", "Spine1", "Spine2", null, "Head",
			"Shoulder.l", "Upperarm.l", "Underarm.l", "Wrist.l",
			"Shoulder.r", "Upperarm.r", "Underarm.r", "Wrist.r",
			"UpperLeg.l", "LowerLeg.l", "Foot.l", "Foot2.l",
			"UpperLeg.r", "LowerLeg.r", "Foot.r", "Foot2.r"
		};

		/// <summary>
		/// The bone of the Dvergr's that moves the whole body up and down as it walks, whose height above the ground
		/// scales how far the model's moves
		/// </summary>
		internal const string HipBone = "hip";

		/// <summary>
		/// Pairs each of the Dvergr's bones with the model's bone that follows it, parents first, leaving out those the
		/// model has none for
		/// </summary>
		/// <param name="model">The model (see Merchant.HaldorModel and HildirModel)</param>
		/// <returns>The pairs, the Dvergr's bone's name first, or none for no model</returns>
		internal static List<KeyValuePair<string, string>> Pairs(int model)
		{
			List<KeyValuePair<string, string>> pairs = new List<KeyValuePair<string, string>>();
			if (model != Merchant.HaldorModel && model != Merchant.HildirModel)
			{
				return(pairs);
			}
			for (int i = 0; i < DvergrBones.Length; i++)
			{
				string follower = ((model == Merchant.HaldorModel) ? HaldorBones[i] : DvergrBones[i]);
				if (follower != null)
				{
					pairs.Add(new KeyValuePair<string, string>(DvergrBones[i], follower));
				}
			}
			return(pairs);
		}

		/// <summary>
		/// Gets the prefab whose model a Dvergr trader wears, and the name of its child holding the model
		/// </summary>
		/// <param name="model">The model (see Merchant.HaldorModel and HildirModel)</param>
		/// <param name="visual">Set to the child's name</param>
		/// <returns>The prefab's name, or null for no model</returns>
		internal static string PrefabOf(int model, out string visual)
		{
			if (model == Merchant.HaldorModel)
			{
				visual = "HaldorTheTrader";
				return("Haldor");
			}
			if (model == Merchant.HildirModel)
			{
				visual = "Hildir";
				return("Hildir");
			}
			visual = null;
			return(null);
		}
	}
}
