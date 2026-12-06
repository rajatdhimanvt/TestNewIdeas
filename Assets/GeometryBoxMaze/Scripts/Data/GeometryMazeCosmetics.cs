using System;
using UnityEngine;

namespace GeometryBoxMaze
{
    public enum GeometryMazeTiltControlMode
    {
        Gyro3DFull = 0,
        HandHeld45 = 1,
        TabletopFlat = 2
    }

    public struct MarbleSkinDefinition
    {
        public string id;
        public string displayName;
        public int price;
        public int shaderMode;
        public Color baseColor;
        public Color accentColor;
        public Color trailStartColor;
        public Color trailEndColor;
    }

    public struct BoxThemeDefinition
    {
        public string id;
        public string displayName;
        public int price;
        public Color trayTint;
        public Color frameTint;
        public Color wallTint;
        public Color deskTint;
    }

    /// <summary>
    /// Persistent Marble Skins, Geometry Box Themes, and Tilt Steering Mode catalog.
    /// </summary>
    public static class GeometryMazeCosmetics
    {
        private const string PREF_EQUIPPED_SKIN = "GeometryMaze_EquippedSkin";
        private const string PREF_EQUIPPED_THEME = "GeometryMaze_EquippedTheme";
        private const string PREF_UNLOCK_SKIN_PREFIX = "GeometryMaze_SkinUnlocked_";
        private const string PREF_UNLOCK_THEME_PREFIX = "GeometryMaze_ThemeUnlocked_";
        private const string PREF_TILT_MODE = "GeometryMaze_TiltControlMode";

        public static event Action OnCosmeticsChanged;

        public static readonly MarbleSkinDefinition[] MarbleSkins =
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

        public static readonly BoxThemeDefinition[] BoxThemes =
        {
            new BoxThemeDefinition
            {
                id = "classic_camlin",
                displayName = "CLASSIC GEOMETRY",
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
                price = 600,
                trayTint = new Color(1.0f, 0.90f, 0.94f, 1f),
                frameTint = new Color(0.86f, 0.28f, 0.46f, 1f),
                wallTint = new Color(1.0f, 0.97f, 0.98f, 1f),
                deskTint = new Color(0.96f, 0.92f, 0.94f, 1f)
            }
        };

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

        public static bool IsSkinUnlocked(int index)
        {
            if (index <= 0 || index >= MarbleSkins.Length) return index == 0;
            if (MarbleSkins[index].price <= 0) return true;
            return PlayerPrefs.GetInt(PREF_UNLOCK_SKIN_PREFIX + MarbleSkins[index].id, 0) == 1;
        }

        public static bool IsThemeUnlocked(int index)
        {
            if (index <= 0 || index >= BoxThemes.Length) return index == 0;
            if (BoxThemes[index].price <= 0) return true;
            return PlayerPrefs.GetInt(PREF_UNLOCK_THEME_PREFIX + BoxThemes[index].id, 0) == 1;
        }

        public static MarbleSkinDefinition GetEquippedSkin()
        {
            string id = EquippedSkinId;
            for (int i = 0; i < MarbleSkins.Length; i++)
            {
                if (MarbleSkins[i].id == id && IsSkinUnlocked(i)) return MarbleSkins[i];
            }
            return MarbleSkins[0];
        }

        public static BoxThemeDefinition GetEquippedTheme()
        {
            string id = EquippedThemeId;
            for (int i = 0; i < BoxThemes.Length; i++)
            {
                if (BoxThemes[i].id == id && IsThemeUnlocked(i)) return BoxThemes[i];
            }
            return BoxThemes[0];
        }

        public static bool TryBuyOrEquipSkin(int index, out string message)
        {
            if (index < 0 || index >= MarbleSkins.Length)
            {
                message = "INVALID SKIN";
                return false;
            }
            MarbleSkinDefinition skin = MarbleSkins[index];
            if (IsSkinUnlocked(index))
            {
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

            PlayerPrefs.SetInt(PREF_UNLOCK_SKIN_PREFIX + skin.id, 1);
            EquippedSkinId = skin.id;
            PlayerPrefs.Save();
            OnCosmeticsChanged?.Invoke();
            message = $"{skin.displayName} UNLOCKED!";
            return true;
        }

        public static bool TryBuyOrEquipTheme(int index, out string message)
        {
            if (index < 0 || index >= BoxThemes.Length)
            {
                message = "INVALID THEME";
                return false;
            }
            BoxThemeDefinition theme = BoxThemes[index];
            if (IsThemeUnlocked(index))
            {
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
