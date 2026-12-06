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
public class PrankState { public PropDef prop; public PrankInfo info; public bool armed, done; public string Trig => prop.trig ?? prop.id; }
public partial class Game : MonoBehaviour
{
    public static Game I; Camera cam; LevelDef L; House H; Transform world; int li;
    Actor pl, nb, dg; DogRig dog;
    public enum S { Menu, Levels, Intro, Play, Pause, Result } S st = S.Menu;
    // player
    bool sneak, hidden; PropDef goalProp, actProp, hideProp; string act; float actT, actDur; bool goExit;
    readonly List<string> inv = new List<string>(); readonly HashSet<string> searched = new HashSet<string>();
    // pranks / score
    readonly List<PrankState> pranks = new List<PrankState>(); int done, combos, score; float lastPrankT = -99, rage, playT, timeLeft; bool finished;
    // neighbour
    int ri; float suspicion, lostT, alertT; Vector2 lastSeen, searchAt; Fx reactFx; float reactT; string emote; float emoteT;
    // dog
    float barkT;
    // cone
    MeshFilter coneMF; MeshRenderer coneMR; Mesh cone; float coneHot;
    Vector3 camVel; float camSizeVel, camSize = 2.75f; float dbgSpeed = 1; bool bot; float botT;
    SpriteRenderer night;
    class Badge { public Transform t; public PropDef p; public SpriteRenderer ring, disc, icon; public TextMesh txt; }
    readonly List<Badge> badges = new List<Badge>(); Transform exitBadge;
    public static bool unlockAll;

    void Awake()
    {
        I = this;
#if UNITY_WEBGL && !UNITY_EDITOR
        Application.targetFrameRate = -1;
#else
        Application.targetFrameRate = 60;
#endif
        QualitySettings.vSyncCount = 0; Input.multiTouchEnabled = true;
        var url = Application.absoluteURL ?? ""; unlockAll = url.Contains("unlock=1");
        cam = Camera.main; Sfx.Init(gameObject); BuildUI(); LoadLevel(0); ShowMenu();
    }
    public static int Stars(int i) => PlayerPrefs.GetInt("tt_stars_" + i, 0);
    public static bool Unlocked(int i) => unlockAll || i == 0 || Stars(i - 1) > 0;

