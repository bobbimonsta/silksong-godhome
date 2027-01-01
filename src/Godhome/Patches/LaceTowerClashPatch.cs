// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

using HarmonyLib;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Godhome;

/// <summary>
/// 高塔蕾丝（lace_2）受过伤以后，平地连斩也能拼刀（0.28.1，B 站评论）。
/// DamageHero.preventClashTink 在 Boss 受伤时设成真（这一刀不再能拼），只在 OnEnable 里清。初见和失落的蕾丝出刀时把刀的物体关了再开，
/// 每一刀都清掉；高塔这场的 Combo Slash 1 一直开着，出刀只开关碰撞体（SetPolygonCollider），所以打中她一次以后整场都拼不上。
/// 这里在它的碰撞体打开时清一次，和另外两场一样。出刀以后才打中她的，那一刀照旧不能拼。
/// </summary>
[HarmonyPatch(typeof(SetPolygonCollider), nameof(SetPolygonCollider.OnEnter))]
internal static class LaceTowerClashPatch
{
    private static readonly System.Reflection.FieldInfo? Prevent = AccessTools.Field(typeof(DamageHero), "preventClashTink");

    private static void Postfix(SetPolygonCollider __instance)
    {
        if (Prevent == null || __instance.gameObject == null || !__instance.active.Value || ModeController.Instance?.CurrentBoss?.Id != "lace_2")
        {
            return;
        }
        GameObject blade = __instance.Fsm.GetOwnerDefaultTarget(__instance.gameObject);
        if (blade != null && blade.name == "Combo Slash 1" && blade.TryGetComponent(out DamageHero damage))
        {
            Prevent.SetValue(damage, false);
        }
    }
}
