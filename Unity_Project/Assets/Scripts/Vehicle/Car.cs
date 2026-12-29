using UnityEngine;

namespace RacingNpc
{
    /// <summary>
    /// The single entry point of a car. Players and AI only ever call <see cref="SetControls"/>,
    /// exactly like pressing pedals and turning a wheel. The physics model is a separate component.
    /// (ID) Satu-satunya pintu masuk sebuah mobil. Pemain dan AI hanya memanggil SetControls, persis seperti menginjak pedal dan memutar setir. Model fisika adalah komponen terpisah.</summary>
    [RequireComponent(typeof(Rigidbody))]
    [DisallowMultipleComponent]
    public class Car : MonoBehaviour
    {
        [SerializeField] CarProfile profile;
        [SerializeField] CarWheel[] wheels;

        /// <summary>
        /// Colour used for this car on the minimap and HUD.
        /// (ID) Warna mobil ini di minimap dan HUD.
        /// </summary>
        [Tooltip("Colour used for this car on the minimap and HUD.\n(ID) Warna mobil ini di minimap dan HUD.")]
        public Color displayColor = Color.white;
        /// <summary>
        /// Settings of this car.
        /// (ID) Setelan mobil ini.
        /// </summary>
        public CarProfile Profile => profile;
        /// <summary>
        /// Wheel points of this car.
        /// (ID) Titik roda mobil ini.
        /// </summary>
        public CarWheel[] Wheels => wheels;
        /// <summary>
        /// The Rigidbody of the car.
        /// (ID) Rigidbody mobil.
        /// </summary>
        public Rigidbody Body { get; private set; }

        /// <summary>0..1</summary>
        public float Throttle { get; private set; }
        /// <summary>0..1</summary>
        public float Brake { get; private set; }
        /// <summary>-1 (left) .. 1 (right), as requested by the driver.
        /// (ID) -1 (kiri) .. 1 (kanan), sesuai permintaan sopir.</summary>
        public float Steer { get; private set; }

        /// <summary>Steering actually applied after build-up/release smoothing, -1..1.
        /// (ID) Setir yang benar-benar dipakai setelah penghalusan naik/turun, -1..1.</summary>
        public float AppliedSteer { get; internal set; }
        /// <summary>
        /// At least one wheel touches the ground.
        /// (ID) Minimal satu roda menapak.
        /// </summary>
        public bool Grounded { get; internal set; }
        /// <summary>Wheels touching ground that is not part of the track (grass, sand ...).
        /// (ID) Roda menyentuh tanah yang bukan bagian lintasan (rumput, pasir ...).</summary>
        public int WheelsOffTrack { get; internal set; }

        /// <summary>Speed along the car's nose, m/s (negative when reversing).
        /// (ID) Kecepatan searah moncong, m/s (negatif saat mundur).</summary>
        public float ForwardSpeed => Body ? Vector3.Dot(Body.linearVelocity, transform.forward) : 0f;
        /// <summary>Total speed, m/s.
        /// (ID) Kecepatan total, m/s.</summary>
        public float Speed => Body ? Body.linearVelocity.magnitude : 0f;
        /// <summary>
        /// Total speed, km/h.
        /// (ID) Kecepatan total, km/jam.
        /// </summary>
        public float SpeedKmh => Speed * 3.6f;

        /// <summary>When false the car ignores the pedals (countdown, finish, pause).
        /// (ID) Kalau false, mobil mengabaikan pedal (hitung mundur, finis, jeda).</summary>
        public bool ControlsEnabled { get; set; } = true;

        /// <summary>Cars that are active now (for slipstream). (ID) Mobil yang sedang aktif (untuk slipstream).</summary>
        public static readonly System.Collections.Generic.List<Car> Active = new System.Collections.Generic.List<Car>();
        /// <summary>Current slipstream bonus, share of top speed (0 = none).
        /// (ID) Bonus slipstream saat ini, bagian dari kecepatan puncak (0 = tidak ada).</summary>
        public float SlipstreamBoost { get; internal set; }
        /// <summary>Top speed right now, including slipstream, m/s.
        /// (ID) Kecepatan puncak saat ini, termasuk slipstream, m/s.</summary>
        public float TopSpeedNow => profile ? profile.topSpeed * (1f + SlipstreamBoost) : 0f;

        void OnEnable() { if (!Active.Contains(this)) Active.Add(this); SlipstreamBoost = 0f; }
        void OnDisable() { Active.Remove(this); }

        /// <summary>
        /// Pedals and steering for this step: throttle 0..1, brake 0..1, steer -1..1.
        /// (ID) Pedal dan setir untuk langkah ini: gas 0..1, rem 0..1, setir -1..1.
        /// </summary>
        public void SetControls(float throttle, float brake, float steer)
        {
            Throttle = Mathf.Clamp01(throttle);
            Brake = Mathf.Clamp01(brake);
            Steer = Mathf.Clamp(steer, -1f, 1f);
        }

        /// <summary>
        /// Changes the car profile while running.
        /// (ID) Mengganti profil mobil saat berjalan.
        /// </summary>
        public void SetProfile(CarProfile newProfile)
        {
            profile = newProfile;
            ApplyProfile();
        }

        /// <summary>
        /// Unity: called once when the object is created.
        /// (ID) Unity: dipanggil sekali saat objek dibuat.
        /// </summary>
        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            if (wheels == null || wheels.Length == 0) wheels = GetComponentsInChildren<CarWheel>();
            ApplyProfile();
            var box = GetComponent<BoxCollider>();
            if (box)
            {
                float scale = transform.lossyScale.z;
                nose = (box.center.z + box.size.z * 0.5f) * scale;
                tail = (box.size.z * 0.5f - box.center.z) * scale;
            }
        }

        /// <summary>
        /// Distance from the origin of the car to its front and rear bumper, m.
        /// (ID) Jarak dari titik asal mobil ke bumper depan dan belakang, m.
        /// </summary>
        float nose = 2.25f, tail = 2.25f;

        /// <summary>
        /// The slipstream of the other car works while it is further ahead than this, m (origin to origin): 0, or bumper to bumper.
        /// (ID) Slipstream mobil lain berlaku selama ia lebih jauh di depan dari ini, m (titik asal ke titik asal): 0, atau bumper ke bumper.
        /// </summary>
        public float SlipstreamStart(Car other) => profile && profile.slipstreamEndsAtBumper ? nose + other.tail - 0.2f : 0f;

        /// <summary>
        /// Copies mass and centre of mass from the profile.
        /// (ID) Menyalin massa dan pusat massa dari profil.
        /// </summary>
        void ApplyProfile()
        {
            if (!profile || !Body) return;
            Body.mass = profile.mass;
            Body.centerOfMass = profile.centerOfMass;
            Body.angularDamping = profile.angularDamping;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        /// <summary>Puts the car at a point, standing still (respawn, grid).
        /// (ID) Menaruh mobil di suatu titik dalam keadaan diam (respawn, grid).</summary>
        public void Place(Vector3 position, Quaternion rotation)
        {
            Body.position = position;
            Body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            AppliedSteer = 0f;
        }

        /// <summary>
        /// Unity: called when a value changes in the Inspector.
        /// (ID) Unity: dipanggil saat nilai diubah di Inspector.
        /// </summary>
        void OnValidate()
        {
            if (Application.isPlaying && Body) ApplyProfile();
        }
    }
}
