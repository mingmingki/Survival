using System.Collections.Generic;
using UnityEngine;

namespace Survival
{
    /// <summary>
    /// Shape of the land: flat city, mountains in the west (문수산, 애기봉, 가현산) and water
    /// on three sides (한강 north, 염하 west, 아라뱃길 south).
    /// </summary>
    public static class WorldShape
    {
        struct Mountain { public float x, z, r, h; public Mountain(float x, float z, float r, float h) { this.x = x; this.z = z; this.r = r; this.h = h; } }

        static readonly Mountain[] mountains =
        {
            new Mountain(-290, 225, 120, 62), // 문수산
            new Mountain(-215, 292, 58, 34),  // 애기봉
            new Mountain(-272, -300, 110, 48) // 가현산
        };

        // Only these areas may rise into hills; everything else stays flat for the city.
        public static readonly Area[] MountainZones =
        {
            new Area(-370, 68, -167, 306),
            new Area(-370, -358, -167, -247)
        };

        public const float NorthBank = 326f, WestBank = -358f, SouthBank = -360f, EastEdge = 385f;

        public static float Height(float x, float z)
        {
            float h = 0f;
            float mask = 0f;
            foreach (var zone in MountainZones)
            {
                if (!zone.Contains(x, z)) continue;
                float edge = Mathf.Min(Mathf.Min(x - zone.xMin, zone.xMax - x), Mathf.Min(z - zone.zMin, zone.zMax - z));
                mask = Mathf.Max(mask, Mathf.SmoothStep(0f, 1f, edge / 45f));
            }
            if (mask > 0f)
            {
                foreach (var m in mountains)
                {
                    float d = Mathf.Sqrt((x - m.x) * (x - m.x) + (z - m.z) * (z - m.z)) / m.r;
                    if (d >= 1f) continue;
                    float s = 0.5f * (1f + Mathf.Cos(Mathf.PI * d));
                    float noise = 0.8f + 0.4f * Mathf.PerlinNoise(x * 0.018f + 31f, z * 0.018f + 17f);
                    h = Mathf.Max(h, m.h * s * noise);
                }
                h *= mask;
            }
            // river banks slope down into the water
            float w = 0f;
            w = Mathf.Max(w, Mathf.Clamp01((z - (NorthBank - 2f)) / 10f));
            w = Mathf.Max(w, Mathf.Clamp01(((WestBank + 2f) - x) / 10f));
            w = Mathf.Max(w, Mathf.Clamp01(((SouthBank + 2f) - z) / 10f));
            if (w > 0f) h = Mathf.Lerp(h, -3.5f, w);
            return h;
        }

        public static bool IsFlat(Area a, float tolerance = 0.25f)
        {
            float[] xs = { a.xMin, (a.xMin + a.xMax) * 0.5f, a.xMax };
            float[] zs = { a.zMin, (a.zMin + a.zMax) * 0.5f, a.zMax };
            foreach (var x in xs) foreach (var z in zs) if (Mathf.Abs(Height(x, z)) > tolerance) return false;
            return true;
        }
    }

    public static class TerrainBuilder
    {
        const float Extent = 440f;
        const float Cell = 5f;
        const int CellsPerChunk = 44;

        public static void Build(Transform parent)
        {
            var root = new GameObject("Terrain");
            root.transform.SetParent(parent, false);
            int total = Mathf.RoundToInt(Extent * 2 / Cell);
            for (int cz = 0; cz < total; cz += CellsPerChunk)
                for (int cx = 0; cx < total; cx += CellsPerChunk)
                    BuildChunk(root.transform, cx, cz, Mathf.Min(CellsPerChunk, total - cx), Mathf.Min(CellsPerChunk, total - cz));
        }

