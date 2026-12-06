using System.Collections;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Linked Ink-Drop / Compass Portal pair inside the Geometry Box Maze.
    /// Rolling onto either portal warps the marble instantaneously to its twin
    /// with preserved momentum, sparkle burst, and cooldown to prevent ping-ponging.
    /// </summary>
    public class GeometryMazePortalPair : MonoBehaviour
    {
        private class PortalNode : MonoBehaviour
        {
            private GeometryMazePortalPair owner;
            private bool isNodeA;
            private Transform ringTf;
            private Transform innerTf;
            private GeometryMazeBallController.ColliderBallCache cache;

            public void Bind(GeometryMazePortalPair pair, bool nodeA, Transform outerRing, Transform innerGlow)
            {
                owner = pair;
                isNodeA = nodeA;
                ringTf = outerRing;
                innerTf = innerGlow;
            }

            private void Update()
            {
                float dt = Time.unscaledDeltaTime;
                if (ringTf != null) ringTf.Rotate(0f, 0f, (isNodeA ? 95f : -95f) * dt);
                if (innerTf != null)
                {
                    float pulse = 0.62f + Mathf.Sin(Time.unscaledTime * 4.5f + (isNodeA ? 0f : 1.5f)) * 0.12f;
                    innerTf.localScale = new Vector3(pulse, pulse, 1f);
                }
            }

            private void OnTriggerEnter2D(Collider2D other)
            {
                GeometryMazeBallController ball = cache.Resolve(other);
                if (ball == null || !ball.CanUsePortal()) return;
                owner?.WarpBall(ball, isNodeA);
            }
        }

        private Vector3 worldPosA;
        private Vector3 worldPosB;

        public void Initialize(MazePortalPairDefinition def, Sprite dottedRingSprite, Sprite circleSprite)
        {
            float r = Mathf.Clamp(def.radius, 0.24f, 0.45f);
            Color tint = def.portalColor.a > 0.05f ? def.portalColor : new Color(0.24f, 0.86f, 1f, 1f);

            worldPosA = new Vector3(def.positionA.x, def.positionA.y, -0.02f);
            worldPosB = new Vector3(def.positionB.x, def.positionB.y, -0.02f);

            CreatePortalNode("Portal_A", worldPosA, r, tint, true, dottedRingSprite, circleSprite);
            CreatePortalNode("Portal_B", worldPosB, r, Color.Lerp(tint, new Color(0.95f, 0.42f, 1f, 1f), 0.35f), false, dottedRingSprite, circleSprite);
        }

        private void CreatePortalNode(string objName, Vector3 localPos, float radius, Color tint, bool isA, Sprite ringSpr, Sprite fillSpr)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            float baseScale = (radius * 2f) / 1.24f;
            go.transform.localScale = new Vector3(baseScale, baseScale, 1f);

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.48f;

            GameObject fill = new GameObject("InnerVortex");
            fill.transform.SetParent(go.transform, false);
            SpriteRenderer fsr = fill.AddComponent<SpriteRenderer>();
            fsr.sprite = fillSpr != null ? fillSpr : ringSpr;
            fsr.color = new Color(tint.r, tint.g, tint.b, 0.36f);
            fsr.sortingOrder = 3;

            GameObject ring = new GameObject("RotatingRing");
            ring.transform.SetParent(go.transform, false);
            SpriteRenderer rsr = ring.AddComponent<SpriteRenderer>();
            rsr.sprite = ringSpr != null ? ringSpr : fillSpr;
            rsr.color = tint;
            rsr.sortingOrder = 4;

            PortalNode node = go.AddComponent<PortalNode>();
            node.Bind(this, isA, ring.transform, fill.transform);
        }

        private void WarpBall(GeometryMazeBallController ball, bool enteredA)
        {
            Vector3 localDest = enteredA ? worldPosB : worldPosA;
            Vector3 worldDest = transform.TransformPoint(localDest);
            ball.TeleportThroughPortal(worldDest, 0.90f);
        }
    }
}
