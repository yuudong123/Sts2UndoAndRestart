using System.Reflection;
using MegaCrit.Sts2.Core.Debug;
using MegaCrit.Sts2.Core.Modding;

namespace UndoAndRestartCode;

/// <summary>
/// The mod ships two full builds. This one (UndoAndRestart.dll, the DLL every game
/// version loads) is compiled against the main-branch game (0.111). The other,
/// UndoAndRestart.Beta.dll, is compiled against the beta game and is listed in the
/// manifest's extra_dlls, so games that know that field (0.115 and later) load it
/// before this one. Each build patches the game, so only one may start: on a beta
/// game this build stays idle and starts the beta build instead.
/// Only sts2 members that exist unchanged in both game versions are used here.
/// </summary>
internal static class BuildSelector
{
    private const string BetaAssemblyName = "UndoAndRestart.Beta";
    private static readonly Version FirstBetaGame = new(0, 113);

    /// <summary>True when the running game needs the beta build; this build must then not start.</summary>
    public static bool HandOffToBetaBuild()
    {
        string? gameVersion = ReadGameVersion();
        if (!UsesBetaBuild(gameVersion))
        {
            return false;
        }

        Assembly? beta = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(static assembly => assembly.GetName().Name == BetaAssemblyName);
        if (beta == null)
        {
            MainFile.Logger.Error(
                $"Game {gameVersion ?? "unknown"} did not load {BetaAssemblyName}.dll. " +
                "Undo And Restart needs game 0.115 or later on the beta branch; update the game or reinstall the mod.");
            return true;
        }

        MainFile.Logger.Info($"Game {gameVersion ?? "unknown"}: starting {BetaAssemblyName}.");
        foreach (Type type in beta.GetTypes())
        {
            if (type.GetCustomAttribute<ModInitializerAttribute>() is { } initializer)
            {
                type.GetMethod(initializer.initializerMethod, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)!
                    .Invoke(null, null);
            }
        }

        return true;
    }

    private static string? ReadGameVersion()
    {
        try
        {
            return ReleaseInfoManager.Instance.ReleaseInfo?.Version;
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"Could not read the game version: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// "v0.115.0" style versions; without one, the Fool's arrow type (new in 0.113)
    /// tells the games apart.
    /// </summary>
    private static bool UsesBetaBuild(string? gameVersion)
    {
        string[] parts = (gameVersion ?? "").TrimStart('v', 'V').Split('.');
        if (parts.Length >= 2 && int.TryParse(parts[0], out int major) && int.TryParse(parts[1], out int minor))
        {
            return new Version(major, minor) >= FirstBetaGame;
        }

        return typeof(ReleaseInfoManager).Assembly.GetType("MegaCrit.Sts2.Core.Entities.FoolArrows.ArrowSlot") != null;
    }
}
