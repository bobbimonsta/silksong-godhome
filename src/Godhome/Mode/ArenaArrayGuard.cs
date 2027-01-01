// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;

namespace Godhome;

/// <summary>
/// [Godhome] 从列表里随机抽一个之前先看列表是不是空的（bosses.json 的 arena.patch，type = arrayGuard，见 docs/arena.md；issue #35）。
///
/// 失格大厨二阶段遁地前，把横向距离合适的锅放进 Cauldron Array 再抽一口（Control 的 Check L / M / R → Pick Point）。
/// 三口锅都不合适时列表是空的，原版的 ArrayGetRandom 会抛越界异常：
/// - Pick Point 后面“没有锅就 CANCEL 回 Idle”的检查没执行到，下一帧照样往下走，朝初始目标 x = 0 飞出场地；
/// - 异常跳过了 FsmExecutionStack.PopFsm，大厨的 FSM 一直留在栈顶。之后打中他时，“挨打”的切换推迟一帧（Fsm.DoTransition 看 SentByFsm），
///   同一帧到的 STUN 因为 IsSwitchingState 被丢掉，眩晕不生效。
/// 这个动作插在抽签前面：空的就直接发原版准备好的那个事件，不去抽。
/// </summary>
internal sealed class ArenaArrayGuard : FsmStateAction
{
    private readonly ArrayGetRandom draw;
    private readonly FsmEvent empty;

    internal ArenaArrayGuard(ArrayGetRandom draw, FsmEvent empty)
    {
        this.draw = draw;
        this.empty = empty;
    }

    public override void OnEnter()
    {
        // 每次现取：ArrayResize 之后 Length 才是这一次的。
        if (draw.array == null || draw.array.Length == 0)
        {
            GodhomePlugin.Log.LogInfo($"[Godhome] {Fsm?.GameObjectName}::{Fsm?.Name} [{State?.Name}] 没有可抽的，改走 / nothing to draw, sending {empty.Name}");
            Fsm?.Event(empty);
        }
        Finish();
    }
}
