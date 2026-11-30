using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Survival
{
    public enum Mat
    {
        Concrete, WallWhite, WallBeige, WallGray, Brick, BrickDark, ApartmentWall, ApartmentAccent,
        Floor, FloorTile, Wood, WoodDark, Glass, WindowDark, Roof, RoofRed, Asphalt, Paving, LineWhite, LineYellow,
        Grass, GrassDark, Dirt, Field, Water, Metal, MetalDark, Red, Blue, Green, Yellow, Orange, White, Black,
        Fabric, FabricBlue, TreeTrunk, Leaves, LeavesDark, Greenhouse, Rock, Sand, Fence, SignBoard,
        ZombieSkin, ZombieSkinPale, ClothRed, ClothBlue, ClothGreen, ClothGray, ClothBrown, Pants,
        ItemFood, ItemDrink, ItemMed, ItemWeapon, ItemTool, Container, ContainerLooted, Door, Fridge, Count
    }

    /// <summary>
    /// Creates every material at runtime from two base materials. The base materials live in
    /// Resources/SurvivalMaterials (made by the editor setup script) so their shaders are
    /// included in phone builds. If they are missing (first run in the editor), the
    /// shader is looked up directly.
    /// </summary>
    public static class MaterialLibrary
    {
        struct Spec
        {
            public Color color; public float smooth; public bool transparent; public float metal;
            public Spec(Color c, float s = 0.15f, bool t = false, float m = 0f) { color = c; smooth = s; transparent = t; metal = m; }
        }

        static Material[] cache;
        static Material baseOpaque, baseTransparent;
        static readonly Dictionary<Color, Material> tinted = new Dictionary<Color, Material>();

        static Color C(int r, int g, int b, int a = 255) => new Color(r / 255f, g / 255f, b / 255f, a / 255f);

        static Spec Define(Mat m)
        {
            switch (m)
            {
                case Mat.Concrete: return new Spec(C(150, 150, 146));
                case Mat.WallWhite: return new Spec(C(222, 220, 212));
                case Mat.WallBeige: return new Spec(C(214, 198, 170));
                case Mat.WallGray: return new Spec(C(168, 170, 172));
                case Mat.Brick: return new Spec(C(150, 82, 62));
                case Mat.BrickDark: return new Spec(C(110, 64, 52));
                case Mat.ApartmentWall: return new Spec(C(232, 230, 224));
                case Mat.ApartmentAccent: return new Spec(C(96, 128, 150));
                case Mat.Floor: return new Spec(C(176, 160, 136), 0.25f);
                case Mat.FloorTile: return new Spec(C(196, 196, 190), 0.35f);
                case Mat.Wood: return new Spec(C(150, 112, 74), 0.2f);
                case Mat.WoodDark: return new Spec(C(96, 68, 46), 0.2f);
                case Mat.Glass: return new Spec(C(170, 205, 225, 70), 0.9f, true);
                case Mat.WindowDark: return new Spec(C(44, 58, 72), 0.8f);
                case Mat.Roof: return new Spec(C(120, 122, 120));
                case Mat.RoofRed: return new Spec(C(150, 60, 48));
                case Mat.Asphalt: return new Spec(C(58, 60, 62), 0.1f);
                case Mat.Paving: return new Spec(C(170, 164, 156));
                case Mat.LineWhite: return new Spec(C(235, 235, 230));
                case Mat.LineYellow: return new Spec(C(230, 190, 50));
                case Mat.Grass: return new Spec(C(92, 128, 64), 0.05f);
                case Mat.GrassDark: return new Spec(C(62, 96, 48), 0.05f);
                case Mat.Dirt: return new Spec(C(118, 96, 70), 0.05f);
                case Mat.Field: return new Spec(C(132, 140, 70), 0.05f);
                case Mat.Water: return new Spec(C(52, 88, 110, 190), 0.95f, true);
                case Mat.Metal: return new Spec(C(160, 164, 170), 0.5f, false, 0.6f);
                case Mat.MetalDark: return new Spec(C(70, 74, 80), 0.4f, false, 0.5f);
                case Mat.Red: return new Spec(C(170, 40, 36), 0.4f);
                case Mat.Blue: return new Spec(C(40, 80, 160), 0.4f);
                case Mat.Green: return new Spec(C(40, 130, 70), 0.4f);
                case Mat.Yellow: return new Spec(C(220, 180, 40), 0.4f);
                case Mat.Orange: return new Spec(C(220, 120, 30), 0.4f);
                case Mat.White: return new Spec(C(235, 235, 235), 0.4f);
                case Mat.Black: return new Spec(C(25, 25, 28), 0.4f);
                case Mat.Fabric: return new Spec(C(120, 90, 80), 0.05f);
                case Mat.FabricBlue: return new Spec(C(70, 90, 130), 0.05f);
                case Mat.TreeTrunk: return new Spec(C(90, 66, 48), 0.05f);
                case Mat.Leaves: return new Spec(C(70, 120, 50), 0.05f);
                case Mat.LeavesDark: return new Spec(C(46, 88, 40), 0.05f);
                case Mat.Greenhouse: return new Spec(C(230, 235, 235, 140), 0.6f, true);
                case Mat.Rock: return new Spec(C(120, 118, 112), 0.1f);
                case Mat.Sand: return new Spec(C(190, 176, 140), 0.05f);
                case Mat.Fence: return new Spec(C(90, 96, 90), 0.3f, false, 0.4f);
                case Mat.SignBoard: return new Spec(C(30, 60, 110), 0.5f);
                case Mat.ZombieSkin: return new Spec(C(120, 140, 108), 0.2f);
                case Mat.ZombieSkinPale: return new Spec(C(160, 162, 140), 0.2f);
                case Mat.ClothRed: return new Spec(C(120, 40, 40), 0.05f);
                case Mat.ClothBlue: return new Spec(C(50, 66, 110), 0.05f);
                case Mat.ClothGreen: return new Spec(C(60, 90, 60), 0.05f);
                case Mat.ClothGray: return new Spec(C(100, 100, 100), 0.05f);
                case Mat.ClothBrown: return new Spec(C(110, 84, 60), 0.05f);
                case Mat.Pants: return new Spec(C(50, 54, 70), 0.05f);
                case Mat.ItemFood: return new Spec(C(230, 150, 60), 0.3f);
                case Mat.ItemDrink: return new Spec(C(80, 170, 230), 0.5f);
                case Mat.ItemMed: return new Spec(C(235, 235, 235), 0.4f);
                case Mat.ItemWeapon: return new Spec(C(150, 150, 160), 0.5f, false, 0.5f);
                case Mat.ItemTool: return new Spec(C(230, 210, 60), 0.4f);
                case Mat.Container: return new Spec(C(160, 130, 96), 0.2f);
                case Mat.ContainerLooted: return new Spec(C(80, 66, 54), 0.1f);
                case Mat.Door: return new Spec(C(132, 96, 64), 0.25f);
                case Mat.Fridge: return new Spec(C(215, 220, 222), 0.6f);
                default: return new Spec(Color.magenta);
            }
        }

        public static Material Get(Mat m)
        {
            if (cache == null) cache = new Material[(int)Mat.Count];
            var mat = cache[(int)m];
            if (mat == null)
            {
                var s = Define(m);
                mat = Create(s.color, s.smooth, s.transparent, s.metal);
                mat.name = "Survival_" + m;
                cache[(int)m] = mat;
            }
            return mat;
        }

        /// <summary>An opaque material of any colour (cached).</summary>
        public static Material Tinted(Color c)
        {
            if (!tinted.TryGetValue(c, out var mat))
            {
                mat = Create(c, 0.3f, false, 0f);
                tinted[c] = mat;
            }
            return mat;
        }

        public static Material Create(Color color, float smoothness, bool transparent, float metallic)
        {
            LoadBases();
            var source = transparent ? baseTransparent : baseOpaque;
            Material m = source != null ? new Material(source) : new Material(FindLitShader());
            if (source == null && transparent) MakeTransparent(m);
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            m.enableInstancing = true;
            return m;
        }

        static void LoadBases()
        {
            if (baseOpaque == null) baseOpaque = Resources.Load<Material>("SurvivalMaterials/SurvivalLit");
            if (baseTransparent == null) baseTransparent = Resources.Load<Material>("SurvivalMaterials/SurvivalTransparent");
        }

        public static Shader FindLitShader()
        {
            var s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            if (s == null) s = Shader.Find("Unlit/Color");
            return s;
        }

        /// <summary>Switches a URP Lit or Standard material to alpha blending.</summary>
        public static void MakeTransparent(Material m)
        {
            if (m.HasProperty("_Surface"))
            {
                // URP Lit
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.SetShaderPassEnabled("ShadowCaster", false);
                m.SetShaderPassEnabled("DepthOnly", false);
            }
            else
            {
                // Built-in Standard
                m.SetFloat("_Mode", 3f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.One);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON");
                m.DisableKeyword("_ALPHABLEND_ON");
                m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            m.renderQueue = (int)RenderQueue.Transparent;
        }
    }
}
