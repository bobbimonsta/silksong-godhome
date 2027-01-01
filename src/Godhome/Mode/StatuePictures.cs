// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Godhome;

/// <summary>
/// [Godhome] 画好的石像（0.26.1）：插件目录 statues\ 里一尊一张 PNG，照前作手办屋的画法逐张重画，姿势、轮廓、大小和丝之歌的原画一样。
/// data\statues.json 记着哪张画（键和 Sanctum.ArtCandidates 的一样）用哪个文件、每单位多少像素、轴心在哪。
/// 0.26.0 是在游戏里按线条现画，线条多的 Boss 会糊成一团（玩家反馈）。表里没有的、文件坏了的，照旧由 StatueCarver 现雕。
///
/// PNG 只有灰度和透明度，灰度就是前作神居那种受光材质要的亮度；圣所的材质不受光，读进来时提亮。
/// </summary>
internal static class StatuePictures
{
    private sealed class Entry
    {
        internal string File = "";
        internal float Ppu;
        internal Vector2 Pivot;
    }

    private static readonly Dictionary<string, Entry> index = new(StringComparer.Ordinal);
    private static string folder = "";

    internal static void Load(string pluginDir)
    {
        index.Clear();
        folder = Path.Combine(pluginDir, "statues");
        try
        {
            JObject root = JObject.Parse(File.ReadAllText(Path.Combine(pluginDir, "data", "statues.json"), Encoding.UTF8));
            foreach (JProperty p in root.Properties())
            {
                var e = new Entry
                {
                    File = Path.GetFileName((string?)p.Value["file"] ?? ""),
                    Ppu = (float?)p.Value["ppu"] ?? 0f,
                    Pivot = new Vector2((float?)p.Value["pivot"]?[0] ?? 0.5f, (float?)p.Value["pivot"]?[1] ?? 0.5f),
                };
                if (e.File.Length > 0 && e.Ppu > 0f)
                {
                    index[p.Name] = e;
                }
            }
        }
        catch (Exception e)
        {
            GodhomePlugin.Log.LogError($"[Godhome] 读 statues.json 失败，石像改为现雕 / failed to read statues.json, statues will be carved: {e.Message}");
        }
    }

    internal static bool Has(string key) => index.ContainsKey(key);

    /// <summary>读这些石像的文件（只碰字节，在后台线程调）。读不到的不在结果里。</summary>
    internal static List<(string Key, byte[] Png)> Read(IEnumerable<string> keys)
    {
        var result = new List<(string, byte[])>();
        foreach (string key in keys)
        {
            try
            {
                result.Add((key, File.ReadAllBytes(Path.Combine(folder, index[key].File))));
            }
            catch (Exception e)
            {
                GodhomePlugin.Log.LogWarning($"[Godhome] 石像的图读不到，改为现雕 / statue picture missing, carving it instead: {key}: {e.Message}");
            }
        }
        return result;
    }

    /// <summary>PNG → 像素和摆放参数（主线程）。lit：材质受光（前作神居）。</summary>
    internal static StatuePixels Decode(string key, byte[] png, bool lit)
    {
        Entry entry = index[key];
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!ImageConversion.LoadImage(tex, png, false))
            {
                throw new InvalidDataException("not a PNG");
            }
            byte[] tone = lit ? Lit : Unlit;
            Color32[] px = tex.GetPixels32();
            var rgba = new byte[px.Length * 4];
            for (int i = 0, o = 0; i < px.Length; i++, o += 4)
            {
                int v = tone[px[i].r];
                // 石头略微偏暖，和前作原图一样。
                rgba[o] = (byte)v;
                rgba[o + 1] = (byte)(v * 237 / 256);
                rgba[o + 2] = (byte)(v * 234 / 256);
                rgba[o + 3] = px[i].a;
            }
            return new StatuePixels(tex.width, tex.height, entry.Pivot.x, entry.Pivot.y, entry.Ppu, rgba);
        }
        finally
        {
            Object.Destroy(tex);
        }
    }

    private static readonly byte[] Lit = Tones(1f, 0f);
    private static readonly byte[] Unlit = Tones(2.1f, 0.018f);

    private static byte[] Tones(float gain, float add)
    {
        var t = new byte[256];
        for (int i = 0; i < 256; i++)
        {
            t[i] = (byte)(Mathf.Min(i / 255f * gain + add, 0.88f) * 255f);
        }
        return t;
    }
}