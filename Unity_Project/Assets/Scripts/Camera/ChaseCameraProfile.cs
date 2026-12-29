using UnityEngine;

namespace RacingNpc
{
    /// <summary>
    /// Chase camera settings. Defaults reproduce the feel of a classic arcade racer's "back close" view:
    /// the camera trails a pivot on the car body, follows the car's nose (not its slide direction)
    /// and smooths heading, height, position and aim separately.
    /// Follow rates are "fraction per 0.02 s step × 50" (e.g. 30 = 60% of the gap closed every 0.02 s),
    /// converted so they behave the same at any frame rate.
    /// (ID) Setelan kamera kejar. Nilai bawaan meniru tampilan back close game balap arcade klasik: kamera mengikuti pivot di bodi mobil, mengikuti moncong mobil, dan menghaluskan arah, tinggi, posisi, dan bidikan secara terpisah. Laju ikut = bagian per langkah 0,02 s × 50, dikonversi supaya sama di FPS berapa pun.</summary>
    [CreateAssetMenu(menuName = "RacingNpc/Chase Camera Profile", fileName = "ChaseCameraProfile")]
    public class ChaseCameraProfile : ScriptableObject
    {
        /// <summary>
        /// Point on the car the camera trails and looks at, in the car's local space, metres.
        /// (ID) Titik di mobil yang diikuti dan dilihat kamera, di ruang lokal mobil, meter.
        /// </summary>
        [Tooltip("Point on the car the camera trails and looks at, in the car's local space, metres.\n(ID) Titik di mobil yang diikuti dan dilihat kamera, di ruang lokal mobil, meter.")]
        public Vector3 pivot = new Vector3(0f, 1.33f, -0.21f);
        /// <summary>
        /// Distance behind the pivot, metres.
        /// (ID) Jarak di belakang pivot, meter.
        /// </summary>
        [Tooltip("Distance behind the pivot, metres.\n(ID) Jarak di belakang pivot, meter.")]
        public float distance = 5.19f;
        /// <summary>
        /// Height above the pivot, metres.
        /// (ID) Tinggi di atas pivot, meter.
        /// </summary>
        [Tooltip("Height above the pivot, metres.\n(ID) Tinggi di atas pivot, meter.")]
        public float height = 1.36f;

        /// <summary>
        /// How quickly the camera swings round behind the car's nose.
        /// (ID) Seberapa cepat kamera berputar ke belakang moncong mobil.
        /// </summary>
        [Header("Smoothing (higher = stiffer)")]
        [Tooltip("How quickly the camera swings round behind the car's nose.\n(ID) Seberapa cepat kamera berputar ke belakang moncong mobil.")]
        public float rotationFollow = 12f;
        /// <summary>
        /// How quickly the camera height follows.
        /// (ID) Seberapa cepat tinggi kamera mengikuti.
        /// </summary>
        [Tooltip("How quickly the camera height follows.\n(ID) Seberapa cepat tinggi kamera mengikuti.")]
        public float heightFollow = 15f;
        /// <summary>
        /// Position smoothing as in RC (lerp factor = value × deltaTime; RC uses 30). 0 = camera fixed to the car.
        /// (ID) Penghalusan posisi seperti RC (faktor lerp = nilai × deltaTime; RC memakai 30). 0 = kamera menempel ke mobil.
        /// </summary>
        [Tooltip("Position smoothing as in RC (lerp factor = value × deltaTime; RC uses 30). 0 = camera fixed to the car.\n(ID) Penghalusan posisi seperti RC (faktor lerp = nilai × deltaTime; RC memakai 30). 0 = kamera menempel ke mobil.")]
        public float positionFollow = 30f;
        /// <summary>
        /// Share of the heading taken from the direction of travel instead of the nose. Above 0 the car is seen at an angle when it slides or drifts.
        /// (ID) Bagian arah kamera yang diambil dari arah gerak, bukan moncong. Di atas 0, mobil terlihat menyerong saat meluncur atau drift.
        /// </summary>
        [Tooltip("Share of the heading taken from the direction of travel instead of the nose. Above 0 the car is seen at an angle when it slides or drifts.\n(ID) Bagian arah kamera yang diambil dari arah gerak, bukan moncong. Di atas 0, mobil terlihat menyerong saat meluncur atau drift.")]
        [Range(0f, 1f)] public float travelHeading = 0.5f;
        /// <summary>
        /// How quickly the camera turns to look at the pivot.
        /// (ID) Seberapa cepat kamera menoleh ke pivot.
        /// </summary>
        [Tooltip("How quickly the camera turns to look at the pivot.\n(ID) Seberapa cepat kamera menoleh ke pivot.")]
        public float lookFollow = 30f;

        /// <summary>
        /// Extra distance per m/s of forward speed; negative speed (reverse) brings the camera closer.
        /// (ID) Jarak tambahan per m/s kecepatan maju; kecepatan negatif (mundur) mendekatkan kamera.
        /// </summary>
        [Header("Zoom with speed (measured in RC: +0.034 m per m/s, closer when reversing)")]
        [Tooltip("Extra distance per m/s of forward speed; negative speed (reverse) brings the camera closer.\n(ID) Jarak tambahan per m/s kecepatan maju; kecepatan negatif (mundur) mendekatkan kamera.")]
        public float zoomPerSpeed = 0f;
        /// <summary>
        /// How quickly the zoom follows the speed (per second, higher = snappier).
        /// (ID) Seberapa cepat zoom mengikuti kecepatan (per detik, lebih tinggi = lebih sigap).
        /// </summary>
        [Tooltip("How quickly the zoom follows the speed (per second, higher = snappier).\n(ID) Seberapa cepat zoom mengikuti kecepatan (per detik, lebih tinggi = lebih sigap).")]
        public float zoomFollow = 10f;

        /// <summary>
        /// Field of view standing still (x) and moving (y).
        /// (ID) Field of view saat diam (x) dan saat bergerak (y).
        /// </summary>
        [Header("Field of view")]
        [Tooltip("Field of view standing still (x) and moving (y).\n(ID) Field of view saat diam (x) dan saat bergerak (y).")]
        public Vector2 fieldOfView = new Vector2(74.5f, 76.5f);
        /// <summary>
        /// Speed above which the car counts as moving for the FOV, m/s.
        /// (ID) Kecepatan di atas ini dianggap bergerak untuk FOV, m/s.
        /// </summary>
        [Tooltip("Speed above which the car counts as moving for the FOV, m/s.\n(ID) Kecepatan di atas ini dianggap bergerak untuk FOV, m/s.")]
        public float fovMovingSpeed = 5f;
        /// <summary>
        /// How fast the FOV changes, degrees per second.
        /// (ID) Kecepatan perubahan FOV, derajat per detik.
        /// </summary>
        [Tooltip("How fast the FOV changes, degrees per second.\n(ID) Kecepatan perubahan FOV, derajat per detik.")]
        public float fovChangeRate = 5f;
    }
}
