using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// One-Way Set-Square Plastic Valve Gate inside the Geometry Box.
    /// Allows marbles rolling along transform.right to pass smoothly, while pushing back
    /// any marble attempting to cross in the reverse direction.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public class GeometryMazeOneWayGate : MonoBehaviour
    {
        private SpriteRenderer sr;
        private Color baseColor = new Color(0.24f, 0.92f, 0.64f, 0.42f);
        private float flashTimer;
        private float lastValveSfxTime = -10f;
        private GeometryMazeBallController.ColliderBallCache cache;

        public void Initialize(MazeOneWayGateDefinition def, Sprite chevronOrWallSprite)
        {
            transform.localPosition = new Vector3(def.position.x, def.position.y, -0.02f);
            transform.localRotation = Quaternion.Euler(0f, 0f, def.rotationDeg);

            sr = GetComponent<SpriteRenderer>();
            Sprite gateSpr = chevronOrWallSprite != null ? chevronOrWallSprite : GeometryMazeRuntimeSprites.GetOneWayGateSprite();
            if (gateSpr != null)
            {
                sr.sprite = gateSpr;
                sr.drawMode = SpriteDrawMode.Sliced;
                sr.size = def.size;
            }
            baseColor = chevronOrWallSprite != null ? new Color(1f, 1f, 1f, 0.92f) : new Color(0.24f, 0.92f, 0.64f, 0.42f);
            sr.color = baseColor;
            sr.sortingOrder = 4;

            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.size = def.size;
            col.isTrigger = true;
        }

        private void Update()
        {
            if (sr == null) return;
            if (flashTimer > 0f)
            {
                flashTimer = Mathf.Max(0f, flashTimer - Time.unscaledDeltaTime);
                sr.color = Color.Lerp(baseColor, new Color(1f, 0.36f, 0.38f, 0.72f), flashTimer / 0.25f);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            GeometryMazeBallController ball = cache.Resolve(other);
            if (ball == null || ball.IsFrozenOrTransitioning || ball.IsHopping) return;

            Rigidbody2D ballRb = ball.AttachedRigidbody;
            if (ballRb == null) return;

            Vector2 allowDir = transform.right;
            Vector2 relPos = (Vector2)(ball.transform.position - transform.position);
            float forwardSigned = Vector2.Dot(relPos, allowDir);
            float velAlong = Vector2.Dot(ballRb.linearVelocity, allowDir);

            // If ball enters from the front side moving backward (against arrow), repel cleanly
            if (forwardSigned > 0.04f && velAlong < -0.15f)
            {
                ballRb.linearVelocity = Vector2.Reflect(ballRb.linearVelocity, allowDir) * 0.65f;
                ball.AddExternalForce(allowDir * 24f);
                flashTimer = 0.25f;
                if (Time.unscaledTime - lastValveSfxTime > 0.26f)
                {
                    lastValveSfxTime = Time.unscaledTime;
                    GeometryMazeAudio.PlayOneWayValve(blocked: true);
                }
            }
            else if (velAlong >= 0f)
            {
                ball.AddExternalForce(allowDir * 10f);
                if (velAlong > 0.45f && Time.unscaledTime - lastValveSfxTime > 0.65f)
                {
                    lastValveSfxTime = Time.unscaledTime;
                    GeometryMazeAudio.PlayOneWayValve(blocked: false);
                }
            }
        }
    }
}
