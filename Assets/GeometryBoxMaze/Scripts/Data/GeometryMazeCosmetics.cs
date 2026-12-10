using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeometryBoxMaze
{
    public enum GeometryMazeTiltControlMode
    {
        Gyro3DFull = 0,
        HandHeld45 = 1,
        TabletopFlat = 2
    }

    public enum CameraMotionMode
    {
        Full = 0,
        Gentle = 1,
        Off = 2
    }

    [Serializable]
    public struct TrailDefinition
    {
        public string id;
        public string displayName;
        public string subtitle;
        public int price;
        public Color startColor;
        public Color endColor;
        public float widthMultiplier;
        public Color sparkTint;
        public bool emitsParticles;
        [Range(0, 4)]
        [Tooltip("0=None, 1=Ink Droplets, 2=Neon Sparks, 3=Chalk Dust, 4=Prism Rainbow")]
        public int particleStyle;
    }

    [Serializable]
    public struct StickerBadgeDefinition
    {
        public string id;
        public string displayName;
        public string subtitle;
        public int requiredStars;
        public Color accentColor;
        public Color secondaryColor;
    }

    [Serializable]
    public struct MarbleSkinDefinition
    {
        public string id;
        public string displayName;
        public int price;
        [Range(0, 5)]
        [Tooltip("0=Chrome Steel, 1=Cat's-Eye Glass, 2=Neon Plasma, 3=Golden Brass, 4=Lava Core, 5=Cosmic Prism")]
        public int shaderMode;
        public Color baseColor;
        public Color accentColor;
        public Color trailStartColor;
        public Color trailEndColor;
    }

    [Serializable]
    public struct BoxThemeDefinition
    {
        public string id;
        public string displayName;
        public string subtitle;
        public int price;
        public Color trayTint;
        public Color frameTint;
        public Color wallTint;
        public Color deskTint;
    }

    [Serializable]
    public struct UiThemeDefinition
    {
        public string id;
        public string displayName;
        public string subtitle;
        public int price;
        public Color deskFrameColor;
        public Color sheetColor;
        public Color capsuleBgColor;
        public Color capsuleBorderColor;
        public Color primaryInkColor;
        public Color accentColor;
        public Color rulerDockColor;
        public Color marginLineColor;
    }

    /// <summary>
    /// Persistent Marble Skins, Geometry Box Board Skins, UI/Map Themes, and Tilt Steering Mode catalog.
    /// Reads dynamically from GeometryMazeShopCatalog ScriptableObject so designers
    /// can add unlimited skins, board boxes & UI themes directly in the Inspector.
    /// </summary>
    public static class GeometryMazeCosmetics
    {
        private const string PREF_EQUIPPED_SKIN = "GeometryMaze_EquippedSkin";
        private const string PREF_EQUIPPED_THEME = "GeometryMaze_EquippedTheme";
        private const string PREF_EQUIPPED_UI_THEME = "GeometryMaze_EquippedUiTheme";
        private const string PREF_EQUIPPED_TRAIL = "GeometryMaze_EquippedTrail";
        private const string PREF_EQUIPPED_STICKER = "GeometryMaze_EquippedSticker";
        private const string PREF_UNLOCK_SKIN_PREFIX = "GeometryMaze_SkinUnlocked_";
        private const string PREF_UNLOCK_THEME_PREFIX = "GeometryMaze_ThemeUnlocked_";
        private const string PREF_UNLOCK_UI_THEME_PREFIX = "GeometryMaze_UiThemeUnlocked_";
        private const string PREF_UNLOCK_TRAIL_PREFIX = "GeometryMaze_TrailUnlocked_";
        private const string PREF_TILT_MODE = "GeometryMaze_TiltControlMode";
        private const string PREF_AUTO_CENTER_START = "GeometryMaze_AutoCenterOnStart";
        private const string PREF_CAMERA_MOTION = "GeometryMaze_CameraMotionMode";
        private const string PREF_LEFT_HANDED_HUD = "GeometryMaze_LeftHandedHud";

        public static bool AutoCenterOnLevelStart
        {
            get => PlayerPrefs.GetInt(PREF_AUTO_CENTER_START, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(PREF_AUTO_CENTER_START, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static CameraMotionMode CameraMotion
        {
            get => (CameraMotionMode)Mathf.Clamp(PlayerPrefs.GetInt(PREF_CAMERA_MOTION, 0), 0, 2);
            set
            {
                PlayerPrefs.SetInt(PREF_CAMERA_MOTION, Mathf.Clamp((int)value, 0, 2));
                PlayerPrefs.Save();
                OnCosmeticsChanged?.Invoke();
            }
        }

        public static float CameraTiltMultiplier
        {
            get
            {
                switch (CameraMotion)
                {
                    case CameraMotionMode.Gentle: return 0.38f;
                    case CameraMotionMode.Off: return 0f;
                    default: return 1.0f;
                }
            }
        }

        public static string GetCameraMotionLabel(CameraMotionMode mode)
        {
            switch (mode)
            {
                case CameraMotionMode.Gentle: return "GENTLE";
                case CameraMotionMode.Off: return "STILL (OFF)";
                default: return "FULL 3D";
            }
        }

        public static bool LeftHandedHud
        {
            get => PlayerPrefs.GetInt(PREF_LEFT_HANDED_HUD, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(PREF_LEFT_HANDED_HUD, value ? 1 : 0);
                PlayerPrefs.Save();
                OnCosmeticsChanged?.Invoke();
            }
        }

        public static event Action OnCosmeticsChanged;

        private static GeometryMazeShopCatalog activeCatalog;
        private static string trialSkinId = string.Empty;
        private static string trialThemeId = string.Empty;
        private static string trialUiThemeId = string.Empty;
        private static string trialTrailId = string.Empty;

        public static string ActiveTrialSkinId => trialSkinId;
        public static string ActiveTrialThemeId => trialThemeId;
        public static string ActiveTrialUiThemeId => trialUiThemeId;
        public static string ActiveTrialTrailId => trialTrailId;
        public static bool HasActiveTrial => !string.IsNullOrEmpty(trialSkinId)
                                             || !string.IsNullOrEmpty(trialThemeId)
                                             || !string.IsNullOrEmpty(trialUiThemeId)
                                             || !string.IsNullOrEmpty(trialTrailId);

        public static readonly TrailDefinition[] DefaultTrails =
        {
            new TrailDefinition
            {
                id = "default_glow",
                displayName = "DEFAULT GLOW",
                subtitle = "MATCHES MARBLE",
                price = 0,
                startColor = new Color(0.75f, 0.92f, 1f, 0.62f),
                endColor = new Color(0.45f, 0.78f, 1f, 0f),
                widthMultiplier = 1.0f,
                sparkTint = new Color(0.75f, 0.92f, 1f, 1f),
                emitsParticles = false,
                particleStyle = 0
            },
            new TrailDefinition
            {
                id = "ink_ribbon",
                displayName = "INK RIBBON",
                subtitle = "FOUNTAIN PEN STREAM",
                price = 120,
                startColor = new Color(0.11f, 0.25f, 0.72f, 0.86f),
                endColor = new Color(0.24f, 0.52f, 0.98f, 0f),
                widthMultiplier = 1.28f,
                sparkTint = new Color(0.14f, 0.34f, 0.88f, 1f),
                emitsParticles = true,
                particleStyle = 1
            },
            new TrailDefinition
            {
                id = "neon_spark",
                displayName = "NEON SPARK",
                subtitle = "ARC DISCHARGE",
                price = 220,
                startColor = new Color(0.08f, 0.95f, 1f, 0.92f),
                endColor = new Color(0.48f, 0.24f, 1f, 0f),
                widthMultiplier = 1.15f,
                sparkTint = new Color(0.16f, 0.94f, 1f, 1f),
                emitsParticles = true,
                particleStyle = 2
            },
            new TrailDefinition
            {
                id = "chalk_dust",
                displayName = "CHALK DUST",
                subtitle = "POWDERY CLASSROOM",
                price = 280,
                startColor = new Color(0.98f, 0.95f, 0.86f, 0.84f),
                endColor = new Color(0.88f, 0.82f, 0.72f, 0f),
                widthMultiplier = 1.40f,
                sparkTint = new Color(0.98f, 0.94f, 0.82f, 1f),
                emitsParticles = true,
                particleStyle = 3
            },
            new TrailDefinition
            {
                id = "prism_rainbow",
                displayName = "RAINBOW PRISM",
                subtitle = "SPECTRUM RIBBON",
                price = 420,
                startColor = new Color(1f, 0.30f, 0.58f, 0.92f),
                endColor = new Color(0.14f, 0.92f, 1f, 0f),
                widthMultiplier = 1.32f,
                sparkTint = new Color(1f, 0.86f, 0.22f, 1f),
                emitsParticles = true,
                particleStyle = 4
            }
        };

        public static readonly StickerBadgeDefinition[] DefaultMilestoneStickers =
        {
            new StickerBadgeDefinition
            {
                id = "starter_star",
                displayName = "FIRST 3★ STARTER",
                subtitle = "UNLOCK AT 3 STARS",
                requiredStars = 3,
                accentColor = new Color(0.98f, 0.72f, 0.14f, 1f),
                secondaryColor = new Color(0.12f, 0.52f, 0.94f, 1f)
            },
            new StickerBadgeDefinition
            {
                id = "compass_ace",
                displayName = "COMPASS ACE",
                subtitle = "UNLOCK AT 9 STARS",
                requiredStars = 9,
                accentColor = new Color(0.14f, 0.72f, 0.96f, 1f),
                secondaryColor = new Color(0.10f, 0.24f, 0.46f, 1f)
            },
            new StickerBadgeDefinition
            {
                id = "ruler_pro",
                displayName = "PROTRACTOR PRO",
                subtitle = "UNLOCK AT 18 STARS",
                requiredStars = 18,
                accentColor = new Color(0.12f, 0.78f, 0.50f, 1f),
                secondaryColor = new Color(0.06f, 0.34f, 0.22f, 1f)
            },
            new StickerBadgeDefinition
            {
                id = "pin_collector",
                displayName = "BRASS PIN CLUB",
                subtitle = "UNLOCK AT 30 STARS",
                requiredStars = 30,
                accentColor = new Color(0.95f, 0.44f, 0.16f, 1f),
                secondaryColor = new Color(0.99f, 0.86f, 0.30f, 1f)
            },
            new StickerBadgeDefinition
            {
                id = "portal_master",
                displayName = "WARP ARCHITECT",
                subtitle = "UNLOCK AT 45 STARS",
                requiredStars = 45,
                accentColor = new Color(0.62f, 0.28f, 0.96f, 1f),
                secondaryColor = new Color(0.18f, 0.92f, 0.98f, 1f)
            },
            new StickerBadgeDefinition
            {
                id = "lab_master",
                displayName = "TIN BOX SCHOLAR",
                subtitle = "UNLOCK AT 75 STARS",
                requiredStars = 75,
                accentColor = new Color(0.94f, 0.24f, 0.46f, 1f),
                secondaryColor = new Color(1f, 0.84f, 0.26f, 1f)
            },
            new StickerBadgeDefinition
            {
                id = "sovereign_crown",
                displayName = "GOLD SOVEREIGN",
                subtitle = "UNLOCK AT 100 STARS",
                requiredStars = 100,
                accentColor = new Color(1f, 0.82f, 0.16f, 1f),
                secondaryColor = new Color(0.56f, 0.30f, 0.04f, 1f)
            }
        };

        public static readonly MarbleSkinDefinition[] DefaultMarbleSkins =
        {
            new MarbleSkinDefinition
            {
                id = "chrome_steel",
                displayName = "CHROME STEEL",
                price = 0,
                shaderMode = 0,
                baseColor = new Color(0.84f, 0.88f, 0.94f, 1f),
                accentColor = new Color(0.24f, 0.62f, 0.98f, 1f),
                trailStartColor = new Color(0.75f, 0.92f, 1f, 0.55f),
                trailEndColor = new Color(0.45f, 0.78f, 1f, 0f)
            },
            new MarbleSkinDefinition
            {
                id = "emerald_catseye",
                displayName = "CAT'S-EYE GLASS",
                price = 150,
                shaderMode = 1,
                baseColor = new Color(0.72f, 0.96f, 0.88f, 1f),
                accentColor = new Color(0.08f, 0.84f, 0.54f, 1f),
                trailStartColor = new Color(0.22f, 1f, 0.68f, 0.62f),
                trailEndColor = new Color(0.08f, 0.84f, 0.54f, 0f)
            },
            new MarbleSkinDefinition
            {
                id = "neon_plasma",
                displayName = "NEON PLASMA",
                price = 250,
                shaderMode = 2,
                baseColor = new Color(0.14f, 0.22f, 0.42f, 1f),
                accentColor = new Color(0.16f, 0.94f, 1f, 1f),
                trailStartColor = new Color(0.16f, 0.94f, 1f, 0.72f),
                trailEndColor = new Color(0.48f, 0.28f, 1f, 0f)
            },
            new MarbleSkinDefinition
            {
                id = "golden_brass",
                displayName = "GOLDEN BRASS",
                price = 350,
                shaderMode = 3,
                baseColor = new Color(0.98f, 0.78f, 0.26f, 1f),
                accentColor = new Color(1f, 0.95f, 0.70f, 1f),
                trailStartColor = new Color(1f, 0.86f, 0.28f, 0.65f),
                trailEndColor = new Color(0.95f, 0.55f, 0.12f, 0f)
            },
            new MarbleSkinDefinition
            {
                id = "lava_core",
                displayName = "LAVA CORE",
                price = 500,
                shaderMode = 4,
                baseColor = new Color(0.22f, 0.12f, 0.14f, 1f),
                accentColor = new Color(1f, 0.36f, 0.08f, 1f),
                trailStartColor = new Color(1f, 0.45f, 0.12f, 0.74f),
                trailEndColor = new Color(0.92f, 0.14f, 0.08f, 0f)
            },
            new MarbleSkinDefinition
            {
                id = "cosmic_prism",
                displayName = "COSMIC PRISM",
                price = 700,
                shaderMode = 5,
                baseColor = new Color(0.88f, 0.84f, 1f, 1f),
                accentColor = new Color(0.88f, 0.42f, 1f, 1f),
                trailStartColor = new Color(0.92f, 0.55f, 1f, 0.72f),
                trailEndColor = new Color(0.24f, 0.88f, 1f, 0f)
            }
        };

        public static readonly BoxThemeDefinition[] DefaultBoxThemes =
        {
            new BoxThemeDefinition
            {
                id = "classic_camlin",
                displayName = "CLASSIC GEOMETRY",
                subtitle = "CAMLIN STEEL TIN",
                price = 0,
                trayTint = Color.white,
                frameTint = Color.white,
                wallTint = Color.white,
                deskTint = new Color(0.94f, 0.90f, 0.86f, 1f)
            },
            new BoxThemeDefinition
            {
                id = "vintage_maple",
                displayName = "VINTAGE WOODBOX",
                subtitle = "WARM OAK TRAY",
                price = 200,
                trayTint = new Color(0.96f, 0.88f, 0.72f, 1f),
                frameTint = new Color(0.56f, 0.34f, 0.16f, 1f),
                wallTint = new Color(0.98f, 0.92f, 0.80f, 1f),
                deskTint = new Color(0.76f, 0.66f, 0.56f, 1f)
            },
            new BoxThemeDefinition
            {
                id = "dark_blueprint",
                displayName = "DARK BLUEPRINT",
                subtitle = "NEON CYAN BOARD",
                price = 400,
                trayTint = new Color(0.11f, 0.18f, 0.30f, 1f),
                frameTint = new Color(0.08f, 0.52f, 0.78f, 1f),
                wallTint = new Color(0.32f, 0.88f, 0.98f, 1f),
                deskTint = new Color(0.28f, 0.34f, 0.44f, 1f)
            },
            new BoxThemeDefinition
            {
                id = "frost_rose",
                displayName = "FROST CORAL ACRYLIC",
                subtitle = "ROSE QUARTZ BOX",
                price = 600,
                trayTint = new Color(1.0f, 0.90f, 0.94f, 1f),
                frameTint = new Color(0.86f, 0.28f, 0.46f, 1f),
                wallTint = new Color(1.0f, 0.97f, 0.98f, 1f),
                deskTint = new Color(0.96f, 0.92f, 0.94f, 1f)
            }
        };

        public static readonly UiThemeDefinition[] DefaultUiThemes =
        {
            new UiThemeDefinition
            {
                id = "classic_blue_ui",
                displayName = "CLASSIC BLUE UI",
                subtitle = "DEFAULT NOTEBOOK LOOK",
                price = 0,
                deskFrameColor = new Color(0.92f, 0.88f, 0.85f, 1f),
                sheetColor = new Color(0.984f, 0.969f, 0.933f, 1f),
                capsuleBgColor = new Color(0.992f, 0.980f, 0.945f, 0.96f),
                capsuleBorderColor = new Color(0.06f, 0.10f, 0.18f, 0.14f),
                primaryInkColor = new Color(0.07f, 0.10f, 0.18f, 1f),
                accentColor = new Color(0.145f, 0.388f, 0.922f, 1f),
                rulerDockColor = Color.white,
                marginLineColor = new Color(0.88f, 0.28f, 0.34f, 0.44f)
            },
            new UiThemeDefinition
            {
                id = "cyber_ui",
                displayName = "CYBER THEME UI",
                subtitle = "DARK NEON CYBER LOOK",
                price = 500,
                deskFrameColor = new Color(0.08f, 0.12f, 0.22f, 1f),
                sheetColor = new Color(0.055f, 0.114f, 0.212f, 1f),
                capsuleBgColor = new Color(0.059f, 0.137f, 0.259f, 0.94f),
                capsuleBorderColor = new Color(0.22f, 0.84f, 1.0f, 0.56f),
                primaryInkColor = new Color(0.902f, 0.957f, 1.0f, 1f),
                accentColor = new Color(0.282f, 0.698f, 1.0f, 1f),
                rulerDockColor = new Color(0.075f, 0.14f, 0.26f, 0.98f),
                marginLineColor = new Color(0.28f, 0.80f, 1.0f, 0.52f)
            }
        };

        public static void SetCatalog(GeometryMazeShopCatalog catalog)
        {
            if (catalog != null)
            {
                activeCatalog = catalog;
            }
        }

        public static GeometryMazeShopCatalog ShopCatalog
        {
            get
            {
                EnsureCatalogLoaded();
                return activeCatalog;
            }
        }

        private static void EnsureCatalogLoaded()
        {
            if (activeCatalog != null) return;
            activeCatalog = Resources.Load<GeometryMazeShopCatalog>("GeometryMazeShopCatalog");
#if UNITY_EDITOR
            if (activeCatalog == null)
            {
                activeCatalog = UnityEditor.AssetDatabase.LoadAssetAtPath<GeometryMazeShopCatalog>(
                    "Assets/GeometryBoxMaze/Resources/GeometryMazeShopCatalog.asset");
            }
            if (activeCatalog == null)
            {
                activeCatalog = UnityEditor.AssetDatabase.LoadAssetAtPath<GeometryMazeShopCatalog>(
                    "Assets/GeometryBoxMaze/Data/GeometryMazeShopCatalog.asset");
            }
#endif
        }

        public static IReadOnlyList<MarbleSkinDefinition> MarbleSkins
        {
            get
            {
                EnsureCatalogLoaded();
                if (activeCatalog != null && activeCatalog.marbleSkins != null && activeCatalog.marbleSkins.Count > 0)
                {
                    return activeCatalog.marbleSkins;
                }
                return DefaultMarbleSkins;
            }
        }

        public static IReadOnlyList<BoxThemeDefinition> BoxThemes
        {
            get
            {
                EnsureCatalogLoaded();
                if (activeCatalog != null && activeCatalog.boxThemes != null && activeCatalog.boxThemes.Count > 0)
                {
                    return activeCatalog.boxThemes;
                }
                return DefaultBoxThemes;
            }
        }

        public static IReadOnlyList<UiThemeDefinition> UiThemes
        {
            get
            {
                EnsureCatalogLoaded();
                if (activeCatalog != null && activeCatalog.uiThemes != null && activeCatalog.uiThemes.Count > 0)
                {
                    return activeCatalog.uiThemes;
                }
                return DefaultUiThemes;
            }
        }

        public static IReadOnlyList<TrailDefinition> MarbleTrails
        {
            get
            {
                EnsureCatalogLoaded();
                if (activeCatalog != null && activeCatalog.trails != null && activeCatalog.trails.Count > 0)
                {
                    return activeCatalog.trails;
                }
                return DefaultTrails;
            }
        }

        public static IReadOnlyList<StickerBadgeDefinition> MilestoneStickers
        {
            get
            {
                EnsureCatalogLoaded();
                if (activeCatalog != null && activeCatalog.milestoneStickers != null && activeCatalog.milestoneStickers.Count > 0)
                {
                    return activeCatalog.milestoneStickers;
                }
                return DefaultMilestoneStickers;
            }
        }

        public static int SkinCount => MarbleSkins.Count;
        public static int ThemeCount => BoxThemes.Count;
        public static int UiThemeCount => UiThemes.Count;
        public static int TrailCount => MarbleTrails.Count;
        public static int StickerCount => MilestoneStickers.Count;

        public static GeometryMazeTiltControlMode TiltMode
        {
            get => (GeometryMazeTiltControlMode)Mathf.Clamp(PlayerPrefs.GetInt(PREF_TILT_MODE, 0), 0, 2);
            set
            {
                PlayerPrefs.SetInt(PREF_TILT_MODE, Mathf.Clamp((int)value, 0, 2));
                PlayerPrefs.Save();
                OnCosmeticsChanged?.Invoke();
            }
        }

        public static string GetTiltModeLabel(GeometryMazeTiltControlMode mode)
        {
            switch (mode)
            {
                case GeometryMazeTiltControlMode.Gyro3DFull: return "GYRO 3D ROTATE";
                case GeometryMazeTiltControlMode.HandHeld45: return "HAND-HELD 45 DEG";
                case GeometryMazeTiltControlMode.TabletopFlat: return "TABLETOP FLAT";
                default: return "GYRO 3D ROTATE";
            }
        }

        public static string EquippedSkinId
        {
            get => PlayerPrefs.GetString(PREF_EQUIPPED_SKIN, MarbleSkins[0].id);
            private set => PlayerPrefs.SetString(PREF_EQUIPPED_SKIN, value);
        }

        public static string EquippedThemeId
        {
            get => PlayerPrefs.GetString(PREF_EQUIPPED_THEME, BoxThemes[0].id);
            private set => PlayerPrefs.SetString(PREF_EQUIPPED_THEME, value);
        }

        public static string EquippedUiThemeId
        {
            get => PlayerPrefs.GetString(PREF_EQUIPPED_UI_THEME, UiThemes[0].id);
            private set => PlayerPrefs.SetString(PREF_EQUIPPED_UI_THEME, value);
        }

        public static string EquippedTrailId
        {
            get => PlayerPrefs.GetString(PREF_EQUIPPED_TRAIL, MarbleTrails[0].id);
            private set => PlayerPrefs.SetString(PREF_EQUIPPED_TRAIL, value);
        }

        public static string EquippedStickerId
        {
            get => PlayerPrefs.GetString(PREF_EQUIPPED_STICKER, string.Empty);
            private set => PlayerPrefs.SetString(PREF_EQUIPPED_STICKER, value);
        }

        public static string EffectiveSkinId => !string.IsNullOrEmpty(trialSkinId) ? trialSkinId : EquippedSkinId;
        public static string EffectiveThemeId => !string.IsNullOrEmpty(trialThemeId) ? trialThemeId : EquippedThemeId;
        public static string EffectiveUiThemeId => !string.IsNullOrEmpty(trialUiThemeId) ? trialUiThemeId : EquippedUiThemeId;
        public static string EffectiveTrailId => !string.IsNullOrEmpty(trialTrailId) ? trialTrailId : EquippedTrailId;

        public static bool IsSkinUnlocked(int index)
        {
            IReadOnlyList<MarbleSkinDefinition> skins = MarbleSkins;
            if (index < 0 || index >= skins.Count) return false;
            if (index == 0 || skins[index].price <= 0) return true;
            return PlayerPrefs.GetInt(PREF_UNLOCK_SKIN_PREFIX + skins[index].id, 0) == 1;
        }

        public static bool IsThemeUnlocked(int index)
        {
            IReadOnlyList<BoxThemeDefinition> themes = BoxThemes;
            if (index < 0 || index >= themes.Count) return false;
            if (index == 0 || themes[index].price <= 0) return true;
            return PlayerPrefs.GetInt(PREF_UNLOCK_THEME_PREFIX + themes[index].id, 0) == 1;
        }

        public static bool IsUiThemeUnlocked(int index)
        {
            IReadOnlyList<UiThemeDefinition> themes = UiThemes;
            if (index < 0 || index >= themes.Count) return false;
            if (index == 0 || themes[index].price <= 0) return true;
            return PlayerPrefs.GetInt(PREF_UNLOCK_UI_THEME_PREFIX + themes[index].id, 0) == 1;
        }

        public static bool IsTrailUnlocked(int index)
        {
            IReadOnlyList<TrailDefinition> trails = MarbleTrails;
            if (index < 0 || index >= trails.Count) return false;
            if (index == 0 || trails[index].price <= 0) return true;
            return PlayerPrefs.GetInt(PREF_UNLOCK_TRAIL_PREFIX + trails[index].id, 0) == 1;
        }

        public static bool IsTrailTrialActive(int index)
        {
            if (string.IsNullOrEmpty(trialTrailId)) return false;
            IReadOnlyList<TrailDefinition> trails = MarbleTrails;
            return index >= 0 && index < trails.Count && !IsTrailUnlocked(index) && trails[index].id == trialTrailId;
        }

        public static bool IsStickerUnlocked(int index, int totalStarsEarned)
        {
            IReadOnlyList<StickerBadgeDefinition> stickers = MilestoneStickers;
            if (index < 0 || index >= stickers.Count) return false;
            return totalStarsEarned >= stickers[index].requiredStars;
        }

        public static int GetUnlockedStickerCount(int totalStarsEarned)
        {
            IReadOnlyList<StickerBadgeDefinition> stickers = MilestoneStickers;
            int count = 0;
            for (int i = 0; i < stickers.Count; i++)
            {
                if (totalStarsEarned >= stickers[i].requiredStars) count++;
            }
            return count;
        }

        public static bool TryGetEquippedSticker(int totalStarsEarned, out StickerBadgeDefinition sticker)
        {
            IReadOnlyList<StickerBadgeDefinition> stickers = MilestoneStickers;
            string wanted = EquippedStickerId;
            if (!string.IsNullOrEmpty(wanted))
            {
                for (int i = 0; i < stickers.Count; i++)
                {
                    if (stickers[i].id == wanted && totalStarsEarned >= stickers[i].requiredStars)
                    {
                        sticker = stickers[i];
                        return true;
                    }
                }
            }
            for (int i = stickers.Count - 1; i >= 0; i--)
            {
                if (totalStarsEarned >= stickers[i].requiredStars)
                {
                    sticker = stickers[i];
                    return true;
                }
            }
            sticker = default;
            return false;
        }

        public static bool TryEquipSticker(int index, int totalStarsEarned, out string message)
        {
            IReadOnlyList<StickerBadgeDefinition> stickers = MilestoneStickers;
            if (index < 0 || index >= stickers.Count)
            {
                message = "INVALID STICKER";
                return false;
            }
            StickerBadgeDefinition st = stickers[index];
            if (totalStarsEarned < st.requiredStars)
            {
                message = $"EARN {st.requiredStars} STARS TO UNLOCK!";
                return false;
            }
            EquippedStickerId = st.id;
            PlayerPrefs.Save();
            OnCosmeticsChanged?.Invoke();
            message = $"{st.displayName} STICKER STUCK ON BOX!";
            return true;
        }

        public static TrailDefinition GetEquippedTrail()
        {
            IReadOnlyList<TrailDefinition> trails = MarbleTrails;
            if (!string.IsNullOrEmpty(trialTrailId))
            {
                for (int i = 0; i < trails.Count; i++)
                {
                    if (trails[i].id == trialTrailId && !IsTrailUnlocked(i)) return trails[i];
                }
            }
            string id = EquippedTrailId;
            for (int i = 0; i < trails.Count; i++)
            {
                if (trails[i].id == id && IsTrailUnlocked(i)) return trails[i];
            }
            return trails[0];
        }

        public static bool GrantTrialTrailForOneLevel(int index, out string message)
        {
            IReadOnlyList<TrailDefinition> trails = MarbleTrails;
            if (index < 0 || index >= trails.Count)
            {
                message = "INVALID TRAIL";
                return false;
            }
            if (IsTrailUnlocked(index))
            {
                trialTrailId = string.Empty;
                EquippedTrailId = trails[index].id;
                PlayerPrefs.Save();
                OnCosmeticsChanged?.Invoke();
                message = $"{trails[index].displayName} EQUIPPED!";
                return true;
            }
            trialTrailId = trails[index].id;
            OnCosmeticsChanged?.Invoke();
            message = $"{trails[index].displayName} FREE TRIAL ARMED (1 LEVEL)!";
            return true;
        }

        public static bool TryBuyOrEquipTrail(int index, out string message)
        {
            IReadOnlyList<TrailDefinition> trails = MarbleTrails;
            if (index < 0 || index >= trails.Count)
            {
                message = "INVALID TRAIL";
                return false;
            }
            TrailDefinition trail = trails[index];
            if (IsTrailUnlocked(index))
            {
                trialTrailId = string.Empty;
                EquippedTrailId = trail.id;
                PlayerPrefs.Save();
                OnCosmeticsChanged?.Invoke();
                message = $"{trail.displayName} EQUIPPED!";
                return true;
            }
            if (!GeometryMazeProgress.SpendCoins(trail.price))
            {
                message = $"NEED {trail.price} COINS!";
                return false;
            }
            trialTrailId = string.Empty;
            PlayerPrefs.SetInt(PREF_UNLOCK_TRAIL_PREFIX + trail.id, 1);
            EquippedTrailId = trail.id;
            PlayerPrefs.Save();
            OnCosmeticsChanged?.Invoke();
            message = $"{trail.displayName} UNLOCKED!";
            return true;
        }

        public static bool IsSkinTrialActive(int index)
        {
            if (string.IsNullOrEmpty(trialSkinId)) return false;
            IReadOnlyList<MarbleSkinDefinition> skins = MarbleSkins;
            return index >= 0 && index < skins.Count && !IsSkinUnlocked(index) && skins[index].id == trialSkinId;
        }

        public static bool IsThemeTrialActive(int index)
        {
            if (string.IsNullOrEmpty(trialThemeId)) return false;
            IReadOnlyList<BoxThemeDefinition> themes = BoxThemes;
            return index >= 0 && index < themes.Count && !IsThemeUnlocked(index) && themes[index].id == trialThemeId;
        }

        public static bool IsUiThemeTrialActive(int index)
        {
            if (string.IsNullOrEmpty(trialUiThemeId)) return false;
            IReadOnlyList<UiThemeDefinition> themes = UiThemes;
            return index >= 0 && index < themes.Count && !IsUiThemeUnlocked(index) && themes[index].id == trialUiThemeId;
        }

        public static MarbleSkinDefinition GetEquippedSkin()
        {
            IReadOnlyList<MarbleSkinDefinition> skins = MarbleSkins;
            if (!string.IsNullOrEmpty(trialSkinId))
            {
                for (int i = 0; i < skins.Count; i++)
                {
                    if (skins[i].id == trialSkinId && !IsSkinUnlocked(i)) return skins[i];
                }
            }
            string id = EquippedSkinId;
            for (int i = 0; i < skins.Count; i++)
            {
                if (skins[i].id == id && IsSkinUnlocked(i)) return skins[i];
            }
            return skins[0];
        }

        public static BoxThemeDefinition GetEquippedTheme()
        {
            IReadOnlyList<BoxThemeDefinition> themes = BoxThemes;
            if (!string.IsNullOrEmpty(trialThemeId))
            {
                for (int i = 0; i < themes.Count; i++)
                {
                    if (themes[i].id == trialThemeId && !IsThemeUnlocked(i)) return themes[i];
                }
            }
            string id = EquippedThemeId;
            for (int i = 0; i < themes.Count; i++)
            {
                if (themes[i].id == id && IsThemeUnlocked(i)) return themes[i];
            }
            return themes[0];
        }

        public static UiThemeDefinition GetEquippedUiTheme()
        {
            IReadOnlyList<UiThemeDefinition> themes = UiThemes;
            if (!string.IsNullOrEmpty(trialUiThemeId))
            {
                for (int i = 0; i < themes.Count; i++)
                {
                    if (themes[i].id == trialUiThemeId && !IsUiThemeUnlocked(i)) return themes[i];
                }
            }
            string id = EquippedUiThemeId;
            for (int i = 0; i < themes.Count; i++)
            {
                if (themes[i].id == id && IsUiThemeUnlocked(i)) return themes[i];
            }
            return themes[0];
        }

        public static bool IsCyberUiActive
        {
            get
            {
                UiThemeDefinition u = GetEquippedUiTheme();
                return !string.IsNullOrEmpty(u.id) && u.id.Contains("cyber");
            }
        }

        public static bool GrantTrialSkinForOneLevel(int index, out string message)
        {
            IReadOnlyList<MarbleSkinDefinition> skins = MarbleSkins;
            if (index < 0 || index >= skins.Count)
            {
                message = "INVALID SKIN";
                return false;
            }
            if (IsSkinUnlocked(index))
            {
                trialSkinId = string.Empty;
                EquippedSkinId = skins[index].id;
                PlayerPrefs.Save();
                OnCosmeticsChanged?.Invoke();
                message = $"{skins[index].displayName} EQUIPPED!";
                return true;
            }

            trialSkinId = skins[index].id;
            OnCosmeticsChanged?.Invoke();
            message = $"{skins[index].displayName} FREE TRIAL ARMED (1 LEVEL)!";
            return true;
        }

        public static bool GrantTrialThemeForOneLevel(int index, out string message)
        {
            IReadOnlyList<BoxThemeDefinition> themes = BoxThemes;
            if (index < 0 || index >= themes.Count)
            {
                message = "INVALID THEME";
                return false;
            }
            if (IsThemeUnlocked(index))
            {
                trialThemeId = string.Empty;
                EquippedThemeId = themes[index].id;
                PlayerPrefs.Save();
                OnCosmeticsChanged?.Invoke();
                message = $"{themes[index].displayName} EQUIPPED!";
                return true;
            }

            trialThemeId = themes[index].id;
            OnCosmeticsChanged?.Invoke();
            message = $"{themes[index].displayName} FREE TRIAL ARMED (1 LEVEL)!";
            return true;
        }

        public static bool GrantTrialUiThemeForOneLevel(int index, out string message)
        {
            IReadOnlyList<UiThemeDefinition> themes = UiThemes;
            if (index < 0 || index >= themes.Count)
            {
                message = "INVALID UI THEME";
                return false;
            }
            if (IsUiThemeUnlocked(index))
            {
                trialUiThemeId = string.Empty;
                EquippedUiThemeId = themes[index].id;
                PlayerPrefs.Save();
                OnCosmeticsChanged?.Invoke();
                message = $"{themes[index].displayName} EQUIPPED!";
                return true;
            }

            trialUiThemeId = themes[index].id;
            OnCosmeticsChanged?.Invoke();
            message = $"{themes[index].displayName} FREE TRIAL ARMED (1 LEVEL)!";
            return true;
        }

        public static bool ConsumeActiveTrialsIfAny()
        {
            if (string.IsNullOrEmpty(trialSkinId)
                && string.IsNullOrEmpty(trialThemeId)
                && string.IsNullOrEmpty(trialUiThemeId)
                && string.IsNullOrEmpty(trialTrailId))
            {
                return false;
            }
            trialSkinId = string.Empty;
            trialThemeId = string.Empty;
            trialUiThemeId = string.Empty;
            trialTrailId = string.Empty;
            OnCosmeticsChanged?.Invoke();
            return true;
        }

        public static bool TryBuyOrEquipUiTheme(int index, out string message)
        {
            IReadOnlyList<UiThemeDefinition> themes = UiThemes;
            if (index < 0 || index >= themes.Count)
            {
                message = "INVALID UI THEME";
                return false;
            }
            UiThemeDefinition theme = themes[index];
            if (IsUiThemeUnlocked(index))
            {
                trialUiThemeId = string.Empty;
                EquippedUiThemeId = theme.id;
                PlayerPrefs.Save();
                OnCosmeticsChanged?.Invoke();
                message = $"{theme.displayName} EQUIPPED!";
                return true;
            }

            if (!GeometryMazeProgress.SpendCoins(theme.price))
            {
                message = $"NEED {theme.price} COINS!";
                return false;
            }

            trialUiThemeId = string.Empty;
            PlayerPrefs.SetInt(PREF_UNLOCK_UI_THEME_PREFIX + theme.id, 1);
            EquippedUiThemeId = theme.id;
            PlayerPrefs.Save();
            OnCosmeticsChanged?.Invoke();
            message = $"{theme.displayName} UNLOCKED!";
            return true;
        }

        public static bool TryBuyOrEquipSkin(int index, out string message)
        {
            IReadOnlyList<MarbleSkinDefinition> skins = MarbleSkins;
            if (index < 0 || index >= skins.Count)
            {
                message = "INVALID SKIN";
                return false;
            }
            MarbleSkinDefinition skin = skins[index];
            if (IsSkinUnlocked(index))
            {
                trialSkinId = string.Empty;
                EquippedSkinId = skin.id;
                PlayerPrefs.Save();
                OnCosmeticsChanged?.Invoke();
                message = $"{skin.displayName} EQUIPPED!";
                return true;
            }

            if (!GeometryMazeProgress.SpendCoins(skin.price))
            {
                message = $"NEED {skin.price} COINS!";
                return false;
            }

            trialSkinId = string.Empty;
            PlayerPrefs.SetInt(PREF_UNLOCK_SKIN_PREFIX + skin.id, 1);
            EquippedSkinId = skin.id;
            PlayerPrefs.Save();
            OnCosmeticsChanged?.Invoke();
            message = $"{skin.displayName} UNLOCKED!";
            return true;
        }

        public static bool TryBuyOrEquipTheme(int index, out string message)
        {
            IReadOnlyList<BoxThemeDefinition> themes = BoxThemes;
            if (index < 0 || index >= themes.Count)
            {
                message = "INVALID THEME";
                return false;
            }
            BoxThemeDefinition theme = themes[index];
            if (IsThemeUnlocked(index))
            {
                trialThemeId = string.Empty;
                EquippedThemeId = theme.id;
                PlayerPrefs.Save();
                OnCosmeticsChanged?.Invoke();
                message = $"{theme.displayName} EQUIPPED!";
                return true;
            }

            if (!GeometryMazeProgress.SpendCoins(theme.price))
            {
                message = $"NEED {theme.price} COINS!";
                return false;
            }

            trialThemeId = string.Empty;
            PlayerPrefs.SetInt(PREF_UNLOCK_THEME_PREFIX + theme.id, 1);
            EquippedThemeId = theme.id;
            PlayerPrefs.Save();
            OnCosmeticsChanged?.Invoke();
            message = $"{theme.displayName} UNLOCKED!";
            return true;
        }

        public static Shader LoadShader(string resourcePath, string shaderName)
        {
            Shader s = Resources.Load<Shader>(resourcePath);
            if (s == null)
            {
                s = Shader.Find(shaderName);
            }
            return s;
        }
    }
}
