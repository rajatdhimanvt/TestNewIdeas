using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Rotating Protractor / Plastic Scale divider bridge inside the Geometry Box.
    /// Click-rotates cleanly by stepAngleDeg every intervalSec with smooth ease interpolation.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public class GeometryMazeRotatingBridge : MonoBehaviour
    {
        private Rigidbody2D rb;
        private float stepAngleDeg = 90f;
        private float intervalSec = 2.4f;
        private float baseRotDeg;
        private float elapsed;
        private bool configured;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        public void Initialize(MazeRotatingBridgeDefinition def, Sprite rulerOrWallSprite)
        {
            stepAngleDeg = Mathf.Approximately(def.stepAngleDeg, 0f) ? 90f : def.stepAngleDeg;
            intervalSec = Mathf.Max(0.8f, def.intervalSec);
            baseRotDeg = def.baseRotationDeg;
            elapsed = 0f;
            configured = true;

            transform.localPosition = new Vector3(def.pivotPosition.x, def.pivotPosition.y, -0.06f);
            transform.localRotation = Quaternion.Euler(0f, 0f, baseRotDeg);

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (rulerOrWallSprite != null)
            {
                sr.sprite = rulerOrWallSprite;
                sr.drawMode = SpriteDrawMode.Sliced;
                sr.size = def.armSize;
            }
            sr.color = new Color(0.32f, 0.86f, 0.94f, 0.96f);
            sr.sortingOrder = 6;

            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.size = def.armSize;
            col.isTrigger = false;

            if (transform.Find("PivotPin") == null)
            {
                GameObject pin = new GameObject("PivotPin");
                pin.transform.SetParent(transform, false);
                pin.transform.localPosition = new Vector3(0f, 0f, -0.02f);
                pin.transform.localScale = new Vector3(0.26f, 0.26f, 1f);
                SpriteRenderer pSr = pin.AddComponent<SpriteRenderer>();
                pSr.sprite = GeometryMazeRuntimeSprites.GetDottedRingSprite();
                pSr.color = new Color(1f, 0.88f, 0.30f, 0.95f);
                pSr.sortingOrder = 7;
            }
        }

        private void FixedUpdate()
        {
            if (!configured || rb == null) return;
            elapsed += Time.fixedDeltaTime;

            float cycle = elapsed / intervalSec;
            int stepIndex = Mathf.FloorToInt(cycle);
            float frac = cycle - stepIndex;

            // Smooth turn during final 22% of each cycle interval, steady rest before
            const float turnWindow = 0.24f;
            float turnT = frac > (1f - turnWindow)
                ? Mathf.SmoothStep(0f, 1f, (frac - (1f - turnWindow)) / turnWindow)
                : 0f;

            float angle = baseRotDeg + (stepIndex + turnT) * stepAngleDeg;
            rb.MoveRotation(angle);
        }
    }
}
