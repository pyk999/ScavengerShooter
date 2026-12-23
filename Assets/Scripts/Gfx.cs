// 程序化贴图/精灵生成（简约风增强版）：带描边、渐变、胶囊、三角、弧形、阴影等高级原语。
// 所有精灵按参数缓存，仅在首次生成时逐像素绘制，运行时零开销。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scavenger
{
    public static class Gfx
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Sprite Get(string key, Func<Sprite> factory)
        {
            if (cache.TryGetValue(key, out var s)) return s;
            s = factory();
            cache[key] = s;
            return s;
        }

        // ---------- 基础工具 ----------

        // 生成一张贴图并按像素函数填充（1 像素 = 1 世界单位，保证角色/道具大小与设计像素一致）
        static Sprite Build(int w, int h, Func<int, int, Color> px, float pixelsPerUnit)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var cols = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    cols[y * w + x] = px(x, y);
            tex.SetPixels32(cols);
            tex.Apply();
            // 固定 1:1 像素与世界单位映射（忽略传入值，避免精灵被缩小成点）
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);
        }

        // 平滑边缘（距离场抗锯齿）
        static float Aa(float d)
        {
            return Mathf.Clamp01(0.5f - d);
        }

        // 纯白 1×1 精灵（供 UI Filled 填充条使用：Image.fillAmount 必须要有 sprite 才生效）
        static Sprite whitePixel;
        public static Sprite WhitePixel()
        {
            if (whitePixel != null) return whitePixel;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var cols = new Color32[16];
            for (int i = 0; i < 16; i++) cols[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(cols);
            tex.Apply();
            whitePixel = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
            return whitePixel;
        }

        // ---------- 圆形（带描边）----------
        public static Sprite Circle(int size, Color fill, Color? outline = null, int outlineW = 0)
        {
            string key = $"circle_{size}_{ColorKey(fill)}_{ColorKey(outline)}_{outlineW}";
            return Get(key, () => Build(size, size, (x, y) =>
            {
                float r = size * 0.5f - 1f;
                float dx = x + 0.5f - size * 0.5f;
                float dy = y + 0.5f - size * 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                Color c = outline.HasValue ? outline.Value : fill;
                float a = Aa(d - (r - (outline.HasValue ? outlineW : 0)));
                Color result = WithAlpha(c, a);
                if (a > 0.001f && outline.HasValue)
                {
                    float a2 = Aa(d - r);
                    result = Blend(result, WithAlpha(fill, a2));
                }
                return result;
            }, size));
        }

        // ---------- 圆角矩形（带描边）----------
        public static Sprite RoundedRect(int w, int h, Color fill, Color? outline = null, int outlineW = 0, int radius = 8)
        {
            string key = $"rrect_{w}_{h}_{ColorKey(fill)}_{ColorKey(outline)}_{outlineW}_{radius}";
            return Get(key, () => Build(w, h, (x, y) =>
            {
                float a = RoundedRectAlpha(w, h, x, y, radius, outlineW);
                if (a <= 0.001f) return Color.clear;
                if (outline.HasValue)
                {
                    float aFill = RoundedRectAlpha(w, h, x, y, radius, 0);
                    Color body = WithAlpha(fill, aFill);
                    Color edge = WithAlpha(outline.Value, a);
                    return Blend(edge, body);
                }
                return WithAlpha(fill, a);
            }, Mathf.Max(w, h)));
        }

        // ---------- 九宫格圆角矩形（带 border，供 UI Image.Sliced 使用）----------
        public static Sprite RoundedRect9(int w, int h, Color fill, int radius, int border)
        {
            string key = $"rrect9_{w}_{h}_{ColorKey(fill)}_{radius}_{border}";
            return Get(key, () =>
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                var cols = new Color32[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        cols[y * w + x] = WithAlpha(fill, RoundedRectAlpha(w, h, x, y, radius, 0));
                tex.SetPixels32(cols);
                tex.Apply();
                var borderV = new Vector4(border, border, border, border);
                return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Mathf.Max(w, h), 0, SpriteMeshType.FullRect, borderV);
            });
        }

        // ---------- 九宫格描边卡（深棕描边 + 透明芯，套在任意底色上）----------
        public static Sprite OutlinedCard9(int w, int h, Color outline, int radius, int border)
        {
            string key = $"ocard9_{w}_{h}_{ColorKey(outline)}_{radius}_{border}";
            return Get(key, () =>
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                var cols = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float aOuter = RoundedRectAlpha(w, h, x, y, radius, 0);
                        float aInner = RoundedRectAlpha(w, h, x, y, radius, border + 2);
                        float a = Mathf.Clamp01(aOuter - aInner); // 只有描边环不透明
                        cols[y * w + x] = WithAlpha(outline, a);
                    }
                }
                tex.SetPixels32(cols);
                tex.Apply();
                var borderV = new Vector4(border + 2, border + 2, border + 2, border + 2);
                return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Mathf.Max(w, h), 0, SpriteMeshType.FullRect, borderV);
            });
        }

        // ---------- 九宫格填充+描边一体（fill 内芯 + outline 描边，单 Image 不遮挡文字）----------
        public static Sprite FilledOutlined9(int w, int h, Color fill, Color outline, int radius, int border)
        {
            string key = $"fillout9_{w}_{h}_{ColorKey(fill)}_{ColorKey(outline)}_{radius}_{border}";
            return Get(key, () =>
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                var cols = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float aOuter = RoundedRectAlpha(w, h, x, y, radius, 0);
                        float aInner = RoundedRectAlpha(w, h, x, y, radius, border);
                        if (aOuter <= 0.001f) { cols[y * w + x] = Color.clear; continue; }
                        // 内区 = fill，描边带 = outline（颜色在像素层烘焙，Image.color 染白）
                        if (aInner > 0.9f) cols[y * w + x] = WithAlpha(fill, aInner);
                        else cols[y * w + x] = WithAlpha(outline, aOuter);
                    }
                }
                tex.SetPixels32(cols);
                tex.Apply();
                var borderV = new Vector4(border + 2, border + 2, border + 2, border + 2);
                return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Mathf.Max(w, h), 0, SpriteMeshType.FullRect, borderV);
            });
        }

        static float RoundedRectAlpha(int w, int h, int x, int y, int radius, int inset)
        {
            float px = x + 0.5f, py = y + 0.5f;
            float left = inset, right = w - inset, top = h - inset, bottom = inset;
            // 主体
            if (px >= left && px < right && py >= bottom && py < top)
            {
                // 判断是否在圆角区域
                float r = Mathf.Min(radius, w * 0.5f, h * 0.5f);
                if (r <= 0) return 1f;
                float cx, cy;
                if (px < left + r && py < bottom + r) { cx = left + r; cy = bottom + r; }
                else if (px >= right - r && py < bottom + r) { cx = right - r; cy = bottom + r; }
                else if (px < left + r && py >= top - r) { cx = left + r; cy = top - r; }
                else if (px >= right - r && py >= top - r) { cx = right - r; cy = top - r; }
                else return 1f;
                float dx = px - cx, dy = py - cy;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                return Aa(d - r);
            }
            return 0f;
        }

        // ---------- 椭圆 ----------
        public static Sprite Ellipse(int w, int h, Color fill)
        {
            string key = $"ellipse_{w}_{h}_{ColorKey(fill)}";
            return Get(key, () => Build(w, h, (x, y) =>
            {
                float rx = w * 0.5f - 1f, ry = h * 0.5f - 1f;
                float dx = (x + 0.5f - w * 0.5f) / rx;
                float dy = (y + 0.5f - h * 0.5f) / ry;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                return WithAlpha(fill, Aa(d - 1f));
            }, Mathf.Max(w, h)));
        }

        // ---------- 胶囊（圆头矩形）----------
        public static Sprite Capsule(int w, int h, Color fill, Color? outline = null, int outlineW = 0)
        {
            string key = $"capsule_{w}_{h}_{ColorKey(fill)}_{ColorKey(outline)}_{outlineW}";
            return Get(key, () => Build(w, h, (x, y) =>
            {
                float r = Mathf.Min(w, h) * 0.5f - 1f;
                float px = x + 0.5f, py = y + 0.5f;
                // 到胶囊中心的距离
                float cx = Mathf.Clamp(px, r + 1, w - r - 1);
                float dx = px - cx;
                float dy = py - h * 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Aa(d - r);
                if (a <= 0.001f) return Color.clear;
                if (outline.HasValue)
                {
                    float aFill = Aa(d - (r - outlineW));
                    return Blend(WithAlpha(outline.Value, a), WithAlpha(fill, aFill));
                }
                return WithAlpha(fill, a);
            }, Mathf.Max(w, h)));
        }

        // ---------- 三角形（尖角朝上/下）----------
        public static Sprite Triangle(int w, int h, bool up, Color fill, Color? outline = null, int outlineW = 0)
        {
            string key = $"tri_{w}_{h}_{up}_{ColorKey(fill)}_{ColorKey(outline)}_{outlineW}";
            return Get(key, () => Build(w, h, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float top = up ? h - 1 : 0;
                float bottom = up ? 0 : h - 1;
                // 用重心坐标判断是否在三角形内
                float t = Mathf.InverseLerp(bottom, top, py);
                float half = Mathf.Lerp(0f, w * 0.5f - 1f, t);
                float cx = w * 0.5f;
                float dist = Mathf.Abs(px - cx) - half;
                float a = Aa(dist);
                if (a <= 0.001f) return Color.clear;
                if (outline.HasValue)
                {
                    float halfIn = half - outlineW;
                    float aFill = Aa(Mathf.Abs(px - cx) - halfIn);
                    return Blend(WithAlpha(outline.Value, a), WithAlpha(fill, aFill));
                }
                return WithAlpha(fill, a);
            }, Mathf.Max(w, h)));
        }

        // ---------- 弓形（弧形，用两点间角度）----------
        public static Sprite BowArc(int w, int h, Color color, float thickness = 4f)
        {
            string key = $"bow_{w}_{h}_{ColorKey(color)}_{thickness}";
            return Get(key, () => Build(w, h, (x, y) =>
            {
                // 半圆弧：圆心在底部中点，半径 = w/2
                float cx = w * 0.5f, cy = 0f;
                float px = x + 0.5f, py = y + 0.5f;
                float R = w * 0.5f;
                float d = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                float a = Aa(Mathf.Abs(d - R) - thickness * 0.5f);
                // 只保留上半圆
                if (px < cx - R || px > cx + R) a = 0f;
                return WithAlpha(color, a);
            }, Mathf.Max(w, h)));
        }

        // ---------- 箭头精灵（尖端三角 + 箭杆 + 尾羽），尖朝上 ----------
        public static Sprite ArrowSprite(int w, int h, Color shaft, Color head, Color feather)
        {
            string key = $"arrow_{w}_{h}_{ColorKey(shaft)}_{ColorKey(head)}_{ColorKey(feather)}";
            return Get(key, () => Build(w, h, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float cx = w * 0.5f;
                // 箭头（顶部三角，占上部 35%）
                float headH = h * 0.35f;
                if (py >= h - headH)
                {
                    float t = Mathf.InverseLerp(h - headH, h, py);
                    float half = Mathf.Lerp(w * 0.5f - 1f, 0f, t);
                    float d = Mathf.Abs(px - cx) - half;
                    float a = Aa(d);
                    if (a > 0.001f) return WithAlpha(head, a);
                }
                // 尾羽（底部三角，占下部 18%）
                float featherH = h * 0.18f;
                if (py <= featherH)
                {
                    float t = Mathf.InverseLerp(0, featherH, py);
                    float half = Mathf.Lerp(0f, w * 0.5f - 1f, t);
                    float d = Mathf.Abs(px - cx) - half;
                    float a = Aa(d);
                    if (a > 0.001f) return WithAlpha(feather, a);
                }
                // 箭杆（中段，细长）
                float shaftHalf = w * 0.14f;
                float dShaft = Mathf.Abs(px - cx) - shaftHalf;
                float aS = Aa(dShaft);
                if (aS > 0.001f) return WithAlpha(shaft, aS);
                return Color.clear;
            }, Mathf.Max(w, h)));
        }

        // ---------- 垂直渐变 ----------
        public static Sprite VGradient(int w, int h, Color top, Color bottom)
        {
            string key = $"vgrad_{w}_{h}_{ColorKey(top)}_{ColorKey(bottom)}";
            return Get(key, () => Build(w, h, (x, y) =>
            {
                float t = (float)y / Mathf.Max(1, h - 1);
                return Color.Lerp(bottom, top, t);
            }, Mathf.Max(w, h)));
        }

        // ---------- 径向渐变阴影（脚下投影）----------
        public static Sprite Shadow(int w, int h)
        {
            string key = $"shadow_{w}_{h}";
            return Get(key, () => Build(w, h, (x, y) =>
            {
                float rx = w * 0.5f, ry = h * 0.5f;
                float dx = (x + 0.5f - w * 0.5f) / rx;
                float dy = (y + 0.5f - h * 0.5f) / ry;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * 0.45f;
                return new Color(0f, 0f, 0f, a);
            }, Mathf.Max(w, h)));
        }

        // ---------- 工具 ----------
        static Color WithAlpha(Color c, float a)
        {
            return new Color(c.r, c.g, c.b, Mathf.Clamp01(a) * c.a);
        }

        static Color Blend(Color dst, Color src)
        {
            float sa = src.a;
            float da = dst.a;
            float oa = sa + da * (1f - sa);
            if (oa <= 0.0001f) return Color.clear;
            float r = (src.r * sa + dst.r * da * (1f - sa)) / oa;
            float g = (src.g * sa + dst.g * da * (1f - sa)) / oa;
            float b = (src.b * sa + dst.b * da * (1f - sa)) / oa;
            return new Color(r, g, b, oa);
        }

        static string ColorKey(Color? c)
        {
            if (!c.HasValue) return "n";
            var v = c.Value;
            return $"{(int)(v.r * 255)}-{(int)(v.g * 255)}-{(int)(v.b * 255)}-{(int)(v.a * 255)}";
        }

        // ---------- 像素图案渲染器（Q 版像素风）----------
        // 用字符画定义图案：每字符一个像素，放大 scale 倍。支持映射多个字符到颜色。
        public static Sprite PixelSprite(string[] rows, Dictionary<char, Color> palette, int scale = 1)
        {
            int h = rows.Length;
            int w = 0;
            foreach (var r in rows) w = Mathf.Max(w, r.Length);
            int tw = w * scale, th = h * scale;
            string key = "px_" + string.Join("|", rows) + "_" + scale + "_" + PaletteKey(palette);
            return Get(key, () =>
            {
                var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Point; // 锐利像素
                var cols = new Color32[tw * th];
                for (int ry = 0; ry < h; ry++)
                {
                    string row = rows[h - 1 - ry]; // 底行在前（rows 从顶部写起）
                    for (int rx = 0; rx < row.Length; rx++)
                    {
                        char ch = row[rx];
                        if (ch == '.' || ch == ' ') continue;
                        if (!palette.TryGetValue(ch, out var c)) continue;
                        for (int dy = 0; dy < scale; dy++)
                            for (int dx = 0; dx < scale; dx++)
                            {
                                int px = rx * scale + dx;
                                int py = ry * scale + dy;
                                cols[py * tw + px] = c;
                            }
                    }
                }
                tex.SetPixels32(cols);
                tex.Apply();
                return Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), 1f);
            });
        }

        static string PaletteKey(Dictionary<char, Color> palette)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var kv in palette) sb.Append(kv.Key).Append('=').Append(ColorKey(kv.Value)).Append(';');
            return sb.ToString();
        }

        // ---------- 黑暗视野遮罩（第 4 关幽晦深窟）----------
        // 中心开洞（半径 hole 半透明可见），向外快速过渡为纯黑。硬边像素风，不做羽化。
        public static Sprite DarkMask(int w, int h, int holeR, float edgeAlpha = 0.94f, int band = 24)
        {
            string key = $"darkmask_{w}_{h}_{holeR}_{(int)(edgeAlpha * 100)}_{band}";
            return Get(key, () =>
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Point;
                var cols = new Color32[w * h];
                float cx = w * 0.5f, cy = h * 0.5f;
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float dx = x - cx, dy = y - cy;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a;
                        if (d < holeR) a = 0f;                        // 光圈内全可见
                        else if (d < holeR + band) a = Mathf.Clamp01((d - holeR) / band) * edgeAlpha; // 硬边过渡带
                        else a = edgeAlpha;                            // 黑暗
                        cols[y * w + x] = new Color(0.02f, 0.03f, 0.05f, a);
                    }
                }
                tex.SetPixels32(cols);
                tex.Apply();
                return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);
            });
        }
    }
}
