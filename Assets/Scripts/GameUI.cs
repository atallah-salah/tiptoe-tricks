using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// UI (menu, level select, intro, HUD, pause, results), world badges, popups, particles, the autoplay bot and the level checker.
public partial class Game
{
    Canvas C; GameObject menuRoot, levelsRoot, hudRoot, modalRoot; Text timerT, toastT, levelT, sneakT, pranksT, rateT, listT; Image rageFill, rateFill, toastBg, sneakBtn, suspFill;
    readonly List<Image> invIcons = new List<Image>(); float toastTime; readonly List<GameObject> levelCards = new List<GameObject>();
    Color panel = new Color(1f, .98f, .94f, .95f);

    // ===================================================================== screens
    void ShowMenu() { st = S.Menu; Sfx.MusicVol(1); menuRoot.SetActive(true); levelsRoot.SetActive(false); hudRoot.SetActive(false); ClearModal(); }
    void ShowLevels() { st = S.Levels; menuRoot.SetActive(false); levelsRoot.SetActive(true); hudRoot.SetActive(false); ClearModal(); BuildLevelCards(); }
    void ShowIntro()
    {
        st = S.Intro; menuRoot.SetActive(false); levelsRoot.SetActive(false); hudRoot.SetActive(false); ClearModal(); Cam(0, true);
        var card = Modal(560, 300);
        UI.Txt(card, "LEVEL " + L.num, 18, Art.Coral, TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(.5f, 1), new Vector2(0, -22), Vector2.zero, false);
        UI.Txt(card, L.title.ToUpper(), 38, Art.Ink, TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(.5f, 1), new Vector2(0, -46), Vector2.zero, false);
        var rooms = new List<string>(); foreach (var r in L.rooms) rooms.Add(r.name);
        UI.Txt(card, L.blurb + "\n\n" + string.Join("  ·  ", rooms) + "\nPull off at least " + L.need + " of " + pranks.Count + " pranks" + (L.dog ? ". Biscuit is napping somewhere." : "."), 17, new Color(.23f, .16f, .12f, .85f), TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(.5f, 1), new Vector2(0, -100), new Vector2(-60, 0), false);
        UI.Btn(card, "GO!", 28, Art.Mint, Color.white, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 24), new Vector2(200, 62), () => { Sfx.Play("click"); Play(); });
    }
    void Play() { st = S.Play; ClearModal(); menuRoot.SetActive(false); levelsRoot.SetActive(false); hudRoot.SetActive(true); Sfx.MusicVol(.8f); Toast(L.blurb, 3.5f); Cam(0, true); }
    void Pause()
    {
        if (st != S.Play) return; st = S.Pause; ClearModal(); var card = Modal(420, 320);
        UI.Txt(card, "PAUSED", 36, Art.Ink, TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(.5f, 1), new Vector2(0, -22), Vector2.zero, false);
        Button(card, "RESUME", Art.Mint, new Vector2(0, 52), () => { ClearModal(); st = S.Play; });
        Button(card, "RESTART", Art.Sun, new Vector2(0, -12), () => { LoadLevel(li); Play(); });
        Button(card, "LEVELS", new Color32(150, 170, 200, 255), new Vector2(0, -76), () => { LoadLevel(li); ShowLevels(); });
        Text sl = null; var sb = UI.Btn(card, Sfx.On ? "SOUND: ON" : "SOUND: OFF", 16, new Color(.9f, .85f, .78f), Art.Ink, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 16), new Vector2(170, 40), () => { Sfx.On = !Sfx.On; sl.text = Sfx.On ? "SOUND: ON" : "SOUND: OFF"; });
        sl = sb.GetComponentInChildren<Text>();
    }
    void ShowResult(string outcome, int stars)
    {
        st = S.Result; ClearModal(); var card = Modal(560, 330);
        bool win = stars > 0; string title = win ? (stars == 3 ? "PRANK LEGEND!" : "PRANKED!") : outcome == "caught" ? "CAUGHT!" : "TIME'S UP!";
        UI.Txt(card, title, 40, win ? Art.Coral : Art.Ink, TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(.5f, 1), new Vector2(0, -18), Vector2.zero, false);
        for (int i = 0; i < 3; i++)
        {
            var bg = UI.Img(card, "starBg", Art.Star, new Color(.85f, .8f, .72f), new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, .5f), new Vector2((i - 1) * 74, -100 - (i == 1 ? 8 : 0)), new Vector2(64, 64));
            if (i < stars) { var s = UI.Img(card, "star", Art.Star, Art.Sun, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, .5f), new Vector2((i - 1) * 74, -100 - (i == 1 ? 8 : 0)), new Vector2(64, 64)); StartCoroutine(StarPop(s.rectTransform, .25f + i * .3f)); }
        }
        string sub = win ? "Mr. Crabtree is fuming. The audience is in stitches." : outcome == "caught" ? "Mr. Crabtree marched Pip straight home. Hide and tiptoe!" : "Not enough pranks before he got suspicious. Try a different order.";
        UI.Txt(card, sub + "\n\nPranks " + done + "/" + pranks.Count + "   ·   Combos " + combos + "   ·   Audience " + Mathf.RoundToInt(Rating * 100) + "%", 17, new Color(.23f, .16f, .12f, .85f), TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(.5f, 1), new Vector2(0, -150), new Vector2(-50, 0), false);
        bool hasNext = li + 1 < LevelDef.All.Count && Unlocked(li + 1);
        UI.Btn(card, "RETRY", 20, Art.Sun, Color.white, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(hasNext ? -170 : -90, 22), new Vector2(150, 54), () => { Sfx.Play("click"); LoadLevel(li); ShowIntro(); });
        UI.Btn(card, "LEVELS", 20, new Color32(150, 170, 200, 255), Color.white, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(hasNext ? 0 : 90, 22), new Vector2(150, 54), () => { Sfx.Play("click"); ShowLevels(); });
        if (hasNext) UI.Btn(card, "NEXT", 20, Art.Mint, Color.white, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(170, 22), new Vector2(150, 54), () => { Sfx.Play("click"); LoadLevel(li + 1); ShowIntro(); });
    }
    System.Collections.IEnumerator StarPop(RectTransform r, float delay)
    {
        r.localScale = Vector3.zero; float t = 0; while (t < delay) { t += Time.unscaledDeltaTime; yield return null; if (!r) yield break; }
        Sfx.Play("star", .7f); for (t = 0; t < .35f; t += Time.unscaledDeltaTime) { if (!r) yield break; float k = t / .35f; r.localScale = Vector3.one * (1 + .35f * Mathf.Sin(k * Mathf.PI)) * Mathf.Min(1, k * 2.5f); yield return null; }
        if (r) r.localScale = Vector3.one;
    }
    void Button(Transform card, string label, Color c, Vector2 pos, System.Action a) => UI.Btn(card, label, 20, c, Color.white, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), pos, new Vector2(220, 52), () => { Sfx.Play("click"); a(); });
    Transform Modal(float w, float h)
    {
        modalRoot = new GameObject("Modal", typeof(RectTransform)); modalRoot.transform.SetParent(C.transform, false); var mr = (RectTransform)modalRoot.transform; mr.anchorMin = Vector2.zero; mr.anchorMax = Vector2.one; mr.sizeDelta = Vector2.zero;
        var dim = UI.Img(modalRoot.transform, "dim", Art.White, new Color(.15f, .08f, .03f, .35f), Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero); dim.raycastTarget = true;
        UI.Img(modalRoot.transform, "cardSh", UI.Panel, new Color(.25f, .12f, .05f, .25f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -6), new Vector2(w, h), true);
        return UI.Img(modalRoot.transform, "card", UI.Panel, new Color(1f, .98f, .94f, .98f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(w, h), true).transform;
    }
    void ClearModal() { if (modalRoot != null) Destroy(modalRoot); modalRoot = null; }
    // ===================================================================== build
    void BuildUI()
    {
        var cg = new GameObject("Canvas"); C = cg.AddComponent<Canvas>(); C.renderMode = RenderMode.ScreenSpaceOverlay; C.sortingOrder = 10;
        var sc = cg.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 600); sc.matchWidthOrHeight = 1; cg.AddComponent<GraphicRaycaster>();
        UI.Img(C.transform, "vignette", Art.Vignette, Color.white, Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        Color ink = Art.Ink;
        // ---- HUD
        hudRoot = Root("HUD");
        var tl = UI.Img(hudRoot.transform, "levelCard", UI.Panel, panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -22), new Vector2(320, 74), true);
        levelT = UI.Txt(tl.transform, "", 16, Art.Coral, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(0, 1), new Vector2(18, -10), new Vector2(-30, 0), false);
        timerT = UI.Txt(tl.transform, "2:30", 30, ink, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(18, 8), new Vector2(-30, 0), false);
        pranksT = UI.Txt(tl.transform, "", 17, new Color(ink.r, ink.g, ink.b, .75f), TextAnchor.LowerRight, Vector2.zero, Vector2.one, new Vector2(1, 0), new Vector2(-16, 12), new Vector2(-30, 0), false);
        var lp = UI.Img(hudRoot.transform, "prankList", UI.Panel, new Color(1f, .98f, .94f, .82f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -104), new Vector2(250, 40), true);
        listT = UI.Txt(lp.transform, "", 13, ink, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(0, 1), new Vector2(14, -9), new Vector2(-22, 0), false); listT.supportRichText = true; listT.lineSpacing = 1.05f;
        var rc = UI.Img(hudRoot.transform, "rating", UI.Panel, panel, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -22), new Vector2(300, 56), true);
        rateT = UI.Txt(rc.transform, "AUDIENCE", 14, new Color(ink.r, ink.g, ink.b, .65f), TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(.5f, 1), new Vector2(0, -6), Vector2.zero, false);
        var rb = UI.Img(rc.transform, "bar", UI.Panel, new Color(.88f, .83f, .76f), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 10), new Vector2(250, 16), true);
        rateFill = UI.Img(rb.transform, "fill", UI.Panel, Art.Mint, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, .5f), Vector2.zero, new Vector2(6, 0), true);
        foreach (float f in new[] { .6f, .9f }) UI.Img(rb.transform, "starMark", Art.Star, Art.Sun, new Vector2(f, .5f), new Vector2(f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(20, 20));
        var rr = UI.Img(hudRoot.transform, "rage", UI.Panel, panel, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-104, -22), new Vector2(250, 56), true);
        var face = UI.Img(rr.transform, "face", Art.Get("crab_head"), Color.white, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(.5f, .5f), new Vector2(32, 0), new Vector2(44, 44));
        face.transform.localRotation = Quaternion.Euler(0, 0, -90); face.preserveAspect = true;
        UI.Txt(rr.transform, "CRABTREE'S RAGE", 13, new Color(ink.r, ink.g, ink.b, .65f), TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(0, 1), new Vector2(60, -7), new Vector2(-64, 0), false);
        var gb = UI.Img(rr.transform, "bar", UI.Panel, new Color(.88f, .83f, .76f), new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(60, 11), new Vector2(-74, 14), true);
        rageFill = UI.Img(gb.transform, "fill", UI.Panel, Art.Coral, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, .5f), Vector2.zero, new Vector2(6, 0), true);
        UI.Btn(hudRoot.transform, "II", 24, panel, ink, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -22), new Vector2(60, 56), () => { Sfx.Play("click"); Pause(); });
        var sb = UI.Btn(hudRoot.transform, "TIPTOE", 20, Art.Mint, Color.white, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 24), new Vector2(160, 62), ToggleSneak);
        sneakT = sb.GetComponentInChildren<Text>(); sneakBtn = sb.GetComponent<Image>();
        var inv = UI.Img(hudRoot.transform, "inventory", UI.Panel, new Color(1f, .98f, .94f, .9f), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 20), new Vector2(380, 70), true);
        for (int i = 0; i < 5; i++)
        {
            var sl = UI.Img(inv.transform, "slot", UI.Panel, new Color(.9f, .85f, .78f), new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14 + i * 72, 0), new Vector2(64, 52), true);
            var ic = UI.Img(sl.transform, "icon", null, Color.white, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(46, 46)); ic.preserveAspect = true; ic.enabled = false; invIcons.Add(ic);
        }
        var toast = UI.Img(hudRoot.transform, "toast", UI.Panel, new Color(.23f, .16f, .12f, .82f), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 108), new Vector2(660, 46), true);
        toastBg = toast; toastT = UI.Txt(toast.transform, "", 18, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, new Vector2(-24, 0), false);
        // ---- menu
        menuRoot = Root("Menu");
        UI.Img(menuRoot.transform, "dim", Art.White, new Color(.98f, .92f, .82f, .28f), Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        UI.Img(menuRoot.transform, "cardSh", UI.Panel, new Color(.25f, .12f, .05f, .22f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 24), new Vector2(560, 300), true);
        var card = UI.Img(menuRoot.transform, "card", UI.Panel, new Color(1f, .98f, .94f, .96f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 30), new Vector2(560, 300), true);
        UI.Txt(card.transform, "TIPTOE", 74, Art.Coral, TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(.5f, 1), new Vector2(0, -22), Vector2.zero);
        UI.Txt(card.transform, "TRICKS", 54, new Color32(242, 162, 60, 255), TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(.5f, 1), new Vector2(0, -102), Vector2.zero);
        UI.Txt(card.transform, "Sneak into grumpy Mr. Crabtree's house, set up the pranks,\nand don't get caught. Biscuit the bulldog is a light sleeper.", 18, new Color(ink.r, ink.g, ink.b, .8f), TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(.5f, 1), new Vector2(0, -176), new Vector2(-40, 0), false);
        UI.Btn(menuRoot.transform, "PLAY", 34, Art.Mint, Color.white, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -150), new Vector2(240, 76), () => { Sfx.Play("click"); ShowLevels(); });
        UI.Txt(menuRoot.transform, "10 LEVELS  ·  2 TO 5 ROOMS  ·  TAP TO WALK", 16, new Color(ink.r, ink.g, ink.b, .75f), TextAnchor.LowerCenter, Vector2.zero, new Vector2(1, 0), new Vector2(.5f, 0), new Vector2(0, 22), new Vector2(0, 30));
        // ---- level select
        levelsRoot = Root("Levels");
        UI.Img(levelsRoot.transform, "dim", Art.White, new Color(.98f, .92f, .82f, .55f), Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero).raycastTarget = true;
        UI.Txt(levelsRoot.transform, "CHOOSE A PRANK DAY", 34, Art.Coral, TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(.5f, 1), new Vector2(0, -30), Vector2.zero);
        UI.Btn(levelsRoot.transform, "BACK", 18, panel, ink, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -24), new Vector2(110, 48), () => { Sfx.Play("click"); ShowMenu(); });
        levelsRoot.SetActive(false);
    }
    GameObject Root(string n) { var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(C.transform, false); var r = (RectTransform)g.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.sizeDelta = Vector2.zero; return g; }
    void BuildLevelCards()
    {
        foreach (var g in levelCards) Destroy(g); levelCards.Clear();
        float w = 180, h = 150, gap = 16;
        for (int i = 0; i < LevelDef.All.Count; i++)
        {
            var d = LevelDef.All[i]; int c = i % 5, r = i / 5; bool open = Unlocked(i); int idx = i;
            var pos = new Vector2((c - 2) * (w + gap), 60 - r * (h + gap));
            var sh = UI.Img(levelsRoot.transform, "cardSh", UI.Panel, new Color(.25f, .12f, .05f, .2f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), pos + new Vector2(0, -4), new Vector2(w, h), true);
            var b = UI.Btn(levelsRoot.transform, "", 10, open ? new Color(1f, .98f, .94f, .98f) : new Color(.86f, .82f, .76f, .95f), Art.Ink, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), pos, new Vector2(w, h), () => { if (!open) { Sfx.Play("nope"); return; } Sfx.Play("click"); LoadLevel(idx); ShowIntro(); });
            var t = b.transform; levelCards.Add(sh.gameObject); levelCards.Add(b.gameObject);
            UI.Txt(t, (i + 1).ToString(), 38, open ? Art.Coral : new Color(.5f, .45f, .4f), TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(0, 1), new Vector2(14, -6), new Vector2(-20, 0), false);
            UI.Txt(t, d.rooms.Count + " ROOMS", 12, new Color(.23f, .16f, .12f, .55f), TextAnchor.UpperRight, Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-12, -14), new Vector2(-20, 0), false);
            UI.Txt(t, d.title, 16, open ? Art.Ink : new Color(.4f, .36f, .32f), TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(0, .5f), new Vector2(14, -4), new Vector2(-24, 0), false);
            if (open) for (int s = 0; s < 3; s++) UI.Img(t, "star", Art.Star, s < Stars(i) ? (Color)Art.Sun : new Color(.82f, .77f, .7f), new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(12 + s * 30, 12), new Vector2(28, 28));
            else UI.Txt(t, "LOCKED", 14, new Color(.4f, .36f, .32f), TextAnchor.LowerLeft, Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(14, 14), new Vector2(-24, 0), false);
        }
        // the Btn helper parents its drop shadow to levelsRoot; collect those too
        foreach (Transform ch in levelsRoot.transform) if (ch.name == "btnShadow_" && !levelCards.Contains(ch.gameObject)) levelCards.Add(ch.gameObject);
    }
    // ===================================================================== HUD
    void Toast(string s, float dur) { if (toastT == null) return; toastT.text = s; toastTime = dur; }
    void RefreshHUD()
    {
        if (levelT == null || L == null) return;
        levelT.text = "LEVEL " + L.num + "  ·  " + L.title.ToUpper();
        pranksT.text = "PRANKS " + done + "/" + L.need;
        var sb = new System.Text.StringBuilder();
        foreach (var k in pranks)
        {
            string mark = k.done ? "<color=#3fae86>DONE</color>" : k.armed ? "<color=#e8684a>SET</color>" : (k.info.item == null || inv.Contains(k.info.item)) ? "<color=#c58a2a>READY</color>" : "<color=#9a8a7a>need " + Pranks.ItemName[k.info.item].ToLower() + "</color>";
            sb.Append(k.done ? "<color=#8a7c70>" + k.info.name + "</color>" : k.info.name).Append("  ").Append(mark).Append('\n');
        }
        listT.text = sb.ToString().TrimEnd();
        var r = (RectTransform)listT.transform.parent; r.sizeDelta = new Vector2(270, 18 + pranks.Count * 17.5f);
    }
    void RefreshInv()
    {
        for (int i = 0; i < invIcons.Count; i++) { bool has = i < inv.Count; invIcons[i].enabled = has; if (has) invIcons[i].sprite = Art.Get("it_" + inv[i]); }
        RefreshHUD();
    }
    void HUD(float dt)
    {
        if (timerT == null || L == null) return;
        int sec = Mathf.CeilToInt(timeLeft); timerT.text = (sec / 60) + ":" + (sec % 60).ToString("00");
        timerT.color = timeLeft < 20 && st == S.Play ? Color.Lerp(Art.Ink, Art.Coral, Mathf.PingPong(Time.time * 2, 1)) : (Color)Art.Ink;
        toastTime -= Time.unscaledDeltaTime; float a = Mathf.Clamp01(toastTime * 3);
        toastBg.color = new Color(.23f, .16f, .12f, .82f * a); toastT.color = new Color(1, 1, 1, a);
        rageFill.rectTransform.anchorMax = new Vector2(Mathf.Max(.03f, rage), 1);
        rateFill.rectTransform.anchorMax = new Vector2(Mathf.Max(.03f, Rating), 1);
        rateT.text = "AUDIENCE  " + Mathf.RoundToInt(Rating * 100) + "%";
        // emote over Crabtree
        if (emoteMesh == null) MakeEmote();
        bool showE = emoteT > 0 || nb.state == "alert" || nb.state == "chase";
        string es = nb.state == "chase" ? "!" : nb.state == "alert" ? "?" : emote;
        emoteRoot.gameObject.SetActive(showE && es != null && st != S.Menu && st != S.Levels);
        if (emoteRoot.gameObject.activeSelf) { emoteMesh.text = es; emoteRoot.localPosition = (Vector3)(nb.pos + new Vector2(0, .75f + Mathf.Sin(Time.time * 6) * .04f)); emoteDisc.color = es == "!" ? (Color)Art.Coral : Art.Sun; }
        // action progress bar over Pip
        if (progRoot == null) MakeProg();
        progRoot.gameObject.SetActive(act != null);
        if (act != null) { progRoot.localPosition = (Vector3)(pl.pos + new Vector2(0, .62f)); float k = Mathf.Clamp01(actT / actDur); progFill.transform.localScale = new Vector3(.7f * k, .07f, 1); progFill.transform.localPosition = new Vector3(-.35f + .35f * k, 0, 0); }
        exitBadge.gameObject.SetActive(st == S.Play && done >= L.need && !finished);
        if (exitBadge.gameObject.activeSelf) exitBadge.localPosition = (Vector3)(ExitPoint() + new Vector2(0, .45f + Mathf.Sin(Time.time * 3) * .05f));
        if (night != null) { }
    }
    Transform emoteRoot, progRoot; TextMesh emoteMesh; SpriteRenderer emoteDisc, progFill;
    void MakeEmote()
    {
        emoteRoot = new GameObject("emote").transform; emoteRoot.SetParent(C.transform.parent, false);
        Art.SR("ring", Art.Round(32), Color.white, 420, emoteRoot).transform.localScale = Vector3.one * .4f;
        emoteDisc = Art.SR("disc", Art.Round(32), Art.Sun, 421, emoteRoot); emoteDisc.transform.localScale = Vector3.one * .34f;
        emoteMesh = Text3D(emoteRoot, "?", 70, .05f, Color.white, 422, false);
    }
    void MakeProg()
    {
        progRoot = new GameObject("prog").transform; progRoot.SetParent(C.transform.parent, false);
        Art.Box("bg", Vector2.zero, new Vector2(.78f, .13f), new Color(.2f, .12f, .06f, .7f), 420, progRoot);
        progFill = Art.Box("fill", Vector2.zero, new Vector2(.7f, .07f), Art.Mint, 421, progRoot);
    }
    TextMesh Text3D(Transform parent, string s, int size, float charSize, Color c, int order, bool shadow)
    {
        if (shadow) { var sh = Text3D(parent, s, size, charSize, new Color(.18f, .1f, .05f, c.a * .8f), order - 1, false); sh.transform.localPosition = new Vector3(.025f, -.03f, 0); }
        var tm = new GameObject("t").AddComponent<TextMesh>(); tm.transform.SetParent(parent, false); tm.font = Art.Font; tm.text = s; tm.fontSize = size; tm.characterSize = charSize; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = c;
        var mr = tm.GetComponent<MeshRenderer>(); mr.sharedMaterial = Art.Font.material; mr.sortingOrder = order; return tm;
    }
    // ===================================================================== world badges
    Badge MakeBadge(PropDef p)
    {
        var b = new Badge { p = p, t = new GameObject("badge_" + p.id).transform }; b.t.SetParent(world, false);
        b.ring = Art.SR("ring", Art.Round(32), new Color(1, 1, 1, .95f), 400, b.t); b.ring.transform.localScale = Vector3.one * .38f;
        b.disc = Art.SR("disc", Art.Round(32), Art.Coral, 401, b.t); b.disc.transform.localScale = Vector3.one * .32f;
        b.icon = Art.SR("icon", null, Color.white, 402, b.t);
        b.txt = Text3D(b.t, "!", 64, .045f, Color.white, 403, false); b.txt.transform.localPosition = new Vector3(0, .01f, 0);
        return b;
    }
    Transform MakeExitBadge()
    {
        var t = new GameObject("exitBadge").transform; t.SetParent(world, false);
        var bg = Art.SR("bg", Art.Round(32), Color.white, 400, t); bg.transform.localScale = new Vector3(.86f, .36f, 1);
        var fg = Art.SR("fg", Art.Round(32), Art.Mint, 401, t); fg.transform.localScale = new Vector3(.8f, .3f, 1);
        Text3D(t, "EXIT", 56, .034f, Color.white, 402, false); t.gameObject.SetActive(false); return t;
    }
    void Badges()
    {
        float tt = Time.time;
        foreach (var b in badges)
        {
            var p = b.p; var k = pranks.Find(q => q.prop == p);
            string mode = null;
            if (p.give != null && !searched.Contains(p.id)) mode = "give";
            else if (k != null && !k.done) mode = k.armed ? "armed" : "prank";
            else if (p.hide != null) mode = "hide";
            bool show = mode != null && (st == S.Play || st == S.Pause) && !(hidden && hideProp == p);
            b.t.gameObject.SetActive(show); if (!show) continue;
            var r = H.PropRect(p); b.t.localPosition = new Vector3(r.center.x + r.width * .28f, r.center.y + r.height * .3f + Mathf.Sin(tt * 2.4f + p.p.x) * .04f, 0);
            if (r.width < .7f && r.height < .7f) b.t.localPosition = new Vector3(r.center.x, r.yMax + .2f + Mathf.Sin(tt * 2.4f + p.p.x) * .04f, 0);
            string item = mode == "prank" || mode == "armed" ? k.info.item : null; Sprite ic = item != null ? Art.Get("it_" + item) : null;
            b.icon.sprite = ic; b.icon.enabled = ic != null; if (ic != null) { var sz = Art.Size("it_" + item); b.icon.transform.localScale = Vector3.one * (.26f / Mathf.Max(sz.x, sz.y)); }
            b.txt.gameObject.SetActive(ic == null);
            bool can = mode == "prank" && (item == null || inv.Contains(item));
            if (mode == "give") { b.disc.color = Art.Sun; b.txt.text = "?"; b.txt.color = Color.white; }
            else if (mode == "hide") { b.disc.color = new Color(.36f, .55f, .78f); b.txt.text = "~"; b.txt.color = Color.white; }
            else if (mode == "armed") { b.disc.color = Art.Mint; b.txt.text = "!"; b.icon.color = new Color(1, 1, 1, .9f); }
            else { b.disc.color = can ? (Color)Art.Coral : new Color(.72f, .68f, .64f); b.txt.text = "!"; b.icon.color = new Color(1, 1, 1, can ? 1 : .45f); }
            float pulse = can ? 1 + .08f * Mathf.Sin(tt * 6) : 1; b.ring.transform.localScale = Vector3.one * .38f * pulse;
        }
    }
    // ===================================================================== popups + particles
    class Pt { public SpriteRenderer sr; public Vector2 v; public float life, max, s0, s1, spin, grav; public Color c; }
    class Pop { public Transform t; public TextMesh[] m; public float life, max; public Vector2 p0; }
    readonly List<Pt> pts = new List<Pt>(); readonly List<Pop> pops = new List<Pop>();
    void ClearFx() { foreach (var p in pts) if (p.sr) Destroy(p.sr.gameObject); pts.Clear(); foreach (var p in pops) if (p.t) Destroy(p.t.gameObject); pops.Clear(); }
    void Popup(Vector2 at, string s, Color c, float scale, bool big = false)
    {
        var t = new GameObject("pop").transform; t.SetParent(world, false); t.localPosition = at;
        var m = Text3D(t, s, big ? 72 : 60, .028f * scale, c, 430, true);
        pops.Add(new Pop { t = t, m = t.GetComponentsInChildren<TextMesh>(), life = 0, max = big ? 1.9f : 1.3f, p0 = at });
    }
    void Emit(Sprite s, Vector2 p, Vector2 v, float life, float s0, float s1, Color c, float grav = 0, float spin = 0)
    {
        var sr = Art.SR("pt", s, c, 360, world); sr.transform.localPosition = p; sr.transform.localScale = Vector3.one * s0;
        pts.Add(new Pt { sr = sr, v = v, life = 0, max = life, s0 = s0, s1 = s1, spin = spin, grav = grav, c = c });
    }
    void FxUpdate(float dt)
    {
        for (int i = pts.Count - 1; i >= 0; i--)
        {
            var p = pts[i]; p.life += dt; if (p.life >= p.max || p.sr == null) { if (p.sr) Destroy(p.sr.gameObject); pts.RemoveAt(i); continue; }
            float k = p.life / p.max; p.v.y -= p.grav * dt; p.v *= 1 - 1.2f * dt;
            p.sr.transform.localPosition += (Vector3)(p.v * dt); p.sr.transform.localScale = Vector3.one * Mathf.Lerp(p.s0, p.s1, k); p.sr.transform.Rotate(0, 0, p.spin * dt);
            var c = p.c; c.a *= k < .15f ? k / .15f : 1 - (k - .15f) / .85f; p.sr.color = c;
        }
        for (int i = pops.Count - 1; i >= 0; i--)
        {
            var p = pops[i]; p.life += dt; if (p.life >= p.max || p.t == null) { if (p.t) Destroy(p.t.gameObject); pops.RemoveAt(i); continue; }
            float k = p.life / p.max; p.t.localPosition = p.p0 + new Vector2(0, .7f * (1 - (1 - k) * (1 - k)));
            float sc = k < .12f ? Mathf.Lerp(.4f, 1.15f, k / .12f) : k < .22f ? Mathf.Lerp(1.15f, 1, (k - .12f) / .1f) : 1; p.t.localScale = Vector3.one * sc;
            float a = k > .7f ? 1 - (k - .7f) / .3f : 1; foreach (var m in p.m) { var c = m.color; c.a = (m.GetComponent<MeshRenderer>().sortingOrder == 429 ? .8f : 1) * a; m.color = c; }
        }
    }
    void ReactFx(Fx fx)
    {
        Vector2 c = nb.pos, head = nb.pos + (Vector2)(Quaternion.Euler(0, 0, nb.rig.ang * Mathf.Rad2Deg) * new Vector2(.08f, 0));
        string id = pranks.Find(q => q.done && q.info.fx == fx && playT - lastPrankT < .01f)?.info.id;
        var fwd = (Vector2)(Quaternion.Euler(0, 0, nb.rig.ang * Mathf.Rad2Deg) * Vector2.right);
        switch (fx)
        {
            case Fx.Gas: for (int i = 0; i < 16; i++) Emit(Art.Glow, c - fwd * .2f, Random.insideUnitCircle * .8f - fwd * .5f, 1.6f, .25f, .9f, new Color(.62f, .8f, .3f, .5f)); Sfx.Play("whoopee"); break;
            case Fx.Sour: for (int i = 0; i < 12; i++) Emit(Art.Glow, head, Random.insideUnitCircle * 1.2f, 1.2f, .15f, .5f, new Color(.95f, .85f, .2f, .65f)); Sfx.Play("bleurgh"); break;
            case Fx.Sneeze: for (int i = 0; i < 18; i++) Emit(Art.Glow, head + fwd * .2f, fwd * Random.Range(1.5f, 3.2f) + Random.insideUnitCircle * .6f, .9f, .1f, .4f, new Color(1, 1, 1, .7f)); Sfx.Play("sneeze"); break;
            case Fx.Sticky: for (int i = 0; i < 10; i++) Emit(Art.Glow, c + Random.insideUnitCircle * .3f, Random.insideUnitCircle * .4f, 1.4f, .12f, .3f, new Color(.95f, .9f, .7f, .7f)); Sfx.Play("grumble"); break;
            case Fx.Rage: case Fx.Music:
                for (int i = 0; i < 14; i++) Emit(Art.Glow, head, new Vector2(Random.Range(-.6f, .6f), Random.Range(.6f, 1.4f)), 1.3f, .12f, .45f, fx == Fx.Music ? new Color(.3f, .2f, .5f, .7f) : new Color(1, 1, 1, .65f));
                Sfx.Play(fx == Fx.Music ? "metal" : "yell"); if (fx == Fx.Music) Sfx.Play("grumble", .7f); break;
            case Fx.Slip: for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; Emit(Art.Star, head, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.1f, 1.2f, .16f, .08f, Art.Sun, 0, 300); } Sfx.Play("boing"); Sfx.Play("yell", .6f); break;
            case Fx.Soak: case Fx.Dye: case Fx.Foam:
                for (int i = 0; i < 26; i++) Emit(Art.Glow, head + Random.insideUnitCircle * .2f, Random.insideUnitCircle * 2f, .9f, .1f, .05f, fx == Fx.Foam ? new Color(1, 1, 1, .9f) : fx == Fx.Dye ? new Color(.25f, .45f, 1f, .85f) : new Color(.55f, .8f, 1f, .85f), 0);
                Sfx.Play("splash"); if (fx == Fx.Dye) nb.rig.tint = new Color(.55f, .72f, 1f); break;
            case Fx.Burn: for (int i = 0; i < 20; i++) Emit(Art.Glow, head, new Vector2(Random.Range(-.5f, .5f), Random.Range(.8f, 1.8f)), 1f, .2f, .05f, Random.value < .5f ? new Color(1f, .45f, .1f, .8f) : new Color(1f, .8f, .2f, .8f)); Sfx.Play("sizzle"); Sfx.Play("yell", .8f); break;
            case Fx.Scare:
                for (int i = 0; i < 8; i++) Emit(Art.Glow, head, Random.insideUnitCircle.normalized * 1.2f, .8f, .1f, .04f, new Color(.6f, .85f, 1f, .9f));
                Sfx.Play(id == "alarm" ? "bell" : id == "drums" ? "drums" : id == "duck" ? "quack" : id == "clock" ? "bong" : "scream"); if (id == "alarm" || id == "drums" || id == "clock" || id == "duck") Sfx.Play("scream", .6f); break;
            case Fx.Itch: for (int i = 0; i < 24; i++) Emit(Art.Glow, c + Random.insideUnitCircle * .35f, Random.insideUnitCircle * .5f, 1.5f, .05f, .05f, new Color(.25f, .18f, .1f, .9f)); Sfx.Play("grumble"); break;
            case Fx.Boom: for (int i = 0; i < 18; i++) Emit(Art.Glow, c + Random.insideUnitCircle * .3f, Random.insideUnitCircle * 1.4f, 1.6f, .25f, 1f, new Color(.5f, .5f, .5f, .55f)); Sfx.Play(id == "horn" ? "honk" : "bang"); Sfx.Play("yell", .6f); break;
            case Fx.Dog: Sfx.Play("bark"); Sfx.Play("scream", .7f); break;
        }
    }
    // ===================================================================== autoplay bot (playtest solver)
    void GoTo(PropDef p) { if (goalProp == p && pl.path.Count > 0) return; if (hidden) { hidden = false; hideProp = null; } act = null; goalProp = p; goExit = false; pl.path = H.Path(pl.pos, StandPoint(p)); }
    List<PropDef> Tasks()
    {
        var list = new List<PropDef>();
        foreach (var k in pranks)
        {
            if (k.done || k.armed) continue;
            if (k.info.item == null || inv.Contains(k.info.item)) list.Add(k.prop);
            else { var g = L.props.Find(p => p.give == k.info.item && !searched.Contains(p.id)); if (g != null && inv.Count < 5) list.Add(g); }
        }
        list.Sort((a, b) => Vector2.Distance(pl.pos, StandPoint(a)).CompareTo(Vector2.Distance(pl.pos, StandPoint(b))));
        return list;
    }
    // where Crabtree will be looking over the next few seconds: now, along his path, at his destination, and at his next stop
    List<(Vector2 p, float face, float range)> Watch(float horizon)
    {
        var w = new List<(Vector2, float, float)>(); float R = 4.4f * (1 + rage * .1f) * (L.night ? .82f : 1);
        if (!Blind) w.Add((Eye, LookDeg, ConeRange));
        void Walk(Vector2 from, List<Vector2> path, float budget)
        {
            var a = from; float t = 0;
            foreach (var q in path) { var d = q - a; float len = d.magnitude; if (len < .01f) continue; float f = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; for (float s = 0; s < len; s += .5f) { w.Add((a + d / len * s, f, R)); t += .5f / 1.5f; if (t > budget) return; } a = q; }
        }
        float tl;
        if (nb.state == "walk" || nb.state == "toSeat" || nb.state == "search" || nb.state == "flee")
        {
            Walk(nb.pos, nb.path, horizon); w.Add((nb.at.use, nb.at.useFace, R)); if (nb.at.seat) w.Add((nb.at.seatPos, nb.at.seatFace, 2.8f));
            float plen = 0; var a = nb.pos; foreach (var q in nb.path) { plen += Vector2.Distance(a, q); a = q; } tl = plen / 1.5f + L.routine[ri].dur;
        }
        else tl = nb.state == "react" ? reactT : nb.t;
        if (tl < horizon)
        {
            var nx = L.P(L.routine[(ri + 1) % L.routine.Count].at); var path = H.Path(nb.state == "sit" && nb.at.seat ? nb.at.use : nb.at.use, nx.use);
            Walk(nb.at.use, path, horizon - tl); w.Add((nx.use, nx.useFace, R)); if (nx.seat) w.Add((nx.seatPos, nx.seatFace, 2.8f));
        }
        return w;
    }
    bool Seen(Vector2 q, List<(Vector2 p, float face, float range)> w, float slack = 25)
    {
        foreach (var (p, f, r) in w) { var d = q - p; float dist = d.magnitude; if (dist < .9f) return true; if (dist > r + .7f) continue; if (Mathf.Abs(Mathf.DeltaAngle(f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg)) > ConeHalf + slack) continue; if (H.LOS(p, q)) return true; }
        return false;
    }
    float PathLen(List<Vector2> path, Vector2 from) { float l = 0; var a = from; foreach (var q in path) { l += Vector2.Distance(a, q); a = q; } return l; }
    bool RouteClear(List<Vector2> path, List<(Vector2, float, float)> w)
    {
        var a = pl.pos; foreach (var q in path) { float len = Vector2.Distance(a, q); for (float s = 0; s <= len; s += .4f) if (Seen(Vector2.Lerp(a, q, len < .01f ? 1 : s / len), w)) return false; a = q; }
        return true;
    }
    bool Safe(PropDef p)
    {
        if (nb.state == "chase" || nb.state == "alert") return false;
        var sp = StandPoint(p); var k = pranks.Find(q => q.prop == p);
        float work = p.give != null && !searched.Contains(p.id) ? 1.1f : k != null ? k.info.setup : 0;
        var path = H.Path(pl.pos, sp); float travel = PathLen(path, pl.pos) / 1.6f;
        if (Seen(sp, Watch(travel + work + 2.5f))) return false;
        if (!RouteClear(path, Watch(travel + .5f))) return false;
        if (k != null && L.routine[ri].at == k.Trig && (nb.state == "use" || nb.state == "sit" || nb.state == "toSeat")) return false;
        return true;
    }
    bool Exposed() => Seen(pl.pos, Watch(6.5f));
    PropDef BestHide(bool any = false)
    {
        PropDef best = null; float bd = 1e9f;
        foreach (var p in L.props) if (p.hide != null)
        {
            var hp = HidePoint(p); var path = H.Path(pl.pos, hp); float d = PathLen(path, pl.pos); if (d >= bd) continue;
            if (!any && !hidden && !RouteClear(path, Watch(d / 1.6f + .3f))) continue; bd = d; best = p;
        }
        return best;
    }
    Vector2? SafeSpot()
    {
        var w = Watch(6); Vector2? best = null; float bd = 1e9f;
        var cands = new List<Vector2>(); foreach (var p in L.props) if (p.use != Vector2.zero) cands.Add(p.use); foreach (var r in L.rooms) cands.Add(NearFree(r.r.center));
        foreach (var c in cands) { if (!H.Walkable(c) || Seen(c, w, 15)) continue; var path = H.Path(pl.pos, c); if (!RouteClear(path, Watch(2))) continue; float d = PathLen(path, pl.pos); if (d < bd) { bd = d; best = c; } }
        return best;
    }
    void BotLog(string m) => Debug.Log("BOT t=" + playT.ToString("0.0") + " " + m + " | nb=" + nb.state + "@" + L.routine[ri].at + " pl=" + pl.pos.ToString("0.0"));
    float tickT;
    void Bot(float dt)
    {
        botT -= dt; if (botT > 0) return; botT = .2f;
        tickT -= .2f; if (tickT <= 0) { tickT = 1; BotLog("tick goal=" + (goalProp == null ? "-" : goalProp.id) + " act=" + (act != null) + " hid=" + hidden + " path=" + pl.path.Count + " exp=" + Exposed() + " nbpos=" + nb.pos.ToString("0.0")); }
        bool wantSneak = (dg != null && dg.state == "sleep" && Vector2.Distance(pl.pos, dg.pos) < 3.6f) || (H.LOS(Eye, pl.pos) && Vector2.Distance(Eye, pl.pos) < 7);
        if (wantSneak != sneak) ToggleSneak();
        if (act != null) { if (H.LOS(Eye, pl.pos) && Vector2.Distance(Eye, pl.pos) < ConeRange && !Blind && Mathf.Abs(Mathf.DeltaAngle(LookDeg, Mathf.Atan2(pl.pos.y - Eye.y, pl.pos.x - Eye.x) * Mathf.Rad2Deg)) < 70) { act = null; actProp = null; } else return; }
        if (nb.state == "chase") { if (!hidden) { var h = BestHide(true); if (h != null) { if (goalProp != h) { BotLog("flee-hide " + h.id); GoTo(h); } } } return; }
        bool needMet = done >= L.need; var tasks = Tasks();
        if (needMet && (tasks.Count == 0 || timeLeft < 45))
        {
            if (goExit) return;
            var ep = H.Path(pl.pos, ExitPoint());
            if (RouteClear(ep, Watch(PathLen(ep, pl.pos) / 1.6f + 1))) { if (hidden) { hidden = false; hideProp = null; } goalProp = null; goExit = true; pl.path = ep; BotLog("exit"); return; }
        }
        if (goalProp != null && pl.path.Count > 0 && goalProp.hide == null) { if (!Safe(goalProp)) { BotLog("abort " + goalProp.id); goalProp = null; pl.path.Clear(); } else return; }
        foreach (var t in tasks) if (Safe(t)) { if (goalProp != t) BotLog("go " + t.id); GoTo(t); return; }
        if (!hidden && goalProp == null && pl.path.Count == 0 && nb.state != "chase") { var h0 = BestHide(); if (h0 != null) { BotLog("wait-hide " + h0.id); GoTo(h0); return; } }
        if (!hidden && (goalProp == null || goalProp.hide == null) && Exposed())
        {
            var h = BestHide(); if (h != null) { if (goalProp != h) BotLog("hide " + h.id); GoTo(h); return; }
            var s = SafeSpot(); if (s != null) { if (pl.path.Count == 0) { BotLog("dodge " + s.Value); goalProp = null; pl.path = H.Path(pl.pos, s.Value); } return; }
            var h2 = BestHide(true); if (h2 != null && goalProp != h2) { BotLog("last-hide " + h2.id); GoTo(h2); }
        }
    }
    // ===================================================================== level checker (logs problems for the test harness)
    void Check()
    {
        int bad = 0; void E(string m) { bad++; Debug.LogWarning("CHECK L" + L.num + " " + m); }
        bool Reach(Vector2 a, Vector2 b) { if (Vector2.Distance(a, b) < .05f) return true; var p = H.Path(a, b); return p.Count > 0 && Vector2.Distance(p[p.Count - 1], b) < .35f; }
        foreach (var p in L.props)
        {
            bool inter = p.prank != null || p.give != null || p.hide != null || L.routine.Exists(s => s.at == p.id);
            if (!inter) continue;
            var sp = p.use != Vector2.zero ? p.use : NearestFree(p);
            if (!H.Walkable(sp)) E(p.id + " stand point not walkable " + sp);
            else if (!Reach(L.start, sp)) E(p.id + " unreachable from start");
        }
        foreach (var k in pranks)
        {
            if (!L.routine.Exists(s => s.at == k.Trig)) E("prank " + k.info.id + " trigger " + k.Trig + " not in routine");
            if (k.info.item != null && !L.props.Exists(p => p.give == k.info.item)) E("prank " + k.info.id + " item " + k.info.item + " not found anywhere");
        }
        foreach (var s in L.routine) if (L.P(s.at) == null) E("routine prop missing " + s.at);
        for (int i = 0; i < L.props.Count; i++) for (int j = i + 1; j < L.props.Count; j++)
        {
            var a = L.props[i]; var b = L.props[j]; if (!a.solid || !b.solid || a.art.StartsWith("rug") || b.art.StartsWith("rug") || a.art == "parasol" || b.art == "parasol") continue;
            var ra = H.PropRect(a); var rb = H.PropRect(b); ra.xMin += .05f; ra.xMax -= .05f; ra.yMin += .05f; ra.yMax -= .05f; if (ra.Overlaps(rb)) E("overlap " + a.id + " / " + b.id);
        }
        foreach (var p in L.props) if (p.solid && !p.art.StartsWith("rug")) { var r = H.PropRect(p); bool inside = false; foreach (var rm in L.rooms) if (rm.r.Contains(r.center)) inside = true; if (!inside) E("prop outside rooms " + p.id); }
        foreach (var d in L.doors)
        {
            var m = d.vertical ? new Vector2(d.a.x, d.a.y + d.len / 2) : new Vector2(d.a.x + d.len / 2, d.a.y); var n = d.vertical ? new Vector2(.45f, 0) : new Vector2(0, .45f);
            if (!H.Walkable(m + n) && H.RoomAt(m + n) != null) E("door blocked + side " + m); if (!H.Walkable(m - n) && (H.RoomAt(m - n) != null)) E("door blocked - side " + m);
        }
        Debug.Log("CHECK L" + L.num + (bad == 0 ? " ok" : " problems=" + bad) + " pranks=" + pranks.Count + " need=" + L.need);
    }
}
