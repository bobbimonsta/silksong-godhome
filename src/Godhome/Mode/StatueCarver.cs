// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Godhome;

/// <summary>
/// [Godhome] 大厅里的石像。有画好的图（StatuePictures）就直接用；没有的才把 Boss 的图鉴立绘“雕”成石像。
///
/// 前作的神居雕像是每个 Boss 专门画的石雕精灵，丝之歌没有这套美术。所以用丝之歌自己的图鉴立绘在运行时雕：
/// - 读像素（主线程）：图集贴图不可读，先用 GPU 把整页拷进临时 RenderTexture，再只读回这张精灵占的那一块。
/// - 雕刻（后台线程）：按精灵自己的网格三角形把原画铺开（不管图集怎么打包、旋转都对），再画成前作那种石像（StatueStone）。
/// - 生成的像素和摆放参数写入本地缓存，回标题时只释放 Unity 贴图、精灵。
/// </summary>
internal static class StatueCarver
{
    /// <summary>石像实心部分的长边多少像素。高光带是按轮廓算出来的，原画小也不糊；1440p 下最大的石像大约也就这么大。</summary>
    private const int StonePixels = 440;
    private const int Pad = 10;

    /// <summary>
    /// 前作神居（手办屋）用的石像：材质会受光（Sprites-Diffuse），像前作原图一样画得很暗，靠头顶的光柱和两盏点光照亮。
    /// 织忆圣所的材质不受光，画法一样，直接画成被灯照着的亮度。
    /// 一次进存档里不会变（回标题时缓存清掉）。
    /// </summary>
    private static bool Dark => Hk1Lobby.Active;

    /// <summary>
    /// 要雕的一张画：贴图上的一块（按网格三角形取，图集怎么打包、旋转都对）。
    /// 可以是图鉴立绘（Sprite），也可以是 tk2d 动作帧（Tk2dArt）。Pair = 雕成一前一后两尊（“双生”的形态）。
    /// </summary>
    internal sealed class Source
    {
        internal readonly string Key;
        internal readonly string Name;
        internal readonly Texture Texture;
        internal readonly Vector2[] Verts;
        internal readonly Vector2[] Uvs;
        internal readonly int[] Tris;
        internal readonly Bounds Bounds;
        internal readonly bool Premultiplied;
        internal bool Pair;

        internal Source(string key, string name, Texture texture, Vector2[] verts, Vector2[] uvs, int[] tris, Bounds bounds, bool premultiplied = false)
        {
            Key = key;
            Name = name;
            Texture = texture;
            Verts = verts;
            Uvs = uvs;
            Tris = tris;
            Bounds = bounds;
            Premultiplied = premultiplied;
        }

        internal static Source FromSprite(string key, Sprite s)
        {
            ushort[] t = s.triangles;
            var tris = new int[t.Length];
            for (int i = 0; i < t.Length; i++)
            {
                tris[i] = t[i];
            }
            return new Source(key, s.name, s.texture, s.vertices, s.uv, tris, s.bounds);
        }
    }

    private static readonly Dictionary<string, Sprite?> cache = new(StringComparer.Ordinal);
    private static readonly List<Texture2D> made = new();

    /// <summary>这次搭建雕了几尊、失败几尊、几轮、用时（日志、巡视用）。</summary>
    internal static string Note { get; private set; } = "";

    private static int sessOk, sessFailed, sessRounds, sessLoaded, sessPictures;
    private static float sessStart;

    /// <summary>这次搭建用的磁盘缓存目录（StatueDiskCache；定不下来是 null，这次不读不写磁盘，照样现雕）。</summary>
    private static string? diskDirectory;

    /// <summary>
    /// 雕法的编号，磁盘缓存按它分目录。**改了雕出来的样子（这个文件、StatueStone 的画法、Tk2dArt 取画的办法）就加 1**，不然玩家看到的还是旧石像；
    /// scripts\check-carve-revision.ps1 记着这几个文件的摘要，打包时对不上会停下来提醒。
    /// 0.25.3 及以前按插件 DLL 和游戏版本分：每次更新模组或游戏，第一次进手办屋都要把全部石像重雕一遍、卡十几秒（玩家反馈，0.25.4 改）。
    /// 2：照前作原图重新做的画法（纯黑的身体、宽笔触的高光带），以前是浮雕。
    /// 游戏更新也不重雕：键是 Boss 的画的名字，更新很少改旧 Boss 的画；真改了，这里加 1。
    /// </summary>
    private const int CarveRevision = 2;

