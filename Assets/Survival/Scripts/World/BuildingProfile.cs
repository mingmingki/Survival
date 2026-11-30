using UnityEngine;

namespace Survival
{
    public enum CorePos { None, BackLeft, BackCenter }

    public enum RoomRole { Living, Bedroom, Kitchen, Bathroom, Store, Restaurant, Pharmacy, Office, Lobby, Ward, MedRoom, Locker, Classroom, Market, Warehouse, Machines, Farm, Cafe }

    /// <summary>A piece of furniture. If <see cref="table"/> is set it can be searched for loot.</summary>
    public class FurnitureDef
    {
        public string label;
        public float w, d, h; // width along the wall, depth out from the wall, height
        public Mat mat;
        public string table;
        public bool centre;   // placed in rows in the middle of the room
        public FurnitureDef(string label, float w, float d, float h, Mat mat, string table = null, bool centre = false)
        { this.label = label; this.w = w; this.d = d; this.h = h; this.mat = mat; this.table = table; this.centre = centre; }
    }

    public static class Furniture
    {
        public static readonly FurnitureDef Bed = new FurnitureDef("침대", 1.1f, 2.0f, 0.5f, Mat.Fabric);
        public static readonly FurnitureDef Wardrobe = new FurnitureDef("옷장", 1.2f, 0.6f, 2.0f, Mat.WoodDark, "wardrobe");
        public static readonly FurnitureDef Desk = new FurnitureDef("책상", 1.2f, 0.6f, 0.75f, Mat.Wood, "desk");
        public static readonly FurnitureDef Sofa = new FurnitureDef("소파", 2.0f, 0.85f, 0.8f, Mat.FabricBlue);
        public static readonly FurnitureDef TvStand = new FurnitureDef("TV장", 1.6f, 0.45f, 0.55f, Mat.WoodDark, "desk");
        public static readonly FurnitureDef CoffeeTable = new FurnitureDef("탁자", 1.0f, 0.6f, 0.4f, Mat.Wood, null, true);
        public static readonly FurnitureDef Fridge = new FurnitureDef("냉장고", 0.8f, 0.7f, 1.8f, Mat.Fridge, "fridge");
        public static readonly FurnitureDef Counter = new FurnitureDef("싱크대", 2.0f, 0.6f, 0.9f, Mat.WallWhite, "kitchen");
        public static readonly FurnitureDef DiningTable = new FurnitureDef("식탁", 1.4f, 0.9f, 0.75f, Mat.Wood, null, true);
        public static readonly FurnitureDef BathCabinet = new FurnitureDef("욕실장", 0.7f, 0.35f, 0.9f, Mat.White, "bathroom");
        public static readonly FurnitureDef StoreShelf = new FurnitureDef("진열대", 2.0f, 0.6f, 1.7f, Mat.Metal, "store");
        public static readonly FurnitureDef StoreShelfRow = new FurnitureDef("진열대", 2.4f, 0.8f, 1.5f, Mat.Metal, "store", true);
        public static readonly FurnitureDef Checkout = new FurnitureDef("계산대", 1.6f, 0.7f, 1.0f, Mat.WallGray, "desk");
        public static readonly FurnitureDef MedShelf = new FurnitureDef("약품 선반", 1.6f, 0.5f, 1.8f, Mat.White, "pharmacy");
        public static readonly FurnitureDef OfficeDesk = new FurnitureDef("사무용 책상", 1.4f, 0.7f, 0.75f, Mat.WallGray, "office", true);
        public static readonly FurnitureDef Filing = new FurnitureDef("서류함", 0.5f, 0.6f, 1.3f, Mat.MetalDark, "office");
        public static readonly FurnitureDef Locker = new FurnitureDef("사물함", 1.0f, 0.5f, 1.9f, Mat.Metal, "locker");
        public static readonly FurnitureDef HospitalBed = new FurnitureDef("병원 침대", 1.0f, 2.0f, 0.7f, Mat.White);
        public static readonly FurnitureDef HospitalCabinet = new FurnitureDef("의약품 수납장", 1.2f, 0.5f, 1.8f, Mat.White, "hospital");
        public static readonly FurnitureDef ClassDesk = new FurnitureDef("학생 책상", 0.7f, 0.5f, 0.7f, Mat.Wood, null, true);
        public static readonly FurnitureDef TeacherDesk = new FurnitureDef("교탁", 1.4f, 0.7f, 0.9f, Mat.WoodDark, "desk");
        public static readonly FurnitureDef Stall = new FurnitureDef("가판대", 2.0f, 1.0f, 1.0f, Mat.Wood, "market", true);
        public static readonly FurnitureDef Crate = new FurnitureDef("상자", 1.2f, 1.2f, 1.2f, Mat.Wood, "crate", true);
        public static readonly FurnitureDef Pallet = new FurnitureDef("팔레트", 1.2f, 1.0f, 0.9f, Mat.WoodDark, null, true);
        public static readonly FurnitureDef Machine = new FurnitureDef("기계", 2.5f, 1.5f, 1.6f, Mat.MetalDark, null, true);
        public static readonly FurnitureDef Toolbox = new FurnitureDef("공구함", 0.8f, 0.5f, 0.9f, Mat.Red, "tools");
        public static readonly FurnitureDef PlantBed = new FurnitureDef("밭고랑", 1.0f, 5.0f, 0.3f, Mat.Dirt, null, true);
        public static readonly FurnitureDef Table = new FurnitureDef("테이블", 0.9f, 0.9f, 0.75f, Mat.Wood, null, true);
        public static readonly FurnitureDef Bench = new FurnitureDef("벤치", 1.6f, 0.5f, 0.45f, Mat.Wood);
        public static readonly FurnitureDef Reception = new FurnitureDef("안내 데스크", 2.4f, 0.8f, 1.05f, Mat.WallGray, "desk", true);

