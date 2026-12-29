using UnityEngine;

namespace RacingNpc
{
    /// <summary>
    /// Every tunable number of a car. Create one per car (Assets > Create > RacingNpc > Car Profile).
    /// Units: metres, seconds, kilograms, degrees.
    /// (ID) Semua angka yang bisa disetel dari sebuah mobil. Buat satu per mobil (Assets &gt; Create &gt; RacingNpc &gt; Car Profile). Satuan: meter, detik, kilogram, derajat.</summary>
    [CreateAssetMenu(menuName = "RacingNpc/Car Profile", fileName = "CarProfile")]
    public class CarProfile : ScriptableObject
    {
        /// <summary>
        /// Name of the car.
        /// (ID) Nama mobil.
        /// </summary>
        [Header("Identity")]
        public string displayName = "Car";
        [TextArea] public string description;

        [Header("Body")]
        [Min(100)] public float mass = 1200f;
        /// <summary>
        /// Centre of mass relative to the car root. Keep it low for stability.
        /// (ID) Pusat massa relatif ke root mobil. Taruh rendah supaya stabil.
        /// </summary>
        [Tooltip("Centre of mass relative to the car root. Keep it low for stability.\n(ID) Pusat massa relatif ke root mobil. Taruh rendah supaya stabil.")]
        public Vector3 centerOfMass = new Vector3(0f, -0.25f, 0.1f);
        /// <summary>
        /// How quickly the body stops rolling and pitching (angular damping).
        /// (ID) Seberapa cepat bodi berhenti berguling dan mengangguk (angular damping).
        /// </summary>
        [Tooltip("How quickly the body stops rolling and pitching (angular damping).\n(ID) Seberapa cepat bodi berhenti berguling dan mengangguk (angular damping).")]
        [Min(0)] public float angularDamping = 3f;

        /// <summary>
        /// Top speed in m/s (50 m/s = 180 km/h).
        /// (ID) Kecepatan puncak dalam m/s (50 m/s = 180 km/jam).
        /// </summary>
        [Header("Engine")]
        [Tooltip("Top speed in m/s (50 m/s = 180 km/h).\n(ID) Kecepatan puncak dalam m/s (50 m/s = 180 km/jam).")]
        [Min(1)] public float topSpeed = 50f;
        /// <summary>
        /// Acceleration at full throttle from standstill, m/s².
        /// (ID) Akselerasi gas penuh dari diam, m/s².
        /// </summary>
        [Tooltip("Acceleration at full throttle from standstill, m/s².\n(ID) Akselerasi gas penuh dari diam, m/s².")]
        [Min(0)] public float acceleration = 14f;
        /// <summary>
        /// Acceleration multiplier against speed ratio (0 = standstill, 1 = top speed).
        /// (ID) Pengali akselerasi terhadap rasio kecepatan (0 = diam, 1 = kecepatan puncak).
        /// </summary>
        [Tooltip("Acceleration multiplier against speed ratio (0 = standstill, 1 = top speed).\n(ID) Pengali akselerasi terhadap rasio kecepatan (0 = diam, 1 = kecepatan puncak).")]
        public AnimationCurve accelerationBySpeed = new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(0.6f, 0.75f), new Keyframe(1f, 0f));
        /// <summary>
        /// Constant slow-down when off the gas (engine braking), m/s².
        /// (ID) Perlambatan tetap saat lepas gas (engine brake), m/s².
        /// </summary>
        [Tooltip("Constant slow-down when off the gas (engine braking), m/s².\n(ID) Perlambatan tetap saat lepas gas (engine brake), m/s².")]
        [Min(0)] public float coastDeceleration = 0.3f;
        /// <summary>
        /// Extra slow-down off the gas per m/s of speed (air and rolling drag), 1/s. 0.27 ≈ RC: about 12 m/s² at 49 m/s.
        /// (ID) Perlambatan tambahan saat lepas gas per m/s kecepatan (hambatan udara dan gelinding), 1/s. 0,27 ≈ RC: sekitar 12 m/s² pada 49 m/s.
        /// </summary>
        [Tooltip("Extra slow-down off the gas per m/s of speed (air and rolling drag), 1/s. 0.27 ≈ RC: about 12 m/s² at 49 m/s.\n(ID) Perlambatan tambahan saat lepas gas per m/s kecepatan (hambatan udara dan gelinding), 1/s. 0,27 ≈ RC: sekitar 12 m/s² pada 49 m/s.")]
        [Min(0)] public float coastDragPerSpeed = 0.27f;
        /// <summary>
        /// Top speed when reversing, m/s.
        /// (ID) Kecepatan puncak saat mundur, m/s.
        /// </summary>
        [Tooltip("Top speed when reversing, m/s.\n(ID) Kecepatan puncak saat mundur, m/s.")]
        [Min(0)] public float reverseTopSpeed = 10f;
        [Min(0)] public float reverseAcceleration = 8f;