    /// <summary>一次搭建开始雕（可能分几轮调 CarveAll）。</summary>
    internal static void BeginSession()
    {
        sessOk = sessFailed = sessRounds = sessLoaded = sessPictures = 0;
        sessStart = Time.realtimeSinceStartup;
        if (cacheDark != Dark)
        {
            ReleaseAll();
        }
        cacheDark = Dark;
        try
        {
            // 雕出来的像素取决于：雕法（CarveRevision）、色彩空间、哪种石头（cacheDark）。
            diskDirectory = StatueDiskCache.DirectoryFor(BepInEx.Paths.CachePath, CarveRevision, QualitySettings.activeColorSpace.ToString(), cacheDark);
        }
        catch (Exception e)
        {
            diskDirectory = null;
            StatueDiskCache.Warn(e);
        }
    }

    internal static void EndSession()
    {
        Note = $"石像 / statues: 画好的图 / pictures {sessPictures}，现雕 / carved {sessOk}，磁盘读取 / disk hits {sessLoaded}，失败 / failed {sessFailed}，{sessRounds} 轮 / round(s)，{Time.realtimeSinceStartup - sessStart:0.00}s，缓存共 / cached {cache.Count}";
        GodhomePlugin.Log.LogInfo($"[Godhome] {Note}");
        if (sessOk + sessLoaded == 0 && diskDirectory is string dir)
        {
            // 全都有画好的图：以前雕好、存在磁盘上的用不着了。
            Task.Run(() => StatueDiskCache.CleanUnused(dir));
        }
    }

    internal static int Count => made.Count;

    /// <summary>缓存里的石像是哪种石头雕的（前作神居的暗石头 / 圣所的浅石头）。</summary>
    private static bool cacheDark;

    /// <summary>已经雕好的石像（没雕过或没雕成返回 null，不在这里同步雕）。石头换了（前作神居用不了、退回圣所）不算雕好。</summary>
    internal static Sprite? Get(string? key) => key != null && cacheDark == Dark && cache.TryGetValue(key, out Sprite? s) ? s : null;

    /// <summary>
    /// 用画好的图（StatuePictures）。读文件在后台线程，解码、建贴图在主线程：人能走动时（loaded 不是 null）一帧一张，黑幕下一帧最多 30 毫秒。
    /// 每有一张调一次 loaded。读不到、解不开的不算错，调用方接着现雕。
    /// </summary>
    internal static IEnumerator LoadPictures(string[] keys, Func<bool> alive, Action<string>? loaded)
    {
        if (keys.Length == 0)
        {
            yield break;
        }
        var read = Task.Run(() => StatuePictures.Read(keys));
        while (!read.IsCompleted)
        {
            yield return null;
        }
        float frameStart = Time.realtimeSinceStartup;
        foreach ((string key, byte[] png) in read.Result)
        {
            if (!alive())
            {
                yield break;
            }
            try
            {
                if (Get(key) == null)
                {
                    cache[key] = CreateSprite(key, StatuePictures.Decode(key, png, cacheDark));
                    sessPictures++;
                }
                loaded?.Invoke(key);
            }
            catch (Exception e)
            {
                GodhomePlugin.Log.LogWarning($"[Godhome] 石像的图用不了 / statue picture failed: {key}: {e.Message}");
            }
            if (loaded != null || Time.realtimeSinceStartup - frameStart >= 0.03f)
            {
                yield return null;
                frameStart = Time.realtimeSinceStartup;
            }
        }
    }

