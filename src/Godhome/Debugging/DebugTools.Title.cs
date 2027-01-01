// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

using System;
using System.Collections;
using System.Linq;
using HarmonyLib;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Godhome;

/// <summary>
/// 检查亮名时 Boss 已现身，且出场时机既留足准备时间，也没有恢复漫长的前置等待。
/// </summary>
internal sealed partial class DebugTools
{
    private static bool TitleChecked(BossDef b) =>
        b.DebugTitleWindow.HasValue || b.Arena.Patch.Any(p => p.Type is "title" or "battleDelay");

    private IEnumerator TitleChecks(ModeController mc, string shot, Row row)
    {
        int fight = mc.FightSerial;
        yield return WaitFor(() => mc.State != LoomState.Fight || !Allowed() || BossTitleTrace.First.Fight == fight, 20f);
        (int at, string key, float after, bool visible) = BossTitleTrace.First;
        if (at != fight)
        {
            EntryNote(row, false, "名字和 Boss 一起出来 / title with the boss", "20 秒内没弹名字 / no title within 20 s");
            yield break;
        }
        (float min, float max) = row.Boss.DebugTitleWindow ?? (0f, 3f);
        EntryNote(row, visible && after >= min && after <= max, "名字和 Boss 一起出来 / title with the boss",
            $"{key} 进场后 / after entering {after:0.00} 秒 / s（预期 / expected {min:0.##}–{max:0.##}），Boss {(visible ? "已现身 / visible" : "没现身 / not visible")}");
        yield return Shots.Capture(shot + "-2-title.jpg", row.Shots);
        GodhomePlugin.Log.LogInfo($"[Godhome]   名字弹出时的画面 / view at the title: {ViewInfo.Darkness()}");
        // 第二阶段才调高音量的循环声，开场时就要以零音量放着（失缚怨魂的地鸣）。
        string loops = string.Join("、", UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)
            .Where(a => a.isPlaying && a.loop && a.gameObject.scene.name == row.Boss.Scene)
            .Select(a => $"{SceneTools.PathOf(a.transform)} {a.volume:0.##}"));
        GodhomePlugin.Log.LogInfo($"[Godhome]   名字弹出时放着的循环声 / loops playing at the title: {(loops.Length > 0 ? loops : "无 / none")}");
    }
}

/// <summary>调试：每场弹出的 Boss 名字各记一行（进场后多少秒、弹的时候 Boss 的画面开没开），查哪一场要等很久。</summary>
[HarmonyPatch(typeof(DisplayBossTitle), nameof(DisplayBossTitle.OnEnter))]
internal static class BossTitleTrace
{
    /// <summary>最近一场弹出的第一个名字。</summary>
    internal static (int Fight, string Key, float After, bool Visible) First { get; private set; } = (-1, "", 0f, false);

    private static void Postfix(DisplayBossTitle __instance)
    {
        if (ModeController.Instance?.CurrentBoss is not BossDef b)
        {
            return;
        }
        string key = __instance.bossTitle?.Value ?? "";
        GameObject? go = __instance.Fsm?.GameObject;
        bool visible = go != null && go.activeInHierarchy && go.GetComponent<Renderer>() is Renderer r && r != null && r.enabled;
        if (First.Fight != Arena.Serial)
        {
            First = (Arena.Serial, key, Arena.SinceEntered, visible);
        }
        GodhomePlugin.Log.LogInfo($"[Godhome] Boss 名字 / boss title {b.Id} {key}：进场后 / {Arena.SinceEntered:0.00} s after entering，"
            + $"{(go != null ? go.name : "-")} {(visible ? "已现身 / visible" : "没有画面 / not visible")}");
    }
}