        /// <summary>
        /// Slipstream: extra top speed (and pull near it) when right behind another car, as a share of top speed. 0 = off.
        /// (ID) Slipstream: tambahan kecepatan puncak (dan tarikan di dekatnya) saat tepat di belakang mobil lain, sebagai bagian dari kecepatan puncak. 0 = mati.
        /// </summary>
        [Header("Slipstream")]
        [Tooltip("Slipstream: extra top speed (and pull near it) when right behind another car, as a share of top speed. 0 = off.\n(ID) Slipstream: tambahan kecepatan puncak (dan tarikan di dekatnya) saat tepat di belakang mobil lain, sebagai bagian dari kecepatan puncak. 0 = mati.")]
        [Range(0f, 0.3f)] public float slipstreamBoost = 0.06f;
        /// <summary>
        /// Slipstream reach behind a car, m. The effect fades from full (just behind) to none (at this distance).
        /// (ID) Jangkauan slipstream di belakang mobil, m. Efeknya memudar dari penuh (tepat di belakang) ke nol (di jarak ini).
        /// </summary>
        [Tooltip("Slipstream reach behind a car, m. The effect fades from full (just behind) to none (at this distance).\n(ID) Jangkauan slipstream di belakang mobil, m. Efeknya memudar dari penuh (tepat di belakang) ke nol (di jarak ini).")]
        [Min(1)] public float slipstreamRange = 30f;
        /// <summary>
        /// The bonus is full from this distance inwards, m. Set from code only; 0 = it fades all the way from just behind the car.
        /// (ID) Bonus sudah penuh mulai jarak ini ke dalam, m. Hanya diatur dari kode; 0 = memudar sejak tepat di belakang mobil.
        /// </summary>
        [System.NonSerialized] public float slipstreamFullAt;
        /// <summary>
        /// Share of the bonus right at the edge of the reach (0..1), used with slipstreamFullAt. Set from code only.
        /// (ID) Bagian bonus tepat di tepi jangkauan (0..1), dipakai bersama slipstreamFullAt. Hanya diatur dari kode.
        /// </summary>
        [System.NonSerialized] public float slipstreamEdgeShare;
        /// <summary>
        /// True: the bonus starts to fade as soon as the nose passes the rear bumper of the car ahead, however close to its side. Set from code only; false = when level with it.
        /// (ID) True: bonus mulai memudar begitu moncong melewati bumper belakang mobil depan, semepet apa pun. Hanya diatur dari kode; false = saat sejajar.
        /// </summary>
        [System.NonSerialized] public bool slipstreamEndsAtBumper;
        /// <summary>
        /// Share of the slipstream bonus at a distance behind a car (0..1).
        /// (ID) Bagian bonus slipstream di suatu jarak di belakang mobil (0..1).
        /// </summary>
        public float SlipstreamShare(float ahead) => slipstreamFullAt > 0f ? Mathf.Lerp(slipstreamEdgeShare, 1f, Mathf.InverseLerp(slipstreamRange, slipstreamFullAt, ahead)) : 1f - ahead / slipstreamRange;
        /// <summary>
        /// Slipstream half-width: how far to the side of the car ahead it still works, m.
        /// (ID) Setengah lebar slipstream: seberapa jauh ke samping mobil depan efeknya masih ada, m.
        /// </summary>
        [Tooltip("Slipstream half-width: how far to the side of the car ahead it still works, m.\n(ID) Setengah lebar slipstream: seberapa jauh ke samping mobil depan efeknya masih ada, m.")]
        [Min(0)] public float slipstreamWidth = 2.5f;
        /// <summary>
        /// Seconds the slipstream takes to build up behind a car.
        /// (ID) Detik yang dibutuhkan slipstream untuk terbentuk di belakang mobil.
        /// </summary>
        [Tooltip("Seconds the slipstream takes to build up behind a car.\n(ID) Detik yang dibutuhkan slipstream untuk terbentuk di belakang mobil.")]
        [Min(0.01f)] public float slipstreamResponse = 1f;
        /// <summary>
        /// Seconds the slipstream takes to fade after leaving it, so the car carries its extra speed while it pulls out to pass.
        /// (ID) Detik yang dibutuhkan slipstream untuk memudar setelah keluar, jadi mobil membawa kelebihan kecepatannya saat keluar untuk menyalip.
        /// </summary>
        [Tooltip("Seconds the slipstream takes to fade after leaving it.\n(ID) Detik yang dibutuhkan slipstream untuk memudar setelah keluar.")]
        [Min(0.01f)] public float slipstreamFade = 3f;