    /// <summary>
    /// 从磁盘缓存读回这些键的石像（0.10.8，PR #2：雕一次要几秒，重启游戏以后不用重雕）。读文件、校验在后台线程
    /// （StatueDiskCache.Read，只碰字节），贴图和精灵在主线程建；一批 8 张，一帧里建贴图最多花 4 毫秒。
    /// 每读回一张调一次 restored（手办屋马上换上）。读不到、校验不过的不算错，调用方接着现雕。
    /// </summary>
    internal static IEnumerator Restore(string[] keys, Func<bool> alive, Action<string> restored)
    {
        string? dir = diskDirectory;
        if (keys.Length == 0 || dir == null)
        {
            yield break;
        }
        // 一屋有近五十种形态，分批读回以限制尚未上传到显卡的像素占用。
        const int batchSize = 8;
        for (int i = 0; i < keys.Length && alive(); i += batchSize)
        {
            var batch = new ArraySegment<string>(keys, i, Math.Min(batchSize, keys.Length - i));
            var read = Task.Run(() => StatueDiskCache.Read(dir, batch));
            while (!read.IsCompleted && alive())
            {
                yield return null;
            }
            if (!alive())
            {
                yield break;
            }
            if (read.IsFaulted)
            {
                StatueDiskCache.Warn(read.Exception!.GetBaseException());
                yield break;
            }
            float frameStart = Time.realtimeSinceStartup;
            foreach (var pair in read.Result)
            {
                if (!alive())
                {
                    yield break;
                }
                try
                {
                    if (Get(pair.Key) == null)
                    {
                        cache[pair.Key] = CreateSprite(pair.Key, pair.Value);
                        sessLoaded++;
                    }
                }
                catch (Exception e)
                {
                    StatueDiskCache.Warn(e);
                }
                if (Get(pair.Key) != null)
                {
                    restored(pair.Key);
                }
                if (Time.realtimeSinceStartup - frameStart >= 0.004f)
                {
                    yield return null;
                    frameStart = Time.realtimeSinceStartup;
                }
            }
        }
    }

    /// <summary>
    /// 把这些画都雕好（已经雕好的跳过）。同一页贴图只拷一次。主线程每帧最多读一张的像素、建一张贴图，雕刻和写磁盘在后台线程，
    /// 几张一起雕；0.25.4 及以前整张在主线程雕，一张卡一下。alive 返回 false 就停，还在雕的那几张雕完不要。
    /// 只缓存雕成的：没雕成的这次由调用方换下一个候选，下次搭建还会再试（Codex 审查 v0.6.3 #3/#4）。
    /// </summary>
    internal static IEnumerator CarveAll(IEnumerable<Source> sources, Func<bool> alive, Action<string>? onCarved)
    {
        float t0 = Time.realtimeSinceStartup;
        var todo = new List<Source>();
        foreach (Source s in sources)
        {
            if (s != null && s.Texture != null && !cache.ContainsKey(s.Key) && !todo.Any(x => x.Key == s.Key))
            {
                todo.Add(s);
            }
        }
        if (todo.Count == 0)
        {
            yield break;
        }
        // 同一页贴图的放在一起，一页只拷一次。
        todo.Sort((a, b) => a.Texture.GetInstanceID().CompareTo(b.Texture.GetInstanceID()));
        int ok = 0, failed = 0, next = 0;
        // 人已经能走动时给游戏留够处理器；圣所在黑幕下雕（onCarved 是 null），多用几个，早点开幕。
        int cores = SystemInfo.processorCount;
        int lanes = Mathf.Clamp(onCarved != null ? cores / 3 : cores - 1, 1, 4);
        var busy = new List<(Source Src, Task<StatuePixels?> Work)>();
        bool dark = Dark;
        string? dir = diskDirectory;
        RenderTexture? rt = null;
        Texture? page = null;
        try
        {
            while ((next < todo.Count || busy.Count > 0) && alive())
            {
                int done = busy.FindIndex(b => b.Work.IsCompleted);
                if (done >= 0)
                {
                    (Source src, Task<StatuePixels?> work) = busy[done];
                    busy.RemoveAt(done);
                    if (Finish(src, work))
                    {
                        ok++;
                        onCarved?.Invoke(src.Key);
                    }
                    else
                    {
                        failed++;
                    }
                }
                if (next < todo.Count && busy.Count < lanes)
                {
                    Source src = todo[next++];
                    try
                    {
                        Raw raw = ReadPixels(src, ref rt, ref page);
                        busy.Add((src, Task.Run(() => Carve(raw, dark, dir))));
                    }
                    catch (Exception e)
                    {
                        Failed(src, e);
                        failed++;
                    }
                }
                yield return null;
            }
        }
        finally
        {
            if (rt != null)
            {
                RenderTexture.ReleaseTemporary(rt);
            }
        }
        sessOk += ok;
        sessFailed += failed;
        sessRounds++;
        GodhomePlugin.Log.LogInfo($"[Godhome] 雕石像一轮 / carving round: {ok}，失败 / failed {failed}，{Time.realtimeSinceStartup - t0:0.00}s（{lanes} 线程 / threads）");
    }

