using UnityEngine;

namespace RacingNpc
{
    /// <summary>Tags a collider with a <see cref="SurfaceProfile"/>. Colliders without one count as asphalt.
    /// (ID) Menandai collider dengan SurfaceProfile. Collider tanpa tanda dianggap aspal.</summary>
    public class TrackSurface : MonoBehaviour
    {
        /// <summary>
        /// Surface of this collider.
        /// (ID) Permukaan collider ini.
        /// </summary>
        public SurfaceProfile profile;
    }
}
