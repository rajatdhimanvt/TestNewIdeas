using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Interactive floor surface strip inside the Geometry Box tray:
    /// - SpeedScale: glossy cyan ruler pad that accelerates rolling marbles along its direction.
    /// - StickyGlue: honey-amber gum patch that adds strong viscous drag to brake or challenge the player.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public class GeometryMazeSurfaceZone : MonoBehaviour
    {
        private MazeSurfaceZoneDefinition definition;
        private SpriteRenderer zoneRenderer;
        private Color baseColor = Color.white;
        private float lastEnterFxTime = -10f;
        private float lastStayFxTime = -10f;
        private GeometryMazeBallController.ColliderBallCache ballCache;

        public void Initialize(MazeSurfaceZoneDefinition def, Sprite speedSprite, Sprite stickySprite)
        {
            definition = def;
            enabled = def.zoneType == MazeSurfaceZoneType.SpeedScale;
            transform.localPosition = new Vector3(def.position.x, def.position.y, 0f);
            transform.localRotation = Quaternion.Euler(0f, 0f, def.rotationDeg);

            zoneRenderer = GetComponent<SpriteRenderer>();
            Sprite chosen = def.zoneType == MazeSurfaceZoneType.SpeedScale ? speedSprite : stickySprite;
            if (chosen != null)
            {
                zoneRenderer.sprite = chosen;
                zoneRenderer.drawMode = SpriteDrawMode.Sliced;
                zoneRenderer.size = def.size;
            }
            baseColor = Color.white;
            zoneRenderer.color = baseColor;
            zoneRenderer.sortingOrder = 2;

            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = def.size;
            col.offset = Vector2.zero;
        }

        private void Update()
        {
            if (zoneRenderer == null) return;
            if (definition.zoneType == MazeSurfaceZoneType.SpeedScale)
            {
                float shimmer = 0.86f + Mathf.Sin(Time.unscaledTime * 5.2f) * 0.14f;
                zoneRenderer.color = new Color(shimmer, 1f, 1f, 1f);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            GeometryMazeBallController ball = ballCache.Resolve(other);
            if (ball == null || ball.IsFrozenOrTransitioning) return;

            if (definition.zoneType == MazeSurfaceZoneType.SpeedScale)
            {
                if (Time.unscaledTime - lastEnterFxTime > 0.25f)
                {
                    lastEnterFxTime = Time.unscaledTime;
                    GeometryMazeAudio.PlaySpeedBoost();
                    GeometryMazeHaptics.TriggerLightImpact();
                    GeometryMazeCameraRig.EnsureOnMainCamera()?.TriggerSpeedFovPunch(2.3f);
                    ball.SpawnSpeedWindStreak(transform.right);
                }
            }
            else
            {
                if (Time.unscaledTime - lastEnterFxTime > 0.22f)
                {
                    lastEnterFxTime = Time.unscaledTime;
                    GeometryMazeAudio.PlayStickySquish();
                    GeometryMazeHaptics.TriggerLightImpact();
                    ball.SpawnStickyGlueRing(ball.transform.position);
                }
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            GeometryMazeBallController ball = ballCache.Resolve(other);
            if (ball == null || ball.IsFrozenOrTransitioning) return;

            if (definition.zoneType == MazeSurfaceZoneType.SpeedScale)
            {
                Vector2 dir = transform.right;
                float force = definition.strength > 0.5f ? definition.strength : 32f;
                ball.ApplySurfaceModifiers(speedMultiplier: 1.50f, dragMultiplier: 0.45f, boostForce: dir * force);
                if (Time.unscaledTime - lastStayFxTime > 0.10f)
                {
                    lastStayFxTime = Time.unscaledTime;
                    Vector2 streakDir = ball.Velocity.sqrMagnitude > 0.4f ? ball.Velocity.normalized : dir;
                    ball.SpawnSpeedWindStreak(streakDir);
                }
            }
            else
            {
                float dragMult = definition.strength > 0.5f ? definition.strength : 4.8f;
                ball.ApplySurfaceModifiers(speedMultiplier: 0.48f, dragMultiplier: dragMult, boostForce: Vector2.zero);
                if (Time.unscaledTime - lastStayFxTime > 0.26f && ball.Velocity.sqrMagnitude > 0.16f)
                {
                    lastStayFxTime = Time.unscaledTime;
                    ball.SpawnStickyGlueRing(ball.transform.position);
                    GeometryMazeAudio.PlayStickySquish();
                }
            }
        }
    }
}
