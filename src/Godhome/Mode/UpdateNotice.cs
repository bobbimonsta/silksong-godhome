using System;
using System.Collections;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Godhome;

/// <summary>
/// [Godhome] 新版本提示：每次开游戏在后台问一次 GitHub 最新的正式版，比装着的新就在主菜单左下角、游戏版本号的下面加一行字。
/// 字是照游戏的版本号复制的（同一套字体、颜色、跟着主菜单一起淡入淡出），没有弹窗、按钮。
/// 连不上、超时、答复看不懂：什么都不显示，只在日志里记一行。General.CheckForUpdates 关掉就完全不联网。
/// 请求里只有模组的名字（GitHub 要求写 User-Agent），不带版本、存档、玩家的任何信息。
/// </summary>
internal static class UpdateNotice
{
    private const string ObjectName = "Godhome Update Notice";
    private const int TimeoutSeconds = 10;

    // [es] El fork en español mira sus propias versiones: instalar la del original quitaría la traducción.
    // 不写成 const：测试时换成连不上的地址，看离线时是不是安静。
    private static string apiUrl = "https://api.github.com/repos/bobbimonsta/silksong-godhome/releases/latest";
    private static string pageUrl = "https://github.com/bobbimonsta/silksong-godhome/releases/latest";

    /// <summary>GitHub 上比装着的新的那个版本（没有、没查到 = null）。</summary>
    internal static Version? Newer { get; private set; }

    internal static void Install(MonoBehaviour host)
    {
        if (GodhomeConfig.CheckForUpdates.Value)
        {
            host.StartCoroutine(Check());
        }
    }

    private static IEnumerator Check()
    {
        // 等别的插件都加载完再联网，不占启动的时间。
        yield return null;
        // 先问 API；同一个出口的人太多时它会拒绝（每小时 60 次），那就看网页版“最新发布”跳去哪个版本。
        Version? latest = null;
        string error = "";
        using (UnityWebRequest req = Request(apiUrl))
        {
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
            {
                latest = FromApi(req.downloadHandler.text);
            }
            error = req.error ?? "";
        }
        if (latest == null)
        {
            using UnityWebRequest req = Request(pageUrl);
            req.redirectLimit = 0;
            yield return req.SendWebRequest();
            latest = FromTagUrl(req.GetResponseHeader("Location"));
            error += " | " + (req.error ?? "");
        }
        if (latest == null)
        {
            GodhomePlugin.Log.LogInfo($"[Godhome] 没查到最新版本，不提示 / could not look up the latest release: {error}");
            yield break;
        }
        Version? mine = Parse(GodhomePlugin.Version);
        bool newer = mine != null && latest > mine;
        GodhomePlugin.Log.LogInfo($"[Godhome] 最新发布 / latest release {latest}，装着 / installed {GodhomePlugin.Version}{(newer ? "，主菜单上提示 / shown on the main menu" : "")}");
        if (!newer)
        {
            yield break;
        }
        Newer = latest;
        // 从存档退回标题画面，主菜单是新建的，要重新加上。
        SceneEvents.Loaded += (scene, _) =>
        {
            if (scene.name == "Menu_Title")
            {
                Show();
            }
        };
        Show();
    }

    private static UnityWebRequest Request(string url)
    {
        UnityWebRequest req = UnityWebRequest.Get(url);
        req.timeout = TimeoutSeconds;
        req.SetRequestHeader("User-Agent", "silksong-godhome-mod");
        return req;
    }

    /// <summary>API 答复里的 tag_name。答复不是要的样子返回 null。</summary>
    internal static Version? FromApi(string json)
    {
        try
        {
            return Parse((string?)JObject.Parse(json)["tag_name"]);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>…/releases/tag/v1.2.3 → 1.2.3。</summary>
    internal static Version? FromTagUrl(string? url)
    {
        const string mark = "/releases/tag/";
        int i = url?.IndexOf(mark, StringComparison.Ordinal) ?? -1;
        return i < 0 ? null : Parse(url!.Substring(i + mark.Length));
    }

    /// <summary>v1.2.3、1.2.3+abc、1.2.3-beta → 1.2.3（三段，缺的补 0，免得 0.26 和 0.26.0 比出大小）。</summary>
    internal static Version? Parse(string? s)
    {
        string core = (s ?? "").Trim().TrimStart('v', 'V').Split('+', '-')[0];
        return Version.TryParse(core, out Version? v) ? new Version(v.Major, v.Minor, Math.Max(0, v.Build)) : null;
    }

    /// <summary>
    /// 游戏的版本号在哪（主菜单左下角），就在哪加上这两行；已经有了不再加。
    /// 游戏更新以后找不到版本号时不显示，不影响别的（所以不用补丁挂：补丁打不上整个插件都不加载）。
    /// </summary>
    private static void Show()
    {
        try
        {
            foreach (SetVersionNumber number in Object.FindObjectsByType<SetVersionNumber>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Transform place = number.transform.parent;
                if (place == null || place.Find(ObjectName) != null)
                {
                    continue;
                }
                GameObject go = Object.Instantiate(number.gameObject, place, false);
                go.name = ObjectName;
                Object.DestroyImmediate(go.GetComponent<SetVersionNumber>());
                go.AddComponent<UpdateNoticeText>().PlaceBelow((RectTransform)number.transform);
            }
        }
        catch (Exception e)
        {
            GodhomePlugin.Log.LogWarning($"[Godhome] 新版本提示放不上主菜单 / could not show the update notice: {e.Message}");
        }
    }
}

/// <summary>
/// [Godhome] 主菜单上的新版本提示那两行字（装着的版本、GitHub 上的新版本），在游戏版本号下面。
/// 每次主菜单露出来都重写一遍：在选项里换了语言回来，字也跟着换。
/// </summary>
internal sealed class UpdateNoticeText : MonoBehaviour
{
    /// <summary>离游戏版本号多远（主菜单的画布高 1080，版本号的字号 30）。</summary>
    private const float Below = 50f;

    private void OnEnable()
    {
        Text text = GetComponent<Text>();
        if (text != null && UpdateNotice.Newer != null)
        {
            text.text = L.F("UPDATE_NOTICE", GodhomePlugin.Version, UpdateNotice.Newer.ToString(3));
        }
    }

    internal void PlaceBelow(RectTransform number)
        => ((RectTransform)transform).anchoredPosition = number.anchoredPosition + new Vector2(0f, -Below);
}
