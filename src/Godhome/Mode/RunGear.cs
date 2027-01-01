// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace Godhome;

/// <summary>
/// [Godhome] 万神殿连战里身上的配装：纹章和装着的工具（PlayerData 的 CurrentCrestID / PreviousCrestID / IsCurrentCrestTemp、
/// ToolEquips、ExtraToolEquips），还有能切换形态的工具（Voltvessels）现在是哪种形态。
///
/// 整串连战用开殿前的一份快照，每场之间把快照拷回实时数据（上一场改过的剧情标记、场景状态都撤掉）。以前配装也跟着拷回去：
/// 休息点长椅上换的纹章、工具只管紧接着的那一场，再下一场又变回开殿时的（Codex 审计 0.10.3 F03）。
/// 连战在快照核对后、原版发装备事件前放回当前配装，角色一直沿用实战的工具和纹章招式。
///
/// 只带这几个字段，不拿整份实时数据去盖快照：快照里照样只有开殿前的状态，战斗期间存档也只写它。
/// 连战结束回大厅时配装回到开殿前。工具的使用次数由 RunToolSupply 单独传到下一场。
/// </summary>
internal sealed class RunGear
{
    private string? crest;
    private string? prevCrest;
    private bool crestTemp;
    private ToolCrestsData? equips;
    private FloatingCrestSlotsData? extra;

    /// <summary>工具的形态：PlayerData 里的布尔字段名 → 值。它不在槽位数据里，只带槽位的话，长椅上切换的形态打一场就变回开殿时的。</summary>
    private Dictionary<string, bool> forms = new();

    private static readonly FieldInfo? FormField = AccessTools.Field(typeof(ToolItemToggleState), "statePdBool");

    /// <summary>记下身上的配装（拿的是对象本身：拷回快照时游戏数据里换成新对象，这几个旧对象不会被改）。</summary>
    internal static RunGear Take(PlayerData pd) => new()
    {
        crest = pd.CurrentCrestID,
        prevCrest = pd.PreviousCrestID,
        crestTemp = pd.IsCurrentCrestTemp,
        equips = pd.ToolEquips,
        extra = pd.ExtraToolEquips,
        forms = ReadForms(pd),
    };

    /// <summary>自检中需要对照换装前后的槽位，深拷贝以免被原地修改。</summary>
    internal static RunGear Copy(PlayerData pd) => new()
    {
        crest = pd.CurrentCrestID,
        prevCrest = pd.PreviousCrestID,
        crestTemp = pd.IsCurrentCrestTemp,
        equips = SaveGuard.Clone(pd.ToolEquips),
        extra = SaveGuard.Clone(pd.ExtraToolEquips),
        forms = ReadForms(pd),
    };

    private static Dictionary<string, bool> ReadForms(PlayerData pd)
    {
        var found = new Dictionary<string, bool>();
        foreach (ToolItem tool in ToolItemManager.GetAllTools())
        {
            if (tool is ToolItemToggleState && FormField?.GetValue(tool) is string { Length: > 0 } field)
            {
                found[field] = pd.GetBool(field);
            }
        }
        return found;
    }

    private bool FormsDiffer(PlayerData pd)
    {
        foreach (var entry in forms)
        {
            if (pd.GetBool(entry.Key) != entry.Value)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>和 pd 里现在的配装（刚拷回的快照）比：纹章、任何一个槽位或者工具形态不一样就是 true。比不出来（序列化出错）也当作不一样。</summary>
    internal bool Differs(PlayerData pd)
        => crest != pd.CurrentCrestID || prevCrest != pd.PreviousCrestID || crestTemp != pd.IsCurrentCrestTemp
            || FormsDiffer(pd) || !SaveGuard.SameJson(equips, pd.ToolEquips) || !SaveGuard.SameJson(extra, pd.ExtraToolEquips);

    /// <summary>放回原来的配装对象，游戏里别处可能还拿着它们。</summary>
    internal void PutBack(PlayerData pd)
    {
        pd.CurrentCrestID = crest;
        pd.PreviousCrestID = prevCrest;
        pd.IsCurrentCrestTemp = crestTemp;
        if (equips != null)
        {
            pd.ToolEquips = equips;
        }
        if (extra != null)
        {
            pd.ExtraToolEquips = extra;
        }
        foreach (var entry in forms)
        {
            pd.SetBool(entry.Key, entry.Value);
        }
    }

    /// <summary>
    /// 配装变了：工具缓存、工具栏、纹章招式都按现在的数据来。游戏在物品栏里换纹章、工具后也是发这个事件
    /// （ToolItemManager.SendEquippedChangedEvent；角色收到 TOOL EQUIPS CHANGED 会 ResetAllCrestState 换招式配置）。
    /// </summary>
    internal static void Refresh(string why)
    {
        try
        {
            ToolItemManager.SendEquippedChangedEvent(force: true);
            GodhomePlugin.Log.LogInfo($"[Godhome] 刷新配装 / loadout refreshed（{why}）");
        }
        catch (Exception e)
        {
            GodhomePlugin.Log.LogWarning($"[Godhome] 刷新配装出错 / refreshing the loadout failed（{why}）: {e.Message}");
        }
    }
}
