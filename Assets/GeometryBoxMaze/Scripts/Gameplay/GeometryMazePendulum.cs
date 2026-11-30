using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Swinging childhood metal Geometry-Box Compass/Divider pendulum hazard.
    /// Pivots smoothly around pivotPosition using a kinematic Rigidbody2D and deflects
    /// steel marbles on impact with a bright metallic clang and tactile haptic tick.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class GeometryMazePendulum : MonoBehaviour
    {
        private Rigidbody2D rb;
        private MazePendulumDefinition definition;
        private bool isConfigured;
        private float elapsed;
        private float lastHitTime = -10f;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        public void Initialize(MazePendulumDefinition def, Sprite compassSprite)
        {
            definition = def;
            if (definition.armLength < 0.5f) definition.armLength = 1.65f;
            if (definition.swingSpeed < 0.2f) definition.swingSpeed = 2.2f;

            isConfigured = true;
            elapsed = 0f;

            transform.localPosition = new Vector3(definition.pivotPosition.x, definition.pivotPosition.y, 0f);
            float startSwing = Mathf.Sin(definition.phaseOffsetDeg * Mathf.Deg2Rad) * definition.maxAngleDeg;
            transform.localRotation = Quaternion.Euler(0f, 0f, definition.baseRotationDeg + startSwing);

            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(0.22f, definition.armLength);
            col.offset = new Vector2(0f, -definition.armLength * 0.5f);

            // Compass_Pendulum.png: 96x256 @ 100 PPU -> hinge hub at v=0.88, tip at v=0.10 (span 0.78*2.56 = 1.9968 units)
            if (compassSprite != null)
            {
                GameObject armObj = new GameObject("CompassArmVisual");
                armObj.transform.SetParent(transform, false);

                float spriteHeightWorld = Mathf.Max(0.1f, compassSprite.bounds.size.y);
                float armSpanInSprite = spriteHeightWorld * 0.78f;
                float uniformScale = definition.armLength / armSpanInSprite;

                armObj.transform.localScale = new Vector3(uniformScale, uniformScale, 1f);
                armObj.transform.localPosition = new Vector3(0f, -0.38f * spriteHeightWorld * uniformScale, 0f);

                SpriteRenderer sr = armObj.AddComponent<SpriteRenderer>();
                sr.sprite = compassSprite;
                sr.sortingOrder = 7;
            }
        }

        private void FixedUpdate()
        {
            if (!isConfigured || rb == null) return;

            elapsed += Time.fixedDeltaTime;
            float phaseRad = definition.phaseOffsetDeg * Mathf.Deg2Rad;
            float swing = Mathf.Sin(elapsed * definition.swingSpeed + phaseRad) * definition.maxAngleDeg;
            rb.MoveRotation(definition.baseRotationDeg + swing);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            GeometryMazeBallController ball = collision.collider.GetComponent<GeometryMazeBallController>();
            if (ball == null || ball.IsFrozenOrTransitioning) return;

            if (Time.unscaledTime - lastHitTime > 0.08f)
            {
                lastHitTime = Time.unscaledTime;
                GeometryMazeAudio.PlayPendulumClang();
                GeometryMazeHaptics.TriggerMediumImpact();
            }
        }
    }
}
