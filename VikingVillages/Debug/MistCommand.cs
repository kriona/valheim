using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_mist console command, for seeing through the weather - hiding the fog and the mist, the Mistlands'
	/// included, on this client until it's given again: the weather's fog density, the Mistlands' mist around the
	/// player (see ParticleMist), the mist and distant fog the game places around the camera (see MistEmitter and
	/// DistantFogEmitter), the weathers' own mist (see IsMistSystem) and the mist and ground fog placed in the world (see
	/// MistPrefabs)
	/// </summary>
	/// <remarks>
	/// It only changes what's drawn - creatures still can't see through the Mistlands' mist (see
	/// ParticleMist.IsMistBlocked)
	/// </remarks>
	internal static class MistCommand
	{
		/// <summary>
		/// The command's name and the words it takes
		/// </summary>
		private const string Command = "vv_mist";
		private const string OnWord = "on";
		private const string OffWord = "off";

		/// <summary>
		/// The mist and ground fog placed in the world, by their prefabs' hashes
		/// </summary>
		private static readonly HashSet<int> MistPrefabs = new HashSet<int>
		{
			"vfx_mistlands_mist".GetStableHashCode(),
			"vfx_swamp_mist".GetStableHashCode(),
			"vfx_darkland_groundfog".GetStableHashCode(),
			"vfx_ground_fog".GetStableHashCode(),
			"mistvolume".GetStableHashCode()
		};

		/// <summary>
		/// How often the mist is looked for again while it's hidden, in seconds
		/// </summary>
		private const float QuietInterval = 0.5f;

		/// <summary>
		/// Whether the fog and mist are hidden, when they're next looked for, and the particle systems stopped to hide
		/// them, played again once they're shown
		/// </summary>
		public static bool Hidden { get; private set; }
		private static float nextQuiet;
		private static readonly HashSet<ParticleSystem> stopped = new HashSet<ParticleSystem>();

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[" + OnWord + "|" + OffWord + "] - turns the fog and mist, the Mistlands' included, on or off for you, or the other way from how they are with nothing given", Run, isCheat: true, optionsFetcher: () => new List<string> { OnWord, OffWord });
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			if (Player.m_localPlayer == null)
			{
				args.Context.AddString("Load into a world first");
				return;
			}
			string word = ((args.Args.Length > 1) ? args.Args[1].ToLowerInvariant() : "");
			if (word.Length > 0 && word != OnWord && word != OffWord)
			{
				args.Context.AddString("Give " + OnWord + " or " + OffWord + ", or nothing to turn them the other way");
				return;
			}
			bool hide = ((word.Length > 0) ? (word == OffWord) : !Hidden);
			if (hide)
			{
				Hide();
			}
			else
			{
				Show();
			}
			args.Context.AddString("Fog and mist " + (Hidden ? "off" : "on"));
		}

		/// <summary>
		/// Hides the fog and mist - clearing what the game's mist emitters have put out and stopping the mist placed in
		/// the world that's loaded now, so only the mist loaded later is left for Loaded and Quiet
		/// </summary>
		private static void Hide()
		{
			Hidden = true;
			foreach (MistEmitter emitter in Object.FindObjectsByType<MistEmitter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
			{
				Clear(emitter.m_psystem);
			}
			foreach (DistantFogEmitter emitter in Object.FindObjectsByType<DistantFogEmitter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
			{
				foreach (ParticleSystem system in emitter.m_psystems)
				{
					Clear(system);
				}
			}
			if (ZNetScene.instance != null)
			{
				foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
				{
					if (instance.Value != null && MistPrefabs.Contains(instance.Key.GetPrefab()))
					{
						StopAll(instance.Value.gameObject);
					}
				}
			}
			nextQuiet = 0f;
			Quiet();
		}

		/// <summary>
		/// Shows the fog and mist again - playing the particle systems stopped to hide them, while the weather's fog and
		/// the game's mist emitters come back on their own once Hidden is off
		/// </summary>
		public static void Show()
		{
			Hidden = false;
			foreach (ParticleSystem system in stopped)
			{
				if (system != null)
				{
					system.Play(true);
				}
			}
			stopped.Clear();
		}

		/// <summary>
		/// Hides the weather's fog the game has just set, and every QuietInterval seconds looks for mist to hide - call it
		/// once the game has set the weather for the update
		/// </summary>
		public static void AfterSetEnv()
		{
			if (!Hidden)
			{
				return;
			}
			RenderSettings.fogDensity = 0f;
			if (Time.time >= nextQuiet)
			{
				nextQuiet = Time.time + QuietInterval;
				Quiet();
			}
		}

		/// <summary>
		/// Stops the mist of a world object loaded while the mist is hidden, when it's one of MistPrefabs
		/// </summary>
		/// <param name="zdo">The object's ZDO</param>
		/// <param name="created">The object</param>
		public static void Loaded(ZDO zdo, GameObject created)
		{
			if (Hidden && created != null && zdo != null && MistPrefabs.Contains(zdo.GetPrefab()))
			{
				StopAll(created);
			}
		}

		/// <summary>
		/// Hides the mist that's come back since it was last looked for - the Mistlands' mist around the player, the mist
		/// of the weather the game has switched to, and any stopped system something has played again
		/// </summary>
		private static void Quiet()
		{
			if (ParticleMist.instance != null)
			{
				Clear(ParticleMist.instance.m_ps);
			}
			EnvMan env = EnvMan.instance;
			if (env != null)
			{
				if (env.m_currentPSystems != null)
				{
					foreach (GameObject holder in env.m_currentPSystems)
					{
						StopMist(holder);
					}
				}
				StopMist(env.m_currentEnvObject);
			}
			stopped.RemoveWhere((ParticleSystem system) => system == null);
			foreach (ParticleSystem system in stopped)
			{
				if (system.isPlaying)
				{
					system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
				}
			}
		}

		/// <summary>
		/// Stops the weather's mist under one of its objects - its particle systems that are mist (see IsMistSystem)
		/// </summary>
		/// <param name="holder">The weather's object, or null</param>
		private static void StopMist(GameObject holder)
		{
			if (holder == null)
			{
				return;
			}
			foreach (ParticleSystem system in holder.GetComponentsInChildren<ParticleSystem>(true))
			{
				if (IsMistSystem(system.gameObject.name))
				{
					Stop(system);
				}
			}
		}

		/// <summary>
		/// Checks whether a weather's particle system is mist or fog, by its name - like the "mist" of the Ashlands' misty
		/// weather - rather than its rain, snow, ash or cinders
		/// </summary>
		/// <param name="name">The particle system's object's name</param>
		/// <returns>True when it is</returns>
		internal static bool IsMistSystem(string name)
		{
			string lower = (name ?? "").ToLowerInvariant();
			return(lower.Contains("mist") || lower.Contains("fog"));
		}

		/// <summary>
		/// Stops every particle system of a world object that's mist
		/// </summary>
		/// <param name="mist">The object</param>
		private static void StopAll(GameObject mist)
		{
			foreach (ParticleSystem system in mist.GetComponentsInChildren<ParticleSystem>(true))
			{
				Stop(system);
			}
		}

		/// <summary>
		/// Stops a particle system and clears what it put out, noting it to play again once the mist is shown
		/// </summary>
		/// <param name="system">The particle system</param>
		private static void Stop(ParticleSystem system)
		{
			if (system == null)
			{
				return;
			}
			system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
			stopped.Add(system);
		}

		/// <summary>
		/// Clears what a particle system has put out, leaving it playing for the game to put out more once the mist is
		/// shown
		/// </summary>
		/// <param name="system">The particle system, or null</param>
		private static void Clear(ParticleSystem system)
		{
			if (system != null && system.particleCount > 0)
			{
				system.Clear(true);
			}
		}
	}
}
