using System.Collections.Generic;
using UnityEngine;

// Painted cutout character rig, top-down (same approach as stealth-top CharAnim/PaintRig, rewritten for this game):
// - gait phase driven by distance actually travelled (planted feet never slide),
// - heading follows the movement direction through a critically damped spring (smooth turns, no snapping),
// - the head leads the turn on its own spring, torso twists against the stride, arms counter-swing,
// - state weights (sneak, run, sit, reach, react) are exponentially smoothed so every change crossfades,
// - a damped spring squashes the body on stops; breathing runs on its own clock.
// Body-local frame: +x = forward, +y = left. Unity y-up world.
public class RigDef
{
    public string head, torso, arm, shoe; public float shX = -.02f, shY = .2f, footY = .09f, stride = .62f, armReach = .2f, headX = .02f, bob = .03f, breath = .015f, twist = .1f, turnK = 11, headK = 16, scale = 1;
    public static readonly RigDef Pip = new RigDef { head = "pip_head", torso = "pip_torso", arm = "pip_arm", shoe = "pip_shoe", scale = 1.2f, shY = .19f, footY = .085f, stride = .6f, armReach = .2f, headX = .025f, turnK = 13, headK = 18 };
    public static readonly RigDef Crab = new RigDef { head = "crab_head", torso = "crab_torso", arm = "crab_arm", shoe = "crab_shoe", scale = 1.2f, shY = .27f, footY = .11f, stride = .58f, armReach = .16f, headX = .05f, bob = .022f, twist = .07f, turnK = 8, headK = 11 };
}
public struct RigIn { public float sneak, run, sit, reach, scared, angry, slip, hop; public float lookDeg; public bool hasLook; }

public class Rig
{
    public readonly Transform root, body; readonly RigDef D; readonly List<SpriteRenderer> pool = new List<SpriteRenderer>(); readonly SpriteRenderer shadow; int used;
    public float ang, angV, headRel, headV, phase, spd, fm, t, sq, sqv, seed; float lastX, lastY; bool init;
    public float wSneak, wRun, wSit, wReach, wScared, wAngry, wSlip; public float Speed => spd;
    public readonly int order; public Color tint = Color.white; public float alpha = 1, wHop;
    public Rig(Transform parent, string name, RigDef d, int order, float seed = 0)
    {
        D = d; this.order = order; this.seed = seed;
        root = new GameObject(name).transform; root.SetParent(parent, false);
        shadow = Art.SR("shadow", Art.Blob, new Color(.16f, .09f, .04f, .32f), order - 1, root);
        body = new GameObject("body").transform; body.SetParent(root, false); body.localScale = Vector3.one * d.scale;
    }
    public static float Wrap(float a) { a = (a + Mathf.PI) % (Mathf.PI * 2); if (a < 0) a += Mathf.PI * 2; return a - Mathf.PI; }
    static float K(float k, float dt) => 1 - Mathf.Exp(-k * dt);
    static void Spring(ref float x, ref float v, float tgt, float k, float dt) { float e = x - tgt, ex = Mathf.Exp(-k * dt), tmp = (v + k * e) * dt; x = tgt + (e + tmp) * ex; v = (v - k * tmp) * ex; }
    static void FootCurve(float u, out float x, out float lift) { u -= Mathf.Floor(u); if (u < .5f) { x = .25f - u; lift = 0; return; } float s = (u - .5f) * 2; float e = s * s * (3 - 2 * s); x = -.25f + .5f * e; lift = Mathf.Sin(Mathf.PI * s); }

