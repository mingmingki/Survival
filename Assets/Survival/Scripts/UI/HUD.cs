using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Survival
{
    /// <summary>On-screen info while playing: bars, clock, place name, crosshair, hotbar, messages.</summary>
    public class HUD : MonoBehaviour
    {
        class Bar { public RectTransform fill; public Text value; public Image fillImg; }

        Bar health, hunger, thirst;
        Text clock, region, prompt, status;
        Image crosshair, hitMarker, vignette;
        readonly SlotView[] hotbar = new SlotView[Inventory.HotbarSize];
        RectTransform toastRoot;
        readonly List<(Text text, float time)> toasts = new List<(Text, float)>();
        float regionTimer, hitTimer, hurtTimer;
        string lastRegion = "";
        Inventory inv;

        public static HUD Create(Transform parent, Transform fullScreenParent)
        {
            var root = UIFactory.Stretch("HUD", parent);
            var h = root.gameObject.AddComponent<HUD>();
            h.Build(root, fullScreenParent);
            return h;
        }

        void Build(RectTransform root, Transform full)
        {
            // red flash when hurt (covers the whole screen, behind everything)
            var vig = UIFactory.Stretch("HurtFlash", full);
            vig.SetAsFirstSibling();
            vignette = UIFactory.Image(vig, new Color(0.7f, 0f, 0f, 0f));

            // stats (top-left)
            var stats = UIFactory.At("Stats", root, new Vector2(0, 1), new Vector2(24, -20), new Vector2(430, 150));
            health = MakeBar(stats, 0, "체력", new Color(0.85f, 0.25f, 0.25f));
            hunger = MakeBar(stats, 1, "포만감", new Color(0.9f, 0.6f, 0.2f));
            thirst = MakeBar(stats, 2, "수분", new Color(0.3f, 0.6f, 0.95f));

            // clock + place name (top centre)
            var top = UIFactory.At("Clock", root, new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(440, 50));
            clock = UIFactory.Text(top, "", 34, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            var reg = UIFactory.At("Region", root, new Vector2(0.5f, 1), new Vector2(0, -78), new Vector2(900, 70));
            region = UIFactory.Text(reg, "", 46, UIFactory.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            var st = UIFactory.At("Status", root, new Vector2(0, 1), new Vector2(24, -172), new Vector2(500, 40));
            status = UIFactory.Text(st, "", 26, UIFactory.TextDim, TextAnchor.MiddleLeft);

            // crosshair (centre)
            var ch = UIFactory.At("Crosshair", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 14));
            crosshair = UIFactory.Image(ch, new Color(1, 1, 1, 0.85f), UIFactory.Ring);
            var hm = UIFactory.At("HitMarker", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44, 44));
            hitMarker = UIFactory.Image(hm, new Color(1, 1, 1, 0), UIFactory.Ring);
            var pr = UIFactory.At("Prompt", root, new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(800, 50));
            prompt = UIFactory.Text(pr, "", 32, UIFactory.TextMain);

            // hotbar (bottom centre)
            const float size = 100f, gap = 10f;
            float start = -(size + gap) * 4f;
            for (int i = 0; i < Inventory.HotbarSize; i++)
            {
                int idx = i;
                hotbar[i] = new SlotView(root, new Vector2(0.5f, 0), new Vector2(start + i * (size + gap), 70), size, i + 1, () => inv?.Select(idx));
            }

            // messages (above the hotbar)
            toastRoot = UIFactory.At("Toasts", root, new Vector2(0.5f, 0), new Vector2(0, 230), new Vector2(1100, 200));
        }

        Bar MakeBar(RectTransform parent, int row, string label, Color c)
        {
            float y = -row * 46f;
            var lab = UIFactory.Rect("Label", parent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y), new Vector2(100, 40));
            UIFactory.Text(lab, label, 26, UIFactory.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold);
            var back = UIFactory.Rect("Back", parent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(104, y - 8), new Vector2(260, 24));
            UIFactory.Image(back, new Color(0, 0, 0, 0.55f), UIFactory.Rounded);
            var fill = UIFactory.Rect("Fill", back, Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            var fimg = UIFactory.Image(fill, c, UIFactory.Rounded);
            var val = UIFactory.Rect("Value", parent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(372, y), new Vector2(60, 40));
            var t = UIFactory.Text(val, "100", 24, UIFactory.TextMain, TextAnchor.MiddleLeft);
            return new Bar { fill = fill, value = t, fillImg = fimg };
        }

        static void SetBar(Bar b, float v)
        {
            b.fill.anchorMax = new Vector2(Mathf.Clamp01(v / 100f), 1);
            b.value.text = Mathf.CeilToInt(v).ToString();
            b.fillImg.enabled = v > 0.5f;
        }

        public void Bind(Inventory inventory)
        {
            inv = inventory;
        }

        public void Toast(string msg)
        {
            if (toasts.Count >= 3)
            {
                Destroy(toasts[0].text.transform.parent.gameObject);
                toasts.RemoveAt(0);
            }
            var rt = UIFactory.Rect("Toast", toastRoot, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(1100, 52));
            UIFactory.Image(rt, new Color(0, 0, 0, 0.55f), UIFactory.Rounded);
            var t = UIFactory.Text(rt, msg, 30, UIFactory.TextMain);
            toasts.Add((t, Time.unscaledTime));
        }

        public void HitMarker(bool head)
        {
            hitTimer = 0.25f;
            hitMarker.color = head ? new Color(1f, 0.35f, 0.3f, 1f) : new Color(1, 1, 1, 0.9f);
        }

        public void Hurt(float amount) { hurtTimer = Mathf.Clamp(0.25f + amount / 40f, 0.3f, 0.8f); }

        public void ShowRegion(string name)
        {
            if (name == lastRegion) return;
            lastRegion = name;
            region.text = name;
            regionTimer = 3.5f;
        }

        public void Refresh(GameManager gm)
        {
            var s = gm.Stats;
            SetBar(health, s.health); SetBar(hunger, s.hunger); SetBar(thirst, s.thirst);
            health.fillImg.color = s.health < 25f && Mathf.Repeat(Time.time, 0.8f) < 0.4f ? new Color(1f, 0.5f, 0.5f) : new Color(0.85f, 0.25f, 0.25f);
            clock.text = gm.DayNight.ClockText;
            ShowRegion(gm.World.RegionName(gm.Player.transform.position));

            var target = gm.Interaction.Target;
            bool touch = InputRouter.Instance != null && InputRouter.Instance.TouchMode;
            prompt.text = target != null ? (touch ? target.Prompt : "[우클릭] " + target.Prompt) : "";
            crosshair.color = gm.Interaction.AimedZombie != null ? new Color(1f, 0.4f, 0.35f, 0.95f) : new Color(1, 1, 1, 0.85f);

            var flags = new List<string>();
            if (gm.Player.IsCrouching) flags.Add("숨는 중 (조용함)");
            if (gm.Player.IsSprinting) flags.Add("달리는 중 (시끄러움)");
            if (gm.Interaction.FlashlightOn) flags.Add("손전등 켬");
            if (s.hunger <= 0f) flags.Add("굶주림!");
            if (s.thirst <= 0f) flags.Add("탈수!");
            status.text = string.Join(" · ", flags);

            for (int i = 0; i < hotbar.Length; i++) hotbar[i].Set(inv.slots[i], i == inv.selected);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (regionTimer > 0f)
            {
                regionTimer -= dt;
                var c = region.color; c.a = Mathf.Clamp01(regionTimer); region.color = c;
            }
            if (hitTimer > 0f)
            {
                hitTimer -= dt;
                var c = hitMarker.color; c.a = Mathf.Clamp01(hitTimer * 4f); hitMarker.color = c;
            }
            if (hurtTimer > 0f) hurtTimer -= dt;
            vignette.color = new Color(0.7f, 0f, 0f, Mathf.Clamp01(hurtTimer) * 0.45f);

            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                float age = Time.unscaledTime - toasts[i].time;
                var t = toasts[i].text;
                var rt = (RectTransform)t.transform.parent;
                rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, new Vector2(0, (toasts.Count - 1 - i) * 60f), dt * 10f);
                if (age > 3.5f)
                {
                    float a = Mathf.Clamp01(1f - (age - 3.5f) * 2f);
                    t.color = new Color(t.color.r, t.color.g, t.color.b, a);
                    rt.GetComponent<Image>().color = new Color(0, 0, 0, 0.55f * a);
                    if (a <= 0f) { Destroy(rt.gameObject); toasts.RemoveAt(i); }
                }
            }
        }
    }
}