        public static FurnitureDef[] WallItems(RoomRole r)
        {
            switch (r)
            {
                case RoomRole.Living: return new[] { Sofa, TvStand, Desk };
                case RoomRole.Bedroom: return new[] { Bed, Wardrobe, Desk };
                case RoomRole.Kitchen: return new[] { Counter, Fridge, Counter };
                case RoomRole.Bathroom: return new[] { BathCabinet };
                case RoomRole.Store: return new[] { StoreShelf, StoreShelf, StoreShelf, Checkout, Fridge };
                case RoomRole.Restaurant: return new[] { Counter, Fridge };
                case RoomRole.Cafe: return new[] { Counter, Fridge, Bench };
                case RoomRole.Pharmacy: return new[] { MedShelf, MedShelf, MedShelf, Checkout };
                case RoomRole.Office: return new[] { Filing, Filing, Desk };
                case RoomRole.Lobby: return new[] { Bench, Bench, Filing };
                case RoomRole.Ward: return new[] { HospitalBed, HospitalBed, HospitalBed, HospitalCabinet };
                case RoomRole.MedRoom: return new[] { HospitalCabinet, MedShelf, Filing };
                case RoomRole.Locker: return new[] { Locker, Locker, Locker, Locker, Desk };
                case RoomRole.Classroom: return new[] { TeacherDesk, Filing };
                case RoomRole.Market: return new[] { Stall, Stall };
                case RoomRole.Warehouse: return new[] { Toolbox, Crate };
                case RoomRole.Machines: return new[] { Toolbox, Toolbox, Filing };
                case RoomRole.Farm: return new[] { Toolbox };
                default: return new FurnitureDef[0];
            }
        }

        public static FurnitureDef CentreItem(RoomRole r)
        {
            switch (r)
            {
                case RoomRole.Living: return CoffeeTable;
                case RoomRole.Kitchen: return DiningTable;
                case RoomRole.Store: return StoreShelfRow;
                case RoomRole.Restaurant: return Table;
                case RoomRole.Cafe: return Table;
                case RoomRole.Office: return OfficeDesk;
                case RoomRole.Lobby: return Reception;
                case RoomRole.Classroom: return ClassDesk;
                case RoomRole.Market: return Stall;
                case RoomRole.Warehouse: return Crate;
                case RoomRole.Machines: return Machine;
                case RoomRole.Farm: return PlantBed;
                default: return null;
            }
        }

