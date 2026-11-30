using UnityEngine;

namespace Survival
{
    /// <summary>Health, fullness (hunger) and water (thirst).</summary>
    public class PlayerStats
    {
        public float health = 100f, hunger = 100f, thirst = 100f;
        public bool Dead => health <= 0f;
        public bool CanSprint => hunger > GameConfig.MinStatToSprint && thirst > GameConfig.MinStatToSprint;
        public System.Action<float> Damaged;
        public System.Action Died;
        public string lastDamageCause = "";

        public void Tick(float dt, bool sprinting)
        {
            if (Dead) return;
            float drain = sprinting ? GameConfig.SprintStatDrainMultiplier : 1f;
            hunger = Mathf.Max(0f, hunger - 100f / GameConfig.HungerEmptySeconds * drain * dt);
            thirst = Mathf.Max(0f, thirst - 100f / GameConfig.ThirstEmptySeconds * drain * dt);

            if (hunger <= 0f || thirst <= 0f)
            {
                Damage(GameConfig.StarveDamagePerSecond * dt, hunger <= 0f ? "굶주림" : "탈수", quiet: true);
            }
            else if (hunger > GameConfig.RegenThreshold && thirst > GameConfig.RegenThreshold && health < 100f)
            {
                float heal = GameConfig.RegenPerSecond * dt;
                health = Mathf.Min(100f, health + heal);
                hunger = Mathf.Max(0f, hunger - heal * 0.4f);
            }
        }

        public void Damage(float amount, string cause, bool quiet = false)
        {
            if (Dead || amount <= 0f) return;
            health = Mathf.Max(0f, health - amount);
            lastDamageCause = cause;
            if (!quiet) Damaged?.Invoke(amount);
            if (health <= 0f) Died?.Invoke();
        }

        /// <summary>Eats/drinks/heals with an item. Returns false if it would do nothing.</summary>
        public bool Consume(ItemDef d)
        {
            if (d == null || !d.IsConsumable) return false;
            if (d.heal > 0 && health >= 100f && d.hunger <= 0 && d.thirst <= 0) return false;
            if (d.category == ItemCategory.Food && hunger >= 100f) return false;
            if (d.category == ItemCategory.Drink && thirst >= 100f) return false;
            hunger = Mathf.Clamp(hunger + d.hunger, 0f, 100f);
            thirst = Mathf.Clamp(thirst + d.thirst, 0f, 100f);
            health = Mathf.Clamp(health + d.heal, 0f, 100f);
            return true;
        }
    }
}
