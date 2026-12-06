using System;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Represents a sunken pit hole inside the Geometry Box tray.
    /// Applies a slight realistic edge-lip pull near the rim, flashes a pulsing crimson danger rim
    /// when a marble approaches, and captures the ball inside the core.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public class GeometryMazeHole : MonoBehaviour
    {
        private float holeWorldRadius = 0.42f;
        private Action<GeometryMazeBallController, Vector3> onBallCaptured;
        private bool triggered;
        private float dangerGlow;
        private SpriteRenderer dangerRimRenderer;
        private Transform dangerRimTf;
        private GeometryMazeBallController.ColliderBallCache ballCache;

        public float HoleWorldRadius => holeWorldRadius;

        public void Initialize(float radius, Action<GeometryMazeBallController, Vector3> captureCallback, Sprite dangerSprite = null)
        {
            holeWorldRadius = Mathf.Max(0.22f, radius);
            onBallCaptured = captureCallback;
            triggered = false;
            dangerGlow = 0f;

            float scale = (holeWorldRadius * 2f) / 1.24f;
            transform.localScale = new Vector3(scale, scale, 1f);

            CircleCollider2D col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = scale > 0.01f ? ((holeWorldRadius * 1.1f) / scale) : 0.62f;

            if (dangerRimTf == null)
            {
                GameObject rim = new GameObject("HoleDangerRim");
                rim.transform.SetParent(transform, false);
                rim.transform.localPosition = Vector3.zero;
                rim.transform.localScale = new Vector3(1.36f, 1.36f, 1f);
                dangerRimTf = rim.transform;
                dangerRimRenderer = rim.AddComponent<SpriteRenderer>();
                dangerRimRenderer.sprite = dangerSprite != null ? dangerSprite : GeometryMazeRuntimeSprites.GetDottedRingSprite();
                dangerRimRenderer.color = new Color(1f, 0.24f, 0.26f, 0f);
                dangerRimRenderer.sortingOrder = 4;
            }
        }

        public void ResetTrigger()
        {
            triggered = false;
            dangerGlow = 0f;
        }

        public void NotifyBallDangerProximity()
        {
            dangerGlow = 1f;
        }

        private void Update()
        {
            if (dangerRimRenderer == null || dangerRimTf == null) return;
            dangerGlow = Mathf.MoveTowards(dangerGlow, 0f, Time.unscaledDeltaTime * 3.5f);
            float pulse = dangerGlow > 0.01f ? (1.32f + Mathf.Sin(Time.unscaledTime * 16f) * 0.12f) : 1.32f;
            dangerRimTf.localScale = new Vector3(pulse, pulse, 1f);
            dangerRimRenderer.color = new Color(1f, 0.24f, 0.28f, dangerGlow * 0.85f);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (triggered) return;

            GeometryMazeBallController ball = ballCache.Resolve(other);
            if (ball == null || ball.IsFrozenOrTransitioning || ball.HasHoleImmunity) return;

            Vector2 toHole = (Vector2)(transform.position - ball.transform.position);
            float sqrDist = toHole.sqrMagnitude;
            float rimLimit = holeWorldRadius * 0.66f;
            float captureLimit = holeWorldRadius * 0.42f;

            if (sqrDist < rimLimit * rimLimit && sqrDist > 0.000001f)
            {
                Rigidbody2D ballRb = ball.AttachedRigidbody;
                if (ballRb != null)
                {
                    float invDist = 1f / Mathf.Sqrt(sqrDist);
                    ballRb.AddForce(toHole * (3.2f * invDist), ForceMode2D.Force);
                }
            }

            if (sqrDist <= captureLimit * captureLimit)
            {
                triggered = true;
                onBallCaptured?.Invoke(ball, transform.position);
            }
        }
    }
}