    /// <summary>后台雕完的一张：建贴图、放进缓存。没雕成返回 false。</summary>
    private static bool Finish(Source src, Task<StatuePixels?> work)
    {
        try
        {
            StatuePixels? image = work.GetAwaiter().GetResult();
            if (image == null)
            {
                return false;
            }
            cache[src.Key] = CreateSprite(src.Key, image);
            return true;
        }
        catch (Exception e)
        {
            Failed(src, e);
            return false;
        }
    }

    private static void Failed(Source src, Exception e)
        => GodhomePlugin.Log.LogWarning($"[Godhome] 雕石像失败 / statue carving failed for {src.Key}: {e.Message}");

    /// <summary>回标题时销毁雕好的贴图（雕像只在大厅里，那时大厅已经卸载）。回大厅之间留着缓存，不用每次重雕。</summary>
    internal static void ReleaseAll()
    {
        if (cache.Count == 0 && made.Count == 0)
        {
            return;
        }
        GodhomePlugin.Log.LogInfo($"[Godhome] 石像贴图已销毁 / carved statue textures released ({made.Count})");
        foreach (Sprite? s in cache.Values)
        {
            if (s != null)
            {
                Object.Destroy(s);
            }
        }
        foreach (Texture2D t in made)
        {
            if (t != null)
            {
                Object.Destroy(t);
            }
        }
        cache.Clear();
        made.Clear();
    }

    // ───────────────────────────── 读像素 ─────────────────────────────

    /// <summary>一张原画在贴图上占的那一块像素，和它的网格。后台线程只看这个，不碰 Unity 的物体。</summary>
    private sealed class Raw
    {
        internal Source Src = null!;
        internal Color32[] Pixels = null!;
        internal int TexW, TexH, X, Y, W, H;
    }

    /// <summary>主线程：把这张画所在的整页贴图拷进 rt（page 记着是哪一页，同一页不再拷），只读回画占的那一块。</summary>
    private static Raw ReadPixels(Source src, ref RenderTexture? rt, ref Texture? page)
    {
        Vector2[] uvs = src.Uvs;
        if (src.Verts.Length == 0 || src.Tris.Length < 3 || uvs.Length < src.Verts.Length)
        {
            throw new InvalidOperationException("empty mesh");
        }
        RenderTexture? prev = RenderTexture.active;
        try
        {
            Texture tex = src.Texture;
            if (page != tex || rt == null)
            {
                // 换页：先还旧的并清空引用，新的分配、拷好以后才算数（Codex 审查 v0.6.3 低 #1）。
                if (rt != null)
                {
                    RenderTexture.ReleaseTemporary(rt);
                    rt = null;
                    page = null;
                }
                rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(tex, rt);
                page = tex;
            }
            int texW = rt.width, texH = rt.height;
            // 精灵在贴图上占的那一块（像素）
            float u0 = 1f, v0 = 1f, u1 = 0f, v1 = 0f;
            foreach (Vector2 uv in uvs)
            {
                u0 = Mathf.Min(u0, uv.x);
                v0 = Mathf.Min(v0, uv.y);
                u1 = Mathf.Max(u1, uv.x);
                v1 = Mathf.Max(v1, uv.y);
            }
            int rx = Mathf.Clamp(Mathf.FloorToInt(u0 * texW) - 1, 0, texW - 1);
            int ry = Mathf.Clamp(Mathf.FloorToInt(v0 * texH) - 1, 0, texH - 1);
            int rw = Mathf.Clamp(Mathf.CeilToInt(u1 * texW) + 1, rx + 1, texW) - rx;
            int rh = Mathf.Clamp(Mathf.CeilToInt(v1 * texH) + 1, ry + 1, texH) - ry;
            RenderTexture.active = rt;
            var region = new Texture2D(rw, rh, TextureFormat.RGBA32, false, false);
            try
            {
                region.ReadPixels(new Rect(rx, ry, rw, rh), 0, 0, false);
                return new Raw { Src = src, Pixels = region.GetPixels32(), TexW = texW, TexH = texH, X = rx, Y = ry, W = rw, H = rh };
            }
            finally
            {
                Object.Destroy(region);
            }
        }
        finally
        {
            RenderTexture.active = prev;
        }
    }

