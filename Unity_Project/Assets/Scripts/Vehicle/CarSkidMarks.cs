using UnityEngine;

namespace RacingNpc
{
    /// <summary>
    /// Leaves tyre marks while a wheel slides sideways (drift) or locks under hard braking.
    /// Works with any <see cref="CarPhysics"/>: it only reads the wheels and the body's velocity.
    /// (ID) Meninggalkan bekas ban saat roda meluncur ke samping (drift) atau terkunci saat mengerem keras. Bekerja dengan CarPhysics apa pun: hanya membaca roda dan kecepatan bodi.</summary>
    [RequireComponent(typeof(Car))]
    public class CarSkidMarks : MonoBehaviour
    {
        /// <summary>
        /// Sideways speed of the whole car at which all wheels start marking, m/s (7 = about 25 km/h).
        /// (ID) Kecepatan menyamping seluruh mobil saat semua roda mulai meninggalkan bekas, m/s (7 = sekitar 25 km/jam).
        /// </summary>
        [Tooltip("Sideways speed of the whole car at which all wheels start marking, m/s (7 = about 25 km/h).\n(ID) Kecepatan menyamping seluruh mobil saat semua roda mulai meninggalkan bekas, m/s (7 = sekitar 25 km/jam).")]
        public float slideStart = 7f;
        /// <summary>
        /// Also mark the rear wheels under hard braking at speed.
        /// (ID) Juga tandai roda belakang saat mengerem keras di kecepatan tinggi.
        /// </summary>
        [Tooltip("Also mark the rear wheels under hard braking at speed.\n(ID) Juga tandai roda belakang saat mengerem keras di kecepatan tinggi.")]
        public bool brakeMarks = false;
        /// <summary>
        /// Minimum segment length, metres.
        /// (ID) Panjang segmen minimum, meter.
        /// </summary>
        [Tooltip("Minimum segment length, metres.\n(ID) Panjang segmen minimum, meter.")]
        public float segmentLength = 0.25f;
        /// <summary>
        /// Only on surfaces that count as track (no marks on grass).
        /// (ID) Hanya di permukaan yang dihitung lintasan (tidak ada bekas di rumput).
        /// </summary>
        [Tooltip("Only on surfaces that count as track (no marks on grass).\n(ID) Hanya di permukaan yang dihitung lintasan (tidak ada bekas di rumput).")]
        public bool trackOnly = true;
        /// <summary>
        /// Sideways speed at which marks are darkest, m/s. Between slideStart and this they get darker the more the car slides. 0 = all marks alike. Set from code.
        /// (ID) Kecepatan menyamping saat bekas paling gelap, m/s. Di antara slideStart dan angka ini, makin ngepot makin gelap. 0 = semua bekas sama. Diisi dari kode.
        /// </summary>
        [System.NonSerialized] public float slideFull;
        /// <summary>Strength of the faintest mark when slideFull is used. (ID) Kekuatan bekas paling tipis saat slideFull dipakai.</summary>
        const float Faintest = 0.12f;
        /// <summary>
        /// Colour of the tracks on ground that is not road. When set, wheels leave tracks there while just rolling, clearer when sliding. Set from code.
        /// (ID) Warna jejak di tanah yang bukan jalan. Kalau diisi, roda meninggalkan jejak di sana walau hanya menggelinding, lebih jelas saat meluncur. Diisi dari kode.
        /// </summary>
        [System.NonSerialized] public System.Func<SurfaceProfile, Color> looseColor;
        /// <summary>Strength of tracks of a rolling wheel, and their width (m), on loose ground. (ID) Kekuatan jejak roda yang menggelinding, dan lebarnya (m), di tanah lunak.</summary>
        const float RollingTrack = 0.7f, LooseWidth = 0.3f;

        /// <summary>
        /// The car that leaves marks.
        /// (ID) Mobil yang meninggalkan bekas.
        /// </summary>
        Car car;
        /// <summary>
        /// Last mark point per wheel.
        /// (ID) Titik bekas terakhir per roda.
        /// </summary>
        Vector3[] last;
        /// <summary>
        /// Wheel is leaving a mark now.
        /// (ID) Roda sedang meninggalkan bekas.
        /// </summary>
        bool[] drawing;

        /// <summary>
        /// Unity: called once when the object is created.
        /// (ID) Unity: dipanggil sekali saat objek dibuat.
        /// </summary>
        void Awake()
        {
            car = GetComponent<Car>();
        }

        /// <summary>
        /// Unity: called every frame, after all Update calls.
        /// (ID) Unity: dipanggil tiap frame, setelah semua Update.
        /// </summary>
        void LateUpdate()
        {
            var wheels = car.Wheels;
            if (wheels == null || !car.Body || car.Profile == null) return;
            if (last == null || last.Length != wheels.Length)
            {
                last = new Vector3[wheels.Length];
                drawing = new bool[wheels.Length];
            }

            // The whole car is either skidding or not, judged on the body's sideways speed.
            // (ID) Seluruh mobil dianggap meluncur atau tidak, dinilai dari kecepatan menyamping bodi.
            float sliding = Mathf.Abs(Vector3.Dot(car.Body.linearVelocity, transform.right));
            bool skidding = sliding >= slideStart;
            float darkness = slideFull > slideStart ? Mathf.Lerp(Faintest, 1f, Mathf.InverseLerp(slideStart, slideFull, sliding)) : 1f;
            bool braking = brakeMarks && car.Brake > 0.8f && car.ForwardSpeed > 8f;

            var marks = SkidMarks.Instance;
            for (int i = 0; i < wheels.Length; i++)
            {
                var w = wheels[i];
                bool loose = looseColor != null && w.Surface && !w.Surface.isTrack;
                bool onTrack = !trackOnly || !w.Surface || w.Surface.isTrack;
                if (!w.Grounded || !(onTrack || loose)) { drawing[i] = false; continue; }

                // Contact point under the (interpolated) wheel.
                // (ID) Titik kontak di bawah roda (yang diinterpolasi).
                Vector3 contact = w.transform.position - w.transform.up * (w.lastLength + car.Profile.wheelRadius);
                float strength = skidding ? darkness : braking && !w.front ? 1f : 0f;

                if (loose) strength = car.Speed > 1.5f ? Mathf.Max(RollingTrack, strength) : 0f;
                if (strength <= 0f) { drawing[i] = false; continue; }
                if (!drawing[i]) { last[i] = contact; drawing[i] = true; continue; }
                if ((contact - last[i]).sqrMagnitude < segmentLength * segmentLength) continue;

                if (loose) marks.AddSegment(last[i], contact, w.Hit.normal, strength, looseColor(w.Surface), LooseWidth);
                else marks.AddSegment(last[i], contact, w.Hit.normal, strength);
                last[i] = contact;
            }
        }
    }
}
