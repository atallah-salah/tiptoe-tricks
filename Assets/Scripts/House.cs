using System.Collections.Generic;
using UnityEngine;

// Builds a level's house: garden, floors, walls with thickness (exterior thick, interior thin, merged where rooms meet),
// doors, windows with sunlight, ambient occlusion along walls, props with soft shadows; plus the walk grid and wall
// rectangles for line of sight.
public class House
{
    public readonly LevelDef L; public readonly Transform root; public Rect bounds;
    public readonly List<Rect> walls = new List<Rect>();            // solid rects (LOS + walk)
    public readonly List<SpriteRenderer> lights = new List<SpriteRenderer>();
    public readonly Dictionary<string, Transform> propT = new Dictionary<string, Transform>();
    public const float Cell = .2f; public int gw, gh; public bool[] block; Vector2 g0;
    const float ExtT = .28f, IntT = .16f;
    static readonly Color Glass = new Color32(170, 214, 236, 255), Frame = new Color32(255, 255, 255, 255);

    public House(LevelDef l, Transform parent)
    {
        L = l; root = new GameObject("House").transform; root.SetParent(parent, false); bounds = l.Bounds;
        Garden(); Floors(); Patches(); Walls(); Props(); Grid();
    }
    // ---------------------------------------------------------------- visuals
    MeshRenderer Quad(string name, Rect r, Material m, int order, float uvScale = .5f, Color? tint = null)
    {
        var g = new GameObject(name); g.transform.SetParent(root, false);
        var mesh = new Mesh(); mesh.vertices = new[] { new Vector3(r.xMin, r.yMin), new Vector3(r.xMax, r.yMin), new Vector3(r.xMax, r.yMax), new Vector3(r.xMin, r.yMax) };
        mesh.uv = new[] { new Vector2(r.xMin, r.yMin) * uvScale, new Vector2(r.xMax, r.yMin) * uvScale, new Vector2(r.xMax, r.yMax) * uvScale, new Vector2(r.xMin, r.yMax) * uvScale };
        var c = tint ?? Color.white; mesh.colors = new[] { c, c, c, c }; mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        g.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.sortingOrder = order; return mr;
    }
    void Garden()
    {
        var b = bounds; Quad("grass", new Rect(b.xMin - 30, b.yMin - 30, b.width + 60, b.height + 60), Art.Floor("grass"), -200, .4f);
        // stone path from the front door to the street
        foreach (var d in L.doors) if (d.front)
        {
            float x = d.a.x + d.len / 2;
            if (!d.vertical) Quad("path", new Rect(x - .75f, b.yMin - 30, 1.5f, 30 - .05f + (d.a.y - b.yMin)), Art.Floor("paving"), -190, .5f);
            Art.Box("mat", new Vector2(x, d.a.y - .42f), new Vector2(1.0f, .5f), new Color32(150, 98, 60, 255), -150, root);
            Art.Box("matIn", new Vector2(x, d.a.y - .42f), new Vector2(.86f, .38f), new Color32(178, 124, 78, 255), -149, root);
        }
        // house drop shadow on the lawn
        var hs = Art.SR("houseShadow", Art.Round(20), new Color(.1f, .14f, .04f, .28f), -180, root);
        hs.transform.localPosition = new Vector3(b.center.x + .18f, b.center.y - .24f); hs.transform.localScale = new Vector3(b.width + .9f, b.height + .9f, 1);
        // garden dressing: shrubs, flower beds
        var rnd = new System.Random(L.num * 31);
        for (int i = 0; i < 14; i++)
        {
            float side = (float)rnd.NextDouble(); Vector2 p;
            if (i % 2 == 0) p = new Vector2(Mathf.Lerp(b.xMin - 1.5f, b.xMax + 1.5f, side), b.yMax + .9f + (float)rnd.NextDouble() * 1.2f);
            else p = new Vector2(i % 4 == 1 ? b.xMin - 1.0f - (float)rnd.NextDouble() : b.xMax + 1.0f + (float)rnd.NextDouble(), Mathf.Lerp(b.yMin - 1, b.yMax + 1, side));
            string art = i % 3 == 0 ? "plant_monstera" : "plant_fig";
            var sh = Art.SR("shrubSh", Art.Get(art + "_sh"), new Color(1, 1, 1, .7f), -170, root); sh.transform.localPosition = p + new Vector2(.12f, -.16f);
            var s = Art.SR("shrub", Art.Get(art), Color.white, -169, root); s.transform.localPosition = p; s.transform.localRotation = Quaternion.Euler(0, 0, (float)rnd.NextDouble() * 360);
            float sc = .9f + (float)rnd.NextDouble() * .5f; s.transform.localScale = sh.transform.localScale = Vector3.one * sc;
        }
    }
    void Floors()
    {
        foreach (var r in L.rooms)
        {
            Quad("floor_" + r.name, r.r, Art.Floor(r.floor), r.outdoor ? -101 : -100, r.outdoor ? .4f : .5f);
            if (r.outdoor) continue;
            // ambient occlusion along all four walls + soft room-corner light from the windows
            AO(new Vector2(r.r.center.x, r.r.yMax), r.r.width, 180); AO(new Vector2(r.r.center.x, r.r.yMin), r.r.width, 0);
            AO(new Vector2(r.r.xMin, r.r.center.y), r.r.height, -90); AO(new Vector2(r.r.xMax, r.r.center.y), r.r.height, 90);
        }
    }
    void Patches() { foreach (var (r, f) in L.patches) { Quad("patch", r, Art.Floor(f), -99, .5f); var e = Art.SR("patchShade", Art.Round(20), new Color(.15f, .1f, .05f, .12f), -98, root); e.transform.localPosition = r.center + new Vector2(.04f, -.05f); e.transform.localScale = new Vector3(r.width + .1f, r.height + .1f, 1); e.sortingOrder = -100; } }
    void AO(Vector2 at, float len, float rot)
    {
        var s = Art.SR("ao", Art.Fade, new Color(.25f, .15f, .05f, .22f), -90, root); s.transform.localPosition = at; s.transform.localRotation = Quaternion.Euler(0, 0, rot);
        s.transform.localScale = new Vector3(len, .55f, 1);
    }
    bool InRoom(Vector2 p) { foreach (var r in L.rooms) if (r.r.Contains(p)) return true; return false; }
    bool Indoor(Vector2 p) { foreach (var r in L.rooms) if (!r.outdoor && r.r.Contains(p)) return true; return false; }
    bool Outdoor(Vector2 p) { foreach (var r in L.rooms) if (r.outdoor && r.r.Contains(p)) return true; return false; }
    bool OnOpening(List<Opening> list, Vector2 p, bool vertical, out Opening hit)
    {
        foreach (var o in list) if (o.vertical == vertical)
        {
            if (vertical && Mathf.Abs(p.x - o.a.x) < .01f && p.y > o.a.y && p.y < o.a.y + o.len) { hit = o; return true; }
            if (!vertical && Mathf.Abs(p.y - o.a.y) < .01f && p.x > o.a.x && p.x < o.a.x + o.len) { hit = o; return true; }
        }
        hit = null; return false;
    }
    // sample every wall line in .05 steps -> runs of (exterior | interior | door | window)
    void Walls()
    {
        var hs = new SortedSet<float>(); var vs = new SortedSet<float>();
        foreach (var r in L.rooms) { hs.Add(r.r.yMin); hs.Add(r.r.yMax); vs.Add(r.r.xMin); vs.Add(r.r.xMax); }
        foreach (var y in hs) Line(y, false); foreach (var x in vs) Line(x, true);
        // corner posts so thick exterior walls meet cleanly
        foreach (var r in L.rooms) if (!r.outdoor) foreach (var c in new[] { new Vector2(r.r.xMin, r.r.yMin), new Vector2(r.r.xMax, r.r.yMin), new Vector2(r.r.xMin, r.r.yMax), new Vector2(r.r.xMax, r.r.yMax) })
            WallBox(new Rect(c.x - ExtT / 2, c.y - ExtT / 2, ExtT, ExtT), false);
    }
    void Line(float k, bool vertical)
    {
        const float st = .05f; float a0 = vertical ? bounds.yMin : bounds.xMin, a1 = vertical ? bounds.yMax : bounds.xMax;
        int type = -1; float runStart = 0; Opening runOp = null;
        for (float s = a0 + st / 2; s < a1 + st; s += st)
        {
            int t = -1; Opening op = null;
            if (s < a1)
            {
                Vector2 p = vertical ? new Vector2(k, s) : new Vector2(s, k);
                Vector2 n = vertical ? new Vector2(.02f, 0) : new Vector2(0, .02f);
                bool A = InRoom(p + n), B = InRoom(p - n);
                bool iA = Indoor(p + n), iB = Indoor(p - n), oA = Outdoor(p + n), oB = Outdoor(p - n);
                if ((A || B) && RoomAt(p + n) == RoomAt(p - n)) { /* inside one room: no wall */ }
                else if (A || B)
                {
                    t = iA && iB ? 1 : (iA || iB) ? 0 : (oA && oB) ? -1 : 4;
                    if (OnOpening(L.doors, p, vertical, out op)) t = 2; else if (OnOpening(L.windows, p, vertical, out op)) t = 3;
                }
            }
            if (t != type || op != runOp)
            {
                if (type >= 0) Run(k, vertical, runStart, s - st / 2, type, runOp);
                type = t; runStart = s - st / 2; runOp = op;
            }
        }
    }
    void Run(float k, bool vertical, float a, float b, int type, Opening op)
    {
        float th = type == 1 ? IntT : ExtT; if (type >= 2) th = op != null && IsExterior(op) ? ExtT : IntT;
        Rect R = vertical ? new Rect(k - th / 2, a, th, b - a) : new Rect(a, k - th / 2, b - a, th);
        if (type == 4) { Fence(R, vertical); return; }
        if (type == 0 || type == 1) { WallBox(R, type == 1); return; }
        if (type == 3) { Window(R, vertical, k); walls.Add(R); return; }
        Door(R, vertical, op);
    }
    bool IsExterior(Opening o) { Vector2 m = o.vertical ? new Vector2(o.a.x, o.a.y + o.len / 2) : new Vector2(o.a.x + o.len / 2, o.a.y); Vector2 n = o.vertical ? new Vector2(.05f, 0) : new Vector2(0, .05f); return !(Indoor(m + n) && Indoor(m - n)); }
    // garden fence: weathered boards with posts; blocks walking (and sight, it is tall)
    void Fence(Rect r, bool vertical)
    {
        float th = .12f; Rect R = vertical ? new Rect(r.center.x - th / 2, r.yMin, th, r.height) : new Rect(r.xMin, r.center.y - th / 2, r.width, th);
        walls.Add(R);
        Art.Box("fenceSh", R.center + new Vector2(.05f, -.07f), R.size + Vector2.one * .06f, new Color(.1f, .14f, .04f, .25f), 290, root);
        Art.Box("fence", R.center, R.size, new Color32(176, 128, 84, 255), 291, root);
        float len = vertical ? R.height : R.width; int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.2f));
        for (int i = 0; i <= n; i++) { float t = i / (float)n; var c = vertical ? new Vector2(R.center.x, R.yMin + t * R.height) : new Vector2(R.xMin + t * R.width, R.center.y); Art.Box("post", c, Vector2.one * .2f, new Color32(132, 92, 58, 255), 292, root); Art.Box("postHi", c + new Vector2(-.02f, .02f), Vector2.one * .12f, new Color32(160, 116, 76, 255), 293, root); }
        Art.Box("fenceHi", R.center + (vertical ? new Vector2(-.025f, 0) : new Vector2(0, .025f)), vertical ? new Vector2(.03f, R.height) : new Vector2(R.width, .03f), new Color(1, .9f, .75f, .35f), 292, root);
    }
    void WallBox(Rect r, bool interior)
    {
        walls.Add(r);
        Art.Box("wallEdge", r.center, r.size + Vector2.one * .05f, Art.WallEdge, 300, root);
        Art.Box("wall", r.center, r.size, Art.WallTop, 301, root);
        // subtle top highlight so walls read as raised
        Art.Box("wallHi", r.center + new Vector2(-.012f, .012f), r.size - Vector2.one * .05f, new Color(1, 1, 1, .35f), 302, root);
    }
    void Window(Rect r, bool vertical, float k)
    {
        Art.Box("winEdge", r.center, r.size + Vector2.one * .05f, Art.WallEdge, 300, root);
        Art.Box("winSill", r.center, r.size, Frame, 301, root);
        var gs = vertical ? new Vector2(r.width * .34f, r.height - .1f) : new Vector2(r.width - .1f, r.height * .34f);
        Art.Box("glass", r.center, gs, Glass, 302, root);
        Art.Box("glassHi", r.center + (vertical ? new Vector2(0, r.height * .15f) : new Vector2(-r.width * .15f, 0)), vertical ? new Vector2(gs.x, r.height * .2f) : new Vector2(r.width * .2f, gs.y), new Color(1, 1, 1, .55f), 303, root);
        // sunlight falling into the room (the side that is indoors)
        Vector2 c = r.center; Vector2 inward = vertical ? (InRoom(c + new Vector2(.3f, 0)) ? Vector2.right : Vector2.left) : (InRoom(c + new Vector2(0, .3f)) ? Vector2.up : Vector2.down);
        var sun = Art.SR("sun", Art.SunPatch, new Color(1f, .93f, .7f, .32f), -60, root);
        sun.transform.localPosition = c; float len = vertical ? r.height : r.width;
        sun.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(inward.y, inward.x) * Mathf.Rad2Deg - 90 + 12);
        sun.transform.localScale = new Vector3(len * 1.25f, 2.3f, 1);
        // and a cool daylight wash on the garden side
        var wash = Art.SR("wash", Art.Glow, new Color(1f, .97f, .86f, .14f), -59, root); wash.transform.localPosition = c + inward * .9f; wash.transform.localScale = new Vector3(len * 1.8f, len * 1.8f, 1);
    }
    void Door(Rect r, bool vertical, Opening op)
    {
        bool ext = IsExterior(op);
        // threshold strip + door leaf swung open 80 degrees from a hinge
        Art.Box("threshold", r.center, r.size, ext ? new Color32(150, 110, 72, 255) : new Color32(200, 170, 130, 255), -80, root);
        float len = op.len; Vector2 hinge = vertical ? new Vector2(op.a.x, op.a.y) : new Vector2(op.a.x, op.a.y);
        Vector2 into = vertical ? (InRoom(hinge + new Vector2(.3f, .3f)) ? Vector2.right : Vector2.left) : (InRoom(hinge + new Vector2(.3f, .3f)) ? Vector2.up : Vector2.down);
        float baseAng = vertical ? 90 : 0; float swing = vertical ? (into.x > 0 ? -80 : 80) : (into.y > 0 ? 80 : -80);
        var leafPivot = new GameObject("doorPivot").transform; leafPivot.SetParent(root, false); leafPivot.localPosition = hinge; leafPivot.localRotation = Quaternion.Euler(0, 0, baseAng + swing);
        float sgn = Mathf.Sign(swing);
        var arc = Art.SR("swingArc", Art.Quarter, new Color(.3f, .2f, .1f, .07f), -85, leafPivot); arc.transform.localRotation = Quaternion.Euler(0, 0, sgn > 0 ? -90 : 0); arc.transform.localScale = new Vector3(len * .94f, len * .94f, 1);
        if (sgn < 0) arc.transform.localRotation = Quaternion.Euler(0, 0, 0); else arc.transform.localRotation = Quaternion.Euler(0, 0, -90);
        float lt = ext ? .13f : .11f;
        var lsh = Art.SR("doorShadow", Art.White, new Color(.2f, .12f, .05f, .2f), 40, leafPivot); lsh.transform.localPosition = new Vector3(len * .47f + .04f, -.07f); lsh.transform.localScale = new Vector3(len * .94f, lt + .05f, 1);
        var le = Art.SR("doorEdge", Art.White, ext ? new Color32(92, 58, 34, 255) : new Color32(120, 82, 50, 255), 41, leafPivot); le.transform.localPosition = new Vector3(len * .47f, 0); le.transform.localScale = new Vector3(len * .94f, lt, 1);
        var l = Art.SR("door", Art.White, ext ? new Color32(150, 98, 60, 255) : new Color32(204, 160, 110, 255), 42, leafPivot); l.transform.localPosition = new Vector3(len * .47f, 0); l.transform.localScale = new Vector3(len * .9f, lt * .7f, 1);
        var lhi = Art.SR("doorHi", Art.White, new Color(1, .92f, .8f, .35f), 43, leafPivot); lhi.transform.localPosition = new Vector3(len * .47f, lt * .12f); lhi.transform.localScale = new Vector3(len * .84f, lt * .18f, 1);
        var kn = Art.SR("knob", Art.Glow, new Color32(236, 200, 96, 255), 44, leafPivot); kn.transform.localPosition = new Vector3(len * .84f, 0); kn.transform.localScale = Vector3.one * .11f;
        // frame posts
        Vector2 a = vertical ? new Vector2(op.a.x, op.a.y) : op.a, b = vertical ? new Vector2(op.a.x, op.a.y + op.len) : new Vector2(op.a.x + op.len, op.a.y);
        float th = ext ? ExtT : IntT;
        foreach (var p in new[] { a, b }) { var rr = new Rect(p.x - th / 2 - (vertical ? 0 : 0), p.y - th / 2, th, th); WallBox(rr, !ext); }
    }
    void Props()
    {
        foreach (var p in L.props)
        {
            bool rug = p.art.StartsWith("rug"); var t = new GameObject(p.id).transform; t.SetParent(root, false); t.localPosition = p.p; t.localRotation = Quaternion.Euler(0, 0, p.rot); t.localScale = Vector3.one * p.scale;
            if (Art.Has(p.art + "_sh")) { var sh = Art.SR("shadow", Art.Get(p.art + "_sh"), new Color(1, 1, 1, .62f), 10, t); sh.transform.position = (Vector3)p.p + new Vector3(.1f, -.14f, 0); }
            var r = Art.SR("art", Art.Get(p.art), Color.white, rug ? -40 : 20 + Mathf.RoundToInt(-p.p.y * 2), t);
            if (p.art == "parasol") { r.sortingOrder = 185; r.color = new Color(1, 1, 1, .93f); }
            if (p.art == "gnome" || p.art == "slippers" || p.art == "teddy" || p.art == "blocks" || p.art == "toys" || p.art == "sprinkler") r.sortingOrder = -20;
            if (p.art.StartsWith("dog_bed")) r.sortingOrder = -30;
            propT[p.id] = t;
            if (p.art == "floor_lamp") { var g = Art.SR("lampGlow", Art.Glow, new Color(1f, .9f, .6f, L.night ? .55f : .35f), -58, root); g.transform.localPosition = p.p; g.transform.localScale = Vector3.one * (L.night ? 4.2f : 2.6f); if (L.night) lights.Add(g); }
        }
    }
    public Rect PropRect(PropDef p)
    {
        var s = Art.Size(p.art) * p.scale; bool rot = Mathf.Abs(Mathf.DeltaAngle(p.rot, 90)) < 45 || Mathf.Abs(Mathf.DeltaAngle(p.rot, -90)) < 45; if (rot) s = new Vector2(s.y, s.x);
        return new Rect(p.p.x - s.x / 2, p.p.y - s.y / 2, s.x, s.y);
    }
    // ---------------------------------------------------------------- walk grid
    void Grid()
    {
        g0 = new Vector2(bounds.xMin - 1.5f, bounds.yMin - 2.5f); gw = Mathf.CeilToInt((bounds.width + 3) / Cell); gh = Mathf.CeilToInt((bounds.height + 4) / Cell); block = new bool[gw * gh];
        const float rad = .2f;
        for (int y = 0; y < gh; y++) for (int x = 0; x < gw; x++)
        {
            var c = CellPos(x, y); bool b = !InRoom(c) && !(c.y < bounds.yMin && c.y > bounds.yMin - 2.4f && NearFrontPath(c));
            if (!b) foreach (var w in walls) if (c.x > w.xMin - rad && c.x < w.xMax + rad && c.y > w.yMin - rad && c.y < w.yMax + rad) { b = true; break; }
            if (!b) foreach (var p in L.props) if (p.solid && !p.art.StartsWith("rug") && p.art != "parasol") { var r = PropRect(p); r.xMin += .08f; r.xMax -= .08f; r.yMin += .08f; r.yMax -= .08f; if (c.x > r.xMin - rad && c.x < r.xMax + rad && c.y > r.yMin - rad && c.y < r.yMax + rad) { b = true; break; } }
            block[y * gw + x] = b;
        }
    }
    bool NearFrontPath(Vector2 c) { foreach (var d in L.doors) if (d.front && !d.vertical && Mathf.Abs(c.x - (d.a.x + d.len / 2)) < .7f) return true; return false; }
    public Vector2 CellPos(int x, int y) => g0 + new Vector2((x + .5f) * Cell, (y + .5f) * Cell);
    public Vector2Int ToCell(Vector2 p) => new Vector2Int(Mathf.Clamp(Mathf.FloorToInt((p.x - g0.x) / Cell), 0, gw - 1), Mathf.Clamp(Mathf.FloorToInt((p.y - g0.y) / Cell), 0, gh - 1));
    public bool Blocked(Vector2Int c) => c.x < 0 || c.y < 0 || c.x >= gw || c.y >= gh || block[c.y * gw + c.x];
    public bool Walkable(Vector2 p) => !Blocked(ToCell(p));
    public bool LOS(Vector2 a, Vector2 b)
    {
        foreach (var w in walls) if (SegRect(a, b, w)) return false; return true;
    }
    static bool SegRect(Vector2 a, Vector2 b, Rect r)
    {
        float t0 = 0, t1 = 1; Vector2 d = b - a;
        float[] p = { -d.x, d.x, -d.y, d.y }, q = { a.x - r.xMin, r.xMax - a.x, a.y - r.yMin, r.yMax - a.y };
        for (int i = 0; i < 4; i++) { if (Mathf.Abs(p[i]) < 1e-6f) { if (q[i] < 0) return false; continue; } float t = q[i] / p[i]; if (p[i] < 0) { if (t > t1) return false; if (t > t0) t0 = t; } else { if (t < t0) return false; if (t < t1) t1 = t; } }
        return true;
    }
    public float Ray(Vector2 a, Vector2 dir, float max)
    {
        float best = max; foreach (var w in walls)
        {
            Vector2 b = a + dir * best; if (!SegRect(a, b, w)) continue;
            float lo = 0, hi = best; for (int i = 0; i < 12; i++) { float m = (lo + hi) / 2; if (SegRect(a, a + dir * m, w)) hi = m; else lo = m; } best = lo;
        }
        return best;
    }
    // A* over the 8-connected grid, then string-pulled with line-of-walk checks
    public List<Vector2> Path(Vector2 from, Vector2 to)
    {
        var s = ToCell(from); var g = ToCell(to); if (Blocked(g)) g = Nearest(g); if (Blocked(s)) s = Nearest(s);
        var open = new SortedSet<(float, int)>(); var gs = new Dictionary<int, float>(); var came = new Dictionary<int, int>(); int S = s.y * gw + s.x, G = g.y * gw + g.x;
        gs[S] = 0; open.Add((H(s, g), S)); int it = 0;
        while (open.Count > 0 && it++ < 40000)
        {
            var cur = open.Min; open.Remove(cur); int c = cur.Item2; if (c == G) break; int cx = c % gw, cy = c / gw;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue; int nx = cx + dx, ny = cy + dy; if (Blocked(new Vector2Int(nx, ny))) continue;
                if (dx != 0 && dy != 0 && (Blocked(new Vector2Int(cx + dx, cy)) || Blocked(new Vector2Int(cx, cy + dy)))) continue;
                int n = ny * gw + nx; float ng = gs[c] + (dx != 0 && dy != 0 ? 1.414f : 1f);
                if (gs.TryGetValue(n, out var old) && old <= ng) continue;
                if (gs.ContainsKey(n)) open.Remove((old + H(new Vector2Int(nx, ny), g), n));
                gs[n] = ng; came[n] = c; open.Add((ng + H(new Vector2Int(nx, ny), g), n));
            }
        }
        var cells = new List<Vector2>(); if (!came.ContainsKey(G) && S != G) return cells;
        for (int c = G; c != S; c = came[c]) cells.Add(CellPos(c % gw, c / gw)); cells.Reverse();
        if (cells.Count > 0) cells[cells.Count - 1] = Walkable(to) ? to : cells[cells.Count - 1];
        // string pulling
        var outp = new List<Vector2>(); Vector2 anchor = from; int k = 0;
        while (k < cells.Count) { int far = k; for (int j = cells.Count - 1; j > k; j--) if (WalkLine(anchor, cells[j])) { far = j; break; } outp.Add(cells[far]); anchor = cells[far]; k = far + 1; }
        return outp;
    }
    float H(Vector2Int a, Vector2Int b) { int dx = Mathf.Abs(a.x - b.x), dy = Mathf.Abs(a.y - b.y); return (dx + dy) + (1.414f - 2) * Mathf.Min(dx, dy); }
    Vector2Int Nearest(Vector2Int c) { for (int r = 1; r < 12; r++) for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++) { var n = new Vector2Int(c.x + dx, c.y + dy); if (!Blocked(n)) return n; } return c; }
    public bool WalkLine(Vector2 a, Vector2 b) { float d = Vector2.Distance(a, b); int n = Mathf.CeilToInt(d / (Cell * .5f)); for (int i = 1; i <= n; i++) if (!Walkable(Vector2.Lerp(a, b, i / (float)n))) return false; return true; }
    public RoomDef RoomAt(Vector2 p) { foreach (var r in L.rooms) if (r.r.Contains(p)) return r; return null; }
}