    /// <summary>后台线程：原画铺开 → 画成石像 → 裁边 → 写磁盘缓存。画是空的返回 null。</summary>
    private static StatuePixels? Carve(Raw raw, bool dark, string? dir)
    {
        Source src = raw.Src;
        Vector2 min = src.Verts[0], max = src.Verts[0];
        foreach (Vector2 v in src.Verts)
        {
            min = Vector2.Min(min, v);
            max = Vector2.Max(max, v);
        }
        // 先粗铺一遍找实心部分：有的立绘只有一小块、画在一大片透明里。大小按实心部分定，雕出来的每一尊一样清楚。
        float rough = 256f / Mathf.Max(0.01f, Mathf.Max(max.x - min.x, max.y - min.y));
        Art art = Spread(raw, min, max, rough);
        if (!art.Solid(0.12f, out int x0, out int y0, out int x1, out int y1))
        {
            return null;
        }
        Vector2 from = min + new Vector2(x0 - Pad - 1, y0 - Pad - 1) / rough, to = min + new Vector2(x1 - Pad + 2, y1 - Pad + 2) / rough;
        float ppu = StonePixels / Mathf.Max(0.01f, Mathf.Max(to.x - from.x, to.y - from.y));
        art = Spread(raw, from, to, ppu);
        int w = art.W, h = art.H;
        if (src.Key.StartsWith("journal:Clover Dancer", StringComparison.Ordinal))
        {
            StatueStone.Firm(art.A);
        }
        Color32[] full = StatueStone.Paint(art.R, art.G, art.B, art.A, w, h, src.Name.GetHashCode(), dark);
        if (src.Pair)
        {
            // 双生：同一尊再雕一个镜像的放在右后方（暗一些），前面那尊位置不变（轴心不用改）。
            full = PairUp(full, ref w, h);
        }
        // 裁到实心的部分（留 2 像素边）：摆放按包围盒算，这样每尊石像的最低点离底座一样高。
        x0 = w;
        y0 = h;
        x1 = y1 = -1;
        for (int i = 0; i < full.Length; i++)
        {
            if (full[i].a >= 24)
            {
                x0 = Mathf.Min(x0, i % w);
                x1 = Mathf.Max(x1, i % w);
                y0 = Mathf.Min(y0, i / w);
                y1 = Mathf.Max(y1, i / w);
            }
        }
        if (x1 < 0)
        {
            return null;
        }
        x0 = Mathf.Max(0, x0 - 2);
        y0 = Mathf.Max(0, y0 - 2);
        x1 = Mathf.Min(w - 1, x1 + 2);
        y1 = Mathf.Min(h - 1, y1 + 2);
        int tw = x1 - x0 + 1, th = y1 - y0 + 1;
        var rgba = new byte[tw * th * 4];
        for (int y = 0; y < th; y++)
        {
            MemoryMarshal.AsBytes(full.AsSpan((y + y0) * w + x0, tw)).CopyTo(rgba.AsSpan(y * tw * 4));
        }
        // 轴心放在原精灵的原点上（和原立绘的世界位置一致）；摆放代码按包围盒算，不依赖它。
        float ox = Pad - from.x * ppu - x0, oy = Pad - from.y * ppu - y0;
        var image = new StatuePixels(tw, th, ox / tw, oy / th, ppu, rgba);
        if (dir != null)
        {
            StatueDiskCache.Write(dir, src.Key, image);
        }
        return image;
    }

    /// <summary>铺开的原画：每个像素的颜色和透明度（0..1，第 0 行在最下面）。</summary>
    private sealed class Art
    {
        internal readonly int W, H;
        internal readonly float[] R, G, B, A;

        internal Art(int w, int h)
        {
            W = w;
            H = h;
            R = new float[w * h];
            G = new float[w * h];
            B = new float[w * h];
            A = new float[w * h];
        }

        /// <summary>透明度超过 level 的范围；一个像素都没有返回 false。</summary>
        internal bool Solid(float level, out int x0, out int y0, out int x1, out int y1)
        {
            x0 = W;
            y0 = H;
            x1 = y1 = -1;
            for (int i = 0; i < A.Length; i++)
            {
                if (A[i] > level)
                {
                    x0 = Mathf.Min(x0, i % W);
                    x1 = Mathf.Max(x1, i % W);
                    y0 = Mathf.Min(y0, i / W);
                    y1 = Mathf.Max(y1, i / W);
                }
            }
            return x1 >= 0;
        }
    }

