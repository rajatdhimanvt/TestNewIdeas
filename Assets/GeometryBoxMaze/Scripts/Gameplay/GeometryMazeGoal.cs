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
        private Action<GeometryMazeBallController, Vector3> onGoalReached;
        private bool completed;
        private GeometryMazeBallController.ColliderBallCache ballCache;

        public void Initialize(float radius, Sprite ringSprite, Action<GeometryMazeBallController, Vector3> goalCallback)
        {
            goalRadius = Mathf.Max(0.32f, radius);
            onGoalReached = goalCallback;
            completed = false;

            float scale = (goalRadius * 2f) / 1.24f;
            transform.localScale = new Vector3(scale, scale, 1f);

            CircleCollider2D col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = scale > 0.01f ? ((goalRadius * 1.25f) / scale) : 0.72f;

            Sprite dotted = GeometryMazeRuntimeSprites.GetDottedRingSprite();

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
                sr.color = new Color(0.25f, 1f, 0.55f, 0.45f);
                sr.sortingOrder = 5;
                pulseRing = ringObj.transform;
                pulseRingRenderer = sr;
            }
            else if (pulseRing != null)
            {
                pulseRingRenderer = pulseRing.GetComponent<SpriteRenderer>();
            }

            if (vortexRing == null && dotted != null)
            {
                GameObject vObj = new GameObject("VortexSwirlRing");
                vObj.transform.SetParent(transform, false);
                vObj.transform.localPosition = Vector3.zero;
                vObj.transform.localScale = new Vector3(1.28f, 1.28f, 1f);
                vortexRenderer = vObj.AddComponent<SpriteRenderer>();
                vortexRenderer.sprite = dotted;
                vortexRenderer.color = new Color(0.22f, 0.96f, 0.62f, 0.65f);
                vortexRenderer.sortingOrder = 5;
                vortexRing = vObj.transform;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (pulseRing != null && !completed)
            {
                float s = 1.15f + Mathf.PingPong(Time.unscaledTime * 0.75f, 0.35f);
                pulseRing.localScale = new Vector3(s, s, 1f);
            }
            if (vortexRing != null)
            {
                vortexRing.Rotate(0f, 0f, (completed ? 220f : 72f) * dt);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (completed) return;

            GeometryMazeBallController ball = ballCache.Resolve(other);
            if (ball == null || ball.IsFrozenOrTransitioning) return;

            Vector2 toCenter = (Vector2)(transform.position - ball.transform.position);
            float sqrDist = toCenter.sqrMagnitude;
            float captureR = goalRadius * 0.80f;

            // Gentle suction near cup lip so clean approaches seat neatly in pocket
            if (sqrDist > 0.0001f)
            {
                float dist = Mathf.Sqrt(sqrDist);
                ball.AddExternalForce((toCenter / dist) * 6.5f);
            }

            if (sqrDist <= captureR * captureR)
            {
                completed = true;
                if (pulseRing != null) pulseRing.localScale = new Vector3(1.25f, 1.25f, 1f);
                if (pulseRingRenderer != null) pulseRingRenderer.color = new Color(1f, 0.88f, 0.25f, 0.68f);
                if (vortexRenderer != null) vortexRenderer.color = new Color(1f, 0.92f, 0.32f, 0.90f);
                onGoalReached?.Invoke(ball, transform.position);
            }
        }
    }
}
