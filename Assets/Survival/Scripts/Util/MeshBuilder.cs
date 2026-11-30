using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Survival
{
    /// <summary>
    /// Collects many boxes / small meshes into one mesh with one sub-mesh per material,
    /// so a whole building or street block is a single draw object (fast on phones).
    /// </summary>
    public class MeshBuilder
    {
        readonly List<Vector3> verts = new List<Vector3>(1024);
        readonly List<Vector3> norms = new List<Vector3>(1024);
        readonly List<Vector2> uvs = new List<Vector2>(1024);
        readonly Dictionary<Mat, List<int>> subs = new Dictionary<Mat, List<int>>();
        readonly List<Mat> order = new List<Mat>();

        public int VertexCount => verts.Count;
        public bool IsEmpty => verts.Count == 0;

        List<int> Tris(Mat m)
        {
            if (!subs.TryGetValue(m, out var list))
            {
                list = new List<int>(256);
                subs[m] = list;
                order.Add(m);
            }
            return list;
        }

        public void AddBoxMinMax(Vector3 min, Vector3 max, Mat mat)
        {
            AddBox((min + max) * 0.5f, max - min, mat, Quaternion.identity);
        }

        public void AddBox(Vector3 center, Vector3 size, Mat mat) => AddBox(center, size, mat, Quaternion.identity);

        public void AddBox(Vector3 center, Vector3 size, Mat mat, Quaternion rot)
        {
            if (size.x <= 0.001f || size.y <= 0.001f || size.z <= 0.001f) return;
            Vector3 h = size * 0.5f;
            var tris = Tris(mat);
            // (normal, s, t) with Cross(s, t) == normal
            Face(center, rot, Vector3.right * h.x, Vector3.up * h.y, Vector3.forward * h.z, tris);
            Face(center, rot, Vector3.left * h.x, Vector3.forward * h.z, Vector3.up * h.y, tris);
            Face(center, rot, Vector3.up * h.y, Vector3.forward * h.z, Vector3.right * h.x, tris);
            Face(center, rot, Vector3.down * h.y, Vector3.right * h.x, Vector3.forward * h.z, tris);
            Face(center, rot, Vector3.forward * h.z, Vector3.right * h.x, Vector3.up * h.y, tris);
            Face(center, rot, Vector3.back * h.z, Vector3.up * h.y, Vector3.right * h.x, tris);
        }

        void Face(Vector3 c, Quaternion rot, Vector3 n, Vector3 s, Vector3 t, List<int> tris)
        {
            int i = verts.Count;
            Vector3 b = n;
            Vector3 p0 = b - s - t, p1 = b - s + t, p2 = b + s + t, p3 = b + s - t;
            Vector3 nn = rot * n.normalized;
            Vector3 sd = s.normalized, td = t.normalized;
            AddV(c, rot, p0, nn, sd, td);
            AddV(c, rot, p1, nn, sd, td);
            AddV(c, rot, p2, nn, sd, td);
            AddV(c, rot, p3, nn, sd, td);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
            tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
        }

        void AddV(Vector3 c, Quaternion rot, Vector3 local, Vector3 n, Vector3 sd, Vector3 td)
        {
            Vector3 world = c + rot * local;
            verts.Add(world);
            norms.Add(n);
            // planar UVs in metres (2 m per texture tile) so real textures can be added later
            uvs.Add(new Vector2(Vector3.Dot(world, rot * sd), Vector3.Dot(world, rot * td)) * 0.5f);
        }

        /// <summary>Appends a copy of a mesh (e.g. a low-poly sphere) transformed by a matrix.</summary>
        public void AddMesh(Mesh src, Matrix4x4 m, Mat mat)
        {
            var data = PrimitiveMeshes.Data(src);
            int baseIndex = verts.Count;
            for (int i = 0; i < data.v.Length; i++)
            {
                verts.Add(m.MultiplyPoint3x4(data.v[i]));
                norms.Add(m.MultiplyVector(data.n[i]).normalized);
                uvs.Add(data.uv.Length > i ? data.uv[i] : Vector2.zero);
            }
            var tris = Tris(mat);
            for (int i = 0; i < data.t.Length; i++) tris.Add(baseIndex + data.t[i]);
        }

        public Mesh BuildMesh(string name, out Material[] materials)
        {
            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = order.Count;
            materials = new Material[order.Count];
            for (int i = 0; i < order.Count; i++)
            {
                mesh.SetTriangles(subs[order[i]], i, false);
                materials[i] = MaterialLibrary.Get(order[i]);
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Creates a child GameObject that renders everything added so far.</summary>
        public GameObject Build(string name, Transform parent, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (IsEmpty) return go;
            var mesh = BuildMesh(name, out var mats);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        public void Clear()
        {
            verts.Clear(); norms.Clear(); uvs.Clear(); subs.Clear(); order.Clear();
        }
    }

    /// <summary>Adds many axis-aligned BoxColliders to a single GameObject (cheap static collision).</summary>
    public class ColliderHost
    {
        public readonly GameObject go;
        readonly Transform t;

        public ColliderHost(string name, Transform parent, int layer)
        {
            go = new GameObject(name);
            go.layer = layer;
            go.isStatic = true;
            t = go.transform;
            t.SetParent(parent, false);
        }

        /// <summary>Box given in the parent's local space (the host sits at the parent origin).</summary>
        public BoxCollider Add(Vector3 center, Vector3 size)
        {
            var bc = go.AddComponent<BoxCollider>();
            bc.center = center;
            bc.size = size;
            return bc;
        }

        public BoxCollider AddMinMax(Vector3 min, Vector3 max) => Add((min + max) * 0.5f, max - min);
    }

    /// <summary>Cached low-poly meshes for trees, wheels, zombie heads and items.</summary>
    public static class PrimitiveMeshes
    {
        public class MeshData { public Vector3[] v; public Vector3[] n; public Vector2[] uv; public int[] t; }

        static Mesh cube, sphere, cylinder;
        static readonly Dictionary<Mesh, MeshData> data = new Dictionary<Mesh, MeshData>();

        public static MeshData Data(Mesh m)
        {
            if (!data.TryGetValue(m, out var d))
            {
                d = new MeshData { v = m.vertices, n = m.normals, uv = m.uv, t = m.triangles };
                data[m] = d;
            }
            return d;
        }

        public static Mesh Cube
        {
            get
            {
                if (cube == null)
                {
                    var b = new MeshBuilder();
                    b.AddBox(Vector3.zero, Vector3.one, Mat.Concrete);
                    cube = b.BuildMesh("Cube", out _);
                }
                return cube;
            }
        }

        /// <summary>Unit-diameter sphere with flat-ish shading (8 x 6 segments).</summary>
        public static Mesh Sphere
        {
            get
            {
                if (sphere == null) sphere = MakeSphere(8, 6);
                return sphere;
            }
        }

        /// <summary>Cylinder of diameter 1 and height 1, centred at the origin.</summary>
        public static Mesh Cylinder
        {
            get
            {
                if (cylinder == null) cylinder = MakeCylinder(8);
                return cylinder;
            }
        }

        static Mesh MakeSphere(int seg, int rings)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float a = Mathf.PI * r / rings;
                for (int s = 0; s <= seg; s++)
                {
                    float b = 2f * Mathf.PI * s / seg;
                    var p = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                    v.Add(p * 0.5f); n.Add(p); uv.Add(new Vector2((float)s / seg, (float)r / rings));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    int i0 = r * (seg + 1) + s, i1 = i0 + seg + 1;
                    t.Add(i0); t.Add(i0 + 1); t.Add(i1);
                    t.Add(i1); t.Add(i0 + 1); t.Add(i1 + 1);
                }
            var m = new Mesh { name = "LowSphere" };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        static Mesh MakeCylinder(int seg)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            // sides
            for (int s = 0; s <= seg; s++)
            {
                float b = 2f * Mathf.PI * s / seg;
                var d = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                v.Add(d * 0.5f + Vector3.down * 0.5f); n.Add(d); uv.Add(new Vector2((float)s / seg, 0));
                v.Add(d * 0.5f + Vector3.up * 0.5f); n.Add(d); uv.Add(new Vector2((float)s / seg, 1));
            }
            for (int s = 0; s < seg; s++)
            {
                int i = s * 2;
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
                t.Add(i + 2); t.Add(i + 1); t.Add(i + 3);
            }
            // caps
            for (int cap = 0; cap < 2; cap++)
            {
                float y = cap == 0 ? 0.5f : -0.5f;
                var nn = cap == 0 ? Vector3.up : Vector3.down;
                int c = v.Count;
                v.Add(new Vector3(0, y, 0)); n.Add(nn); uv.Add(new Vector2(0.5f, 0.5f));
                for (int s = 0; s <= seg; s++)
                {
                    float b = 2f * Mathf.PI * s / seg;
                    v.Add(new Vector3(Mathf.Cos(b) * 0.5f, y, Mathf.Sin(b) * 0.5f)); n.Add(nn); uv.Add(new Vector2(0.5f + Mathf.Cos(b) * 0.5f, 0.5f + Mathf.Sin(b) * 0.5f));
                }
                for (int s = 0; s < seg; s++)
                {
                    if (cap == 0) { t.Add(c); t.Add(c + s + 2); t.Add(c + s + 1); }
                    else { t.Add(c); t.Add(c + s + 1); t.Add(c + s + 2); }
                }
            }
            var m = new Mesh { name = "LowCylinder" };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
