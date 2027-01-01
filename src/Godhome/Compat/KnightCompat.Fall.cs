// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

using System.Linq;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Godhome;

internal static partial class KnightCompat
{
    // 失心蕾丝的重战下落（见 LostLaceIntro）。原版藏起主角，让一张大黄蜂的替身跟着往下掉。
    // 玩小骑士时改画它自己，用前作原有的 Fall；落地动作原版的 Land 已经会播。
    internal static void FixFall(FsmState fall, FsmGameObject? standIn)
    {
        if (!Installed || standIn == null || fall.Actions.Any(a => a is KnightFall))
        {
            return;
        }
        var timeout = fall.Actions.OfType<Wait>().FirstOrDefault(a => a.Enabled && a.finishEvent?.Name == "LAND");
        fall.Actions = new FsmStateAction[] { new KnightFall { StandIn = standIn, Timeout = timeout } }.Concat(fall.Actions).ToArray();
    }

    private sealed class KnightFall : FsmStateAction
    {
        public FsmGameObject StandIn = null!;
        public Wait? Timeout;

        public override void OnEnter()
        {
            // 对不上时什么都不动，照原版画替身。
            if (ActiveHero is { } knight && StandIn.Value is { } standIn && standIn != null
                && standIn.TryGetComponent(out MeshRenderer hornet)
                && knight.TryGetComponent(out MeshRenderer body)
                && knight.TryGetComponent(out tk2dSpriteAnimator animator) && animator.GetClipByName("Fall") != null)
            {
                hornet.enabled = false;
                body.enabled = true;
                animator.Play("Fall");
                // 大黄蜂约 1.8 秒着地，小骑士慢一点，要约 2.4 秒。原版 2 秒的兜底会让它在半空就落地。
                if (Timeout != null)
                {
                    Timeout.time = 3f;
                }
            }
            Finish();
        }
    }
}
