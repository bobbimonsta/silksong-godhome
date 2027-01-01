// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GlobalEnums;
using HarmonyLib;
using UnityEngine;

namespace Godhome;

/// <summary>
/// 调试：万神殿休息点的蓝茧、休息屋的长椅、碎片计数器（PR #26）。
/// 测试存档没有束缚记录，平时休息点里不会有蓝茧；万神殿自检的第一个休息点按 16 个束缚算（5 只蓝虫），真的挥针去打。
/// </summary>
internal sealed partial class DebugTools
{
    private const int CocoonTestMarks = 16;
    private static readonly System.Reflection.MethodInfo NailAttack = AccessTools.Method(typeof(HeroController), "Attack", new[] { typeof(AttackDirection) });

    /// <summary>这一次自检打过蓝茧了：只在第一个休息点测，后面的休息点照存档记录来。</summary>
    private bool cocoonTested;

    /// <summary>休息点按几个束缚算蓝茧、拆不拆温泉左端的墙（PantheonLifeblood.RestMarks）；null = 照存档记录。只在万神殿自检跑着、还没测过时才答。</summary>
    internal int? CocoonMarks => SelfTestPrivileged && !cocoonTested ? CocoonTestMarks : null;

    /// <summary>
    /// 在目标旁边找一个能挥到它的地方：先右后左。站的地方不能在地形里，和目标之间也不能隔着地形——
    /// 站进墙里会被挤出地图（第五十一轮第一次测：温泉左端的墙没拆，茧被封在里面）。脚的高度让腰和目标齐平，地面更高时踩在地上。
    /// </summary>
    private static bool Beside(Bounds target, Transform body, float gap, out float x, out float feet, out bool faceRight)
    {
        const int terrain = 1 << (int)PhysLayers.TERRAIN;
        bool Solid(Collider2D c) => !c.isTrigger && !c.transform.IsChildOf(body);
        foreach (bool right in new[] { true, false })
        {
            faceRight = !right;
            x = right ? target.max.x + gap : target.min.x - gap;
            feet = target.center.y - 1f;
            var middle = new Vector2(x, target.center.y + 0.2f);
            // 脚下到腰之间有地面就踩在上面。
            foreach (RaycastHit2D h in Physics2D.RaycastAll(middle, Vector2.down, 1.2f, terrain))
            {
                if (Solid(h.collider))
                {
                    feet = Mathf.Max(feet, h.point.y);
                }
            }
            if (!Physics2D.OverlapBoxAll(new Vector2(x, feet + 1.15f), new Vector2(0.6f, 2f), 0f, terrain).Any(Solid)
                && !Physics2D.LinecastAll(target.center, new Vector2(x, feet + 1.15f), terrain).Any(h => Solid(h.collider)))
            {
                return true;
            }
        }
        x = feet = 0f;
        faceRight = true;
        return false;
    }