    /// <summary>原画里 from..to 这一块（精灵的本地坐标），按每单位 ppu 像素铺开，四周留 Pad。</summary>
    private static Art Spread(Raw raw, Vector2 from, Vector2 to, float ppu)
    {
        var art = new Art(Mathf.CeilToInt((to.x - from.x) * ppu) + Pad * 2, Mathf.CeilToInt((to.y - from.y) * ppu) + Pad * 2);
        Rasterize(raw.Src.Verts, raw.Src.Uvs, raw.Src.Tris, from, ppu, raw.TexW, raw.TexH, raw.X, raw.Y, raw.W, raw.H, raw.Pixels,
            art.W, art.H, art.R, art.G, art.B, art.A, raw.Src.Premultiplied);
        return art;
    }

    /// <summary>
    /// 像素和摆放参数 → 贴图和精灵（现雕的、从磁盘读回的都走这里，两条路出来的石像一样）。
    /// 贴图记进 made，回标题时销毁；建精灵出错时贴图当场销毁，不留下没人管的贴图。
    /// </summary>
    private static Sprite CreateSprite(string key, StatuePixels image)
    {
        var tex = new Texture2D(image.Width, image.Height, TextureFormat.RGBA32, false, false)
        {
            name = "Godhome Statue " + key,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave,
        };
        try
        {
            tex.LoadRawTextureData(image.Rgba);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, image.Width, image.Height),
                new Vector2(image.PivotX, image.PivotY), image.Ppu, 0, SpriteMeshType.FullRect);
            sp.name = "Statue " + key;
            made.Add(tex);
            return sp;
        }
        catch
        {
            Object.Destroy(tex);
            throw;
        }
    }

    /// <summary>
    /// 一前一后两尊：画布加宽一半，后面那尊是镜像、压暗、往右挪半个身位，前面那尊盖在上面（按透明度叠）。
    /// 前面那尊在画布里的位置不变。
    /// </summary>
    private static Color32[] PairUp(Color32[] one, ref int w, int h)
    {
        int shift = w / 2;
        int w2 = w + shift;
        var outPx = new Color32[w2 * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color32 c = one[y * w + (w - 1 - x)];
                if (c.a == 0)
                {
                    continue;
                }
                outPx[y * w2 + x + shift] = new Color32((byte)(c.r * 0.72f), (byte)(c.g * 0.72f), (byte)(c.b * 0.74f), c.a);
            }
        }
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color32 f = one[y * w + x];
                if (f.a == 0)
                {
                    continue;
                }
                int k = y * w2 + x;
                Color32 d = outPx[k];
                float fa = f.a / 255f;
                float da = d.a / 255f * (1f - fa);
                float oa = fa + da;
                if (oa <= 0f)
                {
                    continue;
                }
                outPx[k] = new Color32(
                    (byte)((f.r * fa + d.r * da) / oa),
                    (byte)((f.g * fa + d.g * da) / oa),
                    (byte)((f.b * fa + d.b * da) / oa),
                    (byte)(oa * 255f));
            }
        }
        w = w2;
        return outPx;
    }

    /// <summary>按精灵网格的三角形，把图集上的像素（双线性取样）画到输出格子里。</summary>
    private static void Rasterize(Vector2[] verts, Vector2[] uvs, int[] tris, Vector3 min, float ppu,
        int texW, int texH, int rx, int ry, int rw, int rh, Color32[] px, int w, int h,
        float[] r, float[] g, float[] b, float[] a, bool premultiplied)
    {
        for (int t = 0; t + 2 < tris.Length; t += 3)
        {
            int i0 = tris[t], i1 = tris[t + 1], i2 = tris[t + 2];
            Vector2 p0 = (verts[i0] - (Vector2)min) * ppu + new Vector2(Pad, Pad);
            Vector2 p1 = (verts[i1] - (Vector2)min) * ppu + new Vector2(Pad, Pad);
            Vector2 p2 = (verts[i2] - (Vector2)min) * ppu + new Vector2(Pad, Pad);
            Vector2 q0 = new(uvs[i0].x * texW - rx, uvs[i0].y * texH - ry);
            Vector2 q1 = new(uvs[i1].x * texW - rx, uvs[i1].y * texH - ry);
            Vector2 q2 = new(uvs[i2].x * texW - rx, uvs[i2].y * texH - ry);
            float area = (p1.x - p0.x) * (p2.y - p0.y) - (p2.x - p0.x) * (p1.y - p0.y);
            if (Mathf.Abs(area) < 1e-6f)
            {
                continue;
            }
            int xMin = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.x, Mathf.Min(p1.x, p2.x))));
            int xMax = Mathf.Min(w - 1, Mathf.CeilToInt(Mathf.Max(p0.x, Mathf.Max(p1.x, p2.x))));
            int yMin = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.y, Mathf.Min(p1.y, p2.y))));
            int yMax = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(p0.y, Mathf.Max(p1.y, p2.y))));
            for (int y = yMin; y <= yMax; y++)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    float cx = x + 0.5f, cy = y + 0.5f;
                    float w0 = ((p1.x - cx) * (p2.y - cy) - (p2.x - cx) * (p1.y - cy)) / area;
                    float w1 = ((p2.x - cx) * (p0.y - cy) - (p0.x - cx) * (p2.y - cy)) / area;
                    float w2 = 1f - w0 - w1;
                    if (w0 < -1e-4f || w1 < -1e-4f || w2 < -1e-4f)
                    {
                        continue;
                    }
                    float sx = w0 * q0.x + w1 * q1.x + w2 * q2.x - 0.5f;
                    float sy = w0 * q0.y + w1 * q1.y + w2 * q2.y - 0.5f;
                    Sample(px, rw, rh, sx, sy, premultiplied, out float cr, out float cg, out float cb, out float ca);
                    int k = y * w + x;
                    r[k] = cr;
                    g[k] = cg;
                    b[k] = cb;
                    a[k] = ca;
                }
            }
        }
    }

    private static void Sample(Color32[] px, int rw, int rh, float x, float y, bool premultiplied, out float r, out float g, out float b, out float a)
    {
        int x0 = Mathf.Clamp(Mathf.FloorToInt(x), 0, rw - 1), y0 = Mathf.Clamp(Mathf.FloorToInt(y), 0, rh - 1);
        int x1 = Mathf.Min(x0 + 1, rw - 1), y1 = Mathf.Min(y0 + 1, rh - 1);
        float fx = Mathf.Clamp01(x - x0), fy = Mathf.Clamp01(y - y0);
        Color32 c00 = px[y0 * rw + x0], c10 = px[y0 * rw + x1], c01 = px[y1 * rw + x0], c11 = px[y1 * rw + x1];
        float w00 = (1 - fx) * (1 - fy), w10 = fx * (1 - fy), w01 = (1 - fx) * fy, w11 = fx * fy;
        if (premultiplied)
        {
            // 预乘透明度的贴图：颜色已经乘过透明度，按普通权重插值后只除一次透明度（Codex 审查 v0.6.3 #5）。
            float pa = (c00.a * w00 + c10.a * w10 + c01.a * w01 + c11.a * w11) / 255f;
            a = pa;
            if (pa <= 0.002f)
            {
                r = g = b = 0f;
                return;
            }
            r = Mathf.Clamp01((c00.r * w00 + c10.r * w10 + c01.r * w01 + c11.r * w11) / 255f / pa);
            g = Mathf.Clamp01((c00.g * w00 + c10.g * w10 + c01.g * w01 + c11.g * w11) / 255f / pa);
            b = Mathf.Clamp01((c00.b * w00 + c10.b * w10 + c01.b * w01 + c11.b * w11) / 255f / pa);
            return;
        }
        // 按透明度加权（避免透明像素的颜色渗进边缘）
        float a00 = c00.a * w00, a10 = c10.a * w10, a01 = c01.a * w01, a11 = c11.a * w11;
        float sa = a00 + a10 + a01 + a11;
        a = sa / 255f;
        if (sa <= 0f)
        {
            r = g = b = 0f;
            return;
        }
        r = (c00.r * a00 + c10.r * a10 + c01.r * a01 + c11.r * a11) / sa / 255f;
        g = (c00.g * a00 + c10.g * a10 + c01.g * a01 + c11.g * a11) / sa / 255f;
        b = (c00.b * a00 + c10.b * a10 + c01.b * a01 + c11.b * a11) / sa / 255f;
    }
}
