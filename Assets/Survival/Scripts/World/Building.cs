using System.Collections;
using UnityEngine;

namespace Survival
{
    /// <summary>
    /// One building. Far away it is a cheap solid shell; when the player comes near, the full
    /// version (rooms, stairs, doors, loot) is generated and the shell is hidden.
    /// </summary>
    public class Building : MonoBehaviour
    {
        public BuildingSpec spec;
        public BuildingProfile profile;
        public BuildingLayout layout;
        public Area footprint;
        GameObject shell;
        GameObject detail;
        public bool Loading { get; private set; }
        public bool Loaded => detail != null && !Loading;

        public static Building Create(Transform parent, BuildingSpec spec)
        {
            var go = new GameObject($"B{spec.id}_{spec.kind}");
            go.transform.SetParent(parent, false);
            go.transform.position = spec.origin;
            go.transform.rotation = Quaternion.Euler(0, spec.rotationY, 0);
            var b = go.AddComponent<Building>();
            b.spec = spec;
            b.profile = BuildingProfile.For(spec);
            if (b.profile.core == CorePos.None) spec.floors = 1;
            b.layout = new BuildingLayout(spec, b.profile);
            b.footprint = WorldFootprint(spec);
            b.BuildShell();
            return b;
        }

        static Area WorldFootprint(BuildingSpec s)
        {
            var rot = Quaternion.Euler(0, s.rotationY, 0);
            Vector3 a = s.origin, b = s.origin + rot * new Vector3(s.width, 0, 0), c = s.origin + rot * new Vector3(0, 0, s.depth), d = s.origin + rot * new Vector3(s.width, 0, s.depth);
            return new Area(Mathf.Min(Mathf.Min(a.x, b.x), Mathf.Min(c.x, d.x)), Mathf.Min(Mathf.Min(a.z, b.z), Mathf.Min(c.z, d.z)),
                            Mathf.Max(Mathf.Max(a.x, b.x), Mathf.Max(c.x, d.x)), Mathf.Max(Mathf.Max(a.z, b.z), Mathf.Max(c.z, d.z)));
        }

        public float SqrDistance(Vector3 p) => footprint.SqrDistance(p.x, p.z);

        void BuildShell()
        {
            if (spec.kind == BuildingKind.Pavilion)
            {
                shell = BuildPavilion();
            }
            else
            {
                shell = BuildingBuilder.BuildShell(spec, profile, layout, transform);
            }
            shell.isStatic = true;
            if (!string.IsNullOrEmpty(spec.sign)) AddSign();
        }

        GameObject BuildPavilion()
        {
            // 정자: open wooden pavilion on a stone platform
            var mb = new MeshBuilder();
            var go = new GameObject("Shell");
            go.transform.SetParent(transform, false);
            float W = spec.width, D = spec.depth;
            mb.AddBoxMinMax(new Vector3(-0.5f, -1.5f, -0.5f), new Vector3(W + 0.5f, 0.4f, D + 0.5f), Mat.Rock);
            foreach (var px in new[] { 0.3f, W - 0.3f })
                foreach (var pz in new[] { 0.3f, D - 0.3f })
                    mb.AddMesh(PrimitiveMeshes.Cylinder, Matrix4x4.TRS(new Vector3(px, 1.8f, pz), Quaternion.identity, new Vector3(0.3f, 2.8f, 0.3f)), Mat.WoodDark);
            mb.AddBoxMinMax(new Vector3(-0.8f, 3.2f, -0.8f), new Vector3(W + 0.8f, 3.5f, D + 0.8f), Mat.RoofRed);
            mb.AddBoxMinMax(new Vector3(W * 0.2f, 3.5f, D * 0.2f), new Vector3(W * 0.8f, 4.1f, D * 0.8f), Mat.RoofRed);
            mb.Build("Mesh", go.transform);
            var host = new ColliderHost("Colliders", go.transform, Layers.Default);
            host.AddMinMax(new Vector3(-0.5f, -1.5f, -0.5f), new Vector3(W + 0.5f, 0.4f, D + 0.5f));
            foreach (var px in new[] { 0.3f, W - 0.3f })
                foreach (var pz in new[] { 0.3f, D - 0.3f })
                    host.Add(new Vector3(px, 1.8f, pz), new Vector3(0.3f, 2.8f, 0.3f));
            host.AddMinMax(new Vector3(-0.8f, 3.2f, -0.8f), new Vector3(W + 0.8f, 4.1f, D + 0.8f));
            return go;
        }

        void AddSign()
        {
            bool high = spec.kind == BuildingKind.Apartment;
            float y = high ? layout.H - 1.6f : Mathf.Min(layout.fh * 0.92f, layout.H - 0.4f);
            if (spec.kind == BuildingKind.Pavilion) y = 2.9f;
            float boardW = Mathf.Min(spec.width * 0.8f, 1.2f + spec.sign.Length * 0.9f);
            var mb = new MeshBuilder();
            var holder = new GameObject("Sign");
            holder.transform.SetParent(transform, false);
            if (!high) mb.AddBox(new Vector3(spec.width * 0.5f, y, -0.12f), new Vector3(boardW, 0.9f, 0.12f), Mat.SignBoard);
            mb.Build("Board", holder.transform, false);

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(holder.transform, false);
            textGo.transform.localPosition = new Vector3(spec.width * 0.5f, y, -0.2f);
            var tm = textGo.AddComponent<TextMesh>();
            tm.text = spec.sign;
            tm.font = UIFactory.DefaultFont;
            tm.fontSize = 64;
            tm.characterSize = high ? 0.22f : 0.1f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = high ? new Color(0.25f, 0.3f, 0.35f) : Color.white;
            var mr = textGo.GetComponent<MeshRenderer>();
            if (tm.font != null) mr.sharedMaterial = tm.font.material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Generates the inside over a few frames.</summary>
        public IEnumerator Load()
        {
            if (detail != null || Loading) yield break;
            Loading = true;
            detail = new GameObject("Detail");
            detail.transform.SetParent(transform, false);
            if (spec.kind == BuildingKind.Pavilion)
            {
                // a supply crate under the roof
                LootContainer.Create(detail.transform, new Vector3(spec.width * 0.5f, 0.85f, spec.depth * 0.5f), new Vector3(1.0f, 0.9f, 0.7f), Mat.Green, $"{spec.id}:c0:0", "supply", "구호물자 상자");
                Loading = false;
                yield break;
            }
            var builder = new BuildingBuilder(spec, profile, layout, transform);
            var routine = builder.BuildDetail(detail);
            while (true)
            {
                bool more;
                try { more = routine.MoveNext(); }
                catch (System.Exception e)
                {
                    Debug.LogError($"[Survival] 건물 {spec.id} 생성 실패: {e}");
                    more = false;
                }
                if (!more) break;
                yield return routine.Current;
                if (detail == null) { Loading = false; yield break; } // unloaded while building
            }
            if (shell != null) shell.SetActive(false);
            Loading = false;
        }

        public void Unload()
        {
            if (detail != null) Destroy(detail);
            detail = null;
            Loading = false;
            if (shell != null) shell.SetActive(true);
        }
    }
}
