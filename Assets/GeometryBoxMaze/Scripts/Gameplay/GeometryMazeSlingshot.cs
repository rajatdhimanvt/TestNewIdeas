using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Elastic Rubber-Band Slingshot / Pit-Jump Catapult stretched between two brass pins.
    /// Supports both 45-degree Bank-Shot Pinball rebounds and unidirectional Forward Pit-Jump Catapults,
    /// and cleanly lets airborne hopping marbles vault over it.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class GeometryMazeSlingshot : MonoBehaviour
    {
        private LineRenderer bandLine;
        private Vector3 localA;
        private Vector3 localB;
        private Vector3 localMid;
        private float launchForce = 11.5f;
        private bool isPitJumpCatapult;
        private float stretchTimer;
        private Vector3 stretchOffset;
        private float lastLaunchTime = -10f;
        private GeometryMazeBallController.ColliderBallCache cache;

        public void Initialize(MazeSlingshotDefinition def, Sprite pinSprite)
        {
            launchForce = def.launchForce > 1f ? def.launchForce : 11.5f;
            isPitJumpCatapult = def.isPitJumpCatapult;

            Vector2 center = (def.anchorA + def.anchorB) * 0.5f;
            Vector2 span = def.anchorB - def.anchorA;
            float len = Mathf.Max(0.42f, span.magnitude);
            float angleDeg = Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg;

            transform.localPosition = new Vector3(center.x, center.y, -0.04f);
            transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

            localA = new Vector3(-len * 0.5f, 0f, 0f);
            localB = new Vector3(len * 0.5f, 0f, 0f);
            localMid = Vector3.zero;

            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(len, isPitJumpCatapult ? 0.30f : 0.24f);

            bandLine = gameObject.AddComponent<LineRenderer>();
            bandLine.useWorldSpace = false;
            bandLine.positionCount = 3;
            bandLine.startWidth = isPitJumpCatapult ? 0.095f : 0.080f;
            bandLine.endWidth = isPitJumpCatapult ? 0.095f : 0.080f;
            bandLine.numCapVertices = 4;
            bandLine.sortingOrder = 7;
            Shader s = Shader.Find("Sprites/Default");
            if (s != null) bandLine.material = new Material(s);
            Color bandCol = isPitJumpCatapult
                ? new Color(0.18f, 0.88f, 1.0f, 0.96f)
                : new Color(1f, 0.34f, 0.52f, 0.96f);
            bandLine.startColor = bandCol;
            bandLine.endColor = bandCol;
            bandLine.SetPosition(0, localA);
            bandLine.SetPosition(1, localMid);
            bandLine.SetPosition(2, localB);

            if (pinSprite != null)
            {
                SpawnPinCap("PinA", localA, pinSprite);
                SpawnPinCap("PinB", localB, pinSprite);
            }
        }

        private void SpawnPinCap(string pinName, Vector3 pos, Sprite spr)
        {
            GameObject p = new GameObject(pinName);
            p.transform.SetParent(transform, false);
            p.transform.localPosition = pos;
            p.transform.localScale = new Vector3(0.30f, 0.30f, 1f);
            SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingOrder = 8;
        }

        private void Update()
        {
            if (bandLine == null) return;
            if (stretchTimer > 0f)
            {
                stretchTimer = Mathf.Max(0f, stretchTimer - Time.unscaledDeltaTime);
                float u = 1f - (stretchTimer / 0.28f);
                float vib = Mathf.Sin(u * Mathf.PI * 3f) * (1f - u);
                bandLine.SetPosition(1, stretchOffset * vib);
            }
            else
            {
                bandLine.SetPosition(1, Vector3.zero);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Time.unscaledTime - lastLaunchTime < 0.28f) return;
            GeometryMazeBallController ball = cache.Resolve(other);
            if (ball == null || ball.IsFrozenOrTransitioning || ball.IsHopping) return;

            Rigidbody2D ballRb = ball.AttachedRigidbody;
            if (ballRb == null) return;

            lastLaunchTime = Time.unscaledTime;
            Vector2 vel = ballRb.linearVelocity;
            Vector2 localVel = transform.InverseTransformDirection(vel);
            Vector2 localBall = transform.InverseTransformPoint(ball.transform.position);

            Vector2 launchWorld;
            float stretchSign;

            if (isPitJumpCatapult)
            {
                // Deliberate Catapult: boost cleanly forward in approach direction + temporary pit immunity
                float dirSign = Mathf.Abs(localVel.y) > 0.20f ? Mathf.Sign(localVel.y) : (localBall.y <= 0f ? 1f : -1f);
                Vector2 pushLocal = new Vector2(localVel.x * 0.28f, dirSign).normalized;
                launchWorld = transform.TransformDirection(pushLocal).normalized;
                stretchSign = -dirSign;
                ball.GrantHoleImmunity(0.45f);
            }
            else
            {
                // Bank-Shot Pinball: reflect cleanly off normal so 45-deg corners redirect smoothly instead of blocking
                float normalSign = localBall.y >= 0f ? 1f : -1f;
                Vector2 normalWorld = transform.TransformDirection(new Vector2(0f, normalSign)).normalized;
                if (vel.sqrMagnitude > 0.25f && Vector2.Dot(vel, normalWorld) < -0.05f)
                {
                    launchWorld = Vector2.Reflect(vel.normalized, normalWorld).normalized;
                }
                else
                {
                    launchWorld = normalWorld;
                }
                stretchSign = -normalSign;
            }

            ballRb.linearVelocity = launchWorld * launchForce;
            stretchOffset = new Vector3(0f, stretchSign * 0.26f, 0f);
            stretchTimer = 0.28f;

            GeometryMazeAudio.PlaySlingshotTwang();
            GeometryMazeHaptics.TriggerMediumImpact();
            Color sparkCol = isPitJumpCatapult
                ? new Color(0.28f, 0.92f, 1.0f, 1f)
                : new Color(1f, 0.42f, 0.62f, 1f);
            ball.SpawnSparksBurst(ball.transform.position, sparkCol, 7);
        }
    }
}
