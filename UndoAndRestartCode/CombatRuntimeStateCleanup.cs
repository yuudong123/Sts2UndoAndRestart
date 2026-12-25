using System.Collections;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Runs;

namespace UndoAndRestartCode;

internal static class CombatRuntimeStateCleanup
{
    private const int StaleRuntimeBlockerMinObservations = 5;
    private const ulong StaleRuntimeBlockerMinMillis = 1500;

    private static int _observedRuntimeBlockerCount;
    private static ulong _observedRuntimeBlockerFirstTick;

    public static void ClearCombatTurnFlags()
    {
        object? turnState = GetCurrentTurnState();
        if (turnState == null)
        {
            return;
        }

        ReflectionUtil.SetRequiredField(turnState, "<PendingLoss>k__BackingField", null);
        ReflectionUtil.SetRequiredField(turnState, "<EndingPlayerTurnPhaseOne>k__BackingField", false);
        ReflectionUtil.SetRequiredField(turnState, "<EndingPlayerTurnPhaseTwo>k__BackingField", false);
        ReflectionUtil.GetRequiredField<HashSet<Player>>(
            turnState,
            "<PlayersReadyToEndTurn>k__BackingField").Clear();
        ReflectionUtil.GetRequiredField<HashSet<Player>>(
            turnState,
            "<PlayersReadyToBeginEnemyTurn>k__BackingField").Clear();
        // 0.113: players who ended the turn with canBackOut: false (Void Form, death).
        ReflectionUtil.GetRequiredField<HashSet<Player>>(
            turnState,
            "<PlayersThatCannotUnEndTurn>k__BackingField").Clear();
    }

    public static object? GetCurrentTurnState(CombatState? expectedState = null)
    {
        object? turnState = ReflectionUtil.GetField<object>(CombatManager.Instance, "_turnState");
        if (turnState == null)
        {
            return null;
        }

        if (expectedState != null)
        {
            CombatState state = ReflectionUtil.GetRequiredField<CombatState>(
                turnState,
                "<State>k__BackingField");
            if (!ReferenceEquals(state, expectedState))
            {
                return null;
            }
        }

        return turnState;
    }

    public static bool TryRecoverStaleEffectDepth(
        Dictionary<Player, int> effectDepth,
        bool allowRestoreInputLock = false)
    {
        if (!CanConsiderRuntimeBlockerStale(allowRestoreInputLock))
        {
            ResetRuntimeBlockerObservation();
            return false;
        }

        ulong now = Time.GetTicksMsec();
        if (_observedRuntimeBlockerCount == 0)
        {
            _observedRuntimeBlockerCount = 1;
            _observedRuntimeBlockerFirstTick = now;
            return false;
        }

        _observedRuntimeBlockerCount++;
        if (_observedRuntimeBlockerCount < StaleRuntimeBlockerMinObservations ||
            now - _observedRuntimeBlockerFirstTick < StaleRuntimeBlockerMinMillis)
        {
            return false;
        }

        effectDepth.Clear();
        MainFile.Logger.Warn("Cleared stale card/potion effect depth after player control was available.");
        ResetRuntimeBlockerObservation();
        return true;
    }

    public static void ResetRuntimeBlockerObservation()
    {
        _observedRuntimeBlockerCount = 0;
        _observedRuntimeBlockerFirstTick = 0;
    }

    private static bool CanConsiderRuntimeBlockerStale(
        bool allowRestoreInputLock)
    {
        CombatState? state = CombatManager.Instance.DebugOnlyGetState();
        if (state == null ||
            !CanTreatCurrentStateAsPlayable(state, allowRestoreInputLock) ||
            HasImmediateRuntimeWork())
        {
            return false;
        }

        try
        {
            NTargetManager? targetManager = NTargetManager.Instance;
            return targetManager?.IsInSelection != true;
        }
        catch
        {
            return false;
        }
    }

    private static bool CanTreatCurrentStateAsPlayable(
        CombatState state,
        bool allowRestoreInputLock = false)
    {
        return CombatManager.Instance.IsInProgress &&
               state.CurrentSide == CombatSide.Player &&
               (allowRestoreInputLock || !CombatManager.Instance.PlayerActionsDisabled) &&
               !CombatManager.Instance.EndingPlayerTurnPhaseOne &&
               !CombatManager.Instance.EndingPlayerTurnPhaseTwo &&
               state.Players.All(player => player.PlayerCombatState?.Phase == PlayerTurnPhase.Play);
    }

    internal static bool HasImmediateRuntimeWork()
    {
        return !RunManager.Instance.ActionQueueSet.IsEmpty ||
               RunManager.Instance.ActionExecutor.IsRunning ||
               RunManager.Instance.ActionExecutor.CurrentlyRunningAction != null;
    }

    internal static bool HasPendingRuntimeWork()
    {
        try
        {
            return FindRuntimeBlocker(out _) != null;
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Failed to inspect pending combat runtime work: {ex}");
            return true;
        }
    }

    /// <summary>
    /// The reason the action runtime is not idle, or null when it is. Only inspects.
    /// <paramref name="activeEffectDepth"/> is set when the blocker is the card or
    /// potion effect depth, the only one that can go stale.
    /// </summary>
    internal static string? FindRuntimeBlocker(out Dictionary<Player, int>? activeEffectDepth)
    {
        activeEffectDepth = null;
        if (!RunManager.Instance.ActionQueueSet.IsEmpty)
        {
            return "action queue is not empty";
        }

        if (RunManager.Instance.ActionExecutor.IsRunning)
        {
            return "action executor task is running";
        }

        if (RunManager.Instance.ActionExecutor.CurrentlyRunningAction != null)
        {
            return "action executor retained an action";
        }

        IList waitingActions = ReflectionUtil.GetRequiredField<IList>(
            RunManager.Instance.ActionQueueSet,
            "_actionsWaitingForResumption");
        if (waitingActions.Count > 0)
        {
            return "an action is waiting for a player choice";
        }

        IList hookActions = ReflectionUtil.GetRequiredField<IList>(
            RunManager.Instance.ActionQueueSynchronizer,
            "_hookActions");
        IList requestedActions = ReflectionUtil.GetRequiredField<IList>(
            RunManager.Instance.ActionQueueSynchronizer,
            "_requestedActionsWaitingForPlayerTurn");
        if (hookActions.Count > 0 || requestedActions.Count > 0)
        {
            return "synchronized actions are still pending";
        }

        Dictionary<Player, int> effectDepth = ReflectionUtil.GetRequiredField<Dictionary<Player, int>>(
            CombatManager.Instance,
            "_cardOrPotionEffectDepth");
        if (effectDepth.Values.Any(depth => depth != 0))
        {
            activeEffectDepth = effectDepth;
            return "card or potion effect is still executing";
        }

        IList receivedChoices = ReflectionUtil.GetRequiredField<IList>(
            RunManager.Instance.PlayerChoiceSynchronizer,
            "_receivedChoices");
        return receivedChoices.Count > 0 ? "player choice is pending" : null;
    }
}
