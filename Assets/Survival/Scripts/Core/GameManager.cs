using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Survival
{
    public enum GameState { Menu, Loading, Playing, Inventory, Paused, Dead }

    /// <summary>
    /// Runs the whole game. It is created automatically when any scene starts
    /// (see <see cref="GameBootstrap"/>), so no scene setup is needed.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Menu;
        public PlayerController Player { get; private set; }
        public PlayerStats Stats { get; private set; }
        public PlayerInteraction Interaction { get; private set; }
        public Inventory Inventory { get; private set; } = new Inventory();
        public WorldData World { get; private set; }
        public Transform WorldRoot { get; private set; }
        public DayNightCycle DayNight { get; private set; }
        public NavMeshManager NavMesh { get; private set; }
        public BuildingStreamer Streamer { get; private set; }
        public ZombieDirector Director { get; private set; }
        public HUD Hud { get; private set; }

        InputRouter input;
        Menus menus;
        InventoryScreen invScreen;
        TouchControls touch;
        HeldItemView held;
        Camera menuCamera;
        Light sceneSun;

        SaveData save;
        HashSet<string> looted = new HashSet<string>(), picked = new HashSet<string>(), brokenDoors = new HashSet<string>();
        float autosaveTimer;
        int kills;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;

            TakeOverScene();
            input = gameObject.AddComponent<InputRouter>();
            BuildUI();
            ShowMainMenu();
        }

        /// <summary>The template scene's camera and light are replaced by the game's own.</summary>
        void TakeOverScene()
        {
            foreach (var l in FindObjectsByTypeCompat<Light>())
                if (l.type == LightType.Directional && sceneSun == null) sceneSun = l;
            foreach (var c in FindObjectsByTypeCompat<Camera>())
                if (c.gameObject != gameObject) c.gameObject.SetActive(false);
            var camGo = new GameObject("MenuCamera");
            camGo.transform.SetParent(transform, false);
            menuCamera = camGo.AddComponent<Camera>();
            menuCamera.clearFlags = CameraClearFlags.SolidColor;
            menuCamera.backgroundColor = new Color(0.04f, 0.05f, 0.06f);
            menuCamera.cullingMask = 0;
            camGo.AddComponent<AudioListener>();
        }

        static T[] FindObjectsByTypeCompat<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return FindObjectsByType<T>(FindObjectsSortMode.None);
#else
            return FindObjectsOfType<T>();
