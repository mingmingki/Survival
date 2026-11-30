using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Survival
{
    /// <summary>
    /// Phone / tablet controls in the style of mobile Minecraft: a joystick appears wherever
    /// the left thumb lands, dragging on the right side looks around, a quick tap hits or
    /// opens what the crosshair points at, and buttons handle the rest.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        InputRouter router;
        Button interactBtn, useBtn, crouchBtn, flashBtn;
        Image crouchImg, flashImg;

        public static TouchControls Create(Transform parent, InputRouter router)
        {
            var root = UIFactory.Stretch("TouchControls", parent);
            var tc = root.gameObject.AddComponent<TouchControls>();
            tc.router = router;

            // right side: look pad (behind everything else)
            var look = UIFactory.Rect("LookPad", root, new Vector2(0.36f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UIFactory.Image(look, new Color(0, 0, 0, 0), null, true);
            look.gameObject.AddComponent<LookPad>().router = router;

            // left side: floating joystick
            var joyArea = UIFactory.Rect("JoystickArea", root, new Vector2(0f, 0f), new Vector2(0.36f, 0.8f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UIFactory.Image(joyArea, new Color(0, 0, 0, 0), null, true);
            var joy = joyArea.gameObject.AddComponent<FloatingJoystick>();
            joy.router = router;
            joy.Build();

            // buttons, bottom-right cluster
            var br = new Vector2(1, 0);
            tc.Hold(root, "공격", br, new Vector2(-230, 280), 190, UIFactory.Danger);
            tc.Tap(root, "점프", br, new Vector2(-60, 200), 150, () => router.touchJump = true);
            tc.crouchBtn = tc.Tap(root, "숨기", br, new Vector2(-60, 370), 130, () => router.touchCrouch = true);
            tc.crouchImg = tc.crouchBtn.GetComponent<Image>();
            tc.interactBtn = tc.Tap(root, "열기", br, new Vector2(-450, 470), 150, () => router.touchInteract = true, UIFactory.Accent);
            tc.useBtn = tc.Tap(root, "먹기", br, new Vector2(-250, 500), 130, () => router.touchUse = true, new Color(0.3f, 0.65f, 0.4f, 0.9f));

            // top-right
            var tr = new Vector2(1, 1);
            tc.Tap(root, "II", tr, new Vector2(-60, -60), 100, () => router.touchPause = true);
            tc.Tap(root, "가방", tr, new Vector2(-180, -60), 110, () => router.touchInventory = true);
            tc.flashBtn = tc.Tap(root, "손전등", tr, new Vector2(-310, -60), 110, () => router.touchFlashlight = true);
            tc.flashImg = tc.flashBtn.GetComponent<Image>();
            tc.Tap(root, "버리기", tr, new Vector2(-440, -60), 100, () => router.touchDrop = true).GetComponentInChildren<Text>().fontSize = 26;
            return tc;
        }

        Button Tap(Transform parent, string label, Vector2 anchor, Vector2 pos, float size, UnityEngine.Events.UnityAction action, Color? c = null)
        {
            var rt = UIFactory.At("Btn_" + label, parent, anchor, pos, new Vector2(size, size));
            var img = UIFactory.Image(rt, c ?? new Color(1, 1, 1, 0.22f), UIFactory.Circle, true);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(action);
            UIFactory.Text(rt, label, Mathf.RoundToInt(size * 0.24f), UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            return b;
        }

        void Hold(Transform parent, string label, Vector2 anchor, Vector2 pos, float size, Color c)
        {
            var rt = UIFactory.At("Btn_" + label, parent, anchor, pos, new Vector2(size, size));
            var col = c; col.a = 0.55f;
            UIFactory.Image(rt, col, UIFactory.Circle, true);
            var h = rt.gameObject.AddComponent<HoldButton>();
            h.router = router;
            UIFactory.Text(rt, label, Mathf.RoundToInt(size * 0.22f), UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        /// <summary>Shows/hides the context buttons every frame.</summary>
        public void Refresh(PlayerInteraction inter, Inventory inv, PlayerController player)
        {
            var target = inter.Target;
            interactBtn.gameObject.SetActive(target != null);
            if (target != null) UIFactory.SetLabel(interactBtn, ShortVerb(target.Prompt));
            var d = inv.SelectedDef;
            bool usable = d != null && (d.IsConsumable || d.id == ItemDatabase.Flashlight);
            useBtn.gameObject.SetActive(usable);
            if (usable) UIFactory.SetLabel(useBtn, d.id == ItemDatabase.Flashlight ? "켜기" : d.UseVerb);
            crouchImg.color = player.CrouchToggled ? new Color(0.95f, 0.75f, 0.25f, 0.75f) : new Color(1, 1, 1, 0.22f);
            flashBtn.gameObject.SetActive(inter.HasFlashlight);
            flashImg.color = inter.FlashlightOn ? new Color(0.95f, 0.9f, 0.5f, 0.8f) : new Color(1, 1, 1, 0.22f);
        }

        static string ShortVerb(string prompt)
        {
            if (prompt.EndsWith("줍기")) return "줍기";
            if (prompt.EndsWith("뒤지기")) return "뒤지기";
            if (prompt.Contains("닫기")) return "닫기";
            if (prompt.Contains("열기")) return "열기";
            return "확인";
        }
    }

    public class LookPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public InputRouter router;
        int pointer = -100;
        float downTime;
        Vector2 downPos;

        public void OnPointerDown(PointerEventData e)
        {
            if (pointer != -100) return;
            pointer = e.pointerId;
            downTime = Time.unscaledTime;
            downPos = e.position;
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            router.touchLookPixels += e.delta;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            pointer = -100;
            if (Time.unscaledTime - downTime < 0.25f && (e.position - downPos).magnitude < Screen.height * 0.03f)
                router.touchPrimary = true;
        }
    }

    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public InputRouter router;
        bool held;
        public void OnPointerDown(PointerEventData e) { held = true; router.touchAttack = true; }
        public void OnPointerUp(PointerEventData e) { held = false; }
        public void OnPointerExit(PointerEventData e) { held = false; }
        void Update() { if (held) router.touchAttackHeld = true; }
        void OnDisable() { held = false; }
    }

    public class FloatingJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public InputRouter router;
        RectTransform area, baseRt, knob;
        Image baseImg, knobImg;
        int pointer = -100;
        const float Radius = 120f;
        Vector2 home = new Vector2(230, 300);

        public void Build()
        {
            area = (RectTransform)transform;
            baseRt = UIFactory.At("Base", area, Vector2.zero, home, new Vector2(Radius * 2, Radius * 2));
            baseImg = UIFactory.Image(baseRt, new Color(1, 1, 1, 0.12f), UIFactory.Circle);
            knob = UIFactory.At("Knob", baseRt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 110));
            knobImg = UIFactory.Image(knob, new Color(1, 1, 1, 0.35f), UIFactory.Circle);
            baseRt.pivot = new Vector2(0.5f, 0.5f);
            knob.pivot = new Vector2(0.5f, 0.5f);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (pointer != -100) return;
            pointer = e.pointerId;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out var local);
            // local is relative to the area's pivot (centre); convert to bottom-left based
            baseRt.anchoredPosition = local + area.rect.size * 0.5f;
            baseImg.color = new Color(1, 1, 1, 0.2f);
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(baseRt, e.position, e.pressEventCamera, out var local);
            var v = Vector2.ClampMagnitude(local, Radius);
            knob.anchoredPosition = v;
            router.touchMove = v / Radius;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            pointer = -100;
            knob.anchoredPosition = Vector2.zero;
            baseRt.anchoredPosition = home;
            baseImg.color = new Color(1, 1, 1, 0.12f);
            router.touchMove = Vector2.zero;
        }

        void OnDisable()
        {
            pointer = -100;
            if (router != null) router.touchMove = Vector2.zero;
        }
    }
}