    // pos: world position this frame; faceDeg: desired heading (movement or look direction)
    public void Update(float dt, Vector2 pos, float faceDeg, RigIn i)
    {
        if (!init) { init = true; lastX = pos.x; lastY = pos.y; ang = faceDeg * Mathf.Deg2Rad; }
        root.localPosition = new Vector3(pos.x, pos.y, 0);
        if (dt <= 0) { Layout(); return; }
        float dx = pos.x - lastX, dy = pos.y - lastY, d = Mathf.Sqrt(dx * dx + dy * dy); if (d > 1.2f) d = 0; lastX = pos.x; lastY = pos.y;
        t += dt; float v = d / dt, prev = spd; spd += (v - spd) * K(12, dt); fm += ((spd > .05f ? 1 : 0) - fm) * K(7, dt);
        wSneak += (i.sneak - wSneak) * K(7, dt); wRun += (i.run - wRun) * K(7, dt); wSit += (i.sit - wSit) * K(6, dt); wReach += (i.reach - wReach) * K(7, dt);
        wScared += (i.scared - wScared) * K(9, dt); wAngry += (i.angry - wAngry) * K(6, dt); wSlip += (i.slip - wSlip) * K(10, dt); wHop += (i.hop - wHop) * K(10, dt);
        float L = D.stride * (1 + .45f * wRun) * (1 - .3f * wSneak) * D.scale; phase += d / L;   // body is scaled: keep planted feet in step with the ground
        // stop squash spring
        sqv += Mathf.Max(0, prev - spd) * .25f; int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120)); float hs = dt / n;
        for (int k = 0; k < n; k++) { sqv += (-160 * sq - 14 * sqv) * hs; sq += sqv * hs; }
        sq = Mathf.Clamp(sq, -.08f, .08f);
        float tgt = faceDeg * Mathf.Deg2Rad, a0 = ang;
        { float x = ang, vv = angV; Spring(ref x, ref vv, ang + Wrap(tgt - ang), D.turnK, dt); ang = Wrap(x); angV = vv; }
        float lookT = i.hasLook ? Wrap(i.lookDeg * Mathf.Deg2Rad - ang) : Wrap(tgt - ang) * 1.4f;   // head leads the turn
        { float x = headRel, vv = headV; Spring(ref x, ref vv, Mathf.Clamp(lookT, -.9f, .9f), D.headK, dt); headRel = Mathf.Clamp(x, -1f, 1f); headV = vv; }
        Layout();
    }
    SpriteRenderer Next() { if (used >= pool.Count) pool.Add(Art.SR("p" + pool.Count, null, Color.white, order, body)); var r = pool[used++]; r.enabled = true; r.sortingOrder = order + used; return r; }
    void Put(string part, float x, float y, float rot, float sx, float sy, float a = 1)
    {
        var sp = Art.Get(part); if (sp == null) return; var r = Next(); if (r.sprite != sp) r.sprite = sp;
        r.transform.localPosition = new Vector3(x, y, 0); r.transform.localRotation = Quaternion.Euler(0, 0, rot * Mathf.Rad2Deg); r.transform.localScale = new Vector3(sx, sy, 1);
        r.color = new Color(tint.r, tint.g, tint.b, a * alpha);
    }
    void Layout()
    {
        used = 0; body.localRotation = Quaternion.Euler(0, 0, ang * Mathf.Rad2Deg);
        float hopS = 1 + wHop * .13f * Mathf.Abs(Mathf.Sin(t * 13)); body.localScale = Vector3.one * D.scale * hopS;
        float m = Mathf.Clamp01(spd / 1.6f), TAU = Mathf.PI * 2, u = phase, cw = Mathf.Cos(TAU * u), sw = Mathf.Sin(TAU * u);
        float crouch = .1f * wSneak + .06f * wSit, k = 1 - crouch;
        float br = Mathf.Sin(t * TAU / 3.6f + seed) * D.breath * (1 - .6f * m);
        float bob = D.bob * Mathf.Cos(2 * TAU * u) * m * fm, lean = .04f * wRun * m + .03f * wSneak + .05f * wAngry * Mathf.Sin(t * 9);
        float tw = D.twist * sw * m * fm + .03f * Mathf.Sin(t * 1.1f + seed) * (1 - m);
        float slipSpin = wSlip * Mathf.Sin(t * 14) * .25f;
        // feet (hidden under the legs when sitting)
        float stride = D.stride * (1 + .45f * wRun) * (1 - .3f * wSneak);
        for (int s = -1; s <= 1; s += 2)
        {
            FootCurve(u + (s > 0 ? .5f : 0), out var fx, out var lift);
            float x = fx * stride * fm + .02f, y = s * D.footY * (1 + .25f * wSneak);
            if (wSit > .01f) { x = Mathf.Lerp(x, .36f, wSit); y = Mathf.Lerp(y, s * D.footY * .9f, wSit); }
            if (wSlip > .01f) { x = Mathf.Lerp(x, .3f + .1f * Mathf.Sin(t * 20 + s), wSlip); y += s * .08f * wSlip; }
            Put(D.shoe, x, y, s * .06f, k * (1 + .14f * lift * fm), k * (s > 0 ? 1 : -1), 1);
        }
        // arms: hand target swings opposite the same-side foot; reach/sit/scared blend to other targets
        float armW = Art.Size(D.arm).x;
        for (int s = -1; s <= 1; s += 2)
        {
            float shx = D.shX + lean, shy = s * D.shY * k;
            float swing = -s * cw * m * fm * (1 + .6f * wRun) * (1 - .7f * wSneak);
            float hx = shx + .07f + D.armReach * swing, hy = shy + s * (.03f + .02f * wRun);
            hx = Mathf.Lerp(hx, shx + .28f, wSneak * .6f);                                   // sneaking: hands forward, tiptoe
            hx = Mathf.Lerp(hx, shx + .34f, wSit); hy = Mathf.Lerp(hy, s * D.shY * .7f, wSit); // sitting: hands on knees
            hx = Mathf.Lerp(hx, shx + .42f + .03f * Mathf.Sin(t * 9 + s), wReach); hy = Mathf.Lerp(hy, s * .1f, wReach);
            hx = Mathf.Lerp(hx, shx + .26f + .05f * Mathf.Sin(t * 30 + s), wScared); hy = Mathf.Lerp(hy, s * (D.shY + .18f), wScared);
            hx += wAngry * .1f * Mathf.Sin(t * 11 + s * 1.7f); hy += wAngry * s * .08f;
            float ddx = hx - shx, ddy = hy - shy, dl = Mathf.Sqrt(ddx * ddx + ddy * ddy), an = Mathf.Atan2(ddy, ddx);
            float len = Mathf.Clamp(dl / armW, .55f, 1.05f);
            Put(D.arm, shx, shy, an + slipSpin, len, s > 0 ? 1 : -1, 1);
        }
        Put(D.torso, lean, 0, tw + slipSpin, (1 + sq) * k * (1 + bob), (1 - .5f * sq) * k * (1 + br + bob * .5f), 1);
        float hk = k * (1 + bob * 1.2f) * (1 - .06f * wScared);
        Put(D.head, D.headX + lean * 1.2f + .015f * wRun, 0, headRel - .5f * tw + slipSpin * 1.5f + .12f * wAngry * Mathf.Sin(t * 13), hk, hk, 1);
        for (int j = used; j < pool.Count; j++) pool[j].enabled = false;
        float shw = Art.Size(D.torso).y * D.scale;
        shadow.transform.localPosition = new Vector3(.05f, -.07f, 0); shadow.transform.localScale = new Vector3(shw * 1.25f, shw * 1.0f, 1);
    }
    public void SetAlpha(float a) { alpha = a; var sc = shadow.color; sc.a = .32f * a; shadow.color = sc; }
}

