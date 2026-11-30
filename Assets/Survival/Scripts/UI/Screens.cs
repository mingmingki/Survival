using System;
using UnityEngine;
using UnityEngine.UI;

namespace Survival
{
    /// <summary>The bag: 27 backpack slots + the 9-slot hotbar. Tap one slot, then another, to swap.</summary>
    public class InventoryScreen : MonoBehaviour
    {
        readonly SlotView[] slots = new SlotView[Inventory.Size];
        Inventory inv;
        PlayerInteraction inter;
        int picked = -1;
        Text info;
        Button useBtn, dropBtn;
        public Action Close;

        public static InventoryScreen Create(Transform parent)
        {
            var root = UIFactory.Stretch("Inventory", parent);
            var s = root.gameObject.AddComponent<InventoryScreen>();
            s.Build(root);
            root.gameObject.SetActive(false);
            return s;
        }

        void Build(RectTransform root)
        {
            UIFactory.Image(root, new Color(0, 0, 0, 0.6f), null, true);
            var panel = UIFactory.At("Panel", root, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(1080, 820));
            UIFactory.Image(panel, UIFactory.Panel, UIFactory.Rounded, true);
            var title = UIFactory.Rect("Title", panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -20), new Vector2(400, 60));
            UIFactory.Text(title, "가방", 44, UIFactory.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Button(panel, "닫기", new Vector2(1, 1), new Vector2(-30, -25), new Vector2(150, 70), () => Close?.Invoke());

            const float size = 100f, gap = 10f;
            float x0 = -(size + gap) * 4f;
            for (int i = 0; i < Inventory.Size; i++)
            {
                int idx = i;
                int col;
                float top;
                if (i < Inventory.HotbarSize) { col = i; top = -495f; }
                else { int row = (i - 9) / 9; col = (i - 9) % 9; top = -110f - row * (size + gap); }
                slots[i] = new SlotView(panel, new Vector2(0.5f, 1), new Vector2(x0 + col * (size + gap), top), size, i < 9 ? i + 1 : 0, () => OnSlot(idx));
            }
            var hb = UIFactory.Rect("HotbarLabel", panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -445), new Vector2(600, 40));
            UIFactory.Text(hb, "단축칸 (화면 아래에 보이는 칸)", 24, UIFactory.TextDim, TextAnchor.MiddleLeft);

            var infoRt = UIFactory.Rect("Info", panel, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(-180, 30), new Vector2(-400, 110));
            info = UIFactory.Text(infoRt, "", 28, UIFactory.TextMain, TextAnchor.MiddleLeft);
            useBtn = UIFactory.Button(panel, "사용", new Vector2(1, 0), new Vector2(-200, 40), new Vector2(150, 80), OnUse, new Color(0.25f, 0.55f, 0.35f, 1f));
            dropBtn = UIFactory.Button(panel, "버리기", new Vector2(1, 0), new Vector2(-30, 40), new Vector2(150, 80), OnDrop, new Color(0.5f, 0.22f, 0.2f, 1f));
        }

        public void Open(Inventory inventory, PlayerInteraction interaction)
        {
            inv = inventory; inter = interaction;
            picked = -1;
            gameObject.SetActive(true);
            Refresh();
        }

        void OnSlot(int i)
        {
            if (picked < 0)
            {
                if (inv.slots[i] != null) picked = i;
            }
            else if (picked == i) picked = -1;
            else
            {
                inv.SwapOrMerge(picked, i);
                picked = -1;
            }
            Refresh();
        }

        void OnUse()
        {
            if (picked < 0 || inv.slots[picked] == null) return;
            if (picked >= Inventory.HotbarSize)
            {
                // move it to the hotbar first so the player can use it
                int free = -1;
                for (int k = 0; k < Inventory.HotbarSize; k++) if (inv.slots[k] == null) { free = k; break; }
                inv.SwapOrMerge(picked, free >= 0 ? free : inv.selected);
                picked = free >= 0 ? free : inv.selected;
            }
            inv.Select(picked);
            inter.UseSelected();
            if (inv.slots[picked] == null) picked = -1;
            Refresh();
        }

