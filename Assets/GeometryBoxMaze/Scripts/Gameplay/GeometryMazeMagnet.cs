using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Horseshoe Bar Magnet tile inside the Geometry Box Maze.
    /// Applies smooth inverse-distance magnetic pull (or push if negative strength)
    /// to passing chrome marbles and glows brighter while actively pulling.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public class GeometryMazeMagnet : MonoBehaviour
    {
        private MazeMagnetDefinition definition;
        private SpriteRenderer auraRenderer;
        private Transform auraTransform;
        private Color baseAuraColor;
        private bool isPullingFrame;
        private bool isPullingNow;
        private float glowBlend;
        private GeometryMazeBallController.ColliderBallCache ballCache;

        public void Initialize(MazeMagnetDefinition def, Sprite magnetSprite, Sprite auraSprite)
        {
            definition = def;
            if (definition.radius < 0.6f) definition.radius = 2.0f;

            const float tileScale = 0.62f;
            transform.localScale = new Vector3(tileScale, tileScale, 1f);

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (magnetSprite != null)
            {
                sr.sprite = magnetSprite;
            }
            sr.color = Color.white;
            sr.sortingOrder = 5;

            CircleCollider2D col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = definition.radius / tileScale;

            if (auraSprite != null)
            {
                GameObject auraObj = new GameObject("MagneticFieldAura");
                auraObj.transform.SetParent(transform, false);
                auraTransform = auraObj.transform;
                float auraScale = (definition.radius * 2f) / (1.24f * tileScale);
                auraTransform.localScale = new Vector3(auraScale, auraScale, 1f);

                auraRenderer = auraObj.AddComponent<SpriteRenderer>();
                auraRenderer.sprite = auraSprite;
                baseAuraColor = definition.pullStrength >= 0f
                    ? new Color(0.96f, 0.28f, 0.36f, 0.16f)
                    : new Color(0.24f, 0.65f, 1.0f, 0.16f);
                auraRenderer.color = baseAuraColor;
                auraRenderer.sortingOrder = 2;
            }
        }

        private void Update()
        {
            glowBlend = Mathf.MoveTowards(glowBlend, isPullingNow ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            if (auraRenderer != null && auraTransform != null)
            {
                float wave = 1f + Mathf.Sin(Time.unscaledTime * (isPullingNow ? 6.5f : 2.6f)) * 0.06f;
                float baseScale = (definition.radius * 2f) / (1.24f * 0.62f);
                auraTransform.localScale = new Vector3(baseScale * wave, baseScale * wave, 1f);

                Color c = baseAuraColor;
                c.a = Mathf.Lerp(0.14f, 0.34f, glowBlend) + Mathf.Sin(Time.unscaledTime * 3f) * 0.03f;
                auraRenderer.color = c;
            }
        }

        private void FixedUpdate()
        {
            isPullingNow = isPullingFrame;
            isPullingFrame = false;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            GeometryMazeBallController ball = ballCache.Resolve(other);
            if (ball == null || ball.IsFrozenOrTransitioning) return;

            Vector2 toMagnet = (Vector2)(transform.position - ball.transform.position);
            float dist = toMagnet.magnitude;
            if (dist < 0.04f) return;

            float normDist = Mathf.Clamp01(dist / Mathf.Max(0.25f, definition.radius));
            float factor = Mathf.Lerp(1.18f, 0.35f, normDist);
            ball.AddExternalForce(toMagnet.normalized * (definition.pullStrength * factor));
            isPullingFrame = true;
        }
    }
}