#endif
        }

        void BuildUI()
        {
            if (FindObjectsByTypeCompat<EventSystem>().Length == 0)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                var module = es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
                module.AssignDefaultActions();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }
            var canvasGo = new GameObject("UI");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            var safe = UIFactory.Stretch("Safe", canvasGo.transform);
            safe.gameObject.AddComponent<SafeArea>();
            touch = TouchControls.Create(safe, input);
            Hud = HUD.Create(safe, canvasGo.transform);
            Hud.Bind(Inventory);
            invScreen = InventoryScreen.Create(safe);
            invScreen.Close = CloseInventory;
            menus = Menus.Create(safe);
            menus.OnContinue = ContinueGame;
            menus.OnNewGame = NewGame;
            menus.OnResume = Resume;
            menus.OnSave = () => { SaveNow(); Hud.Toast("저장했어요"); Resume(); };
            menus.OnQuitToMenu = QuitToMenu;
            touch.gameObject.SetActive(false);
            Hud.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ flow
        void ShowMainMenu()
        {
            State = GameState.Menu;
            SetCursor(false);
            menuCamera.gameObject.SetActive(true);
            menus.ShowMain(SaveSystem.Read());
        }

        void NewGame()
        {
            SaveSystem.Delete();
            var s = new SaveData();
            s.slots.Add(new SlotData { index = 0, item = "water", count = 1 });
            s.slots.Add(new SlotData { index = 1, item = "bread", count = 1 });
            s.slots.Add(new SlotData { index = 2, item = "bandage", count = 1 });
            StartCoroutine(LoadGame(s, true));
        }

        void ContinueGame()
        {
            var s = SaveSystem.Read();
            if (s == null) { NewGame(); return; }
            StartCoroutine(LoadGame(s, false));
        }

        IEnumerator LoadGame(SaveData data, bool fresh)
        {
            State = GameState.Loading;
            Time.timeScale = 1f;
            UnloadWorld();
            menus.ShowLoading(0f, "김포를 불러오는 중");
            yield return null;

            save = data;
            looted = new HashSet<string>(data.looted);
            picked = new HashSet<string>(data.picked);
            brokenDoors = new HashSet<string>(data.brokenDoors);
            kills = data.kills;

            WorldRoot = new GameObject("World").transform;
            Streamer = WorldRoot.gameObject.AddComponent<BuildingStreamer>();
            var gen = new CityGenerator();
            var routine = gen.Generate(WorldRoot, Streamer, (p, msg) => menus.ShowLoading(p * 0.85f, msg));
            while (true)
            {
                bool more;
                try { more = routine.MoveNext(); }
                catch (System.Exception e)
                {
                    Debug.LogError("[Survival] 도시 생성 실패: " + e);
                    more = false;
                }
                if (!more) break;
                yield return routine.Current;
            }
            World = gen.Data;

            DayNight = WorldRoot.gameObject.AddComponent<DayNightCycle>();
            DayNight.day = Mathf.Max(1, data.day);
            DayNight.hour = data.hour;
            DayNight.Init(sceneSun);
            DayNight.NightChanged = night => Hud.Toast(night ? "밤이 됐어요. 좀비가 많아지고 빨라져요!" : $"{DayNight.day}일차 아침이 밝았어요.");

            Vector3 spawn = fresh || data.playerPos == Vector3.zero ? World.playerSpawn : data.playerPos;
            float yaw = fresh ? World.playerSpawnYaw : data.playerYaw;
            menus.ShowLoading(0.88f, "주변 건물 안을 채우는 중");
            yield return null;
            Streamer.LoadAllNear(spawn);

            Player = PlayerController.Create(spawn + Vector3.up * 0.1f, yaw, fresh ? 0f : data.playerPitch);
            Player.transform.SetParent(WorldRoot, true);
            Streamer.SetTarget(Player.transform);
            held = HeldItemView.Create(Player.cam);
            Stats = new PlayerStats { health = data.health, hunger = data.hunger, thirst = data.thirst };
            Stats.Damaged = amount => Hud.Hurt(amount);
            Stats.Died = OnDied;
            Inventory.FromSave(data.slots, data.selectedSlot);
            Interaction = new PlayerInteraction(Player, Inventory, Stats, held) { FlashlightOn = data.flashlightOn };

            menus.ShowLoading(0.93f, "좀비가 다닐 길을 계산하는 중");
            yield return null;
            NavMesh = WorldRoot.gameObject.AddComponent<NavMeshManager>();
            NavMesh.Init(Player.transform);
            NavMesh.BuildNow();
            Streamer.Changed = NavMesh.MarkDirty;

            Director = WorldRoot.gameObject.AddComponent<ZombieDirector>();
            Director.Init(WorldRoot);

            menuCamera.gameObject.SetActive(false);
            menus.HideMenus();
            Hud.gameObject.SetActive(true);
            autosaveTimer = GameConfig.AutosaveSeconds;
            State = GameState.Playing;
            if (fresh)
            {
                Hud.Toast("김포대로 한복판에서 눈을 떴어요. 물자를 찾아 살아남으세요.");
                Hud.Toast("건물 안 냉장고·진열대·사물함을 뒤져 보세요.");
                SaveNow();
            }
            else Hud.Toast("이어서 시작해요.");
        }

        void UnloadWorld()
        {
            if (Director != null) Director.Clear();
            NoiseSystem.Clear();
            if (WorldRoot != null) Destroy(WorldRoot.gameObject);
            WorldRoot = null; Player = null; Director = null; NavMesh = null; Streamer = null; DayNight = null; World = null;
            Interaction = null; held = null;
            Hud.gameObject.SetActive(false);
            touch.gameObject.SetActive(false);
            invScreen.gameObject.SetActive(false);
        }

        void Update()
        {
            bool playing = State == GameState.Playing;
            bool lookActive = playing;
            input.Gather(lookActive);
            touch.gameObject.SetActive((playing || State == GameState.Inventory) && input.TouchMode && Player != null);

            switch (State)
            {
                case GameState.Playing:
                    SetCursor(!input.TouchMode);
                    float dt = Time.deltaTime;
                    Player.Tick(input, Stats, dt);
                    Interaction.Tick(input, dt);
                    held.Show(Inventory.SelectedDef);
                    Stats.Tick(dt, Player.IsSprinting);
                    save.playSeconds += dt;
                    if (touch.gameObject.activeSelf) touch.Refresh(Interaction, Inventory, Player);
                    Hud.Refresh(this);
                    if (input.Inventory) OpenInventory();
                    else if (input.Pause) Pause();
                    autosaveTimer -= dt;
                    if (autosaveTimer <= 0f) { autosaveTimer = GameConfig.AutosaveSeconds; SaveNow(); }
                    break;
                case GameState.Inventory:
                    SetCursor(false);
                    Stats.Tick(Time.deltaTime, false);
                    Hud.Refresh(this);
                    invScreen.Refresh();
                    if (input.Inventory || input.Pause) CloseInventory();
                    break;
                case GameState.Paused:
                    SetCursor(false);
                    if (input.Pause) Resume();
                    break;
            }
        }

        void OpenInventory()
        {
            State = GameState.Inventory;
            invScreen.Open(Inventory, Interaction);
        }

        void CloseInventory()
        {
            invScreen.gameObject.SetActive(false);
            if (State == GameState.Inventory) State = GameState.Playing;
        }

        void Pause()
        {
            State = GameState.Paused;
            Time.timeScale = 0f;
            menus.ShowPause($"{DayNight.day}일차 · 좀비 {kills}마리 처치 · 생존 {Mathf.FloorToInt(save.playSeconds / 60f)}분");
        }

        void Resume()
        {
            Time.timeScale = 1f;
            menus.HideMenus();
            if (State == GameState.Paused) State = GameState.Playing;
        }

        void QuitToMenu()
        {
            Time.timeScale = 1f;
            if (State != GameState.Dead && Player != null) SaveNow();
            UnloadWorld();
            ShowMainMenu();
        }

        void OnDied()
        {
            if (State == GameState.Dead) return;
            State = GameState.Dead;
            invScreen.gameObject.SetActive(false);
            Hud.gameObject.SetActive(false);
            touch.gameObject.SetActive(false);
            SetCursor(false);
            string cause = string.IsNullOrEmpty(Stats.lastDamageCause) ? "" : $"원인: {Stats.lastDamageCause} · ";
            menus.ShowDeath($"{cause}{DayNight.day}일차까지 생존 · 좀비 {kills}마리 처치", SaveSystem.Exists);
        }

        void SetCursor(bool locked)
        {
            if (Application.isMobilePlatform) return;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        // ------------------------------------------------------------------ saving
        public void SaveNow()
        {
            if (Player == null || save == null || State == GameState.Dead) return;
            save.day = DayNight.day;
            save.hour = DayNight.hour;
            save.playerPos = Player.transform.position;
            save.playerYaw = Player.Yaw;
            save.playerPitch = Player.Pitch;
            save.health = Stats.health;
            save.hunger = Stats.hunger;
            save.thirst = Stats.thirst;
            save.flashlightOn = Interaction.FlashlightOn;
            save.slots = Inventory.ToSave();
            save.selectedSlot = Inventory.selected;
            save.looted = new List<string>(looted);
            save.picked = new List<string>(picked);
            save.brokenDoors = new List<string>(brokenDoors);
            save.kills = kills;
            SaveSystem.Write(save);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && (State == GameState.Playing || State == GameState.Inventory || State == GameState.Paused)) SaveNow();
        }

        void OnApplicationQuit()
        {
            if (State == GameState.Playing || State == GameState.Inventory || State == GameState.Paused) SaveNow();
        }

        public bool IsLooted(string id) => looted.Contains(id);
        public void MarkLooted(string id) => looted.Add(id);
        public bool IsPicked(string id) => picked.Contains(id);
        public void MarkPicked(string id) => picked.Add(id);
        public bool IsDoorBroken(string id) => brokenDoors.Contains(id);
        public void MarkDoorBroken(string id) => brokenDoors.Add(id);
        public void AddKill() => kills++;

        /// <summary>Puts items in the bag; whatever does not fit is dropped on the ground.</summary>
        public void GiveItems(string id, int count, int durability, Vector3 dropAt)
        {
            int left = Inventory.Add(id, count, durability);
            if (left > 0)
            {
                ItemPickup.Create(WorldRoot, dropAt, false, id, left, durability, null);
                Hud?.Toast("가방이 가득 차서 바닥에 놓았어요");
            }
        }
    }

    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindAnyObjectByType<GameManager>() != null) return;
            new GameObject("SurvivalGame").AddComponent<GameManager>();
        }
    }
}
