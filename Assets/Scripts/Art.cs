using System.Collections.Generic;
using UnityEngine;

// Runtime art: sprites cut from the painted atlas (tools/build_art.py -> Resources/art), floor textures, procedural soft shapes.
public static class Art
{
    static Texture2D[] atlas; static Dictionary<string, Sprite> sprites; static Dictionary<string, Vector2> sizes; static int ppu = 160;
    static Material _mat; public static Material Mat { get { if (_mat == null) _mat = new Material(Shader.Find("Sprites/Default")); return _mat; } }
    public static Font Font => _font ? _font : (_font = Resources.Load<Font>("Fredoka"));
    static Font _font;
    public static readonly Color Ink = new Color32(58, 40, 30, 255), Cream = new Color32(250, 243, 230, 255), Coral = new Color32(232, 104, 74, 255),
        Mint = new Color32(98, 196, 160, 255), Sun = new Color32(255, 200, 80, 255), WallTop = new Color32(246, 238, 226, 255), WallEdge = new Color32(176, 154, 128, 255);

    [System.Serializable] class PartJ { public int x, y, w, h; public float sw, sh, px, py; }
    static void Load()
    {
        if (sprites != null) return;
        sprites = new Dictionary<string, Sprite>(); sizes = new Dictionary<string, Vector2>();
        var js = Resources.Load<TextAsset>("art/art");
        if (js == null) { Debug.LogError("art atlas missing"); return; }
        var root = MiniJson.Parse(js.text) as Dictionary<string, object>; ppu = System.Convert.ToInt32(root["ppu"]);
        var pages = (List<object>)root["pages"]; atlas = new Texture2D[pages.Count];
        for (int i = 0; i < pages.Count; i++) { atlas[i] = Resources.Load<Texture2D>("art/atlas" + i); if (atlas[i] == null) Debug.LogError("atlas page missing " + i); }
        foreach (var kv in (Dictionary<string, object>)root["parts"])
        {
            var d = (Dictionary<string, object>)kv.Value; float F(string k) => System.Convert.ToSingle(d[k]);
            int pg = (int)F("pg"), x = (int)F("x"), y = (int)F("y"), w = (int)F("w"), h = (int)F("h"); var tex = atlas[pg]; int H = tex.height;
            var sp = Sprite.Create(tex, new Rect(x, H - y - h, w, h), new Vector2(F("px"), F("py")), ppu, 0, SpriteMeshType.FullRect);
            sp.name = kv.Key; sprites[kv.Key] = sp; sizes[kv.Key] = new Vector2(F("sw"), F("sh"));
        }
    }
    public static Sprite Get(string n) { Load(); return n != null && sprites.TryGetValue(n, out var s) ? s : null; }
    public static Vector2 Size(string n) { Load(); return sizes.TryGetValue(n, out var s) ? s : Vector2.one; }
    public static bool Has(string n) { Load(); return sprites.ContainsKey(n); }

    static Dictionary<string, Material> floorMats = new Dictionary<string, Material>();
    public static Material Floor(string n)
    {
        if (floorMats.TryGetValue(n, out var m)) return m;
        var t = Resources.Load<Texture2D>("art/floor_" + n); m = new Material(Shader.Find("Sprites/Default")) { mainTexture = t }; floorMats[n] = m; return m;
    }

