using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Survival
{
    /// <summary>
    /// Floor plan of one building, in its local space: x = width (left to right seen from the
    /// street), z = depth (front at z = 0, back at z = D), y = up. The staircase core sits at
    /// the back; rooms form a grid and every inside wall has a doorway so all rooms connect.
    /// </summary>
    public class BuildingLayout
    {
        public const float T = 0.2f;          // exterior wall thickness
        public const float Landing = 1.3f;    // stair landing depth
        public const float StairInner = 2.8f; // two flights (1.3 each) + 0.2 divider
        public const float HousingH = 2.6f;   // stair house on the roof

        public float W, D, H, fh, rise, run;
        public int floors, topLevel;
        public bool hasCore;
        public float cx0, cx1, cz0, ix0, zA, zB;
        public readonly List<float> xs = new List<float>();
        public readonly List<float> zs = new List<float>();
        public int coreCol = -1, coreRow = -1;
        public CorePos corePos;

        public BuildingLayout(BuildingSpec s, BuildingProfile p)
        {
            W = s.width; D = s.depth; fh = p.fh; floors = s.floors; H = floors * fh;
            corePos = p.core;
            hasCore = p.core != CorePos.None;
            rise = fh * 0.5f;
            run = Mathf.Max(2.8f, rise / Mathf.Tan(33f * Mathf.Deg2Rad));
            topLevel = hasCore ? (p.roofAccess ? floors : floors - 1) : 0;

            var bx = new List<float> { T, W - T };
            var bz = new List<float> { T, D - T };
            if (hasCore)
            {
                float innerDepth = Landing + run + Landing;
                cz0 = D - T - innerDepth - 0.1f;
                if (p.core == CorePos.BackLeft)
                {
                    cx0 = T; ix0 = T; cx1 = T + StairInner + 0.1f;
                }
                else
                {
                    cx0 = W * 0.5f - StairInner * 0.5f - 0.1f;
                    cx1 = W * 0.5f + StairInner * 0.5f + 0.1f;
                    ix0 = cx0 + 0.1f;
                    bx.Add(cx0);
                }
                bx.Add(cx1);
                bz.Add(cz0);
                zA = cz0 + 0.1f + Landing;
                zB = zA + run;
            }
            bx.Sort(); bz.Sort();
            Subdivide(bx, xs, p.roomTarget, (a, b) => hasCore && a >= cx0 - 0.01f && b <= cx1 + 0.01f);
            Subdivide(bz, zs, p.roomTarget, (a, b) => hasCore && a >= cz0 - 0.01f);
            if (hasCore)
            {
                for (int i = 0; i < xs.Count - 1; i++) if (Mathf.Abs(xs[i] - cx0) < 0.02f) coreCol = i;
                coreRow = zs.Count - 2;
            }
        }

        static void Subdivide(List<float> lines, List<float> outLines, float target, System.Func<float, float, bool> keep)
        {
            outLines.Add(lines[0]);
            for (int i = 0; i < lines.Count - 1; i++)
            {
                float a = lines[i], b = lines[i + 1];
                if (!keep(a, b))
                {
                    int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / target));
                    for (int k = 1; k < n; k++) outLines.Add(a + (b - a) * k / n);
                }
                outLines.Add(b);
            }
        }

        public int Cols => xs.Count - 1;
        public int Rows => zs.Count - 1;
        public bool IsCore(int i, int j) => hasCore && i == coreCol && j == coreRow;
        public Area Cell(int i, int j) => new Area(xs[i], zs[j], xs[i + 1], zs[j + 1]);
        public Area StairHole => new Area(ix0, zA, ix0 + StairInner, D - T);
        public Area CoreArea => new Area(cx0, cz0, cx1, D - T);
        public float StairDoorX => ix0 + StairInner * 0.5f;
    }

    struct Opening
    {
        public float c, w, bottom, top;
        public bool glass;
        public Opening(float c, float w, float b, float t, bool g) { this.c = c; this.w = w; bottom = b; top = t; glass = g; }
    }

    /// <summary>Builds the meshes, colliders, doors, furniture and loot of one building.</summary>
    public class BuildingBuilder
    {
        readonly BuildingSpec s;
        readonly BuildingProfile p;
        readonly BuildingLayout L;
        readonly Rng rng;
        readonly Transform root;
        MeshBuilder mb;
        ColliderHost col, glassCol;
        int containerCounter;
        Mat glassMat;
        Mat wallMat;

        public BuildingBuilder(BuildingSpec spec, BuildingProfile profile, BuildingLayout layout, Transform root)
        {
            s = spec; p = profile; L = layout; this.root = root;
            rng = new Rng(spec.seed);
            glassMat = p.see_through ? Mat.Greenhouse : Mat.Glass;
            wallMat = p.see_through ? Mat.Greenhouse : p.wall;
        }

        // ------------------------------------------------------------------ far version
        /// <summary>Cheap version seen from far away: solid body with dark window bands.</summary>
        public static GameObject BuildShell(BuildingSpec s, BuildingProfile p, BuildingLayout L, Transform parent)
        {
            var mb = new MeshBuilder();
            var go = new GameObject("Shell");
            go.transform.SetParent(parent, false);
            float W = L.W, D = L.D, H = L.H;
            Mat wall = p.see_through ? Mat.Greenhouse : p.wall;
            mb.AddBoxMinMax(new Vector3(0, -0.3f, 0), new Vector3(W, H, D), wall);
            if (p.windows)
            {
                float top = Mathf.Min(p.windowTop, L.fh - 0.3f);
                for (int f = 0; f < L.floors; f++)
                {
                    float y0 = f * L.fh + (f == 0 && p.storefront ? 0.35f : p.windowSill);
                    float y1 = f * L.fh + top;
                    if (y1 <= y0) continue;
                    mb.AddBoxMinMax(new Vector3(0.5f, y0, -0.04f), new Vector3(W - 0.5f, y1, 0.02f), Mat.WindowDark);
                    mb.AddBoxMinMax(new Vector3(0.5f, y0, D - 0.02f), new Vector3(W - 0.5f, y1, D + 0.04f), Mat.WindowDark);
                    mb.AddBoxMinMax(new Vector3(-0.04f, y0, 0.5f), new Vector3(0.02f, y1, D - 0.5f), Mat.WindowDark);
                    mb.AddBoxMinMax(new Vector3(W - 0.02f, y0, 0.5f), new Vector3(W + 0.04f, y1, D - 0.5f), Mat.WindowDark);
                }
            }
            AddFacadeExtras(mb, s, p, L, false);
            if (L.hasCore && L.topLevel == L.floors)
            {
                float hx0 = L.corePos == CorePos.BackLeft ? 0 : L.cx0 - 0.1f;
                mb.AddBoxMinMax(new Vector3(hx0, H, L.cz0 - 0.1f), new Vector3(L.cx1 + 0.1f, H + BuildingLayout.HousingH + 0.2f, D), wall);
            }
            mb.Build("Mesh", go.transform);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(W * 0.5f, H * 0.5f, D * 0.5f);
            bc.size = new Vector3(W, H, D);
            return go;
        }

        /// <summary>Roof, parapet, floor bands and the stair house: shared by both versions.</summary>
        static void AddFacadeExtras(MeshBuilder mb, BuildingSpec s, BuildingProfile p, BuildingLayout L, bool detail)
        {
            float W = L.W, D = L.D, H = L.H;
            if (!p.see_through)
            {
                // the detailed version has a real roof slab (with the stair hole) instead
                if (!detail) mb.AddBoxMinMax(new Vector3(-0.05f, H - 0.05f, -0.05f), new Vector3(W + 0.05f, H + 0.05f, D + 0.05f), p.roof);
                for (int f = 1; f < L.floors; f++)
                {
                    float y = f * L.fh;
                    mb.AddBoxMinMax(new Vector3(-0.06f, y - 0.22f, -0.06f), new Vector3(W + 0.06f, y + 0.02f, 0.0f), p.accent);
                }
                if (p.parapet)
                {
                    mb.AddBoxMinMax(new Vector3(0, H, 0), new Vector3(W, H + 1f, 0.2f), p.accent);
                    mb.AddBoxMinMax(new Vector3(0, H, D - 0.2f), new Vector3(W, H + 1f, D), p.accent);
                    mb.AddBoxMinMax(new Vector3(0, H, 0.2f), new Vector3(0.2f, H + 1f, D - 0.2f), p.accent);
                    mb.AddBoxMinMax(new Vector3(W - 0.2f, H, 0.2f), new Vector3(W, H + 1f, D - 0.2f), p.accent);
                }
            }
            else
            {
                // greenhouse: curved-looking roof ridge
                mb.AddBoxMinMax(new Vector3(-0.05f, H - 0.05f, -0.05f), new Vector3(W + 0.05f, H + 0.05f, D + 0.05f), Mat.Greenhouse);
                mb.AddBoxMinMax(new Vector3(W * 0.25f, H, 0), new Vector3(W * 0.75f, H + 0.5f, D), Mat.Greenhouse);
            }
        }

        // ------------------------------------------------------------------ near version
        /// <summary>Full building with walls, windows, floors, stairs, rooms and loot. Runs over several frames.</summary>
        public IEnumerator BuildDetail(GameObject detailRoot)
        {
            mb = new MeshBuilder();
            col = new ColliderHost("Colliders", detailRoot.transform, Layers.Default);
            glassCol = new ColliderHost("GlassColliders", detailRoot.transform, Layers.Glass);

            AddFacadeExtras(mb, s, p, L, true);
            BuildSlabs();
            if (L.hasCore) BuildCoreStatic(detailRoot.transform);
            yield return null;

            for (int f = 0; f < L.floors; f++)
            {
                var clear = new List<Area>();
                BuildExteriorFloor(f, detailRoot.transform, clear);
                if (L.hasCore) BuildCoreFloor(f, detailRoot.transform, clear);
                bool open = f == 0 ? p.groundOpen : p.upperOpen;
                if (!open) BuildPartitions(f, detailRoot.transform, clear);
                FurnishFloor(f, open, detailRoot.transform, clear);
                if (f % 2 == 1) yield return null;
            }
            if (L.hasCore && L.topLevel == L.floors) BuildCoreFloor(L.floors, detailRoot.transform, new List<Area>());
            RoofClutter();

            var meshGo = mb.Build("Mesh", detailRoot.transform);
            meshGo.isStatic = true;
            mb = null;
        }

        void Solid(Vector3 min, Vector3 max, Mat m)
        {
            mb.AddBoxMinMax(min, max, m);
            col.AddMinMax(min, max);
        }

        void BuildSlabs()
        {
            float W = L.W, D = L.D, T = BuildingLayout.T;
            Solid(new Vector3(0, -0.25f, 0), new Vector3(W, 0, D), p.floor);
            for (int f = 1; f <= L.floors; f++)
            {
                bool roof = f == L.floors;
                float y = f * L.fh;
                var r = roof ? new Area(0, 0, W, D) : new Area(T, T, W - T, D - T);
                bool hole = L.hasCore && f <= L.topLevel;
                Mat m = roof ? p.roof : p.floor;
                if (!hole)
                {
                    Solid(new Vector3(r.xMin, y - 0.2f, r.zMin), new Vector3(r.xMax, y, r.zMax), m);
                    continue;
                }
                var h = L.StairHole;
                if (h.xMin > r.xMin) Solid(new Vector3(r.xMin, y - 0.2f, r.zMin), new Vector3(h.xMin, y, r.zMax), m);
                if (r.xMax > h.xMax) Solid(new Vector3(h.xMax, y - 0.2f, r.zMin), new Vector3(r.xMax, y, r.zMax), m);
                if (h.zMin > r.zMin) Solid(new Vector3(h.xMin, y - 0.2f, r.zMin), new Vector3(h.xMax, y, h.zMin), m);
                if (r.zMax > h.zMax) Solid(new Vector3(h.xMin, y - 0.2f, h.zMax), new Vector3(h.xMax, y, r.zMax), m);
            }
        }

        // Exterior walls for one floor, with windows, shop fronts and entrance doors.
        void BuildExteriorFloor(int f, Transform parent, List<Area> clear)
        {
            float W = L.W, D = L.D, T = BuildingLayout.T, fh = L.fh;
            float y0 = f * fh;
            float yb = f == 0 ? -0.3f : y0;
            float height = fh + (y0 - yb);
            float lift = y0 - yb; // openings are measured from the floor, walls start lower on the ground floor

            int entranceCol = -1, backDoorCol = -1;
            if (f == 0)
            {
                float best = float.MaxValue;
                for (int i = 0; i < L.Cols; i++)
                {
                    if (L.IsCore(i, 0)) continue;
                    float c = (L.xs[i] + L.xs[i + 1]) * 0.5f;
                    float d = Mathf.Abs(c - W * 0.5f);
                    if (d < best) { best = d; entranceCol = i; }
                }
                if (rng.Chance(0.6f))
                {
                    var cand = new List<int>();
                    for (int i = 0; i < L.Cols; i++) if (!L.IsCore(i, L.Rows - 1) && L.xs[i + 1] - L.xs[i] > 1.8f) cand.Add(i);
                    if (cand.Count > 0) backDoorCol = rng.Pick(cand);
                }
            }

            float winTop = Mathf.Min(p.windowTop, fh - 0.3f);
            float sill = Mathf.Min(p.windowSill, winTop - 0.4f);

            // front and back (walls along x)
            for (int side = 0; side < 2; side++)
            {
                bool front = side == 0;
                int row = front ? 0 : L.Rows - 1;
                var ops = new List<Opening>();
                for (int i = 0; i < L.Cols; i++)
                {
                    float a = L.xs[i], b = L.xs[i + 1], len = b - a, c = (a + b) * 0.5f;
                    if (f == 0 && ((front && i == entranceCol) || (!front && i == backDoorCol)))
                    {
                        float dw = front && p.storefront ? 1.6f : 1.2f;
                        dw = Mathf.Min(dw, len - 0.3f);
                        ops.Add(new Opening(c, dw, 0, 2.25f, false));
                        float zWall = front ? 0f : D;
                        clear.Add(new Area(c - dw * 0.5f - 0.3f, zWall - 1.5f, c + dw * 0.5f + 0.3f, zWall + 1.5f));
                        float hz = front ? T * 0.5f : D - T * 0.5f;
                        var door = Door.Create(parent, new Vector3(c - dw * 0.5f, 0, hz), false, dw, 2.2f, DoorId(f, side, i), !rng.Chance(p.closedChance), p.door);
                        continue;
                    }
                    AddWindowOpenings(ops, f, front && f == 0 && p.storefront && !L.IsCore(i, row), a, len, sill, winTop);
                }
                float zMin = front ? 0 : D - T, zMax = front ? T : D;
                WallAlongX(zMin, zMax, 0, W, yb, height, lift, ops, wallMat);
            }
            // left and right (walls along z)
            for (int side = 0; side < 2; side++)
            {
                bool left = side == 0;
                var ops = new List<Opening>();
                for (int j = 0; j < L.Rows; j++)
                {
                    float a = L.zs[j], b = L.zs[j + 1];
                    AddWindowOpenings(ops, f, false, a, b - a, sill, winTop);
                }
                float xMin = left ? 0 : W - T, xMax = left ? T : W;
                WallAlongZ(xMin, xMax, T, D - T, yb, height, lift, ops, wallMat);
            }
        }

        void AddWindowOpenings(List<Opening> ops, int f, bool storefront, float a, float len, float sill, float top)
        {
            if (!p.windows || len < 1.6f) return;
            if (storefront)
            {
                ops.Add(new Opening(a + len * 0.5f, len - 0.9f, 0.35f, Mathf.Min(2.7f, L.fh - 0.35f), true));
                return;
            }
            int k = Mathf.Max(1, Mathf.FloorToInt(len / 3.2f));
            float ww = Mathf.Min(1.5f, len / k - 0.7f);
            if (ww < 0.6f) return;
            for (int m = 0; m < k; m++) ops.Add(new Opening(a + len / k * (m + 0.5f), ww, sill, top, true));
        }

        void WallAlongX(float z0, float z1, float xA, float xB, float yb, float height, float lift, List<Opening> ops, Mat m)
        {
            ops.Sort((u, v) => u.c.CompareTo(v.c));
            float cur = xA, yTop = yb + height, zc = (z0 + z1) * 0.5f;
            foreach (var o in ops)
            {
                float l = Mathf.Max(xA, o.c - o.w * 0.5f), r = Mathf.Min(xB, o.c + o.w * 0.5f);
                if (l > cur) Solid(new Vector3(cur, yb, z0), new Vector3(l, yTop, z1), m);
                float ob = yb + lift + o.bottom, ot = yb + lift + o.top;
                if (ob > yb + 0.01f) Solid(new Vector3(l, yb, z0), new Vector3(r, ob, z1), m);
                if (ot < yTop - 0.01f) Solid(new Vector3(l, ot, z0), new Vector3(r, yTop, z1), m);
                if (o.glass)
                {
                    var gmin = new Vector3(l, ob, zc - 0.02f); var gmax = new Vector3(r, ot, zc + 0.02f);
                    mb.AddBoxMinMax(gmin, gmax, glassMat);
                    glassCol.AddMinMax(gmin, gmax);
                }
                cur = Mathf.Max(cur, r);
            }
            if (xB > cur) Solid(new Vector3(cur, yb, z0), new Vector3(xB, yTop, z1), m);
        }

        void WallAlongZ(float x0, float x1, float zA, float zB, float yb, float height, float lift, List<Opening> ops, Mat m)
        {
            ops.Sort((u, v) => u.c.CompareTo(v.c));
            float cur = zA, yTop = yb + height, xc = (x0 + x1) * 0.5f;
            foreach (var o in ops)
            {
                float l = Mathf.Max(zA, o.c - o.w * 0.5f), r = Mathf.Min(zB, o.c + o.w * 0.5f);
                if (l > cur) Solid(new Vector3(x0, yb, cur), new Vector3(x1, yTop, l), m);
                float ob = yb + lift + o.bottom, ot = yb + lift + o.top;
                if (ob > yb + 0.01f) Solid(new Vector3(x0, yb, l), new Vector3(x1, ob, r), m);
                if (ot < yTop - 0.01f) Solid(new Vector3(x0, ot, l), new Vector3(x1, yTop, r), m);
                if (o.glass)
                {
                    var gmin = new Vector3(xc - 0.02f, ob, l); var gmax = new Vector3(xc + 0.02f, ot, r);
                    mb.AddBoxMinMax(gmin, gmax, glassMat);
                    glassCol.AddMinMax(gmin, gmax);
                }
                cur = Mathf.Max(cur, r);
            }
            if (zB > cur) Solid(new Vector3(x0, yb, cur), new Vector3(x1, yTop, zB), m);
        }

        string DoorId(int f, int a, int b) => $"{s.id}:d{f}:{a}:{b}";

        // ------------------------------------------------------------------ stairs
        /// <summary>Parts of the staircase that span the whole height.</summary>
        void BuildCoreStatic(Transform parent)
        {
            float H = L.H, D = L.D, T = BuildingLayout.T;
            float top = L.topLevel == L.floors ? H + BuildingLayout.HousingH : H;
            // side walls of the stairwell
            Solid(new Vector3(L.cx1 - 0.1f, -0.3f, L.cz0 - 0.1f), new Vector3(L.cx1 + 0.1f, top, D - T), Mat.Concrete);
            if (L.corePos == CorePos.BackCenter)
                Solid(new Vector3(L.cx0 - 0.1f, -0.3f, L.cz0 - 0.1f), new Vector3(L.cx0 + 0.1f, top, D - T), Mat.Concrete);
            // divider between the up and down flights
            float divTop = L.topLevel * L.fh + 1.1f;
            Solid(new Vector3(L.ix0 + 1.3f, 0, L.zA), new Vector3(L.ix0 + 1.5f, divTop, L.zB), Mat.Concrete);

            // flights
            for (int f = 0; f < L.topLevel; f++)
            {
                float y = f * L.fh;
                Flight(parent, L.ix0, L.ix0 + 1.3f, L.zA, y, L.zB, y + L.rise);
                Solid(new Vector3(L.ix0, y + L.rise - 0.2f, L.zB), new Vector3(L.ix0 + BuildingLayout.StairInner, y + L.rise, D - T), Mat.Concrete);
                Flight(parent, L.ix0 + 1.5f, L.ix0 + BuildingLayout.StairInner, L.zB, y + L.rise, L.zA, y + L.fh);
            }
            // railing so nobody falls into the stairwell from the top landing
            float ty = L.topLevel * L.fh;
            Solid(new Vector3(L.ix0, ty, L.zA - 0.05f), new Vector3(L.ix0 + 1.3f, ty + 1.0f, L.zA + 0.05f), Mat.Metal);

            // stair house on the roof
            if (L.topLevel == L.floors)
            {
                float hh = BuildingLayout.HousingH;
                float hx0 = L.corePos == CorePos.BackLeft ? 0 : L.cx0 - 0.1f;
                float hx1 = L.cx1 + 0.1f;
                Solid(new Vector3(hx0, H, D - T), new Vector3(hx1, H + hh, D), p.wall);
                if (L.corePos == CorePos.BackLeft) Solid(new Vector3(0, H, L.cz0 - 0.1f), new Vector3(T, H + hh, D - T), p.wall);
                Solid(new Vector3(hx0, H + hh, L.cz0 - 0.1f), new Vector3(hx1, H + hh + 0.2f, D), p.roof);
            }
        }

        /// <summary>One flight of stairs: visual steps plus a smooth ramp collider.</summary>
        void Flight(Transform parent, float x0, float x1, float zStart, float yStart, float zEnd, float yEnd)
        {
            float rise = yEnd - yStart;
            int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(rise) / 0.19f));
            for (int i = 0; i < n; i++)
            {
                float za = Mathf.Lerp(zStart, zEnd, (float)i / n), zb = Mathf.Lerp(zStart, zEnd, (float)(i + 1) / n);
                float yt = yStart + rise * (i + 1) / n;
                mb.AddBoxMinMax(new Vector3(x0, yt - 0.22f, Mathf.Min(za, zb)), new Vector3(x1, yt, Mathf.Max(za, zb)), Mat.Concrete);
            }
            // ramp collider (rotated) so walking up feels smooth and the navmesh connects floors
            float dz = zEnd - zStart;
            float len = Mathf.Sqrt(dz * dz + rise * rise);
            float angle = Mathf.Atan2(rise, Mathf.Abs(dz)) * Mathf.Rad2Deg;
            var rot = dz > 0 ? Quaternion.Euler(-angle, 0, 0) : Quaternion.Euler(angle, 0, 0);
            var mid = new Vector3((x0 + x1) * 0.5f, (yStart + yEnd) * 0.5f, (zStart + zEnd) * 0.5f);
            var ramp = new GameObject("Ramp");
            ramp.isStatic = true;
            ramp.transform.SetParent(parent, false);
            ramp.transform.localRotation = rot;
            ramp.transform.localPosition = mid - rot * Vector3.up * 0.08f;
            var bc = ramp.AddComponent<BoxCollider>();
            bc.size = new Vector3(x1 - x0, 0.16f, len + 0.05f);
        }

        /// <summary>The stairwell's front wall (with its doorway) on floor f, or on the roof.</summary>
        void BuildCoreFloor(int f, Transform parent, List<Area> clear)
        {
            float y = f * L.fh;
            bool roof = f == L.floors;
            float h = roof ? BuildingLayout.HousingH : L.fh;
            float x0 = L.corePos == CorePos.BackLeft ? 0f : L.cx0 - 0.1f;
            float x1 = L.cx1 + 0.1f;
            float dc = L.StairDoorX, dw = 1.2f;
            var ops = new List<Opening> { new Opening(dc, dw, 0, 2.15f, false) };
            WallAlongX(L.cz0 - 0.1f, L.cz0 + 0.1f, x0, x1, y, h, 0, ops, Mat.Concrete);
            clear.Add(new Area(dc - dw * 0.5f - 0.3f, L.cz0 - 1.6f, dc + dw * 0.5f + 0.3f, L.cz0 + 1.6f));
            if (rng.Chance(0.35f))
                Door.Create(parent, new Vector3(dc - dw * 0.5f, y, L.cz0), false, dw - 0.05f, 2.1f, DoorId(f, 9, 9), rng.Chance(0.5f), Mat.MetalDark);
        }

        // ------------------------------------------------------------------ rooms
        void BuildPartitions(int f, Transform parent, List<Area> clear)
        {
            float y = f * L.fh, h = L.fh;
            const float half = 0.06f, dw = 1.2f;
            // walls on vertical grid lines (along z)
            for (int i = 1; i < L.Cols; i++)
            {
                float x = L.xs[i];
                for (int j = 0; j < L.Rows; j++)
                {
                    if (L.IsCore(i - 1, j) || L.IsCore(i, j)) continue;
                    float a = L.zs[j], b = L.zs[j + 1], c = (a + b) * 0.5f;
                    if (b - a < 1.5f || rng.Chance(0.12f)) continue;
                    var ops = new List<Opening> { new Opening(c, dw, 0, 2.15f, false) };
                    WallAlongZ(x - half, x + half, a, b, y, h, 0, ops, p.wall);
                    clear.Add(new Area(x - 1.4f, c - dw * 0.5f - 0.3f, x + 1.4f, c + dw * 0.5f + 0.3f));
                    if (rng.Chance(p.doorChance))
                        Door.Create(parent, new Vector3(x, y, c - dw * 0.5f), true, dw - 0.05f, 2.1f, DoorId(f, 100 + i, j), !rng.Chance(p.closedChance), p.door);
                }
            }
            // walls on horizontal grid lines (along x)
            for (int j = 1; j < L.Rows; j++)
            {
                float z = L.zs[j];
                for (int i = 0; i < L.Cols; i++)
                {
                    if (L.IsCore(i, j - 1) || L.IsCore(i, j)) continue;
                    float a = L.xs[i], b = L.xs[i + 1], c = (a + b) * 0.5f;
                    if (b - a < 1.5f || rng.Chance(0.12f)) continue;
                    var ops = new List<Opening> { new Opening(c, dw, 0, 2.15f, false) };
                    WallAlongX(z - half, z + half, a, b, y, h, 0, ops, p.wall);
                    clear.Add(new Area(c - dw * 0.5f - 0.3f, z - 1.4f, c + dw * 0.5f + 0.3f, z + 1.4f));
                    if (rng.Chance(p.doorChance))
                        Door.Create(parent, new Vector3(c - dw * 0.5f, y, z), false, dw - 0.05f, 2.1f, DoorId(f, i, 200 + j), !rng.Chance(p.closedChance), p.door);
                }
            }
        }

        void FurnishFloor(int f, bool open, Transform parent, List<Area> clear)
        {
            float y = f * L.fh;
            var roles = f == 0 ? p.groundRoles : p.upperRoles;
            var blocked = new List<Area>(clear);
            if (L.hasCore) blocked.Add(new Area(L.cx0 - 0.2f, L.cz0 - 0.2f, L.cx1 + 0.2f, L.D));
            float T = BuildingLayout.T;

            if (f == 0 && s.groundRole >= 0) roles = new[] { (RoomRole)s.groundRole };
            if (open)
            {
                var room = new Area(T + 0.05f, T + 0.05f, L.W - T - 0.05f, L.D - T - 0.05f);
                FurnishRoom(room, rng.Pick(roles), y, blocked, parent, f);
            }
            else
            {
                for (int i = 0; i < L.Cols; i++)
                    for (int j = 0; j < L.Rows; j++)
                    {
                        if (L.IsCore(i, j)) continue;
                        var cell = L.Cell(i, j).Inset(0.08f);
                        var role = rng.Pick(roles);
                        bool homeLike = System.Array.IndexOf(roles, RoomRole.Bathroom) >= 0;
                        if (homeLike && Mathf.Min(cell.Width, cell.Depth) < 2.9f) role = RoomRole.Bathroom;
                        else if (role == RoomRole.Bathroom && Mathf.Min(cell.Width, cell.Depth) > 3.4f) role = RoomRole.Bedroom;
                        FurnishRoom(cell, role, y, blocked, parent, f);
                    }
            }

            // a few items lying around
            int n = rng.Chance(0.45f) ? (rng.Chance(0.3f) ? 2 : 1) : 0;
            for (int k = 0; k < n; k++)
            {
                for (int attempt = 0; attempt < 6; attempt++)
                {
                    float x = rng.Range(T + 0.6f, L.W - T - 0.6f), z = rng.Range(T + 0.6f, L.D - T - 0.6f);
                    var spot = new Area(x - 0.3f, z - 0.3f, x + 0.3f, z + 0.3f);
                    bool bad = false;
                    foreach (var b in blocked) if (b.Overlaps(spot)) { bad = true; break; }
                    if (bad) continue;
                    var item = LootTables.RollSingle(p.floorLoot, new System.Random(rng.NextSeed()));
                    ItemPickup.Create(parent, new Vector3(x, y + 0.02f, z), true, item.id, item.count, -1, $"{s.id}:p{f}:{k}");
                    break;
                }
            }
        }

        void FurnishRoom(Area room, RoomRole role, float y, List<Area> blocked, Transform parent, int f)
        {
            var wallItems = Furniture.WallItems(role);
            int repeats = room.Width * room.Depth > 45f ? 2 : 1;
            for (int rep = 0; rep < repeats; rep++)
                foreach (var def in wallItems)
                    TryPlaceAgainstWall(def, room, y, blocked, parent, f);

            var centre = Furniture.CentreItem(role);
            if (centre == null) return;
            if (Furniture.CentreIsGrid(role))
            {
                float aisle = role == RoomRole.Store || role == RoomRole.Market ? 2.0f : 1.3f;
                var inner = room.Inset(1.5f);
                if (inner.Width < centre.w || inner.Depth < centre.d) return;
                for (float x = inner.xMin; x + centre.w <= inner.xMax; x += centre.w + 1.3f)
                    for (float z = inner.zMin; z + centre.d <= inner.zMax; z += centre.d + aisle)
                    {
                        var r = new Area(x, z, x + centre.w, z + centre.d);
                        if (Hits(r, blocked, 0.15f)) continue;
                        Place(centre, r, y, parent, f);
                        blocked.Add(r);
                    }
            }
            else
            {
                var c = room.Center;
                var r = new Area(c.x - centre.w * 0.5f, c.y - centre.d * 0.5f, c.x + centre.w * 0.5f, c.y + centre.d * 0.5f);
                if (room.Width > centre.w + 2f && room.Depth > centre.d + 2f && !Hits(r, blocked, 0.3f))
                {
                    Place(centre, r, y, parent, f);
                    blocked.Add(r);
                }
            }
        }

        void TryPlaceAgainstWall(FurnitureDef def, Area room, float y, List<Area> blocked, Transform parent, int f)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                int side = rng.Range(0, 4);
                float len = side < 2 ? room.Width : room.Depth;
                if (def.w > len - 0.2f) continue;
                float off;
                float roll = rng.Value;
                if (roll < 0.25f) off = 0.1f;
                else if (roll < 0.5f) off = len - def.w - 0.1f;
                else off = rng.Range(0.1f, len - def.w - 0.1f);
                Area r;
                switch (side)
                {
                    case 0: r = new Area(room.xMin + off, room.zMin + 0.02f, room.xMin + off + def.w, room.zMin + 0.02f + def.d); break;
                    case 1: r = new Area(room.xMin + off, room.zMax - 0.02f - def.d, room.xMin + off + def.w, room.zMax - 0.02f); break;
                    case 2: r = new Area(room.xMin + 0.02f, room.zMin + off, room.xMin + 0.02f + def.d, room.zMin + off + def.w); break;
                    default: r = new Area(room.xMax - 0.02f - def.d, room.zMin + off, room.xMax - 0.02f, room.zMin + off + def.w); break;
                }
                if (r.xMin < room.xMin - 0.01f || r.xMax > room.xMax + 0.01f || r.zMin < room.zMin - 0.01f || r.zMax > room.zMax + 0.01f) continue;
                if (Hits(r, blocked, 0.1f)) continue;
                Place(def, r, y, parent, f);
                blocked.Add(r);
                return;
            }
        }

        static bool Hits(Area r, List<Area> blocked, float pad)
        {
            foreach (var b in blocked) if (b.Overlaps(r, pad)) return true;
            return false;
        }

        void Place(FurnitureDef def, Area r, float y, Transform parent, int f)
        {
            var center = new Vector3((r.xMin + r.xMax) * 0.5f, y + def.h * 0.5f, (r.zMin + r.zMax) * 0.5f);
            var size = new Vector3(r.Width, def.h, r.Depth);
            float containerChance = def.centre ? 0.45f : 1f;
            if (def.table != null && rng.Chance(containerChance))
            {
                LootContainer.Create(parent, center, size, def.mat, $"{s.id}:c{f}:{containerCounter++}", def.table, def.label);
            }
            else
            {
                Solid(center - size * 0.5f, center + size * 0.5f, def.mat);
            }
            if (def == Furniture.TvStand)
                mb.AddBox(center + new Vector3(0, def.h * 0.5f + 0.35f, 0), new Vector3(Mathf.Max(r.Width, r.Depth) * 0.7f, 0.65f, 0.08f), Mat.Black,
                    r.Width >= r.Depth ? Quaternion.identity : Quaternion.Euler(0, 90, 0));
            if (def == Furniture.Bed)
                mb.AddBoxMinMax(new Vector3(r.xMin + 0.1f, y + def.h, r.zMin + 0.1f), new Vector3(r.xMax - 0.1f, y + def.h + 0.08f, r.zMax - 0.1f), Mat.White);
        }

        void RoofClutter()
        {
            if (p.see_through) return;
            float H = L.H;
            int n = rng.Range(0, 3);
            for (int i = 0; i < n; i++)
            {
                float x = rng.Range(1.5f, L.W - 2.5f), z = rng.Range(1.5f, Mathf.Max(1.6f, (L.hasCore ? L.cz0 : L.D) - 2.5f));
                if (rng.Chance(0.5f)) Solid(new Vector3(x, H, z), new Vector3(x + 1.0f, H + 0.8f, z + 0.7f), Mat.Metal); // AC unit
                else
                {
                    mb.AddMesh(PrimitiveMeshes.Cylinder, Matrix4x4.TRS(new Vector3(x + 0.8f, H + 1.0f, z + 0.8f), Quaternion.identity, new Vector3(1.6f, 2f, 1.6f)), Mat.Blue);
                    col.Add(new Vector3(x + 0.8f, H + 1.0f, z + 0.8f), new Vector3(1.4f, 2f, 1.4f));
                }
            }
        }
    }
}
