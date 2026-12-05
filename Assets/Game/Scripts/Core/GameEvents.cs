using System;
using UnityEngine;

public enum GravityShiftDirection
{
    Normal = 0,
    Left = 1,
    Right = 2,
    Up = 3,
    Down = 4
}

/// <summary>
/// Global type-safe event channels for decoupled game communication.
/// Systems, Managers, UI, and Gameplay subscribe to events without direct coupling.
/// </summary>
public static class GameEvents
{
    // Game Lifecycle Events
    public static Action<GameState, GameState> OnGameStateChanged;
    public static Action<bool> OnGamePaused;

    // Progression / Gameplay Events
    public static Action<int> OnScoreAdded; // delta points awarded on merge
    public static Action<int> OnScoreChanged; // total cumulative session score
    public static Action<int, Vector3> OnScoreAddedAtPosition; // (scorePoints, worldPosition)
    public static Action<int> OnHighScoreChanged;
    public static Action OnBallDropped;
    public static Action OnNextBallUpdated;
    public static Action<int> OnRemainingDropsChanged; // remaining drops count
    public static Action<int> OnBonusDropsEarned; // extra drops awarded from special blocks
    public static Action<int> OnLevelStarted;
    public static Action<int, bool> OnLevelCompleted; // levelIndex, isSuccess

    // Merge & Block Destruction Events
    public static Action<Vector3, float, int> OnBallsMerged; // (midpoint, mergedBallRadius, mergedTier)
    public static Action<BallDataSO> OnBallCrafted; // fired when merging produces a next-tier ball
    public static Action<int, Vector3> OnComboAchieved; // (comboCount, worldPosition)
    public static Action<int, int> OnBlocksRemainingChanged; // (remainingTargets, totalTargets)
    public static Action<DestructibleBlock> OnBlockDestroyed;

    // Recipe, Boss, Danger, Daily & Mission Events
    public static Action OnRecipeProgressChanged;
    public static Action<string, int, int, int> OnBossUpdated; // (bossName, currentHP, maxHP, dropsUntilFreeze)
    public static Action<bool, float, float> OnOverflowWarningUpdated; // (isActive, remainingSec, totalSec)
    public static Action<string> OnMissionCompleted; // (missionTitle)
    public static Action OnMissionsChanged;
    public static Action<int, bool> OnDailyChallengeCompleted; // (score, isNewBest)

    // Power-Ups & Container Environment Events
    public static Action<bool> OnHammerModeChanged;
    public static Action OnPowerUpsStateChanged;
    public static Action<GravityShiftDirection, float, float> OnGravityShiftUpdated; // (direction, remainingSec, totalSec)
    public static Action<int> OnWindZonesCountChanged; // active wind fan count in current level

    // Cosmic Fever, Cat Paw Assist & Container Neon FX Events
    public static Action<float, bool, float, float> OnFeverStateUpdated; // (progress01, isFeverActive, remainingSec, totalSec)
    public static Action<Vector3, string> OnCatPawAssistTriggered; // (worldPos, label)
    public static Action<Vector3, int, Color> OnContainerAuroraPulse; // (worldPos, comboCount, tint)

    // Audio Events
    public static Action<string> OnPlaySFX;
    public static Action<string, float> OnPlaySFXPitched;
    public static Action<string> OnPlayMusic;

    // UI Events
    public static Action<string> OnShowToast;

    /// <summary>
    /// Resets all subscriptions. Useful on complete game resets or scene teardowns if needed.
    /// </summary>
    public static void ClearAllSubscriptions()
    {
        OnGameStateChanged = null;
        OnGamePaused = null;
        OnScoreAdded = null;
        OnScoreChanged = null;
        OnScoreAddedAtPosition = null;
        OnHighScoreChanged = null;
        OnBallDropped = null;
        OnNextBallUpdated = null;
        OnRemainingDropsChanged = null;
        OnBonusDropsEarned = null;
        OnLevelStarted = null;
        OnLevelCompleted = null;
        OnBallsMerged = null;
        OnBallCrafted = null;
        OnComboAchieved = null;
        OnBlocksRemainingChanged = null;
        OnBlockDestroyed = null;
        OnRecipeProgressChanged = null;
        OnBossUpdated = null;
        OnOverflowWarningUpdated = null;
        OnMissionCompleted = null;
        OnMissionsChanged = null;
        OnDailyChallengeCompleted = null;
        OnHammerModeChanged = null;
        OnPowerUpsStateChanged = null;
        OnGravityShiftUpdated = null;
        OnWindZonesCountChanged = null;
        OnFeverStateUpdated = null;
        OnCatPawAssistTriggered = null;
        OnContainerAuroraPulse = null;
        OnPlaySFX = null;
        OnPlaySFXPitched = null;
        OnPlayMusic = null;
        OnShowToast = null;
    }
}
