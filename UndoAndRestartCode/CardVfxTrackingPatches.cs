using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Cards;

namespace UndoAndRestartCode;

/// <summary>
/// Registers the game's fire-and-forget card VFX tasks with
/// <see cref="TransientCardVfxCleanup"/>, so a restore knows which card nodes they own.
/// </summary>
[HarmonyPatch]
internal static class CardVfxTrackingPatches
{
    // Without parameter types, an overloaded name means its parameterless overload.
    private static readonly (Type Type, string Name, Type[]? ParameterTypes)[] Targets =
    {
        (typeof(NCardExhaustQuickVfx), nameof(NCardExhaustQuickVfx.PlayAnimation), null),
        (typeof(NCardExhaustVfx), nameof(NCardExhaustVfx.PlayAnimation), null),
        (typeof(NCardExhaustVfx), "DelayedFree", null),
        (typeof(NCardRemoveVfx), "PlayAnimation", null),
        (typeof(NCardTransformShineVfx), nameof(NCardTransformShineVfx.PlayUntilCardUpdate), null),
        (typeof(NCardTransformShineVfx), nameof(NCardTransformShineVfx.PlayShineAndReveal), null),
        (typeof(NCardTransformShineVfx), "AnimatingCardScale", null),
        (typeof(NCardFlyVfx), "PlayAnim", null),
        (typeof(NCardFlyShuffleVfx), "PlayAnim", null),
        (typeof(NCardTrailVfx), nameof(NCardTrailVfx.FadeOut), null),
        (typeof(NCardFlyPowerVfx), nameof(NCardFlyPowerVfx.PlayAnim), null),
        (typeof(NCardEnchantVfx), "PlayAnimation", null),
        (typeof(NCardTransformVfx), "PlayAnimation", null),
        (typeof(NCardUpgradeVfx), "PlayAnimation", null),
        (typeof(NCardSmithVfx), "PlayAnimation", null),
        (typeof(NCardSmithVfx), "PlayAnimation", new[] { typeof(IEnumerable<CardModel>) }),
    };

    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> TargetMethods()
    {
        foreach ((Type type, string name, Type[]? parameterTypes) in Targets)
        {
            MethodInfo? method = parameterTypes == null
                ? ReflectionUtil.Method(type, name)
                : ReflectionUtil.Method(type, name, parameterTypes);
            if (method == null || method.ReturnType != typeof(Task))
            {
                // A renamed visual method must not stop the whole mod from loading.
                MainFile.Logger.Warn($"Card VFX task {type.Name}.{name} was not found and is not tracked.");
                continue;
            }

            yield return method;
        }
    }

    [HarmonyPostfix]
    private static void TrackTask(GodotObject __instance, ref Task __result)
    {
        __result = TransientCardVfxCleanup.TrackAsync(__result, __instance);
    }
}