    // JS test hook: unityInstance.SendMessage('Game','Cmd','level 1')
    public void Cmd(string c)
    {
        var a = c.Split(' '); string arg = a.Length > 1 ? a[1] : ""; var ci = System.Globalization.CultureInfo.InvariantCulture;
        if (a[0] == "level") { LoadLevel(int.Parse(arg) - 1); Play(); }
        else if (a[0] == "intro") { LoadLevel(int.Parse(arg) - 1); ShowIntro(); }
        else if (a[0] == "menu") ShowMenu();
        else if (a[0] == "levels") ShowLevels();
        else if (a[0] == "go") Play();
        else if (a[0] == "pause") Pause();
        else if (a[0] == "tap") { var p = arg.Split(','); TapWorld(new Vector2(float.Parse(p[0], ci), float.Parse(p[1], ci))); }
        else if (a[0] == "pos") { var p = arg.Split(','); pl.pos = new Vector2(float.Parse(p[0], ci), float.Parse(p[1], ci)); pl.path.Clear(); }
        else if (a[0] == "zoom") camSize = float.Parse(arg, ci);
        else if (a[0] == "speed") dbgSpeed = float.Parse(arg, ci);
        else if (a[0] == "sneak") ToggleSneak();
        else if (a[0] == "bot") { bot = arg != "0"; }
        else if (a[0] == "give") { inv.Add(arg); RefreshInv(); }
        else if (a[0] == "step") { ri = int.Parse(arg) % L.routine.Count; StartStep(); }
        else if (a[0] == "check") { for (int i = 0; i < LevelDef.All.Count; i++) { LoadLevel(i); Check(); } LoadLevel(0); ShowMenu(); }
        else if (a[0] == "trigger") { var k = pranks.Find(q => q.prop.id == arg); if (k != null) { k.armed = true; TriggerPrank(k); } }
        else if (a[0] == "adv") { float d = float.Parse(arg, ci); float w = d; while (w > 0) { float s = Mathf.Min(.05f, w); Step(s); w -= s; } Cam(d, false); FxUpdate(d); }
        else if (a[0] == "win") Finish("win");
        else if (a[0] == "view") { LoadLevel(int.Parse(arg) - 1); st = S.Intro; ClearModal(); menuRoot.SetActive(false); levelsRoot.SetActive(false); hudRoot.SetActive(false); Cam(0, true); }
        else if (a[0] == "grid") { for (int y = 0; y < H.gh; y++) for (int x = 0; x < H.gw; x++) if (H.block[y * H.gw + x]) { var q = Art.SR("g", Art.White, new Color(1, 0, 0, .35f), 500, world); q.transform.localPosition = H.CellPos(x, y); q.transform.localScale = Vector3.one * .08f; }
            foreach (var p in L.props) if (p.use != Vector2.zero) { var q = Art.SR("u", Art.Round(32), new Color(0, .4f, 1, .8f), 501, world); q.transform.localPosition = p.use; q.transform.localScale = Vector3.one * .14f; } }
        else if (a[0] == "result") { done = L.need; score = 100 * L.need + 50; combos = 1; Finish(arg == "caught" ? "caught" : arg == "time" ? "time" : "win"); }
    }
    // ===================================================================== level
    void LoadLevel(int i)
    {
        if (world != null) Destroy(world.gameObject);
        li = Mathf.Clamp(i, 0, LevelDef.All.Count - 1); L = LevelDef.All[li];
        world = new GameObject("World").transform; H = new House(L, world); badges.Clear(); ClearFx();
        nb = new Actor { rig = new Rig(world, "Crabtree", RigDef.Crab, 150, 1.7f), speed = 1.55f };
        var first = L.P(L.routine[0].at); nb.pos = first.use; nb.face = first.useFace; ri = 0; StartStep(); nb.t = 3;
        pl = new Actor { rig = new Rig(world, "Pip", RigDef.Pip, 170, .3f), speed = 2.4f, pos = L.start, face = 90 };
        if (L.dog) { dog = new DogRig(world, 60); dg = new Actor { pos = L.dogPos, face = L.dogFace, speed = 2.7f, state = "sleep" }; dog.Update(0, L.dogPos, L.dogFace, true); } else { dog = null; dg = null; }
        var cg = new GameObject("cone"); cg.transform.SetParent(world, false); coneMF = cg.AddComponent<MeshFilter>(); coneMR = cg.AddComponent<MeshRenderer>();
        coneMR.sharedMaterial = Art.Mat; coneMR.sortingOrder = L.night ? 352 : 90; cone = new Mesh(); cone.MarkDynamic(); coneMF.sharedMesh = cone;
        pranks.Clear();
        foreach (var p in L.props)
        {
            if (p.prank != null) pranks.Add(new PrankState { prop = p, info = Pranks.All[p.prank] });
            if (p.prank == null && p.give == null && p.hide == null) continue;
            badges.Add(MakeBadge(p));
        }
        exitBadge = MakeExitBadge();
        if (L.night)
        {
            var b = L.Bounds; night = Art.SR("night", Art.White, new Color(.05f, .07f, .2f, .5f), 350, world); night.transform.localPosition = b.center; night.transform.localScale = new Vector3(b.width + 60, b.height + 60, 1);
            foreach (var g in H.lights) { g.sortingOrder = 351; g.color = new Color(1f, .85f, .55f, .28f); }
            foreach (var w in L.windows) { var c = w.vertical ? new Vector2(w.a.x, w.a.y + w.len / 2) : new Vector2(w.a.x + w.len / 2, w.a.y); var m = Art.SR("moon", Art.Glow, new Color(.6f, .7f, 1f, .16f), 351, world); m.transform.localPosition = c; m.transform.localScale = Vector3.one * (w.len * 2.2f); }
        }
        else night = null;
        inv.Clear(); searched.Clear(); act = null; actProp = goalProp = hideProp = null; hidden = false; goExit = false;
        done = combos = score = 0; rage = 0; lastPrankT = -99; playT = 0; timeLeft = L.time; finished = false;
        suspicion = 0; emote = null; sneak = false; bot = false; if (sneakT) sneakT.text = "TIPTOE";
        cam.backgroundColor = L.night ? new Color32(30, 40, 60, 255) : new Color32(104, 150, 70, 255);
        Cam(0, true); RefreshHUD(); RefreshInv();
    }
    // ===================================================================== update
    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, .1f) * dbgSpeed;
        if (st == S.Play) HandleInput();
        if (st != S.Pause && st != S.Result && st != S.Intro) { float w = dt; while (w > 0) { float s = Mathf.Min(.05f, w); Step(s); w -= s; } }
        else Step(0);
        Cam(dt, false); FxUpdate(st == S.Pause ? 0 : dt); HUD(dt);
    }
    void Step(float dt)
    {
        if (dt <= 0) { pl.rig.Update(0, pl.pos, pl.face, default); nb.rig.Update(0, nb.pos, nb.face, default); Badges(); return; }
        bool live = st == S.Play && !finished;
        if (live) { timeLeft = Mathf.Max(0, timeLeft - dt); playT += dt; if (timeLeft <= 0) Finish(done >= L.need ? "win" : "time"); }
        if (live && bot) Bot(dt);
        Player(dt); Neighbour(dt); Dog(dt);
        rage = Mathf.Max(0, rage - dt * .02f);
        bool reacting = nb.state == "react"; float rf = reacting ? 1 : 0;
        var rin = new RigIn
        {
            sit = nb.state == "sit" ? 1 : 0, reach = nb.state == "use" ? 1 : 0, run = nb.state == "chase" || nb.state == "flee" ? 1 : 0,
            angry = Mathf.Clamp01(rage * .8f + (nb.state == "chase" ? .5f : 0) + (reacting && (reactFx == Fx.Rage || reactFx == Fx.Itch || reactFx == Fx.Sticky || reactFx == Fx.Burn) ? 1 : 0)),
            scared = reacting && (reactFx == Fx.Scare || reactFx == Fx.Dog || reactFx == Fx.Boom) ? 1 : 0, slip = reacting && reactFx == Fx.Slip ? 1 : 0,
            hop = reacting && (reactFx == Fx.Burn || reactFx == Fx.Scare || reactFx == Fx.Itch || reactFx == Fx.Boom) ? 1 : 0,
        };
        if (nb.state == "search" && nb.path.Count == 0) { rin.hasLook = true; rin.lookDeg = nb.face + Mathf.Sin(Time.time * 2.2f) * 70; }
        if (nb.state == "alert") { rin.hasLook = true; var d = lastSeen - nb.pos; rin.lookDeg = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; }
        nb.rig.Update(dt, nb.pos, nb.face, rin);
        var pin = new RigIn { sneak = sneak || hidden ? 1 : 0, reach = act != null ? 1 : 0, sit = hidden ? .6f : 0 };
        pl.rig.Update(dt, pl.pos, pl.face, pin);
        pl.rig.SetAlpha(Mathf.MoveTowards(pl.rig.alpha, hidden ? .38f : 1, dt * 4));
        Cone(dt);
        Badges();
        if (emoteT > 0) emoteT -= dt;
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
    // ===================================================================== player
    void Player(float dt)
    {
        if (finished) { Move(pl, dt, 1); return; }
        if (act != null)
        {
            pl.face = Mathf.MoveTowardsAngle(pl.face, actProp.useFace, 540 * dt); actT += dt;
            if (Mathf.Repeat(actT, .45f) < dt) Sfx.Play("rustle", .5f, 1, .3f);
            if (actT >= actDur) CompleteAct();
            return;
        }
        if (hidden) return;
        Move(pl, dt, sneak ? .55f : 1f);
        if (pl.moving && !sneak && Mathf.Repeat(playT, .33f) < dt) Sfx.Play("step", .35f, Random.Range(.9f, 1.1f));
        if (pl.path.Count == 0 && pl.vel < .3f)
        {
            if (goExit) { var fd = L.FrontDoor; if (fd != null && Vector2.Distance(pl.pos, ExitPoint()) < .5f) { goExit = false; Finish("win"); } }
            else if (goalProp != null) { var g = goalProp; goalProp = null; if (Vector2.Distance(pl.pos, StandPoint(g)) < .45f) Arrive(g); }
        }
    }
    Vector2 StandPoint(PropDef p) => p.hide != null && p.prank == null && (p.give == null || searched.Contains(p.id)) ? HidePoint(p) : (p.use != Vector2.zero ? p.use : NearestFree(p));
    Vector2 HidePoint(PropDef p) => p.use != Vector2.zero ? p.use : NearestFree(p);
    Vector2 ExitPoint() { var d = L.FrontDoor; return new Vector2(d.a.x + d.len / 2, d.a.y - .55f); }
    void Arrive(PropDef p)
    {
        if (p.give != null && !searched.Contains(p.id)) { StartAct(p, "search", 1.1f); return; }
        var k = pranks.Find(q => q.prop == p);
        if (k != null && !k.armed && !k.done)
        {
            if (k.info.item != null && !inv.Contains(k.info.item)) { Toast("You need " + Pranks.ItemName[k.info.item].ToLower() + " for this. Search the  ?  spots.", 2.6f); Sfx.Play("nope"); return; }
            StartAct(p, "set", k.info.setup); return;
        }
        if (p.hide != null) { hidden = true; hideProp = p; Sfx.Play("hide", .7f); Toast("Hiding " + p.hide + ". Tap anywhere to come out.", 2f); return; }
    }
    void StartAct(PropDef p, string a, float dur) { act = a; actProp = p; actT = 0; actDur = dur; pl.path.Clear(); }
    void CompleteAct()
    {
        var p = actProp; string a = act; act = null; actProp = null;
        if (a == "search")
        {
            searched.Add(p.id);
            if (inv.Count >= 5) { Toast("Your pockets are full!", 1.6f); searched.Remove(p.id); return; }
            inv.Add(p.give); RefreshInv(); Sfx.Play("pickup"); Popup(pl.pos + new Vector2(0, .7f), "+ " + Pranks.ItemName[p.give].ToUpper(), Art.Sun, .9f);
            Toast("Found: " + Pranks.ItemName[p.give] + ".", 1.6f);
        }
        else if (a == "set")
        {
            var k = pranks.Find(q => q.prop == p); if (k == null) return; if (k.info.item != null) inv.Remove(k.info.item); k.armed = true; RefreshInv(); RefreshHUD();
            Sfx.Play("armed"); Popup(pl.pos + new Vector2(0, .7f), "PRANK SET!", Art.Mint, .9f); Toast(k.info.name + " is ready. Now wait for Crabtree...", 2.2f);
        }
    }
    // ===================================================================== neighbour routine + reactions + detection
    void StartStep() { var s = L.routine[ri]; var p = L.P(s.at); nb.at = p; nb.state = "walk"; nb.path = H.Path(nb.pos, p.use); }
    void NextStep() { ri = (ri + 1) % L.routine.Count; StartStep(); }
    float NbSpeed => 1.5f * (1 + rage * .25f);
    void Neighbour(float dt)
    {
        switch (nb.state)
        {
            case "chase":
                nb.speed = 2.25f; if (nb.path.Count == 0 || Mathf.Repeat(playT, .5f) < dt) nb.path = H.Path(nb.pos, hidden ? lastSeen : pl.pos);
                Move(nb, dt, 1);
                if (!hidden && Vector2.Distance(nb.pos, pl.pos) < .62f) { Caught(); return; }
                if (!SeesPlayer()) { lostT += dt; if (lostT > 3.2f || (hidden && nb.path.Count == 0)) { nb.state = "search"; searchAt = lastSeen; nb.path = H.Path(nb.pos, lastSeen); nb.t = 3.5f; Emote("?", 2); } }
                else lostT = 0;
                return;
            case "alert":
                nb.vel = 0; var d = lastSeen - nb.pos; nb.face = Mathf.MoveTowardsAngle(nb.face, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 300 * dt);
                alertT -= dt; if (suspicion <= 0.02f && alertT <= 0) { StartStep(); }
                return;
            case "search":
                nb.speed = NbSpeed; Move(nb, dt, 1);
                if (nb.path.Count == 0) { nb.t -= dt; if (nb.t <= 0) StartStep(); }
                return;
            case "react":
                Move(nb, dt, .8f); reactT -= dt;
                if (reactFx == Fx.Slip) nb.face += 400 * dt * Mathf.Clamp01(reactT - 1);
                if (reactT <= 0) { if (reactFx == Fx.Dye) { } NextStep(); }
                return;
            case "flee":
                nb.speed = 2.3f; Move(nb, dt, 1); nb.t -= dt;
                if (nb.path.Count == 0) { var r = H.RoomAt(nb.pos); var rr = r != null ? r.r : new Rect(nb.pos.x - 1, nb.pos.y - 1, 2, 2); for (int i = 0; i < 8; i++) { var q = new Vector2(Random.Range(rr.xMin + .5f, rr.xMax - .5f), Random.Range(rr.yMin + .5f, rr.yMax - .5f)); if (H.Walkable(q)) { nb.path = H.Path(nb.pos, q); break; } } }
                if (Mathf.Repeat(nb.t, .8f) < dt) Popup(nb.pos + new Vector2(0, .8f), "HELP!", Art.Coral, .6f);
                if (nb.t <= 0) NextStep();
                return;
        }
        nb.speed = NbSpeed;
        if (nb.state == "walk")
        {
            Move(nb, dt, 1);
            if (nb.path.Count == 0 && nb.vel < .4f)
            {
                var s = L.routine[ri]; nb.face = nb.at.useFace;
                if (s.act == "sit" && nb.at.seat) { nb.state = "toSeat"; nb.path.Add(nb.at.seatPos); }
                else { nb.state = s.act == "sit" ? "sit" : "use"; nb.t = s.dur; ArriveStep(); }
            }
        }
        else if (nb.state == "toSeat")
        {
            Move(nb, dt, .6f);
            if (nb.path.Count == 0) { nb.state = "sit"; nb.t = L.routine[ri].dur; ArriveStep(); }
        }
        else
        {
            Move(nb, dt, .6f); float want = nb.state == "sit" && nb.at.seat ? nb.at.seatFace : nb.at.useFace; nb.face = Mathf.MoveTowardsAngle(nb.face, want, 360 * dt);
            if (nb.state == "sit" && L.routine[ri].at.StartsWith("bed") && Mathf.Repeat(nb.t, 2.2f) < dt) Popup(nb.pos + new Vector2(.2f, .6f), "z z z", new Color(.9f, .95f, 1f), .5f);
            nb.t -= dt; if (nb.t <= 0) NextStep();
        }
    }
    void ArriveStep()
    {
        string at = L.routine[ri].at;
        foreach (var k in pranks) if (k.armed && !k.done && k.Trig == at) { TriggerPrank(k); return; }
    }
    void TriggerPrank(PrankState k)
    {
        k.armed = false; k.done = true; done++;
        bool combo = playT - lastPrankT < 15f && lastPrankT > 0; lastPrankT = playT;
        int pts = k.info.pts; score += pts; if (combo) { combos++; score += 50; }
        rage = Mathf.Min(1, rage + .3f + (combo ? .1f : 0));
        nb.state = "react"; reactFx = k.info.fx; reactT = k.info.fx == Fx.Dog ? 1.2f : 3.4f; nb.path.Clear();
        Vector2 head = nb.pos + new Vector2(0, .75f);
        Popup(head, k.info.say, Color.white, 1.25f, true); Popup(head + new Vector2(0, .55f), "+" + pts, Art.Sun, .85f);
        if (combo) Popup(head + new Vector2(0, 1.05f), "COMBO x" + (combos + 1) + "  +50", new Color(1f, .45f, .75f), 1f);
        ReactFx(k.info.fx);
        Sfx.Play("laugh", .7f); if (combo) Sfx.Play("combo", .7f);
        Toast((combo ? "COMBO! " : "") + k.info.name + "!  The audience loves it.", 2.2f);
        if (dg != null && dg.state == "sleep" && Vector2.Distance(dg.pos, nb.pos) < 5.5f && k.info.fx != Fx.Dog) WakeDog();
        if (k.info.fx == Fx.Dog && dg != null) { dg.state = "chaseNb"; dg.t = 6.5f; nb.state = "flee"; nb.t = 6.5f; nb.path.Clear(); }
        RefreshHUD();
        if (done == L.need) Toast("Enough pranks for a pass! Keep going for more stars, or sneak out the front door.", 3.2f);
        if (done == pranks.Count) Invoke(nameof(AllDone), 2.6f);
    }
    void AllDone() { if (!finished && st == S.Play) Finish("win"); }
    Vector2 Eye => nb.pos + (Vector2)(Quaternion.Euler(0, 0, nb.rig.ang * Mathf.Rad2Deg) * new Vector2(.12f, 0));
    float LookDeg => (nb.rig.ang + nb.rig.headRel * .8f) * Mathf.Rad2Deg;
    const float ConeHalf = 36;
    float ConeRange => (nb.state == "sit" ? 2.8f : 4.4f) * (1 + rage * .1f) * (L.night ? .82f : 1);
    bool Blind => nb.state == "react" || nb.state == "flee";
    bool SeesPlayer()
    {
        if (Blind || hidden || finished) return false;
        var e = Eye; var d = pl.pos - e; float dist = d.magnitude; float ang = Mathf.Abs(Mathf.DeltaAngle(LookDeg, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg));
        float range = ConeRange; if (sneak && act == null) range *= .6f;
        if (dist < .75f) return true;  // bumping into him
        return dist < range && ang < ConeHalf && H.LOS(e, pl.pos);
    }
    void Cone(float dt)
    {
        Vector2 e = Eye; float look = LookDeg; int n = 40; var v = new Vector3[n + 2]; var c = new Color[n + 2]; var uv = new Vector2[n + 2]; var tri = new int[n * 3];
        bool seen = st == S.Play && !finished && SeesPlayer();
        if (st == S.Play && !finished && dt > 0)
        {
            if (seen)
            {
                lastSeen = pl.pos; float dist = Vector2.Distance(e, pl.pos);
                float rate = 1.1f + 2.2f * (1 - Mathf.Clamp01(dist / ConeRange)) + (act != null ? 1.5f : 0) + (pl.moving && !sneak ? .6f : 0);
                suspicion = Mathf.Min(1, suspicion + dt * rate);
                if (nb.state != "chase")
                {
                    if (suspicion >= 1) { nb.state = "chase"; lostT = 0; Emote("!", 2.5f); Sfx.Play("hey"); Toast("HEY! You little pest!", 1.6f); act = null; }
                    else if (suspicion > .3f && nb.state != "alert") { nb.state = "alert"; alertT = 1.2f; nb.path.Clear(); Emote("?", 1.5f); Sfx.Play("huh", .8f); }
                }
            }
            else suspicion = Mathf.Max(0, suspicion - dt * (nb.state == "chase" ? .15f : .45f));
        }
        coneHot += ((seen || nb.state == "chase" ? 1 : suspicion > .3f ? .5f : 0) - coneHot) * (1 - Mathf.Exp(-6 * Mathf.Max(dt, .016f)));
        float vis = Blind ? .25f : 1;
        Color cc = Color.Lerp(new Color(1f, .86f, .42f, .46f * vis), new Color(1f, .32f, .22f, .55f), coneHot);
        v[0] = e; c[0] = cc; uv[0] = Vector2.zero; float range = ConeRange;
        for (int i = 0; i <= n; i++)
        {
            float a = (look - ConeHalf + 2 * ConeHalf * i / n) * Mathf.Deg2Rad; var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); float r = H.Ray(e, dir, range);
            v[i + 1] = e + dir * r; var cf = cc; cf.a *= .12f + .3f * Mathf.Pow(1 - r / range, .7f); c[i + 1] = cf; uv[i + 1] = Vector2.one;
            if (i < n) { tri[i * 3] = 0; tri[i * 3 + 1] = i + 2; tri[i * 3 + 2] = i + 1; }
        }
        cone.Clear(); cone.vertices = v; cone.colors = c; cone.uv = uv; cone.triangles = tri;
    }
    void Caught() { if (finished) return; Sfx.Play("yell"); Popup(nb.pos + new Vector2(0, .8f), "GOTCHA!", Art.Coral, 1.2f, true); Finish("caught"); }
    void Emote(string s, float t) { emote = s; emoteT = t; }
    // ===================================================================== Biscuit
    void WakeDog() { if (dg == null || dg.state != "sleep") return; dg.state = "bark"; dg.t = 3.6f; barkT = 0; Popup(dg.pos + new Vector2(0, .5f), "!", Art.Coral, .7f); }
    void Dog(float dt)
    {
        if (dg == null) return;
        switch (dg.state)
        {
            case "sleep":
                if (st == S.Play && !finished && !hidden && pl.moving && !sneak && Vector2.Distance(pl.pos, dg.pos) < 2.6f && H.LOS(pl.pos, dg.pos)) { WakeDog(); Toast("Biscuit woke up! Tiptoe near sleeping dogs.", 2.2f); }
                if (Mathf.Repeat(Time.time, 3.2f) < dt) Popup(dg.pos + new Vector2(.15f, .35f), "z", new Color(.95f, .97f, 1f), .45f);
                break;
            case "bark":
                { var d = (hidden ? nb.pos : pl.pos) - dg.pos; dg.face = Mathf.MoveTowardsAngle(dg.face, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 400 * dt); }
                barkT -= dt; if (barkT <= 0) { barkT = .8f; Sfx.Play("bark", .8f); Popup(dg.pos + new Vector2(0, .5f), "WOOF!", Color.white, .6f); }
                if (st == S.Play && (nb.state == "walk" || nb.state == "use" || nb.state == "sit" || nb.state == "toSeat")) { nb.state = "search"; searchAt = dg.pos; nb.path = H.Path(nb.pos, NearFree(dg.pos)); nb.t = 3f; Emote("?", 2); Sfx.Play("grumble", .7f); }
                dg.t -= dt; if (dg.t <= 0) { dg.state = Vector2.Distance(dg.pos, L.dogPos) > .2f ? "return" : "sleep"; if (dg.state == "return") dg.path = H.Path(dg.pos, L.dogPos); }
                break;
            case "chaseNb":
                if (dg.path.Count == 0 || Mathf.Repeat(playT, .4f) < dt) dg.path = H.Path(dg.pos, nb.pos);
                Move(dg, dt, 1); barkT -= dt; if (barkT <= 0) { barkT = .55f; Sfx.Play("bark", .7f, 1.15f); }
                dg.t -= dt; if (dg.t <= 0) { dg.state = "return"; dg.path = H.Path(dg.pos, L.dogPos); }
                break;
            case "return":
                Move(dg, dt, .7f); if (dg.path.Count == 0) { dg.pos = Vector2.MoveTowards(dg.pos, L.dogPos, dt); if (Vector2.Distance(dg.pos, L.dogPos) < .05f) { dg.state = "sleep"; dg.face = L.dogFace; } }
                break;
        }
        dog.Update(dt, dg.pos, dg.state == "sleep" ? L.dogFace : dg.face, dg.state == "sleep");
    }
    Vector2 NearFree(Vector2 p) { if (H.Walkable(p)) return p; for (float r = .3f; r < 2; r += .2f) for (int i = 0; i < 12; i++) { var q = p + new Vector2(Mathf.Cos(i * .52f), Mathf.Sin(i * .52f)) * r; if (H.Walkable(q)) return q; } return p; }
    // ===================================================================== input
    void HandleInput()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { Pause(); return; }
        bool down = false; Vector2 sp = default;
        if (Input.touchCount > 0) { var t = Input.GetTouch(0); if (t.phase == TouchPhase.Began && !EventSystem.current.IsPointerOverGameObject(t.fingerId)) { down = true; sp = t.position; } }
        else if (Input.GetMouseButtonDown(0) && !EventSystem.current.IsPointerOverGameObject()) { down = true; sp = Input.mousePosition; }
        if (down) TapWorld(cam.ScreenToWorldPoint(sp));
    }
    void TapWorld(Vector2 w)
    {
        if (finished) return;
        Sfx.Play("tap", .5f);
        if (hidden) { hidden = false; hideProp = null; }
        act = null; actProp = null; goExit = false;
        if (done >= L.need && L.FrontDoor != null && Vector2.Distance(w, ExitPoint() + new Vector2(0, .4f)) < 1.0f) { goExit = true; goalProp = null; pl.path = H.Path(pl.pos, ExitPoint()); TapRipple(w); Toast("Sneaking out...", 1.2f); return; }
        PropDef hit = null; float best = 9;
        foreach (var b in badges) { if (!b.t.gameObject.activeSelf) continue; float d = Vector2.Distance(w, b.t.localPosition); if (d < .38f && d < best) { best = d; hit = b.p; } }
        if (hit == null) foreach (var p in L.props) { if (!Actionable(p)) continue; var r = H.PropRect(p); r.xMin -= .15f; r.xMax += .15f; r.yMin -= .15f; r.yMax += .15f; if (r.Contains(w)) { hit = p; break; } }
        if (hit != null) { goalProp = hit; pl.path = H.Path(pl.pos, StandPoint(hit)); }
        else { goalProp = null; pl.path = H.Path(pl.pos, w); }
        TapRipple(w);
    }
    bool Actionable(PropDef p)
    {
        if (p.give != null && !searched.Contains(p.id)) return true;
        var k = pranks.Find(q => q.prop == p); if (k != null && !k.armed && !k.done) return true;
        return p.hide != null;
    }
    Vector2 NearestFree(PropDef p) { var r = H.PropRect(p); foreach (var o in new[] { Vector2.down, Vector2.up, Vector2.left, Vector2.right }) { var c = r.center + Vector2.Scale(o, r.size * .5f + Vector2.one * .35f); if (H.Walkable(c)) return c; } return r.center; }
    void TapRipple(Vector2 w) { var s = Art.SR("tap", Art.Round(32), new Color(1, 1, 1, .5f), 380, world); s.transform.localPosition = w; StartCoroutine(Ripple(s)); }
    System.Collections.IEnumerator Ripple(SpriteRenderer s)
    { for (float t = 0; t < .45f; t += Time.deltaTime) { if (s == null) yield break; float k = t / .45f; s.transform.localScale = Vector3.one * (.2f + .5f * k); s.color = new Color(1, 1, 1, .55f * (1 - k)); yield return null; } if (s) Destroy(s.gameObject); }
    void ToggleSneak() { sneak = !sneak; if (sneakT) sneakT.text = sneak ? "TIPTOE: ON" : "TIPTOE"; if (sneakBtn) sneakBtn.color = sneak ? new Color32(60, 160, 128, 255) : (Color)Art.Mint; Sfx.Play("click"); }
    // ===================================================================== camera
    void Cam(float dt, bool snap)
    {
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height); var b = L.Bounds;
        bool overview = st == S.Menu || st == S.Levels || st == S.Intro;
        float size = overview ? Mathf.Max((b.height + 2.2f) / 2, (b.width + 2) / (2 * aspect)) : camSize;
        Vector2 focus = overview ? b.center : pl.pos + (pl.moving ? (Vector2)(Quaternion.Euler(0, 0, pl.face) * Vector2.right) * .6f : Vector2.zero);
        float hw = size * aspect, hh = size;
        float cx = b.width + 2 < hw * 2 ? b.center.x : Mathf.Clamp(focus.x, b.xMin - 1 + hw, b.xMax + 1 - hw);
        float cy = b.height + 2.2f < hh * 2 ? b.center.y - .25f : Mathf.Clamp(focus.y, b.yMin - 1.6f + hh, b.yMax + 1 - hh);
        var p = cam.transform.position;
        if (snap || dt <= 0) { if (snap) { p = new Vector3(cx, cy, -10); cam.orthographicSize = size; } }
        else { p.x = Mathf.SmoothDamp(p.x, cx, ref camVel.x, .35f, 50, dt); p.y = Mathf.SmoothDamp(p.y, cy, ref camVel.y, .35f, 50, dt); cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, size, ref camSizeVel, .4f, 50, dt); }
        cam.transform.position = new Vector3(p.x, p.y, -10);
    }
    // ===================================================================== finish + save
    void Finish(string outcome)
    {
        if (finished) return; finished = true; CancelInvoke(nameof(AllDone));
        bool win = outcome == "win" && done >= L.need;
        if (outcome == "win" && !win) outcome = "time";
        float rating = Rating; int stars = !win ? 0 : rating >= .9f ? 3 : rating >= .6f ? 2 : 1;
        if (win && stars > Stars(li)) { PlayerPrefs.SetInt("tt_stars_" + li, stars); PlayerPrefs.Save(); }
        Debug.Log("RESULT level=" + L.num + " outcome=" + outcome + " stars=" + stars + " pranks=" + done + "/" + pranks.Count + " need=" + L.need + " combos=" + combos + " score=" + score + " time=" + playT.ToString("0.0"));
        if (win) { Sfx.Play("win"); Sfx.Play("applause", .6f); } else Sfx.Play("lose");
        StartCoroutine(ShowResultSoon(outcome, stars, win ? 1.0f : 1.4f));
    }
    float Rating => pranks.Count == 0 ? 0 : Mathf.Min(1, score / (100f * pranks.Count));
    System.Collections.IEnumerator ShowResultSoon(string outcome, int stars, float delay) { float t = 0; while (t < delay) { t += Time.unscaledDeltaTime; yield return null; } ShowResult(outcome, stars); }
}
