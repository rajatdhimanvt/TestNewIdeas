using System;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Self-contained 44.1 kHz polyphonic procedural SFX & ambient music synthesizer
    /// for Geometry Box Tilt Maze. Zero external audio assets are required, while optional
    /// Inspector AudioClip overrides allow designers to swap any sound or music loop cleanly.
    /// </summary>
    public class GeometryMazeAudio : MonoBehaviour
    {
        private const string PREF_MUTED = "GeometryMaze_AudioMuted";
        private const string PREF_MUSIC_MUTED = "GeometryMaze_MusicMuted";
        private const int SAMPLE_RATE = 44100;
        private const int SFX_POOL_SIZE = 6;
        private const float TWO_PI = Mathf.PI * 2f;

        private static GeometryMazeAudio instance;

        [Header("Volume Mixing")]
        [SerializeField, Range(0f, 1f)] private float sfxMasterVolume = 0.90f;
        [SerializeField, Range(0f, 1f)] private float musicBaseVolume = 0.25f;

        [Header("Optional Custom SFX Overrides (Procedural if Empty)")]
        [SerializeField] private AudioClip customWallTapClip;
        [SerializeField] private AudioClip customHoleFallClip;
        [SerializeField] private AudioClip customGoalWinClip;
        [SerializeField] private AudioClip customVictoryFanfareClip;
        [SerializeField] private AudioClip customStarChimeClip;
        [SerializeField] private AudioClip customClickClip;
        [SerializeField] private AudioClip customBackClickClip;
        [SerializeField] private AudioClip customTabSwitchClip;
        [SerializeField] private AudioClip customErrorBuzzClip;
        [SerializeField] private AudioClip customCalibrateClip;
        [SerializeField] private AudioClip customPinClip;
        [SerializeField] private AudioClip customSwitchClip;
        [SerializeField] private AudioClip customBounceClip;
        [SerializeField] private AudioClip customSpeedBoostClip;
        [SerializeField] private AudioClip customPendulumClangClip;
        [SerializeField] private AudioClip customChalkBreakClip;
        [SerializeField] private AudioClip customPortalWarpClip;
        [SerializeField] private AudioClip customHopClip;
        [SerializeField] private AudioClip customBrakeClip;
        [SerializeField] private AudioClip customSlingshotClip;
        [SerializeField] private AudioClip customCloseCallClip;
        [SerializeField] private AudioClip customHoleDangerTickClip;
        [SerializeField] private AudioClip customShopPurchaseClip;
        [SerializeField] private AudioClip customBoosterActivateClip;
        [SerializeField] private AudioClip customReviveShieldClip;
        [SerializeField] private AudioClip customWheelTickClip;
        [SerializeField] private AudioClip customGoalSuctionClip;
        [SerializeField] private AudioClip customOneWayPassClip;
        [SerializeField] private AudioClip customOneWayBlockClip;
        [SerializeField] private AudioClip customTimerTickClip;
        [SerializeField] private AudioClip customGameOverClip;
        [SerializeField] private AudioClip customGiftOpenClip;
        [SerializeField] private AudioClip customRollingLoopClip;

        [Header("Optional Custom Music Loop Override")]
        [SerializeField] private AudioClip customAmbientMusicClip;

        private AudioSource[] sfxChannels;
        private int sfxNextChannel;
        private AudioSource rollLoopSource;
        private AudioSource musicSource;

        private AudioClip wallTapClip;
        private AudioClip holeFallClip;
        private AudioClip goalWinClip;
        private AudioClip victoryFanfareClip;
        private AudioClip starChimeClip;
        private AudioClip clickClip;
        private AudioClip backClickClip;
        private AudioClip tabSwitchClip;
        private AudioClip errorBuzzClip;
        private AudioClip calibrateClip;
        private AudioClip pinClip;
        private AudioClip switchClip;
        private AudioClip bounceClip;
        private AudioClip speedBoostClip;
        private AudioClip pendulumClangClip;
        private AudioClip rollingLoopClip;
        private AudioClip chalkBreakClip;
        private AudioClip portalWarpClip;
        private AudioClip hopClip;
        private AudioClip brakeClip;
        private AudioClip slingshotClip;
        private AudioClip closeCallClip;
        private AudioClip holeDangerTickClip;
        private AudioClip shopPurchaseClip;
        private AudioClip boosterActivateClip;
        private AudioClip reviveShieldClip;
        private AudioClip wheelTickClip;
        private AudioClip goalSuctionClip;
        private AudioClip oneWayPassClip;
        private AudioClip oneWayBlockClip;
        private AudioClip timerTickClip;
        private AudioClip gameOverClip;
        private AudioClip giftOpenClip;
        private AudioClip ambientMusicClip;

        private float musicTargetScale = 0.85f;
        private float lastGoalSuctionTime = -10f;
        private float lastWallTapTime = -10f;

        private static readonly float[] PinPentatonicPitch = { 1.0f, 1.122f, 1.260f, 1.498f, 1.682f, 2.0f };
        private static readonly float[] StarTriadPitch = { 1.0f, 1.2599f, 1.4983f };

        public static bool IsMuted
        {
            get => PlayerPrefs.GetInt(PREF_MUTED, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(PREF_MUTED, value ? 1 : 0);
                if (value) StopRollingLoop();
            }
        }

        public static bool IsMusicMuted
        {
            get => PlayerPrefs.GetInt(PREF_MUSIC_MUTED, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(PREF_MUSIC_MUTED, value ? 1 : 0);
                if (value && instance != null && instance.musicSource != null)
                {
                    instance.musicSource.volume = 0f;
                }
            }
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            InitializePoolsAndClips();
        }

        private void OnDisable()
        {
            StopRollingLoop();
        }

        private void OnDestroy()
        {
            StopRollingLoop();
            if (instance == this) instance = null;
        }

        private void Update()
        {
            UpdateAmbientMusicVolume();
        }

        private void InitializePoolsAndClips()
        {
            sfxChannels = new AudioSource[SFX_POOL_SIZE];
            AudioSource existingPrimary = GetComponent<AudioSource>();
            for (int i = 0; i < SFX_POOL_SIZE; i++)
            {
                AudioSource ch = (i == 0 && existingPrimary != null) ? existingPrimary : gameObject.AddComponent<AudioSource>();
                ch.playOnAwake = false;
                ch.loop = false;
                ch.spatialBlend = 0f;
                sfxChannels[i] = ch;
            }

            rollLoopSource = gameObject.AddComponent<AudioSource>();
            rollLoopSource.playOnAwake = false;
            rollLoopSource.loop = true;
            rollLoopSource.spatialBlend = 0f;
            rollLoopSource.volume = 0f;

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            musicSource.volume = 0f;
            musicSource.ignoreListenerPause = true;

            wallTapClip = customWallTapClip != null ? customWallTapClip : BuildWallTapClip("GbmWallTap");
            holeFallClip = customHoleFallClip != null ? customHoleFallClip : BuildHoleFallClip("GbmHoleFall");
            goalWinClip = customGoalWinClip != null ? customGoalWinClip : BuildArpeggioClip("GbmGoalWin", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.075f, 0.36f);
            victoryFanfareClip = customVictoryFanfareClip != null ? customVictoryFanfareClip : BuildVictoryFanfareClip("GbmVictoryFanfare");
            starChimeClip = customStarChimeClip != null ? customStarChimeClip : BuildBellHitClip("GbmStarChime", 523.25f, 0.42f, 0.36f);

            clickClip = customClickClip != null ? customClickClip : BuildWoodClickClip("GbmClick", 880f, 440f, 0.042f, 0.28f);
            backClickClip = customBackClickClip != null ? customBackClickClip : BuildWoodClickClip("GbmBackClick", 540f, 290f, 0.048f, 0.24f);
            tabSwitchClip = customTabSwitchClip != null ? customTabSwitchClip : BuildTabSwitchClip("GbmTabSwitch");
            errorBuzzClip = customErrorBuzzClip != null ? customErrorBuzzClip : BuildErrorDoubleTapClip("GbmErrorBuzz");

            calibrateClip = customCalibrateClip != null ? customCalibrateClip : BuildArpeggioClip("GbmCalibrate", new[] { 587.33f, 880.0f }, 0.065f, 0.30f);
            pinClip = customPinClip != null ? customPinClip : BuildBellChordClip("GbmPin", 987.77f, 1318.51f, 0.19f, 0.34f);
            switchClip = customSwitchClip != null ? customSwitchClip : BuildArpeggioClip("GbmSwitch", new[] { 440f, 554.37f, 659.25f, 880f }, 0.052f, 0.30f);
            bounceClip = customBounceClip != null ? customBounceClip : BuildElasticBoingClip("GbmBounce", 0.18f, 175f, 470f, 0.36f);
            speedBoostClip = customSpeedBoostClip != null ? customSpeedBoostClip : BuildSpeedBoostClip("GbmSpeedBoost");
            pendulumClangClip = customPendulumClangClip != null ? customPendulumClangClip : BuildMetallicClangClip("GbmPendulumClang");
            chalkBreakClip = customChalkBreakClip != null ? customChalkBreakClip : BuildChalkBreakClip("GbmChalkBreak");
            portalWarpClip = customPortalWarpClip != null ? customPortalWarpClip : BuildArpeggioClip("GbmPortalWarp", new[] { 440f, 659.25f, 987.77f, 1318.51f, 1760f }, 0.040f, 0.28f);
            hopClip = customHopClip != null ? customHopClip : BuildCurvedGlideClip("GbmHop", 0.135f, 230f, 690f, 0.34f);
            brakeClip = customBrakeClip != null ? customBrakeClip : BuildBrakeGripClip("GbmBrake");
            slingshotClip = customSlingshotClip != null ? customSlingshotClip : BuildElasticBoingClip("GbmSlingshot", 0.20f, 160f, 560f, 0.38f);
            closeCallClip = customCloseCallClip != null ? customCloseCallClip : BuildArpeggioClip("GbmCloseCall", new[] { 783.99f, 1046.50f, 1318.51f }, 0.045f, 0.30f);
            holeDangerTickClip = customHoleDangerTickClip != null ? customHoleDangerTickClip : BuildWoodClickClip("GbmDangerTick", 240f, 165f, 0.045f, 0.20f);

            shopPurchaseClip = customShopPurchaseClip != null ? customShopPurchaseClip : BuildArpeggioClip("GbmShopPurchase", new[] { 659.25f, 830.61f, 987.77f, 1318.51f }, 0.052f, 0.34f);
            boosterActivateClip = customBoosterActivateClip != null ? customBoosterActivateClip : BuildArpeggioClip("GbmBoosterActivate", new[] { 523.25f, 783.99f, 1046.50f, 1567.98f }, 0.048f, 0.32f);
            reviveShieldClip = customReviveShieldClip != null ? customReviveShieldClip : BuildShieldChargeClip("GbmReviveShield");
            wheelTickClip = customWheelTickClip != null ? customWheelTickClip : BuildWoodClickClip("GbmWheelTick", 1520f, 680f, 0.022f, 0.32f);
            goalSuctionClip = customGoalSuctionClip != null ? customGoalSuctionClip : BuildCurvedGlideClip("GbmGoalSuction", 0.24f, 260f, 440f, 0.18f);
            oneWayPassClip = customOneWayPassClip != null ? customOneWayPassClip : BuildWoodClickClip("GbmOneWayPass", 980f, 1340f, 0.045f, 0.24f);
            oneWayBlockClip = customOneWayBlockClip != null ? customOneWayBlockClip : BuildWoodClickClip("GbmOneWayBlock", 270f, 175f, 0.068f, 0.28f);
            timerTickClip = customTimerTickClip != null ? customTimerTickClip : BuildWoodClickClip("GbmTimerTick", 1620f, 920f, 0.036f, 0.28f);
            gameOverClip = customGameOverClip != null ? customGameOverClip : BuildArpeggioClip("GbmGameOver", new[] { 392.00f, 329.63f, 261.63f }, 0.125f, 0.34f);
            giftOpenClip = customGiftOpenClip != null ? customGiftOpenClip : BuildArpeggioClip("GbmGiftOpen", new[] { 523.25f, 659.25f, 783.99f, 987.77f, 1046.50f, 1318.51f }, 0.055f, 0.34f);

            rollingLoopClip = customRollingLoopClip != null ? customRollingLoopClip : BuildRollingLoopClip("GbmRollLoop", 1.5f);
            rollLoopSource.clip = rollingLoopClip;

            ambientMusicClip = customAmbientMusicClip != null ? customAmbientMusicClip : BuildAmbientLoFiLoop("GbmAmbientLoFiMusic");
            musicSource.clip = ambientMusicClip;
            if (!IsMuted && !IsMusicMuted && musicBaseVolume > 0.001f)
            {
                musicSource.volume = musicBaseVolume * musicTargetScale;
                musicSource.Play();
            }
        }

        private static bool EnsureReady()
        {
            if (instance != null) return true;
            if (!Application.isPlaying) return false;
            instance = FindAnyObjectByType<GeometryMazeAudio>();
            return instance != null;
        }

        private void PlayPooledOneShot(AudioClip clip, float volume, float pitch = 1f, float pan = 0f)
        {
            if (clip == null || IsMuted || sfxChannels == null || sfxChannels.Length == 0) return;

            AudioSource chosen = null;
            for (int i = 0; i < sfxChannels.Length; i++)
            {
                int idx = (sfxNextChannel + i) % sfxChannels.Length;
                if (sfxChannels[idx] != null && !sfxChannels[idx].isPlaying)
                {
                    chosen = sfxChannels[idx];
                    sfxNextChannel = (idx + 1) % sfxChannels.Length;
                    break;
                }
            }

            if (chosen == null)
            {
                chosen = sfxChannels[sfxNextChannel];
                sfxNextChannel = (sfxNextChannel + 1) % sfxChannels.Length;
            }

            if (chosen == null) return;
            chosen.pitch = Mathf.Clamp(pitch, 0.5f, 2.2f);
            chosen.panStereo = Mathf.Clamp(pan, -0.6f, 0.6f);
            chosen.PlayOneShot(clip, Mathf.Clamp01(volume * sfxMasterVolume));
        }

        private void UpdateAmbientMusicVolume()
        {
            if (musicSource == null || musicSource.clip == null) return;

            bool shouldPlay = !IsMuted && !IsMusicMuted && musicBaseVolume > 0.001f;
            float target = shouldPlay ? Mathf.Clamp01(musicBaseVolume * musicTargetScale) : 0f;

            if (shouldPlay && !musicSource.isPlaying)
            {
                musicSource.Play();
            }

            musicSource.volume = Mathf.MoveTowards(musicSource.volume, target, Time.unscaledDeltaTime * 1.4f);

            if (!shouldPlay && musicSource.volume <= 0.002f && musicSource.isPlaying)
            {
                musicSource.Pause();
            }
        }

        /// <summary>
        /// Adjusts background music mix smoothly across map browsing, active gameplay, and modal states.
        /// </summary>
        public static void SetMusicState(bool inGameplay, bool isPausedOrModal)
        {
            if (!EnsureReady()) return;
            if (isPausedOrModal)
            {
                instance.musicTargetScale = 0.28f;
            }
            else if (inGameplay)
            {
                instance.musicTargetScale = 0.68f;
            }
            else
            {
                instance.musicTargetScale = 0.88f;
            }
        }

        /// <summary>
        /// Updates continuous marble-on-plastic rolling audio from normalized ball speed [0..1].
        /// Smoothly fades out when slow, paused, muted, or inactive.
        /// </summary>
        public static void UpdateRollingLoop(float normalizedSpeed)
        {
            if (!EnsureReady() || instance.rollLoopSource == null || instance.rollingLoopClip == null) return;

            if (IsMuted || Time.timeScale <= 0.01f || normalizedSpeed < 0.06f)
            {
                instance.rollLoopSource.volume = Mathf.MoveTowards(instance.rollLoopSource.volume, 0f, Time.unscaledDeltaTime * 3.6f);
                if (instance.rollLoopSource.volume <= 0.002f && instance.rollLoopSource.isPlaying)
                {
                    instance.rollLoopSource.Pause();
                }
                return;
            }

            if (!instance.rollLoopSource.isPlaying)
            {
                instance.rollLoopSource.Play();
            }

            float clamped = Mathf.Clamp01(normalizedSpeed);
            float targetVol = Mathf.Lerp(0.02f, 0.24f, clamped * clamped) * instance.sfxMasterVolume;
            float targetPitch = Mathf.Lerp(0.76f, 1.44f, clamped);
            instance.rollLoopSource.volume = Mathf.MoveTowards(instance.rollLoopSource.volume, targetVol, Time.unscaledDeltaTime * 4.8f);
            instance.rollLoopSource.pitch = Mathf.Lerp(instance.rollLoopSource.pitch, targetPitch, Time.unscaledDeltaTime * 11f);
        }

        public static void StopRollingLoop()
        {
            if (instance == null || instance.rollLoopSource == null) return;
            instance.rollLoopSource.volume = 0f;
            if (instance.rollLoopSource.isPlaying)
            {
                instance.rollLoopSource.Pause();
            }
        }

        public static void PlayWallTap(float normalizedImpact)
        {
            if (!EnsureReady() || IsMuted) return;
            if (Time.unscaledTime - instance.lastWallTapTime < 0.028f) return;
            instance.lastWallTapTime = Time.unscaledTime;
            float n = Mathf.Clamp01(normalizedImpact);
            instance.PlayPooledOneShot(
                instance.wallTapClip,
                Mathf.Lerp(0.16f, 0.78f, n),
                Mathf.Lerp(0.88f, 1.24f, n) + UnityEngine.Random.Range(-0.03f, 0.03f));
        }

        public static void PlayHoleFall()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.holeFallClip, 0.85f);
        }

        public static void PlayGoalWin()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.goalWinClip, 0.88f);
        }

        public static void PlayVictoryFanfare(int stars = 3)
        {
            if (!EnsureReady() || IsMuted) return;
            float pitch = stars >= 3 ? 1.0f : (stars == 2 ? 0.9439f : 0.8909f);
            instance.PlayPooledOneShot(instance.victoryFanfareClip, 0.92f, pitch);
        }

        public static void PlayStarAward(int starIndex)
        {
            if (!EnsureReady() || IsMuted) return;
            int idx = Mathf.Clamp(starIndex, 0, StarTriadPitch.Length - 1);
            instance.PlayPooledOneShot(instance.starChimeClip, 0.80f, StarTriadPitch[idx]);
        }

        public static void PlayClick()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.clickClip, 0.60f, UnityEngine.Random.Range(0.97f, 1.03f));
        }

        public static void PlayBackClick()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.backClickClip, 0.58f);
        }

        public static void PlayTabSwitch()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.tabSwitchClip, 0.62f);
        }

        public static void PlayErrorBuzz()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.errorBuzzClip, 0.68f);
        }

        public static void PlayCalibrate()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.calibrateClip, 0.74f);
        }

        public static void PlayPinPickup(int comboIndex = 0)
        {
            if (!EnsureReady() || IsMuted) return;
            int idx = Mathf.Clamp(comboIndex, 0, PinPentatonicPitch.Length - 1);
            instance.PlayPooledOneShot(instance.pinClip, 0.80f, PinPentatonicPitch[idx]);
        }

        public static void PlaySwitchOpen()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.switchClip, 0.80f);
        }

        public static void PlayEraserBounce()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.bounceClip, 0.84f, UnityEngine.Random.Range(0.96f, 1.05f));
        }

        public static void PlaySpeedBoost()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.speedBoostClip, 0.66f);
        }

        public static void PlayPendulumClang()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.pendulumClangClip, 0.74f, UnityEngine.Random.Range(0.95f, 1.07f));
        }

        public static void PlayChalkBreak()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.chalkBreakClip, 0.84f, UnityEngine.Random.Range(0.93f, 1.09f));
        }

        public static void PlayPortalWarp()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.portalWarpClip, 0.74f);
        }

        public static void PlayHop()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.hopClip, 0.74f);
        }

        public static void PlayBrakeEngage()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.brakeClip, 0.60f);
        }

        public static void PlaySlingshotTwang()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.slingshotClip, 0.78f, UnityEngine.Random.Range(0.95f, 1.06f));
        }

        public static void PlayCloseCall()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.closeCallClip, 0.74f);
        }

        public static void PlayHoleDangerTick()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.holeDangerTickClip, 0.50f);
        }

        public static void PlayShopPurchase()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.shopPurchaseClip, 0.82f);
        }

        public static void PlayBoosterActivate()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.boosterActivateClip, 0.82f);
        }

        public static void PlayReviveShield()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.reviveShieldClip, 0.86f);
        }

        public static void PlayWheelTick(float speedNorm = 1f)
        {
            if (!EnsureReady() || IsMuted) return;
            float pitch = Mathf.Lerp(0.86f, 1.20f, Mathf.Clamp01(speedNorm));
            instance.PlayPooledOneShot(instance.wheelTickClip, 0.56f, pitch);
        }

        public static void PlayGoalSuction()
        {
            if (!EnsureReady() || IsMuted) return;
            if (Time.unscaledTime - instance.lastGoalSuctionTime < 0.48f) return;
            instance.lastGoalSuctionTime = Time.unscaledTime;
            instance.PlayPooledOneShot(instance.goalSuctionClip, 0.44f);
        }

        public static void PlayOneWayValve(bool blocked)
        {
            if (!EnsureReady() || IsMuted) return;
            if (blocked)
            {
                instance.PlayPooledOneShot(instance.oneWayBlockClip, 0.70f);
            }
            else
            {
                instance.PlayPooledOneShot(instance.oneWayPassClip, 0.54f);
            }
        }

        public static void PlayTimerUrgentTick(int secondsLeft)
        {
            if (!EnsureReady() || IsMuted) return;
            float pitch = secondsLeft <= 2 ? 1.26f : (secondsLeft <= 4 ? 1.12f : 1.0f);
            instance.PlayPooledOneShot(instance.timerTickClip, 0.62f, pitch);
        }

        public static void PlayGameOver()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.gameOverClip, 0.78f);
        }

        public static void PlayGiftOpen()
        {
            if (!EnsureReady() || IsMuted) return;
            instance.PlayPooledOneShot(instance.giftOpenClip, 0.86f);
        }

        // -------------------------------------------------------------------------
        // 44.1 kHz Procedural Audio Synthesis Helpers
        // -------------------------------------------------------------------------

        private static AudioClip CreateClip(string clipName, float[] samples)
        {
            NormalizePeak(samples, 0.94f);
            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, SAMPLE_RATE, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static void NormalizePeak(float[] samples, float maxTarget)
        {
            float peak = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float a = Mathf.Abs(samples[i]);
                if (a > peak) peak = a;
            }
            if (peak > maxTarget && peak > 0.0001f)
            {
                float scale = maxTarget / peak;
                for (int i = 0; i < samples.Length; i++)
                {
                    samples[i] *= scale;
                }
            }
        }

        private static float NextDeterministicNoise(ref uint state)
        {
            state = state * 1664525u + 1013904223u;
            return ((state >> 9) & 0xFFFF) / 32768f - 1f;
        }

        private static AudioClip BuildWoodClickClip(string name, float startFreq, float endFreq, float duration, float gain)
        {
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float p1 = 0f;
            float p2 = 0f;
            uint rng = 0x51A79u;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float freq = Mathf.Lerp(startFreq, endFreq, Mathf.Sqrt(u));
                p1 += TWO_PI * freq / SAMPLE_RATE;
                p2 += TWO_PI * (freq * 2.18f) / SAMPLE_RATE;
                float env = Mathf.Min(1f, u / 0.04f) * Mathf.Exp(-7.5f * u);
                float clickBurst = u < 0.08f ? NextDeterministicNoise(ref rng) * 0.16f * (1f - u / 0.08f) : 0f;
                samples[i] = (Mathf.Sin(p1) * 0.78f + Mathf.Sin(p2) * 0.22f + clickBurst) * env * gain;
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildWallTapClip(string name)
        {
            const float duration = 0.068f;
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float p1 = 0f;
            float p2 = 0f;
            uint rng = 0xA9231u;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float freq = Mathf.Lerp(540f, 210f, u);
                p1 += TWO_PI * freq / SAMPLE_RATE;
                p2 += TWO_PI * 1190f / SAMPLE_RATE;
                float env = Mathf.Min(1f, u / 0.025f) * Mathf.Exp(-8.2f * u);
                float crispEdge = u < 0.12f ? NextDeterministicNoise(ref rng) * 0.24f * Mathf.Exp(-24f * u) : 0f;
                samples[i] = (Mathf.Sin(p1) * 0.66f + Mathf.Sin(p2) * 0.26f + crispEdge) * env * 0.42f;
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildTabSwitchClip(string name)
        {
            const float duration = 0.065f;
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float p = 0f;
            uint rng = 0x33F11u;
            float prevLp = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float freq = Mathf.Lerp(1220f, 760f, u);
                p += TWO_PI * freq / SAMPLE_RATE;
                float env = Mathf.Exp(-9.0f * u);
                float n = NextDeterministicNoise(ref rng);
                prevLp = Mathf.Lerp(prevLp, n, 0.28f);
                float paperSwish = (n - prevLp) * 0.24f * Mathf.Exp(-14f * u);
                samples[i] = (Mathf.Sin(p) * 0.34f + paperSwish) * env;
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildErrorDoubleTapClip(string name)
        {
            const float duration = 0.20f;
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float p1 = 0f;
            float p2 = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float secondPulse = u >= 0.44f ? (u - 0.44f) / 0.56f : -1f;
                float localU = secondPulse >= 0f ? secondPulse : u / 0.40f;
                if (u > 0.40f && u < 0.44f) continue;

                float baseFreq = secondPulse >= 0f ? 156f : 196f;
                p1 += TWO_PI * baseFreq / SAMPLE_RATE;
                p2 += TWO_PI * (baseFreq * 1.5f) / SAMPLE_RATE;
                float env = Mathf.Min(1f, localU / 0.06f) * Mathf.Exp(-6.5f * localU);
                samples[i] = (Mathf.Sin(p1) * 0.72f + Mathf.Sin(p2) * 0.20f) * env * 0.34f;
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildHoleFallClip(string name)
        {
            const float duration = 0.42f;
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float p = 0f;
            float pHollow = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float freq = Mathf.Lerp(470f, 88f, Mathf.Pow(u, 0.72f));
                p += TWO_PI * freq / SAMPLE_RATE;
                pHollow += TWO_PI * (freq * 1.92f) / SAMPLE_RATE;
                float mainEnv = Mathf.Min(1f, u / 0.03f) * Mathf.Exp(-3.4f * u);
                // Two subtle cup rim ticks as the marble drops in
                float rattle1 = Mathf.Exp(-140f * Mathf.Abs(u - 0.08f)) * 0.25f;
                float rattle2 = Mathf.Exp(-140f * Mathf.Abs(u - 0.21f)) * 0.16f;
                samples[i] = (Mathf.Sin(p) * 0.65f + Mathf.Sin(pHollow) * 0.18f + rattle1 + rattle2) * mainEnv * 0.48f;
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildCurvedGlideClip(string name, float duration, float startFreq, float endFreq, float gain)
        {
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float p1 = 0f;
            float p2 = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float shaped = 1f - (1f - u) * (1f - u);
                float freq = Mathf.Lerp(startFreq, endFreq, shaped);
                p1 += TWO_PI * freq / SAMPLE_RATE;
                p2 += TWO_PI * (freq * 2f) / SAMPLE_RATE;
                float env = Mathf.Sin(Mathf.Clamp01(u / 0.08f) * Mathf.PI * 0.5f) * Mathf.Exp(-4.2f * u);
                samples[i] = (Mathf.Sin(p1) * 0.80f + Mathf.Sin(p2) * 0.20f) * env * gain;
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildElasticBoingClip(string name, float duration, float lowFreq, float highFreq, float gain)
        {
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float p = 0f;
            float pOver = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float oscMod = Mathf.Sin(u * TWO_PI * 3.5f) * (1f - u) * 0.28f;
                float sweep = Mathf.Lerp(lowFreq, highFreq, Mathf.Sqrt(u)) * (1f + oscMod);
                p += TWO_PI * sweep / SAMPLE_RATE;
                pOver += TWO_PI * (sweep * 2.02f) / SAMPLE_RATE;
                float env = Mathf.Min(1f, u / 0.04f) * Mathf.Exp(-4.5f * u);
                samples[i] = (Mathf.Sin(p) * 0.78f + Mathf.Sin(pOver) * 0.22f) * env * gain;
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildBellHitClip(string name, float freq, float duration, float gain)
        {
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float p1 = 0f;
            float p2 = 0f;
            float p3 = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                p1 += TWO_PI * freq / SAMPLE_RATE;
                p2 += TWO_PI * (freq * 2f) / SAMPLE_RATE;
                p3 += TWO_PI * (freq * 3.01f) / SAMPLE_RATE;
                float env = Mathf.Min(1f, u / 0.015f) * Mathf.Exp(-5.4f * u);
                float shimmer = Mathf.Exp(-12f * u);
                samples[i] = (Mathf.Sin(p1) * 0.72f + Mathf.Sin(p2) * 0.22f + Mathf.Sin(p3) * 0.14f * shimmer) * env * gain;
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildBellChordClip(string name, float f1, float f2, float duration, float gain)
        {
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float p1 = 0f;
            float p2 = 0f;
            float p3 = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                p1 += TWO_PI * f1 / SAMPLE_RATE;
                p2 += TWO_PI * f2 / SAMPLE_RATE;
                p3 += TWO_PI * (f2 * 2f) / SAMPLE_RATE;
                float env1 = Mathf.Min(1f, u / 0.015f) * Mathf.Exp(-6.5f * u);
                float env2 = u > 0.18f ? Mathf.Min(1f, (u - 0.18f) / 0.015f) * Mathf.Exp(-5.5f * (u - 0.18f)) : 0f;
                samples[i] = (Mathf.Sin(p1) * env1 * 0.56f + (Mathf.Sin(p2) * 0.65f + Mathf.Sin(p3) * 0.22f) * env2) * gain;
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildArpeggioClip(string name, float[] freqs, float noteDur, float gain)
        {
            int noteSamples = Mathf.CeilToInt(SAMPLE_RATE * noteDur);
            int tailSamples = Mathf.CeilToInt(SAMPLE_RATE * 0.16f);
            int total = freqs.Length * noteSamples + tailSamples;
            float[] samples = new float[total];

            for (int n = 0; n < freqs.Length; n++)
            {
                float f = freqs[n];
                int start = n * noteSamples;
                int span = Mathf.Min(total - start, noteSamples + tailSamples);
                float p1 = 0f;
                float p2 = 0f;

                for (int j = 0; j < span; j++)
                {
                    float u = j / (float)span;
                    p1 += TWO_PI * f / SAMPLE_RATE;
                    p2 += TWO_PI * (f * 2f) / SAMPLE_RATE;
                    float env = Mathf.Min(1f, u / 0.025f) * Mathf.Exp(-5.2f * u);
                    samples[start + j] += (Mathf.Sin(p1) * 0.76f + Mathf.Sin(p2) * 0.24f) * env * gain * 0.72f;
                }
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildVictoryFanfareClip(string name)
        {
            float[] chordNotes = { 523.25f, 659.25f, 783.99f, 987.77f, 1174.66f, 1567.98f };
            float[] offsetsSec = { 0.00f, 0.065f, 0.130f, 0.195f, 0.265f, 0.340f };
            float totalDur = 1.05f;
            int total = Mathf.CeilToInt(SAMPLE_RATE * totalDur);
            float[] samples = new float[total];

            for (int n = 0; n < chordNotes.Length; n++)
            {
                int start = Mathf.RoundToInt(offsetsSec[n] * SAMPLE_RATE);
                float freq = chordNotes[n];
                int span = total - start;
                float p1 = 0f;
                float p2 = 0f;

                for (int j = 0; j < span; j++)
                {
                    float u = j / (float)span;
                    p1 += TWO_PI * freq / SAMPLE_RATE;
                    p2 += TWO_PI * (freq * 2f) / SAMPLE_RATE;
                    float env = Mathf.Min(1f, (j / (float)SAMPLE_RATE) / 0.012f) * Mathf.Exp(-3.6f * u);
                    float w = n >= 4 ? 0.24f : 0.28f;
                    samples[start + j] += (Mathf.Sin(p1) * 0.74f + Mathf.Sin(p2) * 0.22f) * env * w;
                }
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildShieldChargeClip(string name)
        {
            const float duration = 0.36f;
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float p1 = 0f;
            float p2 = 0f;
            float p3 = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float f1 = Mathf.Lerp(220f, 440f, u);
                float f2 = Mathf.Lerp(330f, 660f, u);
                p1 += TWO_PI * f1 / SAMPLE_RATE;
                p2 += TWO_PI * f2 / SAMPLE_RATE;
                p3 += TWO_PI * 880f / SAMPLE_RATE;
                float env = Mathf.Sin(Mathf.Clamp01(u / 0.14f) * Mathf.PI * 0.5f) * Mathf.Exp(-2.8f * Mathf.Max(0f, u - 0.12f));
                float ping = u > 0.35f ? Mathf.Exp(-10f * (u - 0.35f)) * 0.26f : 0f;
                samples[i] = (Mathf.Sin(p1) * 0.38f + Mathf.Sin(p2) * 0.34f + Mathf.Sin(p3) * ping) * env * 0.42f;
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildSpeedBoostClip(string name)
        {
            const float duration = 0.22f;
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float p1 = 0f;
            uint rng = 0x71B4Cu;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float freq = Mathf.Lerp(340f, 1020f, u * u * 0.4f + u * 0.6f);
                p1 += TWO_PI * freq / SAMPLE_RATE;
                float n = NextDeterministicNoise(ref rng);
                lp = Mathf.Lerp(lp, n, 0.18f);
                float whoosh = (n - lp) * 0.28f;
                float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-1.8f * u);
                samples[i] = (Mathf.Sin(p1) * 0.65f + whoosh) * env * 0.34f;
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildMetallicClangClip(string name)
        {
            const float duration = 0.26f;
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float p1 = 0f;
            float p2 = 0f;
            float p3 = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                p1 += TWO_PI * 880f / SAMPLE_RATE;
                p2 += TWO_PI * 1338f / SAMPLE_RATE; // inharmonic metallic ring
                p3 += TWO_PI * 2140f / SAMPLE_RATE;
                float env = Mathf.Min(1f, u / 0.012f) * Mathf.Exp(-6.8f * u);
                float hiEnv = Mathf.Exp(-15f * u);
                samples[i] = (Mathf.Sin(p1) * 0.56f + Mathf.Sin(p2) * 0.30f + Mathf.Sin(p3) * 0.20f * hiEnv) * env * 0.36f;
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildChalkBreakClip(string name)
        {
            const float duration = 0.15f;
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float p = 0f;
            uint rng = 0xD419Au;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float freq = Mathf.Lerp(260f, 86f, u);
                p += TWO_PI * freq / SAMPLE_RATE;
                float n = NextDeterministicNoise(ref rng);
                lp = Mathf.Lerp(lp, n, 0.35f);
                float crunch = (n * 0.55f + (n - lp) * 0.65f) * Mathf.Exp(-12f * u);
                float thud = Mathf.Sin(p) * Mathf.Exp(-8f * u) * 0.52f;
                samples[i] = (crunch * 0.62f + thud) * 0.44f;
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildBrakeGripClip(string name)
        {
            const float duration = 0.095f;
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float p = 0f;
            uint rng = 0x9937u;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float freq = Mathf.Lerp(195f, 118f, u);
                p += TWO_PI * freq / SAMPLE_RATE;
                float n = NextDeterministicNoise(ref rng);
                lp = Mathf.Lerp(lp, n, 0.14f);
                float env = Mathf.Sin(u * Mathf.PI);
                samples[i] = (Mathf.Sin(p) * 0.70f + lp * 0.25f) * env * 0.30f;
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildRollingLoopClip(string name, float duration)
        {
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            uint rng = 0x1337BEEFu;
            float lp = 0f;
            float bp = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float n = NextDeterministicNoise(ref rng);
                lp = Mathf.Lerp(lp, n, 0.06f);
                bp = Mathf.Lerp(bp, n - lp, 0.24f);

                // Periodic integer-cycle wood/tray harmonics so loop boundary matches smoothly
                float trayResonance = 0.42f * Mathf.Sin(TWO_PI * 10f * u)
                                    + 0.28f * Mathf.Sin(TWO_PI * 19f * u + 0.7f)
                                    + 0.16f * Mathf.Sin(TWO_PI * 33f * u + 1.4f);

                samples[i] = (lp * 0.44f + bp * 0.26f + trayResonance * 0.22f) * 0.38f;
            }

            // Crossfade seam over 1800 samples for guaranteed click-free looping
            int seam = Mathf.Min(1800, count / 8);
            for (int i = 0; i < seam; i++)
            {
                float w = i / (float)seam;
                int tailIdx = count - seam + i;
                float blended = Mathf.Lerp(samples[tailIdx], samples[i], w);
                samples[i] = blended;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SAMPLE_RATE, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildAmbientLoFiLoop(string name)
        {
            // 16-second seamless calm Lo-Fi Felt-Piano / Music-Box + Warm Pad loop (4 bars @ 120 BPM style pacing)
            // Progression: Cmaj9 -> Am9 -> Fmaj9 -> G6
            const float totalDur = 16.0f;
            int total = Mathf.CeilToInt(SAMPLE_RATE * totalDur);
            float[] samples = new float[total];

            // Warm sustained pad chords (frequencies tuned cleanly, smoothed transitions every 4s)
            float[] bassFreqs = { 130.81f, 110.00f, 87.31f, 98.00f };    // C3, A2, F2, G2
            float[] thirdFreqs = { 329.63f, 261.63f, 220.00f, 246.94f };  // E4, C4, A3, B3
            float[] seventhFreqs = { 493.88f, 392.00f, 329.63f, 392.00f }; // B4, G4, E4, G4

            float pBass = 0f;
            float pThird = 0f;
            float pSeventh = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)SAMPLE_RATE;
                int bar = Mathf.Min(3, Mathf.FloorToInt(t * 0.25f));
                int nextBar = (bar + 1) % 4;
                float barFrac = (t * 0.25f) - bar;
                float glide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((barFrac - 0.90f) / 0.10f));

                float fB = Mathf.Lerp(bassFreqs[bar], bassFreqs[nextBar], glide);
                float fT = Mathf.Lerp(thirdFreqs[bar], thirdFreqs[nextBar], glide);
                float fS = Mathf.Lerp(seventhFreqs[bar], seventhFreqs[nextBar], glide);

                pBass += TWO_PI * fB / SAMPLE_RATE;
                pThird += TWO_PI * fT / SAMPLE_RATE;
                pSeventh += TWO_PI * fS / SAMPLE_RATE;

                // Soft breathing swell every 4 seconds
                float swell = 0.78f + 0.22f * Mathf.Sin(TWO_PI * (t * 0.25f));
                samples[i] = (Mathf.Sin(pBass) * 0.22f + Mathf.Sin(pThird) * 0.14f + Mathf.Sin(pSeventh) * 0.09f) * swell;
            }

            // Gentle music-box / felt-piano arpeggio notes across the 16 seconds
            float[][] barArpeggios =
            {
                new[] { 523.25f, 659.25f, 783.99f, 587.33f, 659.25f, 987.77f, 783.99f, 659.25f }, // Cmaj9
                new[] { 440.00f, 523.25f, 659.25f, 587.33f, 523.25f, 783.99f, 659.25f, 523.25f }, // Am9
                new[] { 349.23f, 440.00f, 523.25f, 659.25f, 440.00f, 783.99f, 659.25f, 523.25f }, // Fmaj9
                new[] { 392.00f, 493.88f, 587.33f, 659.25f, 587.33f, 783.99f, 659.25f, 587.33f }  // G6
            };

            const float noteStep = 0.5f;
            const float noteLen = 1.05f;
            int noteSpan = Mathf.CeilToInt(SAMPLE_RATE * noteLen);

            for (int bar = 0; bar < 4; bar++)
            {
                float[] notes = barArpeggios[bar];
                for (int n = 0; n < notes.Length; n++)
                {
                    float startTime = bar * 4.0f + n * noteStep;
                    int startSample = Mathf.RoundToInt(startTime * SAMPLE_RATE);
                    float freq = notes[n];
                    float p1 = 0f;
                    float p2 = 0f;

                    for (int j = 0; j < noteSpan; j++)
                    {
                        int idx = (startSample + j) % total;
                        float u = j / (float)noteSpan;
                        p1 += TWO_PI * freq / SAMPLE_RATE;
                        p2 += TWO_PI * (freq * 2f) / SAMPLE_RATE;

                        float attack = Mathf.Min(1f, (j / (float)SAMPLE_RATE) / 0.014f);
                        float decay = Mathf.Exp(-3.8f * u);
                        float noteSample = (Mathf.Sin(p1) * 0.80f + Mathf.Sin(p2) * 0.16f) * attack * decay * 0.145f;
                        samples[idx] += noteSample;
                    }
                }
            }

            // Crossfade loop seam cleanly so wrap from tail -> start is imperceptible
            int seamSamples = Mathf.Min(4410, total / 16);
            for (int i = 0; i < seamSamples; i++)
            {
                float w = i / (float)seamSamples;
                int tailIdx = total - seamSamples + i;
                float blended = Mathf.Lerp(samples[tailIdx], samples[i], w);
                samples[i] = blended;
            }

            NormalizePeak(samples, 0.52f);
            AudioClip clip = AudioClip.Create(name, total, 1, SAMPLE_RATE, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
