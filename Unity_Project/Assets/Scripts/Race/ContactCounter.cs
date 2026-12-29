using System.Collections.Generic;
using UnityEngine;

namespace RacingNpc
{
    /// <summary>Counts touches with other cars. A touch starts on contact and ends when the cars separate.
    /// (ID) Menghitung senggolan dengan mobil lain. Satu senggolan dimulai saat bersentuhan dan selesai saat terpisah.</summary>
    public class ContactCounter : MonoBehaviour
    {
        /// <summary>Touch events with other cars (each pair counts once on each car).
        /// (ID) Jumlah senggolan (satu pasangan tercatat sekali di tiap mobil).</summary>
        public int Touches { get; private set; }
        /// <summary>Touches with a closing speed above <see cref="hardImpactSpeed"/> (counted as crashes).
        /// (ID) Senggolan dengan kecepatan benturan di atas hardImpactSpeed (dihitung sebagai tabrakan).</summary>
        public int HardImpacts { get; private set; }
        /// <summary>
        /// Relative speed at contact that counts as a crash, m/s (about 18 km/h).
        /// (ID) Kecepatan relatif saat bersentuhan yang dihitung sebagai tabrakan, m/s (sekitar 18 km/jam).
        /// </summary>
        [Tooltip("Relative speed at contact that counts as a crash, m/s (about 18 km/h).\n(ID) Kecepatan relatif saat bersentuhan yang dihitung sebagai tabrakan, m/s (sekitar 18 km/jam).")]
        public float hardImpactSpeed = 5f;

        /// <summary>
        /// Raised on each touch: this counter, the other car, closing speed.
        /// (ID) Dipicu tiap senggolan: penghitung ini, mobil lain, kecepatan benturan.
        /// </summary>
        public event System.Action<ContactCounter, Car, float> Touched;
        /// <summary>
        /// Cars touching now.
        /// (ID) Mobil yang sedang bersentuhan.
        /// </summary>
        readonly HashSet<Rigidbody> touching = new HashSet<Rigidbody>();

        /// <summary>
        /// Unity: called when a collision starts.
        /// (ID) Unity: dipanggil saat tabrakan dimulai.
        /// </summary>
        void OnCollisionEnter(Collision c)
        {
            var rb = c.rigidbody;
            if (!rb || rb.gameObject == gameObject) return;
            var other = rb.GetComponent<Car>();
            if (!other || !touching.Add(rb)) return;
            float speed = c.relativeVelocity.magnitude;
            Touches++;
            if (speed >= hardImpactSpeed) HardImpacts++;
            Touched?.Invoke(this, other, speed);
        }

        /// <summary>
        /// Unity: called when a collision ends.
        /// (ID) Unity: dipanggil saat tabrakan selesai.
        /// </summary>
        void OnCollisionExit(Collision c) { if (c.rigidbody) touching.Remove(c.rigidbody); }
    }
}
