using System;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Represents a sunken pit hole inside the Geometry Box tray.
    /// Applies a slight realistic edge-lip pull near the rim and triggers ball capture
    /// once the ball's center crosses into the hole core.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public class GeometryMazeHole : MonoBehaviour
    {
        private float holeWorldRadius = 0.42f;
        private Action<GeometryMazeBallController, Vector3> onBallCaptured;
        private bool triggered;
        private GeometryMazeBallController.ColliderBallCache ballCache;

        public float HoleWorldRadius => holeWorldRadius;

        public void Initialize(float radius, Action<GeometryMazeBallController, Vector3> captureCallback)
        {
            holeWorldRadius = Mathf.Max(0.22f, radius);
            onBallCaptured = captureCallback;
            triggered = false;

            // Hole_Pit.png is 128px @ 100 PPU (~1.24 unit circle)
            float scale = (holeWorldRadius * 2f) / 1.24f;
            transform.localScale = new Vector3(scale, scale, 1f);

            CircleCollider2D col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = scale > 0.01f ? ((holeWorldRadius * 1.1f) / scale) : 0.62f;
        }

        public void ResetTrigger()
        {
            triggered = false;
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

            // Subtle natural rim dip: only gently pulls when ball genuinely tips over the inner lip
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
