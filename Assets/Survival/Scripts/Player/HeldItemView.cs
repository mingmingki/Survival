using UnityEngine;

namespace Survival
{
    /// <summary>The item (or fist) shown in the bottom-right of the view, with a swing animation.</summary>
    public class HeldItemView : MonoBehaviour
    {
        Transform holder;
        GameObject model;
        string shownId = "<none>";
        float swing;
        Vector3 restPos = new Vector3(0.32f, -0.3f, 0.55f);

        public static HeldItemView Create(Camera cam)
        {
            var go = new GameObject("HeldItem");
            go.transform.SetParent(cam.transform, false);
            var v = go.AddComponent<HeldItemView>();
            v.holder = go.transform;
            v.holder.localPosition = v.restPos;
            return v;
        }

        public void Swing() { swing = 1f; }

        public void Show(ItemDef def)
        {
            string id = def != null ? def.id : ItemDatabase.Fist;
            if (id == shownId) return;
            shownId = id;
            if (model != null) Destroy(model);
            model = new GameObject("Model");
            model.transform.SetParent(holder, false);
            Mesh mesh = PrimitiveMeshes.Cube;
            Vector3 size = new Vector3(0.09f, 0.09f, 0.22f);
            Material mat = MaterialLibrary.Get(Mat.ZombieSkinPale);
            Quaternion rot = Quaternion.Euler(-10, -8, 0);
            if (def != null)
            {
                mesh = def.heldCylinder ? PrimitiveMeshes.Cylinder : PrimitiveMeshes.Cube;
                size = def.heldSize;
                mat = MaterialLibrary.Get(def.mat);
                if (def.heldCylinder && size.z > size.y) { rot = Quaternion.Euler(70, -10, 0); size = new Vector3(size.x, size.z, size.y); }
                else if (def.IsWeapon) rot = Quaternion.Euler(-35, -10, 0);
            }
            else
            {
                mat = MaterialLibrary.Tinted(new Color(0.85f, 0.7f, 0.6f)); // a hand
            }
            model.transform.localRotation = rot;
            model.transform.localScale = size;
            model.transform.localPosition = def != null && def.IsWeapon ? new Vector3(0, 0.12f, 0.1f) : Vector3.zero;
            model.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = model.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Update()
        {
            if (swing > 0f) swing = Mathf.Max(0f, swing - Time.deltaTime * 4.5f);
            float s = Mathf.Sin(swing * Mathf.PI);
            holder.localPosition = restPos + new Vector3(-0.12f * s, 0.05f * s, 0.12f * s);
            holder.localRotation = Quaternion.Euler(50f * s, -25f * s, 0);
        }
    }
}
