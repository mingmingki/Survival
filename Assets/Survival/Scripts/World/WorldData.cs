using System.Collections.Generic;
using UnityEngine;

namespace Survival
{
    public enum District { NewTown, OldTown, Commercial, Industrial, Farmland, Park, Mountain, Apartment }

    public enum BuildingKind
    {
        Apartment, ShopHouse, Villa, Convenience, Office, Commercial, CityHall, Hospital, Police, School,
        Market, Mart, Warehouse, Factory, Greenhouse, Farmhouse, Pavilion, Observatory, GasStation
    }

    /// <summary>Rectangle on the ground (x = east, y = north/z).</summary>
    public struct Area
    {
        public float xMin, zMin, xMax, zMax;
        public Area(float x0, float z0, float x1, float z1) { xMin = Mathf.Min(x0, x1); zMin = Mathf.Min(z0, z1); xMax = Mathf.Max(x0, x1); zMax = Mathf.Max(z0, z1); }
        public float Width => xMax - xMin;
        public float Depth => zMax - zMin;
        public Vector2 Center => new Vector2((xMin + xMax) * 0.5f, (zMin + zMax) * 0.5f);
        public bool Contains(float x, float z) => x >= xMin && x <= xMax && z >= zMin && z <= zMax;
        public bool Overlaps(Area o, float pad = 0f) => xMin < o.xMax + pad && xMax > o.xMin - pad && zMin < o.zMax + pad && zMax > o.zMin - pad;
        public Area Inset(float d) => new Area(xMin + d, zMin + d, xMax - d, zMax - d);
        public Area Inset(float dx, float dz) => new Area(xMin + dx, zMin + dz, xMax - dx, zMax - dz);
        public float SqrDistance(float x, float z)
        {
            float dx = Mathf.Max(Mathf.Max(xMin - x, 0f), x - xMax);
            float dz = Mathf.Max(Mathf.Max(zMin - z, 0f), z - zMax);
            return dx * dx + dz * dz;
        }
    }

    public class RoadSpec
    {
        public Area area;
        public bool horizontal; // runs east-west
        public bool major;
        public RoadSpec(Area a, bool h, bool major) { area = a; horizontal = h; this.major = major; }
        public float Width => horizontal ? area.Depth : area.Width;
    }

    public class BuildingSpec
    {
        public int id;
        public BuildingKind kind;
        public District district;
        public Vector3 origin;   // world position of the local (0,0,0) front-left corner
        public float rotationY;  // 0 = front faces south (-z)
        public float width, depth;
        public int floors;
        public float floorHeight;
        public int seed;
        public string sign;      // optional Korean sign over the entrance
        public Mat wallMat = Mat.WallWhite;
        public int groundRole = -1; // RoomRole for the ground floor, or -1 for the kind's default
    }

    public class Region
    {
        public string name;
        public Area area;
        public int priority;
        public Region(string n, Area a, int p = 0) { name = n; area = a; priority = p; }
    }

    public class WorldData
    {
        public readonly List<RoadSpec> roads = new List<RoadSpec>();
        public readonly List<BuildingSpec> buildings = new List<BuildingSpec>();
        public readonly List<Region> regions = new List<Region>();
        public readonly List<Area> occupied = new List<Area>();
        public Vector3 playerSpawn;
        public float playerSpawnYaw;

        public string RegionName(Vector3 p)
        {
            Region best = null;
            foreach (var r in regions)
                if (r.area.Contains(p.x, p.z) && (best == null || r.priority > best.priority)) best = r;
            return best != null ? best.name : "김포";
        }

        public bool IsOnRoad(float x, float z)
        {
            foreach (var r in roads) if (r.area.Contains(x, z)) return true;
            return false;
        }

        public bool IsFree(Area a, float pad = 0.5f)
        {
            foreach (var o in occupied) if (o.Overlaps(a, pad)) return false;
            foreach (var r in roads) if (r.area.Overlaps(a, pad)) return false;
            return true;
        }
    }
}