        /// <summary>
        /// Deceleration at full brake, m/s².
        /// (ID) Perlambatan saat rem penuh, m/s².
        /// </summary>
        [Header("Brakes")]
        [Tooltip("Deceleration at full brake, m/s².\n(ID) Perlambatan saat rem penuh, m/s².")]
        [Min(0)] public float brakeDeceleration = 22f;
        /// <summary>
        /// Below this forward speed (m/s) the brake pedal drives the car backwards.
        /// (ID) Di bawah kecepatan maju ini (m/s), pedal rem menjalankan mobil mundur.
        /// </summary>
        [Tooltip("Below this forward speed (m/s) the brake pedal drives the car backwards.\n(ID) Di bawah kecepatan maju ini (m/s), pedal rem menjalankan mobil mundur.")]
        [Min(0)] public float reverseThreshold = 0.8f;

        /// <summary>
        /// Body turn rate at full steer, degrees per second.
        /// (ID) Laju putar bodi saat setir penuh, derajat per detik.
        /// </summary>
        [Header("Steering (arcade)")]
        [Tooltip("Body turn rate at full steer, degrees per second.\n(ID) Laju putar bodi saat setir penuh, derajat per detik.")]
        [Min(0)] public float turnRate = 120f;
        /// <summary>
        /// Turn rate multiplier against speed ratio. Low at standstill so the car does not spin in place.
        /// (ID) Pengali laju putar terhadap rasio kecepatan. Rendah saat diam supaya mobil tidak berputar di tempat.
        /// </summary>
        [Tooltip("Turn rate multiplier against speed ratio. Low at standstill so the car does not spin in place.\n(ID) Pengali laju putar terhadap rasio kecepatan. Rendah saat diam supaya mobil tidak berputar di tempat.")]
        public AnimationCurve turnRateBySpeed = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.08f, 1f), new Keyframe(0.5f, 0.85f), new Keyframe(1f, 0.6f));
        /// <summary>
        /// How fast the steering builds up while held (full range per second).
        /// (ID) Seberapa cepat setir bertambah saat ditahan (rentang penuh per detik).
        /// </summary>
        [Tooltip("How fast the steering builds up while held (full range per second).\n(ID) Seberapa cepat setir bertambah saat ditahan (rentang penuh per detik).")]
        [Min(0.1f)] public float steerBuildUp = 4f;
        /// <summary>
        /// How fast the steering returns to centre when released (full range per second).
        /// (ID) Seberapa cepat setir kembali ke tengah saat dilepas (rentang penuh per detik).
        /// </summary>
        [Tooltip("How fast the steering returns to centre when released (full range per second).\n(ID) Seberapa cepat setir kembali ke tengah saat dilepas (rentang penuh per detik).")]
        [Min(0.1f)] public float steerRelease = 7f;
        /// <summary>
        /// Turn rate multiplier while no wheel touches the ground.
        /// (ID) Pengali laju putar saat tidak ada roda yang menapak.
        /// </summary>
        [Tooltip("Turn rate multiplier while no wheel touches the ground.\n(ID) Pengali laju putar saat tidak ada roda yang menapak.")]
        [Range(0, 1)] public float airSteerFactor = 0.25f;

        /// <summary>
        /// How quickly sideways sliding is removed, per second. High = glued, low = long drifts.
        /// (ID) Grip ban: seberapa cepat luncuran ke samping dihapus, per detik. Tinggi = lengket, rendah = drift panjang. Ini fisika mobil, sama untuk semua mobil.
        /// </summary>
        [Header("Grip (arcade)")]
        [Tooltip("How quickly sideways sliding is removed, per second. High = glued, low = long drifts.\n(ID) Grip ban: seberapa cepat luncuran ke samping dihapus, per detik. Tinggi = lengket, rendah = drift panjang. Ini fisika mobil, sama untuk semua mobil.")]
        [Min(0)] public float grip = 3.5f;
        /// <summary>
        /// Grip multiplier against speed ratio. Lower at high speed gives a little drift in fast corners.
        /// (ID) Pengali grip terhadap rasio kecepatan. Lebih rendah di kecepatan tinggi memberi sedikit drift di tikungan cepat.
        /// </summary>
        [Tooltip("Grip multiplier against speed ratio. Lower at high speed gives a little drift in fast corners.\n(ID) Pengali grip terhadap rasio kecepatan. Lebih rendah di kecepatan tinggi memberi sedikit drift di tikungan cepat.")]
        public AnimationCurve gripBySpeed = new AnimationCurve(
            new Keyframe(0f, 1.6f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0.8f));

        /// <summary>
        /// Spring length at rest, metres.
        /// (ID) Panjang pegas saat diam, meter.
        /// </summary>
        /// <summary>Arcade models: hardest cornering with all wheels on grass or sand, m/s². Driving straight is not affected; turning fast runs wide
        /// and turning slowly grips. 0 = off (the surface only lowers the grip). Set from code, so saved profiles never change.
        /// (ID) Model arcade: daya belok terkuat saat semua roda di rumput atau pasir, m/s². Jalan lurus tidak terpengaruh; belok kencang melebar,
        /// (ID) belok pelan tetap menggigit. 0 = mati (permukaan hanya menurunkan grip). Diisi dari kode, jadi profil tersimpan tidak berubah.</summary>
        [System.NonSerialized] public float looseCornerAccel;

        [Header("Suspension")]
        [Tooltip("Spring length at rest, metres.\n(ID) Panjang pegas saat diam, meter.")]
        [Min(0.05f)] public float suspensionLength = 0.35f;
        /// <summary>
        /// Spring stiffness per wheel, N/m.
        /// (ID) Kekakuan pegas per roda, N/m.
        /// </summary>
        [Tooltip("Spring stiffness per wheel, N/m.\n(ID) Kekakuan pegas per roda, N/m.")]
        [Min(0)] public float springStiffness = 35000f;
        /// <summary>
        /// Damper per wheel, N·s/m.
        /// (ID) Peredam per roda, N·s/m.
        /// </summary>
        [Tooltip("Damper per wheel, N·s/m.\n(ID) Peredam per roda, N·s/m.")]
        [Min(0)] public float springDamping = 3500f;
        [Min(0.05f)] public float wheelRadius = 0.35f;
        /// <summary>
        /// Physics layers the wheels stand on.
        /// (ID) Layer fisika tempat roda berpijak.
        /// </summary>
        [Tooltip("Physics layers the wheels stand on.\n(ID) Layer fisika tempat roda berpijak.")]
        public LayerMask groundLayers = ~0;

        /// <summary>
        /// Front wheel steer angle shown on the wheel models at full steer, degrees.
        /// (ID) Sudut belok roda depan yang ditampilkan saat setir penuh, derajat.
        /// </summary>
        [Header("Visual")]
        [Tooltip("Front wheel steer angle shown on the wheel models at full steer, degrees.\n(ID) Sudut belok roda depan yang ditampilkan saat setir penuh, derajat.")]
        [Range(0, 60)] public float visualSteerAngle = 30f;
        /// <summary>
        /// Body lean to the outside of a corner, degrees per m/s² of sideways acceleration (visual only).
        /// (ID) Kemiringan bodi ke luar tikungan, derajat per m/s² percepatan samping (hanya tampilan).
        /// </summary>
        [Tooltip("Body lean to the outside of a corner, degrees per m/s² of sideways acceleration (visual only).\n(ID) Kemiringan bodi ke luar tikungan, derajat per m/s² percepatan samping (hanya tampilan).")]
        [Range(0, 2)] public float bodyRollPerAccel = 0.12f;
        /// <summary>
        /// Largest body lean, degrees.
        /// (ID) Kemiringan bodi terbesar, derajat.
        /// </summary>
        [Tooltip("Largest body lean, degrees.\n(ID) Kemiringan bodi terbesar, derajat.")]
        [Range(0, 15)] public float maxBodyRoll = 1.5f;
        /// <summary>
        /// Nose dive when braking / squat when accelerating, degrees per m/s² (visual only).
        /// (ID) Moncong menunduk saat mengerem / belakang turun saat ngegas, derajat per m/s² (hanya tampilan).
        /// </summary>
        [Tooltip("Nose dive when braking / squat when accelerating, degrees per m/s² (visual only).\n(ID) Moncong menunduk saat mengerem / belakang turun saat ngegas, derajat per m/s² (hanya tampilan).")]
        [Range(0, 1)] public float bodyPitchPerAccel = 0.05f;
        [Range(0, 10)] public float maxBodyPitch = 1f;
        /// <summary>
        /// How quickly the lean follows, 1/s.
        /// (ID) Seberapa cepat kemiringan mengikuti, 1/s.
        /// </summary>
        [Tooltip("How quickly the lean follows, 1/s.\n(ID) Seberapa cepat kemiringan mengikuti, 1/s.")]
        [Min(0.1f)] public float bodyLeanFollow = 6f;
    }
}