        static void BuildChunk(Transform parent, int cx, int cz, int nx, int nz)
        {
            var verts = new List<Vector3>((nx + 1) * (nz + 1));
            var uvs = new List<Vector2>(verts.Capacity);
            for (int z = 0; z <= nz; z++)
                for (int x = 0; x <= nx; x++)
                {
                    float wx = -Extent + (cx + x) * Cell, wz = -Extent + (cz + z) * Cell;
                    verts.Add(new Vector3(wx, WorldShape.Height(wx, wz), wz));
                    uvs.Add(new Vector2(wx, wz) * 0.25f);
                }
            var grass = new List<int>(); var forest = new List<int>(); var sand = new List<int>();
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    int i0 = z * (nx + 1) + x, i1 = i0 + 1, i2 = i0 + nx + 1, i3 = i2 + 1;
                    float avg = (verts[i0].y + verts[i1].y + verts[i2].y + verts[i3].y) * 0.25f;
                    var list = avg > 2.5f ? forest : (avg < -0.15f ? sand : grass);
                    list.Add(i0); list.Add(i2); list.Add(i1);
                    list.Add(i1); list.Add(i2); list.Add(i3);
                }
            var mesh = new Mesh { name = "TerrainChunk" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            var mats = new List<Material>();
            var subs = new List<List<int>>();
            void Sub(List<int> l, Mat m) { if (l.Count > 0) { subs.Add(l); mats.Add(MaterialLibrary.Get(m)); } }
            Sub(grass, Mat.Grass); Sub(forest, Mat.GrassDark); Sub(sand, Mat.Sand);
            mesh.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject("Chunk");
            go.isStatic = true;
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats.ToArray();
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }
    }

    /// <summary>Street furniture, trees and cars, batched per 100 m chunk.</summary>
    public class PropBatcher
    {
        const float ChunkSize = 100f;
        readonly Transform parent;
        readonly Dictionary<Vector2Int, MeshBuilder> meshes = new Dictionary<Vector2Int, MeshBuilder>();
        readonly Dictionary<Vector2Int, ColliderHost> colliders = new Dictionary<Vector2Int, ColliderHost>();

        public PropBatcher(Transform parent) { this.parent = parent; }

        static Vector2Int Key(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / ChunkSize), Mathf.FloorToInt(p.z / ChunkSize));

        public MeshBuilder Mesh(Vector3 at)
        {
            var k = Key(at);
            if (!meshes.TryGetValue(k, out var mb)) { mb = new MeshBuilder(); meshes[k] = mb; }
            return mb;
        }

        public void Box(Vector3 center, Vector3 size, Mat m, float yaw = 0f, bool collide = true)
        {
            Mesh(center).AddBox(center, size, m, Quaternion.Euler(0, yaw, 0));
            if (collide)
            {
                // colliders stay axis aligned (close enough for props)
                bool swap = Mathf.Abs(Mathf.DeltaAngle(yaw, 90f)) < 45f || Mathf.Abs(Mathf.DeltaAngle(yaw, -90f)) < 45f;
                Collide(center, swap ? new Vector3(size.z, size.y, size.x) : size);
            }
        }

        public void BoxMinMax(Vector3 min, Vector3 max, Mat m, bool collide = true) => Box((min + max) * 0.5f, max - min, m, 0f, collide);

        public void Collide(Vector3 center, Vector3 size)
        {
            var k = Key(center);
            if (!colliders.TryGetValue(k, out var host)) { host = new ColliderHost($"PropColliders_{k.x}_{k.y}", parent, Layers.Default); colliders[k] = host; }
            host.Add(center, size);
        }

        public void Tree(Vector3 basePos, float scale, bool dark)
        {
            var mb = Mesh(basePos);
            float trunkH = 2.2f * scale;
            mb.AddMesh(PrimitiveMeshes.Cylinder, Matrix4x4.TRS(basePos + Vector3.up * trunkH * 0.5f, Quaternion.identity, new Vector3(0.3f * scale, trunkH, 0.3f * scale)), Mat.TreeTrunk);
            Mat leaves = dark ? Mat.LeavesDark : Mat.Leaves;
            mb.AddMesh(PrimitiveMeshes.Sphere, Matrix4x4.TRS(basePos + Vector3.up * (trunkH + 1.1f * scale), Quaternion.identity, new Vector3(2.8f, 2.6f, 2.8f) * scale), leaves);
            mb.AddMesh(PrimitiveMeshes.Sphere, Matrix4x4.TRS(basePos + Vector3.up * (trunkH + 2.3f * scale), Quaternion.identity, new Vector3(1.9f, 1.8f, 1.9f) * scale), leaves);
            Collide(basePos + Vector3.up * trunkH * 0.5f, new Vector3(0.35f * scale, trunkH, 0.35f * scale));
        }

