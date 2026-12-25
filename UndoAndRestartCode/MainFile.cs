using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace UndoAndRestartCode;

[ModInitializer(nameof(Initialize))]
public static class MainFile
{
    public const string ModId = "UndoAndRestart";

    private static Harmony? _harmony;
    private static bool _eventsSubscribed;
    private static bool _handedOff;

    public static Logger Logger { get; } = new(ModId, LogType.Generic);

    public static void Initialize()
    {
        if (_harmony != null || _handedOff)
        {
            return;
        }

        if (BuildSelector.HandOffToBetaBuild())
        {
            _handedOff = true;
            return;
        }

        UndoAndRestartConfig.Load();
        // Stays set after a failure: a second attempt would only fail the same way.
        _harmony = new Harmony(ModId);
        try
        {
            _harmony.PatchAll(Assembly.GetExecutingAssembly());
            SubscribeCombatEvents();
        }
        catch (Exception ex)
        {
            _harmony.UnpatchAll(ModId);
            Logger.Error($"Undo And Restart is disabled because its patches could not be applied: {ex}");
            throw;
        }

        Logger.Info("Undo snapshot engine initialized.");
    }

    private static void SubscribeCombatEvents()
    {
        if (_eventsSubscribed)
        {
            return;
        }

        CombatManager.Instance.TurnStarted += state =>
        {
            if (state.CurrentSide == CombatSide.Player)
            {
                UndoRedoManager.OnPlayerTurnStarted(state);
            }
        };

        CombatManager.Instance.PlayerActionsDisabledChanged += state =>
        {
            if (state?.CurrentSide == CombatSide.Player && !CombatManager.Instance.PlayerActionsDisabled)
            {
                UndoRedoManager.RequestPlayerControlReadyCapture("PlayerActionsDisabledChanged");
            }
        };

        // Hides the history tab before the rewards screen opens.
        CombatManager.Instance.CombatEnded += _ => ActionHistoryOverlay.Refresh();

        _eventsSubscribed = true;
    }
}
