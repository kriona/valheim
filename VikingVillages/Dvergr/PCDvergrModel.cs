using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The models a PC or NPC Dvergr shows in (see PCDvergrLook) - a Dvergr rogue's for a PC Dvergr, which mages
	/// share, and Haldor's or Hildir's for an NPC Dvergr - with where each comes from and how it differs from the rogue's
	/// </summary>
	internal class PCDvergrModel
	{
		/// <summary>
		/// The prefab it comes from, the child holding it, and the mesh of its body
		/// </summary>
		public string Prefab;
		public string Visual;
		public string Body;

		/// <summary>
		/// The child left off it, or null
		/// </summary>
		public string Without;

		/// <summary>
		/// Whether its rest is read from its mesh's bind pose rather than its prefab, whose skeleton may be saved partway
		/// through an animation or facing backward
		/// </summary>
		public bool RestsInBind;

		/// <summary>
		/// The Dvergr's bones by its own names for them, or null when its bones have a Dvergr's names
		/// </summary>
		public Dictionary<string, string> Bones;

		/// <summary>
		/// Where breath leaves its mouth and how far the top of its head is above it, from its head bone, in meters
		/// </summary>
		public Vector3 Mouth;
		public float HeadTop;

		/// <summary>
		/// How much farther out than on the player's body gear is slung on its back and hung at its hip, in meters, to clear
		/// its clothes
		/// </summary>
		public float BackOut;
		public float HipOut;

		/// <summary>
		/// Each model by the mark it's for (see PCDvergr.Key)
		/// </summary>
		private static readonly Dictionary<int, PCDvergrModel> Models = new Dictionary<int, PCDvergrModel>
		{
			{ PCDvergr.Man, new PCDvergrModel { Prefab = "Dverger", Visual = "Visual", Body = "dvergr", Mouth = new Vector3(0f, 0.04f, 0.2f), HeadTop = 0.25f } },
			{ PCDvergr.Woman, new PCDvergrModel { Prefab = "Dverger", Visual = "Visual", Body = "dvergr", Mouth = new Vector3(0f, 0.04f, 0.2f), HeadTop = 0.25f } },
			// His bones are named his own way, and he smokes a pipe that a villager's hands have no room for
			{ PCDvergr.Haldor, new PCDvergrModel { Prefab = "Haldor", Visual = "HaldorTheTrader", Body = "Haldor", Without = "Pipe", RestsInBind = true, Bones = HaldorBones(), Mouth = new Vector3(0f, 0.15f, 0.27f), HeadTop = 0.44f, BackOut = 0.1f, HipOut = 0.15f } },
			{ PCDvergr.Hildir, new PCDvergrModel { Prefab = "Hildir", Visual = "Hildir", Body = "dvergr", RestsInBind = true, Mouth = new Vector3(0f, 0.04f, 0.2f), HeadTop = 0.34f } }
		};

		/// <summary>
		/// Gets the model for a mark
		/// </summary>
		/// <param name="mark">What PCDvergr.Key holds</param>
		/// <returns>The model, a man's rogue for a mark that isn't known</returns>
		public static PCDvergrModel For(int mark)
		{
			return(Models.TryGetValue(mark, out PCDvergrModel model) ? model : Models[PCDvergr.Man]);
		}

		/// <summary>
		/// Lists the pieces of a Dvergr's gear a PC Dvergr wears - a rogue's suit or its kind of mage's, and its hair, red
		/// from the Ashlands. One from the Deep North wears the Mistlands' in other colors (see DvergrSuits), and an NPC
		/// Dvergr's model has its own clothes
		/// </summary>
		/// <param name="mark">What PCDvergr.Key holds</param>
		/// <param name="mage">Its kind of mage (see PCDvergrMage.Key)</param>
		/// <param name="home">The index of the biome it's from (see PCDvergr.Home)</param>
		/// <returns>The pieces, as their items' prefab names, the suit first</returns>
		public static string[] Wears(int mark, int mage, int home)
		{
			if (mark == PCDvergr.Haldor || mark == PCDvergr.Hildir)
			{
				return(new string[0]);
			}
			bool ashlands = (PCDvergr.PastMistlands(home) && !PCDvergr.OfDeepNorth(home));
			string suit = (ashlands ? "DvergerSuitArbalest_Ashlands" : "DvergerSuitArbalest");
			if (mage != PCDvergrMage.None)
			{
				suit = PCDvergrMage.Suit(mage, home);
			}
			if (mark == PCDvergr.Woman)
			{
				return(new[] { suit, (ashlands ? "DvergerHairFemale_Redhair" : "DvergerHairFemale") });
			}
			return(new[] { suit, (ashlands ? "DvergerHairMale_Redbeard" : "DvergerHairMale") });
		}

		/// <summary>
		/// Gets a Dvergr's name for one of the model's bones
		/// </summary>
		/// <param name="bone">The model's own name for it</param>
		/// <returns>The Dvergr's name, or its own when there's none for it</returns>
		public string DvergrName(string bone)
		{
			return((Bones != null && Bones.TryGetValue(bone, out string name)) ? name : bone);
		}

		/// <summary>
		/// Lists Haldor's bones with a Dvergr's names for them - he has no neck, and his jaw carries his beard
		/// </summary>
		/// <returns>The Dvergr's names, by his</returns>
		private static Dictionary<string, string> HaldorBones()
		{
			Dictionary<string, string> bones = new Dictionary<string, string>
			{
				{ "Hip", "hip" },
				{ "Spine0", "spine1" },
				{ "Spine1", "spine2" },
				{ "Spine2", "spine3" },
				{ "Head", "head" }
			};
			string[][] sided =
			{
				new[] { "Shoulder", "shoulder" }, new[] { "Upperarm", "upperarm" }, new[] { "Underarm", "lowerarm" }, new[] { "Wrist", "hand" },
				new[] { "UpperLeg", "upperleg" }, new[] { "LowerLeg", "lowerleg" }, new[] { "Foot", "foot" }, new[] { "Foot2", "footfront" }
			};
			string[][] fingers = { new[] { "Index", "index" }, new[] { "Middle", "middle" }, new[] { "Ring", "ring" }, new[] { "Pinky", "little" }, new[] { "Thumb", "thumb" } };
			foreach (string side in new[] { "l", "r" })
			{
				foreach (string[] bone in sided)
				{
					bones[bone[0] + "." + side] = side + "." + bone[1];
				}
				foreach (string[] finger in fingers)
				{
					for (int joint = 1; joint <= 3; joint++)
					{
						bones[finger[0] + joint + "." + side] = side + "." + finger[1] + joint;
					}
				}
			}
			return(bones);
		}
	}
}
