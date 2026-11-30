using System.Collections.Generic;
using UnityEngine;

namespace Survival
{
    public enum ItemCategory { Food, Drink, Medical, Weapon, Tool }

    public class ItemDef
    {
        public string id;
        public string name;       // Korean display name
        public string shortName;  // fits in a hotbar slot
        public ItemCategory category;
        public int maxStack = 1;
        public Mat mat;
        public Color iconColor;
        public string description;
        // consumables
        public float hunger, thirst, heal;
        // weapons
        public float damage, range, cooldown;
        public int durability;
        // held-in-hand look
        public Vector3 heldSize = new Vector3(0.08f, 0.08f, 0.5f);
        public bool heldCylinder;

        public bool IsConsumable => category == ItemCategory.Food || category == ItemCategory.Drink || category == ItemCategory.Medical;
        public bool IsWeapon => category == ItemCategory.Weapon;

        public string UseVerb
        {
            get
            {
                switch (category)
                {
                    case ItemCategory.Food: return "먹기";
                    case ItemCategory.Drink: return "마시기";
                    case ItemCategory.Medical: return "치료";
                    default: return "사용";
                }
            }
        }
    }

    public static class ItemDatabase
    {
        public const string Fist = "fist";
        public const string Flashlight = "flashlight";

        static Dictionary<string, ItemDef> all;
        static ItemDef fist;

        public static ItemDef FistDef
        {
            get
            {
                if (fist == null) fist = new ItemDef { id = Fist, name = "맨손", shortName = "맨손", category = ItemCategory.Weapon, damage = 10, range = 1.9f, cooldown = 0.45f };
                return fist;
            }
        }

        public static IEnumerable<ItemDef> All { get { Init(); return all.Values; } }

        public static ItemDef Get(string id)
        {
            Init();
            if (string.IsNullOrEmpty(id)) return null;
            all.TryGetValue(id, out var d);
            return d;
        }

        static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        static void Add(ItemDef d) { all[d.id] = d; }

