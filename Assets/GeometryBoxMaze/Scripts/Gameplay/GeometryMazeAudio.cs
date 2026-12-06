using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Self-contained procedural SFX synthesizer for the Geometry Box Tilt Maze.
    /// Generates crisp plastic-on-metal taps, hole-fall bloops, calibration chimes, and win fanfare
    /// with zero external audio clip dependencies.
    /// </summary>
    public class GeometryMazeAudio : MonoBehaviour
    {
        private const string PREF_MUTED = "GeometryMaze_AudioMuted";

        private static GeometryMazeAudio instance;

        private AudioSource sfxSource;
        private AudioSource rollLoopSource;
        private AudioClip wallTapClip;
        private AudioClip holeFallClip;
        private AudioClip goalWinClip;
        private AudioClip clickClip;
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

        private static readonly float[] PinPentatonicPitch = { 1.0f, 1.122f, 1.260f, 1.498f, 1.682f, 2.0f };

        public static bool IsMuted
        {
            get => PlayerPrefs.GetInt(PREF_MUTED, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(PREF_MUTED, value ? 1 : 0);
                if (value) StopRollingLoop();
            }
        }

        private void Awake()
        {
            instance = this;
            sfxSource = GetComponent<AudioSource>();
            if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            rollLoopSource = gameObject.AddComponent<AudioSource>();
            rollLoopSource.playOnAwake = false;
            rollLoopSource.loop = true;
            rollLoopSource.spatialBlend = 0f;
            rollLoopSource.volume = 0f;

            wallTapClip = BuildToneClip("GbmTap", 0.055f, 340f, 170f, 0.35f, false);
            holeFallClip = BuildToneClip("GbmHoleFall", 0.36f, 440f, 110f, 0.45f, false);
            goalWinClip = BuildArpeggioClip("GbmGoalWin", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.085f, 0.42f);
            clickClip = BuildToneClip("GbmClick", 0.045f, 680f, 420f, 0.25f, false);
            calibrateClip = BuildArpeggioClip("GbmCalibrate", new[] { 587.33f, 880f }, 0.065f, 0.3f);
            pinClip = BuildArpeggioClip("GbmPin", new[] { 987.77f, 1318.5f }, 0.06f, 0.34f);
            switchClip = BuildArpeggioClip("GbmSwitch", new[] { 440f, 659.25f, 880f }, 0.06f, 0.32f);
            bounceClip = BuildToneClip("GbmBounce", 0.14f, 220f, 490f, 0.38f, true);
            speedBoostClip = BuildToneClip("GbmSpeedBoost", 0.16f, 340f, 860f, 0.30f, true);
            pendulumClangClip = BuildToneClip("GbmPendulumClang", 0.14f, 880f, 610f, 0.32f, false);
            rollingLoopClip = BuildRollingLoopClip("GbmRollLoop", 1.2f);
            chalkBreakClip = BuildToneClip("GbmChalkBreak", 0.11f, 920f, 210f, 0.42f, false);
            portalWarpClip = BuildArpeggioClip("GbmPortalWarp", new[] { 440f, 659.25f, 987.77f, 1318.5f }, 0.045f, 0.30f);
            hopClip = BuildToneClip("GbmHop", 0.12f, 260f, 620f, 0.34f, true);
            brakeClip = BuildToneClip("GbmBrake", 0.09f, 190f, 135f, 0.28f, true);
            slingshotClip = BuildToneClip("GbmSlingshot", 0.16f, 180f, 520f, 0.38f, false);
            closeCallClip = BuildArpeggioClip("GbmCloseCall", new[] { 783.99f, 1046.5f }, 0.055f, 0.32f);
            holeDangerTickClip = BuildToneClip("GbmDangerTick", 0.04f, 210f, 150f, 0.18f, true);
            rollLoopSource.clip = rollingLoopClip;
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

        /// <summary>
        /// Updates continuous marble-on-plastic rolling audio from normalized ball speed [0..1].
        /// Smoothly fades out when slow, paused, muted, or inactive.
        /// </summary>
        public static void UpdateRollingLoop(float normalizedSpeed)
        {
            if (instance == null || instance.rollLoopSource == null || instance.rollingLoopClip == null) return;

            if (IsMuted || Time.timeScale <= 0.01f || normalizedSpeed < 0.06f)
            {
                instance.rollLoopSource.volume = Mathf.MoveTowards(instance.rollLoopSource.volume, 0f, Time.unscaledDeltaTime * 3.2f);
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
            float targetVol = Mathf.Lerp(0.025f, 0.23f, clamped * clamped);
            float targetPitch = Mathf.Lerp(0.74f, 1.42f, clamped);
            instance.rollLoopSource.volume = Mathf.MoveTowards(instance.rollLoopSource.volume, targetVol, Time.unscaledDeltaTime * 4.5f);
            instance.rollLoopSource.pitch = Mathf.Lerp(instance.rollLoopSource.pitch, targetPitch, Time.unscaledDeltaTime * 10f);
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
            if (instance == null || IsMuted || instance.wallTapClip == null) return;
            instance.sfxSource.pitch = Mathf.Lerp(0.88f, 1.24f, normalizedImpact);
            instance.sfxSource.PlayOneShot(instance.wallTapClip, Mathf.Clamp(normalizedImpact * 0.75f, 0.12f, 0.75f));
        }

        public static void PlayHoleFall()
        {
            if (instance == null || IsMuted || instance.holeFallClip == null) return;
            instance.sfxSource.pitch = 1f;
            instance.sfxSource.PlayOneShot(instance.holeFallClip, 0.85f);
        }

        public static void PlayGoalWin()
        {
            if (instance == null || IsMuted || instance.goalWinClip == null) return;
            instance.sfxSource.pitch = 1f;
            instance.sfxSource.PlayOneShot(instance.goalWinClip, 0.9f);
        }

        public static void PlayClick()
        {
            if (instance == null || IsMuted || instance.clickClip == null) return;
            instance.sfxSource.pitch = 1f;
            instance.sfxSource.PlayOneShot(instance.clickClip, 0.6f);
        }

        public static void PlayCalibrate()
        {
            if (instance == null || IsMuted || instance.calibrateClip == null) return;
            instance.sfxSource.pitch = 1f;
            instance.sfxSource.PlayOneShot(instance.calibrateClip, 0.75f);
        }

        public static void PlayPinPickup(int comboIndex = 0)
        {
            if (instance == null || IsMuted || instance.pinClip == null) return;
            int idx = Mathf.Clamp(comboIndex, 0, PinPentatonicPitch.Length - 1);
            instance.sfxSource.pitch = PinPentatonicPitch[idx];
            instance.sfxSource.PlayOneShot(instance.pinClip, 0.8f);
        }

        public static void PlaySwitchOpen()
        {
            if (instance == null || IsMuted || instance.switchClip == null) return;
            instance.sfxSource.pitch = 1f;
            instance.sfxSource.PlayOneShot(instance.switchClip, 0.8f);
        }

        public static void PlayEraserBounce()
        {
            if (instance == null || IsMuted || instance.bounceClip == null) return;
            instance.sfxSource.pitch = 1f;
            instance.sfxSource.PlayOneShot(instance.bounceClip, 0.85f);
        }

        public static void PlaySpeedBoost()
        {
            if (instance == null || IsMuted || instance.speedBoostClip == null) return;
            instance.sfxSource.pitch = 1f;
            instance.sfxSource.PlayOneShot(instance.speedBoostClip, 0.65f);
        }

        public static void PlayPendulumClang()
        {
            if (instance == null || IsMuted || instance.pendulumClangClip == null) return;
            instance.sfxSource.pitch = Random.Range(0.95f, 1.08f);
            instance.sfxSource.PlayOneShot(instance.pendulumClangClip, 0.72f);
        }

        public static void PlayChalkBreak()
        {
            if (instance == null || IsMuted || instance.chalkBreakClip == null) return;
            instance.sfxSource.pitch = Random.Range(0.92f, 1.12f);
            instance.sfxSource.PlayOneShot(instance.chalkBreakClip, 0.82f);
        }

        public static void PlayPortalWarp()
        {
            if (instance == null || IsMuted || instance.portalWarpClip == null) return;
            instance.sfxSource.pitch = 1f;
            instance.sfxSource.PlayOneShot(instance.portalWarpClip, 0.75f);
        }

        public static void PlayHop()
        {
            if (instance == null || IsMuted || instance.hopClip == null) return;
            instance.sfxSource.pitch = 1f;
            instance.sfxSource.PlayOneShot(instance.hopClip, 0.72f);
        }

        public static void PlayBrakeEngage()
        {
            if (instance == null || IsMuted || instance.brakeClip == null) return;
            instance.sfxSource.pitch = 1f;
            instance.sfxSource.PlayOneShot(instance.brakeClip, 0.62f);
        }

        public static void PlaySlingshotTwang()
        {
            if (instance == null || IsMuted || instance.slingshotClip == null) return;
            instance.sfxSource.pitch = Random.Range(0.94f, 1.08f);
            instance.sfxSource.PlayOneShot(instance.slingshotClip, 0.78f);
        }

        public static void PlayCloseCall()
        {
            if (instance == null || IsMuted || instance.closeCallClip == null) return;
            instance.sfxSource.pitch = 1f;
            instance.sfxSource.PlayOneShot(instance.closeCallClip, 0.72f);
        }

        public static void PlayHoleDangerTick()
        {
            if (instance == null || IsMuted || instance.holeDangerTickClip == null) return;
            instance.sfxSource.pitch = 1f;
            instance.sfxSource.PlayOneShot(instance.holeDangerTickClip, 0.55f);
        }

        private static AudioClip BuildToneClip(string name, float duration, float startFreq, float endFreq, float gain, bool sineOnly)
        {
            const int sampleRate = 22050;
            int count = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += (2f * Mathf.PI * freq) / sampleRate;
                float env = Mathf.Sin(Mathf.Min(1f, t * 10f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.6f);
                float wave = Mathf.Sin(phase) + (sineOnly ? 0f : 0.25f * Mathf.Sin(phase * 2.1f));
                samples[i] = Mathf.Clamp(wave * env * gain, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildArpeggioClip(string name, float[] notes, float noteDuration, float gain)
        {
            const int sampleRate = 22050;
            int perNote = Mathf.CeilToInt(sampleRate * noteDuration);
            int total = perNote * notes.Length;
            float[] samples = new float[total];

            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                float phase = 0f;
                for (int i = 0; i < perNote; i++)
                {
                    float t = i / (float)perNote;
                    phase += (2f * Mathf.PI * freq) / sampleRate;
                    float env = Mathf.Sin(Mathf.Min(1f, t * 8f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.15f);
                    samples[n * perNote + i] = Mathf.Sin(phase) * env * gain;
                }
            }

            AudioClip clip = AudioClip.Create(name, total, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildRollingLoopClip(string name, float duration)
        {
            const int sampleRate = 22050;
            int count = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[count];
            float smoothNoise = 0f;
            uint seed = 0x51A7F9B3u;

            // Harmonic plastic tray frequencies guaranteed to align seamlessly across the loop window
            float fBase1 = Mathf.Round(68f * duration) / duration;
            float fBase2 = Mathf.Round(114f * duration) / duration;
            float fMicro = Mathf.Round(265f * duration) / duration;

            for (int i = 0; i < count; i++)
            {
                float tSec = i / (float)sampleRate;
                seed = seed * 1664525u + 1013904223u;
                float white = ((seed >> 16) / 32768f) - 1f;
                smoothNoise = Mathf.Lerp(smoothNoise, white, 0.14f);

                float rumble = Mathf.Sin(2f * Mathf.PI * fBase1 * tSec) * 0.45f
                             + Mathf.Sin(2f * Mathf.PI * fBase2 * tSec) * 0.30f;
                float texture = (smoothNoise * 0.55f + Mathf.Sin(2f * Mathf.PI * fMicro * tSec) * 0.15f);
                samples[i] = Mathf.Clamp((rumble + texture) * 0.22f, -0.8f, 0.8f);
            }

            // Crossfade loop ends over 400 samples to guarantee zero click artifacts
            int fade = Mathf.Min(400, count / 8);
            for (int i = 0; i < fade; i++)
            {
                float u = i / (float)fade;
                float blended = Mathf.Lerp(samples[count - fade + i], samples[i], u);
                samples[i] = blended;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
