namespace Survival
{
    /// <summary>All gameplay tuning numbers in one place.</summary>
    public static class GameConfig
    {
        // World
        public const int WorldSeed = 20261130;        // same Gimpo every game
        public const float MapHalf = 400f;            // map is 800 m x 800 m
        public const float WaterLevel = -0.6f;

        // Streaming (metres)
        public const float InteriorLoadDistance = 55f;
        public const float InteriorUnloadDistance = 75f;
        public const float NavMeshHalfSize = 70f;
        public const float NavMeshRebuildMove = 25f;

        // Time: one in-game day lasts this many real minutes
        public const float DayLengthMinutes = 24f;
        public const float StartHour = 8f;

        // Player
        public const float WalkSpeed = 3.6f;
        public const float SprintSpeed = 6.0f;
        public const float CrouchSpeed = 1.6f;
        public const float JumpHeight = 1.1f;
        public const float Gravity = -20f;
        public const float StandHeight = 1.8f;
        public const float CrouchHeight = 1.2f;
        public const float EyeStand = 1.62f;
        public const float EyeCrouch = 1.05f;
        public const float SafeFallHeight = 4f;
        public const float FallDamagePerMetre = 10f;
        public const float InteractDistance = 3.0f;

        // Survival stats (full -> empty, real seconds)
        public const float HungerEmptySeconds = 25f * 60f;
        public const float ThirstEmptySeconds = 18f * 60f;
        public const float SprintStatDrainMultiplier = 2.5f;
        public const float StarveDamagePerSecond = 0.5f;
        public const float RegenThreshold = 70f;
        public const float RegenPerSecond = 0.35f;
        public const float MinStatToSprint = 6f;

        // Zombies
        public const int ZombiesDayBase = 8;
        public const int ZombiesNightBase = 18;
        public const int ZombiesMax = 30;
        public const float ZombieSpawnMin = 32f;
        public const float ZombieSpawnMax = 58f;
        public const float ZombieDespawn = 85f;
        public const float ZombieHealth = 100f;
        public const float ZombieWalkSpeed = 0.9f;
        public const float ZombieInvestigateSpeed = 1.7f;
        public const float ZombieChaseDay = 3.2f;
        public const float ZombieChaseNight = 4.6f;
        public const float ZombieDamageDay = 14f;
        public const float ZombieDamageNight = 20f;
        public const float ZombieSightDay = 24f;
        public const float ZombieSightNight = 13f;
        public const float ZombieFov = 115f;
        public const float ZombieAttackRange = 1.7f;
        public const float ZombieAttackCooldown = 1.3f;
        public const float ZombieDoorDamage = 16f;

        // Noise radii (metres)
        public const float NoiseCrouchStep = 2f;
        public const float NoiseWalkStep = 7f;
        public const float NoiseSprintStep = 16f;
        public const float NoiseAttack = 9f;
        public const float NoiseDoor = 8f;
        public const float NoiseLand = 6f;

        // Saving
        public const float AutosaveSeconds = 90f;
    }
}
