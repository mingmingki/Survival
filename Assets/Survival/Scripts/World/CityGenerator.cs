using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Survival
{
    public enum Facing { South, North, West, East }

    /// <summary>
    /// Builds a Gimpo-like city: 한강신도시 apartment towns in the north, the old town of
    /// 사우동 in the south-east, the 48번 국도 shopping strip, the 양촌 industrial park,
    /// farmland in 대곶/월곶, and the 문수산 / 애기봉 / 가현산 hills, with the 한강, 염하 and
    /// 아라뱃길 waters around it. Layout is approximate, not a survey-accurate map.
    /// </summary>
    public class CityGenerator
    {
        public readonly WorldData Data = new WorldData();
        readonly Rng rng = new Rng(GameConfig.WorldSeed);
        Transform root;
        PropBatcher props, ground;
        ColliderHost bounds;
        int nextId;

        const float GroundTop = 0.12f;

        static readonly float[] XLines = { -357f, -167f, 40f, 255f, 385f };
        static readonly float[] ZLines = { -358f, -240f, -120f, -10f, 60f, 315f };
        static readonly float[] XHalf = { 2f, 8f, 10f, 9f, 2f };
        static readonly float[] ZHalf = { 2f, 8f, 8f, 14f, 9f, 10f };

        static readonly District[,] CellDistrict =
        {
            // x: 서쪽 -> 동쪽
            { District.Mountain, District.Industrial, District.OldTown, District.OldTown },   // z -358..-240
            { District.Farmland, District.Industrial, District.OldTown, District.OldTown },   // z -240..-120
            { District.Farmland, District.Commercial, District.OldTown, District.Park },      // z -120..-10
            { District.Farmland, District.Commercial, District.Commercial, District.Apartment }, // z -10..60
            { District.Mountain, District.NewTown, District.NewTown, District.Apartment },     // z 60..315
        };

        struct Block { public Area area; public District district; public Block(Area a, District d) { area = a; district = d; } }

        static readonly string[] ShopSigns = { "편의점", "약국", "분식", "치킨", "카페", "미용실", "부동산", "세탁소", "PC방", "정육점", "빵집", "꽃집", "안경점", "노래방", "김밥", "국밥" };

        public IEnumerator Generate(Transform worldRoot, BuildingStreamer streamer, Action<float, string> progress)
        {
            root = worldRoot;
            var propsRoot = new GameObject("Props").transform;
            propsRoot.SetParent(root, false);
            props = new PropBatcher(propsRoot);
            var groundRoot = new GameObject("Ground").transform;
            groundRoot.SetParent(root, false);
            ground = new PropBatcher(groundRoot);
            bounds = new ColliderHost("WorldBounds", root, Layers.Default);

            progress(0.03f, "땅과 산을 만드는 중");
            yield return null;
            TerrainBuilder.Build(root);
            BuildWater();
            yield return null;

            progress(0.15f, "도로를 까는 중");
            yield return null;
            BuildMajorRoads();
            BuildBoundaries();

            progress(0.25f, "동네를 나누는 중");
            yield return null;
            var blocks = new List<Block>();
            for (int zi = 0; zi < ZLines.Length - 1; zi++)
                for (int xi = 0; xi < XLines.Length - 1; xi++)
                {
                    var cell = new Area(XLines[xi] + XHalf[xi], ZLines[zi] + ZHalf[zi], XLines[xi + 1] - XHalf[xi + 1], ZLines[zi + 1] - ZHalf[zi + 1]);
                    var d = CellDistrict[zi, xi];
                    switch (d)
                    {
                        case District.NewTown: Subdivide(cell, 115f, 10f, d, blocks); break;
                        case District.Apartment: Subdivide(cell, 105f, 10f, d, blocks); break;
                        case District.OldTown: Subdivide(cell, 52f, 8f, d, blocks); break;
                        case District.Commercial: Subdivide(cell, 75f, 10f, d, blocks); break;
                        case District.Industrial: Subdivide(cell, 80f, 10f, d, blocks); break;
                        case District.Farmland: FillFarmland(cell); break;
                        case District.Park: FillPark(cell); break;
                        case District.Mountain: FillMountain(cell); break;
                    }
                }

            progress(0.35f, "랜드마크를 세우는 중");
            yield return null;
            var used = new HashSet<int>();
            int Take(District d, float x, float z)
            {
                int best = -1; float bd = float.MaxValue;
                for (int i = 0; i < blocks.Count; i++)
                {
                    if (blocks[i].district != d || used.Contains(i)) continue;
                    var c = blocks[i].area.Center;
                    float dd = (c.x - x) * (c.x - x) + (c.y - z) * (c.y - z);
                    if (dd < bd) { bd = dd; best = i; }
                }
                if (best >= 0) used.Add(best);
                return best;
            }
            int lake = Take(District.NewTown, 140, 185);
            if (lake >= 0) FillLakePark(blocks[lake].area);
            int canal = Take(District.NewTown, -70, 120);
            if (canal >= 0) FillCanal(blocks[canal].area);
            int school1 = Take(District.NewTown, 160, 270);
            if (school1 >= 0) FillSchool(blocks[school1].area, "한강초등학교");
            int hall = Take(District.OldTown, 150, -180);
            if (hall >= 0) FillCivic(blocks[hall].area, BuildingKind.CityHall, 44, 22, 6, "김포시청");
            int hosp = Take(District.OldTown, 150, -60);
            if (hosp >= 0) FillCivic(blocks[hosp].area, BuildingKind.Hospital, 36, 20, 5, "김포 종합병원");
            int police = Take(District.OldTown, 310, -190);
            if (police >= 0) FillCivic(blocks[police].area, BuildingKind.Police, 26, 16, 3, "김포경찰서");
            int school2 = Take(District.OldTown, 310, -300);
            if (school2 >= 0) FillSchool(blocks[school2].area, "사우중학교");
            int market = Take(District.OldTown, 110, -300);
            if (market >= 0) FillMarket(blocks[market].area);
            int mart = Take(District.Commercial, -70, -60);
            if (mart >= 0) FillMart(blocks[mart].area);
            int gas = Take(District.Commercial, -120, 20);
            if (gas >= 0) FillGasStation(blocks[gas].area);

            for (int i = 0; i < blocks.Count; i++)
            {
                if (used.Contains(i)) continue;
                var b = blocks[i];
                switch (b.district)
                {
                    case District.NewTown: FillApartments(b.area, true); break;
                    case District.Apartment: FillApartments(b.area, false); break;
                    case District.OldTown: FillOldTown(b.area); break;
                    case District.Commercial: FillCommercial(b.area); break;
                    case District.Industrial: FillIndustrial(b.area); break;
                }
                if (i % 6 == 0)
                {
                    progress(0.35f + 0.25f * i / blocks.Count, "건물을 배치하는 중");
                    yield return null;
                }
            }

            BuildLandmarks();
            BuildStreetProps();
            BuildRegions();

            progress(0.65f, "건물을 짓는 중");
            yield return null;
            var bRoot = new GameObject("Buildings").transform;
            bRoot.SetParent(root, false);
            for (int i = 0; i < Data.buildings.Count; i++)
            {
                var bld = Building.Create(bRoot, Data.buildings[i]);
                streamer.Register(bld);
                if (i % 25 == 0)
                {
                    progress(0.65f + 0.25f * i / Data.buildings.Count, "건물을 짓는 중");
                    yield return null;
                }
            }

            progress(0.92f, "마무리하는 중");
            yield return null;
            props.Build();
            ground.Build();

            Data.playerSpawn = new Vector3(40f, 0.3f, -66f);
            Data.playerSpawnYaw = 0f;
        }

        // ---------------------------------------------------------------- terrain bits
        void BuildWater()
        {
            var mb = new MeshBuilder();
            float y = GameConfig.WaterLevel;
            mb.AddBoxMinMax(new Vector3(-900, y - 0.2f, WorldShape.NorthBank + 2f), new Vector3(900, y, 900), Mat.Water);
            mb.AddBoxMinMax(new Vector3(-900, y - 0.2f, -900), new Vector3(900, y, WorldShape.SouthBank - 2f), Mat.Water);
            mb.AddBoxMinMax(new Vector3(-900, y - 0.2f, WorldShape.SouthBank - 2f), new Vector3(WorldShape.WestBank - 2f, y, WorldShape.NorthBank + 2f), Mat.Water);
            // far shores (고양 / 강화 / 인천) so the horizon is not empty
            mb.AddBoxMinMax(new Vector3(-900, -2f, 560), new Vector3(900, 6f, 620), Mat.GrassDark);
            mb.AddBoxMinMax(new Vector3(-640, -2f, -600), new Vector3(-580, 14f, 600), Mat.GrassDark);
            mb.AddBoxMinMax(new Vector3(-900, -2f, -620), new Vector3(900, 4f, -560), Mat.GrassDark);
            var go = mb.Build("Water", root, false);
            go.isStatic = true;
        }

        void BuildBoundaries()
        {
            // invisible walls at the water's edge and the closed road to Seoul
            bounds.AddMinMax(new Vector3(-420, -5, WorldShape.NorthBank + 1f), new Vector3(420, 60, WorldShape.NorthBank + 3f));
            bounds.AddMinMax(new Vector3(-420, -5, WorldShape.SouthBank - 3f), new Vector3(420, 60, WorldShape.SouthBank - 1f));
            bounds.AddMinMax(new Vector3(WorldShape.WestBank - 3f, -5, -420), new Vector3(WorldShape.WestBank - 1f, 60, 420));
            bounds.AddMinMax(new Vector3(WorldShape.EastEdge, -5, -420), new Vector3(WorldShape.EastEdge + 2f, 60, 420));
        }

        // ---------------------------------------------------------------- roads
        void Road(Area a, bool horizontal, bool major)
        {
            Data.roads.Add(new RoadSpec(a, horizontal, major));
            ground.BoxMinMax(new Vector3(a.xMin, -0.2f, a.zMin), new Vector3(a.xMax, 0.03f, a.zMax), Mat.Asphalt, false);
        }

        void BuildMajorRoads()
        {
            void H(float z, float x0, float x1, float w) => Road(new Area(x0, z - w * 0.5f, x1, z + w * 0.5f), true, true);
            void V(float x, float z0, float z1, float w) => Road(new Area(x - w * 0.5f, z0, x + w * 0.5f, z1), false, true);
            H(-10, -357, 385, 26);   // 48번 국도
            H(60, -357, 385, 16);
            H(-120, -357, 385, 14);
            H(-240, -167, 385, 14);
            H(315, -167, 385, 18);   // 김포한강로
            V(-167, -358, 324, 14);
            V(40, -358, 324, 18);    // 김포대로
            V(255, -358, 324, 16);
            V(-265, -247, 60, 8);    // 농로

            // lane markings
            foreach (var r in new List<RoadSpec>(Data.roads))
            {
                if (r.Width < 12) continue;
                if (r.horizontal)
                {
                    float z = r.area.Center.y;
                    for (float x = r.area.xMin + 2; x < r.area.xMax - 4; x += 8)
                        if (!CrossesOtherRoad(x + 1.5f, z, r)) ground.BoxMinMax(new Vector3(x, 0.03f, z - 0.25f), new Vector3(x + 3.5f, 0.045f, z + 0.25f), Mat.LineYellow, false);
                }
                else
                {
                    float x = r.area.Center.x;
                    for (float z = r.area.zMin + 2; z < r.area.zMax - 4; z += 8)
                        if (!CrossesOtherRoad(x, z + 1.5f, r)) ground.BoxMinMax(new Vector3(x - 0.25f, 0.03f, z), new Vector3(x + 0.25f, 0.045f, z + 3.5f), Mat.LineYellow, false);
                }
            }
        }

        bool CrossesOtherRoad(float x, float z, RoadSpec self)
        {
            foreach (var o in Data.roads) if (o != self && o.horizontal != self.horizontal && o.area.Inset(-2f).Contains(x, z)) return true;
            return false;
        }

        void Subdivide(Area a, float target, float roadW, District d, List<Block> blocks)
        {
            if (a.Width > target * 1.5f && a.Width >= a.Depth * 0.8f)
            {
                float sx = a.xMin + a.Width * rng.Range(0.42f, 0.58f);
                Road(new Area(sx - roadW * 0.5f, a.zMin, sx + roadW * 0.5f, a.zMax), false, false);
                Subdivide(new Area(a.xMin, a.zMin, sx - roadW * 0.5f, a.zMax), target, roadW, d, blocks);
                Subdivide(new Area(sx + roadW * 0.5f, a.zMin, a.xMax, a.zMax), target, roadW, d, blocks);
            }
            else if (a.Depth > target * 1.5f)
            {
                float sz = a.zMin + a.Depth * rng.Range(0.42f, 0.58f);
                Road(new Area(a.xMin, sz - roadW * 0.5f, a.xMax, sz + roadW * 0.5f), true, false);
                Subdivide(new Area(a.xMin, a.zMin, a.xMax, sz - roadW * 0.5f), target, roadW, d, blocks);
                Subdivide(new Area(a.xMin, sz + roadW * 0.5f, a.xMax, a.zMax), target, roadW, d, blocks);
            }
            else blocks.Add(new Block(a, d));
        }

        void Pave(Area a, Mat m = Mat.Paving)
        {
            ground.BoxMinMax(new Vector3(a.xMin, -0.2f, a.zMin), new Vector3(a.xMax, GroundTop, a.zMax), m, true);
        }

        void Lawn(Area a, Mat m = Mat.Grass)
        {
            if (a.Width <= 0.5f || a.Depth <= 0.5f) return;
            ground.BoxMinMax(new Vector3(a.xMin, GroundTop - 0.05f, a.zMin), new Vector3(a.xMax, GroundTop + 0.01f, a.zMax), m, false);
        }

        // ---------------------------------------------------------------- buildings
        BuildingSpec AddBuilding(BuildingKind kind, Area lot, Facing face, int floors, float fh, District d, float baseY, string sign = null, Mat? wall = null)
        {
            if (lot.Width < 5f || lot.Depth < 5f || !Data.IsFree(lot, 0.3f)) return null;
            baseY += 0.02f; // a hair above the ground so floors never flicker against it
            var s = new BuildingSpec { id = nextId++, kind = kind, district = d, floors = Mathf.Max(1, floors), floorHeight = fh, sign = sign };
            s.seed = Rng.Hash(GameConfig.WorldSeed, s.id);
            switch (face)
            {
                case Facing.South: s.rotationY = 0; s.origin = new Vector3(lot.xMin, baseY, lot.zMin); s.width = lot.Width; s.depth = lot.Depth; break;
                case Facing.North: s.rotationY = 180; s.origin = new Vector3(lot.xMax, baseY, lot.zMax); s.width = lot.Width; s.depth = lot.Depth; break;
                case Facing.West: s.rotationY = 90; s.origin = new Vector3(lot.xMin, baseY, lot.zMax); s.width = lot.Depth; s.depth = lot.Width; break;
                default: s.rotationY = 270; s.origin = new Vector3(lot.xMax, baseY, lot.zMin); s.width = lot.Depth; s.depth = lot.Width; break;
            }
            s.wallMat = wall ?? DefaultWall(kind);
            if (sign != null)
            {
                int role = SignRole(sign);
                if (role >= 0) s.groundRole = role;
            }
            Data.buildings.Add(s);
            Data.occupied.Add(lot);
            return s;
        }

        Mat DefaultWall(BuildingKind k)
        {
            switch (k)
            {
                case BuildingKind.Apartment: return Mat.ApartmentWall;
                case BuildingKind.Villa: return rng.Pick(new[] { Mat.Brick, Mat.WallBeige, Mat.WallWhite, Mat.BrickDark });
                case BuildingKind.ShopHouse: return rng.Pick(new[] { Mat.Brick, Mat.WallBeige, Mat.WallGray, Mat.WallWhite });
                case BuildingKind.Office: case BuildingKind.Commercial: return rng.Pick(new[] { Mat.WallGray, Mat.WallWhite, Mat.Concrete, Mat.WallBeige });
                case BuildingKind.Police: return Mat.WallGray;
                case BuildingKind.School: return rng.Pick(new[] { Mat.WallBeige, Mat.Brick });
                case BuildingKind.Market: return Mat.Concrete;
                case BuildingKind.Mart: return Mat.WallGray;
                case BuildingKind.Warehouse: return rng.Pick(new[] { Mat.WallGray, Mat.Blue, Mat.Concrete });
                case BuildingKind.Factory: return Mat.Concrete;
                case BuildingKind.Observatory: return Mat.WallGray;
                default: return Mat.WallWhite;
            }
        }

        static int SignRole(string sign)
        {
            switch (sign)
            {
                case "편의점": case "정육점": case "빵집": case "꽃집": case "안경점": return (int)RoomRole.Store;
                case "약국": return (int)RoomRole.Pharmacy;
                case "분식": case "치킨": case "김밥": case "국밥": return (int)RoomRole.Restaurant;
                case "카페": return (int)RoomRole.Cafe;
                default: return -1;
            }
        }

        string MaybeShopSign(float chance = 0.6f) => rng.Chance(chance) ? rng.Pick(ShopSigns) : null;

        /// <summary>Lines a block's edges with buildings facing the street.</summary>
        void PerimeterLots(Area b, float fMin, float fMax, float dMin, float dMax, Func<Area, Facing, BuildingSpec> place)
        {
            float maxD = Mathf.Min(dMax, b.Depth * 0.5f - 1f);
            float maxDx = Mathf.Min(dMax, b.Width * 0.5f - 1f);
            if (maxD < dMin || maxDx < dMin) { place(b, Facing.South); return; }
            for (int side = 0; side < 2; side++)
            {
                float x = b.xMin;
                while (x < b.xMax - fMin)
                {
                    float w = rng.Range(fMin, fMax);
                    if (x + w > b.xMax || b.xMax - (x + w) < fMin) w = b.xMax - x;
                    float d = rng.Range(dMin, maxD);
                    var lot = side == 0 ? new Area(x, b.zMin, x + w, b.zMin + d) : new Area(x, b.zMax - d, x + w, b.zMax);
                    place(lot, side == 0 ? Facing.South : Facing.North);
                    x += w + rng.Range(0.6f, 2.5f);
                }
            }
            for (int side = 0; side < 2; side++)
            {
                float z = b.zMin + dMax + 1f;
                while (z < b.zMax - dMax - 1f - fMin)
                {
                    float w = rng.Range(fMin, fMax);
                    if (z + w > b.zMax - dMax - 1f) w = b.zMax - dMax - 1f - z;
                    if (w < fMin) break;
                    float d = rng.Range(dMin, maxDx);
                    var lot = side == 0 ? new Area(b.xMin, z, b.xMin + d, z + w) : new Area(b.xMax - d, z, b.xMax, z + w);
                    place(lot, side == 0 ? Facing.West : Facing.East);
                    z += w + rng.Range(0.6f, 2.5f);
                }
            }
        }

        void FillOldTown(Area block)
        {
            Pave(block);
            var b = block.Inset(2f);
            PerimeterLots(b, 9f, 16f, 10.5f, 16f, (lot, face) =>
            {
                float roll = rng.Value;
                if (roll < 0.40f) return AddBuilding(BuildingKind.ShopHouse, lot, face, rng.Range(2, 5), 3f, District.OldTown, GroundTop, MaybeShopSign());
                if (roll < 0.65f) return AddBuilding(BuildingKind.Villa, lot, face, rng.Range(3, 6), 2.9f, District.OldTown, GroundTop);
                if (roll < 0.75f) return AddBuilding(BuildingKind.Convenience, lot, face, 1, 3.4f, District.OldTown, GroundTop, rng.Chance(0.7f) ? "편의점" : rng.Pick(ShopSigns));
                if (roll < 0.88f) return AddBuilding(BuildingKind.Office, lot, face, rng.Range(4, 7), 3.2f, District.OldTown, GroundTop, MaybeShopSign(0.4f));
                return AddBuilding(BuildingKind.Commercial, lot, face, rng.Range(3, 5), 3.2f, District.OldTown, GroundTop, MaybeShopSign());
            });
            // parked cars / trees in the courtyard
            var c = block.Center;
            if (rng.Chance(0.5f)) props.Car(new Vector3(c.x + rng.Range(-4f, 4f), GroundTop, c.y + rng.Range(-4f, 4f)), rng.Range(0f, 360f), RandomCarColor());
            else props.Tree(new Vector3(c.x, GroundTop, c.y), rng.Range(0.8f, 1.1f), false);
        }

        void FillCommercial(Area block)
        {
            Pave(block);
            var b = block.Inset(2.5f);
            PerimeterLots(b, 16f, 28f, 14f, 22f, (lot, face) =>
            {
                float roll = rng.Value;
                if (roll < 0.45f) return AddBuilding(BuildingKind.Commercial, lot, face, rng.Range(3, 6), 3.3f, District.Commercial, GroundTop, MaybeShopSign());
                if (roll < 0.75f) return AddBuilding(BuildingKind.Office, lot, face, rng.Range(4, 8), 3.3f, District.Commercial, GroundTop, MaybeShopSign(0.3f));
                if (roll < 0.9f) return AddBuilding(BuildingKind.Warehouse, lot, face, 1, 6f, District.Commercial, GroundTop);
                return AddBuilding(BuildingKind.ShopHouse, lot, face, rng.Range(2, 4), 3f, District.Commercial, GroundTop, MaybeShopSign());
            });
            ParkingCars(block.Inset(24f), 0.5f);
        }

        void FillIndustrial(Area block)
        {
            Pave(block, Mat.Concrete);
            var b = block.Inset(2.5f);
            PerimeterLots(b, 24f, 38f, 16f, 24f, (lot, face) =>
                rng.Chance(0.55f)
                    ? AddBuilding(BuildingKind.Warehouse, lot, face, 1, 7f, District.Industrial, GroundTop)
                    : AddBuilding(BuildingKind.Factory, lot, face, 2, 5f, District.Industrial, GroundTop));
            // shipping containers in the yard
            var inner = block.Inset(26f);
            if (inner.Width > 8 && inner.Depth > 8)
                for (int i = 0; i < 4; i++)
                {
                    var p = new Vector3(rng.Range(inner.xMin + 3, inner.xMax - 3), GroundTop, rng.Range(inner.zMin + 3, inner.zMax - 3));
                    var m = rng.Pick(new[] { Mat.Red, Mat.Blue, Mat.Green, Mat.Orange });
                    props.Box(p + Vector3.up * 1.3f, new Vector3(2.4f, 2.6f, 6f), m);
                    if (rng.Chance(0.4f)) props.Box(p + Vector3.up * 3.9f, new Vector3(2.4f, 2.6f, 6f), rng.Pick(new[] { Mat.Red, Mat.Blue, Mat.Green, Mat.Orange }));
                }
        }

        void FillApartments(Area block, bool newTown)
        {
            Pave(block);
            var g = block.Inset(5f);
            Lawn(g);
            var b = block.Inset(7f);
            const float secW = 20f, secD = 13f;
            int dong = 101;
            // 상가 (shopping building) at the south-west corner
            if (b.Width > 60 && rng.Chance(0.7f))
                AddBuilding(BuildingKind.Commercial, new Area(b.xMin, b.zMin, b.xMin + 30, b.zMin + 14), Facing.South, 3, 3.3f, District.NewTown, GroundTop, MaybeShopSign(0.8f));
            for (float z = b.zMin; z + secD <= b.zMax; z += secD + rng.Range(22f, 26f))
            {
                float x = b.xMin;
                while (x + secW <= b.xMax)
                {
                    int n = rng.Range(2, 4);
                    n = Mathf.Min(n, Mathf.FloorToInt((b.xMax - x) / secW));
                    if (n < 1) break;
                    int floors = newTown ? rng.Range(10, 14) : rng.Range(8, 13);
                    bool placedAny = false;
                    for (int i = 0; i < n; i++)
                    {
                        var s = AddBuilding(BuildingKind.Apartment, new Area(x + i * secW, z, x + (i + 1) * secW, z + secD), Facing.South, floors, 2.9f, District.NewTown, GroundTop, i == 0 ? $"{dong}동" : null);
                        if (s != null) placedAny = true;
                    }
                    if (placedAny) dong++;
                    x += n * secW + rng.Range(10f, 16f);
                }
            }
            // trees along the edge and playground bits
            for (float x = g.xMin + 3; x < g.xMax - 3; x += 11f)
            {
                TreeIfFree(new Vector3(x, GroundTop, g.zMin + 1.5f));
                TreeIfFree(new Vector3(x, GroundTop, g.zMax - 1.5f));
            }
            for (float z = g.zMin + 8; z < g.zMax - 8; z += 11f)
            {
                TreeIfFree(new Vector3(g.xMin + 1.5f, GroundTop, z));
                TreeIfFree(new Vector3(g.xMax - 1.5f, GroundTop, z));
            }
            for (int i = 0; i < 6; i++)
            {
                var p = new Vector3(rng.Range(b.xMin, b.xMax), GroundTop, rng.Range(b.zMin, b.zMax));
                if (!Data.IsFree(new Area(p.x - 3, p.z - 3, p.x + 3, p.z + 3), 0.5f)) continue;
                if (rng.Chance(0.5f)) props.Car(p, rng.Chance(0.5f) ? 0 : 90, RandomCarColor());
                else props.Tree(p, rng.Range(0.8f, 1.2f), false);
            }
        }

        void TreeIfFree(Vector3 p)
        {
            if (Data.IsFree(new Area(p.x - 1.2f, p.z - 1.2f, p.x + 1.2f, p.z + 1.2f), 0.2f)) props.Tree(p, rng.Range(0.8f, 1.15f), false);
        }

        void ParkingCars(Area a, float chance)
        {
            if (a.Width < 6 || a.Depth < 6) return;
            for (float x = a.xMin + 2; x < a.xMax - 2; x += 3f)
                for (float z = a.zMin + 3; z < a.zMax - 3; z += 7f)
                    if (rng.Chance(chance * 0.5f)) props.Car(new Vector3(x, GroundTop, z), rng.Chance(0.5f) ? 0 : 180, RandomCarColor());
        }

        Mat RandomCarColor() => rng.Pick(new[] { Mat.White, Mat.White, Mat.Black, Mat.WallGray, Mat.Metal, Mat.Red, Mat.Blue, Mat.MetalDark });

        // ---------------------------------------------------------------- special blocks
        void FillLakePark(Area block)
        {
            var b = block.Inset(2f);
            var lake = block.Inset(Mathf.Max(16f, block.Width * 0.22f), Mathf.Max(14f, block.Depth * 0.22f));
            // grass around the lake (with collision), shallow water in the middle
            Pave(new Area(b.xMin, b.zMin, b.xMax, lake.zMin), Mat.Grass);
            Pave(new Area(b.xMin, lake.zMax, b.xMax, b.zMax), Mat.Grass);
            Pave(new Area(b.xMin, lake.zMin, lake.xMin, lake.zMax), Mat.Grass);
            Pave(new Area(lake.xMax, lake.zMin, b.xMax, lake.zMax), Mat.Grass);
            ground.BoxMinMax(new Vector3(lake.xMin, -0.2f, lake.zMin), new Vector3(lake.xMax, 0.02f, lake.zMax), Mat.Dirt, false);
            var mb = props.Mesh(new Vector3(lake.Center.x, 0, lake.Center.y));
            mb.AddBoxMinMax(new Vector3(lake.xMin, -0.1f, lake.zMin), new Vector3(lake.xMax, 0.09f, lake.zMax), Mat.Water);
            // walking path
            var ring = lake.Inset(-3.5f);
            Lawn(new Area(ring.xMin, ring.zMin, ring.xMax, lake.zMin), Mat.Paving);
            Lawn(new Area(ring.xMin, lake.zMax, ring.xMax, ring.zMax), Mat.Paving);
            Lawn(new Area(ring.xMin, lake.zMin, lake.xMin, lake.zMax), Mat.Paving);
            Lawn(new Area(lake.xMax, lake.zMin, ring.xMax, lake.zMax), Mat.Paving);
            Data.occupied.Add(ring);
            for (int i = 0; i < 70; i++)
            {
                var p = new Vector3(rng.Range(b.xMin + 2, b.xMax - 2), GroundTop, rng.Range(b.zMin + 2, b.zMax - 2));
                if (ring.Inset(-1.5f).Contains(p.x, p.z)) continue;
                TreeIfFree(p);
            }
            for (int i = 0; i < 8; i++)
            {
                float x = rng.Range(ring.xMin, ring.xMax);
                props.Box(new Vector3(x, GroundTop + 0.25f, ring.zMin - 1.2f), new Vector3(1.6f, 0.5f, 0.5f), Mat.Wood);
            }
            AddBuilding(BuildingKind.Pavilion, new Area(ring.xMax + 3, ring.Center.y - 2.5f, ring.xMax + 8, ring.Center.y + 2.5f), Facing.West, 1, 3f, District.Park, GroundTop, "정자");
            Data.regions.Add(new Region("호수공원", block, 5));
        }

        void FillCanal(Area block)
        {
            Pave(block);
            var b = block.Inset(3f);
            bool alongX = b.Width >= b.Depth;
            // work in (u = along the canal, v = across it) and map back to x/z
            float uMin = alongX ? b.xMin : b.zMin, uMax = alongX ? b.xMax : b.zMax;
            float vc = alongX ? b.Center.y : b.Center.x;
            Area UV(float u0, float v0, float u1, float v1) => alongX ? new Area(u0, v0, u1, v1) : new Area(v0, u0, v1, u1);
            Vector3 P(float u, float v, float y) => alongX ? new Vector3(u, y, v) : new Vector3(v, y, u);

            var canal = UV(uMin, vc - 5f, uMax, vc + 5f);
            var mb = props.Mesh(new Vector3(canal.Center.x, 0, canal.Center.y));
            mb.AddBoxMinMax(new Vector3(canal.xMin, GroundTop, canal.zMin), new Vector3(canal.xMax, GroundTop + 0.06f, canal.zMax), Mat.Water);
            var e1 = UV(uMin, vc - 5.3f, uMax, vc - 5f);
            var e2 = UV(uMin, vc + 5f, uMax, vc + 5.3f);
            mb.AddBoxMinMax(new Vector3(e1.xMin, GroundTop, e1.zMin), new Vector3(e1.xMax, GroundTop + 0.35f, e1.zMax), Mat.Rock);
            mb.AddBoxMinMax(new Vector3(e2.xMin, GroundTop, e2.zMin), new Vector3(e2.xMax, GroundTop + 0.35f, e2.zMax), Mat.Rock);
            Data.occupied.Add(UV(uMin, vc - 11f, uMax, vc + 11f));
            for (float u = uMin + 15; u < uMax - 10; u += 40f)
            {
                var br = UV(u, vc - 5.3f, u + 4f, vc + 5.3f);
                props.BoxMinMax(new Vector3(br.xMin, GroundTop, br.zMin), new Vector3(br.xMax, GroundTop + 0.4f, br.zMax), Mat.Wood);
            }
            for (int side = 0; side < 2; side++)
            {
                float u = uMin;
                while (u < uMax - 10)
                {
                    float w = rng.Range(12f, 18f);
                    if (u + w > uMax) w = uMax - u;
                    if (w < 9) break;
                    var lot = side == 0 ? UV(u, vc - 11f - 15f, u + w, vc - 11f) : UV(u, vc + 11f, u + w, vc + 11f + 15f);
                    Facing face = alongX ? (side == 0 ? Facing.North : Facing.South) : (side == 0 ? Facing.East : Facing.West);
                    AddBuilding(BuildingKind.Commercial, lot, face, rng.Range(3, 5), 3.3f, District.NewTown, GroundTop, MaybeShopSign(0.85f));
                    u += w + 1f;
                }
            }
            for (float u = uMin + 5; u < uMax - 5; u += 12f)
            {
                TreeIfFree(P(u, vc - 8f, GroundTop));
                TreeIfFree(P(u + 6f, vc + 8f, GroundTop));
            }
            // whatever is left of the block becomes apartments
            var rest1 = alongX ? new Area(b.xMin, b.zMin, b.xMax, vc - 27f) : new Area(b.xMin, b.zMin, vc - 27f, b.zMax);
            var rest2 = alongX ? new Area(b.xMin, vc + 27f, b.xMax, b.zMax) : new Area(vc + 27f, b.zMin, b.xMax, b.zMax);
            foreach (var rest in new[] { rest1, rest2 })
                if (rest.Width > 34f && rest.Depth > 22f) FillApartmentArea(rest, true);
            Data.regions.Add(new Region("라베니체 수변상가", block, 5));
        }

        /// <summary>Apartment rows inside an already-paved area.</summary>
        void FillApartmentArea(Area b, bool newTown)
        {
            const float secW = 20f, secD = 13f;
            int dong = 151;
            for (float z = b.zMin + 2; z + secD <= b.zMax - 2; z += secD + 24f)
                for (float x = b.xMin + 2; x + secW <= b.xMax - 2; x += secW * 2 + 12f)
                {
                    int floors = newTown ? rng.Range(10, 14) : rng.Range(8, 13);
                    var s1 = AddBuilding(BuildingKind.Apartment, new Area(x, z, x + secW, z + secD), Facing.South, floors, 2.9f, District.NewTown, GroundTop, $"{dong}동");
                    if (x + secW * 2 <= b.xMax - 2) AddBuilding(BuildingKind.Apartment, new Area(x + secW, z, x + secW * 2, z + secD), Facing.South, floors, 2.9f, District.NewTown, GroundTop);
                    if (s1 != null) dong++;
                }
        }

        void FillSchool(Area block, string name)
        {
            Pave(block);
            var b = block.Inset(4f);
            float w = Mathf.Min(50f, b.Width - 4f);
            AddBuilding(BuildingKind.School, new Area(b.Center.x - w * 0.5f, b.zMax - 15f, b.Center.x + w * 0.5f, b.zMax - 1f), Facing.South, 4, 3.3f, District.OldTown, GroundTop, name);
            var yard = new Area(b.xMin + 2, b.zMin + 2, b.xMax - 2, b.zMax - 20f);
            if (yard.Width > 10 && yard.Depth > 10)
            {
                Lawn(yard, Mat.Dirt);
                props.Box(new Vector3(yard.Center.x, GroundTop + 1.2f, yard.zMin + 1f), new Vector3(5f, 2.4f, 0.2f), Mat.White, 0, false);
                props.Box(new Vector3(yard.Center.x, GroundTop + 1.2f, yard.zMax - 1f), new Vector3(5f, 2.4f, 0.2f), Mat.White, 0, false);
                Data.occupied.Add(yard);
            }
            Data.regions.Add(new Region(name, block, 4));
        }

        void FillCivic(Area block, BuildingKind kind, float w, float d, int floors, string name)
        {
            Pave(block);
            var b = block.Inset(4f);
            w = Mathf.Min(w, b.Width - 2f);
            d = Mathf.Min(d, b.Depth - 6f);
            var lot = new Area(b.Center.x - w * 0.5f, b.zMax - d - 2f, b.Center.x + w * 0.5f, b.zMax - 2f);
            AddBuilding(kind, lot, Facing.South, floors, 3.4f, District.OldTown, GroundTop, name);
            // plaza with cars
            var plaza = new Area(b.xMin, b.zMin, b.xMax, lot.zMin - 2f);
            if (kind == BuildingKind.Hospital) props.Car(new Vector3(plaza.Center.x + 6, GroundTop, plaza.Center.y), 90, Mat.White);
            if (kind == BuildingKind.Police)
            {
                props.Car(new Vector3(plaza.Center.x - 4, GroundTop, plaza.Center.y), 90, Mat.Blue);
                props.Car(new Vector3(plaza.Center.x + 4, GroundTop, plaza.Center.y), 90, Mat.White);
            }
            if (kind == BuildingKind.CityHall)
                for (int i = -1; i <= 1; i++)
                    props.Box(new Vector3(plaza.Center.x + i * 3f, GroundTop + 5f, lot.zMin - 3f), new Vector3(0.15f, 10f, 0.15f), Mat.Metal);
            for (float x = b.xMin + 2; x < b.xMax - 2; x += 9f) TreeIfFree(new Vector3(x, GroundTop, b.zMin + 1.5f));
            Data.regions.Add(new Region(name, block, 4));
        }

        void FillMarket(Area block)
        {
            Pave(block);
            var b = block.Inset(3f);
            float w = Mathf.Min(40f, b.Width - 2f), d = Mathf.Min(30f, b.Depth - 4f);
            var lot = new Area(b.Center.x - w * 0.5f, b.Center.y - d * 0.5f, b.Center.x + w * 0.5f, b.Center.y + d * 0.5f);
            AddBuilding(BuildingKind.Market, lot, Facing.South, 1, 5f, District.OldTown, GroundTop, "김포 전통시장");
            for (float x = b.xMin + 2; x < b.xMax - 3; x += 4f)
                if (rng.Chance(0.6f)) props.Box(new Vector3(x, GroundTop + 0.5f, b.zMin + 1.2f), new Vector3(2.5f, 1f, 1.2f), rng.Pick(new[] { Mat.Wood, Mat.Blue, Mat.Red }));
            Data.regions.Add(new Region("김포 전통시장", block, 4));
        }

        void FillMart(Area block)
        {
            Pave(block);
            var b = block.Inset(3f);
            float w = Mathf.Min(60f, b.Width - 2f), d = Mathf.Min(44f, b.Depth - 14f);
            var lot = new Area(b.Center.x - w * 0.5f, b.zMax - d - 1f, b.Center.x + w * 0.5f, b.zMax - 1f);
            AddBuilding(BuildingKind.Mart, lot, Facing.South, 2, 5f, District.Commercial, GroundTop, "대형마트");
            ParkingCars(new Area(b.xMin, b.zMin, b.xMax, lot.zMin - 2f), 0.6f);
            Data.regions.Add(new Region("대형마트", block, 4));
        }

        void FillGasStation(Area block)
        {
            Pave(block);
            var b = block.Inset(3f);
            // canopy near the south edge (toward 48번 국도)
            var c = new Vector3(b.xMin + 14f, GroundTop, b.zMin + 9f);
            foreach (var dx in new[] { -6f, 6f })
                foreach (var dz in new[] { -3.5f, 3.5f })
                    props.Box(c + new Vector3(dx, 2.6f, dz), new Vector3(0.4f, 5.2f, 0.4f), Mat.White);
            props.Box(c + new Vector3(0, 5.5f, 0), new Vector3(16f, 0.6f, 10f), Mat.Red, 0, false);
            props.Box(c + new Vector3(-2.5f, 0.8f, 0), new Vector3(0.8f, 1.6f, 1.2f), Mat.WallGray);
            props.Box(c + new Vector3(2.5f, 0.8f, 0), new Vector3(0.8f, 1.6f, 1.2f), Mat.WallGray);
            Data.occupied.Add(new Area(c.x - 9, c.z - 6, c.x + 9, c.z + 6));
            AddBuilding(BuildingKind.Convenience, new Area(b.xMin + 25f, b.zMin + 2f, b.xMin + 37f, b.zMin + 14f), Facing.South, 1, 3.4f, District.Commercial, GroundTop, "편의점");
            // rest of the block like a normal commercial block
            FillCommercialRemainder(b);
            Data.regions.Add(new Region("주유소", new Area(b.xMin, b.zMin, b.xMin + 40, b.zMin + 20), 3));
        }

        void FillCommercialRemainder(Area b)
        {
            PerimeterLots(b, 16f, 26f, 14f, 20f, (lot, face) => AddBuilding(BuildingKind.Commercial, lot, face, rng.Range(3, 5), 3.3f, District.Commercial, GroundTop, MaybeShopSign()));
        }

        // ---------------------------------------------------------------- open land
        void FillFarmland(Area cell)
        {
            for (float z = cell.zMin + 2; z + 18 < cell.zMax; z += 23f)
                for (float x = cell.xMin + 2; x + 30 < cell.xMax; x += 34f)
                {
                    var tile = new Area(x, z, x + 30, z + 18);
                    if (!WorldShape.IsFlat(tile) || !Data.IsFree(tile, 1f)) continue;
                    float roll = rng.Value;
                    if (roll < 0.5f)
                    {
                        ground.BoxMinMax(new Vector3(tile.xMin, -0.1f, tile.zMin), new Vector3(tile.xMax, 0.06f, tile.zMax), Mat.Field, false);
                        for (float fx = tile.xMin + 1; fx < tile.xMax - 1; fx += 2.5f)
                            ground.BoxMinMax(new Vector3(fx, 0.06f, tile.zMin + 0.5f), new Vector3(fx + 0.8f, 0.25f, tile.zMax - 0.5f), Mat.Dirt, false);
                        Data.occupied.Add(tile);
                    }
                    else if (roll < 0.75f)
                    {
                        for (int i = 0; i < 3; i++)
                            AddBuilding(BuildingKind.Greenhouse, new Area(tile.xMin + i * 9.5f, tile.zMin, tile.xMin + i * 9.5f + 7.5f, tile.zMax), Facing.South, 1, 3f, District.Farmland, 0f);
                    }
                    else if (roll < 0.92f)
                    {
                        int floors = rng.Chance(0.5f) ? 2 : 1;
                        AddBuilding(BuildingKind.Farmhouse, new Area(tile.xMin + 2, tile.zMin + 2, tile.xMin + 12, tile.zMin + 13), Facing.South, floors, 2.9f, District.Farmland, 0f);
                        props.Box(new Vector3(tile.xMin + 20, 1.4f, tile.zMin + 6), new Vector3(6f, 2.8f, 5f), Mat.MetalDark);
                        props.Tree(new Vector3(tile.xMin + 16, 0, tile.zMax - 3), 1.1f, false);
                        if (rng.Chance(0.6f)) props.Car(new Vector3(tile.xMin + 25, 0, tile.zMax - 5), 0, Mat.Blue);
                    }
                    else
                    {
                        for (int i = 0; i < 6; i++) props.Tree(new Vector3(rng.Range(tile.xMin, tile.xMax), 0, rng.Range(tile.zMin, tile.zMax)), rng.Range(0.8f, 1.3f), true);
                    }
                }
            Data.regions.Add(new Region(cell.Center.y > -60 ? "월곶면" : "대곶면", cell, 1));
        }

        void FillPark(Area cell)
        {
            var c = cell.Center;
            // royal tomb mound (장릉) in a pine forest
            var mb = props.Mesh(new Vector3(c.x, 0, c.y));
            mb.AddMesh(PrimitiveMeshes.Sphere, Matrix4x4.TRS(new Vector3(c.x, -2f, c.y + 10), Quaternion.identity, new Vector3(18f, 9f, 18f)), Mat.Grass);
            props.Collide(new Vector3(c.x, 0.8f, c.y + 10), new Vector3(10f, 1.6f, 10f));
            Data.occupied.Add(new Area(c.x - 14, c.y - 4, c.x + 14, c.y + 24));
            AddBuilding(BuildingKind.Pavilion, new Area(c.x - 3, c.y - 16, c.x + 3, c.y - 10), Facing.South, 1, 3f, District.Park, 0f, "재실");
            for (int i = 0; i < 160; i++)
            {
                var p = new Vector3(rng.Range(cell.xMin + 2, cell.xMax - 2), 0, rng.Range(cell.zMin + 2, cell.zMax - 2));
                if (Mathf.Abs(p.x - c.x) < 3f) continue; // path
                if (Data.IsFree(new Area(p.x - 1, p.z - 1, p.x + 1, p.z + 1), 0.5f)) props.PineTree(p, rng.Range(0.9f, 1.4f));
            }
            Data.regions.Add(new Region("김포 장릉", cell, 3));
        }

        void FillMountain(Area cell)
        {
            int n = Mathf.RoundToInt(cell.Width * cell.Depth / 140f);
            for (int i = 0; i < n; i++)
            {
                float x = rng.Range(cell.xMin, cell.xMax), z = rng.Range(cell.zMin, cell.zMax);
                float h = WorldShape.Height(x, z);
                if (h < 0.6f && rng.Chance(0.7f)) continue;
                if (!Data.IsFree(new Area(x - 1, z - 1, x + 1, z + 1), 0.5f)) continue;
                var p = new Vector3(x, h - 0.15f, z);
                if (rng.Chance(0.75f)) props.PineTree(p, rng.Range(0.9f, 1.5f));
                else props.Tree(p, rng.Range(0.9f, 1.3f), true);
            }
        }

        BuildingSpec AddOnSlope(BuildingKind kind, Vector2 c, float w, float d, int floors, float fh, string sign)
        {
            var lot = new Area(c.x - w * 0.5f, c.y - d * 0.5f, c.x + w * 0.5f, c.y + d * 0.5f);
            float maxH = float.MinValue, minH = float.MaxValue;
            for (float x = lot.xMin; x <= lot.xMax; x += w * 0.25f)
                for (float z = lot.zMin; z <= lot.zMax; z += d * 0.25f)
                {
                    float h = WorldShape.Height(x, z);
                    maxH = Mathf.Max(maxH, h); minH = Mathf.Min(minH, h);
                }
            var s = AddBuilding(kind, lot, Facing.South, floors, fh, District.Mountain, maxH + 0.1f, sign);
            if (s != null && maxH - minH > 0.2f)
                props.BoxMinMax(new Vector3(lot.xMin - 1.5f, minH - 1f, lot.zMin - 1.5f), new Vector3(lot.xMax + 1.5f, maxH + 0.1f, lot.zMax + 1.5f), Mat.Rock);
            return s;
        }

        void BuildLandmarks()
        {
            // summit pavilions and the 애기봉 observatory
            AddOnSlope(BuildingKind.Pavilion, new Vector2(-290, 225), 5, 5, 1, 3f, "문수산 정상");
            AddOnSlope(BuildingKind.Pavilion, new Vector2(-272, -300), 5, 5, 1, 3f, "가현산 정상");
            AddOnSlope(BuildingKind.Observatory, new Vector2(-215, 292), 14, 12, 3, 3.2f, "애기봉 전망대");

            // 문수산성: old stone fortress wall around the summit
            var fort = new GameObject("문수산성").transform;
            fort.SetParent(root, false);
            for (float a = 190f; a < 350f; a += 6.5f)
            {
                if (a > 255f && a < 268f) continue; // gate
                float rad = a * Mathf.Deg2Rad;
                float x = -290 + Mathf.Cos(rad) * 55f, z = 225 + Mathf.Sin(rad) * 55f;
                float h = WorldShape.Height(x, z);
                var pos = new Vector3(x, h + 0.6f, z);
                float yaw = -a;
                props.Mesh(pos).AddBox(pos, new Vector3(6.6f, 3.4f, 1.6f), Mat.Rock, Quaternion.Euler(0, yaw, 0));
                var seg = new GameObject("Wall");
                seg.transform.SetParent(fort, false);
                seg.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
                seg.AddComponent<BoxCollider>().size = new Vector3(6.6f, 3.4f, 1.6f);
            }

            // 한강 철책 (military fence along the river)
            float fz = WorldShape.NorthBank - 1f;
            for (float x = -160f; x < WorldShape.EastEdge; x += 4f)
            {
                props.Box(new Vector3(x, 1.5f, fz), new Vector3(0.12f, 3f, 0.12f), Mat.Fence, 0, false);
                if (Mathf.RoundToInt(x) % 40 == 0) props.Box(new Vector3(x, 0.9f, fz - 1.2f), new Vector3(1.4f, 1.8f, 1.4f), Mat.WallGray, 0, false);
            }
            var fm = props.Mesh(new Vector3(100, 0, fz));
            for (int i = 0; i < 4; i++)
                fm.AddBoxMinMax(new Vector3(-160f, 0.6f + i * 0.7f, fz - 0.03f), new Vector3(WorldShape.EastEdge, 0.64f + i * 0.7f, fz + 0.03f), Mat.Fence);
            fm.AddMesh(PrimitiveMeshes.Cylinder, Matrix4x4.TRS(new Vector3((WorldShape.EastEdge - 160f) * 0.5f, 3.1f, fz), Quaternion.Euler(0, 0, 90), new Vector3(0.6f, WorldShape.EastEdge + 160f, 0.6f)), Mat.Fence);
            bounds.AddMinMax(new Vector3(-160f, -2, fz - 0.2f), new Vector3(WorldShape.EastEdge, 4f, fz + 0.2f));

            // closed border toward 서울 (east)
            for (float z = -355f; z < WorldShape.NorthBank; z += 3.2f)
                props.Box(new Vector3(WorldShape.EastEdge - 1.5f, 0.55f, z), new Vector3(0.8f, 1.1f, 3f), Mat.Concrete, 0, false);
            props.Car(new Vector3(WorldShape.EastEdge - 6f, 0, -14f), 0, Mat.Green, true);
            props.Car(new Vector3(WorldShape.EastEdge - 6f, 0, -2f), 0, Mat.Green, true);
            SignBoard(new Vector3(WorldShape.EastEdge - 3f, 4.5f, -10f), -90f, "서울 방면 통제");

            // broken 강화대교 at the west end of 48번 국도
            float bx0 = WorldShape.WestBank - 2f;
            props.Mesh(new Vector3(bx0 - 20, 0, -10)).AddBoxMinMax(new Vector3(bx0 - 45f, 0.2f, -19f), new Vector3(bx0, 1.2f, -1f), Mat.Concrete);
            for (float x = bx0 - 10f; x > bx0 - 45f; x -= 15f)
                props.Mesh(new Vector3(x, 0, -10)).AddBoxMinMax(new Vector3(x - 1f, -6f, -12f), new Vector3(x + 1f, 0.2f, -8f), Mat.Concrete);
            for (float z = -20f; z <= 0f; z += 3.2f)
                props.Box(new Vector3(bx0 + 6f, 0.55f, z), new Vector3(3f, 1.1f, 0.8f), Mat.Concrete);
            props.Car(new Vector3(bx0 + 12f, 0, -6f), 80, Mat.White);
            props.Car(new Vector3(bx0 + 14f, 0, -15f), 110, Mat.MetalDark);
            SignBoard(new Vector3(bx0 + 8f, 3.5f, -10f), 90f, "강화대교 붕괴 · 통행 불가");
        }

        void SignBoard(Vector3 pos, float yaw, string text)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            props.Mesh(pos).AddBox(pos, new Vector3(text.Length * 0.55f + 1f, 1.4f, 0.15f), Mat.SignBoard, rot);
            props.Box(pos + Vector3.down * 2.2f, new Vector3(0.15f, 3f, 0.15f), Mat.Metal, 0, false);
            var go = new GameObject("Sign_" + text);
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(pos + rot * new Vector3(0, 0, -0.1f), rot);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text; tm.font = UIFactory.DefaultFont; tm.fontSize = 64; tm.characterSize = 0.09f;
            tm.anchor = TextAnchor.MiddleCenter; tm.color = Color.white;
            if (tm.font != null) go.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
        }

        void BuildStreetProps()
        {
            var spawn = new Vector2(40f, -66f);
            foreach (var r in Data.roads)
            {
                if (!r.major) continue;
                float len = r.horizontal ? r.area.Width : r.area.Depth;
                // street lights on both sides
                for (float t = 10f; t < len - 5f; t += 35f)
                {
                    if (r.horizontal)
                    {
                        float x = r.area.xMin + t;
                        if (!CrossesOtherRoad(x, r.area.zMin - 1f, r)) props.StreetLight(new Vector3(x, GroundTop, r.area.zMin - 0.9f), 0f);
                        if (!CrossesOtherRoad(x, r.area.zMax + 1f, r)) props.StreetLight(new Vector3(x + 17f, GroundTop, r.area.zMax + 0.9f), 180f);
                    }
                    else
                    {
                        float z = r.area.zMin + t;
                        if (!CrossesOtherRoad(r.area.xMin - 1f, z, r)) props.StreetLight(new Vector3(r.area.xMin - 0.9f, GroundTop, z), 90f);
                        if (!CrossesOtherRoad(r.area.xMax + 1f, z + 17f, r)) props.StreetLight(new Vector3(r.area.xMax + 0.9f, GroundTop, z + 17f), -90f);
                    }
                }
                // abandoned cars
                int cars = Mathf.RoundToInt(len / 30f);
                for (int i = 0; i < cars; i++)
                {
                    float t = rng.Range(5f, len - 5f);
                    float lane = rng.Range(-0.35f, 0.35f) * r.Width;
                    Vector3 p = r.horizontal ? new Vector3(r.area.xMin + t, 0.03f, r.area.Center.y + lane) : new Vector3(r.area.Center.x + lane, 0.03f, r.area.zMin + t);
                    if ((new Vector2(p.x, p.z) - spawn).sqrMagnitude < 100f) continue;
                    float yaw = (r.horizontal ? 90f : 0f) + rng.Range(-18f, 18f) + (rng.Chance(0.5f) ? 180f : 0f);
                    bool bus = r.Width > 20 && rng.Chance(0.08f);
                    props.Car(p, yaw, bus ? Mat.Green : RandomCarColor(), bus);
                }
            }
        }

        void BuildRegions()
        {
            var R = Data.regions;
            R.Add(new Region("구래동", new Area(-167, 190, 40, 324)));
            R.Add(new Region("마산동", new Area(-167, 60, 40, 190)));
            R.Add(new Region("장기동", new Area(40, 60, 150, 324)));
            R.Add(new Region("운양동", new Area(150, 60, 255, 324)));
            R.Add(new Region("풍무동", new Area(255, -10, 385, 324)));
            R.Add(new Region("사우동", new Area(40, -240, 255, -10)));
            R.Add(new Region("북변동", new Area(40, -360, 255, -240)));
            R.Add(new Region("걸포동", new Area(255, -360, 385, -120)));
            R.Add(new Region("양촌 산업단지", new Area(-167, -360, 40, -120)));
            R.Add(new Region("48번 국도 상권", new Area(-167, -120, 40, 60)));
            R.Add(new Region("문수산", new Area(-360, 120, -167, 324), 2));
            R.Add(new Region("애기봉", new Area(-260, 255, -170, 324), 3));
            R.Add(new Region("가현산", new Area(-360, -360, -167, -247), 2));
            R.Add(new Region("48번 국도", new Area(-357, -23, 385, 3), 2));
            R.Add(new Region("김포대로", new Area(31, -358, 49, 324), 1));
            R.Add(new Region("한강 철책길", new Area(-167, 305, 385, 330), 3));
        }
    }
}
