using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// What PlanBuild does with its blueprint rune - placing a blueprint, deleting with it and shaping the ground - as
	/// steps of vv_undo's history (see UndoHistory), undone and redone through PlanBuild's own undo queue, which it keeps
	/// in Jötunn's UndoManager
	/// </summary>
	/// <remarks>
	/// PlanBuild places a blueprint's pieces itself rather than through the game's placing, so the hammer's notes miss
	/// them, and it notes each rune action in its queue with all it needs to undo it - every piece, and the ground as it
	/// was. Each action added to the queue is noted as a step, and vv_undo and vv_redo have the queue undo or redo it,
	/// so the two histories go back and forth in step with each other. PlanBuild's own bp.undo and bp.redo move the
	/// matching step too. Neither mod is referenced - both are reached by reflection, and with either missing this does
	/// nothing
	/// </remarks>
	internal static class PlanBuildUndo
	{
		/// <summary>
		/// Jötunn's undo queue class, its undo and redo, its position and its actions' descriptions, its name field and
		/// whether it's running an action, or null until found
		/// </summary>
		private static System.Type queueType;
		private static MethodInfo undoMethod;
		private static MethodInfo redoMethod;
		private static MethodInfo indexMethod;
		private static MethodInfo historyMethod;
		private static FieldInfo nameField;
		private static FieldInfo executingField;

		/// <summary>
		/// The undo manager's instance, its GetQueue, and PlanBuild's setting naming its queue, or null until found
		/// </summary>
		private static PropertyInfo managerInstance;
		private static MethodInfo getQueue;
		private static FieldInfo queueSetting;

		/// <summary>
		/// Whether PlanBuild and Jötunn were found with everything this uses, or null until looked for
		/// </summary>
		private static bool? hooked;

		/// <summary>
		/// Whether vv_undo or vv_redo is running PlanBuild's queue right now, so the queue moving isn't taken for bp.undo
		/// or bp.redo
		/// </summary>
		private static bool running;

		/// <summary>
		/// Finds PlanBuild and Jötunn's undo queue the first time it's asked
		/// </summary>
		/// <returns>True when both are installed with everything this uses</returns>
		internal static bool Hooked()
		{
			if (hooked == null)
			{
				hooked = Find();
				if (hooked.Value)
				{
					Plugin.Log.LogInfo("Found PlanBuild - vv_undo and vv_redo take in its blueprint rune's actions");
				}
			}
			return(hooked.Value);
		}

		/// <summary>
		/// Looks up the types, methods and fields this uses
		/// </summary>
		/// <returns>True when all of them are there</returns>
		private static bool Find()
		{
			if (!Chainloader.PluginInfos.TryGetValue(PlanBuildReload.Guid, out PluginInfo info) || info.Instance == null)
			{
				return(false);
			}
			System.Type config = info.Instance.GetType().Assembly.GetType("PlanBuild.Config");
			System.Type manager = AccessTools.TypeByName("Jotunn.Managers.UndoManager");
			if (config == null || manager == null)
			{
				return(false);
			}
			queueSetting = AccessTools.Field(config, "BlueprintUndoQueueNameConfig");
			managerInstance = AccessTools.Property(manager, "Instance");
			getQueue = AccessTools.Method(manager, "GetQueue", new[] { typeof(string) });
			queueType = AccessTools.Inner(manager, "UndoQueue");
			if (queueType == null)
			{
				return(false);
			}
			undoMethod = AccessTools.Method(queueType, "Undo");
			redoMethod = AccessTools.Method(queueType, "Redo");
			indexMethod = AccessTools.Method(queueType, "GetIndex");
			historyMethod = AccessTools.Method(queueType, "GetHistory");
			nameField = AccessTools.Field(queueType, "Name");
			executingField = AccessTools.Field(queueType, "Executing");
			return(queueSetting != null && managerInstance != null && getQueue != null && undoMethod != null && redoMethod != null && indexMethod != null && historyMethod != null && nameField != null && executingField != null);
		}

		/// <summary>
		/// Gets Jötunn's undo queue class, for the patches
		/// </summary>
		/// <returns>The class, or null when it wasn't found</returns>
		internal static System.Type QueueType()
		{
			return(Hooked() ? queueType : null);
		}

		/// <summary>
		/// Checks whether an undo queue is PlanBuild's, by the name its setting gives it
		/// </summary>
		/// <param name="queue">The queue</param>
		/// <returns>True when it is</returns>
		internal static bool IsPlanBuilds(object queue)
		{
			if (queue == null || !Hooked())
			{
				return(false);
			}
			string name = QueueName();
			return(!string.IsNullOrEmpty(name) && name == nameField.GetValue(queue) as string);
		}

		/// <summary>
		/// Gets the name of PlanBuild's undo queue, from its setting
		/// </summary>
		/// <returns>The name, or null</returns>
		private static string QueueName()
		{
			ConfigEntryBase setting = queueSetting.GetValue(null) as ConfigEntryBase;
			return((setting != null) ? setting.BoxedValue as string : null);
		}

		/// <summary>
		/// Checks whether a queue is running one of its actions, when it notes none added
		/// </summary>
		/// <param name="queue">The queue</param>
		/// <returns>True when it is</returns>
		internal static bool Executing(object queue)
		{
			return((bool)executingField.GetValue(queue));
		}

		/// <summary>
		/// Gets a queue's position - the action it would undo next, -1 when there's none
		/// </summary>
		/// <param name="queue">The queue</param>
		/// <returns>The position</returns>
		internal static int Index(object queue)
		{
			return((int)indexMethod.Invoke(queue, null));
		}

		/// <summary>
		/// Describes the action at a queue's position, the way PlanBuild describes it
		/// </summary>
		/// <param name="queue">The queue</param>
		/// <returns>The description, or a general one when it has none</returns>
		internal static string Describe(object queue)
		{
			string[] history = historyMethod.Invoke(queue, null) as string[];
			int index = Index(queue);
			string description = ((history != null && index >= 0 && index < history.Length) ? history[index] : null);
			return(string.IsNullOrEmpty(description) ? "PlanBuild action" : "PlanBuild " + description);
		}

		/// <summary>
		/// Notes an action PlanBuild just added to a queue, when it's PlanBuild's
		/// </summary>
		/// <param name="queue">The queue</param>
		internal static void Added(object queue)
		{
			if (IsPlanBuilds(queue))
			{
				UndoHistory.NotePlanBuild(Describe(queue));
			}
		}

		/// <summary>
		/// Moves the matching step after a queue undid or redid an action, when it's PlanBuild's and bp.undo or bp.redo
		/// moved it rather than vv_undo or vv_redo
		/// </summary>
		/// <param name="queue">The queue</param>
		/// <param name="before">Its position before</param>
		internal static void Moved(object queue, int before)
		{
			if (running || !IsPlanBuilds(queue))
			{
				return;
			}
			int after = Index(queue);
			if (after < before)
			{
				UndoHistory.PlanBuildUndone();
			}
			else if (after > before)
			{
				UndoHistory.PlanBuildRedone(Describe(queue));
			}
		}

		/// <summary>
		/// Undoes or redoes PlanBuild's next action in its queue, for a step of vv_undo's history
		/// </summary>
		/// <param name="undo">Whether it's undone, rather than redone</param>
		/// <returns>True when the queue had one to undo or redo</returns>
		internal static bool Run(bool undo)
		{
			if (!Hooked())
			{
				return(false);
			}
			string name = QueueName();
			object manager = managerInstance.GetValue(null);
			if (string.IsNullOrEmpty(name) || manager == null)
			{
				return(false);
			}
			object queue = getQueue.Invoke(manager, new object[] { name });
			int before = Index(queue);
			running = true;
			try
			{
				(undo ? undoMethod : redoMethod).Invoke(queue, null);
			}
			finally
			{
				running = false;
			}
			return(Index(queue) != before);
		}
	}
}
