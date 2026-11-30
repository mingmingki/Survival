using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Survival
{
    /// <summary>Small helpers to build the whole UI in code (no prefabs or scene setup needed).</summary>
    public static class UIFactory
    {
        static Font font;
        static Sprite rounded, circle, ring;

        public static readonly Color Panel = new Color(0.08f, 0.09f, 0.11f, 0.88f);
        public static readonly Color PanelLight = new Color(0.18f, 0.2f, 0.23f, 0.92f);
        public static readonly Color Accent = new Color(0.95f, 0.75f, 0.25f, 1f);
        public static readonly Color Danger = new Color(0.85f, 0.25f, 0.22f, 1f);
        public static readonly Color TextMain = new Color(0.95f, 0.95f, 0.93f, 1f);
        public static readonly Color TextDim = new Color(0.7f, 0.72f, 0.74f, 1f);

        public static Font DefaultFont
        {
            get
            {
                if (font != null) return font;
                try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { font = null; }
                if (font == null) { try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { font = null; } }
                if (font == null) font = Font.CreateDynamicFontFromOSFont(new[] { "Apple SD Gothic Neo", "Noto Sans CJK KR", "Malgun Gothic", "Arial" }, 32);
                return font;
            }
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        /// <summary>A rect anchored at one point (e.g. bottom-right) with a fixed size.</summary>
        public static RectTransform At(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size) => Rect(name, parent, anchor, anchor, anchor, pos, size);

        public static RectTransform Stretch(string name, Transform parent)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return rt;
        }

        public static Image Image(RectTransform rt, Color c, Sprite sprite = null, bool raycast = false)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = raycast;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sprite.border.sqrMagnitude > 0 ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            }
            return img;
        }

        public static Text Text(Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var rt = Stretch("Text", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.6f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        public static Button Button(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction onClick, Color? color = null, int fontSize = 36)
        {
            var rt = At("Button_" + label, parent, anchor, pos, size);
            var img = Image(rt, color ?? PanelLight, Rounded, true);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.highlightedColor = new Color(1f, 1f, 1f, 1f);
            cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            b.colors = cb;
            if (onClick != null) b.onClick.AddListener(onClick);
            Text(rt, label, fontSize, TextMain);
            return b;
        }

        public static void SetLabel(Button b, string label)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = label;
        }

        public static Sprite Rounded
        {
            get
            {
                if (rounded == null) rounded = MakeRounded(64, 18);
                return rounded;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circle == null) circle = MakeCircle(128, 0f);
                return circle;
            }
        }

        public static Sprite Ring
        {
            get
            {
                if (ring == null) ring = MakeCircle(128, 0.82f);
                return ring;
            }
        }

        static Sprite MakeRounded(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                    float dy = Mathf.Max(0, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    byte a = (byte)(Mathf.Clamp01(radius - d + 0.5f) * 255);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        static Sprite MakeCircle(int size, float inner)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                    float a = Mathf.Clamp01(r - d);
                    if (inner > 0f) a *= Mathf.Clamp01(d - r * inner);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }

    /// <summary>Keeps UI inside the screen's safe area (notches, rounded corners).</summary>
    public class SafeArea : MonoBehaviour
    {
        RectTransform rt;
        UnityEngine.Rect last;

        void Awake() { rt = (RectTransform)transform; Apply(); }
        void Update() { if (Screen.safeArea != last) Apply(); }

        void Apply()
        {
            last = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var min = last.position; var max = last.position + last.size;
            rt.anchorMin = new Vector2(min.x / Screen.width, min.y / Screen.height);
            rt.anchorMax = new Vector2(max.x / Screen.width, max.y / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>An inventory/hotbar slot picture: colour block, short name, count, durability.</summary>
    public class SlotView
    {
        public readonly RectTransform rt;
        public readonly Button button;
        readonly Image bg, icon, durBack, durFill;
        readonly Text nameText, countText, keyText;

        public SlotView(Transform parent, Vector2 anchor, Vector2 pos, float size, int number, UnityAction onClick)
        {
            rt = UIFactory.At("Slot", parent, anchor, pos, new Vector2(size, size));
            bg = UIFactory.Image(rt, new Color(0.1f, 0.11f, 0.13f, 0.78f), UIFactory.Rounded, true);
            button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            if (onClick != null) button.onClick.AddListener(onClick);

            var iconRt = UIFactory.Rect("Icon", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(size * 0.5f, size * 0.5f));
            icon = UIFactory.Image(iconRt, Color.white, UIFactory.Rounded);
            var nameRt = UIFactory.Rect("Name", rt, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(-6, 30));
            nameText = UIFactory.Text(nameRt, "", Mathf.RoundToInt(size * 0.2f), UIFactory.TextMain);
            var countRt = UIFactory.Rect("Count", rt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-6, -2), new Vector2(60, 32));
            countText = UIFactory.Text(countRt, "", Mathf.RoundToInt(size * 0.24f), UIFactory.TextMain, TextAnchor.UpperRight, FontStyle.Bold);
            if (number > 0)
            {
                var keyRt = UIFactory.Rect("Key", rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -2), new Vector2(30, 28));
                keyText = UIFactory.Text(keyRt, number.ToString(), Mathf.RoundToInt(size * 0.18f), UIFactory.TextDim, TextAnchor.UpperLeft);
            }
            var dbRt = UIFactory.Rect("Dur", rt, new Vector2(0.15f, 0), new Vector2(0.85f, 0), new Vector2(0.5f, 0), new Vector2(0, 32), new Vector2(0, 5));
            durBack = UIFactory.Image(dbRt, new Color(0, 0, 0, 0.6f));
            var dfRt = UIFactory.Rect("Fill", dbRt, Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            durFill = UIFactory.Image(dfRt, new Color(0.4f, 0.9f, 0.4f));
        }

        public void Set(ItemStack s, bool selected, bool marked = false)
        {
            bg.color = marked ? new Color(0.35f, 0.3f, 0.12f, 0.95f) : (selected ? new Color(0.3f, 0.32f, 0.36f, 0.95f) : new Color(0.1f, 0.11f, 0.13f, 0.78f));
            rt.localScale = selected ? Vector3.one * 1.08f : Vector3.one;
            var d = s?.Def;
            if (d == null)
            {
                icon.enabled = false; nameText.text = ""; countText.text = "";
                durBack.gameObject.SetActive(false);
                return;
            }
            icon.enabled = true;
            icon.color = d.iconColor;
            nameText.text = d.shortName;
            countText.text = s.count > 1 ? s.count.ToString() : "";
            bool showDur = d.IsWeapon && d.durability > 0;
            durBack.gameObject.SetActive(showDur);
            if (showDur)
            {
                float f = Mathf.Clamp01((float)s.durability / d.durability);
                var frt = durFill.rectTransform;
                frt.anchorMax = new Vector2(f, 1);
                durFill.color = Color.Lerp(new Color(0.9f, 0.3f, 0.2f), new Color(0.4f, 0.9f, 0.4f), f);
            }
        }

        public void SetSelectedOutline(bool on) => bg.color = on ? UIFactory.Accent : bg.color;
    }
}