    /// <summary>
    /// 打一次休息点的蓝茧：站到茧旁边（Beside）挥针，要一针就破；放出来的蓝虫一只只追着打，全打到以后蓝血照数加上。
    /// 温泉用前作自己的茧（HealthCocoon），没有前作时的休息屋用蓝果（PantheonLifeblood）。
    /// </summary>
    private IEnumerator CocoonTest(string shot, List<string> shots)
    {
        cocoonTested = true;
        GameManager gm = GameManager.instance;
        PlayerData pd = PlayerData.instance;
        HeroController hc = HeroController.instance;
        string room = gm.GetSceneNameString();
        bool spa = room == Hk1Lobby.Spa;
        HealthCocoon? cocoon = null;
        BoxCollider2D? box = null;
        bool Find()
        {
            if (spa)
            {
                cocoon = UnityEngine.Object.FindObjectsByType<HealthCocoon>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                    .FirstOrDefault(c => c.enabled && c.gameObject.scene.name == room);
                box = cocoon != null ? cocoon.GetComponents<BoxCollider2D>().FirstOrDefault(b => b.enabled && b.isTrigger) : null;
                return box != null && cocoon!.GetComponentsInChildren<SpaLifeseed>(true).Length > 0;
            }
            box = UnityEngine.Object.FindObjectsByType<PantheonLifeblood>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(l => l.gameObject.scene.name == room).Select(l => l.GetComponent<BoxCollider2D>()).FirstOrDefault(b => b != null && b.enabled);
            return box != null;
        }
        yield return WaitFor(Find, 12f);
        Check($"休息点有蓝茧 / cocoon at the rest stop {room}", box != null, box != null ? $"{FsmDump.PathOf(box.transform)}，框 / box {box.bounds.min}~{box.bounds.max}" : "没找到 / not found");
        if (box == null)
        {
            yield break;
        }
        Transform body = box.transform;
        Bounds shell = box.bounds;
        string solid = string.Join("；", body.GetComponents<BoxCollider2D>().Where(b => !b.isTrigger).Select(b => $"{b.bounds.min}~{b.bounds.max}"));
        bool Broken() => box == null || !box.enabled || !box.gameObject.activeInHierarchy;
        int Blue() => pd.healthBlue + gm.QueuedBlueHealth;
        int blueBefore = Blue();
        Collider2D? heroBox = hc.GetComponent<Collider2D>();
        float homeX = hc.transform.position.x, homeFloor = heroBox != null ? heroBox.bounds.min.y : hc.transform.position.y - 1f;

        if (!Beside(shell, body, 1f, out float x, out float feet, out bool faceRight))
        {
            Check("茧旁边站得下人 / room to stand by the cocoon", false, $"触发框 / trigger {shell.min}~{shell.max}，实体框 / solid {solid}");
            yield break;
        }
        int swings = 0;
        while (swings < 4 && !Broken())
        {
            Sanctum.StandAt(hc, x, feet);
            if (faceRight)
            {
                hc.FaceRight();
            }
            else
            {
                hc.FaceLeft();
            }
            if (swings == 0)
            {
                yield return Shots.Capture(shot + "-0-cocoon.jpg", shots);
                Sanctum.StandAt(hc, x, feet);
            }
            yield return Wait(0.05f);
            swings++;
            NailAttack.Invoke(hc, new object[] { AttackDirection.normal });
            yield return Wait(0.5f);
        }        Check("一针打破蓝茧 / one swing breaks the cocoon", Broken() && swings == 1,
            $"挥了 / swings {swings}，破了 / broken {Broken()}，站在 / standing at ({x:0.0}, {feet:0.0}) 朝{(faceRight ? "右 / right" : "左 / left")}，挥完在 / now at {hc.transform.position}，触发框 / trigger {shell.min}~{shell.max}，实体框 / solid {solid}");
        yield return Shots.Capture(shot + "-0-cocoon-broken.jpg", shots);

        // 蓝虫：飞的（HealthFlyer）、爬的（ScuttlerControl）都有 alive 字段。追到旁边挥针，直到一只不剩。
        List<Component> Seeds() => UnityEngine.Object.FindObjectsByType<HealthFlyer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Cast<Component>()
            .Concat(UnityEngine.Object.FindObjectsByType<ScuttlerControl>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            .Where(s => s.gameObject.scene.name == room && Traverse.Create(s).Field("alive").GetValue<bool>()).ToList();
        yield return Wait(0.4f);
        int born = Seeds().Count;
        int seedSwings = 0;
        float until = Time.unscaledTime + 30f;
        while (Time.unscaledTime < until && Allowed() && ModeController.Instance?.State == LoomState.Rest)
        {
            Component? seed = Seeds().OrderBy(s => Vector2.Distance(s.transform.position, hc.transform.position)).FirstOrDefault();
            if (seed == null)
            {
                break;
            }
            // 虫在飞、在爬：这一刻两边都站不下就等它挪开。
            if (!Beside(new Bounds(seed.transform.position, Vector3.one * 0.6f), seed.transform, 1f, out float sx, out float sfeet, out bool sright))
            {
                yield return Wait(0.2f);
                continue;
            }
            Sanctum.StandAt(hc, sx, sfeet);
            if (sright)
            {
                hc.FaceRight();
            }
            else
            {
                hc.FaceLeft();
            }
            yield return null;
            seedSwings++;
            NailAttack.Invoke(hc, new object[] { AttackDirection.normal });
            yield return Wait(0.42f);
        }
        int left = Seeds().Count;
        // 打到以后 1.2 秒才加蓝血，HUD 再一格一格入账。
        yield return WaitFor(() => Blue() >= blueBefore + born, 6f);
        Check("蓝虫都能打到，蓝血照数加上 / every lifeseed hit, blue health added", born == PantheonLifeblood.SeedsFor(CocoonTestMarks) && left == 0 && Blue() == blueBefore + born,
            $"放出 / released {born}，剩 / left {left}，挥了 / swings {seedSwings}，蓝血 / blue {blueBefore}→{Blue()}");
        yield return Shots.Capture(shot + "-0-cocoon-done.jpg", shots);

        // 回到测试前站的地方，后面的检查接着做。
        Sanctum.StandAt(hc, homeX, homeFloor);
        yield return Wait(0.6f);
    }

    /// <summary>
    /// 碎片计数器（PR #26）：补给按差额滚一次；滚到一半开背包会把它停掉、数字留在旧值，再补时已经是满的，不能又滚一遍。
    /// 只用短等待（资源自检整个包在 Beating 里）。
    /// </summary>
    private IEnumerator ShardCounterTest(PlayerData pd)
    {
        List<CurrencyCounter> counters = UnityEngine.Object.FindObjectsByType<CurrencyCounter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Where(c => c.isActiveAndEnabled && Traverse.Create(c).Field("currencyType").GetValue<CurrencyType>() == CurrencyType.Shard).ToList();
        ResCheck("找到碎片计数器 / shard counter found", counters.Count > 0, counters.Count.ToString());
        if (counters.Count == 0)
        {
            yield break;
        }
        // 开背包时游戏走的就是这个方法（CurrencyCounterBase.OnGamePauseChanged）。
        var close = AccessTools.Method(typeof(CurrencyCounterBase), "OnLevelLoaded");
        void Reset()
        {
            foreach (CurrencyCounter c in counters)
            {
                close.Invoke(c, null);
            }
        }
        string Rolling() => string.Join(",", counters.Select(c => Traverse.Create(c).Field("addCounter").GetValue<int>()));
        const int before = 17;
        const int gap = GodhomeResources.FullShards - before;
        Reset();
        pd.ShellShards = before;
        GodhomeResources.RefillShards(pd);
        yield return Frames(3);
        ResCheck("碎片按差额滚一次 / the counter rolls the real difference", pd.ShellShards == GodhomeResources.FullShards && counters.All(c => Traverse.Create(c).Field("addCounter").GetValue<int>() == gap),
            $"要滚 / want {gap}，在滚 / rolling {Rolling()}");
        Reset();
        GodhomeResources.RefillShards(pd);
        yield return Frames(3);
        ResCheck("开过背包、已经满 800，不再滚 / no second roll after the inventory", pd.ShellShards == GodhomeResources.FullShards && counters.All(c => Traverse.Create(c).Field("addCounter").GetValue<int>() == 0),
            $"在滚 / rolling {Rolling()}");
    }
}
