using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Designer-editable ScriptableObject catalog for Workshop Marble Skins & Board Themes.
    /// Lives under Assets/GeometryBoxMaze/Resources/GeometryMazeShopCatalog.asset so any
    /// new skins or board themes added in the Inspector appear automatically in the Shop.
    /// </summary>
    [CreateAssetMenu(fileName = "GeometryMazeShopCatalog", menuName = "Geometry Box Maze/Shop Catalog")]
    public class GeometryMazeShopCatalog : ScriptableObject
    {
        [Header("Marble Skins (Add More Entries Here)")]
        public List<MarbleSkinDefinition> marbleSkins = new List<MarbleSkinDefinition>();

        [Header("Geometry Box Board Skins (Add More Entries Here)")]
        public List<BoxThemeDefinition> boxThemes = new List<BoxThemeDefinition>();

        [Header("Level Map & Game UI Themes (Default Blue + Cyber)")]
        public List<UiThemeDefinition> uiThemes = new List<UiThemeDefinition>();

        [Header("Unlockable Marble Trails (Shop Tab)")]
        public List<TrailDefinition> trails = new List<TrailDefinition>();

        [Header("3-Star Milestone Notebook Stickers")]
        public List<StickerBadgeDefinition> milestoneStickers = new List<StickerBadgeDefinition>();

        public void PopulateDefaultsIfEmpty()
        {
            if (marbleSkins == null) marbleSkins = new List<MarbleSkinDefinition>();
            if (boxThemes == null) boxThemes = new List<BoxThemeDefinition>();
            if (uiThemes == null) uiThemes = new List<UiThemeDefinition>();
            if (trails == null) trails = new List<TrailDefinition>();
            if (milestoneStickers == null) milestoneStickers = new List<StickerBadgeDefinition>();

            if (marbleSkins.Count == 0)
            {
                marbleSkins.AddRange(GeometryMazeCosmetics.DefaultMarbleSkins);
            }
            if (boxThemes.Count == 0)
            {
                boxThemes.AddRange(GeometryMazeCosmetics.DefaultBoxThemes);
            }
            if (uiThemes.Count == 0)
            {
                uiThemes.AddRange(GeometryMazeCosmetics.DefaultUiThemes);
            }
            if (trails.Count == 0)
            {
                trails.AddRange(GeometryMazeCosmetics.DefaultTrails);
            }
            if (milestoneStickers.Count == 0)
            {
                milestoneStickers.AddRange(GeometryMazeCosmetics.DefaultMilestoneStickers);
            }
        }

        [ContextMenu("Reset Shop Catalog to Defaults")]
        public void ForceResetToDefaults()
        {
            marbleSkins = new List<MarbleSkinDefinition>(GeometryMazeCosmetics.DefaultMarbleSkins);
            boxThemes = new List<BoxThemeDefinition>(GeometryMazeCosmetics.DefaultBoxThemes);
            uiThemes = new List<UiThemeDefinition>(GeometryMazeCosmetics.DefaultUiThemes);
            trails = new List<TrailDefinition>(GeometryMazeCosmetics.DefaultTrails);
            milestoneStickers = new List<StickerBadgeDefinition>(GeometryMazeCosmetics.DefaultMilestoneStickers);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (marbleSkins != null)
            {
                for (int i = 0; i < marbleSkins.Count; i++)
                {
                    MarbleSkinDefinition s = marbleSkins[i];
                    bool changed = false;
                    if (string.IsNullOrWhiteSpace(s.id))
                    {
                        string raw = string.IsNullOrWhiteSpace(s.displayName) ? $"marble_{i + 1}" : s.displayName;
                        s.id = SanitizeId(raw, $"marble_{i + 1}");
                        changed = true;
                    }
                    if (string.IsNullOrWhiteSpace(s.displayName))
                    {
                        s.displayName = $"MARBLE {i + 1}";
                        changed = true;
                    }
                    if (s.price < 0)
                    {
                        s.price = 0;
                        changed = true;
                    }
                    s.shaderMode = Mathf.Clamp(s.shaderMode, 0, 5);
                    if (s.trailStartColor.a <= 0.001f)
                    {
                        s.trailStartColor = new Color(s.accentColor.r, s.accentColor.g, s.accentColor.b, 0.65f);
                        changed = true;
                    }
                    if (changed) marbleSkins[i] = s;
                }
            }

            if (boxThemes != null)
            {
                for (int i = 0; i < boxThemes.Count; i++)
                {
                    BoxThemeDefinition t = boxThemes[i];
                    bool changed = false;
                    if (string.IsNullOrWhiteSpace(t.id))
                    {
                        string raw = string.IsNullOrWhiteSpace(t.displayName) ? $"board_{i + 1}" : t.displayName;
                        t.id = SanitizeId(raw, $"board_{i + 1}");
                        changed = true;
                    }
                    if (string.IsNullOrWhiteSpace(t.displayName))
                    {
                        t.displayName = $"BOARD THEME {i + 1}";
                        changed = true;
                    }
                    if (t.price < 0)
                    {
                        t.price = 0;
                        changed = true;
                    }
                    if (t.trayTint.a <= 0.001f) { t.trayTint = Color.white; changed = true; }
                    if (t.frameTint.a <= 0.001f) { t.frameTint = Color.white; changed = true; }
                    if (t.wallTint.a <= 0.001f) { t.wallTint = Color.white; changed = true; }
                    if (t.deskTint.a <= 0.001f) { t.deskTint = new Color(0.94f, 0.90f, 0.86f, 1f); changed = true; }
                    if (changed) boxThemes[i] = t;
                }
            }

            if (uiThemes != null)
            {
                for (int i = 0; i < uiThemes.Count; i++)
                {
                    UiThemeDefinition u = uiThemes[i];
                    bool changed = false;
                    if (string.IsNullOrWhiteSpace(u.id))
                    {
                        string raw = string.IsNullOrWhiteSpace(u.displayName) ? $"ui_theme_{i + 1}" : u.displayName;
                        u.id = SanitizeId(raw, $"ui_theme_{i + 1}");
                        changed = true;
                    }
                    if (string.IsNullOrWhiteSpace(u.displayName))
                    {
                        u.displayName = $"UI THEME {i + 1}";
                        changed = true;
                    }
                    if (u.price < 0)
                    {
                        u.price = 0;
                        changed = true;
                    }
                    if (changed) uiThemes[i] = u;
                }
            }

            if (trails != null)
            {
                for (int i = 0; i < trails.Count; i++)
                {
                    TrailDefinition tr = trails[i];
                    bool changed = false;
                    if (string.IsNullOrWhiteSpace(tr.id))
                    {
                        string raw = string.IsNullOrWhiteSpace(tr.displayName) ? $"trail_{i + 1}" : tr.displayName;
                        tr.id = SanitizeId(raw, $"trail_{i + 1}");
                        changed = true;
                    }
                    if (string.IsNullOrWhiteSpace(tr.displayName))
                    {
                        tr.displayName = $"TRAIL {i + 1}";
                        changed = true;
                    }
                    if (tr.price < 0) { tr.price = 0; changed = true; }
                    if (tr.widthMultiplier <= 0.05f) { tr.widthMultiplier = 1f; changed = true; }
                    if (changed) trails[i] = tr;
                }
            }
        }

        private static string SanitizeId(string input, string fallback)
        {
            if (string.IsNullOrWhiteSpace(input)) return fallback;
            System.Text.StringBuilder sb = new System.Text.StringBuilder(input.Length);
            for (int i = 0; i < input.Length; i++)
            {
                char c = char.ToLowerInvariant(input[i]);
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
                else if (sb.Length > 0 && sb[sb.Length - 1] != '_') sb.Append('_');
            }
            string res = sb.ToString().Trim('_');
            return string.IsNullOrEmpty(res) ? fallback : res;
        }
#endif
    }
}
