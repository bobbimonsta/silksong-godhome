// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace Godhome;

/// <summary>
/// [Godhome] 场景加载、卸载、切换的通知（0.26.2，issue #27）。模组里要听加载、卸载的都接这里，不直接接 SceneManager。
///
/// Unity 把 SceneManager.sceneLoaded 当一整条委托调用：排在前面的模组在里面抛了异常，后面的就都收不到。
/// 一进前作神居就容易这样：前作的几个 tk2d 图集和丝之歌的重名，按名字建表的模组会在这里出错。后果有两种：
/// - 我们收不到：门、雕像、出口没人接管，门一直震动、空白处能交谈、手办屋还是前作的 Boss；
/// - 游戏自己的脚本收不到（PlayMaker 的 LEVEL LOADED）：例如从回忆里的场地死回来，画面一直是黑的。
///
/// 做法：
/// - 在神居存档里，由我们把通知一个一个发给每个听众，顺序不变，谁抛异常就只跳过谁，并记下是谁；
/// - 普通存档照旧由 Unity 发，什么都不改。只是这一次没通知到我们时，当场给自己补上（回标题画面时要收尾）。
/// </summary>
internal static class SceneEvents
{
    internal static event Action<Scene, LoadSceneMode>? Loaded;
    internal static event Action<Scene>? Unloaded;

    /// <summary>正在发的这一次通知到过我们了。</summary>
    private static bool loadedSeen, unloadedSeen;
    private static readonly HashSet<string> reported = new(StringComparer.Ordinal);

    private static AccessTools.FieldRef<UnityAction<Scene, LoadSceneMode>?> loadedList = null!;
    private static AccessTools.FieldRef<UnityAction<Scene>?> unloadedList = null!;
    private static AccessTools.FieldRef<UnityAction<Scene, Scene>?> changedList = null!;

    internal static void Install(Harmony harmony)
    {
        SceneManager.sceneLoaded += OnLoaded;
        SceneManager.sceneUnloaded += OnUnloaded;
        try
        {
            loadedList = Listeners<UnityAction<Scene, LoadSceneMode>?>("sceneLoaded");
            unloadedList = Listeners<UnityAction<Scene>?>("sceneUnloaded");
            changedList = Listeners<UnityAction<Scene, Scene>?>("activeSceneChanged");
            Guard(harmony, "Internal_SceneLoaded", nameof(BeforeLoaded), nameof(AfterLoaded));
            Guard(harmony, "Internal_SceneUnloaded", nameof(BeforeUnloaded), nameof(AfterUnloaded));
            Guard(harmony, "Internal_ActiveSceneChanged", nameof(BeforeChanged), null);
        }
        catch (Exception e)
        {
            // Unity 换了内部写法：不影响平时，只是别的模组出错时没有（或只有一部分）这道保护。
            GodhomePlugin.Log.LogWarning($"[Godhome] 场景通知的保护装不上，照旧只听 Unity 的 / could not guard the scene notifications: {e.Message}");
        }
    }

    private static AccessTools.FieldRef<T> Listeners<T>(string name) =>
        AccessTools.StaticFieldRefAccess<T>(AccessTools.Field(typeof(SceneManager), name) ?? throw new MissingFieldException(nameof(SceneManager), name));

    private static void Guard(Harmony harmony, string method, string before, string? after) =>
        harmony.Patch(AccessTools.Method(typeof(SceneManager), method) ?? throw new MissingMethodException(nameof(SceneManager), method),
            prefix: new HarmonyMethod(typeof(SceneEvents), before), finalizer: after == null ? null : new HarmonyMethod(typeof(SceneEvents), after));

    private static bool InGodhome()
    {
        GameManager gm = GameManager.UnsafeInstance;
        return gm != null && GodhomeSave.IsGodhome(gm);
    }

    private static void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        loadedSeen = true;
        Loaded?.Invoke(scene, mode);
    }

    private static void OnUnloaded(Scene scene)
    {
        unloadedSeen = true;
        Unloaded?.Invoke(scene);
    }

    /// <summary>一个一个发。返回 false：Unity 原来那一整条不再调用。</summary>
    private static bool Deliver<T>(T? all, string what, Scene scene, Action<T> call) where T : Delegate
    {
        foreach (Delegate one in all?.GetInvocationList() ?? Array.Empty<Delegate>())
        {
            try
            {
                call((T)one);
            }
            catch (Exception e)
            {
                // 照 Unity 原来的样子报出来，再写进我们的日志（BepInEx 默认不记 Unity 的异常）。
                Debug.LogException(e);
                Report(what, scene, $"{one.Method.DeclaringType?.Assembly.GetName().Name}: {one.Method.DeclaringType?.FullName}.{one.Method.Name}", e);
            }
        }
        return false;
    }

    // __state：外面那一次的标记。通知里又同步引出一次通知时，里面的不能盖掉外面的。
    private static bool BeforeLoaded(Scene __0, LoadSceneMode __1, out bool __state)
    {
        __state = loadedSeen;
        loadedSeen = false;
        return !InGodhome() || Deliver(loadedList(), "加载 / loaded", __0, one => one(__0, __1));
    }

    private static void AfterLoaded(Scene __0, LoadSceneMode __1, bool __state, Exception? __exception)
    {
        bool missed = !loadedSeen;
        loadedSeen = __state;
        if (missed)
        {
            Report("加载 / loaded", __0, null, __exception);
            Loaded?.Invoke(__0, __1);
        }
    }

    private static bool BeforeUnloaded(Scene __0, out bool __state)
    {
        __state = unloadedSeen;
        unloadedSeen = false;
        return !InGodhome() || Deliver(unloadedList(), "卸载 / unloaded", __0, one => one(__0));
    }

    private static void AfterUnloaded(Scene __0, bool __state, Exception? __exception)
    {
        bool missed = !unloadedSeen;
        unloadedSeen = __state;
        if (missed)
        {
            Report("卸载 / unloaded", __0, null, __exception);
            Unloaded?.Invoke(__0);
        }
    }

    private static bool BeforeChanged(Scene __0, Scene __1) =>
        !InGodhome() || Deliver(changedList(), "切换 / changed", __1, one => one(__0, __1));

    /// <summary>
    /// 记下出错的听众（who）；who 是 null：不在神居存档里，Unity 发的那一次没到我们这里。同一个地方出的错，完整的异常只写一次。
    /// </summary>
    private static void Report(string what, Scene scene, string? who, Exception? e)
    {
        string text = who != null
            ? $"有一个听众出错，已跳过它，其余照常 / a listener failed and was skipped, the others still ran（{who}，{e?.GetType().Name}）"
            : $"通知没传到我们这里，已补上 / this notification never reached us, handled it anyway（{e?.GetType().Name ?? "没有异常 / no exception"}）";
        bool first = reported.Add(what + who + e?.GetType().Name);
        GodhomePlugin.Log.LogWarning($"[Godhome] 场景{what} {scene.name}：{text}{(first && e != null ? "\n" + e : "")}");
    }
}
