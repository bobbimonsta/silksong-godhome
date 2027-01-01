// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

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

    }
}
