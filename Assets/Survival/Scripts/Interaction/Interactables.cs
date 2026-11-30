using UnityEngine;
using UnityEngine.AI;

namespace Survival
{
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract { get; }
        void Interact();
    }

    /// <summary>A hinged door. Closed doors block zombies (they have to break them down).</summary>
    public class Door : MonoBehaviour, IInteractable
    {
        public string id;
        bool axisZ;
        bool open;
        float angle, targetAngle;
        float health = 100f;
        Transform panel;
        NavMeshObstacle obstacle;
        Vector3 hingeLocal;
        float shake;

        public bool IsOpen => open;
        public string Prompt => open ? "문 닫기" : "문 열기";
        public bool CanInteract => true;

        public static Door Create(Transform parent, Vector3 hingeLocal, bool axisZ, float width, float height, string id, bool startOpen, Mat mat)
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.IsDoorBroken(id)) return null;

            var root = new GameObject("Door");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = hingeLocal;
            var d = root.AddComponent<Door>();
            d.id = id;
            d.axisZ = axisZ;
            d.hingeLocal = hingeLocal;

            var p = new GameObject("Panel");
            p.layer = Layers.Door;
            p.transform.SetParent(root.transform, false);
            const float thick = 0.06f;
            p.transform.localPosition = axisZ ? new Vector3(0, height * 0.5f, width * 0.5f) : new Vector3(width * 0.5f, height * 0.5f, 0);
            p.transform.localScale = axisZ ? new Vector3(thick, height, width) : new Vector3(width, height, thick);
            p.AddComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.Cube;
            p.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Get(mat);
            p.AddComponent<BoxCollider>();
            d.panel = p.transform;

            d.obstacle = p.AddComponent<NavMeshObstacle>();
            d.obstacle.shape = NavMeshObstacleShape.Box;
            d.obstacle.size = Vector3.one;
            d.obstacle.carving = true;
            d.obstacle.carveOnlyStationary = false;

            if (startOpen)
            {
                d.open = true;
                d.angle = d.targetAngle = 90f;
                root.transform.localRotation = Quaternion.Euler(0, d.angle, 0);
            }
            d.obstacle.enabled = !d.open;
            return d;
        }

        public void Interact()
        {
            var gm = GameManager.Instance;
            Vector3 from = gm != null && gm.Player != null ? gm.Player.transform.position : transform.position;
            Toggle(from);
        }

        public void Toggle(Vector3 from)
        {
            if (!open)
            {
                // swing away from whoever opens it
                Vector3 local = transform.parent.InverseTransformPoint(from) - hingeLocal;
                if (axisZ) targetAngle = local.x < 0 ? 90f : -90f;
                else targetAngle = local.z < 0 ? -90f : 90f;
                open = true;
                obstacle.enabled = false;
            }
            else
            {
                targetAngle = 0f;
                open = false;
            }
            NoiseSystem.Emit(transform.position, GameConfig.NoiseDoor);
        }

        void Update()
        {
            if (!Mathf.Approximately(angle, targetAngle))
            {
                angle = Mathf.MoveTowards(angle, targetAngle, 480f * Time.deltaTime);
                if (!open && Mathf.Approximately(angle, 0f)) obstacle.enabled = true;
            }
            float wobble = 0f;
            if (shake > 0f)
            {
                shake -= Time.deltaTime;
                wobble = Mathf.Sin(Time.time * 60f) * 2f * shake;
            }
            transform.localRotation = Quaternion.Euler(0, angle + wobble, 0);
        }

        /// <summary>Zombies (and the player) can break doors.</summary>
        public void Damage(float amount)
        {
            health -= amount;
            shake = 0.3f;
            NoiseSystem.Emit(transform.position, GameConfig.NoiseDoor + 4f);
            if (health <= 0f)
            {
                GameManager.Instance?.MarkDoorBroken(id);
                GameManager.Instance?.Hud?.Toast("문이 부서졌어요!");
                Destroy(gameObject);
            }
        }

        public Vector3 PanelCenter => panel != null ? panel.position : transform.position;
    }

    /// <summary>Furniture you can search once (fridges, shelves, lockers...).</summary>
    public class LootContainer : MonoBehaviour, IInteractable
    {
        public string id;
        public string table;
        public string label;
        bool looted;
        MeshRenderer mr;
        Color baseColor;

        public string Prompt => looted ? label + " (이미 뒤짐)" : label + " 뒤지기";
        public bool CanInteract => true;

        public static LootContainer Create(Transform parent, Vector3 localCenter, Vector3 size, Mat mat, string id, string table, string label)
        {
            var go = new GameObject("Container_" + label);
            go.layer = Layers.Interactable;
            go.isStatic = true;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.Cube;
            var c = go.AddComponent<LootContainer>();
            c.mr = go.AddComponent<MeshRenderer>();
            c.mr.sharedMaterial = MaterialLibrary.Get(mat);
            c.baseColor = c.mr.sharedMaterial.color;
            go.AddComponent<BoxCollider>();
            c.id = id;
            c.table = table;
            c.label = label;
            var gm = GameManager.Instance;
            if (gm != null && gm.IsLooted(id)) c.SetLooted();
            return c;
        }

        void SetLooted()
        {
            looted = true;
            var col = baseColor * 0.55f;
            col.a = 1f;
            mr.sharedMaterial = MaterialLibrary.Tinted(col);
        }

        public void Interact()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (looted)
            {
                gm.Hud?.Toast(label + "은(는) 이미 뒤졌어요");
                return;
            }
            var rand = new System.Random(System.Environment.TickCount ^ id.GetHashCode());
            var items = LootTables.Roll(table, rand);
            SetLooted();
            gm.MarkLooted(id);
            NoiseSystem.Emit(transform.position, 3f);
            if (items.Count == 0)
            {
                gm.Hud?.Toast(label + ": 아무것도 없어요");
                return;
            }
            var sb = new System.Text.StringBuilder(label + ": ");
            for (int i = 0; i < items.Count; i++)
            {
                var def = ItemDatabase.Get(items[i].id);
                gm.GiveItems(items[i].id, items[i].count, -1, transform.position + Vector3.up * 0.6f);
                if (i > 0) sb.Append(", ");
                sb.Append(def.name);
                if (items[i].count > 1) sb.Append(" ×").Append(items[i].count);
            }
            gm.Hud?.Toast(sb.ToString());
        }
    }

    /// <summary>An item lying on the ground.</summary>
    public class ItemPickup : MonoBehaviour, IInteractable
    {
        public string id; // persistent id (null for dropped items)
        public string itemId;
        public int count;
        public int durability;
        Transform visual;
        float phase;

        public bool CanInteract => true;

        public string Prompt
        {
            get
            {
                var def = ItemDatabase.Get(itemId);
                string n = def != null ? def.name : itemId;
                return count > 1 ? $"{n} ×{count} 줍기" : $"{n} 줍기";
            }
        }

        public static ItemPickup Create(Transform parent, Vector3 position, bool localSpace, string itemId, int count, int durability, string id)
        {
            var gm = GameManager.Instance;
            if (id != null && gm != null && gm.IsPicked(id)) return null;
            var def = ItemDatabase.Get(itemId);
            if (def == null) return null;

            var go = new GameObject("Pickup_" + itemId);
            go.layer = Layers.Pickup;
            go.transform.SetParent(parent, false);
            if (localSpace) go.transform.localPosition = position; else go.transform.position = position;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(0.6f, 0.6f, 0.6f);
            col.center = new Vector3(0, 0.25f, 0);

            var v = new GameObject("Visual");
            v.transform.SetParent(go.transform, false);
            Vector3 s = def.heldSize * 1.6f;
            s = new Vector3(Mathf.Max(0.12f, s.x), Mathf.Max(0.12f, s.y), Mathf.Max(0.12f, s.z));
            v.transform.localScale = s;
            v.transform.localPosition = new Vector3(0, 0.2f, 0);
            v.AddComponent<MeshFilter>().sharedMesh = def.heldCylinder ? PrimitiveMeshes.Cylinder : PrimitiveMeshes.Cube;
            v.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Get(def.mat);

            var p = go.AddComponent<ItemPickup>();
            p.id = id;
            p.itemId = itemId;
            p.count = count;
            p.durability = durability < 0 ? def.durability : durability;
            p.visual = v.transform;
            p.phase = Random.value * 6f;
            return p;
        }

        void Update()
        {
            if (visual == null) return;
            phase += Time.deltaTime;
            visual.localPosition = new Vector3(0, 0.25f + Mathf.Sin(phase * 2f) * 0.05f, 0);
            visual.localRotation = Quaternion.Euler(0, phase * 60f, 0);
        }

        public void Interact()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            int left = gm.Inventory.Add(itemId, count, durability);
            var def = ItemDatabase.Get(itemId);
            if (left == count)
            {
                gm.Hud?.Toast("가방이 가득 찼어요");
                return;
            }
            gm.Hud?.Toast($"{def.name} ×{count - left} 획득");
            if (left > 0)
            {
                count = left;
                return;
            }
            if (id != null) gm.MarkPicked(id);
            Destroy(gameObject);
        }
    }
}
