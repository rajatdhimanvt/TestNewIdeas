#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates crisp 2D PNG sprite assets for blocks, platforms, and progressive cracks
/// inside Assets/Game/Sprites/Blocks/.
/// </summary>
public static class BlockSpriteGenerator
{
    public const string SPRITES_FOLDER = "Assets/Game/Sprites/Blocks";
    public const string UI_RESOURCES_FOLDER = "Assets/Resources/BallMerge/UI";

    private static bool ShouldPreserveCustomArt(string path)
    {
        if (!File.Exists(path)) return false;
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        return existing != null && (existing.width >= 180 || existing.height >= 180);
    }

    public static void EnsureAllBlockSpritesExist()
    {
        EnsureFolder(SPRITES_FOLDER);
        EnsureFolder(UI_RESOURCES_FOLDER);

        if (!ShouldPreserveCustomArt($"{SPRITES_FOLDER}/Block_Crate_Weak.png"))
            CreateCrateSprite("Block_Crate_Weak.png",
                new Color(0.98f, 0.72f, 0.32f, 1f),
                new Color(0.84f, 0.46f, 0.14f, 1f),
                new Color(0.92f, 0.22f, 0.16f, 1f), 128);

        if (!ShouldPreserveCustomArt($"{SPRITES_FOLDER}/Block_Crate_Normal.png"))
            CreateCrateSprite("Block_Crate_Normal.png",
                new Color(0.95f, 0.56f, 0.16f, 1f),
                new Color(0.70f, 0.28f, 0.08f, 1f),
                new Color(0.86f, 0.14f, 0.14f, 1f), 128);

        if (!ShouldPreserveCustomArt($"{SPRITES_FOLDER}/Block_Stone_Strong.png"))
            CreateBrickStoneSprite("Block_Stone_Strong.png",
                new Color(0.45f, 0.53f, 0.64f, 1f),
                new Color(0.26f, 0.32f, 0.40f, 1f),
                new Color(0.62f, 0.70f, 0.80f, 1f), 128);

        if (!ShouldPreserveCustomArt($"{SPRITES_FOLDER}/Block_Iron_Heavy.png"))
            CreateIronMetalSprite("Block_Iron_Heavy.png",
                new Color(0.32f, 0.36f, 0.44f, 1f),
                new Color(0.16f, 0.19f, 0.24f, 1f),
                new Color(0.75f, 0.82f, 0.90f, 1f), 128);

        if (!ShouldPreserveCustomArt($"{SPRITES_FOLDER}/Block_Bomb_Special.png"))
            CreateBombCrateSprite("Block_Bomb_Special.png", 128);
        if (!ShouldPreserveCustomArt($"{SPRITES_FOLDER}/Block_Bonus_Special.png"))
            CreateBonusCrateSprite("Block_Bonus_Special.png", 128);
        CreateWoodShelfSprite("Block_Shelf_Platform.png", 256, 40);

        if (!ShouldPreserveCustomArt($"{SPRITES_FOLDER}/Block_Ice_Frozen.png"))
            CreateIceFrozenSprite("Block_Ice_Frozen.png", 128);
        CreateMovingPlatformSprite("Block_Moving_Platform.png", 256, 44);
        if (!ShouldPreserveCustomArt($"{SPRITES_FOLDER}/Block_Key_Special.png"))
            CreateKeyCrateSprite("Block_Key_Special.png", 128);
        if (!ShouldPreserveCustomArt($"{SPRITES_FOLDER}/Block_Locked_Gate.png"))
            CreateLockedGateSprite("Block_Locked_Gate.png", 128);
        CreatePadlockOverlaySprite("Block_Padlock_Overlay.png", 128);
        if (!ShouldPreserveCustomArt($"{SPRITES_FOLDER}/Block_Magnet_Special.png"))
            CreateMagnetCoreSprite("Block_Magnet_Special.png", 128);
        if (!ShouldPreserveCustomArt($"{SPRITES_FOLDER}/Block_Bumper_Pad.png"))
            CreateBumperPadSprite("Block_Bumper_Pad.png", 128);
        if (!ShouldPreserveCustomArt($"{SPRITES_FOLDER}/Block_Portal_Entry.png"))
            CreatePortalSprite("Block_Portal_Entry.png", new Color(0.15f, 0.82f, 1.0f), new Color(0.06f, 0.32f, 0.72f), 128);
        if (!ShouldPreserveCustomArt($"{SPRITES_FOLDER}/Block_Portal_Exit.png"))
            CreatePortalSprite("Block_Portal_Exit.png", new Color(1.0f, 0.45f, 0.92f), new Color(0.45f, 0.14f, 0.65f), 128);
        if (!ShouldPreserveCustomArt($"{SPRITES_FOLDER}/Block_Gravity_Switch.png"))
            CreateGravitySwitchSprite("Block_Gravity_Switch.png", 128);
        if (!ShouldPreserveCustomArt($"{SPRITES_FOLDER}/Block_Wind_Fan.png"))
            CreateWindFanSprite("Block_Wind_Fan.png", 128);
        if (!ShouldPreserveCustomArt($"{SPRITES_FOLDER}/Block_Boss_Monster.png"))
            CreateBossMonsterSprite("Block_Boss_Monster.png", 128);
        if (!ShouldPreserveCustomArt($"{UI_RESOURCES_FOLDER}/Chest_Closed.png"))
            CreateChestSprite($"{UI_RESOURCES_FOLDER}/Chest_Closed.png", isOpen: false, 160);
        if (!ShouldPreserveCustomArt($"{UI_RESOURCES_FOLDER}/Chest_Open.png"))
            CreateChestSprite($"{UI_RESOURCES_FOLDER}/Chest_Open.png", isOpen: true, 160);

        CreateCrackSprite("Crack_Stage1.png", 1, 128);
        CreateCrackSprite("Crack_Stage2.png", 2, 128);
        CreateCrackSprite("Crack_Stage3.png", 3, 128);
        CreateSolidWhiteSprite("UI_White_Bar.png", 16);

        BallMergeSpriteImportProcessor.ConfigureAllManagedSprites();
        AssetDatabase.Refresh();
    }

