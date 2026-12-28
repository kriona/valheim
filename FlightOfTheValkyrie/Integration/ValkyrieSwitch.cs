using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Talk;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// What turning the mod off and on does beyond its patches (see ModSwitch). Off, the valkyries and what they leave
	/// are hidden, kept in the world where they were (see HiddenPrefabs), so before they go the local player's fast trip
	/// ends (see FastTravel.Stop), they're set down on the ground from one they ride, anyone this client holds in a
	/// valkyrie's talons is set down too, her pack's window closes, and her speech bubbles and her marker on the map are
	/// taken down. On, every creature and player loaded can be grabbed again, and every fire loaded is noted again for
	/// her to keep out of (see FireSafety.RegisterLoaded)
	/// </summary>
	/// <remarks>
	/// Everything that makes her who she is - befriended, named, fed, her pack and her color - is kept in her ZDO, which
	/// stays as it is while she's hidden
	/// </remarks>
	internal static class ValkyrieSwitch
	{
		/// <summary>
		/// How far above the ground or the water someone set down is put, in meters
		/// </summary>
		private const float SetDownLift = 0.2f;

		/// <summary>
		/// How far down the ground is looked for below someone set down, in meters
		/// </summary>
		private const float FloorReach = 2000f;

		/// <summary>
		/// Reused for the hits looking for the ground below someone
		/// </summary>
		private static readonly RaycastHit[] hits = new RaycastHit[32];

		/// <summary>
		/// What the ground below someone is looked for among - what the game counts as solid, and ships' decks, found the
		/// first time it's needed
		/// </summary>
		private static int floorMask;

		/// <summary>
		/// Puts things right for the mod being turned on or off
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		public static void Changed(bool on)
		{
			if (on)
			{
				foreach (Character character in Character.GetAllCharacters())
				{
					ValkyrieGrabRPCPatch.Listen(character);
				}
				FireSafety.RegisterLoaded();
				return;
			}
			FlameEscape.Forget();
			ValkyriePackWindow.Close();
			ValkyrieMarker.Hide();
			MenuFlyover.Stop();
			FastTravel.Stop();
			DismountLocalPlayer();
			ValkyrieCarried.SetDownAll();
			foreach (Character character in Character.GetAllCharacters())
			{
				ValkyrieGrabRPCPatch.Unlisten(character);
			}
			TakeDownSpeech();
		}

		/// <summary>
		/// Gets the local player off a valkyrie they ride the game's way, and sets them down on the ground below
		/// </summary>
		private static void DismountLocalPlayer()
		{
			Player player = Player.m_localPlayer;
			if (player == null || !(player.m_doodadController is Sadle saddle) || !saddle.IsValid() || saddle.m_character == null || saddle.m_character.GetComponent<ValkyrieFlight>() == null)
			{
				return;
			}
			player.StopDoodadControl();
			SetDown(player);
			// The patch that tells other mods so is off by now (see ValkyrieCatchPatch)
			ValkyrieApi.OnDismounted(saddle.m_character, player);
		}

		/// <summary>
		/// Moves a creature or player straight down onto the ground or the water below it, still, with the way down not
		/// counting as a fall
		/// </summary>
		/// <param name="character">The creature or player, owned by this client</param>
		public static void SetDown(Character character)
		{
			Vector3 from = character.transform.position;
			float floor;
			if (!FindFloor(character, out floor) && (ZoneSystem.instance == null || !ZoneSystem.instance.GetGroundHeight(from, out floor)))
			{
				return;
			}
			Vector3 at = new Vector3(from.x, SetDownHeight(from.y, floor, ValkyrieCatch.WaterLevel()), from.z);
			character.transform.position = at;
			if (character.m_body != null)
			{
				character.m_body.position = at;
				character.m_body.linearVelocity = Vector3.zero;
			}
			// The game hurts a creature or player by how far they fell from the highest they were off the ground
			character.m_maxAirAltitude = at.y;
		}

		/// <summary>
		/// Works out the height someone is set down at - just above the ground or the water below them, whichever is
		/// higher, or where they are when that's no lower
		/// </summary>
		/// <param name="feet">The height of their feet</param>
		/// <param name="floor">The height of the ground below them</param>
		/// <param name="water">The height of the water</param>
		/// <returns>The height to put their feet at</returns>
		internal static float SetDownHeight(float feet, float floor, float water)
		{
			return(Mathf.Min(feet, Mathf.Max(floor, water) + SetDownLift));
		}

		/// <summary>
		/// Finds the height of the highest solid thing below a creature or player - ground, a building or a ship -
		/// passing through any creature, such as the valkyrie under them
		/// </summary>
		/// <param name="character">The creature or player</param>
		/// <param name="floor">Set to the height, or 0 when there's nothing below</param>
		/// <returns>True when there's something below</returns>
		private static bool FindFloor(Character character, out float floor)
		{
			floor = 0f;
			if (floorMask == 0)
			{
				floorMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
			Vector3 start = character.transform.position + Vector3.up * 0.5f;
			int count = Physics.RaycastNonAlloc(start, Vector3.down, hits, FloorReach, floorMask, QueryTriggerInteraction.Ignore);
			bool found = false;
			for (int i = 0; i < count; i++)
			{
				Collider collider = hits[i].collider;
				if (collider == null || collider.GetComponentInParent<Character>() != null)
				{
					continue;
				}
				if (!found || hits[i].point.y > floor)
				{
					floor = hits[i].point.y;
					found = true;
				}
			}
			return(found);
		}

		/// <summary>
		/// Takes down every valkyrie's speech bubble and the arrow pointing at one off screen
		/// </summary>
		private static void TakeDownSpeech()
		{
			Chat chat = Chat.instance;
			if (chat == null)
			{
				return;
			}
			foreach (Character character in new List<Character>(Character.GetAllCharacters()))
			{
				if (character != null && character.GetComponent<ValkyrieFlight>() != null)
				{
					chat.ClearNpcText(character.gameObject);
				}
			}
			SpeechBubbles.Place();
		}
	}
}