        void OnDrop()
        {
            if (picked < 0 || inv.slots[picked] == null) return;
            int prev = inv.selected;
            if (picked < Inventory.HotbarSize)
            {
                inv.selected = picked;
                inter.DropSelected();
                inv.selected = prev;
            }
            else
            {
                var s = inv.slots[picked];
                var gm = GameManager.Instance;
                var pos = gm.Player.transform.position + gm.Player.transform.forward + Vector3.up * 0.2f;
                ItemPickup.Create(gm.WorldRoot, pos, false, s.id, 1, s.durability, null);
                inv.RemoveFromSlot(picked, 1);
            }
            if (inv.slots[picked] == null) picked = -1;
            Refresh();
        }

        public void Refresh()
        {
            if (inv == null) return;
            for (int i = 0; i < slots.Length; i++) slots[i].Set(inv.slots[i], i == inv.selected && picked < 0, i == picked);
            var d = picked >= 0 ? inv.slots[picked]?.Def : null;
            if (d == null) info.text = "칸을 눌러 고른 다음, 다른 칸을 누르면 자리가 바뀌어요.";
            else
            {
                var s = inv.slots[picked];
                string dur = d.IsWeapon && d.durability > 0 ? $" · 내구도 {s.durability}/{d.durability}" : "";
                info.text = $"{d.name}  ×{s.count}\n{d.description}{dur}";
            }
            useBtn.gameObject.SetActive(d != null && (d.IsConsumable || d.id == ItemDatabase.Flashlight));
            if (d != null) UIFactory.SetLabel(useBtn, d.id == ItemDatabase.Flashlight ? "켜기/끄기" : d.UseVerb);
            dropBtn.gameObject.SetActive(d != null);
        }
    }

    /// <summary>Title screen, loading screen, pause menu and death screen.</summary>
    public class Menus : MonoBehaviour
    {
        RectTransform main, loading, pause, death, help;
        Text loadingText, continueInfo, deathText, pauseStats, sensText, touchText, newGameHint;
        RectTransform loadingFill;
        Button continueBtn, deathContinueBtn;
        bool confirmNew;

        public Action OnContinue, OnNewGame, OnResume, OnSave, OnQuitToMenu;

        public static Menus Create(Transform parent)
        {
            var go = UIFactory.Stretch("Menus", parent);
            var m = go.gameObject.AddComponent<Menus>();
            m.Build(go);
            return m;
        }

        void Build(RectTransform root)
        {
            // ---------- title
            main = UIFactory.Stretch("Main", root);
            UIFactory.Image(main, new Color(0.04f, 0.05f, 0.06f, 1f), null, true);
            var stripe = UIFactory.Rect("Stripe", main, new Vector2(0, 0), new Vector2(1, 0.45f), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
            UIFactory.Image(stripe, new Color(0.25f, 0.08f, 0.06f, 0.35f));
            var title = UIFactory.At("Title", main, new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(1200, 170));
            UIFactory.Text(title, "서바이벌", 140, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            var sub = UIFactory.At("Sub", main, new Vector2(0.5f, 1), new Vector2(0, -280), new Vector2(1200, 60));
            UIFactory.Text(sub, "좀비가 점령한 김포에서 살아남아라", 40, UIFactory.Accent);

            continueBtn = UIFactory.Button(main, "이어하기", new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(520, 100), () => OnContinue?.Invoke(), new Color(0.22f, 0.45f, 0.3f, 1f), 42);
            var ci = UIFactory.At("ContinueInfo", main, new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(800, 40));
            continueInfo = UIFactory.Text(ci, "", 26, UIFactory.TextDim);
            UIFactory.Button(main, "새 게임", new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(520, 100), NewGamePressed, null, 42);
            var nh = UIFactory.At("NewHint", main, new Vector2(0.5f, 0.5f), new Vector2(0, -190), new Vector2(1000, 40));
            newGameHint = UIFactory.Text(nh, "", 26, UIFactory.Danger);
            UIFactory.Button(main, "조작법", new Vector2(0.5f, 0.5f), new Vector2(0, -270), new Vector2(520, 90), () => help.gameObject.SetActive(true), null, 36);
            var ver = UIFactory.At("Ver", main, new Vector2(1, 0), new Vector2(-20, 20), new Vector2(700, 40));
            UIFactory.Text(ver, "v0.1 · 그래픽은 임시(도형)입니다", 22, UIFactory.TextDim, TextAnchor.LowerRight);

            help = UIFactory.Stretch("Help", main);
            UIFactory.Image(help, new Color(0, 0, 0, 0.92f), null, true);
            var ht = UIFactory.At("HelpText", help, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1500, 800));
            UIFactory.Text(ht,
                "<b>휴대폰 / 태블릿</b>\n" +
                "왼쪽 아무 곳에 엄지를 대면 조이스틱 · 끝까지 밀면 달리기\n" +
                "오른쪽을 끌면 둘러보기 · 짧게 톡 치면 때리기 / 열기 / 줍기\n" +
                "공격 · 점프 · 숨기(웅크리기) · 열기 · 먹기 버튼, 위쪽에 가방 · 손전등 · 일시정지\n\n" +
                "<b>컴퓨터 (테스트용)</b>\n" +
                "WASD 이동 · 마우스 둘러보기 · Space 점프 · Shift 숨기 · Ctrl 달리기\n" +
                "왼쪽 클릭 공격 · 오른쪽 클릭 열기/줍기/먹기 · 1~9, 휠 단축칸\n" +
                "E 가방 · Q 버리기 · F 손전등 · Esc 일시정지 · T 터치 화면 시험\n\n" +
                "<b>살아남는 법</b>\n" +
                "건물 안 모든 층에 들어갈 수 있어요. 문을 닫고 숨으면 좀비가 못 봐요.\n" +
                "뛰면 소리가 나서 좀비가 몰려와요. 숨기(웅크리기)는 조용해요.\n" +
                "밤에는 좀비가 많아지고 빨라져요. 냉장고, 진열대, 사물함을 뒤져 물자를 모으세요.",
                30, UIFactory.TextMain).supportRichText = true;
            UIFactory.Button(help, "닫기", new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(300, 90), () => help.gameObject.SetActive(false));
            help.gameObject.SetActive(false);

            // ---------- loading
            loading = UIFactory.Stretch("Loading", root);
            UIFactory.Image(loading, new Color(0.04f, 0.05f, 0.06f, 1f), null, true);
            var lt = UIFactory.At("LoadingText", loading, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1200, 60));
            loadingText = UIFactory.Text(lt, "김포를 불러오는 중...", 40, UIFactory.TextMain);
            var bar = UIFactory.At("Bar", loading, new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(900, 26));
            UIFactory.Image(bar, new Color(1, 1, 1, 0.12f), UIFactory.Rounded);
            loadingFill = UIFactory.Rect("Fill", bar, Vector2.zero, new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            UIFactory.Image(loadingFill, UIFactory.Accent, UIFactory.Rounded);
            var tip = UIFactory.At("Tip", loading, new Vector2(0.5f, 0), new Vector2(0, 80), new Vector2(1400, 50));
            UIFactory.Text(tip, "팁: 웅크리고 걸으면 좀비에게 잘 안 들켜요.", 28, UIFactory.TextDim);
            loading.gameObject.SetActive(false);

            // ---------- pause
            pause = UIFactory.Stretch("Pause", root);
            UIFactory.Image(pause, new Color(0, 0, 0, 0.7f), null, true);
            var pt = UIFactory.At("Title", pause, new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(800, 90));
            UIFactory.Text(pt, "일시정지", 70, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            var ps = UIFactory.At("Stats", pause, new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(1000, 50));
            pauseStats = UIFactory.Text(ps, "", 30, UIFactory.TextDim);
            UIFactory.Button(pause, "계속하기", new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(520, 95), () => OnResume?.Invoke(), new Color(0.22f, 0.45f, 0.3f, 1f), 40);
            UIFactory.Button(pause, "저장하기", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(520, 95), () => OnSave?.Invoke(), null, 40);
            UIFactory.Button(pause, "-", new Vector2(0.5f, 0.5f), new Vector2(-210, -70), new Vector2(100, 90), () => ChangeSens(-0.1f), null, 50);
            UIFactory.Button(pause, "+", new Vector2(0.5f, 0.5f), new Vector2(210, -70), new Vector2(100, 90), () => ChangeSens(0.1f), null, 50);
            var sl = UIFactory.At("Sens", pause, new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(300, 90));
            sensText = UIFactory.Text(sl, "", 32, UIFactory.TextMain);
            var touchBtn = UIFactory.Button(pause, "터치 조작", new Vector2(0.5f, 0.5f), new Vector2(0, -180), new Vector2(520, 90), ToggleTouch, null, 34);
            touchText = touchBtn.GetComponentInChildren<Text>();
            UIFactory.Button(pause, "저장하고 메인 메뉴로", new Vector2(0.5f, 0.5f), new Vector2(0, -290), new Vector2(520, 95), () => OnQuitToMenu?.Invoke(), new Color(0.45f, 0.2f, 0.18f, 1f), 36);
            pause.gameObject.SetActive(false);

            // ---------- death
            death = UIFactory.Stretch("Death", root);
            UIFactory.Image(death, new Color(0.25f, 0f, 0f, 0.8f), null, true);
            var dt = UIFactory.At("Title", death, new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(1200, 140));
            UIFactory.Text(dt, "사망했습니다", 110, UIFactory.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            var dd = UIFactory.At("Detail", death, new Vector2(0.5f, 0.5f), new Vector2(0, 100), new Vector2(1200, 60));
            deathText = UIFactory.Text(dd, "", 34, UIFactory.TextMain);
            deathContinueBtn = UIFactory.Button(death, "마지막 저장에서 이어하기", new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(620, 95), () => OnContinue?.Invoke(), new Color(0.22f, 0.45f, 0.3f, 1f), 36);
            UIFactory.Button(death, "새 게임", new Vector2(0.5f, 0.5f), new Vector2(0, -140), new Vector2(620, 95), () => OnNewGame?.Invoke(), null, 36);
            UIFactory.Button(death, "메인 메뉴", new Vector2(0.5f, 0.5f), new Vector2(0, -250), new Vector2(620, 95), () => OnQuitToMenu?.Invoke(), null, 36);
            death.gameObject.SetActive(false);
        }

        void NewGamePressed()
        {
            if (SaveSystem.Exists && !confirmNew)
            {
                confirmNew = true;
                newGameHint.text = "저장된 게임이 지워져요. 새로 시작하려면 한 번 더 누르세요.";
                return;
            }
            confirmNew = false;
            newGameHint.text = "";
            OnNewGame?.Invoke();
        }

        void ChangeSens(float d)
        {
            var r = InputRouter.Instance;
            r.SetSensitivity(r.LookSensitivity + d);
            RefreshPause();
        }

        void ToggleTouch()
        {
            var r = InputRouter.Instance;
            r.SetTouchMode(!r.TouchMode);
            RefreshPause();
        }

        void HideAll()
        {
            main.gameObject.SetActive(false); loading.gameObject.SetActive(false);
            pause.gameObject.SetActive(false); death.gameObject.SetActive(false);
        }

        public void ShowMain(SaveData save)
        {
            HideAll();
            confirmNew = false;
            newGameHint.text = "";
            main.gameObject.SetActive(true);
            help.gameObject.SetActive(false);
            continueBtn.gameObject.SetActive(save != null);
            continueInfo.text = save != null ? $"{save.day}일차 · 마지막 저장 {save.savedAt}" : "";
        }

        public void ShowLoading(float progress, string status)
        {
            HideAll();
            loading.gameObject.SetActive(true);
            loadingFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1);
            loadingText.text = status + "...";
        }

        public void ShowPause(string stats)
        {
            HideAll();
            pause.gameObject.SetActive(true);
            pauseStats.text = stats;
            RefreshPause();
        }

        void RefreshPause()
        {
            var r = InputRouter.Instance;
            sensText.text = $"시점 감도 {r.LookSensitivity:0.0}";
            touchText.text = r.TouchMode ? "터치 조작: 켜짐" : "터치 조작: 꺼짐";
        }

        public void ShowDeath(string detail, bool canContinue)
        {
            HideAll();
            death.gameObject.SetActive(true);
            deathText.text = detail;
            deathContinueBtn.gameObject.SetActive(canContinue);
        }

        public void HideMenus() => HideAll();
    }
}