    public static Sprite LoadSprite(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_FOLDER}/{fileName}");
    }

    private static void CreateCrateSprite(string fileName, Color fill, Color border, Color cross, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool outerOutline = x < 3 || x >= size - 3 || y < 3 || y >= size - 3;
                bool frame = x < 13 || x >= size - 13 || y < 13 || y >= size - 13;
                float d1 = Mathf.Abs(x - y);
                float d2 = Mathf.Abs((size - 1 - x) - y);
                bool inInner = x >= 12 && x < size - 12 && y >= 12 && y < size - 12;
                bool isCross = inInner && (d1 < 7.5f || d2 < 7.5f);

                Color c = fill;
                if (outerOutline)
                {
                    c = border * 0.6f;
                    c.a = 1f;
                }
                else if (frame)
                {
                    // Subtle bevel highlight on top/left
                    bool highlight = (y >= size - 8 || x < 8);
                    c = highlight ? Color.Lerp(border, Color.white, 0.18f) : border;
                }
                else if (isCross)
                {
                    c = cross;
                }
                else
                {
                    // Subtle wood grain lines
                    float grain = Mathf.Sin(y * 0.45f) * 0.03f;
                    c = new Color(Mathf.Clamp01(fill.r + grain), Mathf.Clamp01(fill.g + grain), Mathf.Clamp01(fill.b + grain), 1f);
                }

                tex.SetPixel(x, y, c);
            }
        }

        SaveAndConfigureSprite(tex, path, size);
    }

    private static void CreateBrickStoneSprite(string fileName, Color fill, Color mortar, Color highlight, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool border = x < 8 || x >= size - 8 || y < 8 || y >= size - 8;
                bool hMortar = Mathf.Abs(y - size / 2) < 4 || Mathf.Abs(y - size / 4) < 3 || Mathf.Abs(y - (size * 3) / 4) < 3;
                int row = (y * 4) / size;
                int offset = (row % 2 == 0) ? 0 : size / 4;
                bool vMortar = Mathf.Abs(((x + offset) % (size / 2)) - 2) < 3;

                Color c = fill;
                if (border || hMortar || vMortar)
                {
                    c = mortar;
                }
                else if (y > size - 14 || x < 14)
                {
                    c = Color.Lerp(fill, highlight, 0.35f);
                }

                tex.SetPixel(x, y, c);
            }
        }

        SaveAndConfigureSprite(tex, path, size);
    }

    private static void CreateIronMetalSprite(string fileName, Color body, Color darkRim, Color rivet, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        Vector2[] rivets =
        {
            new Vector2(20, 20), new Vector2(size - 20, 20),
            new Vector2(20, size - 20), new Vector2(size - 20, size - 20)
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool frame = x < 12 || x >= size - 12 || y < 12 || y >= size - 12;
                bool innerEdge = (x >= 12 && x < 16) || (x >= size - 16 && x < size - 12) || (y >= 12 && y < 16) || (y >= size - 16 && y < size - 12);
                float d1 = Mathf.Abs(x - y);
                bool diagonalRib = d1 < 5f && x > 18 && x < size - 18;

                Color c = body;
                if (frame) c = darkRim;
                else if (innerEdge || diagonalRib) c = Color.Lerp(body, rivet, 0.32f);

                for (int r = 0; r < rivets.Length; r++)
                {
                    if (Vector2.Distance(new Vector2(x, y), rivets[r]) < 6.5f)
                    {
                        c = rivet;
                    }
                }

                tex.SetPixel(x, y, c);
            }
        }

        SaveAndConfigureSprite(tex, path, size);
    }

    private static void CreateBombCrateSprite(string fileName, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool border = x < 10 || x >= size - 10 || y < 10 || y >= size - 10;
                bool hazardStripe = border && (((x + y) / 14) % 2 == 0);
                float dist = Vector2.Distance(new Vector2(x, y), center);

                Color c = new Color(0.22f, 0.14f, 0.16f, 1f);
                if (hazardStripe) c = new Color(0.95f, 0.72f, 0.12f, 1f);
                else if (border) c = new Color(0.75f, 0.14f, 0.14f, 1f);
                else if (dist < 28f) c = new Color(0.95f, 0.25f, 0.15f, 1f);
                else if (dist < 34f) c = new Color(1.0f, 0.65f, 0.15f, 1f);

                tex.SetPixel(x, y, c);
            }
        }

        SaveAndConfigureSprite(tex, path, size);
    }

    private static void CreateBonusCrateSprite(string fileName, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool border = x < 11 || x >= size - 11 || y < 11 || y >= size - 11;
                Vector2 rel = new Vector2(x, y) - center;
                float diamond = Mathf.Abs(rel.x) + Mathf.Abs(rel.y);

                Color c = new Color(0.14f, 0.65f, 0.45f, 1f);
                if (border) c = new Color(0.95f, 0.78f, 0.18f, 1f);
                else if (diamond < 28f) c = new Color(1f, 0.92f, 0.35f, 1f);
                else if (diamond < 35f) c = new Color(0.98f, 0.75f, 0.15f, 1f);

                tex.SetPixel(x, y, c);
            }
        }

        SaveAndConfigureSprite(tex, path, size);
    }

    private static void CreateWoodShelfSprite(string fileName, int width, int height)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

        Color main = new Color(0.58f, 0.35f, 0.18f, 1f);
        Color topHighlight = new Color(0.78f, 0.52f, 0.28f, 1f);
        Color bottomShadow = new Color(0.36f, 0.20f, 0.10f, 1f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool endCap = x < 6 || x >= width - 6;
                Color c = main;
                if (endCap) c = bottomShadow;
                else if (y >= height - 6) c = topHighlight;
                else if (y < 6) c = bottomShadow;

                tex.SetPixel(x, y, c);
            }
        }

        SaveAndConfigureSprite(tex, path, width);
    }

    private static void CreateIceFrozenSprite(string fileName, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        Color body = new Color(0.55f, 0.88f, 0.98f, 0.95f);
        Color rim = new Color(0.85f, 0.97f, 1.0f, 1.0f);
        Color deep = new Color(0.28f, 0.65f, 0.88f, 0.95f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool outer = x < 9 || x >= size - 9 || y < 9 || y >= size - 9;
                float streak = Mathf.Abs((x - y) - 24f);
                float streak2 = Mathf.Abs((x - y) + 28f);
                bool shine = (streak < 6f || streak2 < 4f) && x > 14 && x < size - 14 && y > 14 && y < size - 14;
                bool centerCrystal = Mathf.Abs(x - 64) + Mathf.Abs(y - 64) < 20;

                Color c = body;
                if (outer) c = (y >= size - 9 || x < 9) ? rim : deep;
                else if (shine) c = rim;
                else if (centerCrystal) c = Color.Lerp(body, rim, 0.55f);

                tex.SetPixel(x, y, c);
            }
        }
        SaveAndConfigureSprite(tex, path, size);
    }

    private static void CreateMovingPlatformSprite(string fileName, int width, int height)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

        Color body = new Color(0.22f, 0.52f, 0.72f, 1f);
        Color rim = new Color(0.12f, 0.30f, 0.45f, 1f);
        Color glow = new Color(0.35f, 0.92f, 1.0f, 1f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool edge = x < 8 || x >= width - 8 || y < 6 || y >= height - 6;
                bool stripe = Mathf.Abs(y - height / 2) < 4 && x > 22 && x < width - 22;
                bool chevron = (x > 26 && x < 42 && Mathf.Abs(Mathf.Abs(y - height / 2) - (x - 26) * 0.6f) < 3f)
                            || (x > width - 42 && x < width - 26 && Mathf.Abs(Mathf.Abs(y - height / 2) - (width - 26 - x) * 0.6f) < 3f);

                Color c = body;
                if (edge) c = rim;
                else if (stripe || chevron) c = glow;
                tex.SetPixel(x, y, c);
            }
        }
        SaveAndConfigureSprite(tex, path, width);
    }

    private static void CreateKeyCrateSprite(string fileName, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 ringCenter = new Vector2(46f, 64f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool border = x < 10 || x >= size - 10 || y < 10 || y >= size - 10;
                float distRing = Vector2.Distance(new Vector2(x, y), ringCenter);
                bool keyRing = distRing >= 9f && distRing <= 16f;
                bool keyShaft = x >= 58 && x <= 96 && Mathf.Abs(y - 64) <= 4;
                bool keyTeeth = (x >= 80 && x <= 86 && y >= 50 && y < 64) || (x >= 90 && x <= 96 && y >= 52 && y < 64);

                Color c = new Color(0.12f, 0.48f, 0.56f, 1f);
                if (border) c = new Color(0.96f, 0.78f, 0.22f, 1f);
                else if (keyRing || keyShaft || keyTeeth) c = new Color(1.0f, 0.88f, 0.28f, 1f);

                tex.SetPixel(x, y, c);
            }
        }
        SaveAndConfigureSprite(tex, path, size);
    }

    private static void CreateLockedGateSprite(string fileName, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool border = x < 12 || x >= size - 12 || y < 12 || y >= size - 12;
                bool chain1 = Mathf.Abs(x - y) < 4 && (((x + y) / 10) % 2 == 0);
                bool chain2 = Mathf.Abs((size - 1 - x) - y) < 4 && (((x + y) / 10) % 2 == 0);

                Color c = new Color(0.28f, 0.26f, 0.34f, 1f);
                if (border) c = new Color(0.55f, 0.45f, 0.22f, 1f);
                else if (chain1 || chain2) c = new Color(0.65f, 0.68f, 0.74f, 1f);

                tex.SetPixel(x, y, c);
            }
        }
        SaveAndConfigureSprite(tex, path, size);
    }

    private static void CreatePadlockOverlaySprite(string fileName, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        Color gold = new Color(1f, 0.82f, 0.22f, 1f);
        Color darkGold = new Color(0.72f, 0.46f, 0.08f, 1f);
        Color keyhole = new Color(0.12f, 0.10f, 0.08f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Color c = Color.clear;
                if (x >= 32 && x <= 96 && y >= 20 && y <= 72)
                {
                    bool rim = x < 38 || x > 90 || y < 26 || y > 66;
                    c = rim ? darkGold : gold;
                    float dx = x - 64f;
                    float dy = y - 50f;
                    if ((dx * dx + dy * dy < 64f) || (Mathf.Abs(dx) < 4.5f && y >= 32 && y <= 50))
                    {
                        c = keyhole;
                    }
                }
                else if (y > 72 && y <= 108)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(64f, 72f));
                    if (dist >= 18f && dist <= 29f)
                    {
                        c = new Color(0.84f, 0.88f, 0.94f, 1f);
                    }
                }
                tex.SetPixel(x, y, c);
            }
        }
        SaveAndConfigureSprite(tex, path, size);
    }

    private static void CreateMagnetCoreSprite(string fileName, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(64f, 64f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool border = x < 10 || x >= size - 10 || y < 10 || y >= size - 10;
                float d = Vector2.Distance(new Vector2(x, y), center);
                bool outerRing = d >= 26f && d <= 36f;
                bool core = d <= 16f;

                Color c = new Color(0.16f, 0.20f, 0.34f, 1f);
                if (border) c = x < 64 ? new Color(0.92f, 0.22f, 0.28f, 1f) : new Color(0.22f, 0.58f, 0.98f, 1f);
                else if (outerRing) c = new Color(0.45f, 0.88f, 1f, 1f);
                else if (core) c = Color.white;

                tex.SetPixel(x, y, c);
            }
        }
        SaveAndConfigureSprite(tex, path, size);
    }

    private static void CreateBumperPadSprite(string fileName, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(64f, 64f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool border = x < 10 || x >= size - 10 || y < 10 || y >= size - 10;
                float d = Vector2.Distance(new Vector2(x, y), center);
                bool neonRing = d >= 22f && d <= 34f;
                bool core = d <= 14f;

                Color c = new Color(0.32f, 0.12f, 0.45f, 1f);
                if (border) c = new Color(0.95f, 0.25f, 0.78f, 1f);
                else if (neonRing) c = new Color(1.0f, 0.45f, 0.95f, 1f);
                else if (core) c = new Color(1.0f, 0.90f, 0.35f, 1f);

                tex.SetPixel(x, y, c);
            }
        }
        SaveAndConfigureSprite(tex, path, size);
    }

    private static void CreatePortalSprite(string fileName, Color bright, Color deep, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
        float maxR = size * 0.47f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 rel = new Vector2(x, y) - c;
                float r = rel.magnitude;
                if (r > maxR)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                float normR = r / maxR;
                float angle = Mathf.Atan2(rel.y, rel.x);
                float swirl = 0.5f + 0.5f * Mathf.Sin(angle * 3f + normR * 10f);

                Color col = Color.Lerp(deep, bright, swirl * 0.7f + (normR > 0.72f ? 0.3f : 0f));
                if (normR < 0.28f)
                {
                    col = Color.Lerp(Color.white, bright, normR / 0.28f);
                }
                else if (normR > 0.90f)
                {
                    col.a = Mathf.Clamp01((1f - normR) / 0.10f);
                }
                else
                {
                    col.a = 0.94f;
                }

                tex.SetPixel(x, y, col);
            }
        }
        SaveAndConfigureSprite(tex, path, size);
    }

    private static void CreateChestSprite(string fullAssetPath, bool isOpen, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        Color wood = new Color(0.55f, 0.30f, 0.14f, 1f);
        Color darkWood = new Color(0.36f, 0.18f, 0.08f, 1f);
        Color gold = new Color(1.0f, 0.82f, 0.20f, 1f);
        Color darkGold = new Color(0.75f, 0.52f, 0.08f, 1f);
        Color glow = new Color(1.0f, 0.96f, 0.58f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Color c = Color.clear;

                // Chest base box (y: 18..76, x: 22..138)
                bool inBase = x >= 22 && x <= 138 && y >= 18 && y <= 76;
                // Lid closed (y: 76..118) vs Open (y: 96..138 shifted slightly back)
                bool inLid = isOpen
                    ? (x >= 24 && x <= 136 && y >= 98 && y <= 140)
                    : (x >= 20 && x <= 140 && y >= 76 && y <= 118);

                // Golden treasure glow spilling out of open chest
                if (isOpen && x >= 30 && x <= 130 && y >= 74 && y < 100)
                {
                    float distCenter = Mathf.Abs(x - 80f) / 50f;
                    c = Color.Lerp(glow, gold, distCenter);
                }

                if (inBase)
                {
                    bool frame = x < 30 || x > 130 || y < 26 || y > 70 || Mathf.Abs(x - 80) < 6;
                    c = frame ? (y < 26 ? darkGold : gold) : (((y / 12) % 2 == 0) ? wood : darkWood);

                    // Lock plate in center
                    if (!isOpen && x >= 70 && x <= 90 && y >= 62 && y <= 84)
                    {
                        c = (x >= 77 && x <= 83 && y >= 68 && y <= 78) ? darkWood : gold;
                    }
                }
                else if (inLid)
                {
                    bool frame = x < 30 || x > 130 || (isOpen ? y > 132 || y < 104 : y > 110) || Mathf.Abs(x - 80) < 6;
                    c = frame ? gold : wood;
                }

                tex.SetPixel(x, y, c);
            }
        }
        SaveAndConfigureSprite(tex, fullAssetPath, size);
    }

    private static void CreateGravitySwitchSprite(string fileName, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

        Color outerRim = new Color(0.38f, 0.18f, 0.68f, 1f);
        Color body = new Color(0.22f, 0.14f, 0.42f, 1f);
        Color glow = new Color(0.75f, 0.42f, 1.0f, 1f);
        Color arrow = new Color(0.35f, 0.94f, 1.0f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool border = x < 9 || x >= size - 9 || y < 9 || y >= size - 9;
                float dist = Vector2.Distance(new Vector2(x, y), center);
                Vector2 rel = new Vector2(x, y) - center;

                Color c = body;
                if (border) c = outerRim;
                else if (dist > 36f && dist < 44f) c = glow;
                else if (Mathf.Abs(rel.x) < 6f && Mathf.Abs(rel.y) < 26f) c = arrow;
                else if (rel.y >= 12f && rel.y <= 30f && Mathf.Abs(rel.x) <= (30f - rel.y) * 1.15f) c = arrow;
                else if (rel.y <= -12f && rel.y >= -30f && Mathf.Abs(rel.x) <= (30f + rel.y) * 1.15f) c = glow;

                tex.SetPixel(x, y, c);
            }
        }
        SaveAndConfigureSprite(tex, path, size);
    }

    private static void CreateWindFanSprite(string fileName, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

        Color frame = new Color(0.16f, 0.36f, 0.48f, 1f);
        Color inner = new Color(0.10f, 0.20f, 0.30f, 1f);
        Color blade = new Color(0.42f, 0.92f, 1.0f, 1f);
        Color vent = new Color(0.82f, 0.96f, 1.0f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool border = x < 9 || x >= size - 9 || y < 9 || y >= size - 9;
                bool rightGrille = x >= size - 16 && x < size - 8 && ((y / 14) % 2 == 0);
                Vector2 rel = new Vector2(x, y) - center;
                float dist = rel.magnitude;
                float angle = Mathf.Atan2(rel.y, rel.x);
                bool isBlade = dist > 10f && dist < 42f && Mathf.Sin(angle * 3f + dist * 0.06f) > 0.35f;

                Color c = inner;
                if (rightGrille) c = vent;
                else if (border) c = frame;
                else if (dist < 10f) c = vent;
                else if (isBlade) c = blade;

                tex.SetPixel(x, y, c);
            }
        }
        SaveAndConfigureSprite(tex, path, size);
    }

    private static void CreateBossMonsterSprite(string fileName, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size * 0.5f, size * 0.45f);

        Color bodyDark = new Color(0.45f, 0.12f, 0.68f, 1f);
        Color bodyBright = new Color(0.76f, 0.24f, 0.94f, 1f);
        Color crownGold = new Color(1.0f, 0.82f, 0.20f, 1f);
        Color eyeWhite = new Color(1.0f, 0.96f, 0.96f, 1f);
        Color pupil = new Color(0.14f, 0.04f, 0.20f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y);
                float dx = (x - center.x) / (size * 0.44f);
                float dy = (y - center.y) / (size * 0.36f);
                float distBody = Mathf.Sqrt(dx * dx + dy * dy);

                // Crown / horns at top
                bool inCrown = y >= size * 0.72f && y <= size * 0.93f && Mathf.Abs(x - center.x) <= size * 0.28f &&
                               (((x - center.x) > -20f && (x - center.x) < -6f) ||
                                (Mathf.Abs(x - center.x) <= 7f) ||
                                ((x - center.x) > 6f && (x - center.x) < 20f));

                if (distBody > 1.0f && !inCrown)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                Color c = Color.Lerp(bodyBright, bodyDark, Mathf.Clamp01(distBody * 0.85f));
                if (distBody > 0.86f && !inCrown) c = bodyDark * 0.72f;
                c.a = 1f;

                if (inCrown && distBody > 0.85f)
                {
                    c = crownGold;
                }

                // Angry glowing eyes
                float leftEye = Vector2.Distance(p, new Vector2(size * 0.36f, size * 0.50f));
                float rightEye = Vector2.Distance(p, new Vector2(size * 0.64f, size * 0.50f));
                if (leftEye < 11f || rightEye < 11f)
                {
                    c = (leftEye < 5f || rightEye < 5f) ? pupil : eyeWhite;
                }

                // Toothy boss grin
                if (y >= size * 0.24f && y <= size * 0.34f && Mathf.Abs(x - center.x) < size * 0.22f)
                {
                    c = ((x / 10) % 2 == 0 && y > size * 0.29f) ? Color.white : pupil;
                }

                tex.SetPixel(x, y, c);
            }
        }
        SaveAndConfigureSprite(tex, path, size);
    }

    private static void CreateSolidWhiteSprite(string fileName, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        SaveAndConfigureSprite(tex, path, size);
    }

    private static void CreateCrackSprite(string fileName, int stage, int size)
    {
        string path = $"{SPRITES_FOLDER}/{fileName}";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

        Color crack = new Color(0.1f, 0.06f, 0.04f, 0.9f);
        DrawCrackLine(pixels, size, new Vector2(64, 64), new Vector2(22, 108), crack, 2);
        DrawCrackLine(pixels, size, new Vector2(64, 64), new Vector2(104, 84), crack, 2);

        if (stage >= 2)
        {
            DrawCrackLine(pixels, size, new Vector2(64, 64), new Vector2(24, 24), crack, 3);
            DrawCrackLine(pixels, size, new Vector2(44, 88), new Vector2(14, 70), crack, 2);
            DrawCrackLine(pixels, size, new Vector2(88, 72), new Vector2(114, 52), crack, 2);
        }

        if (stage >= 3)
        {
            DrawCrackLine(pixels, size, new Vector2(64, 64), new Vector2(108, 20), crack, 3);
            DrawCrackLine(pixels, size, new Vector2(48, 42), new Vector2(64, 10), crack, 3);
            DrawCrackLine(pixels, size, new Vector2(64, 92), new Vector2(68, 120), crack, 2);
            DrawCrackLine(pixels, size, new Vector2(36, 54), new Vector2(10, 48), crack, 2);
        }

        tex.SetPixels(pixels);
        SaveAndConfigureSprite(tex, path, size);
    }

    private static void DrawCrackLine(Color[] pixels, int size, Vector2 a, Vector2 b, Color col, int thickness)
    {
        int segments = 32;
        Vector2 prev = a;
        Vector2 perp = new Vector2(-(b.y - a.y), b.x - a.x).normalized;

        for (int s = 1; s <= segments; s++)
        {
            float t = (float)s / segments;
            float offset = (s < segments) ? Mathf.Sin(s * 2.9f + a.x + b.y) * 4f : 0f;
            Vector2 next = Vector2.Lerp(a, b, t) + perp * offset;

            int samples = Mathf.Max(4, Mathf.CeilToInt(Vector2.Distance(prev, next) * 2f));
            for (int i = 0; i <= samples; i++)
            {
                Vector2 p = Vector2.Lerp(prev, next, (float)i / samples);
                int cx = Mathf.RoundToInt(p.x);
                int cy = Mathf.RoundToInt(p.y);
                for (int dy = -thickness; dy <= thickness; dy++)
                {
                    for (int dx = -thickness; dx <= thickness; dx++)
                    {
                        if (dx * dx + dy * dy > thickness * thickness) continue;
                        int px = cx + dx;
                        int py = cy + dy;
                        if (px >= 0 && px < size && py >= 0 && py < size)
                        {
                            pixels[py * size + px] = col;
                        }
                    }
                }
            }
            prev = next;
        }
    }

    private static void SaveAndConfigureSprite(Texture2D tex, string assetPath, float pixelsPerUnit)
    {
        tex.Apply();
        byte[] png = tex.EncodeToPNG();
        Object.DestroyImmediate(tex);

        File.WriteAllBytes(assetPath, png);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;
        string parent = Path.GetDirectoryName(folderPath).Replace('\\', '/');
        string folder = Path.GetFileName(folderPath);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder);
    }
}
#endif
