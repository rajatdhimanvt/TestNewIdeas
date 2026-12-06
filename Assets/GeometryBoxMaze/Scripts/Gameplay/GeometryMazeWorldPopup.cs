using TMPro;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Lightweight pooled floating world-space popup text for Pin pickups, Close Calls,
    /// Breakable wall smashes, and Clean Run bonuses inside the Geometry Box tray.
    /// </summary>
    public class GeometryMazeWorldPopup : MonoBehaviour
    {
        private struct PopupSlot
        {
            public GameObject go;
            public Transform tf;
            public TextMeshPro tmp;
            public bool active;
            public float elapsed;
            public float duration;
            public Vector3 startPos;
            public Color baseColor;
        }

        private const int POOL_COUNT = 10;
        private static GeometryMazeWorldPopup instance;
        private static TMP_FontAsset cachedFont;

        private PopupSlot[] pool;
        private int nextSlot;

        public static void SetFont(TMP_FontAsset font)
        {
            if (font != null) cachedFont = font;
        }

        public static void Show(Vector3 worldPos, string text, Color color, float duration = 0.78f, float scale = 1f)
        {
            EnsureInstance();
            if (instance == null || instance.pool == null) return;

            ref PopupSlot slot = ref instance.pool[instance.nextSlot];
            instance.nextSlot = (instance.nextSlot + 1) % POOL_COUNT;

            slot.active = true;
            slot.elapsed = 0f;
            slot.duration = Mathf.Max(0.25f, duration);
            slot.startPos = new Vector3(worldPos.x, worldPos.y, -0.35f);
            slot.baseColor = color;

            slot.tf.position = slot.startPos;
            slot.tf.localScale = Vector3.one * (0.85f * scale);
            slot.tmp.text = text;
            slot.tmp.color = color;
            if (cachedFont != null && slot.tmp.font != cachedFont)
            {
                slot.tmp.font = cachedFont;
            }
            slot.go.SetActive(true);
        }

        private static void EnsureInstance()
        {
            if (instance != null) return;
            GameObject host = new GameObject("GeometryMazeWorldPopupPool");
            instance = host.AddComponent<GeometryMazeWorldPopup>();
            instance.BuildPool();
        }

        private void BuildPool()
        {
            if (cachedFont == null) cachedFont = TMP_Settings.defaultFontAsset;
            pool = new PopupSlot[POOL_COUNT];

            for (int i = 0; i < POOL_COUNT; i++)
            {
                GameObject go = new GameObject($"WorldPopup_{i}");
                go.transform.SetParent(transform, false);

                TextMeshPro tmp = go.AddComponent<TextMeshPro>();
                if (cachedFont != null) tmp.font = cachedFont;
                tmp.fontSize = 3.2f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.sortingOrder = 25;
                tmp.rectTransform.sizeDelta = new Vector2(5f, 1.5f);

                go.SetActive(false);
                pool[i] = new PopupSlot
                {
                    go = go,
                    tf = go.transform,
                    tmp = tmp,
                    active = false
                };
            }
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Update()
        {
            if (pool == null) return;
            float dt = Time.unscaledDeltaTime;

            for (int i = 0; i < pool.Length; i++)
            {
                ref PopupSlot slot = ref pool[i];
                if (!slot.active || slot.go == null) continue;

                slot.elapsed += dt;
                float u = Mathf.Clamp01(slot.elapsed / slot.duration);
                if (u >= 1f)
                {
                    slot.active = false;
                    slot.go.SetActive(false);
                    continue;
                }

                float rise = Mathf.Sin(u * Mathf.PI * 0.5f) * 0.72f;
                slot.tf.position = slot.startPos + new Vector3(0f, rise, 0f);

                float popScale = u < 0.18f
                    ? Mathf.Lerp(0.6f, 1.12f, u / 0.18f)
                    : Mathf.Lerp(1.12f, 0.96f, (u - 0.18f) / 0.82f);
                slot.tf.localScale = new Vector3(popScale, popScale, 1f);

                Color c = slot.baseColor;
                c.a = u < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (u - 0.6f) / 0.4f);
                slot.tmp.color = c;
            }
        }
    }
}
