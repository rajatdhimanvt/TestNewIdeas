using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Manages the Game Over panel with its own Inspector references.
    /// </summary>
    public class GeometryMazeGameOverPanel : MonoBehaviour
    {
        [Header("Card & Typography")]
        [SerializeField] private RectTransform gameOverWindow;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text hintText;

        [Header("Revive & Action Buttons")]
        [SerializeField] private Button reviveShieldButton;
        [SerializeField] private TMP_Text reviveShieldLabel;
        [SerializeField] private Button reviveAdButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private TMP_Text menuLabel;

        public void CacheMissingRefsFromHierarchy()
        {
            if (gameOverWindow == null) gameOverWindow = transform.Find("GameOverWindow") as RectTransform;
            if (gameOverWindow == null) return;

            if (titleText == null) titleText = gameOverWindow.Find("GameOverTitleText")?.GetComponent<TMP_Text>();
            if (hintText == null) hintText = gameOverWindow.Find("GameOverHintText")?.GetComponent<TMP_Text>();
            if (reviveShieldButton == null) reviveShieldButton = gameOverWindow.Find("ReviveShieldBtn")?.GetComponent<Button>();
            if (reviveShieldLabel == null && reviveShieldButton != null) reviveShieldLabel = reviveShieldButton.GetComponentInChildren<TMP_Text>(true);
            if (reviveAdButton == null) reviveAdButton = gameOverWindow.Find("ReviveAdBtn")?.GetComponent<Button>();
            if (retryButton == null) retryButton = gameOverWindow.Find("RetryButton")?.GetComponent<Button>();
            if (menuButton == null) menuButton = gameOverWindow.Find("MenuButton")?.GetComponent<Button>();
            if (menuLabel == null && menuButton != null) menuLabel = menuButton.GetComponentInChildren<TMP_Text>(true);
        }

        public void RestyleAndBind(
            TMP_FontAsset font,
            Sprite pillSprite,
            Action onReviveShield,
            Action onReviveAd,
            Action onRetry,
            Action onOpenMap,
            bool preserveExistingLayout = false)
        {
            CacheMissingRefsFromHierarchy();
            GeometryMazeUIKit.EnsureSubCanvas(gameObject, needsRaycaster: true);
            if (gameOverWindow == null) return;

            bool applyStyling = (!Application.isPlaying && !preserveExistingLayout) || reviveShieldButton == null || reviveAdButton == null;
            if (applyStyling)
            {
                gameOverWindow.sizeDelta = new Vector2(890f, 920f);
                Image bg = gameOverWindow.GetComponent<Image>();
                if (bg != null) bg.color = GeometryMazeUIKit.PaperIvory;

                if (titleText != null)
                {
                    GeometryMazeUIKit.SetAnchorPos(titleText.transform, new Vector2(0f, 310f), new Vector2(800f, 92f));
                    titleText.color = GeometryMazeUIKit.CoralSpin;
                    titleText.fontSize = 52f;
                }
                if (hintText != null)
                {
                    GeometryMazeUIKit.SetAnchorPos(hintText.transform, new Vector2(0f, 200f), new Vector2(780f, 76f));
                    hintText.color = GeometryMazeUIKit.InkMuted;
                    hintText.fontSize = 29f;
                }

                if (reviveShieldButton == null)
                {
                    reviveShieldButton = GeometryMazeUIKit.CreateButton(gameOverWindow, "ReviveShieldBtn", "PIT-HOLE SHIELD REVIVE (1)", new Vector2(0f, 52f), new Vector2(640f, 102f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 28f, font, out reviveShieldLabel);
                }
                else
                {
                    GeometryMazeUIKit.SetAnchorPos(reviveShieldButton.transform, new Vector2(0f, 52f), new Vector2(640f, 102f));
                    if (reviveShieldLabel != null)
                    {
                        reviveShieldLabel.fontSize = 28f;
                        reviveShieldLabel.rectTransform.sizeDelta = new Vector2(596f, 84f);
                    }
                }

                if (reviveAdButton == null)
                {
                    reviveAdButton = GeometryMazeUIKit.CreateButton(gameOverWindow, "ReviveAdBtn", "WATCH AD  •  CONTINUE", new Vector2(0f, -72f), new Vector2(600f, 102f), pillSprite, GeometryMazeUIKit.EmeraldPlay, Color.white, 29f, font, out _);
                }
                else
                {
                    GeometryMazeUIKit.SetAnchorPos(reviveAdButton.transform, new Vector2(0f, -72f), new Vector2(600f, 102f));
                    TMP_Text adLbl = reviveAdButton.GetComponentInChildren<TMP_Text>(true);
                    if (adLbl != null)
                    {
                        adLbl.fontSize = 29f;
                        adLbl.rectTransform.sizeDelta = new Vector2(560f, 84f);
                    }
                }

                if (retryButton != null)
                {
                    GeometryMazeUIKit.SetAnchorPos(retryButton.transform, new Vector2(-152f, -224f), new Vector2(284f, 96f));
                    TMP_Text rtLbl = retryButton.GetComponentInChildren<TMP_Text>(true);
                    if (rtLbl != null) rtLbl.fontSize = 31f;
                }
                if (menuButton != null)
                {
                    GeometryMazeUIKit.SetAnchorPos(menuButton.transform, new Vector2(152f, -224f), new Vector2(284f, 96f));
                    if (menuLabel != null)
                    {
                        menuLabel.text = "LEVELS";
                        menuLabel.fontSize = 31f;
                    }
                }
            }

            BindButton(reviveShieldButton, onReviveShield);
            BindButton(reviveAdButton, onReviveAd);
            BindButton(retryButton, onRetry);
            BindButton(menuButton, onOpenMap);
        }

        public void Show(string title, string hint)
        {
            if (titleText != null) titleText.text = title;
            if (hintText != null) hintText.text = hint;
        }

        public void RefreshReviveButtonsAndPopOpen()
        {
            int shields = GeometryMazeProgress.Shields;
            bool hasShield = shields > 0;
            if (reviveShieldButton != null)
            {
                reviveShieldButton.gameObject.SetActive(hasShield);
                if (reviveShieldLabel != null) reviveShieldLabel.text = $"PIT-HOLE SHIELD REVIVE ({shields})";
            }
            if (reviveAdButton != null)
            {
                reviveAdButton.gameObject.SetActive(true);
                GeometryMazeUIKit.SetAnchorPos(reviveAdButton.transform, new Vector2(0f, hasShield ? -72f : -12f));
            }
            GeometryMazeUIKit.PopOpenCard(gameOverWindow);
        }

        public void ApplyResponsiveLayout()
        {
            if (gameOverWindow != null && gameObject.activeSelf)
            {
                GeometryMazeUIKit.FitCardToViewport(gameOverWindow, new Vector2(890f, 920f));
            }
        }

        private static void BindButton(Button btn, Action callback)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            if (callback != null) btn.onClick.AddListener(() => callback());
        }
    }
}
