using UnityEngine;

namespace RacingNpc
{
    /// <summary>
    /// Research driver: every car drives with the same settings; the only difference is
    /// cornering caution c. Corner speed comes from the sideways acceleration the driver accepts:
    /// a = maxCornerAccel × (1 − c). c = 0 is the kit's own top limit, so no car corners faster than that.
    /// It also opens the throttle more gently while the car is still turning (exitCaution).
    /// Everything else (top speed, braking, racing line, reaction) is fixed and has no randomness.
    ///
    /// (ID) Sopir penelitian: semua mobil memakai setelan yang sama; satu-satunya pembeda adalah
    /// (ID) kehati-hatian menikung c. Kecepatan tikungan berasal dari percepatan samping yang diterima sopir:
    /// (ID) a = maxCornerAccel × (1 − c). c = 0 adalah batas tercepat kit, jadi tidak ada mobil yang menikung lebih cepat.
    /// (ID) Sopir juga lebih pelan menginjak gas selama mobil masih berbelok (exitCaution).
    /// (ID) Hal lain (kecepatan puncak, rem, garis balap, reaksi) dikunci dan tanpa unsur acak.
    /// </summary>
    [RequireComponent(typeof(RacingDriver))]
    [DefaultExecutionOrder(-50)]
    public class CautionDriver : MonoBehaviour
    {
        /// <summary>
        /// Cornering caution c (0 = kit limit, higher = slower in corners).
        /// (ID) Kehati-hatian menikung c (0 = batas kit, lebih tinggi = lebih lambat di tikungan).
        /// </summary>
        [Tooltip("Cornering caution c (0 = kit limit, higher = slower in corners).\n(ID) Kehati-hatian menikung c (0 = batas kit, lebih tinggi = lebih lambat di tikungan).")]
        [Range(0f, 0.95f)] public float caution = 0f;

        /// <summary>
        /// Sideways acceleration at c = 0, m/s² (the RacingDriver value at skill 1).
        /// (ID) Percepatan samping pada c = 0, m/s² (nilai RacingDriver di skill 1). Ini keberanian sopir, bukan grip ban.
        /// </summary>
        [Header("Fixed for all cars")]
        [Tooltip("Sideways acceleration at c = 0, m/s² (the RacingDriver value at skill 1).\n(ID) Percepatan samping pada c = 0, m/s² (nilai RacingDriver di skill 1). Ini keberanian sopir, bukan grip ban.")]
        public float maxCornerAccel = 11f;
        /// <summary>
        /// Fixed brake confidence for every car.
        /// (ID) Kepercayaan rem yang sama untuk semua mobil.
        /// </summary>
        public float brakeConfidence = 0.8f;
        /// <summary>
        /// How much of the racing line every car follows (same for all cars).
        /// (ID) Seberapa banyak garis balap diikuti, sama untuk semua mobil.
        /// </summary>
        [UnityEngine.Serialization.FormerlySerializedAs("racingLine")]
        public float racingLineUse = 0.85f;
        /// <summary>
        /// Fixed reaction time for every car, s.
        /// (ID) Waktu reaksi yang sama untuk semua mobil, detik.
        /// </summary>
        public float reaction = 0.08f;
        /// <summary>
        /// Careful on the throttle while still turning: pedal limit = 1 - exitCaution x c x (bend / exitBend). 0 = off.
        /// (ID) Hati-hati menginjak gas saat masih berbelok: batas pedal = 1 - exitCaution x c x (belokan / exitBend). 0 = mati.
        /// </summary>
        [Tooltip("Careful on the throttle while still turning: pedal limit = 1 - exitCaution x c x (bend / exitBend). 0 = off.\n(ID) Hati-hati menginjak gas saat masih berbelok: batas pedal = 1 - exitCaution x c x (belokan / exitBend). 0 = mati.")]
        [Range(0f, 1f)] public float exitCaution = 1f;
        /// <summary>
        /// Bend (degrees per metre) at which the throttle limit is full. 1 deg/m is about a 57 m radius.
        /// (ID) Belokan (derajat per meter) saat batas gas penuh berlaku. 1 derajat/m sekitar jari-jari 57 m.
        /// </summary>
        [Tooltip("Bend (degrees per metre) at which the throttle limit is full. 1 deg/m is about a 57 m radius.\n(ID) Belokan (derajat per meter) saat batas gas penuh berlaku. 1 derajat/m sekitar jari-jari 57 m.")]
        public float exitBend = 1f;

        /// <summary>
        /// The driver being set.
        /// (ID) Sopir yang diatur.
        /// </summary>
        RacingDriver driver;
        /// <summary>
        /// Where the car is on the track.
        /// (ID) Posisi mobil di lintasan.
        /// </summary>
        RaceProgress progress;

        /// <summary>Throttle limit used now (1 = none).
        /// (ID) Batas gas yang dipakai sekarang (1 = tanpa batas).</summary>
        public float ThrottleLimit { get; private set; } = 1f;

        /// <summary>Sideways acceleration used now, m/s².
        /// (ID) Percepatan samping yang dipakai sekarang, m/s².</summary>
        public float CornerAccel => maxCornerAccel * (1f - Mathf.Clamp01(caution));

        /// <summary>
        /// Unity: called once when the object is created.
        /// (ID) Unity: dipanggil sekali saat objek dibuat.
        /// </summary>
        void Awake() => Apply();
        /// <summary>
        /// Unity: called every physics step (0.02 s).
        /// (ID) Unity: dipanggil tiap langkah fisika (0,02 s).
        /// </summary>
        void FixedUpdate() => Apply();
        /// <summary>
        /// Unity: called when a value changes in the Inspector.
        /// (ID) Unity: dipanggil saat nilai diubah di Inspector.
        /// </summary>
        void OnValidate() { if (Application.isPlaying) Apply(); }

        /// <summary>(ID) Mengunci semua setelan RacingDriver sama untuk semua mobil; yang berbeda hanya c.</summary>
        void Apply()
        {
            if (!driver) driver = GetComponent<RacingDriver>();
            driver.SetDifficulty(1f);
            float g = CornerAccel;
            driver.cornerAccel = new Vector2(g, g);
            driver.topSpeedShare = Vector2.one;
            driver.brakeConfidence = new Vector2(brakeConfidence, brakeConfidence);
            driver.racingLineUse = new Vector2(racingLineUse, racingLineUse);
            driver.steerWobble = Vector2.zero;
            driver.reaction = new Vector2(reaction, reaction);

            // B: a careful driver also opens the throttle gently until the car is straight again.
            // (ID) B: sopir yang hati-hati juga menginjak gas pelan sampai mobil lurus kembali. Batas gas = 1 − exitCaution × c × (belokan / exitBend).
            if (!progress) progress = GetComponent<RaceProgress>();
            float bend = progress && progress.Track ? progress.Track.CurvatureAt(progress.WaypointIndex) : 0f;
            ThrottleLimit = 1f - exitCaution * Mathf.Clamp01(caution) * Mathf.Clamp01(bend / Mathf.Max(0.01f, exitBend));
            driver.throttleLimit = ThrottleLimit;
        }
    }
}
