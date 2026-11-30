using UnityEngine;

namespace Survival
{
    /// <summary>What the crosshair points at, hitting, opening things and using items.</summary>
    public class PlayerInteraction
    {
        readonly PlayerController player;
        readonly Inventory inv;
        readonly PlayerStats stats;
        readonly HeldItemView held;
        float attackCooldown;
        float useCooldown;

        public IInteractable Target { get; private set; }
        public Zombie AimedZombie { get; private set; }
        public bool FlashlightOn { get; set; }
        Light flashlight;

        public PlayerInteraction(PlayerController p, Inventory inv, PlayerStats stats, HeldItemView held)
        {
            player = p; this.inv = inv; this.stats = stats; this.held = held;
            var lightGo = new GameObject("Flashlight");
            lightGo.transform.SetParent(p.cam.transform, false);
            lightGo.transform.localPosition = new Vector3(0.2f, -0.15f, 0.2f);
            flashlight = lightGo.AddComponent<Light>();
            flashlight.type = LightType.Spot;
            flashlight.range = 28f;
            flashlight.spotAngle = 62f;
            flashlight.intensity = 3.2f;
            flashlight.color = new Color(1f, 0.95f, 0.85f);
            flashlight.shadows = LightShadows.None;
            flashlight.enabled = false;
        }

        public bool HasFlashlight => inv.Has(ItemDatabase.Flashlight);

        public void Tick(InputRouter input, float dt)
        {
            attackCooldown -= dt;
            useCooldown -= dt;
            UpdateTarget();

            if (input.HotbarSelect >= 0) inv.Select(input.HotbarSelect);
            if (input.HotbarScroll != 0) inv.Scroll(input.HotbarScroll);

            if (input.Flashlight)
            {
                if (HasFlashlight) FlashlightOn = !FlashlightOn;
                else GameManager.Instance.Hud?.Toast("손전등이 없어요");
            }
            if (!HasFlashlight) FlashlightOn = false;
            flashlight.enabled = FlashlightOn;

            // touch: tap the screen = open/pick up if something is aimed at, otherwise hit
            if (input.Primary)
            {
                if (Target != null) Target.Interact();
                else TryAttack();
            }
            if (input.Interact && Target != null) Target.Interact();
            // mouse right click: open/pick up, otherwise eat/drink the held item
            if (input.Use)
            {
                if (!input.TouchMode && Target != null) Target.Interact();
                else UseSelected();
            }
            if (input.Attack || input.AttackHeld) TryAttack();
            if (input.Drop) DropSelected();
        }

        void UpdateTarget()
        {
            Target = null;
            AimedZombie = null;
            var ray = new Ray(player.cam.transform.position, player.cam.transform.forward);
            if (Physics.Raycast(ray, out var hit, GameConfig.InteractDistance, Layers.InteractRay, QueryTriggerInteraction.Collide))
            {
                var it = hit.collider.GetComponentInParent<IInteractable>();
                if (it != null && it.CanInteract) Target = it;
            }
            if (Physics.SphereCast(ray, 0.25f, out var zhit, 3f, Layers.AttackRay, QueryTriggerInteraction.Ignore))
                AimedZombie = zhit.collider.GetComponentInParent<Zombie>();
        }

        public ItemDef CurrentWeapon
        {
            get
            {
                var d = inv.SelectedDef;
                return d != null && d.IsWeapon ? d : ItemDatabase.FistDef;
            }
        }

        public void TryAttack()
        {
            if (attackCooldown > 0f) return;
            var w = CurrentWeapon;
            attackCooldown = w.cooldown;
            held.Swing();
            NoiseSystem.Emit(player.transform.position, GameConfig.NoiseAttack * 0.5f);
            var ray = new Ray(player.cam.transform.position, player.cam.transform.forward);
            if (!Physics.SphereCast(ray, 0.25f, out var hit, w.range, Layers.AttackRay, QueryTriggerInteraction.Ignore)) return;
            var z = hit.collider.GetComponentInParent<Zombie>();
            if (z != null)
            {
                bool head = hit.point.y > z.transform.position.y + 1.45f;
                float dmg = w.damage * (head ? 1.5f : 1f) * Random.Range(0.9f, 1.1f);
                z.TakeDamage(dmg, player.transform.forward);
                NoiseSystem.Emit(player.transform.position, GameConfig.NoiseAttack);
                GameManager.Instance.Hud?.HitMarker(head);
                if (inv.WearSelected()) GameManager.Instance.Hud?.Toast($"{w.name}이(가) 부서졌어요!");
                return;
            }
            var door = hit.collider.GetComponentInParent<Door>();
            if (door != null)
            {
                door.Damage(w.damage * 0.5f);
                inv.WearSelected();
            }
        }

        public void UseSelected()
        {
            if (useCooldown > 0f) return;
            var s = inv.Selected;
            var d = s?.Def;
            if (d == null) return;
            if (d.id == ItemDatabase.Flashlight)
            {
                FlashlightOn = !FlashlightOn;
                return;
            }
            if (!d.IsConsumable) return;
            if (!stats.Consume(d))
            {
                GameManager.Instance.Hud?.Toast(d.category == ItemCategory.Medical ? "체력이 가득 찼어요" : "지금은 배부르거나 목마르지 않아요");
                return;
            }
            useCooldown = 0.8f;
            held.Swing();
            inv.RemoveFromSlot(inv.selected, 1);
            NoiseSystem.Emit(player.transform.position, 3f);
            GameManager.Instance.Hud?.Toast($"{d.name} {d.UseVerb} 완료");
        }

        public void DropSelected()
        {
            var s = inv.Selected;
            if (s == null) return;
            var pos = player.transform.position + player.transform.forward * 1.0f + Vector3.up * 0.2f;
            ItemPickup.Create(GameManager.Instance.WorldRoot, pos, false, s.id, 1, s.durability, null);
            inv.RemoveFromSlot(inv.selected, 1);
        }
    }
}