    // ---- procedural soft textures
    static Dictionary<string, Sprite> proc = new Dictionary<string, Sprite>();
    static Sprite Proc(string key, int w, int h, System.Func<float, float, Color> f, Vector2 pivot, float ppuOverride = 0, TextureWrapMode wrap = TextureWrapMode.Clamp)
    {
        if (proc.TryGetValue(key, out var s)) return s;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = wrap, filterMode = FilterMode.Bilinear };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f((x + .5f) / w, (y + .5f) / h);
        t.SetPixels(px); t.Apply(false, true);
        s = Sprite.Create(t, new Rect(0, 0, w, h), pivot, ppuOverride > 0 ? ppuOverride : w, 0, SpriteMeshType.FullRect); proc[key] = s; return s;
    }
    public static Sprite White => Proc("white", 4, 4, (x, y) => Color.white, new Vector2(.5f, .5f), 4);
    // soft radial blob, 1 unit across
    public static Sprite Glow => Proc("glow", 128, 128, (x, y) => { float d = Mathf.Clamp01(new Vector2(x - .5f, y - .5f).magnitude * 2); float a = 1 - d; return new Color(1, 1, 1, a * a * (3 - 2 * a)); }, new Vector2(.5f, .5f));
    // soft ellipse contact shadow
    public static Sprite Blob => Proc("blob", 128, 128, (x, y) => { float d = Mathf.Clamp01(new Vector2(x - .5f, y - .5f).magnitude * 2); float a = Mathf.Clamp01((1 - d) / .55f); return new Color(1, 1, 1, a * a * (3 - 2 * a)); }, new Vector2(.5f, .5f));
    // gradient strip: opaque at v=0 -> clear at v=1 (ambient occlusion along walls), 1x1 unit, pivot bottom
    public static Sprite Fade => Proc("fade", 8, 64, (x, y) => { float a = 1 - y; return new Color(1, 1, 1, a * a); }, new Vector2(.5f, 0), 64);
    // sunlight through a window: soft-edged trapezoid widening away from the wall (pivot at the window, extends +y)
    public static Sprite SunPatch => Proc("sun", 128, 128, (x, y) =>
    {
        float half = Mathf.Lerp(.32f, .5f, y); float dx = Mathf.Abs(x - .5f); float e = Mathf.Clamp01((half - dx) / .12f);
        float a = e * e * (3 - 2 * e) * Mathf.Pow(1 - y, 1.3f); return new Color(1, 1, 1, a);
    }, new Vector2(.5f, 0));
    // vision cone texture: radial falloff along u (0 at the eyes -> 1 at range)
    public static Sprite ConeTex => Proc("cone", 64, 4, (x, y) => { float a = Mathf.Pow(1 - x, .8f); return new Color(1, 1, 1, a); }, new Vector2(0, .5f), 64);
    // quarter disc (door swing arc), pivot at the corner, extends +x/+y
    public static Sprite Quarter => Proc("quarter", 128, 128, (x, y) => { float d = Mathf.Sqrt(x * x + y * y); float a = Mathf.Clamp01((1 - d) * 60); float rim = Mathf.Clamp01(1 - Mathf.Abs(d - .97f) * 40); return new Color(1, 1, 1, Mathf.Max(a * .6f, rim)); }, new Vector2(0, 0));
    // five-point star (UI), soft edge
    public static Sprite Star => Proc("star", 128, 128, (x, y) =>
    {
        float dx = x - .5f, dy = y - .52f; float ang = Mathf.Atan2(dy, dx) + Mathf.PI / 2; float r = Mathf.Sqrt(dx * dx + dy * dy);
        float k = Mathf.PI * 2 / 5; float a = Mathf.Repeat(ang, k) - k / 2; float ro = .48f, ri = .2f;
        float edge = Mathf.Lerp(ri, ro, Mathf.Pow(1 - Mathf.Abs(a) / (k / 2), 1.6f));
        return new Color(1, 1, 1, Mathf.Clamp01((edge - r) * 90));
    }, new Vector2(.5f, .5f));
    public static Sprite Round(int r) => Proc("round" + r, 64, 64, (x, y) =>
    {
        float rr = r / 64f, px = Mathf.Min(x, 1 - x), py = Mathf.Min(y, 1 - y); float d = 1;
        if (px < rr && py < rr) d = Mathf.Clamp01((rr - new Vector2(rr - px, rr - py).magnitude) * 64 + .5f);
        return new Color(1, 1, 1, d);
    }, new Vector2(.5f, .5f));
    public static Sprite Vignette => Proc("vignette", 256, 256, (x, y) =>
    {
        float dx = (x - .5f) * 2, dy = (y - .5f) * 2; float r = Mathf.Sqrt(dx * dx * .7f + dy * dy * 1.1f); float a = Mathf.Clamp01((r - .65f) / .7f);
        return new Color(.12f, .06f, .02f, a * a * .45f);
    }, new Vector2(.5f, .5f));

    public static SpriteRenderer SR(string name, Sprite s, Color c, int order, Transform parent)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false); var r = g.AddComponent<SpriteRenderer>(); r.sprite = s; r.color = c; r.sortingOrder = order; r.sharedMaterial = Mat; return r;
    }
    public static SpriteRenderer Box(string name, Vector2 center, Vector2 size, Color c, int order, Transform parent, float rotDeg = 0)
    {
        var r = SR(name, White, c, order, parent); r.transform.localPosition = center; r.transform.localScale = new Vector3(size.x, size.y, 1); r.transform.localRotation = Quaternion.Euler(0, 0, rotDeg); return r;
    }
}
