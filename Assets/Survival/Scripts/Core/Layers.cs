namespace Survival
{
    /// <summary>
    /// Physics layers used by the game. Layers 8+ are named by the editor setup script
    /// (Survival > 프로젝트 설정 다시 적용), but they also work unnamed.
    /// </summary>
    public static class Layers
    {
        public const int Default = 0;      // walls, floors, terrain, props
        public const int Glass = 8;        // window glass: blocks movement, not sight
        public const int Interactable = 9; // loot containers (solid furniture)
        public const int Zombie = 10;
        public const int Player = 11;
        public const int Door = 12;        // door panels: excluded from navmesh, carved when closed
        public const int Pickup = 13;      // items lying around (triggers)

        public static readonly string[] CustomNames = { "Glass", "Interactable", "Zombie", "Player", "Door", "Pickup" };
        public const int FirstCustom = 8;

        public const int NavMeshSources = (1 << Default) | (1 << Glass) | (1 << Interactable);
        public const int SightBlockers = (1 << Default) | (1 << Interactable) | (1 << Door);
        public const int InteractRay = (1 << Default) | (1 << Glass) | (1 << Interactable) | (1 << Door) | (1 << Pickup) | (1 << Zombie);
        public const int AttackRay = (1 << Default) | (1 << Glass) | (1 << Interactable) | (1 << Door) | (1 << Zombie);
        public const int Solid = (1 << Default) | (1 << Glass) | (1 << Interactable) | (1 << Door);
    }
}
