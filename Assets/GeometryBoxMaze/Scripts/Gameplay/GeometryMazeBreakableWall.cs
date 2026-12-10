using System.Collections;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Breakable Chalk / Pencil-Lead barrier inside the Geometry Box Maze.
    /// Gently deflects slow taps, but shatters cleanly into chalk chunks when struck at high speed or mid-hop!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public class GeometryMazeBreakableWall : MonoBehaviour
    {
        private float requiredSpeed = 5.2f;
        private SpriteRenderer sr;
        private BoxCollider2D col;
        private Vector3 restPos;
        private bool shattered;
        private float lastHintTime = -10f;

        public void Initialize(MazeBreakableWallDefinition def, Sprite wallSprite)
        {
            requiredSpeed = def.breakSpeed > 0.5f ? def.breakSpeed : 5.2f;
            shattered = false;

            transform.localPosition = new Vector3(def.position.x, def.position.y, -0.06f);
            transform.localRotation = Quaternion.Euler(0f, 0f, def.rotationDeg);
            restPos = transform.localPosition;

            sr = GetComponent<SpriteRenderer>();
            Sprite chalkSpr = wallSprite != null ? wallSprite : GeometryMazeRuntimeSprites.GetBreakableChalkSprite();
            if (chalkSpr != null)
            {
                sr.sprite = chalkSpr;
                sr.drawMode = SpriteDrawMode.Sliced;
                sr.size = def.size;
            }
            sr.color = wallSprite != null ? Color.white : new Color(0.96f, 0.72f, 0.52f, 1f);
            sr.sortingOrder = 6;

            col = GetComponent<BoxCollider2D>();
            col.size = def.size;
            col.isTrigger = false;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (shattered) return;
            GeometryMazeBallController ball = collision.collider.GetComponent<GeometryMazeBallController>();
            if (ball == null || ball.IsFrozenOrTransitioning) return;

            float impact = collision.relativeVelocity.magnitude;
            if (impact >= requiredSpeed || ball.IsHopping)
            {
                Shatter(ball, collision.contactCount > 0 ? (Vector3)collision.GetContact(0).point : transform.position);
            }
            else
            {
                StartCoroutine(TrembleRoutine());
                if (Time.unscaledTime - lastHintTime > 1.8f)
                {
                    lastHintTime = Time.unscaledTime;
                    GeometryMazeWorldPopup.Show(transform.position + Vector3.up * 0.35f, "DASH / HOP TO BREAK!", new Color(1f, 0.80f, 0.45f, 1f), 0.75f, 0.85f);
                }
            }
        }

        private void Shatter(GeometryMazeBallController ball, Vector3 hitPoint)
        {
            shattered = true;
            if (col != null) col.enabled = false;
            GeometryMazeAudio.PlayChalkBreak();
            GeometryMazeHaptics.TriggerMediumImpact();
            GeometryMazeCameraRig.AddImpactKick(Vector2.down, 0.07f);
            ball.SpawnSparksBurst(hitPoint, new Color(1f, 0.86f, 0.68f, 1f), 7);
            ball.SpawnChalkDebrisBurst(transform.position);
            GeometryMazeWorldPopup.Show(transform.position + Vector3.up * 0.35f, "SMASH!", new Color(1f, 0.74f, 0.32f, 1f), 0.7f, 1.05f);
            StartCoroutine(FadeShatterRoutine());
        }

        private IEnumerator TrembleRoutine()
        {
            float elapsed = 0f;
            while (elapsed < 0.14f && !shattered)
            {
                elapsed += Time.unscaledDeltaTime;
                float shake = Mathf.Sin(elapsed * 95f) * 0.04f;
                transform.localPosition = restPos + new Vector3(shake, 0f, 0f);
                yield return null;
            }
            if (!shattered) transform.localPosition = restPos;
        }

        private IEnumerator FadeShatterRoutine()
        {
            Vector3 startScale = transform.localScale;
            float elapsed = 0f;
            while (elapsed < 0.16f)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / 0.16f);
                transform.localScale = Vector3.Lerp(startScale, new Vector3(startScale.x * 1.18f, startScale.y * 0.25f, 1f), u);
                if (sr != null)
                {
                    Color c = sr.color;
                    c.a = 1f - u;
                    sr.color = c;
                }
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
