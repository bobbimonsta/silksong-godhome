// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

using HarmonyLib;

namespace Godhome;

/// <summary>
/// 清理记忆区的工具用量、恢复工具启用状态都会触发 TOOL EQUIPS CHANGED。
/// 只在还原同一角色、同一纹章的这次同步刷新中跳过清零，保留原版后续的招式配置和 HUD 更新。
/// 不保存或回填计数、计时器，受伤仍由 OnHeroTookDamage 直接处理。
/// </summary>
[HarmonyPatch(typeof(HeroController), "ResetAllCrestStateMinimal", new[] { typeof(bool) })]
internal static class PantheonCrestPatch
{
    private static bool Prefix(HeroController __instance)
    {
        PantheonRun? run = ModeController.Instance?.Run;
        return run?.RestoringGearFor == null || !ReferenceEquals(run.RestoringGearFor, __instance)
            || string.IsNullOrEmpty(run.FightCrestId) || run.FightCrestId != PlayerData.instance.CurrentCrestID;
    }
}
