#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MazmorraDeSombras.EditorTools
{
    /// <summary>
    /// Generador de Arte Pixel-Art 16-Bit estilo Retro Maniac / Classic Dungeon RPG.
    /// Incluye outlines negros de 1px, variaciones de suelo, muros con fachada 2.5D,
    /// sombras proyectadas, pilares, tapices, librerías, cajas, huesos, oro y marco UI retro.
    /// </summary>
    public static class ProceduralSpriteGenerator2D
    {
        private const string SpritesFolder = "Assets/Sprites";

        public static Dictionary<string, Sprite> GenerateAllSprites()
        {
            if (!AssetDatabase.IsValidFolder(SpritesFolder))
                AssetDatabase.CreateFolder("Assets", "Sprites");

            var dict = new Dictionary<string, Sprite>
            {
                // Suelos con variación retro y sombra proyectada
                ["Tile_StoneFloor"]        = SaveSprite("Tile_StoneFloor", BuildStoneTile(32, 0)),
                ["Tile_StoneFloor_B"]      = SaveSprite("Tile_StoneFloor_B", BuildStoneTile(32, 1)),
                ["Tile_StoneFloor_Crack"]  = SaveSprite("Tile_StoneFloor_Crack", BuildStoneTile(32, 2)),
                ["Tile_ShadowStrip"]       = SaveSprite("Tile_ShadowStrip", BuildShadowStrip(32)),
                ["Tile_TreasuryFloor"]     = SaveSprite("Tile_TreasuryFloor", BuildTreasuryTile(32)),
                ["Tile_CarpetRed"]         = SaveSprite("Tile_CarpetRed", BuildCarpetTile(32, new Color(0.64f, 0.10f, 0.14f), new Color(0.95f, 0.78f, 0.24f))),
                ["Tile_CarpetPurple"]      = SaveSprite("Tile_CarpetPurple", BuildCarpetTile(32, new Color(0.36f, 0.12f, 0.52f), new Color(0.95f, 0.78f, 0.24f))),

                // Arquitectura 2.5D Retro (Techo de muro + Fachada de ladrillo + Esquina)
                ["Tile_Wall"]              = SaveSprite("Tile_Wall", BuildWallFront(32)),
                ["Tile_WallTop"]           = SaveSprite("Tile_WallTop", BuildWallTop(32)),
                ["Door_Open"]              = SaveSprite("Door_Open", BuildDoorArch(32, false)),
                ["Door_Locked"]            = SaveSprite("Door_Locked", BuildDoorArch(32, true)),

                // Estructuras y Props Temáticos 16-Bit
                ["Prop_Pillar"]            = SaveSprite("Prop_Pillar", BuildPillarSprite(32)),
                ["Prop_Torch"]             = SaveSprite("Prop_Torch", BuildTorchSprite(32)),
                ["Prop_Brazier"]           = SaveSprite("Prop_Brazier", BuildBrazierSprite(32)),
                ["Prop_BannerRed"]         = SaveSprite("Prop_BannerRed", BuildBannerSprite(32, new Color(0.75f, 0.12f, 0.14f))),
                ["Prop_BannerPurple"]      = SaveSprite("Prop_BannerPurple", BuildBannerSprite(32, new Color(0.42f, 0.14f, 0.58f))),
                ["Prop_ChestClosed"]       = SaveSprite("Prop_ChestClosed", BuildChestSprite(32, false)),
                ["Prop_ChestOpen"]         = SaveSprite("Prop_ChestOpen", BuildChestSprite(32, true)),
                ["Prop_AlchemyTable"]      = SaveSprite("Prop_AlchemyTable", BuildAlchemyTableSprite(32)),
                ["Prop_Bookshelf"]         = SaveSprite("Prop_Bookshelf", BuildBookshelfSprite(32)),
                ["Prop_Anvil"]             = SaveSprite("Prop_Anvil", BuildAnvilSprite(32)),
                ["Prop_Crate"]             = SaveSprite("Prop_Crate", BuildCrateSprite(32)),
                ["Prop_Bones"]             = SaveSprite("Prop_Bones", BuildBonesSprite(32)),
                ["Prop_GoldPile"]          = SaveSprite("Prop_GoldPile", BuildGoldPileSprite(32)),
                ["Prop_Altar"]             = SaveSprite("Prop_Altar", BuildAltarSprite(32)),

                // Héroes (3 clases) y Mercader con outline 1px estilo 16-bit
                ["Hero_Guerrero"]          = SaveSprite("Hero_Guerrero", AddPixelOutline(BuildHumanoidSprite(32, new Color(0.70f, 0.76f, 0.86f), new Color(0.98f, 0.80f, 0.22f), new Color(0.80f, 0.14f, 0.18f), 0))),
                ["Hero_Mago"]              = SaveSprite("Hero_Mago", AddPixelOutline(BuildHumanoidSprite(32, new Color(0.20f, 0.30f, 0.80f), new Color(0.35f, 0.92f, 1.0f), new Color(0.50f, 0.20f, 0.82f), 1))),
                ["Hero_Picaro"]            = SaveSprite("Hero_Picaro", AddPixelOutline(BuildHumanoidSprite(32, new Color(0.18f, 0.22f, 0.28f), new Color(0.22f, 0.95f, 0.50f), new Color(0.28f, 0.32f, 0.40f), 2))),
                ["NPC_Merchant"]           = SaveSprite("NPC_Merchant", AddPixelOutline(BuildHumanoidSprite(32, new Color(0.54f, 0.32f, 0.14f), new Color(1.0f, 0.84f, 0.22f), new Color(0.20f, 0.58f, 0.28f), 3))),

                // Enemigos 16-bit con outline 1px
                ["Enemy_Skeleton"]         = SaveSprite("Enemy_Skeleton", AddPixelOutline(BuildEnemySprite(32, new Color(0.90f, 0.88f, 0.78f), new Color(1.0f, 0.18f, 0.14f), 0))),
                ["Enemy_Orc"]              = SaveSprite("Enemy_Orc", AddPixelOutline(BuildEnemySprite(32, new Color(0.28f, 0.58f, 0.22f), new Color(1.0f, 0.78f, 0.16f), 1))),
                ["Enemy_Wraith"]           = SaveSprite("Enemy_Wraith", AddPixelOutline(BuildEnemySprite(32, new Color(0.24f, 0.70f, 0.98f, 0.92f), new Color(0.65f, 1.0f, 1.0f), 2))),
                ["Enemy_Knight"]           = SaveSprite("Enemy_Knight", AddPixelOutline(BuildEnemySprite(32, new Color(0.18f, 0.16f, 0.24f), new Color(1.0f, 0.16f, 0.12f), 3))),

                // Efectos y UI Retro
                ["FX_SwordSlash"]          = SaveSprite("FX_SwordSlash", BuildSlashSprite(32)),
                ["FX_MagicBolt"]           = SaveSprite("FX_MagicBolt", BuildMagicBoltSprite(32)),
                ["FX_TargetRing"]          = SaveSprite("FX_TargetRing", BuildTargetRingSprite(32)),
                ["UI_PixelBar"]            = SaveSprite("UI_PixelBar", BuildSolidPixel(4, Color.white)),
                ["UI_RetroWindow"]         = SaveSprite9Slice("UI_RetroWindow", BuildRetroWindowSprite(64), 12),
                ["UI_RetroButton"]         = SaveSprite9Slice("UI_RetroButton", BuildRetroButtonSprite(64, new Color(0.14f, 0.20f, 0.42f), new Color(0.95f, 0.80f, 0.28f)), 10),
                ["UI_RetroButtonHover"]    = SaveSprite9Slice("UI_RetroButtonHover", BuildRetroButtonSprite(64, new Color(0.26f, 0.34f, 0.62f), new Color(1.0f, 0.92f, 0.48f)), 10),
                ["UI_Scanlines"]           = SaveSprite("UI_Scanlines", BuildScanlinePattern(8)),
                ["UI_TelegraphAlert"]      = SaveSprite("UI_TelegraphAlert", AddPixelOutline(BuildTelegraphAlertSprite(16)))
            };

            // Secuencias Multiframe (Idle_0..3, Walk_0..3, Attack_0..2) para Héroes y Enemigos
            GenerateHeroFrames(dict, "Hero_Guerrero", new Color(0.70f, 0.76f, 0.86f), new Color(0.98f, 0.80f, 0.22f), new Color(0.80f, 0.14f, 0.18f), 0);
            GenerateHeroFrames(dict, "Hero_Mago",     new Color(0.20f, 0.30f, 0.80f), new Color(0.35f, 0.92f, 1.0f), new Color(0.50f, 0.20f, 0.82f), 1);
            GenerateHeroFrames(dict, "Hero_Picaro",   new Color(0.18f, 0.22f, 0.28f), new Color(0.22f, 0.95f, 0.50f), new Color(0.28f, 0.32f, 0.40f), 2);

            GenerateEnemyFrames(dict, "Enemy_Skeleton", new Color(0.90f, 0.88f, 0.78f), new Color(1.0f, 0.18f, 0.14f), 0);
            GenerateEnemyFrames(dict, "Enemy_Orc",      new Color(0.28f, 0.58f, 0.22f), new Color(1.0f, 0.78f, 0.16f), 1);
            GenerateEnemyFrames(dict, "Enemy_Wraith",   new Color(0.24f, 0.70f, 0.98f, 0.92f), new Color(0.65f, 1.0f, 1.0f), 2);
            GenerateEnemyFrames(dict, "Enemy_Knight",   new Color(0.18f, 0.16f, 0.24f), new Color(1.0f, 0.16f, 0.12f), 3);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return dict;
        }

        private static void GenerateHeroFrames(Dictionary<string, Sprite> dict, string key, Color armor, Color accent, Color cape, int variant)
        {
            for (int f = 0; f < 4; f++)
            {
                dict[$"{key}_Idle_{f}"] = SaveSprite($"{key}_Idle_{f}", AddPixelOutline(BuildHumanoidFrame(32, armor, accent, cape, variant, 0, f)));
                dict[$"{key}_Walk_{f}"] = SaveSprite($"{key}_Walk_{f}", AddPixelOutline(BuildHumanoidFrame(32, armor, accent, cape, variant, 1, f)));
            }
            for (int f = 0; f < 3; f++)
                dict[$"{key}_Attack_{f}"] = SaveSprite($"{key}_Attack_{f}", AddPixelOutline(BuildHumanoidFrame(32, armor, accent, cape, variant, 2, f)));
        }

        private static void GenerateEnemyFrames(Dictionary<string, Sprite> dict, string key, Color body, Color eye, int kind)
        {
            for (int f = 0; f < 4; f++)
            {
                dict[$"{key}_Idle_{f}"] = SaveSprite($"{key}_Idle_{f}", AddPixelOutline(BuildEnemyFrame(32, body, eye, kind, 0, f)));
                dict[$"{key}_Walk_{f}"] = SaveSprite($"{key}_Walk_{f}", AddPixelOutline(BuildEnemyFrame(32, body, eye, kind, 1, f)));
            }
            for (int f = 0; f < 3; f++)
                dict[$"{key}_Attack_{f}"] = SaveSprite($"{key}_Attack_{f}", AddPixelOutline(BuildEnemyFrame(32, body, eye, kind, 2, f)));
        }

        private static Texture2D BuildHumanoidFrame(int s, Color armor, Color accent, Color cape, int variant, int mode, int frame)
        {
            var t = CreateBlank(s);
            Color skin = new Color(0.94f, 0.78f, 0.64f);
            int bobY = (mode == 0 && (frame == 1 || frame == 2)) ? 1 : (mode == 1 && (frame == 1 || frame == 3) ? 1 : 0);
            int legL = (mode == 1 && frame == 1) ? 2 : 0;
            int legR = (mode == 1 && frame == 3) ? 2 : 0;
            int capeShift = (frame % 2 == 0) ? 0 : 1;
            int weapX = (mode == 2) ? (frame == 0 ? -2 : (frame == 1 ? 3 : 1)) : 0;
            int weapY = (mode == 2) ? (frame == 0 ? 3 : (frame == 1 ? -2 : 0)) : bobY;

            FillRect(t, 8 - capeShift, 6 + bobY, 16, 14, cape);
            FillRect(t, 10, 4 + legL, 4, 7, armor * 0.7f);
            FillRect(t, 18, 4 + legR, 4, 7, armor * 0.7f);
            FillRect(t, 9, 11 + bobY, 14, 10, armor);
            FillRect(t, 13, 13 + bobY, 6, 6, accent);
            FillRect(t, 11, 21 + bobY, 10, 8, variant == 0 ? armor : skin);
            if (variant == 1) FillRect(t, 8, 27 + bobY, 16, 4, armor);
            if (variant == 2) FillRect(t, 10, 24 + bobY, 12, 6, armor);
            FillRect(t, 13, 24 + bobY, 2, 2, accent);
            FillRect(t, 17, 24 + bobY, 2, 2, accent);

            if (variant == 0)
            {
                FillRect(t, 24 + weapX, 12 + weapY, 3, 14, Color.white);
                FillRect(t, 4, 11 + bobY, 5, 9, accent);
            }
            else if (variant == 1)
            {
                FillRect(t, 24 + weapX, 8 + weapY, 2, 18, new Color(0.45f, 0.28f, 0.12f));
                FillRect(t, 23 + weapX, 25 + weapY, 4, 4, accent);
            }
            else
            {
                FillRect(t, 24 + weapX, 12 + weapY, 2, 9, Color.white);
                FillRect(t, 6 - weapX / 2, 12 + bobY, 2, 9, Color.white);
            }
            t.Apply();
            return t;
        }

        private static Texture2D BuildEnemyFrame(int s, Color body, Color eye, int kind, int mode, int frame)
        {
            var t = CreateBlank(s);
            int bobY = (kind == 2) ? (frame % 2 == 0 ? 1 : 3) : ((frame == 1 || frame == 3) ? 1 : 0);
            int legL = (mode == 1 && frame == 1) ? 2 : 0;
            int legR = (mode == 1 && frame == 3) ? 2 : 0;
            int weapShiftX = (mode == 2) ? (frame == 0 ? -2 : 3) : 0;
            int weapShiftY = (mode == 2) ? (frame == 0 ? 3 : -2) : bobY;

            if (kind == 1) // Orco
            {
                FillRect(t, 8, 4 + legL, 5, 5, body * 0.7f);
                FillRect(t, 19, 4 + legR, 5, 5, body * 0.7f);
                FillRect(t, 6, 7 + bobY, 20, 14, body);
                FillRect(t, 9, 21 + bobY, 14, 9, body * 1.05f);
                FillRect(t, 26 + weapShiftX, 10 + weapShiftY, 4, 15, new Color(0.70f, 0.74f, 0.80f));
            }
            else if (kind == 2) // Espectro flotante
            {
                FillRect(t, 9, 8 + bobY, 14, 14, body);
                FillRect(t, 10, 22 + bobY, 12, 8, body);
                if (mode == 2 && frame >= 1) FillRect(t, 24, 14 + bobY, 5, 5, eye);
            }
            else if (kind == 3) // Caballero Maldito
            {
                FillRect(t, 9, 4 + legL, 5, 6, body * 0.75f);
                FillRect(t, 18, 4 + legR, 5, 6, body * 0.75f);
                FillRect(t, 7, 8 + bobY, 18, 14, body);
                FillRect(t, 10, 22 + bobY, 12, 8, body);
                FillRect(t, 8, 28 + bobY, 3, 4, Color.gray);
                FillRect(t, 21, 28 + bobY, 3, 4, Color.gray);
                FillRect(t, 25 + weapShiftX, 8 + weapShiftY, 4, 18, eye);
            }
            else // Esqueleto
            {
                FillRect(t, 11, 5 + legL, 3, 7, body);
                FillRect(t, 18, 5 + legR, 3, 7, body);
                FillRect(t, 10, 12 + bobY, 12, 9, body);
                FillRect(t, 11, 22 + bobY, 10, 8, body);
                FillRect(t, 23 + weapShiftX, 11 + weapShiftY, 3, 12, new Color(0.58f, 0.44f, 0.36f));
            }
            FillRect(t, 12, 24 + bobY, 3, 2, eye);
            FillRect(t, 17, 24 + bobY, 3, 2, eye);
            t.Apply();
            return t;
        }

        private static Texture2D BuildTelegraphAlertSprite(int s)
        {
            var t = CreateBlank(s);
            Color warn = new Color(1f, 0.85f, 0.14f, 1f);
            FillRect(t, 6, 6, 4, 8, warn);
            FillRect(t, 6, 2, 4, 3, new Color(1f, 0.25f, 0.14f, 1f));
            t.Apply();
            return t;
        }

        private static Sprite SaveSprite(string name, Texture2D tex) => SaveSpriteInternal(name, tex, 0);
        private static Sprite SaveSprite9Slice(string name, Texture2D tex, int border) => SaveSpriteInternal(name, tex, border);

        private static Sprite SaveSpriteInternal(string name, Texture2D tex, int border)
        {
            string path = $"{SpritesFolder}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(path) is TextureImporter imp)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 32f;
                imp.filterMode = FilterMode.Point;
                imp.mipmapEnabled = false;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                if (border > 0) imp.spriteBorder = new Vector4(border, border, border, border);
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Texture2D CreateBlank(int s)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            t.SetPixels(new Color[s * s]);
            return t;
        }

        private static void FillRect(Texture2D t, int x0, int y0, int w, int h, Color c)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(t.height, y0 + h); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(t.width, x0 + w); x++)
                    t.SetPixel(x, y, c);
        }

        private static Texture2D AddPixelOutline(Texture2D src)
        {
            int w = src.width, h = src.height;
            var dst = CreateBlank(w);
            Color outline = new Color(0.04f, 0.04f, 0.08f, 1f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = src.GetPixel(x, y);
                    if (c.a > 0.2f) { dst.SetPixel(x, y, c); continue; }
                    bool adj =
                        (x > 0 && src.GetPixel(x - 1, y).a > 0.2f) ||
                        (x < w - 1 && src.GetPixel(x + 1, y).a > 0.2f) ||
                        (y > 0 && src.GetPixel(x, y - 1).a > 0.2f) ||
                        (y < h - 1 && src.GetPixel(x, y + 1).a > 0.2f);
                    if (adj) dst.SetPixel(x, y, outline);
                }
            }
            Object.DestroyImmediate(src);
            dst.Apply();
            return dst;
        }

        private static Texture2D BuildSolidPixel(int s, Color c)
        {
            var t = CreateBlank(s); FillRect(t, 0, 0, s, s, c); t.Apply(); return t;
        }

        private static Texture2D BuildStoneTile(int s, int variant)
        {
            var t = CreateBlank(s);
            Color baseC = new Color(0.17f, 0.18f, 0.25f);
            Color hi = new Color(0.23f, 0.25f, 0.33f);
            Color seam = new Color(0.08f, 0.09f, 0.13f);
            Color moss = new Color(0.14f, 0.34f, 0.18f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    bool isSeam = x == 0 || y == 0 || x == 16 || y == 16;
                    bool isHi = (x == 1 || y == 15 || x == 17 || y == 31) && !isSeam;
                    bool dither = ((x + y) % 2 == 0) && ((x * 7 + y * 13 + variant * 5) % 11 == 0);
                    Color c = isSeam ? seam : (isHi ? hi : (dither ? baseC * 0.90f : baseC));
                    if (variant == 1 && isSeam && (x + y) % 4 == 0) c = moss;
                    if (variant == 2 && Mathf.Abs(x - y) < 2 && x > 6 && x < 24) c = seam;
                    t.SetPixel(x, y, c);
                }
            }
            t.Apply();
            return t;
        }

        private static Texture2D BuildShadowStrip(int s)
        {
            var t = CreateBlank(s);
            for (int y = 0; y < s; y++)
            {
                float a = Mathf.Lerp(0.0f, 0.52f, (float)y / s);
                FillRect(t, 0, y, s, 1, new Color(0.02f, 0.02f, 0.05f, a));
            }
            t.Apply();
            return t;
        }

        private static Texture2D BuildWallFront(int s)
        {
            var t = CreateBlank(s);
            Color mortar = new Color(0.06f, 0.07f, 0.11f);
            Color brick = new Color(0.24f, 0.25f, 0.34f);
            Color brickHi = new Color(0.32f, 0.34f, 0.45f);
            Color brickLo = new Color(0.16f, 0.17f, 0.24f);

            FillRect(t, 0, 0, s, s, mortar);
            for (int row = 0; row < 4; row++)
            {
                int y0 = row * 8;
                int offset = (row % 2 == 0) ? 0 : 8;
                for (int bx = -8; bx < s; bx += 16)
                {
                    int x0 = bx + offset;
                    FillRect(t, x0 + 1, y0 + 1, 14, 6, brick);
                    FillRect(t, x0 + 1, y0 + 6, 14, 1, brickHi);
                    FillRect(t, x0 + 1, y0 + 1, 14, 1, brickLo);
                }
            }
            FillRect(t, 0, 0, s, 2, new Color(0.04f, 0.04f, 0.07f));
            t.Apply();
            return t;
        }

        private static Texture2D BuildWallTop(int s)
        {
            var t = CreateBlank(s);
            Color dark = new Color(0.08f, 0.09f, 0.14f);
            Color cap = new Color(0.30f, 0.32f, 0.42f);
            Color trim = new Color(0.42f, 0.45f, 0.58f);
            FillRect(t, 0, 0, s, s, dark);
            FillRect(t, 2, 2, s - 4, s - 4, cap);
            FillRect(t, 2, s - 4, s - 4, 2, trim);
            FillRect(t, 2, 2, s - 4, 2, new Color(0.18f, 0.20f, 0.28f));
            t.Apply();
            return t;
        }

        private static Texture2D BuildTreasuryTile(int s)
        {
            var t = CreateBlank(s);
            Color dark = new Color(0.09f, 0.09f, 0.16f);
            Color gold = new Color(0.96f, 0.78f, 0.22f);
            FillRect(t, 0, 0, s, s, dark);
            FillRect(t, 0, 0, s, 2, gold * 0.75f);
            FillRect(t, 0, 0, 2, s, gold * 0.75f);
            FillRect(t, 14, 14, 4, 4, gold);
            t.Apply();
            return t;
        }

        private static Texture2D BuildCarpetTile(int s, Color body, Color trim)
        {
            var t = CreateBlank(s);
            FillRect(t, 0, 0, s, s, body);
            FillRect(t, 1, 0, 3, s, trim);
            FillRect(t, s - 4, 0, 3, s, trim);
            FillRect(t, 14, 14, 4, 4, trim * 0.85f);
            t.Apply();
            return t;
        }

        private static Texture2D BuildDoorArch(int s, bool locked)
        {
            var t = CreateBlank(s);
            Color frame = locked ? new Color(0.95f, 0.76f, 0.22f) : new Color(0.46f, 0.34f, 0.22f);
            Color inner = locked ? new Color(0.46f, 0.10f, 0.12f) : new Color(0.05f, 0.05f, 0.09f);
            FillRect(t, 1, 0, s - 2, s, new Color(0.06f, 0.06f, 0.10f));
            FillRect(t, 3, 0, s - 6, s - 2, frame);
            FillRect(t, 7, 2, s - 14, s - 8, inner);
            if (locked)
            {
                FillRect(t, 12, 11, 8, 9, new Color(1f, 0.86f, 0.25f));
                FillRect(t, 15, 13, 2, 4, Color.black);
            }
            t.Apply();
            return t;
        }

        private static Texture2D BuildPillarSprite(int s)
        {
            var t = CreateBlank(s);
            Color dark = new Color(0.08f, 0.09f, 0.14f);
            Color mid = new Color(0.32f, 0.35f, 0.46f);
            Color hi = new Color(0.48f, 0.52f, 0.66f);
            FillRect(t, 6, 2, 20, 28, dark);
            FillRect(t, 8, 4, 16, 24, mid);
            FillRect(t, 8, 22, 16, 6, hi);
            FillRect(t, 10, 6, 4, 16, hi * 0.9f);
            t.Apply();
            return t;
        }

        private static Texture2D BuildBrazierSprite(int s)
        {
            var t = CreateBlank(s);
            FillRect(t, 7, 3, 18, 13, new Color(0.22f, 0.22f, 0.28f));
            FillRect(t, 5, 13, 22, 4, new Color(0.45f, 0.45f, 0.54f));
            FillRect(t, 9, 17, 14, 7, new Color(1f, 0.45f, 0.10f));
            FillRect(t, 12, 20, 8, 8, new Color(1f, 0.90f, 0.30f));
            t.Apply();
            return AddPixelOutline(t);
        }

        private static Texture2D BuildBannerSprite(int s, Color col)
        {
            var t = CreateBlank(s);
            FillRect(t, 6, 28, 20, 3, new Color(0.88f, 0.72f, 0.24f));
            FillRect(t, 8, 6, 16, 22, col);
            FillRect(t, 11, 2, 10, 4, col);
            FillRect(t, 13, 14, 6, 8, new Color(0.98f, 0.84f, 0.28f));
            t.Apply();
            return AddPixelOutline(t);
        }

        private static Texture2D BuildTorchSprite(int s)
        {
            var t = CreateBlank(s);
            FillRect(t, 14, 4, 4, 13, new Color(0.42f, 0.24f, 0.10f));
            FillRect(t, 11, 17, 10, 6, new Color(1.0f, 0.48f, 0.10f));
            FillRect(t, 13, 20, 6, 7, new Color(1.0f, 0.92f, 0.32f));
            t.Apply();
            return AddPixelOutline(t);
        }

        private static Texture2D BuildChestSprite(int s, bool open)
        {
            var t = CreateBlank(s);
            Color wood = new Color(0.50f, 0.28f, 0.10f);
            Color gold = new Color(0.98f, 0.80f, 0.22f);
            FillRect(t, 4, 4, 24, 18, wood);
            FillRect(t, 4, 4, 24, 3, gold);
            FillRect(t, 4, 19, 24, 3, gold);
            FillRect(t, 14, 11, 4, 6, gold);
            if (open) FillRect(t, 6, 15, 20, 6, new Color(1f, 0.94f, 0.42f));
            t.Apply();
            return AddPixelOutline(t);
        }

        private static Texture2D BuildAlchemyTableSprite(int s)
        {
            var t = CreateBlank(s);
            FillRect(t, 3, 5, 26, 14, new Color(0.28f, 0.26f, 0.34f));
            FillRect(t, 6, 18, 5, 8, new Color(0.20f, 0.95f, 0.45f));
            FillRect(t, 14, 18, 5, 9, new Color(0.25f, 0.72f, 1.0f));
            FillRect(t, 22, 18, 5, 8, new Color(0.98f, 0.24f, 0.26f));
            t.Apply();
            return AddPixelOutline(t);
        }

        private static Texture2D BuildBookshelfSprite(int s)
        {
            var t = CreateBlank(s);
            FillRect(t, 3, 3, 26, 26, new Color(0.38f, 0.22f, 0.10f));
            Color[] books = { new Color(0.8f, 0.2f, 0.2f), new Color(0.2f, 0.5f, 0.85f), new Color(0.2f, 0.7f, 0.35f), new Color(0.85f, 0.7f, 0.2f) };
            for (int row = 0; row < 3; row++)
                for (int b = 0; b < 5; b++)
                    FillRect(t, 5 + b * 4, 5 + row * 8, 3, 6, books[(row + b) % books.Length]);
            t.Apply();
            return AddPixelOutline(t);
        }

        private static Texture2D BuildAnvilSprite(int s)
        {
            var t = CreateBlank(s);
            Color steel = new Color(0.54f, 0.58f, 0.66f);
            FillRect(t, 8, 4, 16, 6, steel * 0.7f);
            FillRect(t, 11, 10, 10, 6, steel * 0.85f);
            FillRect(t, 4, 16, 24, 7, steel);
            t.Apply();
            return AddPixelOutline(t);
        }

        private static Texture2D BuildCrateSprite(int s)
        {
            var t = CreateBlank(s);
            Color w = new Color(0.48f, 0.30f, 0.14f);
            Color d = new Color(0.26f, 0.15f, 0.07f);
            FillRect(t, 5, 4, 22, 22, w);
            FillRect(t, 5, 14, 22, 2, d);
            FillRect(t, 15, 4, 2, 22, d);
            t.Apply();
            return AddPixelOutline(t);
        }

        private static Texture2D BuildBonesSprite(int s)
        {
            var t = CreateBlank(s);
            Color b = new Color(0.86f, 0.84f, 0.74f);
            FillRect(t, 8, 10, 16, 3, b);
            FillRect(t, 12, 6, 3, 12, b);
            FillRect(t, 18, 15, 6, 6, b);
            t.Apply();
            return AddPixelOutline(t);
        }

        private static Texture2D BuildGoldPileSprite(int s)
        {
            var t = CreateBlank(s);
            Color g1 = new Color(0.88f, 0.66f, 0.14f);
            Color g2 = new Color(1.0f, 0.90f, 0.32f);
            FillRect(t, 4, 4, 24, 10, g1);
            FillRect(t, 8, 12, 16, 8, g2);
            FillRect(t, 12, 18, 8, 5, Color.white);
            t.Apply();
            return AddPixelOutline(t);
        }

        private static Texture2D BuildAltarSprite(int s)
        {
            var t = CreateBlank(s);
            FillRect(t, 5, 4, 22, 16, new Color(0.28f, 0.30f, 0.40f));
            FillRect(t, 9, 10, 14, 10, new Color(0.20f, 0.95f, 0.54f));
            FillRect(t, 13, 14, 6, 8, new Color(0.85f, 1f, 0.72f));
            t.Apply();
            return AddPixelOutline(t);
        }

        private static Texture2D BuildHumanoidSprite(int s, Color armor, Color accent, Color cape, int variant)
        {
            var t = CreateBlank(s);
            Color skin = new Color(0.94f, 0.78f, 0.64f);
            FillRect(t, 8, 6, 16, 14, cape);
            FillRect(t, 10, 4, 4, 7, armor * 0.7f);
            FillRect(t, 18, 4, 4, 7, armor * 0.7f);
            FillRect(t, 9, 11, 14, 10, armor);
            FillRect(t, 13, 13, 6, 6, accent);
            FillRect(t, 11, 21, 10, 8, variant == 0 ? armor : skin);
            if (variant == 1) FillRect(t, 8, 27, 16, 4, armor);
            if (variant == 2) FillRect(t, 10, 24, 12, 6, armor);
            FillRect(t, 13, 24, 2, 2, accent);
            FillRect(t, 17, 24, 2, 2, accent);
            if (variant == 0) { FillRect(t, 24, 12, 3, 14, Color.white); FillRect(t, 4, 11, 5, 9, accent); }
            else if (variant == 1) { FillRect(t, 24, 8, 2, 18, new Color(0.45f, 0.28f, 0.12f)); FillRect(t, 23, 25, 4, 4, accent); }
            else if (variant == 2) { FillRect(t, 24, 12, 2, 9, Color.white); FillRect(t, 6, 12, 2, 9, Color.white); }
            t.Apply();
            return t;
        }

        private static Texture2D BuildEnemySprite(int s, Color body, Color eye, int kind)
        {
            var t = CreateBlank(s);
            if (kind == 1)
            {
                FillRect(t, 6, 5, 20, 16, body); FillRect(t, 9, 21, 14, 9, body * 1.05f);
                FillRect(t, 26, 10, 4, 15, new Color(0.70f, 0.74f, 0.80f));
            }
            else if (kind == 2) { FillRect(t, 9, 8, 14, 14, body); FillRect(t, 10, 22, 12, 8, body); }
            else if (kind == 3)
            {
                FillRect(t, 7, 5, 18, 17, body); FillRect(t, 10, 22, 12, 8, body);
                FillRect(t, 8, 28, 3, 4, Color.gray); FillRect(t, 21, 28, 3, 4, Color.gray);
                FillRect(t, 25, 8, 4, 18, eye);
            }
            else
            {
                FillRect(t, 11, 5, 3, 7, body); FillRect(t, 18, 5, 3, 7, body);
                FillRect(t, 10, 12, 12, 9, body); FillRect(t, 11, 22, 10, 8, body);
                FillRect(t, 23, 11, 3, 12, new Color(0.58f, 0.44f, 0.36f));
            }
            FillRect(t, 12, 24, 3, 2, eye); FillRect(t, 17, 24, 3, 2, eye);
            t.Apply();
            return t;
        }

        private static Texture2D BuildSlashSprite(int s)
        {
            var t = CreateBlank(s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float r = Mathf.Sqrt(Mathf.Pow((x - 16f) / 14f, 2) + Mathf.Pow((y - 16f) / 14f, 2));
                    if (r > 0.55f && r < 0.95f && x > 13) t.SetPixel(x, y, new Color(1f, 0.94f, 0.52f, 0.95f));
                }
            t.Apply();
            return t;
        }

        private static Texture2D BuildMagicBoltSprite(int s)
        {
            var t = CreateBlank(s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(16, 16));
                    if (d < 10f) t.SetPixel(x, y, Color.Lerp(Color.white, new Color(0.28f, 0.78f, 1f, 0.9f), d / 10f));
                }
            t.Apply();
            return t;
        }

        private static Texture2D BuildTargetRingSprite(int s)
        {
            var t = CreateBlank(s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(16, 16));
                    if (d >= 12f && d <= 15f) t.SetPixel(x, y, new Color(1f, 0.22f, 0.16f, 0.95f));
                }
            t.Apply();
            return t;
        }

        // --- SPRITES UI 16-BIT RETRO ---
        private static Texture2D BuildRetroWindowSprite(int s)
        {
            var t = CreateBlank(s);
            Color outer = new Color(0.04f, 0.04f, 0.08f, 1f);
            Color gold = new Color(0.96f, 0.80f, 0.28f, 1f);
            Color ivory = new Color(0.95f, 0.95f, 1.0f, 1f);
            Color topBg = new Color(0.11f, 0.16f, 0.34f, 0.95f);
            Color botBg = new Color(0.05f, 0.07f, 0.18f, 0.95f);

            for (int y = 0; y < s; y++)
            {
                Color grad = Color.Lerp(botBg, topBg, (float)y / s);
                for (int x = 0; x < s; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, s - 1 - x), Mathf.Min(y, s - 1 - y));
                    if (d < 2) t.SetPixel(x, y, outer);
                    else if (d < 5) t.SetPixel(x, y, gold);
                    else if (d < 7) t.SetPixel(x, y, ivory);
                    else if (d < 9) t.SetPixel(x, y, outer);
                    else t.SetPixel(x, y, grad);
                }
            }
            t.Apply();
            return t;
        }

        private static Texture2D BuildRetroButtonSprite(int s, Color bg, Color border)
        {
            var t = CreateBlank(s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, s - 1 - x), Mathf.Min(y, s - 1 - y));
                    if (d < 2) t.SetPixel(x, y, new Color(0.03f, 0.04f, 0.08f, 1f));
                    else if (d < 4) t.SetPixel(x, y, border);
                    else t.SetPixel(x, y, y > s / 2 ? bg * 1.15f : bg);
                }
            }
            t.Apply();
            return t;
        }

        private static Texture2D BuildScanlinePattern(int s)
        {
            var t = CreateBlank(s);
            for (int y = 0; y < s; y++)
            {
                Color c = (y % 2 == 0) ? new Color(0, 0, 0, 0.14f) : new Color(0, 0, 0, 0f);
                FillRect(t, 0, y, s, 1, c);
            }
            t.Apply();
            return t;
        }
    }
}
#endif
