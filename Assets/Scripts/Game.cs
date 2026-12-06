using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Tiptoe Tricks: top-down prank-the-neighbour stealth. Same rules as Prank Next Door (routine through rooms, vision cone,
// hotspots + inventory items, hide spots, rage, combo, audience rating, caught = fail, stars), new top-down house.
public class Actor
{
    public Rig rig; public Vector2 pos; public List<Vector2> path = new List<Vector2>(); public float speed = 2.2f, vel, face = 90; public bool moving;
    public string state = "idle"; public float t; public PropDef at;
}
public class Game : MonoBehaviour
{
    public static Game I; Camera cam; LevelDef L; House H; Transform world;
    Actor pl, nb; DogRig dog; bool sneak; int st; // 0 menu, 1 play
    // neighbour
    int ri; float suspicion; bool chasing; MeshFilter coneMF; MeshRenderer coneMR; Mesh cone; float coneHot;
    // ui
    Canvas C; GameObject menuRoot, hudRoot; Text timerT, toastT, levelT, sneakT; Image rageFill, rateFill, toastBg; float toastTime, timeLeft;
    Vector3 camVel; float camSizeVel, camSize = 2.75f; float dbgSpeed = 1;
    readonly List<(Transform t, PropDef p)> badges = new List<(Transform, PropDef)>();

    void Awake()
    {
        I = this;
#if UNITY_WEBGL && !UNITY_EDITOR
        Application.targetFrameRate = -1;
#else
        Application.targetFrameRate = 60;
#endif
        QualitySettings.vSyncCount = 0; Input.multiTouchEnabled = true;
        cam = Camera.main; BuildUI(); LoadLevel(0, true); ShowMenu();
    }
    // JS test hook: unityInstance.SendMessage('Game','Cmd','level 1')
    public void Cmd(string c)
    {
        var a = c.Split(' '); string arg = a.Length > 1 ? a[1] : ""; var ci = System.Globalization.CultureInfo.InvariantCulture;
        if (a[0] == "level") { LoadLevel(int.Parse(arg) - 1, false); Play(); }
        else if (a[0] == "menu") ShowMenu();
        else if (a[0] == "go") Play();
        else if (a[0] == "tap") { var p = arg.Split(','); TapWorld(new Vector2(float.Parse(p[0], ci), float.Parse(p[1], ci))); }
        else if (a[0] == "pos") { var p = arg.Split(','); pl.pos = new Vector2(float.Parse(p[0], ci), float.Parse(p[1], ci)); pl.path.Clear(); }
        else if (a[0] == "zoom") camSize = float.Parse(arg, ci);
        else if (a[0] == "speed") dbgSpeed = float.Parse(arg, ci);
        else if (a[0] == "sneak") ToggleSneak();
        else if (a[0] == "step") { ri = int.Parse(arg) % L.routine.Count; StartStep(); }
        else if (a[0] == "adv") { float d = float.Parse(arg, ci); float w = d; while (w > 0) { float s = Mathf.Min(.05f, w); Step(s); w -= s; } Cam(d, false); }
    }
    // ===================================================================== level
    void LoadLevel(int i, bool demo)
    {
        if (world != null) Destroy(world.gameObject);
        L = LevelDef.All[Mathf.Clamp(i, 0, LevelDef.All.Count - 1)];
        world = new GameObject("World").transform; H = new House(L, world); badges.Clear();
        nb = new Actor { rig = new Rig(world, "Crabtree", RigDef.Crab, 150, 1.7f), speed = 1.55f };
        var first = L.P(L.routine[0].at); nb.pos = first.use; nb.face = first.useFace; ri = 0; StartStep(); nb.t = 3;
        pl = new Actor { rig = new Rig(world, "Pip", RigDef.Pip, 170, .3f), speed = 2.4f, pos = L.start, face = 90 };
        if (L.dog) { dog = new DogRig(world, 60); dog.Update(0, L.dogPos, L.dogFace, true); } else dog = null;
        // vision cone
        var cg = new GameObject("cone"); cg.transform.SetParent(world, false); coneMF = cg.AddComponent<MeshFilter>(); coneMR = cg.AddComponent<MeshRenderer>();
        coneMR.sharedMaterial = Art.Mat; coneMR.sortingOrder = 90; cone = new Mesh(); cone.MarkDynamic(); coneMF.sharedMesh = cone;
        // interaction badges over props
        foreach (var p in L.props)
        {
            string kind = p.prank != null ? "prank" : p.give != null ? "give" : p.hide != null ? "hide" : null; if (kind == null) continue;
            var b = new GameObject("badge_" + p.id).transform; b.SetParent(world, false);
            Color bg = kind == "prank" ? Art.Coral : kind == "give" ? Art.Sun : Art.Cream;
            var ring = Art.SR("ring", Art.Round(32), new Color(1, 1, 1, .95f), 400, b); ring.transform.localScale = Vector3.one * .36f;
            var disc = Art.SR("disc", Art.Round(32), bg, 401, b); disc.transform.localScale = Vector3.one * .3f;
            var tm = new GameObject("g").AddComponent<TextMesh>(); tm.transform.SetParent(b, false); tm.font = Art.Font; tm.text = kind == "prank" ? "!" : kind == "give" ? "?" : "~"; tm.fontSize = 64; tm.characterSize = .045f; tm.anchor = TextAnchor.MiddleCenter; tm.color = kind == "hide" ? Art.Ink : Color.white;
            var mr = tm.GetComponent<MeshRenderer>(); mr.sharedMaterial = Art.Font.material; mr.sortingOrder = 402; tm.transform.localPosition = new Vector3(0, .01f, 0);
            badges.Add((b, p));
        }
        timeLeft = L.time; suspicion = 0; chasing = false; sneak = false;
        var bnd = L.Bounds; cam.transform.position = new Vector3(demo ? bnd.center.x : pl.pos.x, demo ? bnd.center.y : pl.pos.y, -10); camVel = Vector3.zero;
        if (levelT != null) levelT.text = "LEVEL " + L.num + "  ·  " + L.title.ToUpper();
    }
    void ShowMenu() { st = 0; menuRoot.SetActive(true); hudRoot.SetActive(false); }
    void Play() { st = 1; menuRoot.SetActive(false); hudRoot.SetActive(true); Toast(L.blurb, 3.5f); }
    // ===================================================================== update
    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, .1f) * dbgSpeed;
        if (st == 1) HandleInput();
        float w = dt; while (w > 0) { float s = Mathf.Min(.05f, w); Step(s); w -= s; }
        Cam(dt, false); HUD(dt);
    }
    void Step(float dt)
    {
        if (dt <= 0) return;
        if (st == 1) { timeLeft = Mathf.Max(0, timeLeft - dt); }
        Move(pl, dt, sneak ? .55f : 1f); Neighbour(dt);
        pl.rig.Update(dt, pl.pos, pl.face, new RigIn { sneak = sneak ? 1 : 0 });
        nb.rig.Update(dt, nb.pos, nb.face, new RigIn { sit = nb.state == "sit" ? 1 : 0, reach = nb.state == "use" ? 1 : 0, run = chasing ? 1 : 0, angry = chasing ? .4f : 0 });
        dog?.Update(dt, L.dogPos, L.dogFace, true);
        Cone(dt);
        float tt = Time.time; foreach (var (b, p) in badges) { var r = H.PropRect(p); b.localPosition = new Vector3(r.center.x + r.width * .28f, r.center.y + r.height * .3f + Mathf.Sin(tt * 2.4f + p.p.x) * .04f, 0); }
    }
    // eased path following (accelerate / brake into the goal), heading follows motion
    void Move(Actor a, float dt, float mul)
    {
        a.moving = false;
        if (a.path.Count == 0) { a.vel = Mathf.MoveTowards(a.vel, 0, 10 * dt); return; }
        float remain = 0; Vector2 q = a.pos; foreach (var p in a.path) { remain += Vector2.Distance(q, p); q = p; }
        float want = Mathf.Min(a.speed * mul, Mathf.Sqrt(2 * 7f * remain) + .25f);
        a.vel = a.vel < want ? Mathf.Min(want, a.vel + 8f * dt) : Mathf.Max(want, a.vel - 9f * dt);
        float mv = Mathf.Max(.3f, a.vel) * dt;
        while (mv > 0 && a.path.Count > 0)
        {
            var d = a.path[0] - a.pos; float l = d.magnitude;
            if (l < 1e-3f) { a.path.RemoveAt(0); continue; }
            a.face = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; a.moving = true;
            if (mv >= l) { a.pos = a.path[0]; a.path.RemoveAt(0); mv -= l; } else { a.pos += d / l * mv; mv = 0; }
        }
    }
    // ===================================================================== neighbour routine + detection
    void StartStep()
    {
        var s = L.routine[ri]; var p = L.P(s.at); nb.at = p; nb.state = "walk"; nb.path = H.Path(nb.pos, p.use);
    }
    void Neighbour(float dt)
    {
        if (chasing)
        {
            nb.speed = 2.6f; if ((nb.path.Count == 0 || Random.value < dt * 3) && pl != null) nb.path = H.Path(nb.pos, pl.pos);
            Move(nb, dt, 1); if (Vector2.Distance(nb.pos, pl.pos) < .6f) Caught(); return;
        }
        nb.speed = 1.55f;
        if (nb.state == "walk")
        {
            Move(nb, dt, 1);
            if (nb.path.Count == 0 && nb.vel < .4f) { var s = L.routine[ri]; nb.state = s.act; nb.t = s.dur; nb.face = nb.at.useFace; if (s.act == "sit") nb.path.Add(nb.at.use); }
        }
        else
        {
            Move(nb, dt, .6f); nb.face = Mathf.MoveTowardsAngle(nb.face, nb.at.useFace, 360 * dt);
            nb.t -= dt; if (nb.t <= 0) { ri = (ri + 1) % L.routine.Count; StartStep(); }
        }
    }
    Vector2 Eye => nb.pos + (Vector2)(Quaternion.Euler(0, 0, nb.rig.ang * Mathf.Rad2Deg) * new Vector2(.12f, 0));
    float LookDeg => (nb.rig.ang + nb.rig.headRel * .8f) * Mathf.Rad2Deg;
    const float ConeHalf = 36, ConeRange = 4.4f;
    void Cone(float dt)
    {
        Vector2 e = Eye; float look = LookDeg; int n = 40; var v = new Vector3[n + 2]; var c = new Color[n + 2]; var uv = new Vector2[n + 2]; var tri = new int[n * 3];
        bool seen = false;
        if (pl != null && st == 1)
        {
            var d = pl.pos - e; float dist = d.magnitude; float ang = Mathf.Abs(Mathf.DeltaAngle(look, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg));
            seen = dist < ConeRange && ang < ConeHalf && H.LOS(e, pl.pos) && nb.state != "sit" || (dist < ConeRange && ang < ConeHalf && H.LOS(e, pl.pos) && nb.state == "sit" && dist < 2.6f);
            if (sneak && dist > 2.2f) seen = false;
        }
        suspicion = Mathf.Clamp01(suspicion + (seen ? dt * 1.6f : -dt * .5f));
        if (suspicion >= 1 && !chasing) { chasing = true; Toast("HEY! Come back here!", 1.6f); }
        coneHot += ((seen || chasing ? 1 : 0) - coneHot) * (1 - Mathf.Exp(-6 * dt));
        Color cc = Color.Lerp(new Color(1f, .86f, .42f, .46f), new Color(1f, .32f, .22f, .55f), coneHot);
        v[0] = e; c[0] = cc; uv[0] = Vector2.zero;
        for (int i = 0; i <= n; i++)
        {
            float a = (look - ConeHalf + 2 * ConeHalf * i / n) * Mathf.Deg2Rad; var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); float r = H.Ray(e, dir, ConeRange);
            v[i + 1] = e + dir * r; var cf = cc; cf.a *= .12f + .3f * Mathf.Pow(1 - r / ConeRange, .7f); c[i + 1] = cf; uv[i + 1] = Vector2.one;
            if (i < n) { tri[i * 3] = 0; tri[i * 3 + 1] = i + 2; tri[i * 3 + 2] = i + 1; }
        }
        cone.Clear(); cone.vertices = v; cone.colors = c; cone.uv = uv; cone.triangles = tri;
    }
    void Caught() { chasing = false; suspicion = 0; Toast("CAUGHT! Mr. Crabtree marches Pip home.", 2.5f); pl.pos = L.start; pl.path.Clear(); StartStep(); }
    // ===================================================================== input
    void HandleInput()
    {
        bool down = false; Vector2 sp = default;
        if (Input.touchCount > 0) { var t = Input.GetTouch(0); if (t.phase == TouchPhase.Began && !EventSystem.current.IsPointerOverGameObject(t.fingerId)) { down = true; sp = t.position; } }
        else if (Input.GetMouseButtonDown(0) && !EventSystem.current.IsPointerOverGameObject()) { down = true; sp = Input.mousePosition; }
        if (down) TapWorld(cam.ScreenToWorldPoint(sp));
    }
    void TapWorld(Vector2 w)
    {
        PropDef hit = null; foreach (var p in L.props) { if (p.use == Vector2.zero && p.hide == null) continue; var r = H.PropRect(p); r.xMin -= .2f; r.xMax += .2f; r.yMin -= .2f; r.yMax += .2f; if (r.Contains(w)) { hit = p; break; } }
        Vector2 goal = hit != null ? (hit.use != Vector2.zero ? hit.use : NearestFree(hit)) : w;
        pl.path = H.Path(pl.pos, goal); if (hit != null) Toast(hit.prank != null ? "Set a prank here..." : hit.give != null ? "Search it..." : "Hide " + hit.hide, 1.4f);
        TapRipple(w);
    }
    Vector2 NearestFree(PropDef p) { var r = H.PropRect(p); foreach (var o in new[] { Vector2.down, Vector2.up, Vector2.left, Vector2.right }) { var c = r.center + Vector2.Scale(o, r.size * .5f + Vector2.one * .35f); if (H.Walkable(c)) return c; } return r.center; }
    void TapRipple(Vector2 w)
    {
        var s = Art.SR("tap", Art.Round(32), new Color(1, 1, 1, .5f), 380, world); s.transform.localPosition = w; StartCoroutine(Ripple(s));
    }
    System.Collections.IEnumerator Ripple(SpriteRenderer s)
    { for (float t = 0; t < .45f; t += Time.deltaTime) { if (s == null) yield break; float k = t / .45f; s.transform.localScale = Vector3.one * (.2f + .5f * k); s.color = new Color(1, 1, 1, .55f * (1 - k)); yield return null; } if (s) Destroy(s.gameObject); }
    void ToggleSneak() { sneak = !sneak; if (sneakT) sneakT.text = sneak ? "TIPTOE: ON" : "TIPTOE"; }
    // ===================================================================== camera
    void Cam(float dt, bool snap)
    {
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height); var b = L.Bounds;
        float size = st == 0 ? Mathf.Max((b.height + 2.2f) / 2, (b.width + 2) / (2 * aspect)) : camSize;
        Vector2 focus = st == 0 ? b.center : pl.pos + (pl.moving ? (Vector2)(Quaternion.Euler(0, 0, pl.face) * Vector2.right) * .6f : Vector2.zero);
        float hw = size * aspect, hh = size;
        float cx = b.width + 2 < hw * 2 ? b.center.x : Mathf.Clamp(focus.x, b.xMin - 1 + hw, b.xMax + 1 - hw);
        float cy = b.height + 2.2f < hh * 2 ? b.center.y - .25f : Mathf.Clamp(focus.y, b.yMin - 1.6f + hh, b.yMax + 1 - hh);
        var p = cam.transform.position;
        if (snap || dt <= 0) { if (snap) { p = new Vector3(cx, cy, -10); cam.orthographicSize = size; } }
        else { p.x = Mathf.SmoothDamp(p.x, cx, ref camVel.x, .35f, 50, dt); p.y = Mathf.SmoothDamp(p.y, cy, ref camVel.y, .35f, 50, dt); cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, size, ref camSizeVel, .4f, 50, dt); }
        cam.transform.position = new Vector3(p.x, p.y, -10);
    }
    // ===================================================================== UI
    void BuildUI()
    {
        var cg = new GameObject("Canvas"); C = cg.AddComponent<Canvas>(); C.renderMode = RenderMode.ScreenSpaceOverlay; C.sortingOrder = 10;
        var sc = cg.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 600); sc.matchWidthOrHeight = 1; cg.AddComponent<GraphicRaycaster>();
        var vig = UI.Img(C.transform, "vignette", Art.Vignette, Color.white, Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        Color panel = new Color(1f, .98f, .94f, .94f), ink = Art.Ink;
        // ---- HUD
        hudRoot = new GameObject("HUD", typeof(RectTransform)); hudRoot.transform.SetParent(C.transform, false); var hr = (RectTransform)hudRoot.transform; hr.anchorMin = Vector2.zero; hr.anchorMax = Vector2.one; hr.sizeDelta = Vector2.zero;
        var tl = UI.Img(hudRoot.transform, "levelCard", UI.Panel, panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -22), new Vector2(330, 74), true);
        levelT = UI.Txt(tl.transform, "", 17, Art.Coral, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(0, 1), new Vector2(18, -10), new Vector2(-30, 0), false);
        timerT = UI.Txt(tl.transform, "2:30", 30, ink, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(18, 8), new Vector2(-30, 0), false);
        var pr = UI.Txt(tl.transform, "PRANKS 0/" + 2, 17, new Color(ink.r, ink.g, ink.b, .7f), TextAnchor.LowerRight, Vector2.zero, Vector2.one, new Vector2(1, 0), new Vector2(-16, 12), new Vector2(-30, 0), false);
        // audience rating (top centre)
        var rc = UI.Img(hudRoot.transform, "rating", UI.Panel, panel, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -22), new Vector2(300, 56), true);
        UI.Txt(rc.transform, "AUDIENCE", 14, new Color(ink.r, ink.g, ink.b, .65f), TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(.5f, 1), new Vector2(0, -6), Vector2.zero, false);
        var rb = UI.Img(rc.transform, "bar", UI.Panel, new Color(.88f, .83f, .76f), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 10), new Vector2(250, 16), true);
        rateFill = UI.Img(rb.transform, "fill", UI.Panel, Art.Mint, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, .5f), Vector2.zero, new Vector2(6, 0), true);
        for (int i = 1; i <= 3; i++) UI.Img(rb.transform, "starMark", Art.Round(32), new Color(1, 1, 1, .9f), new Vector2(i / 3f - .001f, .5f), new Vector2(i / 3f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(8, 8));
        // rage (top right) + pause
        var rr = UI.Img(hudRoot.transform, "rage", UI.Panel, panel, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-104, -22), new Vector2(250, 56), true);
        var face = UI.Img(rr.transform, "face", Art.Get("crab_head"), Color.white, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(.5f, .5f), new Vector2(32, 0), new Vector2(44, 44));
        face.transform.localRotation = Quaternion.Euler(0, 0, -90); face.preserveAspect = true;
        UI.Txt(rr.transform, "CRABTREE'S RAGE", 13, new Color(ink.r, ink.g, ink.b, .65f), TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(0, 1), new Vector2(60, -7), new Vector2(-64, 0), false);
        var gb = UI.Img(rr.transform, "bar", UI.Panel, new Color(.88f, .83f, .76f), new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(60, 11), new Vector2(-74, 14), true);
        rageFill = UI.Img(gb.transform, "fill", UI.Panel, Art.Coral, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, .5f), Vector2.zero, new Vector2(6, 0), true);
        UI.Btn(hudRoot.transform, "II", 24, panel, ink, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -22), new Vector2(60, 56), () => ShowMenu());
        // bottom: tiptoe toggle + inventory
        var sb = UI.Btn(hudRoot.transform, "TIPTOE", 20, Art.Mint, Color.white, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 24), new Vector2(150, 62), ToggleSneak);
        sneakT = sb.GetComponentInChildren<Text>();
        var inv = UI.Img(hudRoot.transform, "inventory", UI.Panel, new Color(1f, .98f, .94f, .9f), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 20), new Vector2(380, 70), true);
        for (int i = 0; i < 5; i++) UI.Img(inv.transform, "slot", UI.Panel, new Color(.9f, .85f, .78f), new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14 + i * 72, 0), new Vector2(64, 52), true);
        var toast = UI.Img(hudRoot.transform, "toast", UI.Panel, new Color(.23f, .16f, .12f, .82f), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 108), new Vector2(620, 46), true);
        toastBg = toast; toastT = UI.Txt(toast.transform, "", 19, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, new Vector2(-24, 0), false);
        // ---- menu
        menuRoot = new GameObject("Menu", typeof(RectTransform)); menuRoot.transform.SetParent(C.transform, false); var mr = (RectTransform)menuRoot.transform; mr.anchorMin = Vector2.zero; mr.anchorMax = Vector2.one; mr.sizeDelta = Vector2.zero;
        UI.Img(menuRoot.transform, "dim", Art.White, new Color(.98f, .92f, .82f, .28f), Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        var card = UI.Img(menuRoot.transform, "card", UI.Panel, new Color(1f, .98f, .94f, .96f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 30), new Vector2(560, 300), true);
        UI.Txt(card.transform, "TIPTOE", 74, Art.Coral, TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(.5f, 1), new Vector2(0, -22), Vector2.zero);
        UI.Txt(card.transform, "TRICKS", 54, new Color32(242, 162, 60, 255), TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(.5f, 1), new Vector2(0, -102), Vector2.zero);
        UI.Txt(card.transform, "Sneak into grumpy Mr. Crabtree's house, set up the pranks,\nand don't get caught. Biscuit the bulldog is a light sleeper.", 18, new Color(ink.r, ink.g, ink.b, .8f), TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(.5f, 1), new Vector2(0, -176), new Vector2(-40, 0), false);
        UI.Btn(menuRoot.transform, "PLAY", 34, Art.Mint, Color.white, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -150), new Vector2(240, 76), () => { LoadLevel(0, false); Play(); Cam(0, true); });
        UI.Txt(menuRoot.transform, "10 LEVELS  ·  2 TO 5 ROOMS  ·  TAP TO WALK", 16, new Color(ink.r, ink.g, ink.b, .75f), TextAnchor.LowerCenter, Vector2.zero, new Vector2(1, 0), new Vector2(.5f, 0), new Vector2(0, 22), new Vector2(0, 30));
    }
    void Toast(string s, float dur) { if (toastT == null) return; toastT.text = s; toastTime = dur; }
    void HUD(float dt)
    {
        if (timerT == null) return;
        int sec = Mathf.CeilToInt(timeLeft); timerT.text = (sec / 60) + ":" + (sec % 60).ToString("00");
        toastTime -= Time.unscaledDeltaTime; float a = Mathf.Clamp01(toastTime * 3);
        toastBg.color = new Color(.23f, .16f, .12f, .82f * a); toastT.color = new Color(1, 1, 1, a);
        rageFill.rectTransform.anchorMax = new Vector2(Mathf.Max(.03f, suspicion * .3f), 1);
        rateFill.rectTransform.anchorMax = new Vector2(.03f, 1);
    }
}
