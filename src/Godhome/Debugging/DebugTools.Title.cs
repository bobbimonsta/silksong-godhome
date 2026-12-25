using System;
using System.Collections;
using System.Linq;
using HarmonyLib;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Godhome;

/// <summary>
/// 调试：缩短过出场等待的 Boss（写了 title 或 battleDelay 补丁），名字要和 Boss 一起、很快出来
/// （玩家反馈：0.25.3 失缚怨魂，0.25.4 卢戈利和鸦虫教父）。
/// 看这一场弹的第一个名字：是不是 Boss 自己弹的、弹的时候它的画面已经打开、离进场不超过 TitleWithin 秒。
/// </summary>
internal sealed partial class DebugTools
{
    private const float TitleWithin = 3f;

    private static bool TitleChecked(BossDef b) => b.Arena.Patch.Any(p => p.Type is "title" or "battleDelay");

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
        EntryNote(row, visible && after <= TitleWithin, "名字和 Boss 一起出来 / title with the boss",
            $"{key} 进场后 / after entering {after:0.00} 秒 / s（上限 / limit {TitleWithin:0}），Boss {(visible ? "已现身 / visible" : "没现身 / not visible")}");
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
