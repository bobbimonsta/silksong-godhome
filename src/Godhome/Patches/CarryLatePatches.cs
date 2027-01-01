// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace Godhome;

/// <summary>
/// [Godhome] 万神殿换场黑屏里的缚丝（0.13.2，B 站评论：换场前缚丝回的血到下一场面具消失、建筑师缚丝不回工具）。
/// ContinueRun 记下要带过去的血、丝、工具次数以后，旧场景还要放完转场才卸载；这段时间玩家能缚丝，
/// 回血（PlayerData.AddHealth）、花丝（PlayerData.TakeSilk）、建筑师纹章的现场打造（ToolItemManager.TryReplenishTools）
/// 都落在记下以后，进场后 ReapplyCarry 一改回去就没了。这里把这些变化加到要带过去的数上（ModeController.NoteLateCarry / NoteLateTools）。
/// 只在 PantheonRun.CarryLate 开着时记（旧场景一卸载就关），新场景里游戏自己的回满血不会算进来。
/// </summary>
[HarmonyPatch(typeof(PlayerData), nameof(PlayerData.AddHealth), new[] { typeof(int) })]
internal static class CarryLateHealPatch
{
    private static void Prefix(PlayerData __instance, out int __state) => __state = __instance.health;

    private static void Postfix(PlayerData __instance, int __state) =>
        ModeController.Instance?.NoteLateCarry(__instance, __instance.health - __state, 0, "回血 / heal");
}

[HarmonyPatch(typeof(PlayerData), nameof(PlayerData.TakeSilk), new[] { typeof(int) })]
internal static class CarryLateSilkPatch
{
    private static void Prefix(PlayerData __instance, out int __state) => __state = __instance.silk;

    private static void Postfix(PlayerData __instance, int __state) =>
        ModeController.Instance?.NoteLateCarry(__instance, 0, __instance.silk - __state, "花丝 / silk spent");
}

[HarmonyPatch(typeof(ToolItemManager), nameof(ToolItemManager.TryReplenishTools), new[] { typeof(bool), typeof(ToolItemManager.ReplenishMethod) })]
internal static class CarryLateToolsPatch
{
    private static void Prefix(bool doReplenish, out Dictionary<string, int>? __state)
    {
        __state = null;
        if (!doReplenish || ModeController.Instance is not { LateToolsOpen: true } || !PlayerData.HasInstance)
        {
            return;
        }
        PlayerData pd = PlayerData.instance;
        __state = new Dictionary<string, int>();
        foreach (var entry in pd.Tools.Enumerate())
        {
            if (entry.Value.IsUnlocked)
            {
                __state[entry.Key] = pd.GetToolData(entry.Key).AmountLeft;
            }
        }
    }

    private static void Postfix(Dictionary<string, int>? __state)
    {
        if (__state != null && PlayerData.HasInstance)
        {
            ModeController.Instance?.NoteLateTools(PlayerData.instance, __state);
        }
    }
}

/// <summary>
/// 万神殿换场时，一次缚丝不回两份血（0.28.1，B 站评论：颅骨暴君 → 第四圣咏团之间缚丝“有可能直接回满”）。
/// 主角的 Bind 状态机收到 LEAVING SCENE 就进 Leave Scene Bind?：Is Binding 还是真，就再调一次 AddHealth(Heal Amount)，
/// 给“缚丝没做完就出了场景”的人补上。它不看这次缚丝是不是已经回过：Heal 以后还有约 0.2 秒收尾（Bind Burst），
/// 这时离场就多回一份。原版缚丝时走不出场景的出口，碰不到；万神殿是模组自己换场，碰得到（2 格血缚丝一次成了 8 格）。
///
/// 判断：Bind Amount 是这次缚丝还剩几轮（多重缚丝 2 轮、Seafarer 纹章 3～4 轮，收尾完才减），Bind Amount Cap 是蓝血状态下最多几轮能回血，
/// 取小的那个。从 Heal 以后的步骤离场就是这一轮回过了。
/// 减掉以后一轮都不剩才拦；还没回血、或者多重缚丝只回了一半，照旧让它补。Witch、Shaman 纹章原版就不补。
/// </summary>
[HarmonyPatch(typeof(HeroController), nameof(HeroController.AddHealth), new[] { typeof(int) })]
internal static class LeaveSceneBindHealPatch
{
    private static bool Prefix(HeroController __instance, int amount)
    {
        if (ModeController.Instance?.Run is not { CarryLate: true })
        {
            return true;
        }
        PlayMakerFSM? bind = __instance.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Bind");
        if (bind == null || bind.ActiveStateName != "Leave Scene Bind?" || bind.FsmVariables.FindFsmInt("Bind Amount") is not { } rounds
            || bind.FsmVariables.FindFsmInt("Bind Amount Cap") is not { } cap)
        {
            return true;
        }
        string from = bind.Fsm.PreviousActiveState?.Name ?? "";
        bool healed = from is "Heal" or "Bind Counter" or "Bind Bell Disappear?" or "Send Bind Event" or "Bind Burst" or "Queue Dash";
        int left = System.Math.Min(rounds.Value, cap.Value);
        if (left - (healed ? 1 : 0) > 0)
        {
            return true;
        }
        GodhomePlugin.Log.LogInfo($"[Godhome] 万神殿换场：这次缚丝已经回过血，离场不再补 {amount} 格 / pantheon: this bind has healed already, no second heal of {amount} for leaving the scene（{from}，剩 / rounds left {left}）");
        return false;
    }
}
