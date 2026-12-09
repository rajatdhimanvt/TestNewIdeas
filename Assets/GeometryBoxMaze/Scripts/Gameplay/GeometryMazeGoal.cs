using System;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Finish target dimple cup in the Geometry Box Maze.
    /// Renders an emerald rotating vortex halo + subtle magnetic rim suction,
    /// and flashes golden celebratory rings upon capture.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public class GeometryMazeGoal : MonoBehaviour
    {
        [SerializeField] private Transform pulseRing;
        private Transform vortexRing;
        private SpriteRenderer pulseRingRenderer;
        private SpriteRenderer vortexRenderer;
        private float goalRadius = 0.50f;
        private int expectedBallIndex = -1;
        private float lastMismatchTime = -10f;
        private Action<GeometryMazeBallController, Vector3> onGoalReached;
        private bool completed;
        private bool isPullingBall;
        private bool wasPullingLastFrame;
        private float suctionGlowBlend;
        private float captureFlashTimer;
        private Color basePulseColor;
        private Color baseVortexColor;
        private GeometryMazeBallController.ColliderBallCache ballCache;

        public bool IsCompleted => completed;
        public int ExpectedBallIndex => expectedBallIndex;

        public void Initialize(
            float radius,
            Sprite ringSprite,
            Action<GeometryMazeBallController, Vector3> goalCallback,
            int requiredBallIndex = -1)
        {
            goalRadius = Mathf.Max(0.32f, radius);
            expectedBallIndex = requiredBallIndex;
            onGoalReached = goalCallback;
            completed = false;
            isPullingBall = false;
            wasPullingLastFrame = false;
            suctionGlowBlend = 0f;
            captureFlashTimer = 0f;

            float scale = (goalRadius * 2f) / 1.24f;
            transform.localScale = new Vector3(scale, scale, 1f);

            CircleCollider2D col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = scale > 0.01f ? ((goalRadius * 2.10f) / scale) : 1.15f;

            Sprite dotted = GeometryMazeRuntimeSprites.GetDottedRingSprite();

            basePulseColor = expectedBallIndex == 0
                ? new Color(0.20f, 0.72f, 1f, 0.72f)
                : (expectedBallIndex == 1 ? new Color(1f, 0.74f, 0.16f, 0.78f) : new Color(0.25f, 1f, 0.55f, 0.45f));
            baseVortexColor = expectedBallIndex == 0
                ? new Color(0.22f, 0.78f, 1f, 0.84f)
                : (expectedBallIndex == 1 ? new Color(1f, 0.78f, 0.22f, 0.88f) : new Color(0.22f, 0.96f, 0.62f, 0.65f));

            if (pulseRing == null)
            {
                Transform existing = transform.Find("PulseRing");
                if (existing != null) pulseRing = existing;
            }

            if (pulseRing == null && (ringSprite != null || dotted != null))
            {
                GameObject ringObj = new GameObject("PulseRing");
                ringObj.transform.SetParent(transform, false);
                ringObj.transform.localPosition = Vector3.zero;
                SpriteRenderer sr = ringObj.AddComponent<SpriteRenderer>();
                sr.sprite = ringSprite != null ? ringSprite : dotted;
                sr.color = basePulseColor;
                sr.sortingOrder = 5;
                pulseRing = ringObj.transform;
                pulseRingRenderer = sr;
            }
            else if (pulseRing != null)
            {
                pulseRingRenderer = pulseRing.GetComponent<SpriteRenderer>();
                if (pulseRingRenderer != null) pulseRingRenderer.color = basePulseColor;
            }

            if (vortexRing == null && dotted != null)
            {
                GameObject vObj = new GameObject("VortexSwirlRing");
                vObj.transform.SetParent(transform, false);
                vObj.transform.localPosition = Vector3.zero;
                vObj.transform.localScale = new Vector3(1.28f, 1.28f, 1f);
                vortexRenderer = vObj.AddComponent<SpriteRenderer>();
                vortexRenderer.sprite = dotted;
                vortexRenderer.color = baseVortexColor;
                vortexRenderer.sortingOrder = 5;
                vortexRing = vObj.transform;
            }
            else if (vortexRenderer != null)
            {
                vortexRenderer.color = baseVortexColor;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            suctionGlowBlend = Mathf.MoveTowards(suctionGlowBlend, isPullingBall ? 1f : 0f, dt * 6f);
            if (isPullingBall && !wasPullingLastFrame)
            {
                GeometryMazeAudio.PlayGoalSuction();
            }
            wasPullingLastFrame = isPullingBall;
            isPullingBall = false;

            if (captureFlashTimer > 0f)
            {
                captureFlashTimer = Mathf.Max(0f, captureFlashTimer - dt);
                float u = 1f - (captureFlashTimer / 0.45f);
                if (pulseRing != null)
                {
                    float burstScale = Mathf.Lerp(1.18f, 1.85f, 1f - Mathf.Pow(1f - u, 2f));
                    pulseRing.localScale = new Vector3(burstScale, burstScale, 1f);
                }
                if (pulseRingRenderer != null)
                {
                    Color fc = new Color(1f, 0.90f, 0.30f, Mathf.Lerp(0.88f, 0.25f, u));
                    pulseRingRenderer.color = fc;
                }
            }
            else if (pulseRing != null && !completed)
            {
                float idlePulse = 1.15f + Mathf.PingPong(Time.unscaledTime * 0.75f, 0.35f);
                float suctionTighten = Mathf.Lerp(idlePulse, 1.04f + Mathf.Sin(Time.unscaledTime * 10f) * 0.08f, suctionGlowBlend);
                pulseRing.localScale = new Vector3(suctionTighten, suctionTighten, 1f);
                if (pulseRingRenderer != null)
                {
                    pulseRingRenderer.color = Color.Lerp(basePulseColor, new Color(0.32f, 1f, 0.72f, 0.88f), suctionGlowBlend * 0.65f);
                }
            }
            if (vortexRing != null)
            {
                float spinRate = completed ? 240f : Mathf.Lerp(72f, 165f, suctionGlowBlend);
                vortexRing.Rotate(0f, 0f, spinRate * dt);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            GeometryMazeBallController ball = ballCache.Resolve(other);
            if (ball == null || ball.IsFrozenOrTransitioning) return;

            Vector2 toCenter = (Vector2)(transform.position - ball.transform.position);
            float sqrDist = toCenter.sqrMagnitude;
            float rejectR = goalRadius * 1.28f;

            if (completed)
            {
                if (sqrDist > 0.0001f && sqrDist <= rejectR * rejectR)
                {
                    float dist = Mathf.Sqrt(sqrDist);
                    ball.AddExternalForce((-toCenter / dist) * 14f);
                }
                if (sqrDist <= rejectR * rejectR && Time.unscaledTime - lastMismatchTime > 1.5f)
                {
                    lastMismatchTime = Time.unscaledTime;
                    GeometryMazeWorldPopup.Show(transform.position + Vector3.up * 0.45f, "POCKET FULL!", new Color(1f, 0.84f, 0.28f, 1f), 0.78f, 0.85f);
                }
                return;
            }

            float captureR = goalRadius * 0.82f;
            float outerPullR = goalRadius * 2.08f;

            if (expectedBallIndex >= 0 && ball.BallIndex != expectedBallIndex)
            {
                if (sqrDist <= rejectR * rejectR)
                {
                    if (sqrDist > 0.0001f)
                    {
                        float dist = Mathf.Sqrt(sqrDist);
                        ball.AddExternalForce((-toCenter / dist) * 16f);
                    }
                    if (Time.unscaledTime - lastMismatchTime > 1.4f)
                    {
                        lastMismatchTime = Time.unscaledTime;
                        string needed = expectedBallIndex == 0 ? "BLUE BALL ONLY!" : "GOLD BALL ONLY!";
                        Color msgCol = expectedBallIndex == 0 ? new Color(0.32f, 0.82f, 1f, 1f) : new Color(1f, 0.80f, 0.24f, 1f);
                        GeometryMazeWorldPopup.Show(transform.position + Vector3.up * 0.45f, needed, msgCol, 0.85f, 0.90f);
                    }
                }
                return;
            }

            // Smooth inverse-falloff magnetic pocket suction + cup rim damping
            if (sqrDist > 0.0001f)
            {
                float dist = Mathf.Sqrt(sqrDist);
                if (dist <= outerPullR)
                {
                    isPullingBall = true;
                    float pull01 = 1f - Mathf.Clamp01((dist - captureR) / Mathf.Max(0.05f, outerPullR - captureR));
                    float pullStrength = Mathf.Lerp(4.2f, 13.5f, pull01 * pull01);
                    if (ball.IsHopping) pullStrength *= 0.45f;
                    float spdMult = Mathf.Lerp(0.94f, 0.72f, pull01);
                    float dragMult = Mathf.Lerp(1.12f, 1.85f, pull01);
                    ball.ApplySurfaceModifiers(speedMultiplier: spdMult, dragMultiplier: dragMult, boostForce: (toCenter / dist) * pullStrength);
                }
            }

            if (sqrDist <= captureR * captureR)
            {
                completed = true;
                isPullingBall = false;
                captureFlashTimer = 0.45f;
                if (vortexRenderer != null) vortexRenderer.color = new Color(1f, 0.92f, 0.32f, 0.92f);
                onGoalReached?.Invoke(ball, transform.position);
            }
        }
    }
}