        public void PineTree(Vector3 basePos, float scale)
        {
            var mb = Mesh(basePos);
            float trunkH = 1.6f * scale;
            mb.AddMesh(PrimitiveMeshes.Cylinder, Matrix4x4.TRS(basePos + Vector3.up * trunkH * 0.5f, Quaternion.identity, new Vector3(0.28f * scale, trunkH, 0.28f * scale)), Mat.TreeTrunk);
            for (int i = 0; i < 3; i++)
            {
                float s = (2.6f - i * 0.7f) * scale;
                mb.AddMesh(PrimitiveMeshes.Cylinder, Matrix4x4.TRS(basePos + Vector3.up * (trunkH + i * 1.2f * scale + 0.6f * scale), Quaternion.Euler(0, i * 20f, 0), new Vector3(s, 1.3f * scale, s)), Mat.LeavesDark);
            }
            Collide(basePos + Vector3.up * trunkH * 0.5f, new Vector3(0.35f * scale, trunkH, 0.35f * scale));
        }

        public void Car(Vector3 pos, float yaw, Mat color, bool bus = false)
        {
            var mb = Mesh(pos);
            var rot = Quaternion.Euler(0, yaw, 0);
            float len = bus ? 11f : 4.4f, wid = bus ? 2.5f : 1.8f, bodyH = bus ? 2.6f : 0.8f;
            mb.AddBox(pos + rot * new Vector3(0, 0.35f + bodyH * 0.5f, 0), new Vector3(wid, bodyH, len), color, rot);
            if (!bus)
            {
                mb.AddBox(pos + rot * new Vector3(0, 1.15f + 0.3f, -0.2f), new Vector3(wid * 0.9f, 0.6f, len * 0.5f), Mat.WindowDark, rot);
            }
            else
            {
                mb.AddBox(pos + rot * new Vector3(0, 2.0f, 0), new Vector3(wid + 0.04f, 0.9f, len * 0.9f), Mat.WindowDark, rot);
            }
            float wz = len * 0.32f, wx = wid * 0.5f;
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                    mb.AddMesh(PrimitiveMeshes.Cylinder, Matrix4x4.TRS(pos + rot * new Vector3(sx * wx, 0.35f, sz * wz), rot * Quaternion.Euler(0, 0, 90), new Vector3(0.7f, 0.25f, 0.7f)), Mat.Black);
            bool alongX = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.7f;
            float h = bus ? 3.0f : 1.6f;
            Collide(pos + Vector3.up * h * 0.5f, alongX ? new Vector3(len, h, wid) : new Vector3(wid, h, len));
        }

        public void StreetLight(Vector3 pos, float yaw)
        {
            var mb = Mesh(pos);
            var rot = Quaternion.Euler(0, yaw, 0);
            mb.AddMesh(PrimitiveMeshes.Cylinder, Matrix4x4.TRS(pos + Vector3.up * 3.5f, Quaternion.identity, new Vector3(0.16f, 7f, 0.16f)), Mat.MetalDark);
            mb.AddBox(pos + Vector3.up * 7f + rot * new Vector3(0, 0, 0.9f), new Vector3(0.12f, 0.12f, 1.8f), Mat.MetalDark, rot);
            mb.AddBox(pos + Vector3.up * 6.9f + rot * new Vector3(0, 0, 1.7f), new Vector3(0.3f, 0.12f, 0.6f), Mat.White, rot);
            Collide(pos + Vector3.up * 1.5f, new Vector3(0.25f, 3f, 0.25f));
        }

        public void Build()
        {
            foreach (var kv in meshes)
            {
                var go = kv.Value.Build($"Props_{kv.Key.x}_{kv.Key.y}", parent);
                go.isStatic = true;
            }
            meshes.Clear();
        }
    }
}
