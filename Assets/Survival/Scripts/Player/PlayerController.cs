using UnityEngine;

namespace Survival
{
    /// <summary>First-person movement: walk, sprint, sneak (crouch), jump, fall damage, footstep noise.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Camera cam;
        public Transform camPivot;
        CharacterController cc;
        float pitch, yaw;
        float vy;
        bool crouching;
        bool crouchToggle;
        float eye = GameConfig.EyeStand;
        float stepDistance;
        float bob;
        bool wasGrounded = true;
        float airPeakY;
        Vector3 lastSafe;
        float safeTimer;

        public bool IsCrouching => crouching;
        public bool CrouchToggled => crouchToggle;
        public bool IsSprinting { get; private set; }
        public bool IsMoving { get; private set; }
        public float Yaw => yaw;
        public float Pitch => pitch;
        public Vector3 EyePosition => camPivot.position;

        public static PlayerController Create(Vector3 pos, float yaw, float pitch)
        {
            var go = new GameObject("Player");
            go.layer = Layers.Player;
            go.transform.position = pos;
            var cc = go.AddComponent<CharacterController>();
            cc.height = GameConfig.StandHeight;
            cc.radius = 0.3f;
            cc.center = new Vector3(0, GameConfig.StandHeight * 0.5f, 0);
            cc.stepOffset = 0.42f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.04f;
            var p = go.AddComponent<PlayerController>();
            p.cc = cc;

            var pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(go.transform, false);
            pivot.transform.localPosition = new Vector3(0, GameConfig.EyeStand, 0);
            p.camPivot = pivot.transform;

            var camGo = new GameObject("PlayerCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pivot.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 260f;
            cam.fieldOfView = 70f;
            camGo.AddComponent<AudioListener>();
            p.cam = cam;
            // cull small props early to keep phones fast
            p.yaw = yaw;
            p.pitch = pitch;
            p.ApplyLook();
            p.lastSafe = pos;
            return p;
        }

        public void Teleport(Vector3 pos)
        {
            cc.enabled = false;
            transform.position = pos;
            cc.enabled = true;
            vy = 0;
            airPeakY = pos.y;
        }

        void ApplyLook()
        {
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            camPivot.localRotation = Quaternion.Euler(pitch, 0, 0);
        }

        /// <summary>Runs every frame while playing.</summary>
        public void Tick(InputRouter input, PlayerStats stats, float dt)
        {
            // look
            yaw += input.Look.x;
            pitch = Mathf.Clamp(pitch - input.Look.y, -85f, 85f);
            ApplyLook();

            // crouch: hold Shift on a keyboard, toggle button on touch
            if (input.ToggleCrouch) crouchToggle = !crouchToggle;
            bool wantCrouch = input.TouchMode ? crouchToggle : input.CrouchHeld;
            if (!wantCrouch && cc.height < GameConfig.StandHeight - 0.01f && !CanStand()) wantCrouch = true;
            crouching = wantCrouch;
            float targetH = wantCrouch ? GameConfig.CrouchHeight : GameConfig.StandHeight;
            if (!Mathf.Approximately(cc.height, targetH))
            {
                cc.height = Mathf.MoveTowards(cc.height, targetH, dt * 4f);
                cc.center = new Vector3(0, cc.height * 0.5f, 0);
            }
            float targetEye = wantCrouch ? GameConfig.EyeCrouch : GameConfig.EyeStand;
            eye = Mathf.MoveTowards(eye, targetEye, dt * 4f);

            // move
            Vector2 mv = input.Move;
            bool grounded = cc.isGrounded;
            IsSprinting = input.Sprint && mv.y > 0.3f && !wantCrouch && stats.CanSprint;
            float speed = wantCrouch ? GameConfig.CrouchSpeed : (IsSprinting ? GameConfig.SprintSpeed : GameConfig.WalkSpeed);
            Vector3 dir = transform.right * mv.x + transform.forward * mv.y;
            Vector3 horiz = dir * speed;
            IsMoving = mv.sqrMagnitude > 0.01f;

            if (grounded)
            {
                if (vy < 0) vy = -2f;
                if (input.Jump && !wantCrouch)
                {
                    vy = Mathf.Sqrt(2f * -GameConfig.Gravity * GameConfig.JumpHeight);
                    NoiseSystem.Emit(transform.position, GameConfig.NoiseWalkStep);
                }
            }
            vy += GameConfig.Gravity * dt;
            var flags = cc.Move((horiz + Vector3.up * vy) * dt);
            bool nowGrounded = (flags & CollisionFlags.Below) != 0 || cc.isGrounded;

            // fall damage
            if (!nowGrounded) airPeakY = Mathf.Max(airPeakY, transform.position.y);
            if (nowGrounded && !wasGrounded)
            {
                float fall = airPeakY - transform.position.y;
                if (fall > GameConfig.SafeFallHeight)
                {
                    stats.Damage((fall - GameConfig.SafeFallHeight) * GameConfig.FallDamagePerMetre, "추락");
                    NoiseSystem.Emit(transform.position, GameConfig.NoiseLand);
                }
            }
            if (nowGrounded) airPeakY = transform.position.y;
            if ((flags & CollisionFlags.Above) != 0 && vy > 0) vy = 0;
            wasGrounded = nowGrounded;

            // footsteps make noise
            if (nowGrounded && IsMoving)
            {
                stepDistance += horiz.magnitude * dt;
                float stride = wantCrouch ? 0.9f : (IsSprinting ? 2.2f : 1.7f);
                if (stepDistance > stride)
                {
                    stepDistance = 0;
                    NoiseSystem.Emit(transform.position, wantCrouch ? GameConfig.NoiseCrouchStep : (IsSprinting ? GameConfig.NoiseSprintStep : GameConfig.NoiseWalkStep));
                }
                bob += dt * (IsSprinting ? 13f : 9f);
            }
            else bob = Mathf.MoveTowards(bob, Mathf.Round(bob / Mathf.PI) * Mathf.PI, dt * 6f);
            float bobAmount = IsMoving && nowGrounded ? (IsSprinting ? 0.05f : 0.03f) : 0f;
            camPivot.localPosition = new Vector3(0, eye + Mathf.Sin(bob) * bobAmount, 0);

            // safety net: never fall out of the world
            safeTimer -= dt;
            if (nowGrounded && safeTimer <= 0f) { lastSafe = transform.position; safeTimer = 2f; }
            if (transform.position.y < -25f) Teleport(lastSafe + Vector3.up);
        }

        bool CanStand()
        {
            Vector3 bottom = transform.position + Vector3.up * (cc.radius + 0.05f);
            float dist = GameConfig.StandHeight - cc.radius * 2f - 0.05f;
            return !Physics.SphereCast(bottom, cc.radius * 0.95f, Vector3.up, out _, dist, Layers.Solid, QueryTriggerInteraction.Ignore);
        }
    }
}