        static void Init()
        {
            if (all != null) return;
            all = new Dictionary<string, ItemDef>();

            // Drinks
            Add(new ItemDef { id = "water", name = "생수", shortName = "생수", category = ItemCategory.Drink, maxStack = 8, mat = Mat.ItemDrink, iconColor = C(90, 170, 235), thirst = 40, description = "수분 +40", heldSize = new Vector3(0.08f, 0.24f, 0.08f), heldCylinder = true });
            Add(new ItemDef { id = "soda", name = "캔음료", shortName = "음료", category = ItemCategory.Drink, maxStack = 8, mat = Mat.Red, iconColor = C(210, 70, 60), thirst = 22, hunger = 4, description = "수분 +22, 포만감 +4", heldSize = new Vector3(0.07f, 0.12f, 0.07f), heldCylinder = true });

            // Food
            Add(new ItemDef { id = "ramen", name = "컵라면", shortName = "라면", category = ItemCategory.Food, maxStack = 8, mat = Mat.ItemFood, iconColor = C(235, 160, 60), hunger = 28, thirst = -6, description = "포만감 +28 (짜서 수분 -6)", heldSize = new Vector3(0.11f, 0.1f, 0.11f), heldCylinder = true });
            Add(new ItemDef { id = "canned", name = "참치캔", shortName = "참치", category = ItemCategory.Food, maxStack = 8, mat = Mat.Metal, iconColor = C(190, 190, 200), hunger = 35, description = "포만감 +35", heldSize = new Vector3(0.09f, 0.05f, 0.09f), heldCylinder = true });
            Add(new ItemDef { id = "bread", name = "빵", shortName = "빵", category = ItemCategory.Food, maxStack = 8, mat = Mat.Wood, iconColor = C(200, 150, 90), hunger = 20, description = "포만감 +20", heldSize = new Vector3(0.12f, 0.07f, 0.18f) });
            Add(new ItemDef { id = "chocobar", name = "초코바", shortName = "초코", category = ItemCategory.Food, maxStack = 16, mat = Mat.WoodDark, iconColor = C(120, 80, 50), hunger = 12, description = "포만감 +12", heldSize = new Vector3(0.04f, 0.02f, 0.14f) });
            Add(new ItemDef { id = "kimbap", name = "삼각김밥", shortName = "김밥", category = ItemCategory.Food, maxStack = 8, mat = Mat.Black, iconColor = C(60, 60, 60), hunger = 24, description = "포만감 +24", heldSize = new Vector3(0.1f, 0.1f, 0.04f) });

            // Medical
            Add(new ItemDef { id = "bandage", name = "붕대", shortName = "붕대", category = ItemCategory.Medical, maxStack = 8, mat = Mat.ItemMed, iconColor = C(240, 240, 240), heal = 18, description = "체력 +18", heldSize = new Vector3(0.08f, 0.08f, 0.08f), heldCylinder = true });
            Add(new ItemDef { id = "painkiller", name = "진통제", shortName = "진통제", category = ItemCategory.Medical, maxStack = 8, mat = Mat.ItemMed, iconColor = C(240, 200, 200), heal = 28, description = "체력 +28", heldSize = new Vector3(0.05f, 0.08f, 0.05f), heldCylinder = true });
            Add(new ItemDef { id = "medkit", name = "구급상자", shortName = "구급", category = ItemCategory.Medical, maxStack = 4, mat = Mat.Red, iconColor = C(220, 50, 50), heal = 60, description = "체력 +60", heldSize = new Vector3(0.22f, 0.14f, 0.1f) });

            // Weapons
            Add(new ItemDef { id = "bat", name = "야구방망이", shortName = "방망이", category = ItemCategory.Weapon, mat = Mat.Wood, iconColor = C(190, 150, 100), damage = 34, range = 2.3f, cooldown = 0.6f, durability = 120, description = "공격력 34", heldSize = new Vector3(0.06f, 0.06f, 0.8f), heldCylinder = true });
            Add(new ItemDef { id = "pipe", name = "쇠파이프", shortName = "파이프", category = ItemCategory.Weapon, mat = Mat.Metal, iconColor = C(160, 165, 175), damage = 40, range = 2.4f, cooldown = 0.75f, durability = 160, description = "공격력 40", heldSize = new Vector3(0.05f, 0.05f, 0.9f), heldCylinder = true });
            Add(new ItemDef { id = "knife", name = "식칼", shortName = "식칼", category = ItemCategory.Weapon, mat = Mat.Metal, iconColor = C(210, 215, 220), damage = 26, range = 1.8f, cooldown = 0.35f, durability = 90, description = "공격력 26, 빠름", heldSize = new Vector3(0.03f, 0.05f, 0.32f) });
            Add(new ItemDef { id = "axe", name = "소방도끼", shortName = "도끼", category = ItemCategory.Weapon, mat = Mat.Red, iconColor = C(200, 40, 40), damage = 75, range = 2.3f, cooldown = 1.0f, durability = 140, description = "공격력 75, 느림", heldSize = new Vector3(0.06f, 0.2f, 0.75f) });
            Add(new ItemDef { id = "golf", name = "골프채", shortName = "골프채", category = ItemCategory.Weapon, mat = Mat.MetalDark, iconColor = C(90, 95, 105), damage = 30, range = 2.4f, cooldown = 0.55f, durability = 80, description = "공격력 30", heldSize = new Vector3(0.03f, 0.03f, 0.95f), heldCylinder = true });
            Add(new ItemDef { id = "baton", name = "삼단봉", shortName = "삼단봉", category = ItemCategory.Weapon, mat = Mat.Black, iconColor = C(40, 40, 45), damage = 28, range = 2.0f, cooldown = 0.4f, durability = 220, description = "공격력 28, 튼튼함", heldSize = new Vector3(0.04f, 0.04f, 0.6f), heldCylinder = true });

            // Tools
            Add(new ItemDef { id = Flashlight, name = "손전등", shortName = "손전등", category = ItemCategory.Tool, mat = Mat.ItemTool, iconColor = C(235, 210, 60), description = "가방에 있으면 손전등 버튼으로 켜고 끔", heldSize = new Vector3(0.05f, 0.05f, 0.22f), heldCylinder = true });
        }
    }
}
