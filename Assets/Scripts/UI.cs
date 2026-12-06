using UnityEngine;
using UnityEngine.UI;

// Small uGUI helpers (rounded panels, text with soft shadow, buttons).
public static class UI
{
    public static RectTransform RT(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var g = new GameObject(name, typeof(RectTransform)); g.transform.SetParent(parent, false); var r = (RectTransform)g.transform;
        r.anchorMin = aMin; r.anchorMax = aMax; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size; return r;
    }
    public static Image Img(Transform parent, string name, Sprite s, Color c, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, bool sliced = false)
    {
        var r = RT(parent, name, aMin, aMax, pivot, pos, size); var i = r.gameObject.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = false;
        if (sliced) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1; }
        return i;
    }
    static Sprite _panel; public static Sprite Panel { get { if (_panel == null) _panel = MakePanel(); return _panel; } }
    static Sprite MakePanel()
    {
        int n = 64, rad = 22; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float cx = Mathf.Clamp(x + .5f, rad, n - rad), cy = Mathf.Clamp(y + .5f, rad, n - rad); float d = new Vector2(x + .5f - cx, y + .5f - cy).magnitude;
            px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(rad - d + .5f));
        }
        t.SetPixels(px); t.Apply();
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(rad, rad, rad, rad));
    }
    public static Text Txt(Transform parent, string s, int size, Color c, TextAnchor anchor, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 sz, bool shadow = true)
    {
        var r = RT(parent, "txt", aMin, aMax, pivot, pos, sz); var t = r.gameObject.AddComponent<Text>(); t.font = Art.Font; t.text = s; t.fontSize = size; t.color = c; t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
        if (shadow) { var sh = r.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(.2f, .1f, .04f, .35f); sh.effectDistance = new Vector2(0, -2); }
        return t;
    }
    public static Button Btn(Transform parent, string label, int fs, Color bg, Color fg, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, System.Action onClick)
    {
        Img(parent, "btnShadow_" + label, Panel, new Color(.25f, .12f, .05f, .22f), aMin, aMax, pivot, pos + new Vector2(0, -4), size, true);
        var im = Img(parent, "btn_" + label, Panel, bg, aMin, aMax, pivot, pos, size, true); im.raycastTarget = true;
        var b = im.gameObject.AddComponent<Button>(); b.targetGraphic = im; var cb = b.colors; cb.pressedColor = new Color(.85f, .85f, .85f); b.colors = cb;
        b.onClick.AddListener(() => onClick());
        if (!string.IsNullOrEmpty(label)) Txt(im.transform, label, fs, fg, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        return b;
    }
}
