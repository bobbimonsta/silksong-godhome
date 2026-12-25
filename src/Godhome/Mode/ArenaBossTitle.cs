using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Godhome;

/// <summary>
/// [Godhome] Boss 现身的同时弹出名字（bosses.json 的 arena.patch，type = title，见 docs/arena.md；0.25.3）。
///
/// 就是游戏自己的 DisplayBossTitle，插在 Boss 显形的那个状态的最后面：同一帧里先由原来的动作打开画面，再弹名字。
/// 那个状态平时也会走到（失缚怨魂每次瞬移都经过 Tele In），所以每次加载只弹一次。
/// </summary>
internal sealed class ArenaBossTitle : DisplayBossTitle
{
    private readonly int fight = Arena.Serial;
    private bool shown;

    /// <summary>最近一次弹名字：哪一场、进场后多少秒、弹的时候 Boss 的画面开没开（自检用，见 DebugTools.Title.cs）。</summary>
    internal static (int Fight, float After, bool Visible) Last { get; private set; } = (-1, 0f, false);

    internal ArenaBossTitle(string key)
    {
        // 和场景里原来的动作写同一个全局变量，别的 FSM 要收起名字时找得到。
        areaTitleObject = FsmVariables.GlobalVariables.FindFsmGameObject("AreaTitle") ?? new FsmGameObject();
        displayRight = true;
        bossTitle = key;
    }

    public override void OnEnter()
    {
        if (shown || fight != Arena.Serial)
        {
            Finish();
            return;
        }
        shown = true;
        base.OnEnter();
        bool visible = Fsm?.GameObject is GameObject go && go.GetComponent<Renderer>() is Renderer r && r.enabled && go.activeInHierarchy;
        Last = (fight, Arena.SinceEntered, visible);
        GodhomePlugin.Log.LogInfo($"[Godhome] Boss 名字 / boss title {bossTitle.Value}：进场后 / {Arena.SinceEntered:0.00} s after entering，Boss {(visible ? "已现身 / visible" : "还没现身 / not visible yet")}");
    }
}
