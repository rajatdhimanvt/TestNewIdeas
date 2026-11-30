#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Automatically configures Sprite import settings and 9-slice borders for all
/// Ball Merge UI, BallKit, Block, and Resources/BallMerge/UI sprites.
/// </summary>
public class BallMergeSpriteImportProcessor : AssetPostprocessor
{
    private static readonly Dictionary<string, Vector4> NineSliceBorders = new Dictionary<string, Vector4>
    {
        { "Btn_Capsule_Green", new Vector4(128f, 60f, 128f, 60f) },
        { "Btn_Capsule_Blue", new Vector4(128f, 60f, 128f, 60f) },
        { "Btn_Capsule_Gold", new Vector4(128f, 60f, 128f, 60f) },
        { "Btn_Capsule_Red", new Vector4(128f, 60f, 128f, 60f) },
        { "Btn_Capsule_Orange", new Vector4(128f, 60f, 128f, 60f) },
        { "Btn_Square_Blue", new Vector4(56f, 56f, 56f, 56f) },
        { "Btn_Square_Purple", new Vector4(56f, 56f, 56f, 56f) },
        { "Btn_Square_Red", new Vector4(56f, 56f, 56f, 56f) },
        { "Panel_GoldFrame", new Vector4(72f, 72f, 72f, 72f) },
        { "Card_Purple_GoldFrame", new Vector4(58f, 52f, 58f, 52f) },
        { "Hud_TopBar_GoldFrame", new Vector4(40f, 32f, 40f, 32f) },
        { "Frame_Splash_Gold", new Vector4(48f, 52f, 48f, 52f) },
        { "Pill_GoldTrim_Dark", new Vector4(180f, 64f, 180f, 64f) },
        { "Pill_CyanBorder_Dark", new Vector4(50f, 22f, 50f, 22f) },
        { "Card_Day_Base", new Vector4(32f, 32f, 32f, 32f) },
        { "Theme_Strip_Cosmic", new Vector4(32f, 28f, 32f, 28f) },
        { "Theme_Strip_Ocean", new Vector4(32f, 28f, 32f, 28f) },
        { "Theme_Strip_Sky", new Vector4(32f, 28f, 32f, 28f) },
        { "Theme_Strip_Sunset", new Vector4(32f, 28f, 32f, 28f) },
        { "Container_Glass_U", new Vector4(52f, 62f, 52f, 52f) },
    };

    private static bool IsManagedSpritePath(string assetPath)
    {
        if (string.IsNullOrEmpty(assetPath)) return false;
        string normalized = assetPath.Replace('\\', '/');
        return normalized.StartsWith("Assets/Game/Sprites/BallMergeUI/")
            || normalized.StartsWith("Assets/Game/Sprites/BallKits/")
            || normalized.StartsWith("Assets/Game/Sprites/Blocks/")
            || normalized.StartsWith("Assets/Resources/BallMerge/UI/");
    }

    private void OnPreprocessTexture()
    {
        if (!IsManagedSpritePath(assetPath)) return;
        if (!(assetImporter is TextureImporter importer)) return;

        ApplySettingsToImporter(importer, assetPath);
    }

    private static void ApplySettingsToImporter(TextureImporter importer, string path)
    {
        string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
        bool isBackdrop = fileName.StartsWith("Bg_") || fileName.StartsWith("Map_");

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = isBackdrop ? 4096 : 2048;
        importer.textureCompression = isBackdrop
            ? TextureImporterCompression.CompressedHQ
            : TextureImporterCompression.Uncompressed;

        if (path.Replace('\\', '/').StartsWith("Assets/Game/Sprites/Blocks/"))
        {
            // Keep world-space blocks consistent (match Block_Crate_Weak 412px -> ~400 PPU for ~1 unit size)
            importer.spritePixelsPerUnit = fileName.Contains("Shelf") || fileName.Contains("Moving") ? 190f : 400f;
        }
        else
        {
            importer.spritePixelsPerUnit = 100f;
        }

        if (NineSliceBorders.TryGetValue(fileName, out Vector4 border))
        {
            importer.spriteBorder = border;
        }
    }

    public static void ConfigureAllManagedSprites()
    {
        string[] folders =
        {
            "Assets/Game/Sprites/BallMergeUI",
            "Assets/Game/Sprites/BallKits",
            "Assets/Game/Sprites/Blocks",
            "Assets/Resources/BallMerge/UI"
        };

        List<string> validFolders = new List<string>();
        foreach (string f in folders)
        {
            if (AssetDatabase.IsValidFolder(f)) validFolders.Add(f);
        }
        if (validFolders.Count == 0) return;

        string[] guids = AssetDatabase.FindAssets("t:Texture2D", validFolders.ToArray());
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!IsManagedSpritePath(path)) continue;

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
            bool needsReimport = importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Single
                || !importer.alphaIsTransparency
                || importer.mipmapEnabled;

            if (NineSliceBorders.TryGetValue(fileName, out Vector4 expectedBorder))
            {
                if ((importer.spriteBorder - expectedBorder).sqrMagnitude > 0.1f)
                {
                    needsReimport = true;
                }
            }

            if (needsReimport)
            {
                ApplySettingsToImporter(importer, path);
                importer.SaveAndReimport();
            }
        }
    }
}
#endif
