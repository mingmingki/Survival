using System.Collections.Generic;

namespace Survival
{
    /// <summary>What can be found in each kind of furniture or place.</summary>
    public static class LootTables
    {
        struct Entry { public string id; public float weight; public int min, max; public Entry(string i, float w, int a = 1, int b = 1) { id = i; weight = w; min = a; max = b; } }

        static Dictionary<string, Entry[]> tables;
        static Dictionary<string, float> emptyChance;

        static void Init()
        {
            if (tables != null) return;
            tables = new Dictionary<string, Entry[]>
            {
                ["fridge"] = new[] { new Entry("water", 4, 1, 2), new Entry("soda", 3, 1, 2), new Entry("bread", 2), new Entry("kimbap", 2), new Entry("canned", 1) },
                ["kitchen"] = new[] { new Entry("ramen", 4, 1, 2), new Entry("canned", 3), new Entry("water", 2), new Entry("knife", 0.7f) },
                ["desk"] = new[] { new Entry("chocobar", 3, 1, 2), new Entry("soda", 2), new Entry("painkiller", 0.8f), new Entry("bandage", 0.8f), new Entry("flashlight", 0.5f) },
                ["wardrobe"] = new[] { new Entry("bandage", 1), new Entry("bat", 0.35f), new Entry("golf", 0.45f), new Entry("chocobar", 0.6f) },
                ["bathroom"] = new[] { new Entry("bandage", 2), new Entry("painkiller", 2) },
                ["store"] = new[] { new Entry("water", 3, 1, 2), new Entry("soda", 3, 1, 2), new Entry("ramen", 3, 1, 2), new Entry("chocobar", 3, 1, 3), new Entry("bread", 2), new Entry("canned", 2), new Entry("kimbap", 2) },
                ["pharmacy"] = new[] { new Entry("bandage", 4, 1, 2), new Entry("painkiller", 3, 1, 2), new Entry("medkit", 1), new Entry("water", 1) },
                ["office"] = new[] { new Entry("chocobar", 2), new Entry("soda", 1.5f), new Entry("water", 1), new Entry("flashlight", 0.6f), new Entry("painkiller", 0.5f) },
                ["locker"] = new[] { new Entry("baton", 2), new Entry("flashlight", 2), new Entry("bandage", 1), new Entry("medkit", 0.5f), new Entry("bat", 0.5f) },
                ["market"] = new[] { new Entry("bread", 3), new Entry("canned", 2), new Entry("kimbap", 2), new Entry("water", 2), new Entry("knife", 0.4f) },
                ["crate"] = new[] { new Entry("pipe", 2), new Entry("canned", 2, 1, 3), new Entry("water", 2, 1, 2), new Entry("flashlight", 1), new Entry("axe", 0.4f), new Entry("bat", 0.5f) },
                ["tools"] = new[] { new Entry("pipe", 2), new Entry("axe", 0.7f), new Entry("flashlight", 1.5f), new Entry("knife", 0.5f) },
                ["hospital"] = new[] { new Entry("medkit", 1.5f), new Entry("bandage", 3, 1, 3), new Entry("painkiller", 2, 1, 2) },
                ["supply"] = new[] { new Entry("water", 3, 1, 3), new Entry("canned", 3, 1, 2), new Entry("medkit", 1), new Entry("axe", 0.5f), new Entry("flashlight", 1) },
                // things lying on the floor
                ["floor_home"] = new[] { new Entry("water", 2), new Entry("chocobar", 2), new Entry("bandage", 1), new Entry("bat", 0.3f), new Entry("golf", 0.3f) },
                ["floor_shop"] = new[] { new Entry("soda", 2), new Entry("chocobar", 2), new Entry("water", 1.5f), new Entry("pipe", 0.3f) },
                ["floor_work"] = new[] { new Entry("pipe", 1.5f), new Entry("water", 1), new Entry("canned", 1), new Entry("flashlight", 0.5f) },
                ["floor_outdoor"] = new[] { new Entry("water", 2), new Entry("soda", 1), new Entry("pipe", 0.6f), new Entry("bat", 0.4f), new Entry("bandage", 0.6f) },
            };
            emptyChance = new Dictionary<string, float> { ["wardrobe"] = 0.45f, ["desk"] = 0.35f, ["office"] = 0.4f, ["bathroom"] = 0.35f };
        }

        /// <summary>Rolls 0-3 items for a container.</summary>
        public static List<(string id, int count)> Roll(string table, System.Random r)
        {
            Init();
            var result = new List<(string, int)>();
            if (!tables.TryGetValue(table, out var entries)) return result;
            float empty = emptyChance.TryGetValue(table, out var e) ? e : 0.22f;
            if (r.NextDouble() < empty) return result;
            int rolls = 1 + (r.NextDouble() < 0.5 ? 1 : 0) + (r.NextDouble() < 0.2 ? 1 : 0);
            for (int i = 0; i < rolls; i++)
            {
                var en = Pick(entries, r);
                int count = en.min + r.Next(en.max - en.min + 1);
                result.Add((en.id, count));
            }
            return result;
        }

        /// <summary>One item for a pickup lying around.</summary>
        public static (string id, int count) RollSingle(string table, System.Random r)
        {
            Init();
            if (!tables.TryGetValue(table, out var entries)) entries = tables["floor_home"];
            var en = Pick(entries, r);
            return (en.id, en.min + r.Next(en.max - en.min + 1));
        }

        static Entry Pick(Entry[] entries, System.Random r)
        {
            float total = 0;
            foreach (var en in entries) total += en.weight;
            float x = (float)r.NextDouble() * total;
            foreach (var en in entries)
            {
                x -= en.weight;
                if (x <= 0) return en;
            }
            return entries[entries.Length - 1];
        }
    }
}
