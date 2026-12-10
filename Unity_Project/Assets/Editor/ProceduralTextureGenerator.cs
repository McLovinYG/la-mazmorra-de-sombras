#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MazmorraDeSombras.EditorTools
{
    public struct GeneratedUISprites
    {
        public Sprite PanelDark;
        public Sprite ButtonNormal;
        public Sprite ButtonHover;
        public Sprite ButtonPressed;
        public Sprite InputFieldBg;
        public Sprite DividerRunic;
    }

    /// <summary>
    /// Generador procedural PBR de alta resolución (1024x1024) con Normal Maps (Sobel),
    /// Metallic/Smoothness, Emission HDR y Sprites UI 9-Slice en Assets/Textures/UI/.
    /// Detecta automáticamente URP o Built-in para evitar materiales rosas.
    /// </summary>
    public static class ProceduralTextureGenerator
    {
        private const string TexturesFolder = "Assets/Textures";
        private const string UITexturesFolder = "Assets/Textures/UI";
        private const string MaterialsFolder = "Assets/Materials";
        private const int TexSize = 1024;

        public static Dictionary<string, Material> GenerateAllMaterials()
        {
            EnsureFolder(TexturesFolder);
            EnsureFolder(UITexturesFolder);
            EnsureFolder(MaterialsFolder);

            Shader litShader = DetectLitShader();
            var mats = new Dictionary<string, Material>();

            // --- ENTORNO 1024x1024 PBR ---
            mats["Mat_StoneFloor"] = CreateTexturedMaterial(
                "Mat_StoneFloor", litShader,
                GenerateWetStoneFloor(new Color(0.14f, 0.15f, 0.19f), new Color(0.07f, 0.16f, 0.08f)),
                metallic: 0.14f, smoothness: 0.48f, tiling: new Vector2(3f, 3f), bumpScale: 1.4f);

            mats["Mat_DungeonWall"] = CreateTexturedMaterial(
                "Mat_DungeonWall", litShader,
                GenerateBeveledBricks(new Color(0.19f, 0.18f, 0.21f), new Color(0.05f, 0.05f, 0.06f)),
                metallic: 0.08f, smoothness: 0.26f, tiling: new Vector2(2f, 1.5f), bumpScale: 1.5f);

            mats["Mat_TreasuryFloor"] = CreateTexturedMaterial(
                "Mat_TreasuryFloor", litShader,
                GenerateBlackGoldMarble(new Color(0.06f, 0.06f, 0.09f), new Color(0.92f, 0.75f, 0.24f)),
                metallic: 0.42f, smoothness: 0.82f, tiling: new Vector2(2f, 2f), bumpScale: 0.45f);

            mats["Mat_TreasuryGold"] = CreateSolidMaterial(
                "Mat_TreasuryGold", litShader, new Color(0.95f, 0.76f, 0.22f),
                0.90f, 0.82f, new Color(0.28f, 0.18f, 0.02f));

            mats["Mat_DoorWood"] = CreateTexturedMaterial(
                "Mat_DoorWood", litShader,
                GenerateAgedWood(new Color(0.23f, 0.13f, 0.07f), false),
                metallic: 0.15f, smoothness: 0.32f, tiling: Vector2.one, bumpScale: 1.1f);

            mats["Mat_DoorLocked"] = CreateTexturedMaterial(
                "Mat_DoorLocked", litShader,
                GenerateAgedWood(new Color(0.16f, 0.06f, 0.06f), true),
                metallic: 0.48f, smoothness: 0.58f, tiling: Vector2.one, bumpScale: 1.2f,
                emission: new Color(0.85f, 0.22f, 0.06f));

            mats["Mat_PedestalStone"] = CreateTexturedMaterial(
                "Mat_PedestalStone", litShader,
                GenerateBlackGoldMarble(new Color(0.11f, 0.11f, 0.15f), new Color(0.68f, 0.54f, 0.22f)),
                metallic: 0.30f, smoothness: 0.65f, tiling: new Vector2(1.5f, 1.5f), bumpScale: 0.7f);

            mats["Mat_TorchFlame"] = CreateSolidMaterial(
                "Mat_TorchFlame", litShader, new Color(1.0f, 0.60f, 0.14f),
                0f, 0.9f, new Color(2.8f, 1.25f, 0.20f));

            // --- PERSONAJES Y ENEMIGOS PBR ---
            mats["Mat_SteelBrushed"] = CreateTexturedMaterial(
                "Mat_SteelBrushed", litShader,
                GenerateBrushedMetal(new Color(0.58f, 0.62f, 0.68f)),
                metallic: 0.88f, smoothness: 0.72f, tiling: Vector2.one, bumpScale: 0.45f);

            mats["Mat_GoldTrim"] = CreateSolidMaterial(
                "Mat_GoldTrim", litShader, new Color(0.90f, 0.72f, 0.22f),
                0.88f, 0.78f, new Color(0.16f, 0.11f, 0.02f));

            mats["Mat_DarkLeather"] = CreateTexturedMaterial(
                "Mat_DarkLeather", litShader,
                GenerateStitchedLeather(new Color(0.13f, 0.11f, 0.10f)),
                metallic: 0.12f, smoothness: 0.35f, tiling: Vector2.one, bumpScale: 0.8f);

            mats["Mat_CrimsonCape"] = CreateTexturedMaterial(
                "Mat_CrimsonCape", litShader,
                GenerateClothWeave(new Color(0.55f, 0.08f, 0.10f)),
                metallic: 0.04f, smoothness: 0.18f, tiling: new Vector2(2f, 2f), bumpScale: 0.6f);

            mats["Mat_MageRobe"] = CreateTexturedMaterial(
                "Mat_MageRobe", litShader,
                GenerateClothWeave(new Color(0.14f, 0.11f, 0.34f)),
                metallic: 0.10f, smoothness: 0.28f, tiling: new Vector2(2f, 2f), bumpScale: 0.6f);

            mats["Mat_MageCrystal"] = CreateSolidMaterial(
                "Mat_MageCrystal", litShader, new Color(0.32f, 0.62f, 1.0f),
                0.2f, 0.95f, new Color(0.55f, 1.35f, 2.6f));

            mats["Mat_RogueEmerald"] = CreateSolidMaterial(
                "Mat_RogueEmerald", litShader, new Color(0.15f, 0.90f, 0.48f),
                0.2f, 0.9f, new Color(0.30f, 1.8f, 0.85f));

            mats["Mat_BoneCracked"] = CreateTexturedMaterial(
                "Mat_BoneCracked", litShader,
                GenerateCrackedBone(new Color(0.84f, 0.80f, 0.70f)),
                metallic: 0.05f, smoothness: 0.32f, tiling: Vector2.one, bumpScale: 1.0f);

            mats["Mat_OrcSkin"] = CreateTexturedMaterial(
                "Mat_OrcSkin", litShader,
                GenerateOrcSkin(new Color(0.24f, 0.42f, 0.18f)),
                metallic: 0.06f, smoothness: 0.28f, tiling: Vector2.one, bumpScale: 1.15f);

            mats["Mat_WraithGhost"] = CreateSolidMaterial(
                "Mat_WraithGhost", litShader, new Color(0.18f, 0.42f, 0.72f, 0.85f),
                0.15f, 0.85f, new Color(0.25f, 0.95f, 1.85f));

            mats["Mat_KnightBlackArmor"] = CreateTexturedMaterial(
                "Mat_KnightBlackArmor", litShader,
                GenerateBrushedMetal(new Color(0.14f, 0.13f, 0.17f)),
                metallic: 0.92f, smoothness: 0.74f, tiling: Vector2.one, bumpScale: 0.6f);

            mats["Mat_KnightRuneRed"] = CreateSolidMaterial(
                "Mat_KnightRuneRed", litShader, new Color(0.95f, 0.16f, 0.08f),
                0.3f, 0.9f, new Color(2.6f, 0.35f, 0.10f));

            mats["Mat_KnightPurpleCape"] = CreateTexturedMaterial(
                "Mat_KnightPurpleCape", litShader,
                GenerateClothWeave(new Color(0.24f, 0.07f, 0.28f)),
                metallic: 0.05f, smoothness: 0.20f, tiling: Vector2.one, bumpScale: 0.65f);

            mats["Mat_EyeRedGlow"] = CreateSolidMaterial(
                "Mat_EyeRedGlow", litShader, new Color(1f, 0.12f, 0.08f),
                0f, 0.9f, new Color(2.8f, 0.2f, 0.1f));

            mats["Mat_EyeCyanGlow"] = CreateSolidMaterial(
                "Mat_EyeCyanGlow", litShader, new Color(0.15f, 0.95f, 1f),
                0f, 0.9f, new Color(0.3f, 2.2f, 2.6f));

            mats["Mat_RustyIron"] = CreateTexturedMaterial(
                "Mat_RustyIron", litShader,
                GenerateBrushedMetal(new Color(0.34f, 0.24f, 0.18f)),
                metallic: 0.68f, smoothness: 0.28f, tiling: Vector2.one, bumpScale: 0.9f);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return mats;
        }

        public static GeneratedUISprites GenerateUISprites()
        {
            EnsureFolder(TexturesFolder);
            EnsureFolder(UITexturesFolder);

            var sprites = new GeneratedUISprites
            {
                PanelDark = SaveUISprite9Slice("UI_PanelDark", BuildOrnamentalPanel(256, 256, new Color(0.06f, 0.07f, 0.11f, 0.94f), new Color(0.11f, 0.13f, 0.19f, 0.94f), new Color(0.82f, 0.65f, 0.26f, 1f)), 24),
                ButtonNormal = SaveUISprite9Slice("UI_ButtonNormal", BuildOrnamentalPanel(192, 96, new Color(0.11f, 0.13f, 0.20f, 0.96f), new Color(0.18f, 0.20f, 0.28f, 0.96f), new Color(0.76f, 0.60f, 0.25f, 1f)), 24),
                ButtonHover = SaveUISprite9Slice("UI_ButtonHover", BuildOrnamentalPanel(192, 96, new Color(0.20f, 0.18f, 0.14f, 0.98f), new Color(0.34f, 0.28f, 0.16f, 0.98f), new Color(1.0f, 0.84f, 0.36f, 1f)), 24),
                ButtonPressed = SaveUISprite9Slice("UI_ButtonPressed", BuildOrnamentalPanel(192, 96, new Color(0.07f, 0.08f, 0.12f, 1f), new Color(0.12f, 0.10f, 0.08f, 1f), new Color(0.65f, 0.50f, 0.18f, 1f)), 24),
                InputFieldBg = SaveUISprite9Slice("UI_InputField", BuildOrnamentalPanel(192, 96, new Color(0.04f, 0.05f, 0.08f, 0.98f), new Color(0.07f, 0.08f, 0.12f, 0.98f), new Color(0.45f, 0.38f, 0.20f, 1f)), 24),
                DividerRunic = SaveUISprite9Slice("UI_DividerRunic", BuildRunicDivider(256, 16, new Color(0.85f, 0.68f, 0.28f, 0.95f)), 4)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return sprites;
        }

        private static Texture2D BuildOrnamentalPanel(int w, int h, Color bottomCol, Color topCol, Color goldBorder)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float ty = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dy = Mathf.Min(y, h - 1 - y);
                    int d = Mathf.Min(dx, dy);

                    float grain = (Mathf.PerlinNoise(x * 0.08f, y * 0.08f) - 0.5f) * 0.05f;
                    Color c = Color.Lerp(bottomCol, topCol, ty) + new Color(grain, grain, grain, 0f);

                    // Marco doble dorado + esquinas estilizadas
                    if (d <= 2) c = goldBorder;
                    else if (d == 5 || d == 6) c = goldBorder * 0.65f;
                    else if (dx < 14 && dy < 14 && (dx + dy) < 16) c = Color.Lerp(c, goldBorder, 0.75f);

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildRunicDivider(int w, int h, Color gold)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            int midY = h / 2;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float fx = 1f - Mathf.Abs((x - w * 0.5f) / (w * 0.5f));
                    float distY = Mathf.Abs(y - midY);
                    bool centerDiamond = Mathf.Abs(x - w * 0.5f) + distY < 6f;
                    float alpha = centerDiamond ? 1f : (distY <= 1f ? fx * 0.9f : 0f);
                    tex.SetPixel(x, y, new Color(gold.r, gold.g, gold.b, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Sprite SaveUISprite9Slice(string name, Texture2D tex, int border)
        {
            string path = $"{UITexturesFolder}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(path) is TextureImporter imp)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.mipmapEnabled = false;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.filterMode = FilterMode.Bilinear;
                imp.spritePixelsPerUnit = 100f;
                imp.spriteBorder = new Vector4(border, border, border, border);
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Shader DetectLitShader()
        {
            bool isURP = GraphicsSettings.currentRenderPipeline != null &&
                         GraphicsSettings.currentRenderPipeline.GetType().Name.Contains("Universal");
            Shader s = isURP ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
            return s != null ? s : Shader.Find("Standard");
        }

        private static Material CreateSolidMaterial(string name, Shader shader, Color baseColor, float metallic, float smoothness, Color? emission = null)
        {
            string matPath = $"{MaterialsFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = shader;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateTexturedMaterial(
            string name, Shader shader, (Texture2D albedo, float[,] heights) gen,
            float metallic, float smoothness, Vector2 tiling, float bumpScale, Color? emission = null)
        {
            string albedoPath = $"{TexturesFolder}/{name}_Albedo.png";
            string normalPath = $"{TexturesFolder}/{name}_Normal.png";

            SaveTexturePNG(gen.albedo, albedoPath, false);
            Texture2D normalTex = GenerateNormalMapSobel(gen.heights, 2.8f);
            SaveTexturePNG(normalTex, normalPath, true);

            Object.DestroyImmediate(gen.albedo);
            Object.DestroyImmediate(normalTex);

            AssetDatabase.ImportAsset(albedoPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(normalPath, ImportAssetOptions.ForceUpdate);

            Texture2D loadedAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            Texture2D loadedNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);

            Material mat = CreateSolidMaterial(name, shader, Color.white, metallic, smoothness, emission);
            if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", loadedAlbedo); mat.SetTextureScale("_BaseMap", tiling); }
            if (mat.HasProperty("_MainTex")) { mat.SetTexture("_MainTex", loadedAlbedo); mat.SetTextureScale("_MainTex", tiling); }

            if (loadedNormal != null && mat.HasProperty("_BumpMap"))
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", loadedNormal);
                mat.SetTextureScale("_BumpMap", tiling);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SaveTexturePNG(Texture2D tex, string path, bool isNormal)
        {
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is TextureImporter imp)
            {
                imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                imp.maxTextureSize = TexSize;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.filterMode = FilterMode.Trilinear;
                imp.anisoLevel = 8;
                imp.SaveAndReimport();
            }
        }

        // --- GENERADORES PROCEDURALES 1024x1024 ---
        private static (Texture2D, float[,]) GenerateWetStoneFloor(Color stone, Color moss)
        {
            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            var h = new float[TexSize, TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float u = (float)x / TexSize * 4f;
                    float v = (float)y / TexSize * 4f;
                    float fx = u - Mathf.Floor(u);
                    float fy = v - Mathf.Floor(v);
                    bool seam = fx < 0.038f || fx > 0.962f || fy < 0.038f || fy > 0.962f;

                    float n1 = Mathf.PerlinNoise(x * 0.015f, y * 0.015f);
                    float n2 = Mathf.PerlinNoise(x * 0.06f, y * 0.06f);
                    float crack = Mathf.Abs(Mathf.PerlinNoise(x * 0.03f + 10f, y * 0.03f + 10f) - 0.5f);
                    bool isCrack = crack < 0.014f;

                    float height = seam ? 0.08f : (isCrack ? 0.25f : 0.62f + n1 * 0.24f + n2 * 0.14f);
                    h[x, y] = height;

                    Color c = seam ? stone * 0.28f : stone * (0.72f + n1 * 0.36f + n2 * 0.18f);
                    if (isCrack) c *= 0.55f;
                    if (seam && n1 > 0.48f) c = Color.Lerp(c, moss, (n1 - 0.48f) * 2.2f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return (tex, h);
        }

        private static (Texture2D, float[,]) GenerateBeveledBricks(Color brick, Color mortar)
        {
            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            var h = new float[TexSize, TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                float rf = (float)y / TexSize * 10f;
                int row = Mathf.FloorToInt(rf);
                float fy = rf - row;
                for (int x = 0; x < TexSize; x++)
                {
                    float cf = (float)x / TexSize * 5f + (row % 2 == 0 ? 0f : 0.5f);
                    float fx = cf - Mathf.Floor(cf);
                    float bevel = Mathf.Min(Mathf.Min(fx, 1f - fx) * 14f, Mathf.Min(fy, 1f - fy) * 10f);
                    bool isMortar = fx < 0.04f || fy < 0.07f;

                    float n = Mathf.PerlinNoise(x * 0.025f, y * 0.025f) * 0.65f + Mathf.PerlinNoise(x * 0.09f, y * 0.09f) * 0.35f;
                    float grime = Mathf.Clamp01(1f - bevel) * 0.35f;
                    h[x, y] = isMortar ? 0.10f : Mathf.Clamp01(0.45f + Mathf.Clamp01(bevel) * 0.30f + n * 0.25f);
                    Color c = isMortar ? mortar : brick * (0.72f + n * 0.42f - grime);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return (tex, h);
        }

        private static (Texture2D, float[,]) GenerateBlackGoldMarble(Color dark, Color gold)
        {
            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            var h = new float[TexSize, TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.008f, y * 0.008f) + Mathf.PerlinNoise(x * 0.03f, y * 0.03f) * 0.35f;
                    float vein = Mathf.Abs(Mathf.Sin((x * 0.014f + y * 0.010f) + n * 5.8f));
                    float mask = vein < 0.07f ? 1f - (vein / 0.07f) : 0f;
                    h[x, y] = 0.5f + n * 0.15f + mask * 0.25f;
                    tex.SetPixel(x, y, Color.Lerp(dark * (0.80f + n * 0.28f), gold, mask * 0.9f));
                }
            }
            tex.Apply();
            return (tex, h);
        }

        private static (Texture2D, float[,]) GenerateAgedWood(Color wood, bool withRune)
        {
            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            var h = new float[TexSize, TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float p = ((float)x / TexSize) * 5f;
                    bool gap = (p - Mathf.Floor(p)) < 0.035f;
                    float grain = Mathf.PerlinNoise(x * 0.09f, y * 0.012f);
                    h[x, y] = gap ? 0.10f : 0.65f + grain * 0.28f;
                    Color c = gap ? wood * 0.25f : wood * (0.72f + grain * 0.48f);

                    if (withRune)
                    {
                        float dx = (x - TexSize * 0.5f) / (TexSize * 0.20f);
                        float dy = (y - TexSize * 0.5f) / (TexSize * 0.20f);
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (Mathf.Abs(dist - 0.85f) < 0.08f || (Mathf.Abs(dx) < 0.08f && dist < 0.85f))
                            c = new Color(1f, 0.32f, 0.10f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return (tex, h);
        }

        private static (Texture2D, float[,]) GenerateBrushedMetal(Color baseCol)
        {
            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            var h = new float[TexSize, TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float streak = Mathf.PerlinNoise(x * 0.015f, y * 0.16f);
                    float fine = Mathf.PerlinNoise(x * 0.08f, y * 0.08f);
                    h[x, y] = 0.55f + streak * 0.25f + fine * 0.15f;
                    tex.SetPixel(x, y, baseCol * (0.82f + streak * 0.26f + fine * 0.10f));
                }
            }
            tex.Apply();
            return (tex, h);
        }

        private static (Texture2D, float[,]) GenerateStitchedLeather(Color baseCol)
        {
            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            var h = new float[TexSize, TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float pebble = Mathf.PerlinNoise(x * 0.12f, y * 0.12f);
                    bool stitch = (x % 128 < 4) && ((y / 12) % 2 == 0);
                    h[x, y] = stitch ? 0.90f : 0.45f + pebble * 0.35f;
                    tex.SetPixel(x, y, stitch ? baseCol * 1.9f : baseCol * (0.78f + pebble * 0.38f));
                }
            }
            tex.Apply();
            return (tex, h);
        }

        private static (Texture2D, float[,]) GenerateClothWeave(Color baseCol)
        {
            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            var h = new float[TexSize, TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float weave = ((x / 4 + y / 4) % 2 == 0) ? 0.65f : 0.45f;
                    float fold = Mathf.PerlinNoise(x * 0.02f, y * 0.02f);
                    h[x, y] = weave * 0.5f + fold * 0.5f;
                    tex.SetPixel(x, y, baseCol * (0.75f + weave * 0.18f + fold * 0.25f));
                }
            }
            tex.Apply();
            return (tex, h);
        }

        private static (Texture2D, float[,]) GenerateCrackedBone(Color baseCol)
        {
            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            var h = new float[TexSize, TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.03f, y * 0.03f);
                    bool crack = Mathf.Abs(Mathf.PerlinNoise(x * 0.05f + 3f, y * 0.05f + 3f) - 0.5f) < 0.015f;
                    h[x, y] = crack ? 0.15f : 0.65f + n * 0.25f;
                    tex.SetPixel(x, y, crack ? baseCol * 0.42f : baseCol * (0.82f + n * 0.24f));
                }
            }
            tex.Apply();
            return (tex, h);
        }

        private static (Texture2D, float[,]) GenerateOrcSkin(Color baseCol)
        {
            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            var h = new float[TexSize, TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float n1 = Mathf.PerlinNoise(x * 0.04f, y * 0.04f);
                    float pores = Mathf.PerlinNoise(x * 0.18f, y * 0.18f);
                    h[x, y] = 0.45f + n1 * 0.30f + pores * 0.25f;
                    tex.SetPixel(x, y, baseCol * (0.70f + n1 * 0.35f + pores * 0.20f));
                }
            }
            tex.Apply();
            return (tex, h);
        }

        private static Texture2D GenerateNormalMapSobel(float[,] heights, float strength)
        {
            var normal = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            for (int y = 0; y < TexSize; y++)
            {
                int ym = (y - 1 + TexSize) % TexSize;
                int yp = (y + 1) % TexSize;
                for (int x = 0; x < TexSize; x++)
                {
                    int xm = (x - 1 + TexSize) % TexSize;
                    int xp = (x + 1) % TexSize;
                    float tl = heights[xm, yp]; float t = heights[x, yp]; float tr = heights[xp, yp];
                    float l = heights[xm, y]; float r = heights[xp, y];
                    float bl = heights[xm, ym]; float b = heights[x, ym]; float br = heights[xp, ym];
                    float dX = (tr + 2f * r + br) - (tl + 2f * l + bl);
                    float dY = (bl + 2f * b + br) - (tl + 2f * t + tr);
                    Vector3 n = new Vector3(-dX * strength, -dY * strength, 1f).normalized;
                    normal.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            }
            normal.Apply();
            return normal;
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                string parent = Path.GetDirectoryName(path)?.Replace("\\", "/") ?? "Assets";
                AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
            }
        }
    }
}
#endif
