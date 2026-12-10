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
        [SerializeField, Range(0f, 1f)] private float musicBaseVolume = 0.62f;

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
        [SerializeField] private AudioClip customStickySquishClip;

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
        private AudioClip stickySquishClip;
        private AudioClip ambientMusicClip;

        private float musicTargetScale = 0.95f;
        private float lastGoalSuctionTime = -10f;
        private float lastWallTapTime = -10f;
        private float lastStickySquishTime = -10f;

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
            musicSource.priority = 64;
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
            pinClip = customPinClip != null ? customPinClip : BuildBrassPinDingClip("GbmPin");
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
            holeDangerTickClip = customHoleDangerTickClip != null ? customHoleDangerTickClip : BuildHoleDangerHeartbeatClip("GbmDangerTick");
            stickySquishClip = customStickySquishClip != null ? customStickySquishClip : BuildStickySquishClip("GbmStickySquish");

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
                instance.musicTargetScale = 0.46f;
            }
            else if (inGameplay)
            {
                instance.musicTargetScale = 0.80f;
            }
            else
            {
                instance.musicTargetScale = 0.95f;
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
            instance.PlayPooledOneShot(instance.holeDangerTickClip, 0.54f);
        }

        public static void PlayStickySquish()
        {
            if (!EnsureReady() || IsMuted) return;
            if (Time.unscaledTime - instance.lastStickySquishTime < 0.22f) return;
            instance.lastStickySquishTime = Time.unscaledTime;
            instance.PlayPooledOneShot(instance.stickySquishClip, 0.62f, UnityEngine.Random.Range(0.94f, 1.07f));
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
            const float duration = 0.072f;
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float pBody = 0f;
            float pShell = 0f;
            float pMode = 0f;
            uint rng = 0xA9231u;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float freq = Mathf.Lerp(560f, 185f, Mathf.Sqrt(u));
                pBody += TWO_PI * freq / SAMPLE_RATE;
                pShell += TWO_PI * 1440f / SAMPLE_RATE;
                pMode += TWO_PI * 2380f / SAMPLE_RATE;

                // Crisp molded-plastic shell strike + damped tray knock
                float bodyEnv = Mathf.Min(1f, u / 0.018f) * Mathf.Exp(-9.5f * u);
                float shellEnv = Mathf.Exp(-19f * u);
                float clickBurst = u < 0.09f ? NextDeterministicNoise(ref rng) * 0.28f * Mathf.Exp(-32f * u) : 0f;
                samples[i] = (
                    Mathf.Sin(pBody) * bodyEnv * 0.56f +
                    (Mathf.Sin(pShell) * 0.30f + Mathf.Sin(pMode) * 0.14f) * shellEnv +
                    clickBurst
                ) * 0.44f;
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

        private static AudioClip BuildBrassPinDingClip(string name)
        {
            const float duration = 0.24f;
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float fBase = 1046.50f;
            float fFifth = 1567.98f;
            float p1 = 0f;
            float p2 = 0f;
            float p3 = 0f;
            float p4 = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                p1 += TWO_PI * fBase / SAMPLE_RATE;
                p2 += TWO_PI * (fBase * 2.756f) / SAMPLE_RATE;
                p3 += TWO_PI * fFifth / SAMPLE_RATE;
                p4 += TWO_PI * (fFifth * 2.0f) / SAMPLE_RATE;

                float strike = Mathf.Min(1f, u / 0.012f);
                float body = strike * Mathf.Exp(-6.8f * u);
                float brassMode = strike * Mathf.Exp(-14f * u);
                float tail = u > 0.14f ? Mathf.Min(1f, (u - 0.14f) / 0.015f) * Mathf.Exp(-5.2f * (u - 0.14f)) : 0f;

                samples[i] = (
                    (Mathf.Sin(p1) * 0.60f + Mathf.Sin(p2) * 0.22f * brassMode) * body +
                    (Mathf.Sin(p3) * 0.54f + Mathf.Sin(p4) * 0.20f) * tail
                ) * 0.36f;
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildHoleDangerHeartbeatClip(string name)
        {
            const float duration = 0.165f;
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float pLub = 0f;
            float pDub = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                // First soft "lub" (0.00 -> 0.36) + crisper "dub" (0.50 -> 0.92)
                float lub = 0f;
                if (u < 0.38f)
                {
                    float lu = u / 0.38f;
                    float fLub = Mathf.Lerp(145f, 78f, lu);
                    pLub += TWO_PI * fLub / SAMPLE_RATE;
                    lub = Mathf.Sin(pLub) * Mathf.Min(1f, lu / 0.08f) * Mathf.Exp(-5.8f * lu) * 0.85f;
                }
                float dub = 0f;
                if (u >= 0.48f)
                {
                    float du = (u - 0.48f) / 0.52f;
                    float fDub = Mathf.Lerp(185f, 96f, du);
                    pDub += TWO_PI * fDub / SAMPLE_RATE;
                    dub = (Mathf.Sin(pDub) * 0.80f + Mathf.Sin(pDub * 2.1f) * 0.22f)
                        * Mathf.Min(1f, du / 0.06f) * Mathf.Exp(-6.8f * du) * 0.92f;
                }
                samples[i] = (lub + dub) * 0.36f;
            }
            return CreateClip(name, samples);
        }

        private static AudioClip BuildStickySquishClip(string name)
        {
            const float duration = 0.145f;
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float pCore = 0f;
            float pBubble = 0f;
            uint rng = 0x7712A3u;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float fSweep = Mathf.Lerp(410f, 138f, Mathf.Sqrt(u)) + Mathf.Sin(u * 26f) * 28f;
                pCore += TWO_PI * fSweep / SAMPLE_RATE;
                pBubble += TWO_PI * (fSweep * 1.62f) / SAMPLE_RATE;

                float n = NextDeterministicNoise(ref rng);
                lp = Mathf.Lerp(lp, n, 0.22f);
                float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-3.2f * u);
                float squelch = (Mathf.Sin(pCore) * 0.58f + Mathf.Sin(pBubble) * 0.28f + lp * 0.36f) * env;
                samples[i] = squelch * 0.40f;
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
            const float duration = 0.19f;
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            float[] samples = new float[count];
            float p = 0f;
            float pSnap = 0f;
            uint rng = 0xD419Au;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float freq = Mathf.Lerp(280f, 82f, u);
                p += TWO_PI * freq / SAMPLE_RATE;
                pSnap += TWO_PI * Mathf.Lerp(920f, 310f, u) / SAMPLE_RATE;

                float n = NextDeterministicNoise(ref rng);
                lp = Mathf.Lerp(lp, n, 0.34f);
                // Primary dry fracture + secondary falling chunk crumble around u=0.28
                float frac1 = Mathf.Exp(-14f * u);
                float frac2 = u > 0.26f ? Mathf.Exp(-16f * (u - 0.26f)) * 0.62f : 0f;
                float crunch = (n * 0.52f + (n - lp) * 0.72f) * (frac1 + frac2);
                float chalkSnap = (Mathf.Sin(p) * 0.55f + Mathf.Sin(pSnap) * 0.28f) * Mathf.Exp(-9.5f * u);
                samples[i] = (crunch * 0.68f + chalkSnap * 0.46f) * 0.46f;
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

                // Periodic integer-cycle steel-bearing + tray harmonics so loop boundary matches smoothly
                float trayResonance = 0.38f * Mathf.Sin(TWO_PI * 10f * u)
                                    + 0.26f * Mathf.Sin(TWO_PI * 19f * u + 0.7f)
                                    + 0.16f * Mathf.Sin(TWO_PI * 33f * u + 1.4f);
                float metallicBearing = 0.12f * Mathf.Sin(TWO_PI * 96f * u) * (0.65f + 0.35f * Mathf.Sin(TWO_PI * 7f * u));

                samples[i] = (lp * 0.40f + bp * 0.26f + (trayResonance + metallicBearing) * 0.25f) * 0.38f;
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
            // 24-second (8 bars @ 80 BPM, 3.0s/bar) seamless stereo chillout Rhodes, Felt Piano, Warm Analog Pad & Bass loop
            // Warm soothing F Major / D Minor chill progression:
            // Fmaj9 -> Dm9 -> Bbmaj9 -> C6sus4 -> Fmaj9 -> Am7 -> Gm9 -> C9sus4
            const float totalDur = 24.0f;
            int total = Mathf.CeilToInt(SAMPLE_RATE * totalDur);
            float[] left = new float[total];
            float[] right = new float[total];

            float[] bassFreqs = { 87.31f, 73.42f, 116.54f, 130.81f, 87.31f, 110.00f, 98.00f, 130.81f };
            float[] fifthFreqs = { 130.81f, 110.00f, 174.61f, 196.00f, 130.81f, 164.81f, 146.83f, 196.00f };
            float[] padMidFreqs = { 261.63f, 220.00f, 293.66f, 261.63f, 261.63f, 261.63f, 293.66f, 293.66f };
            float[] padAirFreqs = { 329.63f, 329.63f, 349.23f, 329.63f, 329.63f, 392.00f, 349.23f, 349.23f };

            // 1. Lush, slow-breathing stereo analog pad + deep cozy sub-bass bed
            float pBass = 0f;
            float pFifth = 0f;
            float pMidL = 0f;
            float pMidR = 0f;
            float pAirL = 0f;
            float pAirR = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)SAMPLE_RATE;
                int bar = Mathf.Min(7, Mathf.FloorToInt(t / 3.0f));
                int nextBar = (bar + 1) % 8;
                float barFrac = (t / 3.0f) - bar;
                float glide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((barFrac - 0.84f) / 0.16f));

                float fB = Mathf.Lerp(bassFreqs[bar], bassFreqs[nextBar], glide);
                float f5 = Mathf.Lerp(fifthFreqs[bar], fifthFreqs[nextBar], glide);
                float fM = Mathf.Lerp(padMidFreqs[bar], padMidFreqs[nextBar], glide);
                float fA = Mathf.Lerp(padAirFreqs[bar], padAirFreqs[nextBar], glide);

                pBass += TWO_PI * fB / SAMPLE_RATE;
                pFifth += TWO_PI * f5 / SAMPLE_RATE;
                pMidL += TWO_PI * (fM * 0.9986f) / SAMPLE_RATE;
                pMidR += TWO_PI * (fM * 1.0014f) / SAMPLE_RATE;
                pAirL += TWO_PI * (fA * 1.0012f) / SAMPLE_RATE;
                pAirR += TWO_PI * (fA * 0.9988f) / SAMPLE_RATE;

                // Warm subtle saturation on bass fundamental (cozy analog fullness)
                float bassWave = Mathf.Sin(pBass);
                float warmSub = (bassWave + 0.14f * Mathf.Sin(pBass * 2f)) * 0.24f;
                float breath = 0.78f + 0.22f * Mathf.Sin(TWO_PI * (t / 3.0f) - 0.8f);

                float midL = Mathf.Sin(pMidL) * 0.13f + Mathf.Sin(pAirL) * 0.09f + Mathf.Sin(pFifth) * 0.08f;
                float midR = Mathf.Sin(pMidR) * 0.13f + Mathf.Sin(pAirR) * 0.09f + Mathf.Sin(pFifth) * 0.08f;

                left[i] = warmSub + midL * breath;
                right[i] = warmSub + midR * breath;
            }

            // 2. Warm softly-strummed Felt Rhodes chords (spread like gentle fingers across stereo field)
            float[][] chordVoicings =
            {
                new[] { 220.00f, 261.63f, 329.63f, 392.00f }, // Bar 1: Fmaj9 (A3 C4 E4 G4)
                new[] { 174.61f, 220.00f, 261.63f, 329.63f }, // Bar 2: Dm9   (F3 A3 C4 E4)
                new[] { 233.08f, 293.66f, 349.23f, 440.00f }, // Bar 3: Bbmaj7(Bb3 D4 F4 A4)
                new[] { 196.00f, 261.63f, 293.66f, 329.63f }, // Bar 4: C6sus (G3 C4 D4 E4)
                new[] { 220.00f, 261.63f, 329.63f, 392.00f }, // Bar 5: Fmaj9
                new[] { 196.00f, 246.94f, 261.63f, 329.63f }, // Bar 6: Am9/7 (G3 B3 C4 E4)
                new[] { 233.08f, 293.66f, 349.23f, 440.00f }, // Bar 7: Gm9   (Bb3 D4 F4 A4)
                new[] { 196.00f, 233.08f, 293.66f, 349.23f }  // Bar 8: C9sus (G3 Bb3 D4 F4)
            };

            for (int bar = 0; bar < 8; bar++)
            {
                float barStart = bar * 3.0f;
                float[] chord = chordVoicings[bar];
                for (int v = 0; v < chord.Length; v++)
                {
                    float pan = -0.26f + v * 0.17f;
                    AddWarmRhodesVoice(left, right, total, barStart + v * 0.042f, chord[v], 2.25f, 0.135f, pan);
                }

                // Soft beat-3 bloom on alternating bars for gentle ebb and flow
                if (bar % 2 == 1)
                {
                    AddWarmRhodesVoice(left, right, total, barStart + 1.50f, chord[1], 1.45f, 0.085f, -0.18f);
                    AddWarmRhodesVoice(left, right, total, barStart + 1.55f, chord[2], 1.45f, 0.085f, 0.18f);
                }
            }

            // 3. Expressive calm Felt-Flute / Acoustic Kalimba melody with open musical rests
            float[] melTimes =
            {
                0.375f, 1.125f, 1.875f,          // Bar 1: gentle sigh A4 -> C5 -> G4
                3.375f, 4.125f, 5.250f,          // Bar 2: A4 -> F4 -> E4
                6.375f, 6.750f, 7.500f, 8.250f,  // Bar 3: D4 -> F4 -> A4 -> G4
                9.375f, 11.250f,                 // Bar 4: E4 ... G4 (spacious rest)
                12.375f, 13.125f, 13.875f,       // Bar 5: A4 -> C5 -> D5
                15.375f, 16.125f, 16.875f,       // Bar 6: C5 -> A4 -> G4
                18.375f, 19.125f, 19.875f, 20.250f, // Bar 7: F4 -> A4 -> C5 -> A4
                21.375f, 22.500f                 // Bar 8: G4 -> F4 (peaceful resolution)
            };
            float[] melFreqs =
            {
                440.00f, 523.25f, 392.00f,
                440.00f, 349.23f, 329.63f,
                293.66f, 349.23f, 440.00f, 392.00f,
                329.63f, 392.00f,
                440.00f, 523.25f, 587.33f,
                523.25f, 440.00f, 392.00f,
                349.23f, 440.00f, 523.25f, 440.00f,
                392.00f, 349.23f
            };
            float[] melDurs =
            {
                1.05f, 0.95f, 1.35f,
                0.95f, 1.15f, 1.35f,
                0.70f, 0.85f, 0.95f, 1.25f,
                1.60f, 1.30f,
                0.95f, 0.95f, 1.45f,
                0.95f, 0.95f, 1.35f,
                0.95f, 0.85f, 0.70f, 1.25f,
                1.25f, 1.65f
            };

            for (int m = 0; m < melTimes.Length; m++)
            {
                float pan = ((m % 2 == 0) ? -1f : 1f) * 0.22f;
                AddSoftMelodyVoice(left, right, total, melTimes[m], melFreqs[m], melDurs[m], 0.165f, pan);
            }

            // 4. Ultra-soft lo-fi brushed shaker sway on beats 2 & 4 (quiet, warm acoustic feel)
            uint brushRng = 0xCAFE5219u;
            int brushLen = Mathf.CeilToInt(SAMPLE_RATE * 0.085f);
            for (int bar = 0; bar < 8; bar++)
            {
                for (int beat = 0; beat < 2; beat++)
                {
                    float hitSec = bar * 3.0f + 0.75f + beat * 1.50f;
                    int startIdx = Mathf.RoundToInt(hitSec * SAMPLE_RATE);
                    float lp = 0f;
                    float brushPan = beat == 0 ? -0.14f : 0.14f;
                    float gL = 0.5f * (1f - brushPan);
                    float gR = 0.5f * (1f + brushPan);

                    for (int j = 0; j < brushLen; j++)
                    {
                        float u = j / (float)brushLen;
                        float n = NextDeterministicNoise(ref brushRng);
                        lp = Mathf.Lerp(lp, n, 0.18f);
                        float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-3.5f * u) * 0.022f;
                        int idx = (startIdx + j) % total;
                        left[idx] += lp * env * gL;
                        right[idx] += lp * env * gR;
                    }
                }
            }

            // 5. Circular wrap-around stereo reverb/warm echo so tail of bar 8 flows effortlessly into bar 1
            float[] wetL = new float[total];
            float[] wetR = new float[total];
            int[] tapDelays =
            {
                Mathf.RoundToInt(0.142f * SAMPLE_RATE),
                Mathf.RoundToInt(0.241f * SAMPLE_RATE),
                Mathf.RoundToInt(0.378f * SAMPLE_RATE),
                Mathf.RoundToInt(0.547f * SAMPLE_RATE),
                Mathf.RoundToInt(0.761f * SAMPLE_RATE)
            };
            float[] tapGains = { 0.17f, 0.13f, 0.095f, 0.068f, 0.045f };

            for (int i = 0; i < total; i++)
            {
                float accL = 0f;
                float accR = 0f;
                for (int k = 0; k < tapDelays.Length; k++)
                {
                    int src = i - tapDelays[k];
                    if (src < 0) src += total;
                    bool cross = (k & 1) == 1;
                    accL += (cross ? right[src] : left[src]) * tapGains[k];
                    accR += (cross ? left[src] : right[src]) * tapGains[k];
                }
                wetL[i] = accL;
                wetR[i] = accR;
            }

            // Warm 1-pole lowpass (pre-warmed from tail for zero loop click) + soft warmth saturation
            float lpL = 0f;
            float lpR = 0f;
            for (int w = total - 128; w < total; w++)
            {
                lpL = Mathf.Lerp(lpL, left[w] * 0.78f + wetL[w] * 0.56f, 0.34f);
                lpR = Mathf.Lerp(lpR, right[w] * 0.78f + wetR[w] * 0.56f, 0.34f);
            }

            float[] interleaved = new float[total * 2];
            for (int i = 0; i < total; i++)
            {
                float rawL = left[i] * 0.78f + wetL[i] * 0.56f;
                float rawR = right[i] * 0.78f + wetR[i] * 0.56f;

                lpL = Mathf.Lerp(lpL, rawL, 0.34f);
                lpR = Mathf.Lerp(lpR, rawR, 0.34f);

                // Soft analog headroom limiter/warmth so RMS loudness is rich and clear
                interleaved[i * 2] = lpL / (1f + 0.32f * Mathf.Abs(lpL));
                interleaved[i * 2 + 1] = lpR / (1f + 0.32f * Mathf.Abs(lpR));
            }

            NormalizePeak(interleaved, 0.88f);
            AudioClip clip = AudioClip.Create(name, total, 2, SAMPLE_RATE, false);
            clip.SetData(interleaved, 0);
            return clip;
        }

        private static void AddWarmRhodesVoice(
            float[] left,
            float[] right,
            int totalFrames,
            float startSec,
            float freq,
            float durSec,
            float amp,
            float pan)
        {
            int start = Mathf.RoundToInt(startSec * SAMPLE_RATE);
            int span = Mathf.CeilToInt(durSec * SAMPLE_RATE);
            float gL = Mathf.Cos((pan + 1f) * Mathf.PI * 0.25f);
            float gR = Mathf.Sin((pan + 1f) * Mathf.PI * 0.25f);
            float p1 = 0f;
            float p2 = 0f;

            for (int j = 0; j < span; j++)
            {
                int idx = (start + j) % totalFrames;
                float u = j / (float)span;
                float tSec = j / (float)SAMPLE_RATE;
                p1 += TWO_PI * freq / SAMPLE_RATE;
                p2 += TWO_PI * (freq * 2f) / SAMPLE_RATE;

                // Soft rounded felt-hammer attack (22ms) + smooth warm decay + gentle fade tail
                float attack = tSec < 0.022f ? Mathf.Sin((tSec / 0.022f) * Mathf.PI * 0.5f) : 1f;
                float decay = Mathf.Exp(-2.35f * u) * Mathf.Clamp01((1f - u) * 7f);
                float tineTransient = Mathf.Exp(-18f * tSec) * 0.14f;
                float sample = (Mathf.Sin(p1) * 0.88f + Mathf.Sin(p2) * tineTransient) * attack * decay * amp;

                left[idx] += sample * gL;
                right[idx] += sample * gR;
            }
        }

        private static void AddSoftMelodyVoice(
            float[] left,
            float[] right,
            int totalFrames,
            float startSec,
            float freq,
            float durSec,
            float amp,
            float pan)
        {
            int start = Mathf.RoundToInt(startSec * SAMPLE_RATE);
            int span = Mathf.CeilToInt(durSec * SAMPLE_RATE);
            float gL = Mathf.Cos((pan + 1f) * Mathf.PI * 0.25f);
            float gR = Mathf.Sin((pan + 1f) * Mathf.PI * 0.25f);
            float p1 = 0f;
            float p2 = 0f;

            for (int j = 0; j < span; j++)
            {
                int idx = (start + j) % totalFrames;
                float u = j / (float)span;
                float tSec = j / (float)SAMPLE_RATE;

                // Gentle delayed vibrato so sustained melody notes breathe naturally
                float vibDepth = Mathf.Clamp01((tSec - 0.22f) / 0.35f) * 0.0022f;
                float instFreq = freq * (1f + Mathf.Sin(TWO_PI * 4.0f * tSec) * vibDepth);
                p1 += TWO_PI * instFreq / SAMPLE_RATE;
                p2 += TWO_PI * (instFreq * 2f) / SAMPLE_RATE;

                float attack = tSec < 0.028f ? Mathf.Sin((tSec / 0.028f) * Mathf.PI * 0.5f) : 1f;
                float decay = Mathf.Exp(-2.1f * u) * Mathf.Clamp01((1f - u) * 6f);
                float bellWarmth = Mathf.Exp(-9f * tSec) * 0.10f;
                float sample = (Mathf.Sin(p1) * 0.90f + Mathf.Sin(p2) * bellWarmth) * attack * decay * amp;

                left[idx] += sample * gL;
                right[idx] += sample * gR;
            }
        }
    }
}