// Biscuit the bulldog: 4-paw trot driven by distance, wagging body, sleeping pose.
public class DogRig
{
    public readonly Transform root, body; readonly SpriteRenderer sh, bodyR, headR, sleepR; readonly SpriteRenderer[] paws = new SpriteRenderer[4];
    float ang, angV, phase, spd, fm, t, lx, ly; bool init; public float sleep = 1, wSleep = 1;
    public DogRig(Transform parent, int order)
    {
        root = new GameObject("Biscuit").transform; root.SetParent(parent, false);
        sh = Art.SR("shadow", Art.Blob, new Color(.16f, .09f, .04f, .3f), order - 1, root); sh.transform.localScale = new Vector3(.8f, .55f, 1); sh.transform.localPosition = new Vector3(.04f, -.06f, 0);
        body = new GameObject("body").transform; body.SetParent(root, false);
        for (int i = 0; i < 4; i++) paws[i] = Art.SR("paw" + i, Art.Get("dog_paw"), Color.white, order, body);
        bodyR = Art.SR("body", Art.Get("dog_body"), Color.white, order + 1, body); headR = Art.SR("head", Art.Get("dog_head"), Color.white, order + 2, body);
        sleepR = Art.SR("sleep", Art.Get("dog_sleep"), Color.white, order + 1, body);
    }
    public void Update(float dt, Vector2 p, float faceDeg, bool asleep)
    {
        if (!init) { init = true; lx = p.x; ly = p.y; ang = faceDeg * Mathf.Deg2Rad; }
        root.localPosition = p; if (dt <= 0) return; t += dt;
        float d = Vector2.Distance(p, new Vector2(lx, ly)); if (d > 1.2f) d = 0; lx = p.x; ly = p.y; spd += (d / dt - spd) * (1 - Mathf.Exp(-10 * dt)); fm += ((spd > .05f ? 1 : 0) - fm) * (1 - Mathf.Exp(-8 * dt));
        phase += d / .34f; wSleep += ((asleep ? 1 : 0) - wSleep) * (1 - Mathf.Exp(-5 * dt));
        float e = ang, v = angV, tg = ang + Rig.Wrap(faceDeg * Mathf.Deg2Rad - ang), x = e - tg, ex = Mathf.Exp(-9 * dt), tmp = (v + 9 * x) * dt; ang = Rig.Wrap(tg + (x + tmp) * ex); angV = (v - 9 * tmp) * ex;
        body.localRotation = Quaternion.Euler(0, 0, ang * Mathf.Rad2Deg);
        float awake = 1 - wSleep, br = 1 + .03f * Mathf.Sin(t * 2.2f);
        sleepR.color = new Color(1, 1, 1, wSleep); sleepR.transform.localScale = new Vector3(br, br, 1);
        bodyR.color = headR.color = new Color(1, 1, 1, awake);
        float wag = Mathf.Sin(t * 16) * .08f * awake, TAU = Mathf.PI * 2;
        bodyR.transform.localPosition = new Vector3(-.04f, 0, 0); bodyR.transform.localRotation = Quaternion.Euler(0, 0, wag * 20 * (1 - fm) + Mathf.Sin(TAU * phase) * 4 * fm);
        headR.transform.localPosition = new Vector3(.27f, 0, 0); headR.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.3f) * 8 * awake);
        float[] fx = { .16f, .16f, -.2f, -.2f }, fy = { .12f, -.12f, .13f, -.13f };
        for (int i = 0; i < 4; i++)
        {
            float u = phase + (i == 0 || i == 3 ? 0 : .5f); u -= Mathf.Floor(u); float sx = u < .5f ? .25f - u : -.25f + (u - .5f) * 2 * .5f;
            paws[i].transform.localPosition = new Vector3(fx[i] + sx * .2f * fm, fy[i], 0); paws[i].transform.localScale = new Vector3(1, fy[i] > 0 ? 1 : -1, 1); paws[i].color = new Color(1, 1, 1, awake);
        }
    }
}
