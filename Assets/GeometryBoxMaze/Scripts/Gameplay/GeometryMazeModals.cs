using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Legacy compatibility stub kept only so un-rebuilt scenes do not report Missing Script.
    /// Per-panel logic now lives directly on <see cref="GeometryMazeSpinnerPanel"/>,
    /// <see cref="GeometryMazeShieldPanel"/>, and <see cref="GeometryMazeWorkshopShopPanel"/>.
    /// </summary>
    [AddComponentMenu("")]
    public class GeometryMazeModals : MonoBehaviour
    {
        private void Awake()
        {
            Destroy(this);
        }
    }
}
