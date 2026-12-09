using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Records the primary marble's path at 10Hz during Campaign runs and replays a
    /// translucent cyan holographic Ghost Marble of the player's Best Time run.
    /// </summary>
    public class GeometryMazeGhostRunner : MonoBehaviour
    {
        private const string PREF_GHOST_PREFIX = "GeometryMaze_GhostPath_L";
        private const string PREF_DAILY_GHOST_PREFIX = "GeometryMaze_GhostDaily_";
        private const float SAMPLE_INTERVAL = 0.10f;
        private const int MAX_SAMPLES = 650;

        private readonly List<Vector2> recordSamples = new List<Vector2>(256);
        private Vector2[] playbackSamples;

        private GameObject ghostObj;
        private Transform ghostTf;
        private SpriteRenderer ghostSr;

        private int activeLevelNumber;
        private string activeDailyKey;
        private bool isRecording;
        private float sampleTimer;
        private Transform trackedBall;

        public bool HasPlayback => playbackSamples != null && playbackSamples.Length >= 2;

        public void BeginRun(int levelNumber, Transform ballTransform, Transform boardParent, Sprite ballSprite, float ballRadius)
        {
            activeDailyKey = string.Empty;
            BeginRunInternal(levelNumber, string.Empty, ballTransform, boardParent, ballSprite, ballRadius);
        }

        public void BeginDailyRun(string dailyUtcKey, Transform ballTransform, Transform boardParent, Sprite ballSprite, float ballRadius)
        {
            BeginRunInternal(0, dailyUtcKey ?? string.Empty, ballTransform, boardParent, ballSprite, ballRadius);
        }

        private void BeginRunInternal(int levelNumber, string dailyKey, Transform ballTransform, Transform boardParent, Sprite ballSprite, float ballRadius)
        {
            ClearGhostVisual();
            recordSamples.Clear();
            activeLevelNumber = levelNumber;
            activeDailyKey = dailyKey;
            trackedBall = ballTransform;
            sampleTimer = 0f;
            isRecording = (levelNumber > 0 || !string.IsNullOrEmpty(dailyKey)) && ballTransform != null;

            if (isRecording)
            {
                recordSamples.Add(new Vector2(ballTransform.localPosition.x, ballTransform.localPosition.y));
            }

            string storageKey = GetStorageKey(levelNumber, dailyKey);
            playbackSamples = !string.IsNullOrEmpty(storageKey) ? LoadPathByKey(storageKey) : null;
            if (HasPlayback && boardParent != null && ballSprite != null)
            {
                ghostObj = new GameObject("BestTimeGhostMarble");
                ghostObj.transform.SetParent(boardParent, false);
                float diamScale = (Mathf.Clamp(ballRadius, 0.16f, 0.45f) * 2f) / 1.24f;
                ghostObj.transform.localScale = new Vector3(diamScale, diamScale, 1f);
                ghostObj.transform.localPosition = new Vector3(playbackSamples[0].x, playbackSamples[0].y, -0.06f);
                ghostTf = ghostObj.transform;

                ghostSr = ghostObj.AddComponent<SpriteRenderer>();
                ghostSr.sprite = ballSprite;
                ghostSr.color = new Color(0.28f, 0.90f, 1.0f, 0.36f);
                ghostSr.sortingOrder = 5;
            }
        }

        public void Tick(float levelElapsedTime)
        {
            if (isRecording && trackedBall != null && recordSamples.Count < MAX_SAMPLES)
            {
                sampleTimer += Time.deltaTime;
                while (sampleTimer >= SAMPLE_INTERVAL && recordSamples.Count < MAX_SAMPLES)
                {
                    sampleTimer -= SAMPLE_INTERVAL;
                    recordSamples.Add(new Vector2(trackedBall.localPosition.x, trackedBall.localPosition.y));
                }
            }

            if (HasPlayback && ghostTf != null)
            {
                float fIndex = Mathf.Max(0f, levelElapsedTime) / SAMPLE_INTERVAL;
                int i0 = Mathf.Min(playbackSamples.Length - 1, Mathf.FloorToInt(fIndex));
                int i1 = Mathf.Min(playbackSamples.Length - 1, i0 + 1);
                float frac = Mathf.Clamp01(fIndex - i0);
                Vector2 p = Vector2.Lerp(playbackSamples[i0], playbackSamples[i1], frac);
                ghostTf.localPosition = new Vector3(p.x, p.y, -0.06f);

                if (ghostSr != null)
                {
                    bool finished = i0 >= playbackSamples.Length - 1;
                    float alpha = finished ? 0.14f : (0.30f + Mathf.Sin(Time.unscaledTime * 6f) * 0.08f);
                    ghostSr.color = new Color(0.28f, 0.90f, 1f, alpha);
                }
            }
        }

        public void CompleteRunAndSaveIfBest(float finalTime)
        {
            isRecording = false;
            if (recordSamples.Count < 2) return;

            string storageKey = GetStorageKey(activeLevelNumber, activeDailyKey);
            if (string.IsNullOrEmpty(storageKey)) return;

            float prevBest = !string.IsNullOrEmpty(activeDailyKey)
                ? GeometryMazeProgress.GetTodayDailyBestTime()
                : GeometryMazeProgress.GetBestTime(activeLevelNumber);

            if (prevBest <= 0.01f || finalTime <= prevBest + 0.02f)
            {
                if (trackedBall != null)
                {
                    recordSamples.Add(new Vector2(trackedBall.localPosition.x, trackedBall.localPosition.y));
                }
                SavePathByKey(storageKey, recordSamples);
            }
        }

        public void StopAndClear()
        {
            isRecording = false;
            activeDailyKey = string.Empty;
            trackedBall = null;
            playbackSamples = null;
            ClearGhostVisual();
        }

        private void ClearGhostVisual()
        {
            if (ghostObj != null)
            {
                Destroy(ghostObj);
                ghostObj = null;
            }
            ghostTf = null;
            ghostSr = null;
        }

        private static string GetStorageKey(int levelNumber, string dailyKey)
        {
            if (!string.IsNullOrEmpty(dailyKey)) return PREF_DAILY_GHOST_PREFIX + dailyKey;
            if (levelNumber > 0) return PREF_GHOST_PREFIX + levelNumber;
            return string.Empty;
        }

        private static void SavePathByKey(string key, List<Vector2> samples)
        {
            int count = samples.Count;
            byte[] bytes = new byte[count * 8];
            for (int i = 0; i < count; i++)
            {
                Buffer.BlockCopy(BitConverter.GetBytes(samples[i].x), 0, bytes, i * 8, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(samples[i].y), 0, bytes, i * 8 + 4, 4);
            }
            PlayerPrefs.SetString(key, Convert.ToBase64String(bytes));
            PlayerPrefs.Save();
        }

        private static Vector2[] LoadPathByKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            string raw = PlayerPrefs.GetString(key, string.Empty);
            if (string.IsNullOrEmpty(raw)) return null;

            try
            {
                byte[] bytes = Convert.FromBase64String(raw);
                if (bytes.Length < 16 || (bytes.Length % 8) != 0) return null;
                int count = bytes.Length / 8;
                Vector2[] arr = new Vector2[count];
                for (int i = 0; i < count; i++)
                {
                    float x = BitConverter.ToSingle(bytes, i * 8);
                    float y = BitConverter.ToSingle(bytes, i * 8 + 4);
                    arr[i] = new Vector2(x, y);
                }
                return arr;
            }
            catch
            {
                return null;
            }
        }
    }
}
