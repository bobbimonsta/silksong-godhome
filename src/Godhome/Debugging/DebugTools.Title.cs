using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Godhome;

/// <summary>
/// 调试：写了 title 补丁的 Boss，名字要和 Boss 一起出来（0.25.3，玩家反馈失缚怨魂的名字先出、Boss 过很久才来）。
/// 看三件事：名字弹了、弹的时候 Boss 的画面已经打开、离进场不超过 TitleWithin 秒。
/// </summary>
internal sealed partial class DebugTools
{
    private const float TitleWithin = 3f;

    private static bool TitleChecked(BossDef b) => b.Arena.Patch.Any(p => p.Type == "title");

    private IEnumerator TitleChecks(ModeController mc, string shot, Row row)
    {
        int fight = mc.FightSerial;
        yield return WaitFor(() => mc.State != LoomState.Fight || !Allowed() || ArenaBossTitle.Last.Fight == fight, 15f);
        (int at, float after, bool visible) = ArenaBossTitle.Last;
        if (at != fight)
        {
            EntryNote(row, false, "名字和 Boss 一起出来 / title with the boss", "15 秒内没弹名字 / no title within 15 s");
            yield break;
        }
        EntryNote(row, visible && after <= TitleWithin, "名字和 Boss 一起出来 / title with the boss",
            $"进场后 / after entering {after:0.00} 秒 / s（上限 / limit {TitleWithin:0}），Boss {(visible ? "已现身 / visible" : "没现身 / not visible")}");
        yield return Shots.Capture(shot + "-2-title.jpg", row.Shots);
        GodhomePlugin.Log.LogInfo($"[Godhome]   名字弹出时的画面 / view at the title: {ViewInfo.Darkness()}");
        // 第二阶段才调高音量的循环声，开场时就要以零音量放着（失缚怨魂的地鸣）。
        string loops = string.Join("、", UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)
            .Where(a => a.isPlaying && a.loop && a.gameObject.scene.name == row.Boss.Scene)
            .Select(a => $"{SceneTools.PathOf(a.transform)} {a.volume:0.##}"));
        GodhomePlugin.Log.LogInfo($"[Godhome]   名字弹出时放着的循环声 / loops playing at the title: {(loops.Length > 0 ? loops : "无 / none")}");
    }
}
