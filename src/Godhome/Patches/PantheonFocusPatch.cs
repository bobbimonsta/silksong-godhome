using HarmonyLib;

namespace Godhome;

/// <summary>
/// 连战还原配装时也会发 TOOL EQUIPS CHANGED。沿用原版切换工具启用状态时的做法，
/// 只跳过猎手专注清零，其余纹章和工具照常刷新。受伤直接走 ResetHunterUpgCrestState。
/// </summary>
[HarmonyPatch(typeof(HeroController), nameof(HeroController.ResetAllCrestState), new[] { typeof(bool) })]
internal static class PantheonFocusPatch
{
    private static void Prefix(HeroController __instance, ref bool __0)
    {
        if (__0 && ReferenceEquals(ModeController.Instance?.Run?.HunterFocusOwner, __instance))
        {
            __0 = false;
        }
    }
}
