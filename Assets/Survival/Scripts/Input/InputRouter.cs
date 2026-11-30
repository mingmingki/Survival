using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Survival
{
    /// <summary>
    /// One place that turns keyboard/mouse (for testing on a computer) and the on-screen
    /// touch controls (phone / tablet) into the same game actions.
    /// Keys follow Minecraft: WASD, Space jump, Shift sneak, Ctrl sprint, E bag, Q drop,
    /// 1-9 / mouse wheel hotbar, left click hit, right click use/open.
    /// </summary>
    public class InputRouter : MonoBehaviour
    {
        public static InputRouter Instance { get; private set; }

        // continuous
        public Vector2 Move;         // x = right, y = forward (-1..1)
        public Vector2 Look;         // degrees this frame
        public bool Sprint;
        public bool AttackHeld;
        // one-frame presses
        public bool Jump, ToggleCrouch, CrouchHeld, Attack, Interact, Use, Primary, Inventory, Pause, Drop, Flashlight;
        public int HotbarSelect = -1;
        public int HotbarScroll;

        public bool TouchMode { get; private set; }
        public float LookSensitivity = 1f;

        // written by TouchControls every frame
        [System.NonSerialized] public Vector2 touchMove;
        [System.NonSerialized] public Vector2 touchLookPixels;
        [System.NonSerialized] public bool touchJump, touchCrouch, touchAttackHeld, touchAttack, touchInteract, touchUse, touchPrimary, touchInventory, touchPause, touchFlashlight, touchDrop;
        [System.NonSerialized] public bool touchSprint;

        void Awake()
        {
            Instance = this;
            TouchMode = Application.isMobilePlatform;
            LookSensitivity = PlayerPrefs.GetFloat("survival.sensitivity", 1f);
        }

        public void SetTouchMode(bool on) { TouchMode = on; }

        public void SetSensitivity(float v)
        {
            LookSensitivity = Mathf.Clamp(v, 0.2f, 3f);
            PlayerPrefs.SetFloat("survival.sensitivity", LookSensitivity);
        }

        /// <summary>Called by GameManager once per frame before the player reads input.</summary>
        public void Gather(bool lookActive)
        {
            Move = Vector2.zero; Look = Vector2.zero;
            Sprint = false; AttackHeld = false; CrouchHeld = false;
            Jump = ToggleCrouch = Attack = Interact = Use = Primary = Inventory = Pause = Drop = Flashlight = false;
            HotbarSelect = -1; HotbarScroll = 0;

            // touch
            Move += touchMove;
            float pxToDeg = 180f / Mathf.Max(400f, Screen.height) * 1.1f;
            Look += touchLookPixels * pxToDeg * LookSensitivity;
            Jump |= touchJump; ToggleCrouch |= touchCrouch; AttackHeld |= touchAttackHeld; Attack |= touchAttack;
            Interact |= touchInteract; Use |= touchUse; Primary |= touchPrimary; Inventory |= touchInventory;
            Pause |= touchPause; Flashlight |= touchFlashlight; Drop |= touchDrop;
            Sprint |= touchSprint || touchMove.y > 0.92f;
            touchLookPixels = Vector2.zero;
            touchJump = touchCrouch = touchAttack = touchAttackHeld = touchInteract = touchUse = touchPrimary = touchInventory = touchPause = touchFlashlight = touchDrop = false;

            ReadDesktop(lookActive);
            if (Move.sqrMagnitude > 1f) Move.Normalize();
        }

#if ENABLE_INPUT_SYSTEM
        void ReadDesktop(bool lookActive)
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                Vector2 m = Vector2.zero;
                if (kb[Key.W].isPressed || kb[Key.UpArrow].isPressed) m.y += 1;
                if (kb[Key.S].isPressed || kb[Key.DownArrow].isPressed) m.y -= 1;
                if (kb[Key.D].isPressed || kb[Key.RightArrow].isPressed) m.x += 1;
                if (kb[Key.A].isPressed || kb[Key.LeftArrow].isPressed) m.x -= 1;
                Move += m;
                Jump |= kb[Key.Space].wasPressedThisFrame;
                CrouchHeld |= kb[Key.LeftShift].isPressed;
                Sprint |= kb[Key.LeftCtrl].isPressed && m.y > 0;
                Inventory |= kb[Key.E].wasPressedThisFrame || kb[Key.Tab].wasPressedThisFrame;
                Pause |= kb[Key.Escape].wasPressedThisFrame;
                Drop |= kb[Key.Q].wasPressedThisFrame;
                Flashlight |= kb[Key.F].wasPressedThisFrame;
                if (kb[Key.T].wasPressedThisFrame) TouchMode = !TouchMode;
                Key[] digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
                for (int i = 0; i < digits.Length; i++) if (kb[digits[i]].wasPressedThisFrame) HotbarSelect = i;
            }
            var mouse = Mouse.current;
            if (mouse != null && lookActive && !TouchMode)
            {
                Look += mouse.delta.ReadValue() * 0.09f * LookSensitivity;
                AttackHeld |= mouse.leftButton.isPressed;
                Attack |= mouse.leftButton.wasPressedThisFrame;
                Use |= mouse.rightButton.wasPressedThisFrame;
                float s = mouse.scroll.ReadValue().y;
                if (s > 0.1f) HotbarScroll = -1; else if (s < -0.1f) HotbarScroll = 1;
            }
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        void ReadDesktop(bool lookActive)
        {
            Vector2 m = Vector2.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) m.y += 1;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) m.y -= 1;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) m.x += 1;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) m.x -= 1;
            Move += m;
            Jump |= Input.GetKeyDown(KeyCode.Space);
            CrouchHeld |= Input.GetKey(KeyCode.LeftShift);
            Sprint |= Input.GetKey(KeyCode.LeftControl) && m.y > 0;
            Inventory |= Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Tab);
            Pause |= Input.GetKeyDown(KeyCode.Escape);
            Drop |= Input.GetKeyDown(KeyCode.Q);
            Flashlight |= Input.GetKeyDown(KeyCode.F);
            if (Input.GetKeyDown(KeyCode.T)) TouchMode = !TouchMode;
            for (int i = 0; i < 9; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) HotbarSelect = i;
            if (lookActive && !TouchMode && !Application.isMobilePlatform)
            {
                Look += new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 2f * LookSensitivity;
                AttackHeld |= Input.GetMouseButton(0);
                Attack |= Input.GetMouseButtonDown(0);
                Use |= Input.GetMouseButtonDown(1);
                float s = Input.mouseScrollDelta.y;
                if (s > 0.1f) HotbarScroll = -1; else if (s < -0.1f) HotbarScroll = 1;
            }
        }
#else
        void ReadDesktop(bool lookActive) { }
#endif
    }
}
