using UnityEngine;

namespace RacingNpc
{
    /// <summary>How a ground surface affects every car (asphalt, kerb, grass, sand ...).
    /// (ID) Pengaruh suatu permukaan tanah terhadap semua mobil (aspal, kerb, rumput, pasir ...).</summary>
    [CreateAssetMenu(menuName = "RacingNpc/Surface Profile", fileName = "Surface")]
    public class SurfaceProfile : ScriptableObject
    {
        /// <summary>
        /// Name of the surface.
        /// (ID) Nama permukaan.
        /// </summary>
        public string displayName = "Asphalt";
        /// <summary>
        /// Multiplies the car's grip. 1 = asphalt.
        /// (ID) Pengali grip mobil. 1 = aspal.
        /// </summary>
        [Tooltip("Multiplies the car's grip. 1 = asphalt.\n(ID) Pengali grip mobil. 1 = aspal.")]
        [Min(0)] public float gripMultiplier = 1f;
        /// <summary>
        /// Multiplies the car's top speed. 1 = asphalt.
        /// (ID) Pengali kecepatan puncak mobil. 1 = aspal.
        /// </summary>
        [Tooltip("Multiplies the car's top speed. 1 = asphalt.\n(ID) Pengali kecepatan puncak mobil. 1 = aspal.")]
        [Range(0.05f, 1.5f)] public float topSpeedMultiplier = 1f;
        /// <summary>
        /// Multiplies the car's acceleration. 1 = asphalt.
        /// (ID) Pengali akselerasi mobil. 1 = aspal.
        /// </summary>
        [Tooltip("Multiplies the car's acceleration. 1 = asphalt.\n(ID) Pengali akselerasi mobil. 1 = aspal.")]
        [Range(0f, 1.5f)] public float accelerationMultiplier = 1f;
        /// <summary>
        /// Extra slow-down while driving on it, m/s² (rolling resistance of grass, sand ...).
        /// (ID) Perlambatan tambahan saat melaju di atasnya, m/s² (hambatan rumput, pasir ...).
        /// </summary>
        [Tooltip("Extra slow-down while driving on it, m/s² (rolling resistance of grass, sand ...).\n(ID) Perlambatan tambahan saat melaju di atasnya, m/s² (hambatan rumput, pasir ...).")]
        [Min(0)] public float drag = 0f;
        /// <summary>
        /// Counts as part of the track (for off-track detection).
        /// (ID) Dihitung sebagai bagian lintasan (untuk deteksi keluar trek).
        /// </summary>
        [Tooltip("Counts as part of the track (for off-track detection).\n(ID) Dihitung sebagai bagian lintasan (untuk deteksi keluar trek).")]
        public bool isTrack = true;
    }
}
