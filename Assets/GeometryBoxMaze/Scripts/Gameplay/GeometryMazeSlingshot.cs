using System.Collections;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Elastic Rubber-Band Slingshot stretched between two brass pins inside the Geometry Box.
    /// Deflects visually when struck and launches marbles along the perpendicular direction.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class GeometryMazeSlingshot : MonoBehaviour
    {
        private LineRenderer bandLine;
        private Vector3 localA;
        private Vector3 localB;
        private Vector3 localMid;
        private float launchForce = 11.5f;
        private float stretchTimer;
        private Vector3 stretchOffset;
        private float lastLaunchTime = -10f;
        private GeometryMazeBallController.ColliderBallCache cache;

        public void Initialize(MazeSlingshotDefinition def, Sprite pinSprite)
        {
            launchForce = def.launchForce > 1f ? def.launchForce : 11.5f;

            Vector2 center = (def.anchorA + def.anchorB) * 0.5f;
            Vector2 span = def.anchorB - def.anchorA;
            float len = Mathf.Max(0.45f, span.magnitude);
            float angleDeg = Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg;

            transform.localPosition = new Vector3(center.x, center.y, -0.04f);
            transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

            localA = new Vector3(-len * 0.5f, 0f, 0f);
            localB = new Vector3(len * 0.5f, 0f, 0f);
            localMid = Vector3.zero;

            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(len, 0.34f);

            bandLine = gameObject.AddComponent<LineRenderer>();
            bandLine.useWorldSpace = false;
            bandLine.positionCount = 3;
            bandLine.startWidth = 0.085f;
            bandLine.endWidth = 0.085f;
            bandLine.numCapVertices = 4;
            bandLine.sortingOrder = 7;
            Shader s = Shader.Find("Sprites/Default");
            if (s != null) bandLine.material = new Material(s);
            Color bandCol = new Color(1f, 0.34f, 0.52f, 0.96f);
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
            p.transform.localScale = new Vector3(0.32f, 0.32f, 1f);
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
            if (Time.unscaledTime - lastLaunchTime < 0.24f) return;
            GeometryMazeBallController ball = cache.Resolve(other);
            if (ball == null || ball.IsFrozenOrTransitioning) return;

            Rigidbody2D ballRb = ball.AttachedRigidbody;
            if (ballRb == null) return;

            lastLaunchTime = Time.unscaledTime;
            Vector2 localBall = transform.InverseTransformPoint(ball.transform.position);
            Vector2 pushLocal = localBall.y >= 0f ? Vector2.up : Vector2.down;
            Vector2 pushWorld = transform.TransformDirection(pushLocal).normalized;

            ballRb.linearVelocity = pushWorld * launchForce;
            stretchOffset = new Vector3(0f, -pushLocal.y * 0.28f, 0f);
            stretchTimer = 0.28f;

            GeometryMazeAudio.PlaySlingshotTwang();
            GeometryMazeHaptics.TriggerMediumImpact();
            ball.SpawnSparksBurst(ball.transform.position, new Color(1f, 0.42f, 0.62f, 1f), 6);
        }
    }
}