        /// <summary>True if many copies are laid out in a grid (desks, shelves, crates).</summary>
        public static bool CentreIsGrid(RoomRole r)
        {
            switch (r)
            {
                case RoomRole.Store: case RoomRole.Restaurant: case RoomRole.Cafe: case RoomRole.Office:
                case RoomRole.Classroom: case RoomRole.Market: case RoomRole.Warehouse: case RoomRole.Machines: case RoomRole.Farm:
                    return true;
                default: return false;
            }
        }
    }

    /// <summary>How a kind of building looks and is laid out inside.</summary>
    public class BuildingProfile
    {
        public float fh = 3f;
        public bool roofAccess = true;
        public CorePos core = CorePos.BackLeft;
        public float roomTarget = 4.5f;
        public bool groundOpen, upperOpen;
        public Mat wall = Mat.WallWhite, accent = Mat.Concrete, floor = Mat.Floor, roof = Mat.Roof, door = Mat.Door;
        public bool storefront;
        public bool parapet = true;
        public bool windows = true;
        public bool see_through;
        public RoomRole[] groundRoles = { RoomRole.Living };
        public RoomRole[] upperRoles = { RoomRole.Living, RoomRole.Bedroom, RoomRole.Kitchen };
        public float doorChance = 0.5f;
        public float closedChance = 0.5f;
        public string floorLoot = "floor_home";
        public float windowSill = 0.9f, windowTop = 2.3f;

