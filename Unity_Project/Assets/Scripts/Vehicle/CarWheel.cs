using UnityEngine;

namespace RacingNpc
{
    /// <summary>
    /// One wheel point. Place it where the top of the spring meets the body; the ray goes down from here.
    /// The optional model is moved and spun to match.
    /// (ID) Satu titik roda. Taruh di tempat ujung atas pegas bertemu bodi; sinar ke bawah dari sini. Model opsional digeser dan diputar menyesuaikan.</summary>
    public class CarWheel : MonoBehaviour
    {
        /// <summary>
        /// Front wheel (steers).
        /// (ID) Roda depan (ikut berbelok).
        /// </summary>
        public bool front;
        /// <summary>
        /// Optional wheel model (child object). Its local position is driven at runtime.
        /// (ID) Model roda opsional (objek child). Posisi lokalnya digerakkan saat berjalan.
        /// </summary>
        [Tooltip("Optional wheel model (child object). Its local position is driven at runtime.\n(ID) Model roda opsional (objek child). Posisi lokalnya digerakkan saat berjalan.")]
        public Transform model;

        /// <summary>
        /// Touches the ground.
        /// (ID) Menapak tanah.
        /// </summary>
        public bool Grounded { get; internal set; }
        /// <summary>
        /// Ground hit under this wheel.
        /// (ID) Titik tanah di bawah roda ini.
        /// </summary>
        public RaycastHit Hit { get; internal set; }
        /// <summary>
        /// Spring compression, 0..1.
        /// (ID) Tekanan pegas, 0..1.
        /// </summary>
        public float Compression { get; internal set; }
        /// <summary>Surface under this wheel (null = asphalt / untagged).
        /// (ID) Permukaan di bawah roda ini (null = aspal / tanpa tanda).</summary>
        public SurfaceProfile Surface { get; internal set; }
        /// <summary>
        /// Spring length last step, m.
        /// (ID) Panjang pegas langkah sebelumnya, m.
        /// </summary>
        internal float lastLength;
        /// <summary>
        /// Rolling angle of the model, degrees.
        /// (ID) Sudut putar model roda, derajat.
        /// </summary>
        internal float spin;

        /// <summary>
        /// Unity: draws helper lines in the Scene view when selected.
        /// (ID) Unity: menggambar garis bantu di Scene view saat dipilih.
        /// </summary>
        void OnDrawGizmosSelected()
        {
            var car = GetComponentInParent<Car>();
            float len = car && car.Profile ? car.Profile.suspensionLength + car.Profile.wheelRadius : 0.7f;
            Gizmos.color = Grounded ? Color.green : Color.yellow;
            Gizmos.DrawLine(transform.position, transform.position - transform.up * len);
        }
    }
}
