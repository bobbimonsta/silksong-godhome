// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Godhome;

/// <summary>
/// [Godhome] 石像的画法：把 Boss 的原画画成前作手办屋那种石像。只碰数组，不碰 Unity 的物体，在后台线程跑。
///
/// 前作的雕像是美术一张张手画的，看着前作原图（Gruz、辐光、螳螂领主、乌姆等）归纳出来的画法：
/// - 身体纯黑，没有灰底（亮度中位数是 0）；最外面一圈黑描边。
/// - 体积全靠高光带：贴着描边里侧一道灰白的宽笔触，外沿利落、往里化开；朝上、朝左的宽而亮，朝右的次之，朝下的几乎没有。
/// - 里面每一块（壳、面具、衣褶）自己也有这样一道，窄一些、暗一些。细的腿、角、武器整条是亮的。
/// - 高光不是均匀渐变，是几档深浅的笔触，沿着边有粗有细，最亮的几处点一下白。颜色略偏暖灰。
///
/// 做法：原画的黑线、颜色交界当作“块”的边界，算每个像素离边界多远、最近的边界朝哪边（距离场）；
/// 按朝向给这道高光的宽窄和亮度，再用大块的噪声改粗细、分成几档。
/// 0.25.4 及以前是浮雕（模糊出高度再打光）：一片灰底加细细的凸线，像压花的塑料，不像前作。
/// </summary>
internal static class StatueStone
{
    /// <summary>
    /// 画一尊。r、g、b、a 是原画（0..1，第 0 行在最下面）。
    /// lit = 前作手办屋，材质受光，照前作原图的亮度画；否则是织忆圣所，材质不受光，画成前作石像被灯照着的样子。
    /// </summary>
    internal static Color32[] Paint(float[] r, float[] g, float[] b, float[] a, int w, int h, int seed, bool lit)
    {
        int n = w * h;
        var outPx = new Color32[n];
        int x0 = w, y0 = h, x1 = -1, y1 = -1;
        var solid = new bool[n];
        for (int i = 0; i < n; i++)
        {
            if (a[i] > 0.45f)
            {
                solid[i] = true;
                x0 = Math.Min(x0, i % w);
                x1 = Math.Max(x1, i % w);
                y0 = Math.Min(y0, i / w);
                y1 = Math.Max(y1, i / w);
            }
        }
        if (x1 < 0)
        {
            return outPx;
        }
        // 所有宽度按实心部分长边 400 像素定，别的大小按比例。
        float s = Math.Max(x1 - x0 + 1, y1 - y0 + 1) / 400f;

        // 原画的黑线是块和块的边界（刻痕）；整块都黑的地方（头发、细腿、爪子）不是线，照样当身体画。
        var lum = new float[n];
        var line = new float[n];
        var paint = new float[n];
        int pale = 0, area = 0;
        for (int i = 0; i < n; i++)
        {
            lum[i] = 0.30f * r[i] + 0.59f * g[i] + 0.11f * b[i];
            line[i] = (1f - Smooth(0.06f, 0.26f, lum[i])) * Smooth(0.3f, 0.9f, a[i]);
            if (solid[i])
            {
                paint[i] = 1f - line[i];
                area++;
                pale += lum[i] > 0.72f ? 1 : 0;
            }
        }
        paint = Blur(paint, w, h, 4f * s);
        float[] lineArea = Blur(line, w, h, 3f * s);
        var groove = new float[n];
        for (int i = 0; i < n; i++)
        {
            float black = Math.Max(Smooth(0.55f, 0.9f, lineArea[i]), 1f - Smooth(0.05f, 0.16f, paint[i]));
            groove[i] = line[i] * (1f - black);
        }

        // 描边：最外面一圈黑，细的地方按粗细收窄，不把细腿、武器全吃掉。
        var outside = new bool[n];
        for (int i = 0; i < n; i++)
        {
            outside[i] = !solid[i];
        }
        float[] depth = Distance(outside, w, h, out _, out _);
        // thick：附近这一段有多粗；bulk：放大五倍范围看，这一大块有多厚（隔着取样，范围正好接上）。
        int near = Math.Max(1, (int)MathF.Round(9f * s));
        float[] thick = MaxFilter(depth, w, h, near, 1);
        float[] bulk = MaxFilter(thick, w, h, 2 * (2 * near + 1), 2 * near + 1);
        var outline = new float[n];
        for (int i = 0; i < n; i++)
        {
            outline[i] = Math.Min(3.2f * s, 0.38f * thick[i]);
        }

        // 没有黑线、只是颜色变了的地方也是边界（面具和身体、壳和肉）。太小的一点点是花纹，不算。
        bool[] seams = Keep(ColourSteps(r, g, b, solid, depth, w, h, s), 0.45f, w, h, 60f * s * s);
        bool[] lines = Keep(groove, 0.5f, w, h, 25f * s * s);
        var silhouette = new bool[n];
        var parts = new bool[n];
        for (int i = 0; i < n; i++)
        {
            silhouette[i] = !solid[i] || depth[i] <= outline[i] || (lines[i] && depth[i] < 9f * s);
            parts[i] = silhouette[i] || lines[i] || seams[i];
        }
        float[] outerDist = Facing(silhouette, w, h, 2f * s, out float[] outerUp, out float[] outerRight);
        float[] partDist = Facing(parts, w, h, 2f * s, out float[] partUp, out float[] partRight);

        var rng = new System.Random(seed);
        float[] sweep = Noise(w, h, rng, 70f * s, 0.6f, 26f * s, 0.4f);
        float[] stroke = Noise(w, h, rng, 40f * s, 0.55f, 15f * s, 0.45f);
        // 白面具、白眼睛留一层很淡的灰，认得出是谁；一大片白（整个身子、大披风）只留一点，不然又成了灰底。
        float paleKeep = Math.Clamp(1.2f - 1.6f * pale / Math.Max(1, area), 0.22f, 1f);
        var value = new float[n];
        for (int i = 0; i < n; i++)
        {
            if (!solid[i])
            {
                continue;
            }
            float run = Math.Clamp((sweep[i] - 0.5f) * 1.9f + 0.5f, 0f, 1f);
            float outer = Light(outerUp[i], outerRight[i]);
            float part = Light(partUp[i], partRight[i]);
            // 大块的身体高光宽，细的部分窄。
            float outerWidth = (14f + 12f * Smooth(25f * s, 85f * s, bulk[i])) * s;
            float band = Math.Max(
                Band(outerDist[i], outerWidth, outer, run, s) * outer,
                Band(partDist[i], 10f * s, part, run, s) * part * 0.6f);
            if (band > 0.02f)
            {
                // 笔触：分五档，档和档之间软一点。
                const float levels = 5f;
                float z = band * levels + (stroke[i] - 0.5f) * 0.9f;
                float floor = MathF.Floor(z);
                float step = Math.Clamp((floor + Smooth(0.36f, 0.64f, z - floor)) / levels, 0f, 1f);
                band = 0.35f * band + 0.65f * step;
            }
            // 细腿、角、武器比大块身体亮：前作这些地方整条都是亮的。
            float slim = 1f + 0.45f * (1f - Smooth(5f * s, 14f * s, thick[i]));
            value[i] = 0.31f * slim * band * (0.8f + 0.4f * stroke[i])
                + 0.22f * Smooth(0.70f, 1f, band) * Smooth(0.45f, 0.85f, run)
                + 0.07f * paleKeep * Smooth(0.55f, 0.95f, lum[i]) * Smooth(0f, 8f * s, partDist[i]) * (0.6f + 0.8f * stroke[i])
                + 0.010f * Smooth(0.1f, 0.6f, lum[i]) * Smooth(0f, 10f * s, partDist[i]);
        }
        for (int y = 0; y < h; y++)
        {
            // 光从头顶来：上亮下暗。
            float fall = 0.70f + 0.40f * Math.Clamp((y - y0) / (float)Math.Max(1, y1 - y0), 0f, 1f);
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (a[i] <= 0.002f)
                {
                    continue;
                }
                float v = value[i] * fall * (1f - 0.97f * groove[i]) * Smooth(outline[i] * 0.45f, outline[i] + 0.6f * s, depth[i]);
                // 圣所的材质不受光：直接画成前作石像在灯下的亮度（前作手办屋里大约是原图的两倍多）。
                v = lit ? Math.Clamp(v, 0f, 0.62f) : Math.Clamp(v * 2.1f + 0.018f, 0f, 0.88f);
                // 石头没有半透明的羽毛、烟雾：把透明度收紧成实心的边。
                float alpha = Smooth(0.1f, 0.55f, a[i]);
                outPx[i] = new Color32((byte)(v * 255f), (byte)(v * 0.925f * 255f), (byte)(v * 0.915f * 255f), (byte)(alpha * 255f));
            }
        }
        return outPx;
    }

    /// <summary>原画里半透明的人影（四叶舞者的另一位）雕成实心的：淡淡的光晕留在外面，人影本身补满。</summary>
    internal static void Firm(float[] a)
    {
        for (int i = 0; i < a.Length; i++)
        {
            a[i] = Math.Max(a[i], Smooth(0.17f, 0.30f, a[i]));
        }
    }

    /// <summary>朝这边的边有多亮：朝上最亮，朝左次之，朝右再次，朝下几乎没有。</summary>
    private static float Light(float up, float right)
        => Math.Clamp(0.14f + 0.66f * Math.Max(0f, up) + 0.52f * Math.Max(0f, -right) + 0.30f * Math.Max(0f, right) - 0.08f * Math.Max(0f, -up), 0f, 1f);

    /// <summary>离边界 d 处的高光带：外沿利落，往里化开；越亮的地方越宽，沿着边有粗有细（run）。</summary>
    private static float Band(float d, float width, float light, float run, float s)
    {
        float reach = Math.Max(1f, width * (0.4f + 1.05f * run) * (0.30f + 0.9f * light));
        return Smooth(0f, 1.5f * s, d) * (1f - Smooth(0.50f, 1f, d / reach));
    }

    /// <summary>颜色突变的地方（0..1）。贴着外轮廓的不算，那里已经有描边。</summary>
    private static float[] ColourSteps(float[] r, float[] g, float[] b, bool[] solid, float[] depth, int w, int h, float s)
    {
        var most = new float[r.Length];
        foreach (float[] channel in new[] { r, g, b })
        {
            var c = new float[r.Length];
            for (int i = 0; i < c.Length; i++)
            {
                c[i] = solid[i] ? channel[i] : 0f;
            }
            c = Blur(c, w, h, 1.4f * s);
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    int i = y * w + x;
                    float gx = (c[i + 1] - c[i - 1]) * 0.5f, gy = (c[i + w] - c[i - w]) * 0.5f;
                    most[i] = Math.Max(most[i], MathF.Sqrt(gx * gx + gy * gy));
                }
            }
        }
        for (int i = 0; i < most.Length; i++)
        {
            most[i] = depth[i] > 5f * s ? Smooth(0.05f, 0.11f, most[i] * s) : 0f;
        }
        return Blur(most, w, h, s);
    }

    /// <summary>超过 level 的连成片的区域，面积不到 minArea 的去掉。</summary>
    private static bool[] Keep(float[] src, float level, int w, int h, float minArea)
    {
        var keep = new bool[src.Length];
        var seen = new bool[src.Length];
        var found = new List<int>();
        for (int start = 0; start < src.Length; start++)
        {
            if (seen[start] || src[start] <= level)
            {
                continue;
            }
            found.Clear();
            found.Add(start);
            seen[start] = true;
            for (int k = 0; k < found.Count; k++)
            {
                int i = found[k], x = i % w;
                Visit(i - w, i >= w);
                Visit(i + w, i + w < src.Length);
                Visit(i - 1, x > 0);
                Visit(i + 1, x < w - 1);
            }
            if (found.Count > minArea)
            {
                foreach (int i in found)
                {
                    keep[i] = true;
                }
            }

            void Visit(int i, bool inside)
            {
                if (inside && !seen[i] && src[i] > level)
                {
                    seen[i] = true;
                    found.Add(i);
                }
            }
        }
        return keep;
    }

    /// <summary>每个像素离边界多远，最近的边界朝哪边（up、right：单位向量，抹匀一点，拐角不出硬折）。</summary>
    private static float[] Facing(bool[] border, int w, int h, float soft, out float[] up, out float[] right)
    {
        float[] d = Distance(border, w, h, out float[] dx, out float[] dy);
        up = Blur(dy, w, h, soft);
        right = Blur(dx, w, h, soft);
        for (int i = 0; i < d.Length; i++)
        {
            float l = Math.Max(1e-3f, MathF.Sqrt(up[i] * up[i] + right[i] * right[i]));
            up[i] /= l;
            right[i] /= l;
        }
        return d;
    }

    /// <summary>距离场（两遍扫描，8 邻域传最近点的偏移）：到最近的 border 像素的距离，和指向它的向量。</summary>
    private static float[] Distance(bool[] border, int w, int h, out float[] toX, out float[] toY)
    {
        const int far = 1 << 14;
        var dx = new int[border.Length];
        var dy = new int[border.Length];
        for (int i = 0; i < border.Length; i++)
        {
            dx[i] = dy[i] = border[i] ? 0 : far;
        }
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Try(x, y, -1, 0);
                Try(x, y, 0, -1);
                Try(x, y, -1, -1);
                Try(x, y, 1, -1);
            }
            for (int x = w - 1; x >= 0; x--)
            {
                Try(x, y, 1, 0);
            }
        }
        for (int y = h - 1; y >= 0; y--)
        {
            for (int x = w - 1; x >= 0; x--)
            {
                Try(x, y, 1, 0);
                Try(x, y, 0, 1);
                Try(x, y, 1, 1);
                Try(x, y, -1, 1);
            }
            for (int x = 0; x < w; x++)
            {
                Try(x, y, -1, 0);
            }
        }
        var d = new float[border.Length];
        toX = new float[border.Length];
        toY = new float[border.Length];
        for (int i = 0; i < d.Length; i++)
        {
            toX[i] = dx[i];
            toY[i] = dy[i];
            d[i] = MathF.Sqrt((float)dx[i] * dx[i] + (float)dy[i] * dy[i]);
        }
        return d;

        void Try(int x, int y, int ox, int oy)
        {
            int nx = x + ox, ny = y + oy;
            if (nx < 0 || ny < 0 || nx >= w || ny >= h)
            {
                return;
            }
            int i = y * w + x, j = ny * w + nx;
            int cx = dx[j] + ox, cy = dy[j] + oy;
            if ((long)cx * cx + (long)cy * cy < (long)dx[i] * dx[i] + (long)dy[i] * dy[i])
            {
                dx[i] = cx;
                dy[i] = cy;
            }
        }
    }

    /// <summary>方形窗口里的最大值；step 大于 1 时隔着取样。</summary>
    private static float[] MaxFilter(float[] src, int w, int h, int radius, int step)
    {
        var rows = new float[src.Length];
        var dst = new float[src.Length];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float m = 0f;
                for (int k = -radius; k <= radius; k += step)
                {
                    m = Math.Max(m, src[y * w + Math.Clamp(x + k, 0, w - 1)]);
                }
                rows[y * w + x] = m;
            }
        }
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float m = 0f;
                for (int k = -radius; k <= radius; k += step)
                {
                    m = Math.Max(m, rows[Math.Clamp(y + k, 0, h - 1) * w + x]);
                }
                dst[y * w + x] = m;
            }
        }
        return dst;
    }

    private static float Smooth(float e0, float e1, float x)
    {
        float t = Math.Clamp((x - e0) / Math.Max(1e-6f, e1 - e0), 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    /// <summary>近似高斯模糊：三次可分离的盒式模糊。</summary>
    private static float[] Blur(float[] src, int w, int h, float sigma)
    {
        float[] a = (float[])src.Clone();
        if (sigma < 0.5f)
        {
            return a;
        }
        int radius = Math.Max(1, (int)MathF.Round(sigma * 0.9f));
        float[] tmp = new float[a.Length];
        for (int pass = 0; pass < 3; pass++)
        {
            Box(a, tmp, h, w, w, 1, radius);
            Box(tmp, a, w, h, 1, w, radius);
        }
        return a;
    }

    /// <summary>一个方向的滑动平均：lines 条线，每条 count 个，线和线隔 lineStep，线上隔 step。</summary>
    private static void Box(float[] src, float[] dst, int lines, int count, int lineStep, int step, int r)
    {
        float inv = 1f / (r * 2 + 1);
        for (int l = 0; l < lines; l++)
        {
            int at = l * lineStep;
            float sum = 0f;
            for (int k = -r; k <= r; k++)
            {
                sum += src[at + Math.Clamp(k, 0, count - 1) * step];
            }
            for (int k = 0; k < count; k++)
            {
                dst[at + k * step] = sum * inv;
                sum += src[at + Math.Min(k + r + 1, count - 1) * step] - src[at + Math.Max(k - r, 0) * step];
            }
        }
    }

    /// <summary>两层值噪声，0..1。cell 是一格多少像素。</summary>
    private static float[] Noise(int w, int h, System.Random rng, float cellA, float ampA, float cellB, float ampB)
    {
        var outN = new float[w * h];
        foreach ((float cell, float amp) in new[] { (Math.Max(2f, cellA), ampA), (Math.Max(2f, cellB), ampB) })
        {
            int gw = (int)(w / cell) + 2, gh = (int)(h / cell) + 2;
            var grid = new float[gw * gh];
            for (int i = 0; i < grid.Length; i++)
            {
                grid[i] = (float)rng.NextDouble();
            }
            for (int y = 0; y < h; y++)
            {
                float fy = y / cell;
                int gy = (int)fy;
                float ty = Smooth(0f, 1f, fy - gy);
                for (int x = 0; x < w; x++)
                {
                    float fx = x / cell;
                    int gx = (int)fx;
                    float tx = Smooth(0f, 1f, fx - gx);
                    int k = gy * gw + gx;
                    float low = grid[k] + (grid[k + 1] - grid[k]) * tx;
                    float high = grid[k + gw] + (grid[k + gw + 1] - grid[k + gw]) * tx;
                    outN[y * w + x] += amp * (low + (high - low) * ty);
                }
            }
        }
        return outN;
    }
}
