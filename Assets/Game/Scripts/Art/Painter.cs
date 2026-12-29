using System;
using UnityEngine;

// A tiny software painter. All of the game's art is drawn with it when Play starts, so the project
// needs no image files. Shapes are given in world units; edges are smoothed from their distance.
public sealed class Painter
{
    readonly int width, height;
    readonly float ppu, left, bottom;
    readonly Color[] pixels;            // premultiplied while painting

    public bool Atop;                   // paint only over what is already there
    public float Wrap;                  // above 0: shapes repeat every Wrap units (seamless tiles)

    public Painter(float left, float bottom, float right, float top, float ppu)
    {
        this.left = left;
        this.bottom = bottom;
        this.ppu = ppu;
        width = Mathf.Max(1, Mathf.RoundToInt((right - left) * ppu));
        height = Mathf.Max(1, Mathf.RoundToInt((top - bottom) * ppu));
        pixels = new Color[width * height];
    }

    public static Color Hex(int rgb, float alpha = 1f) =>
        new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, alpha);

    public static Vector2 V(float x, float y) => new Vector2(x, y);

    // Steady "random" numbers: art looks the same every run and gameplay's Random is left alone
    public static float Hash(int a, int b = 0)
    {
        unchecked
        {
            uint h = (uint)a * 374761393u + (uint)b * 668265263u;
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffffff) / 16777216f;
        }
    }

    public static float Noise(float x, float y, int seed)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float a = Mathf.Lerp(Hash(ix + seed * 57, iy), Hash(ix + 1 + seed * 57, iy), fx);
        float b = Mathf.Lerp(Hash(ix + seed * 57, iy + 1), Hash(ix + 1 + seed * 57, iy + 1), fx);
        return Mathf.Lerp(a, b, fy);
    }

    void Blend(int i, Color color, float coverage)
    {
        float a = color.a * coverage;
        if (a <= 0.001f) return;
        var d = pixels[i];
        float keep = 1f - a;
        if (Atop)
        {
            if (d.a <= 0f) return;
            pixels[i] = new Color(color.r * a * d.a + d.r * keep, color.g * a * d.a + d.g * keep,
                                  color.b * a * d.a + d.b * keep, d.a);
        }
        else
        {
            pixels[i] = new Color(color.r * a + d.r * keep, color.g * a + d.g * keep,
                                  color.b * a + d.b * keep, a + d.a * keep);
        }
    }

    // distance(x, y) is negative inside the shape
    void Fill(Func<float, float, float> distance, float x0, float y0, float x1, float y1, Color color)
    {
        int copies = Wrap > 0f ? 1 : 0;
        for (int copy = -copies; copy <= copies; copy++)
        {
            float shift = copy * Wrap;
            int px0 = Mathf.Max(0, Mathf.FloorToInt((x0 + shift - left) * ppu) - 1);
            int px1 = Mathf.Min(width - 1, Mathf.CeilToInt((x1 + shift - left) * ppu) + 1);
            int py0 = Mathf.Max(0, Mathf.FloorToInt((y0 - bottom) * ppu) - 1);
            int py1 = Mathf.Min(height - 1, Mathf.CeilToInt((y1 - bottom) * ppu) + 1);
            for (int py = py0; py <= py1; py++)
            {
                float y = bottom + (py + 0.5f) / ppu;
                for (int px = px0; px <= px1; px++)
                {
                    float x = left + (px + 0.5f) / ppu - shift;
                    float coverage = 0.5f - distance(x, y) * ppu;
                    if (coverage > 0f) Blend(py * width + px, color, coverage < 1f ? coverage : 1f);
                }
            }
        }
    }

    public void Circle(Vector2 c, float r, Color color) =>
        Fill((x, y) => Mathf.Sqrt((x - c.x) * (x - c.x) + (y - c.y) * (y - c.y)) - r,
             c.x - r, c.y - r, c.x + r, c.y + r, color);

    public void Ring(Vector2 c, float r, float thickness, Color color)
    {
        float outer = r + thickness;
        Fill((x, y) => Mathf.Abs(Mathf.Sqrt((x - c.x) * (x - c.x) + (y - c.y) * (y - c.y)) - r) - thickness * 0.5f,
             c.x - outer, c.y - outer, c.x + outer, c.y + outer, color);
    }

    public void Ellipse(Vector2 c, float rx, float ry, Color color, float degrees = 0f)
    {
        float cos = Mathf.Cos(degrees * Mathf.Deg2Rad), sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
        float reach = Mathf.Max(rx, ry), small = Mathf.Min(rx, ry);
        Fill((x, y) =>
        {
            float dx = x - c.x, dy = y - c.y;
            float u = (dx * cos + dy * sin) / rx, v = (dy * cos - dx * sin) / ry;
            return (Mathf.Sqrt(u * u + v * v) - 1f) * small;
        }, c.x - reach, c.y - reach, c.x + reach, c.y + reach, color);
    }

    static float Segment(float x, float y, Vector2 a, Vector2 b, float ra, float rb)
    {
        float abx = b.x - a.x, aby = b.y - a.y, length = abx * abx + aby * aby;
        float h = length < 1e-6f ? 0f : Mathf.Clamp01(((x - a.x) * abx + (y - a.y) * aby) / length);
        float dx = x - a.x - abx * h, dy = y - a.y - aby * h;
        return Mathf.Sqrt(dx * dx + dy * dy) - (ra + (rb - ra) * h);
    }

    // A rounded stroke that can taper: arms, legs, horns, blades, grass
    public void Limb(Vector2 a, Vector2 b, float ra, float rb, Color color)
    {
        float r = Mathf.Max(ra, rb);
        Fill((x, y) => Segment(x, y, a, b, ra, rb), Mathf.Min(a.x, b.x) - r, Mathf.Min(a.y, b.y) - r,
             Mathf.Max(a.x, b.x) + r, Mathf.Max(a.y, b.y) + r, color);
    }

    public void Curve(Vector2 a, Vector2 control, Vector2 b, float ra, float rb, Color color)
    {
        const int steps = 10;
        var points = new Vector2[steps + 1];
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps, u = 1f - t;
            var p = a * (u * u) + control * (2f * u * t) + b * (t * t);
            points[i] = p;
            x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y);
            x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y);
        }
        float r = Mathf.Max(ra, rb);
        Fill((x, y) =>
        {
            float best = float.MaxValue;
            for (int i = 0; i < steps; i++)
            {
                float d = Segment(x, y, points[i], points[i + 1], Mathf.Lerp(ra, rb, i / (float)steps),
                                  Mathf.Lerp(ra, rb, (i + 1) / (float)steps));
                if (d < best) best = d;
            }
            return best;
        }, x0 - r, y0 - r, x1 + r, y1 + r, color);
    }

    public void Poly(Color color, params Vector2[] points)
    {
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        foreach (var p in points)
        {
            x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y);
            x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y);
        }
        Fill((x, y) =>
        {
            bool inside = false;
            float best = float.MaxValue;
            for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
            {
                Vector2 a = points[i], b = points[j];
                if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                float d = Segment(x, y, a, b, 0f, 0f);
                if (d < best) best = d;
            }
            return inside ? -best : best;
        }, x0, y0, x1, y1, color);
    }

    public void Box(float x0, float y0, float x1, float y1, Color color, float radius = 0f)
    {
        float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
        float hx = (x1 - x0) * 0.5f - radius, hy = (y1 - y0) * 0.5f - radius;
        Fill((x, y) =>
        {
            float dx = Mathf.Abs(x - cx) - hx, dy = Mathf.Abs(y - cy) - hy;
            float ox = Mathf.Max(dx, 0f), oy = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
        }, x0, y0, x1, y1, color);
    }

    // Soft light, strongest in the middle
    public void Glow(Vector2 c, float rx, float ry, Color color, float power = 2f)
    {
        int copies = Wrap > 0f ? 1 : 0;
        for (int copy = -copies; copy <= copies; copy++)
        {
            float cx = c.x + copy * Wrap;
            int px0 = Mathf.Max(0, Mathf.FloorToInt((cx - rx - left) * ppu));
            int px1 = Mathf.Min(width - 1, Mathf.CeilToInt((cx + rx - left) * ppu));
            int py0 = Mathf.Max(0, Mathf.FloorToInt((c.y - ry - bottom) * ppu));
            int py1 = Mathf.Min(height - 1, Mathf.CeilToInt((c.y + ry - bottom) * ppu));
            for (int py = py0; py <= py1; py++)
            {
                float v = (bottom + (py + 0.5f) / ppu - c.y) / ry;
                for (int px = px0; px <= px1; px++)
                {
                    float u = (left + (px + 0.5f) / ppu - cx) / rx;
                    float fall = 1f - Mathf.Sqrt(u * u + v * v);
                    if (fall > 0f) Blend(py * width + px, color, Mathf.Pow(fall, power));
                }
            }
        }
    }

    public void Glow(Vector2 c, float r, Color color, float power = 2f) => Glow(c, r, r, color, power);

    // A colour worked out for every point
    public void Each(Func<float, float, Color> colour)
    {
        for (int py = 0; py < height; py++)
            for (int px = 0; px < width; px++)
                Blend(py * width + px, colour(left + (px + 0.5f) / ppu, bottom + (py + 0.5f) / ppu), 1f);
    }

    // Top to bottom wash between two heights (clamped beyond them)
    public void Gradient(float fromY, Color from, float toY, Color to)
    {
        for (int py = 0; py < height; py++)
        {
            float t = Mathf.Clamp01((bottom + (py + 0.5f) / ppu - fromY) / (toY - fromY));
            var color = Color.Lerp(from, to, t);
            for (int px = 0; px < width; px++) Blend(py * width + px, color, 1f);
        }
    }

    // Everything below a height line: hills, rooftops, ragged rock
    public void Ridge(Func<float, float> top, Color color)
    {
        for (int px = 0; px < width; px++)
        {
            float edge = (top(left + (px + 0.5f) / ppu) - bottom) * ppu;
            int rows = Mathf.Min(height, Mathf.CeilToInt(edge));
            for (int py = 0; py < rows; py++) Blend(py * width + px, color, Mathf.Clamp01(edge - py));
        }
    }

    // Light catching the edges that face (dx, dy): what makes a black silhouette readable
    public void Rim(Color color, float dx, float dy, float thickness)
    {
        int ox = Mathf.RoundToInt(dx * thickness * ppu), oy = Mathf.RoundToInt(dy * thickness * ppu);
        for (int py = 0; py < height; py++)
        {
            for (int px = 0; px < width; px++)
            {
                int i = py * width + px;
                var d = pixels[i];
                if (d.a <= 0f) continue;
                int sx = px + ox, sy = py + oy;
                if (Wrap > 0f) sx = (sx % width + width) % width;
                float beyond = sx < 0 || sx >= width || sy < 0 || sy >= height ? 0f : pixels[sy * width + sx].a;
                float a = color.a * (1f - beyond);
                if (a <= 0f) continue;
                pixels[i] = new Color(Mathf.Lerp(d.r, color.r * d.a, a), Mathf.Lerp(d.g, color.g * d.a, a),
                                      Mathf.Lerp(d.b, color.b * d.a, a), d.a);
            }
        }
    }

    // Stone and wood texture
    public void Grain(float amount, float size, int seed)
    {
        for (int py = 0; py < height; py++)
        {
            float y = (bottom + (py + 0.5f) / ppu) / size;
            for (int px = 0; px < width; px++)
            {
                int i = py * width + px;
                var d = pixels[i];
                if (d.a <= 0f) continue;
                float k = 1f + (Noise((left + (px + 0.5f) / ppu) / size, y, seed) - 0.5f) * 2f * amount;
                pixels[i] = new Color(d.r * k, d.g * k, d.b * k, d.a);
            }
        }
    }

    // Melts the picture away below a height
    public void FadeBelow(float from, float to)
    {
        for (int py = 0; py < height; py++)
        {
            float k = Mathf.Clamp01((bottom + (py + 0.5f) / ppu - from) / (to - from));
            if (k >= 1f) continue;
            for (int px = 0; px < width; px++)
            {
                var d = pixels[py * width + px];
                pixels[py * width + px] = new Color(d.r * k, d.g * k, d.b * k, d.a * k);
            }
        }
    }

    // ---- Depth: separate layers, shadows between them, and rounded shading ----

    // A clean sheet with the same size and coordinates, to shade on its own
    public Painter Layer() => new Painter(left, bottom, left + width / ppu, bottom + height / ppu, ppu);

    // The rectangle that has anything in it, grown by margin: layers are mostly empty
    bool Painted(int margin, out int x0, out int y0, out int x1, out int y1)
    {
        x0 = width; y0 = height; x1 = -1; y1 = -1;
        for (int y = 0; y < height; y++)
        {
            int row = y * width;
            for (int x = 0; x < width; x++)
            {
                if (pixels[row + x].a <= 0f) continue;
                if (x < x0) x0 = x;
                if (x > x1) x1 = x;
                if (y < y0) y0 = y;
                y1 = y;
            }
        }
        if (x1 < 0) return false;
        x0 = Mathf.Max(0, x0 - margin); y0 = Mathf.Max(0, y0 - margin);
        x1 = Mathf.Min(width - 1, x1 + margin); y1 = Mathf.Min(height - 1, y1 + margin);
        return true;
    }

    // Lays another sheet on top (same resolution), moved by offset. shadow darkens what lies just beneath.
    public void Stamp(Painter layer, Vector2 offset = default, float shadow = 0f)
    {
        if (!layer.Painted(0, out int x0, out int y0, out int x1, out int y1)) return;
        int ox = Mathf.RoundToInt((layer.left + offset.x - left) * ppu);
        int oy = Mathf.RoundToInt((layer.bottom + offset.y - bottom) * ppu);
        for (int pass = shadow > 0f ? 0 : 1; pass < 2; pass++)
        {
            int sx = pass == 0 ? Mathf.RoundToInt(0.035f * ppu) : 0;
            int sy = pass == 0 ? -Mathf.RoundToInt(0.05f * ppu) : 0;
            for (int y = y0; y <= y1; y++)
            {
                int ty = y + oy + sy;
                if (ty < 0 || ty >= height) continue;
                for (int x = x0; x <= x1; x++)
                {
                    int tx = x + ox + sx;
                    if (tx < 0 || tx >= width) continue;
                    var from = layer.pixels[y * layer.width + x];
                    if (from.a <= 0f) continue;
                    int i = ty * width + tx;
                    var to = pixels[i];
                    if (pass == 0)
                    {
                        float k = 1f - shadow * from.a;
                        pixels[i] = new Color(to.r * k, to.g * k, to.b * k, to.a);
                    }
                    else
                    {
                        float keep = 1f - from.a;
                        pixels[i] = new Color(from.r + to.r * keep, from.g + to.g * keep, from.b + to.b * keep,
                                              from.a + to.a * keep);
                    }
                }
            }
        }
    }

    // Treats the shape as a soft mound and lights it from (lx, ly): flat shapes become solid ones
    public void Sculpt(float radius, float strength, float shine = 0f, float lx = -0.55f, float ly = 0.75f)
    {
        int r = Mathf.Max(1, Mathf.RoundToInt(radius * ppu));
        if (!Painted(r * 2, out int x0, out int y0, out int x1, out int y1)) return;
        int w = x1 - x0 + 1, h = y1 - y0 + 1;
        var soft = new float[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) soft[y * w + x] = pixels[(y0 + y) * width + x0 + x].a;
        var spare = new float[w * h];
        for (int pass = 0; pass < 2; pass++)
        {
            Blur(soft, spare, w, h, 1, w, r);
            Blur(spare, soft, h, w, w, 1, r);
        }

        float scale = 1f / Mathf.Sqrt(lx * lx + ly * ly + 0.5f);
        float ux = lx * scale, uy = ly * scale, uz = 0.707f * scale;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int i = (y0 + y) * width + x0 + x, j = y * w + x;
                var d = pixels[i];
                if (d.a <= 0f) continue;
                float gx = (soft[x < w - 1 ? j + 1 : j] - soft[x > 0 ? j - 1 : j]) * r;
                float gy = (soft[y < h - 1 ? j + w : j] - soft[y > 0 ? j - w : j]) * r;
                float nx = -gx, ny = -gy, length = Mathf.Sqrt(nx * nx + ny * ny + 1f);
                float light = Mathf.Max(0f, (nx * ux + ny * uy + uz) / length);
                float k = Mathf.Max(0.15f, 1f + strength * (light - uz));
                float gleam = 0f;
                if (shine > 0f)
                {
                    float l2 = light * light, l4 = l2 * l2;
                    gleam = shine * l4 * l4 * l4 * d.a;
                }
                pixels[i] = new Color(Mathf.Min(d.a, d.r * k + gleam), Mathf.Min(d.a, d.g * k + gleam),
                                      Mathf.Min(d.a, d.b * k + gleam), d.a);
            }
        }
    }

    // One box blur along lines of `count` values spaced `step` apart
    static void Blur(float[] from, float[] to, int count, int lines, int step, int stride, int r)
    {
        float share = 1f / (2 * r + 1);
        for (int line = 0; line < lines; line++)
        {
            int start = line * stride;
            float sum = 0f;
            for (int k = 0; k <= r && k < count; k++) sum += from[start + k * step];
            for (int i = 0; i < count; i++)
            {
                to[start + i * step] = sum * share;
                if (i + r + 1 < count) sum += from[start + (i + r + 1) * step];
                if (i - r >= 0) sum -= from[start + (i - r) * step];
            }
        }
    }

    // Keeps the shape and replaces its colour: used for hit flashes
    public void Silhouette(Color color)
    {
        for (int i = 0; i < pixels.Length; i++)
        {
            float a = pixels[i].a;
            pixels[i] = new Color(color.r * a, color.g * a, color.b * a, a);
        }
    }

    public Texture2D ToTexture(bool repeat = false)
    {
        var data = new Color32[pixels.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            var p = pixels[i];
            if (p.a <= 0f) continue;
            float k = 1f / p.a;
            data[i] = new Color(Mathf.Clamp01(p.r * k), Mathf.Clamp01(p.g * k), Mathf.Clamp01(p.b * k),
                                Mathf.Clamp01(p.a));
        }
        // Give clear pixels beside an edge the edge's colour, so filtering leaves no dark fringe
        for (int py = 0; py < height; py++)
        {
            for (int px = 0; px < width; px++)
            {
                int i = py * width + px;
                if (data[i].a != 0) continue;
                int from = px > 0 && data[i - 1].a != 0 ? i - 1
                         : px < width - 1 && data[i + 1].a != 0 ? i + 1
                         : py > 0 && data[i - width].a != 0 ? i - width
                         : py < height - 1 && data[i + width].a != 0 ? i + width : -1;
                if (from >= 0) data[i] = new Color32(data[from].r, data[from].g, data[from].b, 0);
            }
        }

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.SetPixels32(data);
        texture.Apply(false, true);
        return texture;
    }

    // The pivot is given in the same world units as the shapes
    public Sprite ToSprite(float pivotX = 0f, float pivotY = 0f, bool repeat = false)
    {
        var pivot = new Vector2((pivotX - left) * ppu / width, (pivotY - bottom) * ppu / height);
        return Sprite.Create(ToTexture(repeat), new Rect(0f, 0f, width, height), pivot, ppu, 0,
                             SpriteMeshType.FullRect);
    }
}
