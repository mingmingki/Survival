using System;
using System.Collections.Generic;

namespace Survival
{
    [Serializable]
    public class ItemStack
    {
        public string id;
        public int count;
        public int durability;
        public ItemStack(string id, int count, int durability) { this.id = id; this.count = count; this.durability = durability; }
        public ItemDef Def => ItemDatabase.Get(id);
    }

    /// <summary>36 slots like Minecraft: 0-8 are the hotbar, 9-35 the backpack.</summary>
    public class Inventory
    {
        public const int Size = 36;
        public const int HotbarSize = 9;

        public readonly ItemStack[] slots = new ItemStack[Size];
        public int selected;
        public event Action Changed;

        public ItemStack Selected => slots[selected];
        public ItemDef SelectedDef => slots[selected]?.Def;

        public void NotifyChanged() => Changed?.Invoke();

        public void Select(int index)
        {
            if (index < 0 || index >= HotbarSize) return;
            selected = index;
            NotifyChanged();
        }

        public void Scroll(int dir)
        {
            selected = ((selected + dir) % HotbarSize + HotbarSize) % HotbarSize;
            NotifyChanged();
        }

        /// <summary>Adds items, returns how many did not fit.</summary>
        public int Add(string id, int count, int durability = -1)
        {
            var def = ItemDatabase.Get(id);
            if (def == null || count <= 0) return 0;
            if (durability < 0) durability = def.durability;
            // top up existing stacks
            if (def.maxStack > 1)
            {
                for (int i = 0; i < Size && count > 0; i++)
                {
                    var s = slots[i];
                    if (s != null && s.id == id && s.count < def.maxStack)
                    {
                        int add = Math.Min(def.maxStack - s.count, count);
                        s.count += add;
                        count -= add;
                    }
                }
            }
            // then empty slots, hotbar first
            for (int i = 0; i < Size && count > 0; i++)
            {
                if (slots[i] == null)
                {
                    int add = Math.Min(def.maxStack, count);
                    slots[i] = new ItemStack(id, add, durability);
                    count -= add;
                }
            }
            NotifyChanged();
            return count;
        }

        public void RemoveFromSlot(int slot, int count = 1)
        {
            var s = slots[slot];
            if (s == null) return;
            s.count -= count;
            if (s.count <= 0) slots[slot] = null;
            NotifyChanged();
        }

        public void SwapOrMerge(int a, int b)
        {
            if (a == b) return;
            var sa = slots[a]; var sb = slots[b];
            if (sa != null && sb != null && sa.id == sb.id)
            {
                var def = sa.Def;
                if (def != null && def.maxStack > 1 && sb.count < def.maxStack)
                {
                    int move = Math.Min(def.maxStack - sb.count, sa.count);
                    sb.count += move;
                    sa.count -= move;
                    if (sa.count <= 0) slots[a] = null;
                    NotifyChanged();
                    return;
                }
            }
            slots[a] = sb;
            slots[b] = sa;
            NotifyChanged();
        }

        public bool Has(string id)
        {
            foreach (var s in slots) if (s != null && s.id == id) return true;
            return false;
        }

        /// <summary>Uses up one point of weapon durability. Returns true if the weapon broke.</summary>
        public bool WearSelected()
        {
            var s = Selected;
            if (s == null || s.Def == null || !s.Def.IsWeapon) return false;
            s.durability--;
            if (s.durability <= 0)
            {
                slots[selected] = null;
                NotifyChanged();
                return true;
            }
            NotifyChanged();
            return false;
        }

        public bool IsFull
        {
            get
            {
                foreach (var s in slots) if (s == null) return false;
                return true;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < Size; i++) slots[i] = null;
            selected = 0;
            NotifyChanged();
        }

        public List<SlotData> ToSave()
        {
            var list = new List<SlotData>();
            for (int i = 0; i < Size; i++)
                if (slots[i] != null) list.Add(new SlotData { index = i, item = slots[i].id, count = slots[i].count, durability = slots[i].durability });
            return list;
        }

        public void FromSave(List<SlotData> list, int selectedSlot)
        {
            for (int i = 0; i < Size; i++) slots[i] = null;
            if (list != null)
                foreach (var d in list)
                    if (d.index >= 0 && d.index < Size && ItemDatabase.Get(d.item) != null)
                        slots[d.index] = new ItemStack(d.item, d.count, d.durability);
            selected = Math.Max(0, Math.Min(HotbarSize - 1, selectedSlot));
            NotifyChanged();
        }
    }
}