        public static BuildingProfile For(BuildingSpec s)
        {
            var p = new BuildingProfile { fh = s.floorHeight, wall = s.wallMat };
            var home = new[] { RoomRole.Living, RoomRole.Bedroom, RoomRole.Bedroom, RoomRole.Kitchen, RoomRole.Bathroom };
            switch (s.kind)
            {
                case BuildingKind.Apartment:
                    p.core = CorePos.BackCenter; p.roomTarget = 4.3f; p.groundRoles = home; p.upperRoles = home;
                    p.accent = Mat.ApartmentAccent; p.floor = Mat.Wood; p.doorChance = 0.6f;
                    break;
                case BuildingKind.Villa:
                    p.roomTarget = 4f; p.groundRoles = home; p.upperRoles = home; p.floor = Mat.Wood; p.accent = Mat.WallGray;
                    break;
                case BuildingKind.ShopHouse:
                    p.groundOpen = true; p.storefront = true; p.groundRoles = new[] { RoomRole.Store, RoomRole.Restaurant, RoomRole.Cafe, RoomRole.Pharmacy, RoomRole.Store };
                    p.upperRoles = home; p.floorLoot = "floor_shop"; p.floor = Mat.FloorTile;
                    break;
                case BuildingKind.Convenience:
                    p.roofAccess = false; p.core = CorePos.None; p.groundOpen = true; p.storefront = true;
                    p.groundRoles = new[] { RoomRole.Store }; p.floorLoot = "floor_shop"; p.floor = Mat.FloorTile; p.closedChance = 0.3f;
                    break;
                case BuildingKind.Office:
                case BuildingKind.Commercial:
                    p.roomTarget = 6f; p.groundOpen = true; p.storefront = true; p.floor = Mat.FloorTile;
                    p.groundRoles = new[] { RoomRole.Store, RoomRole.Cafe, RoomRole.Restaurant, RoomRole.Pharmacy };
                    p.upperRoles = new[] { RoomRole.Office, RoomRole.Office, RoomRole.Classroom, RoomRole.Cafe };
                    p.floorLoot = "floor_shop";
                    break;
                case BuildingKind.CityHall:
                    p.core = CorePos.BackCenter; p.roomTarget = 6.5f; p.groundOpen = true; p.floor = Mat.FloorTile;
                    p.groundRoles = new[] { RoomRole.Lobby }; p.upperRoles = new[] { RoomRole.Office, RoomRole.Office, RoomRole.Locker };
                    p.floorLoot = "floor_work"; p.accent = Mat.WallGray;
                    break;
                case BuildingKind.Hospital:
                    p.core = CorePos.BackCenter; p.roomTarget = 5.5f; p.floor = Mat.FloorTile;
                    p.groundRoles = new[] { RoomRole.Lobby, RoomRole.Pharmacy, RoomRole.MedRoom }; p.upperRoles = new[] { RoomRole.Ward, RoomRole.Ward, RoomRole.MedRoom, RoomRole.Office };
                    p.floorLoot = "floor_work"; p.accent = Mat.Blue; p.doorChance = 0.7f;
                    break;
                case BuildingKind.Police:
                    p.roomTarget = 5f; p.floor = Mat.FloorTile; p.groundRoles = new[] { RoomRole.Lobby, RoomRole.Office, RoomRole.Locker };
                    p.upperRoles = new[] { RoomRole.Office, RoomRole.Locker }; p.floorLoot = "floor_work"; p.accent = Mat.Blue; p.doorChance = 0.7f;
                    break;
                case BuildingKind.School:
                    p.roomTarget = 7f; p.floor = Mat.Wood; p.groundRoles = new[] { RoomRole.Classroom, RoomRole.Office };
                    p.upperRoles = new[] { RoomRole.Classroom }; p.floorLoot = "floor_home"; p.doorChance = 0.8f;
                    break;
                case BuildingKind.Market:
                    p.roofAccess = false; p.core = CorePos.None; p.groundOpen = true; p.storefront = true;
                    p.groundRoles = new[] { RoomRole.Market }; p.floorLoot = "floor_shop"; p.windowSill = 2.6f; p.windowTop = 4.2f;
                    break;
                case BuildingKind.Mart:
                    p.groundOpen = true; p.upperOpen = true; p.storefront = true; p.floor = Mat.FloorTile;
                    p.groundRoles = new[] { RoomRole.Store }; p.upperRoles = new[] { RoomRole.Store };
                    p.floorLoot = "floor_shop"; p.windowSill = 3.0f; p.windowTop = 4.2f;
                    break;
                case BuildingKind.Warehouse:
                    p.roofAccess = false; p.core = CorePos.None; p.groundOpen = true; p.groundRoles = new[] { RoomRole.Warehouse };
                    p.floorLoot = "floor_work"; p.floor = Mat.Concrete; p.windowSill = 4.5f; p.windowTop = 5.8f;
                    break;
                case BuildingKind.Factory:
                    p.groundOpen = true; p.groundRoles = new[] { RoomRole.Machines }; p.upperRoles = new[] { RoomRole.Office, RoomRole.Locker };
                    p.floorLoot = "floor_work"; p.floor = Mat.Concrete; p.roomTarget = 6f;
                    break;
                case BuildingKind.Greenhouse:
                    p.roofAccess = false; p.core = CorePos.None; p.groundOpen = true; p.groundRoles = new[] { RoomRole.Farm };
                    p.windows = false; p.see_through = true; p.parapet = false; p.floor = Mat.Dirt; p.floorLoot = "floor_outdoor";
                    break;
                case BuildingKind.Farmhouse:
                    p.roomTarget = 4f; p.groundRoles = home; p.upperRoles = home; p.roof = Mat.RoofRed; p.floor = Mat.Wood;
                    p.roofAccess = s.floors > 1; if (!p.roofAccess && s.floors == 1) p.core = CorePos.None;
                    break;
                case BuildingKind.Observatory:
                    p.roomTarget = 5f; p.groundRoles = new[] { RoomRole.Lobby }; p.upperRoles = new[] { RoomRole.Office, RoomRole.Lobby };
                    p.floorLoot = "floor_work"; p.accent = Mat.WallGray;
                    break;
            }
            // Not deep enough for a staircase: single storey, no roof access.
            if (p.core != CorePos.None && s.depth < 10.5f)
            {
                p.core = CorePos.None;
                p.roofAccess = false;
            }
            return p;
        }
    }
}
