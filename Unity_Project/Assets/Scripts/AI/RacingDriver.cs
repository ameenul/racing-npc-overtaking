using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace RacingNpc
{
    /// <summary>Difficulty presets. (ID) Pilihan tingkat kesulitan.</summary>
    public enum AIDifficulty { Easy, Medium, Hard, Custom }

    /// <summary>What set the AI's wanted speed in the last step (for debugging and logs).
    /// (ID) Apa yang menentukan kecepatan yang diinginkan AI di langkah terakhir (untuk debug dan catatan).</summary>
    public enum SpeedLimit
    {
        /// <summary>Own top speed (incl. slipstream). (ID) Kecepatan puncak sendiri (termasuk slipstream).</summary>
        Free,
        /// <summary>A car beside it and no room for both: the one further back drops back. (ID) Mobil di sebelah dan ruang tidak cukup: yang lebih di belakang mundur.</summary>
        Corridor,
        /// <summary>Following a car ahead in its lane. (ID) Mengikuti mobil di depan di lajurnya.</summary>
        Follow,
        /// <summary>A corner ahead. (ID) Tikungan di depan.</summary>
        Corner,
    }

    /// <summary>
    /// Racing AI with one skill value from 0 (beginner) to 1 (expert).
    /// Skill sets corner speed, braking, top speed, how much of the racing line it uses,
    /// reaction and steering wobble. It drives only through <see cref="Car.SetControls"/>,
    /// so it obeys the same physics as a player.
    /// Call <see cref="SetDifficulty"/> at any time during the race to change the skill.
    ///
    /// Each physics step runs these processes in order:
    /// 1 ReadSituation, 2 PlanLine, 3 AvoidTraffic, 4 Recover, 5 Steer, 6 PlanSpeed, 7 Pedals.
    ///
    /// (ID) AI balap dengan satu nilai skill dari 0 (pemula) sampai 1 (ahli).
    /// Skill mengatur kecepatan di tikungan, pengereman, kecepatan puncak, seberapa banyak memotong
    /// tikungan, waktu reaksi, dan goyangan setir. AI hanya menyetir lewat Car.SetControls,
    /// jadi tunduk pada fisika yang sama dengan pemain. SetDifficulty bisa dipanggil kapan saja.
    ///
    /// (ID) Tiap langkah fisika menjalankan proses ini berurutan:
    /// (ID) 1 Baca keadaan, 2 Rencana garis, 3 Hindari mobil lain, 4 Pulih dari macet,
    /// (ID) 5 Setir, 6 Rencana kecepatan, 7 Pedal.
    /// </summary>
    [RequireComponent(typeof(Car))]
    public class RacingDriver : MonoBehaviour
    {
        // =====================================================================
        // SETTINGS (Inspector)  /  (ID) SETELAN (Inspector)
        // =====================================================================

        /// <summary>
        /// Easy, Medium and Hard use fixed skill values. Custom uses the slider below.
        /// (ID) Easy, Medium, dan Hard memakai skill tetap. Custom memakai slider di bawah.
        /// </summary>
        [Header("Difficulty")]
        [Tooltip("Easy, Medium and Hard use fixed skill values. Custom uses the slider below.\n(ID) Easy, Medium, dan Hard memakai skill tetap. Custom memakai slider di bawah.")]
        public AIDifficulty preset = AIDifficulty.Medium;
        /// <summary>
        /// Skill used when the preset is Custom (0 = beginner, 1 = expert).
        /// (ID) Skill yang dipakai kalau preset Custom (0 = pemula, 1 = ahli).
        /// </summary>
        [Tooltip("Skill used when the preset is Custom (0 = beginner, 1 = expert).\n(ID) Skill yang dipakai kalau preset Custom (0 = pemula, 1 = ahli).")]
        [Range(0f, 1f)] public float difficulty = 0.5f;

        /// <summary>
        /// Driver choice, not tyre grip: sideways acceleration the driver dares to use in corners, m/s². Higher = faster through corners.
        /// (ID) Pilihan sopir, bukan grip ban: percepatan samping yang berani dipakai sopir di tikungan, m/s². Lebih tinggi = lebih cepat di tikungan.
        /// </summary>
        [Header("Skill ranges (value at skill 0 → value at skill 1)")]
        [Tooltip("Driver choice, not tyre grip: sideways acceleration the driver dares to use in corners, m/s². Higher = faster through corners.\n(ID) Pilihan sopir, bukan grip ban: percepatan samping yang berani dipakai sopir di tikungan, m/s². Lebih tinggi = lebih cepat di tikungan.")]
        [UnityEngine.Serialization.FormerlySerializedAs("cornerGrip")]
        public Vector2 cornerAccel = new Vector2(6.5f, 11f);
        /// <summary>
        /// Share of the car's top speed it will use.
        /// (ID) Bagian dari kecepatan puncak mobil yang dipakai.
        /// </summary>
        [Tooltip("Share of the car's top speed it will use.\n(ID) Bagian dari kecepatan puncak mobil yang dipakai.")]
        public Vector2 topSpeedShare = new Vector2(0.8f, 1f);
        /// <summary>
        /// Share of the brake power it counts on when planning. Lower = brakes earlier.
        /// (ID) Bagian dari tenaga rem yang diandalkan saat merencanakan. Lebih rendah = mengerem lebih awal.
        /// </summary>
        [Tooltip("Share of the brake power it counts on when planning. Lower = brakes earlier.\n(ID) Bagian dari tenaga rem yang diandalkan saat merencanakan. Lebih rendah = mengerem lebih awal.")]
        public Vector2 brakeConfidence = new Vector2(0.45f, 0.8f);
        /// <summary>
        /// How much of the racing line it follows (0 = stays on the waypoints in the centre, 1 = full racing line).
        /// (ID) Seberapa banyak garis balap diikuti (0 = tetap di waypoint tengah jalan, 1 = garis balap penuh).
        /// </summary>
        [Tooltip("How much of the racing line it follows (0 = stays on the waypoints in the centre, 1 = full racing line).\n(ID) Seberapa banyak garis balap diikuti (0 = tetap di waypoint tengah jalan, 1 = garis balap penuh).")]
        [UnityEngine.Serialization.FormerlySerializedAs("racingLine")]
        public Vector2 racingLineUse = new Vector2(0.1f, 0.85f);
        /// <summary>
        /// Random steering wobble (share of full lock).
        /// (ID) Goyangan setir acak (bagian dari setir penuh).
        /// </summary>
        [Tooltip("Random steering wobble (share of full lock).\n(ID) Goyangan setir acak (bagian dari setir penuh).")]
        public Vector2 steerWobble = new Vector2(0.12f, 0.01f);
        /// <summary>
        /// Reaction time for pedals, seconds.
        /// (ID) Waktu reaksi pedal, detik.
        /// </summary>
        [Tooltip("Reaction time for pedals, seconds.\n(ID) Waktu reaksi pedal, detik.")]
        public Vector2 reaction = new Vector2(0.35f, 0.08f);

        /// <summary>
        /// Side of the start grid this car starts on, metres from the centre line (− = left column, + = right column). Set by the scene builder from the grid slot. Fades out after the start.
        /// (ID) Sisi grid start tempat mobil ini mulai, meter dari garis tengah (− = kolom kiri, + = kolom kanan). Diisi otomatis oleh pembuat scene sesuai slot grid. Memudar setelah start.
        /// </summary>
        [Header("Driving")]
        [Tooltip("Side of the start grid this car starts on, metres from the centre line (− = left column, + = right column). Set by the scene builder from the grid slot. Fades out after the start.\n(ID) Sisi grid start tempat mobil ini mulai, meter dari garis tengah (− = kolom kiri, + = kolom kanan). Diisi otomatis oleh pembuat scene sesuai slot grid. Memudar setelah start.")]
        [UnityEngine.Serialization.FormerlySerializedAs("laneOffset")]
        public float startLaneOffset = 0f;
        /// <summary>
        /// Race distance after the start over which the start lane fades to zero, metres.
        /// (ID) Jarak tempuh setelah start sampai lajur start hilang (kembali ke garis balap), meter.
        /// </summary>
        [Tooltip("Race distance after the start over which the start lane fades to zero, metres.\n(ID) Jarak tempuh setelah start sampai lajur start hilang (kembali ke garis balap), meter.")]
        [UnityEngine.Serialization.FormerlySerializedAs("laneFadeDistance")]
        public float startLaneFadeDistance = 250f;
        /// <summary>
        /// Aim point distance ahead at standstill, metres.
        /// (ID) Jarak titik bidik di depan saat diam, meter.
        /// </summary>
        [Tooltip("Aim point distance ahead at standstill, metres.\n(ID) Jarak titik bidik di depan saat diam, meter.")]
        public float lookAheadBase = 8f;
        /// <summary>
        /// Extra aim distance per m/s of speed (seconds of travel).
        /// (ID) Tambahan jarak bidik per m/s kecepatan (detik perjalanan). Makin kencang, makin jauh membidik.
        /// </summary>
        [Tooltip("Extra aim distance per m/s of speed (seconds of travel).\n(ID) Tambahan jarak bidik per m/s kecepatan (detik perjalanan). Makin kencang, makin jauh membidik.")]
        public float lookAheadTime = 0.55f;
        /// <summary>
        /// Steering response: full lock at this angle to the target, degrees (smaller = sharper).
        /// (ID) Respons setir: setir penuh pada sudut ini ke target, derajat (lebih kecil = lebih tajam).
        /// </summary>
        [Tooltip("Steering response: full lock at this angle to the target, degrees (smaller = sharper).\n(ID) Respons setir: setir penuh pada sudut ini ke target, derajat (lebih kecil = lebih tajam).")]
        public float fullSteerAngle = 25f;
        /// <summary>
        /// Throttle response: pedal per m/s below the target speed.
        /// (ID) Respons gas: pedal per m/s di bawah kecepatan tujuan.
        /// </summary>
        [Tooltip("Throttle response: pedal per m/s below the target speed.\n(ID) Respons gas: pedal per m/s di bawah kecepatan tujuan.")]
        public float throttleResponse = 0.5f;
        /// <summary>
        /// Brake response: pedal per m/s above the target speed.
        /// (ID) Respons rem: pedal per m/s di atas kecepatan tujuan.
        /// </summary>
        [Tooltip("Brake response: pedal per m/s above the target speed.\n(ID) Respons rem: pedal per m/s di atas kecepatan tujuan.")]
        public float brakeResponse = 0.35f;
        /// <summary>
        /// Room kept between its centre and the road edge, metres.
        /// (ID) Jarak yang dijaga antara tengah mobil dan pinggir jalan, meter.
        /// </summary>
        [Tooltip("Room kept between its centre and the road edge, metres.\n(ID) Jarak yang dijaga antara tengah mobil dan pinggir jalan, meter.")]
        public float edgeMargin = 2.6f;

        /// <summary>
        /// Starts moving aside when it would hit a car ahead within this many seconds.
        /// (ID) Mulai menyingkir kalau akan menabrak mobil di depan dalam sekian detik.
        /// </summary>
        [Header("Traffic (like a player: look ahead, keep side room, back out when stuck)")]
        [Tooltip("Starts moving aside when it would hit a car ahead within this many seconds.\n(ID) Mulai menyingkir kalau akan menabrak mobil di depan dalam sekian detik.")]
        public float avoidImpactTime = 2f;
        /// <summary>
        /// How far ahead it looks for cars, metres.
        /// (ID) Seberapa jauh ke depan melihat mobil lain, meter.
        /// </summary>
        [Tooltip("How far ahead it looks for cars, metres.\n(ID) Seberapa jauh ke depan melihat mobil lain, meter.")]
        public float forwardSensor = 40f;
        /// <summary>
        /// Side room kept from a car alongside, metres (centre to centre).
        /// (ID) Jarak samping yang dijaga dari mobil di sebelah, meter (tengah ke tengah).
        /// </summary>
        [Tooltip("Side room kept from a car alongside, metres (centre to centre).\n(ID) Jarak samping yang dijaga dari mobil di sebelah, meter (tengah ke tengah).")]
        public float sideRoom = 3.2f;
        /// <summary>
        /// Gap kept behind the car ahead (bumper to bumper) when following, metres.
        /// (ID) Jarak yang dijaga di belakang mobil depan (bemper ke bemper) saat mengikuti, meter.
        /// </summary>
        [Tooltip("Gap kept behind the car ahead (bumper to bumper) when following, metres.\n(ID) Jarak yang dijaga di belakang mobil depan (bemper ke bemper) saat mengikuti, meter.")]
        public float followGap = 2.5f;
        /// <summary>
        /// Its own braking it counts on when following, m/s². It never closes in faster than it could still stop behind the car ahead, even if that car brakes fully.
        /// (ID) Rem sendiri yang diandalkan saat mengikuti, m/s². Tidak pernah mendekat lebih cepat dari yang masih bisa berhenti di belakang mobil depan, walau mobil itu mengerem penuh.
        /// </summary>
        [Tooltip("Its own braking it counts on when following, m/s². It never closes in faster than it could still stop behind the car ahead, even if that car brakes fully.\n(ID) Rem sendiri yang diandalkan saat mengikuti, m/s². Tidak pernah mendekat lebih cepat dari yang masih bisa berhenti di belakang mobil depan, walau mobil itu mengerem penuh.")]
        public float ownFollowBrake = 20f;
        /// <summary>
        /// Reaction time allowed for when following, seconds: the distance covered in this time is kept free as well.
        /// (ID) Waktu reaksi yang diperhitungkan saat mengikuti, detik: jarak yang ditempuh dalam waktu ini juga dijaga kosong.
        /// </summary>
        [Tooltip("Reaction time allowed for when following, seconds: the distance covered in this time is kept free as well.\n(ID) Waktu reaksi yang diperhitungkan saat mengikuti, detik: jarak yang ditempuh dalam waktu ini juga dijaga kosong.")]
        public float followReaction = 0.2f;
        /// <summary>
        /// How far ahead in time it predicts where other cars move sideways, seconds.
        /// (ID) Seberapa jauh ke depan (waktu) ia memperkirakan gerak samping mobil lain, detik.
        /// </summary>
        [Tooltip("How far ahead in time it predicts where other cars move sideways, seconds.\n(ID) Seberapa jauh ke depan (waktu) ia memperkirakan gerak samping mobil lain, detik.")]
        public float laneLookAhead = 0.8f;
        /// <summary>
        /// How fast it changes lane, metres per second.
        /// (ID) Kecepatan pindah lajur, meter per detik.
        /// </summary>
        [Tooltip("How fast it changes lane, metres per second.\n(ID) Kecepatan pindah lajur, meter per detik.")]
        public float laneChangeRate = 5f;
        /// <summary>
        /// Backs out when slower than 2 m/s for this many seconds.
        /// (ID) Mundur kalau lebih pelan dari 2 m/s selama sekian detik.
        /// </summary>
        [Tooltip("Backs out when slower than 2 m/s for this many seconds.\n(ID) Mundur kalau lebih pelan dari 2 m/s selama sekian detik.")]
        public float stuckTime = 2f;

        /// <summary>Seconds ahead it checks whether its own sideways speed runs into a slower car (0 = off).
        /// (ID) Berapa detik ke depan ia memeriksa apakah gerak sampingnya sendiri menabrak mobil yang lebih pelan (0 = mati).</summary>
        [System.NonSerialized] public float ownDriftTime;

        /// <summary>
        /// Bend within this many seconds: a car behind another gives way before both lines meet, also when it is beside its lane. 0 = off.
        /// (ID) Ada tikungan dalam sekian detik: mobil yang di belakang mengalah sebelum kedua garis bertemu, juga kalau lajurnya di samping. 0 = mati.
        /// </summary>
        [System.NonSerialized] public float yieldBeforeBend;

        /// <summary>
        /// Looks this many seconds ahead whether its lane will be closed by a car ahead, and gives way only then. 0 = off.
        /// (ID) Menebak sekian detik ke depan apakah jalurnya bakal ditutup mobil di depan, dan hanya mengalah kalau begitu. 0 = mati.
        /// </summary>
        [System.NonSerialized] public float laneForesight;
        /// <summary>Foresight: no giving way when it is past before the lane closes, or when less than this share of a car length behind.
        /// (ID) Tebakan jalur: tidak mengalah kalau sudah lewat sebelum jalurnya tertutup, atau kalau tertinggal kurang dari bagian panjang mobil ini.</summary>
        [System.NonSerialized] public bool foresightPass = true;
        [System.NonSerialized] public float foresightOverlap = 0.5f;
        /// <summary>Giving way: gap it leaves to the car ahead, m, and the share of full braking it counts on. (ID) Saat mengalah: jarak yang disisakan ke mobil depan, m, dan bagian rem penuh yang diandalkan.</summary>
        [System.NonSerialized] public float giveWayGap = 1.5f, giveWayBrake = 0.8f;
        /// <summary>Patience: held up by the same car for this long, s, it gives way less for boldTime seconds, then is patient again. 0 = always patient.
        /// (ID) Batas sabar: tertahan mobil yang sama selama ini, detik, ia lebih sedikit mengalah selama boldTime detik, lalu sabar lagi. 0 = selalu sabar.</summary>
        [System.NonSerialized] public float patience, boldTime = 15f;
        /// <summary>Giving way: a car ahead that is braking is expected to go on braking for this long, s. 0 = its speed now.
        /// (ID) Saat mengalah: mobil depan yang sedang mengerem dianggap terus mengerem selama ini, detik. 0 = pakai lajunya sekarang.</summary>
        [System.NonSerialized] public float brakeLightTime;
        /// <summary>Cars it does not give way to when its lane is only about to close; it still follows and brakes for them in its lane. Null = gives way to every car.
        /// (ID) Mobil yang tidak diberi jalan kalau jalurnya baru bakal tertutup; ia tetap mengikuti dan mengerem kalau mobil itu ada di jalurnya. Null = mengalah ke semua mobil.</summary>
        [System.NonSerialized] public System.Collections.Generic.List<Car> firmWith;
        /// <summary>True: never gives way to firmWith; false: late and only just, as when its patience is over. (ID) Benar: tidak pernah mengalah ke firmWith; salah: mengalah telat dan tipis, seperti saat sabarnya habis.</summary>
        [System.NonSerialized] public bool firmNever;

        /// <summary>Dynamic passing line: picks a free gap on the road among all cars nearby. False = the old rule (left or right of the car ahead).
        /// (ID) Garis salip dinamis: memilih celah kosong di jalan di antara semua mobil sekitar. False = aturan lama (kiri atau kanan mobil depan).</summary>
        [System.NonSerialized] public bool dynamicLine;
        /// <summary>Keeps room for cars beside it (the corridor). (ID) Menyisakan ruang untuk mobil di samping (koridor).</summary>
        [System.NonSerialized] public bool seesBeside = true;
        /// <summary>Guesses whether its lane will be closed, and then gives way. (ID) Menebak apakah jalurnya bakal tertutup, lalu mengalah.</summary>
        [System.NonSerialized] public bool guessesLane = true;
        /// <summary>Fuzzy overtaking rules after Onieva et al. 2010 instead of the rules of this kit. (ID) Aturan fuzzy menyalip dari Onieva dkk. 2010, bukan aturan kit ini.</summary>
        [System.NonSerialized] public bool fuzzyPassing;
        /// <summary>Changes that fit the fuzzy rules to a full circuit with many cars, each includes the ones before: 0 = as in the paper, 1 = keeps the safe distance of this kit (step 3),
        /// 2 = time to collision from the speed it could drive alone, so a held-up car still looks for a way past, 3 = "Parallel" and "Near" measured with the length of these cars, 4 = the rules of all nearby cars are added up instead of only the strongest.
        /// (ID) Penyesuaian aturan fuzzy untuk sirkuit penuh dengan banyak mobil, tiap angka mencakup yang sebelumnya: 0 = seperti makalah, 1 = menjaga jarak aman kit ini (langkah 3),
        /// (ID) 2 = sisa waktu tabrakan dihitung dari laju kalau sendirian, supaya mobil yang tertahan tetap mencari jalan, 3 = "Parallel" dan "Near" memakai panjang mobil ini, 4 = aturan semua mobil di sekitar dijumlah, bukan hanya yang terkuat.</summary>
        [System.NonSerialized] public int fuzzyFit;
        /// <summary>Takes the fuzzy lane at once while a car is beside it, as the driver of this kit does. (ID) Langsung menuju lajur fuzzy selama ada mobil di sampingnya, seperti sopir kit ini.</summary>
        [System.NonSerialized] public bool fuzzyAtOnce;
        /// <summary>Keeps the safe distance to cars in its lane at any distance, not only inside forwardSensor; passing still starts inside it.
        /// (ID) Menjaga jarak aman ke mobil di lajurnya pada jarak berapa pun, tidak hanya di dalam forwardSensor; menyalip tetap dimulai di dalamnya.</summary>
        [System.NonSerialized] public bool safeAnywhere;
        /// <summary>Giving way also keeps the safe distance of FollowSafely, so there is no sudden braking once the lanes meet.
        /// (ID) Saat mengalah juga menjaga jarak aman FollowSafely, supaya tidak mengerem mendadak begitu jalurnya bertemu.</summary>
        [System.NonSerialized] public bool giveWaySafe;
        /// <summary>1 = the side positions of the coming seconds come from the real side speeds; 2 = the gap is worked out too, and it gives way only when both meet. 0 = the old guess.
        /// (ID) 1 = posisi samping beberapa saat lagi dihitung dari kecepatan samping yang nyata; 2 = jarak depan-belakang juga dihitung, dan hanya mengalah kalau keduanya bertemu. 0 = tebakan lama.</summary>
        [System.NonSerialized] public int realMeet;
        /// <summary>Above 0: how far ahead it looks is worked out from the speed difference (the time needed to lose it, plus this many seconds) instead of the fixed laneForesight.
        /// (ID) Di atas 0: sejauh mana ia melihat dihitung dari selisih kecepatan (waktu untuk menghilangkan selisih itu, ditambah sekian detik), bukan laneForesight yang tetap.</summary>
        [System.NonSerialized] public float lookMargin;
        /// <summary>Knows from how far the car ahead already keeps room for it: the same distance KeepCorridor uses. (ID) Tahu sejak jarak berapa mobil depan sudah memberi ruang: jarak yang sama dengan KeepCorridor.</summary>
        [System.NonSerialized] public bool knowsRoom;
        /// <summary>Slows before the room between two cars, or a car and the road edge, runs out; how much follows from the time left. (ID) Melambat sebelum celah di antara dua mobil, atau mobil dan pinggir jalan, habis; besarnya dihitung dari waktu yang tersisa.</summary>
        [System.NonSerialized] public bool squeezeEarly;
        /// <summary>Starts looking for a gap this many seconds before it would have to brake. (ID) Mulai mencari celah sekian detik sebelum terpaksa mengerem.</summary>
        [System.NonSerialized] public float passPrepare = 2f;
        /// <summary>Extra room (separation) from the nearest car, m, only inside the gap. (ID) Ruang tambahan (separation) dari mobil terdekat, m, hanya di dalam celah.</summary>
        [System.NonSerialized] public float passPush = 0.5f;
        /// <summary>Keeps looking for a gap while held up behind a car: extra distance, seconds of travel. (ID) Tetap mencari celah saat tertahan di belakang mobil: jarak tambahan, detik perjalanan.</summary>
        [System.NonSerialized] public float passHeld = 0.3f;
        /// <summary>Share of full braking expected of the car ahead while moving out of its lane (1 = worst case). (ID) Bagian rem penuh yang diperkirakan dari mobil depan selama keluar dari lajurnya (1 = kemungkinan terburuk).</summary>
        [System.NonSerialized] public float passWorst = 1f;
        /// <summary>A braking car off the racing line is expected to return to it (0 = no, 1 = within 1.5 s). (ID) Mobil yang mengerem di luar garis balap dianggap kembali ke garis (0 = tidak, 1 = dalam 1,5 detik).</summary>
        [System.NonSerialized] public float passReturn = 1f;
        /// <summary>Expects that return already this long before a corner, s (0 = only when it brakes). (ID) Menebak kembalinya sudah sekian detik sebelum tikungan (0 = hanya saat ia mengerem).</summary>
        [System.NonSerialized] public float passCorner = 2.5f;
        /// <summary>Shared plan between the opponents: planned once per step from the front car to the last, and each reads the plans of the others. Never true for a player's car, and never knows a player's plan.
        /// (ID) Rencana bersama antar-lawan: dihitung sekali per langkah dari mobil terdepan sampai terakhir, dan tiap mobil membaca rencana yang lain. Tidak pernah untuk mobil pemain, dan tidak pernah tahu rencana pemain.</summary>
        [System.NonSerialized] public bool sharePlan;
        /// <summary>How far ahead a told side movement counts, s. (ID) Sejauh mana gerak samping yang diberitahukan dihitung, detik.</summary>
        [System.NonSerialized] public float planReach = 0.5f;
        /// <summary>Extra braking kept in reserve on top of the planned braking of an opponent ahead (share of full braking). (ID) Cadangan rem di atas rencana rem lawan di depan (bagian dari rem penuh).</summary>
        [System.NonSerialized] public float planMargin = 0.25f;
        /// <summary>How far ahead the side movement of other cars is guessed, s. (ID) Sejauh mana gerak samping mobil lain ditebak, detik.</summary>
        [System.NonSerialized] public float passSoon = 0.5f;
        /// <summary>A braking car ahead is expected to go on braking for this long, s. (ID) Mobil depan yang sedang mengerem dianggap terus mengerem selama ini, detik.</summary>
        [System.NonSerialized] public float passBrakeLight = 1f;
        /// <summary>Share of the bend of the passing line itself used for the corner speed (0 = bend of the racing line). (ID) Bagian lengkungan garis salip sendiri untuk kecepatan tikungan (0 = lengkungan garis balap).</summary>
        [System.NonSerialized] public float passBend;
        bool Firm(RaceProgress o) => firmWith != null && firmWith.Contains(o.Car);
        RaceProgress heldBehind;
        float heldTime;
        bool Bold => patience > 0f && heldTime > patience;

        /// <summary>Upper limit on the throttle pedal, set each physics step by other components (1 = none).
        /// (ID) Batas atas pedal gas, bisa diisi komponen lain tiap langkah fisika (1 = tanpa batas).</summary>
        [System.NonSerialized] public float throttleLimit = 1f;

        /// <summary>Optional faster line. Empty = the simple built-in line.
        /// (ID) Garis balap yang lebih cepat, boleh kosong. Kosong = garis sederhana bawaan.</summary>
        [System.NonSerialized] public FastLine fastLine;

        /// <summary>The skill in use now (0..1). (ID) Skill yang sedang dipakai (0..1).</summary>
        public float Skill => preset switch
        {
            AIDifficulty.Easy => 0.15f,
            AIDifficulty.Medium => 0.5f,
            AIDifficulty.Hard => 0.9f,
            _ => Mathf.Clamp01(difficulty),
        };

        /// <summary>Sets a custom skill (0..1) at any time. (ID) Mengatur skill sendiri (0..1) kapan saja.</summary>
        public void SetDifficulty(float skill)
        {
            preset = AIDifficulty.Custom;
            difficulty = Mathf.Clamp01(skill);
        }

        // =====================================================================
        // INTERNAL STATE  /  (ID) KEADAAN DALAM
        // =====================================================================

        // --- Parts and car size / (ID) Komponen dan ukuran mobil ---
        /// <summary>
        /// the car it drives
        /// (ID) mobil yang disetir
        /// </summary>
        Car car;
        /// <summary>
        /// where this car is on the track
        /// (ID) posisi mobil ini di lintasan
        /// </summary>
        RaceProgress progress;
        /// <summary>
        /// car width from the collider, m
        /// (ID) lebar mobil dari collider, m
        /// </summary>
        float carWidth = 1.9f;
        /// <summary>
        /// car length from the collider, m
        /// (ID) panjang mobil dari collider, m
        /// </summary>
        float carLength = 4.5f;
        /// <summary>
        /// makes each car's steering wobble different
        /// (ID) agar goyangan setir tiap mobil berbeda
        /// </summary>
        float noiseSeed;

        // --- Kept between steps / (ID) Disimpan antar langkah ---
        /// <summary>
        /// pedals actually pressed (after reaction delay)
        /// (ID) pedal yang benar-benar ditekan (setelah reaksi)
        /// </summary>
        float throttleNow, brakeNow;
        /// <summary>
        /// Lane chosen to pass or keep side room, m from the centre line (+ = right).
        /// (ID) Lajur pilihan untuk menyalip / menjaga jarak samping, meter dari garis tengah (+ = kanan).
        /// </summary>
        float avoidLane;
        /// <summary>
        /// Seconds left to keep avoidLane.
        /// (ID) Sisa detik avoidLane dipertahankan.
        /// </summary>
        float avoidLaneTime;
        /// <summary>
        /// Shift added to the racing line to reach avoidLane, m. Grows gradually (laneChangeRate), at once when side by side.
        /// (ID) Geseran yang ditambahkan ke garis balap untuk menuju avoidLane, m. Naik pelan-pelan (laneChangeRate), langsung kalau berdampingan.
        /// </summary>
        float avoidOffset;
        /// <summary>
        /// seconds spent almost still
        /// (ID) lama nyaris diam, detik
        /// </summary>
        float stuckTimer;
        /// <summary>
        /// seconds of reversing left
        /// (ID) sisa detik mundur
        /// </summary>
        float reverseTimer;

        // --- Worked out again every step / (ID) Dihitung ulang tiap langkah ---
        /// <summary>
        /// track being raced
        /// (ID) sirkuit yang dipakai
        /// </summary>
        Track track;
        /// <summary>
        /// physics step, s
        /// (ID) langkah fisika, detik
        /// </summary>
        float dt;
        /// <summary>
        /// forward speed (never negative), m/s
        /// (ID) kecepatan maju (tidak negatif), m/s
        /// </summary>
        float speed;
        /// <summary>
        /// half width it may use from the centre line, m
        /// (ID) separuh lebar jalan yang boleh dipakai dari garis tengah, m
        /// </summary>
        float usable;
        /// <summary>
        /// lap distance of the aim point, m
        /// (ID) jarak lap titik bidik, m
        /// </summary>
        float aimDistance;
        /// <summary>
        /// Lane of the aim point, m from the centre line (+ = right) = racing line + startLane + avoidOffset.
        /// (ID) Lajur titik bidik, meter dari garis tengah (+ = kanan) = garis balap + startLane + avoidOffset.
        /// </summary>
        float aimLane;
        /// <summary>
        /// Free corridor this step: lowest and highest lane it may use, m (cars beside and the road edge close it).
        /// (ID) Koridor bebas di langkah ini: lajur terendah dan tertinggi yang boleh dipakai, m (ditutup mobil di sebelah dan pinggir jalan).
        /// </summary>
        float laneMin, laneMax;
        /// <summary>
        /// speed it wants now, m/s
        /// (ID) kecepatan yang diinginkan sekarang, m/s
        /// </summary>
        float targetSpeed;
        /// <summary>
        /// a car ahead is setting the speed
        /// (ID) kecepatan sedang dibatasi mobil lain
        /// </summary>
        bool trafficLimited;
        /// <summary>What set the wanted speed in the last step. (ID) Apa yang menentukan kecepatan yang diinginkan di langkah terakhir.</summary>
        public SpeedLimit LimitedBy { get; private set; }
        /// <summary>Speed it wanted in the last step, m/s. (ID) Kecepatan yang diinginkan di langkah terakhir, m/s.</summary>
        public float WantedSpeed => targetSpeed;
        /// <summary>True while it holds a lane chosen to pass or avoid a car. (ID) True selama memakai lajur yang dipilih untuk menyalip atau menghindar.</summary>
        public bool Passing => avoidLaneTime > 0f;
        /// <summary>
        /// a car is right alongside
        /// (ID) ada mobil tepat di sebelah
        /// </summary>
        bool sideBySide;

        // --- Shared by all AI cars / (ID) Dipakai bersama semua AI ---
        /// <summary>
        /// other cars this step
        /// (ID) mobil lain di langkah ini
        /// </summary>
        static readonly List<RaceProgress> others = new List<RaceProgress>();
        /// <summary>
        /// Racing line per track: one value per waypoint, -1..+1 = sideways shift from that waypoint as a share of the usable half width.
        /// (ID) Garis balap per sirkuit: satu nilai per waypoint, -1..+1 = geseran ke samping dari waypoint itu, sebagai bagian dari separuh lebar yang boleh dipakai.
        /// </summary>
        static readonly Dictionary<Track, float[]> racingLines = new Dictionary<Track, float[]>();

        /// <summary>
        /// Unity: called once when the object is created.
        /// (ID) Unity: dipanggil sekali saat objek dibuat.
        /// </summary>
        void Awake()
        {
            car = GetComponent<Car>();
            var box = GetComponent<BoxCollider>();
            if (box) { carWidth = box.size.x * transform.lossyScale.x; carLength = box.size.z * transform.lossyScale.z; }
            noiseSeed = Random.value * 100f;
        }

        /// <summary>Value for the current skill inside a range. (ID) Nilai untuk skill sekarang di dalam rentang.</summary>
        float Range(Vector2 r) => Mathf.Lerp(r.x, r.y, Skill);

        // =====================================================================
        // MAIN LOOP  /  (ID) ALUR UTAMA
        // Runs in the physics step, so the result does not depend on frame rate or time scale.
        // (ID) Berjalan di langkah fisika, jadi hasilnya tidak bergantung pada FPS atau time scale.
        // =====================================================================

        /// <summary>
        /// Runs the seven processes in order, every physics step.
        /// (ID) Menjalankan tujuh proses berurutan, tiap langkah fisika.
        /// </summary>
        void FixedUpdate()
        {
            if (sharePlan)
            {
                PlanTogether();
                if (!planReady) { car.SetControls(0f, 0f, 0f); return; }
                if (!Recover()) Pedals(Steer());
                return;
            }
            if (!ReadSituation()) { car.SetControls(0f, 0f, 0f); return; } // 1
            PlanLine();                                                    // 2
            AvoidTraffic();                                                // 3
            if (Recover()) return;                                         // 4
            float steer = Steer();                                         // 5
            PlanSpeed();                                                   // 6
            Pedals(steer);                                                 // 7
        }

        // ---------------------------------------------------------------------
        // 1. Read the situation / (ID) Baca keadaan
        // ---------------------------------------------------------------------

        /// <summary>Reads track, speed and step time, and starts the wanted speed at top speed. False when the car is not on a track.
        /// (ID) Membaca sirkuit, kecepatan, dan waktu langkah, lalu mengisi kecepatan awal yang diinginkan. False kalau mobil tidak di sirkuit.</summary>
        bool ReadSituation()
        {
            if (!progress) progress = GetComponent<RaceProgress>();
            // No track yet: the car has not been registered in the race by RaceTracker (Register → Init(track)).
            // (ID) Belum ada sirkuit: mobil belum didaftarkan ke balapan oleh RaceTracker (Register → Init(track)), jadi belum tahu sirkuitnya.
            if (!progress || !progress.Track) return false;
            track = progress.Track;
            dt = Mathf.Max(Time.deltaTime, 1e-4f);
            speed = Mathf.Max(0f, car.ForwardSpeed);
            usable = Mathf.Max(0f, track.HalfWidth - edgeMargin);
            // Start of the step: the speed it wants is its top speed. Traffic (3) and corners (6) may lower it later.
            // (ID) Awal langkah: kecepatan yang diinginkan = kecepatan puncaknya. Mobil lain (3) dan tikungan (6) bisa menurunkannya nanti.
            targetSpeed = car.TopSpeedNow * Range(topSpeedShare);  // includes slipstream / (ID) termasuk slipstream
            LimitedBy = SpeedLimit.Free;
            return true;
        }

        // ---------------------------------------------------------------------
        // 2. Plan the line / (ID) Rencana garis
        // ---------------------------------------------------------------------

        /// <summary>Where to drive: racing line at the aim point, plus the start lane just after the start.
        /// (ID) Ke mana menyetir: garis balap di titik bidik, ditambah lajur start sesaat setelah start (lalu memudar).</summary>
        /// <remarks>Runs every physics step (50 times per second); it is only a few sums, so it is very light.
        /// (ID) Dijalankan tiap langkah fisika (50 kali per detik); isinya hanya beberapa hitungan, jadi sangat ringan.</remarks>
        void PlanLine()
        {
            // Start lane: counts only in the first startLaneFadeDistance metres, then it is always 0.
            // Computed every step anyway: a few multiplications cost far less than they would save, and the result is the same.
            // (ID) Lajur start: hanya berpengaruh di startLaneFadeDistance meter pertama, setelah itu selalu 0.
            // (ID) Tetap dihitung tiap langkah tanpa if: cuma beberapa perkalian, sangat ringan, dan hasilnya sama.
            float startLane = startLaneOffset * Mathf.Clamp01(1f - progress.RaceDistance / Mathf.Max(1f, startLaneFadeDistance)); // fades 1 → 0 / (ID) memudar 1 → 0
            float ahead = lookAheadBase + speed * lookAheadTime;  // further ahead when faster / (ID) makin kencang makin jauh
            aimDistance = progress.LapDistance + ahead;
            float line = fastLine != null ? fastLine.OffsetAt(aimDistance) : RacingLineAt(track, aimDistance) * usable * Range(racingLineUse);
            aimLane = Mathf.Clamp(line + startLane, -usable, usable);
        }

        // ---------------------------------------------------------------------
        // 3. Avoid traffic / (ID) Hindari mobil lain
        // ---------------------------------------------------------------------

        /// <summary>Shifts the line away from other cars and may lower the target speed.
        /// The final lane never leaves the free corridor between the cars beside it.
        /// (ID) Menggeser garis menjauhi mobil lain dan bisa menurunkan kecepatan tujuan.
        /// (ID) Lajur akhir tidak pernah keluar dari koridor bebas di antara mobil-mobil di sebelahnya.</summary>
        void AvoidTraffic()
        {
            float wantedOffset = (fuzzyPassing ? ChooseFuzzy() : dynamicLine ? ChooseGap() : ChooseLane()) - aimLane; // shift needed to reach the chosen lane / (ID) geseran yang dibutuhkan untuk sampai ke lajur pilihan
            // Side by side: take the room at once instead of easing over.
            // (ID) Saat berdampingan: langsung ambil jarak, tidak digeser pelan-pelan.
            avoidOffset = sideBySide ? wantedOffset : Mathf.MoveTowards(avoidOffset, wantedOffset, laneChangeRate * dt);
            // The corridor is a hard limit, also while easing over.
            // (ID) Koridor adalah batas mutlak, juga selama sedang bergeser.
            aimLane = Mathf.Clamp(aimLane + avoidOffset, laneMin, laneMax);
        }

        /// <summary>
        /// Looks at the other cars the way a careful racing driver would:
        /// 1. Corridor: a car beside it (or about to be) closes that side. It never steers into that room,
        ///    so two cars side by side both keep a car's width between them.
        /// 2. Following: behind a car in its lane it never closes in faster than it could still stop.
        /// 3. Clean pass: it only moves out to pass when the whole strip beside the car ahead is free.
        /// Returns the lane to aim for.
        ///
        /// (ID) Melihat mobil lain seperti pembalap yang hati-hati:
        /// (ID) 1. Koridor: mobil di sebelah (atau hampir) menutup sisi itu. Ia tidak pernah menyetir ke ruang itu,
        /// (ID)    jadi dua mobil berdampingan sama-sama menyisakan satu lebar mobil.
        /// (ID) 2. Mengikuti: di belakang mobil di lajurnya, ia tidak mendekat lebih cepat dari yang masih bisa berhenti.
        /// (ID) 3. Menyalip bersih: ia baru keluar untuk menyalip kalau seluruh jalur di samping mobil depan kosong.
        /// (ID) Hasil: lajur yang dituju.
        /// </summary>
        float ChooseLane()
        {
            var race = RaceTracker.Instance;
            avoidLaneTime -= dt;
            laneMin = -usable; laneMax = usable;
            trafficLimited = false;
            sideBySide = false;
            if (!race) return aimLane;
            others.Clear();
            foreach (var p in race.Standings) if (p && p != progress && p.Car) others.Add(p);

            // 1. Corridor from the cars beside. / (ID) Koridor dari mobil di sebelah.
            float slowestAheadBeside = float.PositiveInfinity;
            if (seesBeside) foreach (var o in others) KeepCorridor(o, GapTo(o), ref slowestAheadBeside);
            if (laneMin > laneMax)
            {
                // No room for a car's width: drive in the middle, and if a car that boxes it in is ahead, drop back.
                // (ID) Tidak cukup untuk satu lebar mobil: ambil tengahnya, dan kalau mobil yang menghimpit ada di depan, mundur (mengalah).
                float mid = (laneMin + laneMax) * 0.5f;
                laneMin = laneMax = mid;
                if (!float.IsPositiveInfinity(slowestAheadBeside))
                {
                    float drop = Mathf.Max(0f, slowestAheadBeside - 3f);
                    if (drop < targetSpeed) { targetSpeed = drop; LimitedBy = SpeedLimit.Corridor; }
                    trafficLimited = true;
                }
            }

            else if (squeezeEarly) SqueezeAhead();

            // 2 and 3. Cars ahead in its lane: follow safely, pass only when clean.
            // (ID) 2 dan 3. Mobil di depan di lajurnya: ikuti dengan aman, salip hanya kalau bersih.
            float result = avoidLaneTime > 0f ? avoidLane : aimLane; // keep an earlier choice for a while / (ID) pilihan sebelumnya dipertahankan sebentar
            foreach (var o in others)
            {
                float gap = GapTo(o);  // + = it is ahead, m / (ID) + = dia di depan, m
                if (safeAnywhere && gap > forwardSensor && SameLane(o)) FollowSafely(o, gap, Mathf.Max(0f, o.Car.ForwardSpeed));
                if (gap <= 0f || gap > forwardSensor) continue;       // behind or out of sight / (ID) di belakang atau di luar jangkauan
                float otherSpeed = Mathf.Max(0f, o.Car.ForwardSpeed);
                if (switchLog != null) LogSwitch(o, gap, otherSpeed);
                if (bendGuard >= 0f && gap > carLength && Mathf.Abs(o.Lateral - Me) < sideRoom * bendGuardWidth && !SameLane(o) && BendGuardOn(o)) FollowSafely(o, gap, otherSpeed);
                if (slowGuard > 0f && Slowing(o) > slowGuard && RaceTracker.Instance.RaceTime >= slowGuardFrom && gap > carLength && Mathf.Abs(o.Lateral - Me) < (slowGuardByBend ? RoomForBend(o) : sideRoom * slowGuardWidth) && !SameLane(o)) FollowSafely(o, gap, otherSpeed);
                if (yieldBeforeBend > 0f && BendSoon() || guessesLane && laneForesight > 0f && !(firmNever && Firm(o)) && LaneWillClose(o, gap)) GiveWay(o, gap);
                if (laneForesight > 0f && !SameLane(o))
                {
                    // Already beside its lane: no following; only keep picking a clean lane to pass. / (ID) Sudah di samping lajurnya: tidak perlu mengikuti; cukup terus memilih lajur salip yang bersih.
                    if (InMyWay(o, result)) TryPass(o, gap, otherSpeed, true, ref result);
                    continue;
                }
                if (!InMyWay(o, result)) continue;
                bool heldUp = FollowSafely(o, gap, otherSpeed);
                TryPass(o, gap, otherSpeed, heldUp, ref result);
            }
            if (patience > 0f) CountPatience();
            return Mathf.Clamp(result, laneMin, laneMax);
        }

        // --- Dynamic passing line / (ID) Garis salip dinamis ---
        static readonly List<Vector2> blocks = new List<Vector2>();

        /// <summary>
        /// 1. Cars beside close their side (as before). 2. Every car near enough blocks a strip of the road where it will be when this car gets there.
        /// 3. The free spot closest to the racing line is the lane; separation moves it a little further from the nearest car, inside the gap only.
        /// 4. It brakes for a car ahead only when it cannot be out of its lane in time, even if that car brakes fully.
        /// (ID) 1. Mobil di sebelah menutup sisinya (seperti sebelumnya). 2. Tiap mobil yang cukup dekat menutup sebagian lebar jalan, di tempat ia berada saat mobil ini sampai di sana.
        /// (ID) 3. Titik kosong terdekat dengan garis balap menjadi lajurnya; separation menggesernya sedikit menjauhi mobil terdekat, hanya di dalam celah.
        /// (ID) 4. Ia mengerem untuk mobil depan hanya kalau tidak sempat keluar dari lajurnya, walau mobil itu mengerem penuh.
        /// </summary>
        float ChooseGap()
        {
            var race = RaceTracker.Instance;
            avoidLaneTime -= dt;
            laneMin = -usable; laneMax = usable;
            trafficLimited = false; sideBySide = false;
            if (!race) return aimLane;
            others.Clear();
            foreach (var p in race.Standings) if (p && p != progress && p.Car) others.Add(p);

            float slowestAheadBeside = float.PositiveInfinity;
            foreach (var o in others) KeepCorridor(o, GapTo(o), ref slowestAheadBeside);
            if (laneMin > laneMax)
            {
                laneMin = laneMax = (laneMin + laneMax) * 0.5f;
                if (!float.IsPositiveInfinity(slowestAheadBeside))
                {
                    float drop = Mathf.Max(0f, slowestAheadBeside - 3f);
                    if (drop < targetSpeed) { targetSpeed = drop; LimitedBy = SpeedLimit.Corridor; }
                    trafficLimited = true;
                }
            }

            // From here on every side position is a shift from the racing line, so the bend of the line itself does not count as moving apart.
            // (ID) Mulai dari sini semua posisi samping dihitung sebagai geseran dari garis balap, supaya belokan garis itu sendiri tidak dikira saling menjauh.
            float mine = Shift(progress);
            float lo = float.NegativeInfinity, hi = float.PositiveInfinity;
            for (int k = 0; k <= 4; k++) // the whole passing line has to stay on the road / (ID) seluruh garis salip harus tetap di aspal
            {
                float line = LineAt(progress.LapDistance + speed * 0.4f * k);
                lo = Mathf.Max(lo, -usable - line); hi = Mathf.Min(hi, usable - line);
            }
            if (lo > 0f) lo = 0f; if (hi < 0f) hi = 0f;

            bendAhead = passCorner > 0f && CornerWithin(passCorner);
            // Strips of the road that are taken. / (ID) Bagian lebar jalan yang terisi.
            blocks.Clear(); followSoon = float.PositiveInfinity;
            foreach (var o in others)
            {
                float gap = GapTo(o), other = Mathf.Max(0f, o.Car.ForwardSpeed), closing = speed - other;
                if (gap <= -(carLength * 2f + 1f)) continue;
                float net = gap - carLength - followGap;
                if (gap > 0f && net > SafeRoom(other) + Mathf.Max(0f, closing) * passPrepare + speed * passHeld) continue; // no need to think about it yet / (ID) belum perlu dipikirkan
                float its = Shift(o), then = ShiftSoon(o, its, gap);
                blocks.Add(new Vector2(Mathf.Min(its, then) - sideRoom, Mathf.Max(its, then) + sideRoom));
                if (Mathf.Abs(gap) < carLength + 1.5f && Mathf.Abs(its - mine) >= carWidth) // cannot go through a car beside it / (ID) tidak bisa menembus mobil di sebelah
                { if (its > mine) hi = Mathf.Min(hi, its - sideRoom); else lo = Mathf.Max(lo, its + sideRoom); }
            }

            float result = FreeSpot(Mathf.Clamp(0f, Mathf.Min(lo, hi), Mathf.Max(lo, hi)), mine, lo, hi, out bool found);
            if (found && Mathf.Abs(result) > 0.3f) { avoidLane = result; avoidLaneTime = 0.5f; }

            foreach (var o in others)
            {
                float gap = GapTo(o);
                if (gap <= 0f) continue;
                float other = Mathf.Max(0f, o.Car.ForwardSpeed), its = Shift(o), then = ShiftSoon(o, its, gap);
                if (bendGuard >= 0f && gap <= forwardSensor && gap > carLength && Mathf.Abs(o.Lateral - Me) < sideRoom * bendGuardWidth && !SameLane(o) && BendGuardOn(o)) FollowSafely(o, gap, other); // the same bend guard as ChooseLane / (ID) jaga tikungan yang sama dengan ChooseLane
                var known = PlanOf(o);
                bool clear = ClearInTime(o, gap, other, mine, its, then, found ? result : mine);
                if (known && !clear) // queue: what the car ahead will do is passed on / (ID) antrean: rencana mobil depan diteruskan ke belakang
                    followSoon = Mathf.Min(followSoon, Mathf.Sqrt(known.planSpeed * known.planSpeed + 2f * ownFollowBrake * Mathf.Max(0f, gap - carLength - followGap)));
                if (!clear) FollowSafely(o, gap, other);
                else if (LaneWillClose(o, gap)) GiveWay(o, gap);
            }
            if (patience > 0f) CountPatience();
            planShift = result;
            return aimLane + result;
        }

        float LineAt(float d) => fastLine != null ? fastLine.OffsetAt(d) : RacingLineAt(track, d) * usable * Range(racingLineUse);

        bool bendAhead;
        float planShift, planSpeed, followSoon, planTime = -1f;   // what this car tells the other opponents / (ID) yang diberitahukan mobil ini ke lawan lain
        bool planReady;
        static float plannedStep = -1f;
        static readonly Dictionary<Car, RacingDriver> drivers = new Dictionary<Car, RacingDriver>();

        static RacingDriver DriverOf(Car c)
        {
            if (!drivers.TryGetValue(c, out var d) || !d) drivers[c] = d = c.GetComponent<RacingDriver>();
            return d;
        }

        /// <summary>The driver of another opponent when both share their plans, else null (always null for a player). (ID) Sopir lawan lain kalau keduanya berbagi rencana; selain itu null (pemain selalu null).</summary>
        RacingDriver PlanOf(RaceProgress o)
        {
            if (!sharePlan) return null;
            var d = DriverOf(o.Car);
            return d && d.enabled && d.sharePlan && Time.fixedTime - d.planTime < 0.05f ? d : null;
        }

        /// <summary>Plans every opponent once per physics step, front car first. (ID) Merencanakan semua lawan sekali per langkah fisika, mulai dari yang terdepan.</summary>
        static void PlanTogether()
        {
            if (plannedStep == Time.fixedTime || !RaceTracker.Instance) return;
            plannedStep = Time.fixedTime;
            foreach (var p in RaceTracker.Instance.Standings)
            {
                if (!p || !p.Car) continue;
                var d = DriverOf(p.Car);
                if (!d || !d.enabled || !d.sharePlan) continue;
                d.planReady = d.ReadSituation();
                if (!d.planReady) continue;
                d.PlanLine(); d.AvoidTraffic(); d.PlanSpeed();
                d.planSpeed = d.SpeedInASecond(); d.planTime = Time.fixedTime;
            }
        }

        /// <summary>The speed this car plans to have one second from now: corner ahead, or the queue in front of it. (ID) Kecepatan yang direncanakan satu detik lagi: karena tikungan di depan, atau antrean di depannya.</summary>
        float SpeedInASecond()
        {
            float brakePlan = car.Profile.brakeDeceleration * Range(brakeConfidence), accel = Range(cornerAccel);
            float soon = Mathf.Min(speed, followSoon);
            if (trafficLimited) soon = Mathf.Min(soon, targetSpeed);
            int start = progress.WaypointIndex, steps = Mathf.CeilToInt((speed + speed * speed / (2f * Mathf.Max(1f, brakePlan)) + 15f) / track.waypointSpacing);
            for (int k = 0; k <= steps; k += 2)
            {
                float bend = fastLine != null ? fastLine.BendAt(start + k) : track.CurvatureAt(start + k) * Mathf.Deg2Rad;
                if (bend < 1e-4f) continue;
                soon = Mathf.Min(soon, Mathf.Sqrt(accel / bend + 2f * brakePlan * Mathf.Max(0f, k * track.waypointSpacing - speed)));
            }
            return Mathf.Max(soon, speed - car.Profile.brakeDeceleration);
        }

        /// <summary>A corner that needs braking comes within this many seconds. (ID) Ada tikungan yang perlu direm dalam sekian detik.</summary>
        bool CornerWithin(float seconds)
        {
            int start = progress.WaypointIndex, steps = Mathf.CeilToInt(speed * seconds / track.waypointSpacing);
            float limit = Mathf.Max(20f, speed * 0.85f), grip = Range(cornerAccel);
            for (int k = 0; k <= steps; k += 2)
            {
                float bend = fastLine != null ? fastLine.BendAt(start + k) : track.CurvatureAt(start + k) * Mathf.Deg2Rad;
                if (bend * limit * limit > grip) return true;
            }
            return false;
        }

        /// <summary>Side position measured from the racing line, m. (ID) Posisi samping diukur dari garis balap, m.</summary>
        float Shift(RaceProgress o) => o.Lateral - LineAt(o.LapDistance);

        /// <summary>That shift a moment later, from its side speed. (ID) Geseran itu sesaat lagi, dari kecepatan sampingnya.</summary>
        float ShiftSoon(RaceProgress o, float its, float gap)
        {
            float v = o.Car.ForwardSpeed, line = (LineAt(o.LapDistance + v * 0.2f) - LineAt(o.LapDistance)) / 0.2f; // side speed of the line itself / (ID) kecepatan samping garisnya sendiri
            float rate = (LaneSoon(o) - o.Lateral) / Mathf.Max(0.01f, laneLookAhead) - line;
            float then = its + Mathf.Clamp(rate, -laneChangeRate, laneChangeRate) * passSoon;
            var known = PlanOf(o);
            if (known) then = Mathf.MoveTowards(its, known.planShift, laneChangeRate * planReach); // told, not guessed; a plan can still change, so the return below stays / (ID) diberi tahu, bukan ditebak; rencana masih bisa berubah, jadi dugaan kembali di bawah tetap dipakai
            // A braking car further ahead is expected to go back to the racing line for the corner. / (ID) Mobil agak jauh di depan yang mengerem dianggap akan kembali ke garis balap untuk tikungan.
            if (passReturn > 0f && gap >= carLength * 2f + 1f && (o.Car.Brake > 0.1f || bendAhead))
            {
                float meet = Mathf.Clamp((gap - carLength) / Mathf.Max(1f, speed - v * 0.7f), 0f, 1.5f), back = its * (1f - passReturn * meet / 1.5f);
                if (Mathf.Abs(back) < Mathf.Abs(then)) then = back;
            }
            return then;
        }

        /// <summary>Free road needed behind a car that brakes fully, m (from v² = v₀² + 2as for both cars, plus the reaction).
        /// (ID) Jalan kosong yang dibutuhkan di belakang mobil yang mengerem penuh, m (dari v² = v₀² + 2as untuk kedua mobil, ditambah reaksi).</summary>
        float SafeRoom(float other) => Mathf.Max(0f, speed * speed - other * other) / (2f * ownFollowBrake) + speed * followReaction;

        static bool Free(float lane, float lo, float hi)
        {
            if (lane < lo - 0.01f || lane > hi + 0.01f) return false;
            foreach (var b in blocks) if (lane > b.x + 0.01f && lane < b.y - 0.01f) return false;
            return true;
        }

        /// <summary>The free shift closest to the racing line; one near the choice made before is preferred, so it does not change its mind.
        /// (ID) Geseran kosong terdekat dengan garis balap; yang dekat pilihan sebelumnya lebih disukai, supaya tidak ragu-ragu.</summary>
        float FreeSpot(float wanted, float mine, float lo, float hi, out bool found)
        {
            found = true;
            if (Free(wanted, lo, hi)) return wanted;
            float best = wanted, cost = float.PositiveInfinity;
            foreach (var b in blocks)
                for (int side = -1; side <= 1; side += 2)
                {
                    float lane = side < 0 ? b.x : b.y;
                    if (!Free(lane, lo, hi)) continue;
                    float pushed = lane + side * passPush; // separation / (ID) separation
                    for (int k = 0; k < 4 && !Free(pushed, lo, hi); k++) pushed = (pushed + lane) * 0.5f;
                    if (Free(pushed, lo, hi)) lane = pushed;
                    float now = Mathf.Abs(lane - wanted) + 0.5f * Mathf.Abs(lane - mine) + (avoidLaneTime > 0f ? Mathf.Abs(lane - avoidLane) : 0f);
                    if (now < cost) { cost = now; best = lane; }
                }
            found = !float.IsPositiveInfinity(cost);
            return best;
        }

        /// <summary>Out of the lane of the car ahead before reaching it, even if that car brakes fully from now on.
        /// (ID) Sudah keluar dari lajur mobil depan sebelum sampai, walau mobil itu mulai mengerem penuh sekarang.</summary>
        bool ClearInTime(RaceProgress o, float gap, float other, float mine, float its, float then, float goal)
        {
            float dir = Mathf.Sign(goal - its);
            float side = LaneWidth - (mine - its) * dir, later = LaneWidth - (goal - then) * dir; // still to move sideways / (ID) masih harus bergeser
            if (later > 0f) return false;                       // its own lane comes closer / (ID) lajur mobil itu mendekat
            if (side <= 0f) return true;
            float need = side / Mathf.Max(0.5f, laneChangeRate) + 0.3f, closing = speed - other, brake = passWorst * Mathf.Max(1f, o.Car.Profile.brakeDeceleration);
            var known = PlanOf(o);
            if (known) brake = Mathf.Min(brake, Mathf.Max(0f, other - known.planSpeed) + planMargin * brake);
            return closing * need + 0.5f * brake * need * need < gap - carLength - 1f;
        }

        /// <summary>Side speed measured from the racing line, m/s. (ID) Kecepatan samping diukur dari garis balap, m/s.</summary>
        float ShiftRate(RaceProgress o)
        {
            float v = o.Car.ForwardSpeed;
            return (LaneSoon(o) - o.Lateral) / Mathf.Max(0.01f, laneLookAhead) - (LineAt(o.LapDistance + v * 0.2f) - LineAt(o.LapDistance)) / 0.2f;
        }

        /// <summary>Works out from the state right now whether this car and the one ahead really come together within laneForesight seconds.
        /// (ID) Menghitung dari keadaan saat ini apakah mobil ini dan mobil di depannya benar-benar bertemu dalam laneForesight detik.</summary>
        bool WillMeet(RaceProgress o, float gap)
        {
            if (gap < carLength * foresightOverlap) return false; // well beside it: the side room rule / (ID) sudah sejajar: aturan ruang samping
            const float step = 0.25f;
            float its = Shift(o), rate = ShiftRate(o), mine = Shift(progress), first = its - mine;
            float v = Mathf.Max(0f, o.Car.ForwardSpeed), full = Mathf.Max(1f, o.Car.Profile.brakeDeceleration), slowing = o.Car.Brake * full;
            float accel = Range(cornerAccel), plan = full * Range(brakeConfidence), between = gap, place = o.LapDistance;
            for (float t = step; t <= (lookMargin > 0f ? 4f : laneForesight) + 0.01f; t += step)
            {
                // The car ahead: its brakes now, and the corner that is really there. / (ID) Mobil depan: remnya sekarang, dan tikungan yang memang ada di sana.
                float next = Mathf.Max(0f, v - slowing * step);
                int at = track.WaypointIndexAt(place), far = Mathf.CeilToInt(v * v / (2f * plan) / track.waypointSpacing);
                for (int k = 0; k <= far; k += 4)
                {
                    float bend = fastLine != null ? fastLine.BendAt(at + k) : track.CurvatureAt(at + k) * Mathf.Deg2Rad;
                    if (bend > 1e-4f) next = Mathf.Min(next, Mathf.Max(v - full * step, Mathf.Sqrt(accel / bend + 2f * plan * k * track.waypointSpacing)));
                }
                float mean = (v + next) * 0.5f;
                between -= (speed - mean) * step; place += mean * step; v = next;
                // Time needed to lose the speed difference at the give-way braking: later than that there is no need to act yet. / (ID) Waktu untuk menghilangkan selisih kecepatan dengan rem mengalah: kalau bertemunya lebih lama dari itu, belum perlu bertindak.
                if (lookMargin > 0f && t > Mathf.Max(0f, speed - v) / (giveWayBrake * full) + lookMargin + 0.01f) continue;
                if (between < -carLength * 0.5f) return false; // past it before that / (ID) sudah lewat sebelum itu
                float line = LineAt(place);
                float itsLane = Mathf.Clamp(line + its + rate * t, -usable, usable);
                float myLane = Mathf.Clamp(line + Mathf.MoveTowards(mine, avoidOffset, laneChangeRate * t), -usable, usable); // own plan is known / (ID) rencana sendiri diketahui
                float apart = itsLane - myLane;
                if (Mathf.Abs(apart) >= sideRoom * 0.9f && apart * first > 0f) continue;
                if (realMeet == 1 || between < carLength + giveWayGap + Mathf.Max(0f, speed - v) * 0.3f) return true;
            }
            return false;
        }

        /// <summary>Looks up to 2 s ahead whether the room between the cars beside it runs out. If so, it wants to be a car length behind the boxing car by then:
        /// speed = its speed - distance still to drop back / time left. The pedals do the rest.
        /// (ID) Melihat sampai 2 detik ke depan apakah celah di antara mobil di sebelahnya habis. Kalau ya, saat itu ia harus sudah satu panjang mobil di belakang mobil yang menjepit:
        /// (ID) kecepatan = kecepatan mobil itu - jarak yang masih harus mundur / waktu yang tersisa. Sisanya dikerjakan pedal.</summary>
        void SqueezeAhead()
        {
            for (float t = 0.25f; t <= 2.01f; t += 0.25f)
            {
                float line = LineAt(progress.LapDistance + speed * t), lo = -usable, hi = usable, want = float.PositiveInfinity;
                foreach (var o in others)
                {
                    float gap = GapTo(o), dlat = o.Lateral - Me;
                    if (gap <= -(carLength + 0.5f) || gap >= carLength + 1.5f || Mathf.Abs(dlat) < carWidth) continue; // beside it / (ID) di sebelahnya
                    float lane = Mathf.Clamp(line + Shift(o) + Mathf.Clamp(ShiftRate(o), -laneChangeRate, laneChangeRate) * Mathf.Min(t, 0.5f), -usable, usable);
                    if (dlat > 0f) hi = Mathf.Min(hi, lane - sideRoom); else lo = Mathf.Max(lo, lane + sideRoom);
                    if (gap > 0f) want = Mathf.Min(want, Mathf.Max(0f, o.Car.ForwardSpeed) - Mathf.Max(0f, carLength + 1.5f - gap) / t); // only the car further back drops back / (ID) hanya mobil yang lebih di belakang yang mundur
                }
                if (lo <= hi) continue;
                if (!float.IsPositiveInfinity(want) && want < targetSpeed) { targetSpeed = Mathf.Max(0f, want); LimitedBy = SpeedLimit.Corridor; trafficLimited = true; }
                return;
            }
        }

        /// <summary>Test log: is the give-way switch on, is it the same lane, and which speed would each rule allow. Changes nothing.
        /// (ID) Catatan uji: apakah saklar mengalah nyala, apakah satu jalur, dan berapa batas tiap aturan. Tidak mengubah apa pun.</summary>
        [System.NonSerialized] public static System.IO.StreamWriter switchLog;
        void LogSwitch(RaceProgress o, float gap, float otherSpeed)
        {
            if (gap > 40f) return;
            float target = targetSpeed; var limit = LimitedBy; bool traffic = trafficLimited;
            targetSpeed = 999f; GiveWay(o, gap); float give = targetSpeed;
            targetSpeed = 999f; FollowSafely(o, gap, otherSpeed); float safe = targetSpeed;
            targetSpeed = target; LimitedBy = limit; trafficLimited = traffic;
            float line = fastLine != null ? fastLine.OffsetAt(progress.LapDistance) : 999f, its = fastLine != null ? fastLine.OffsetAt(o.LapDistance) : 999f;
            switchLog.WriteLine(string.Join(",", new[] { progress.RaceDistance, o.RaceDistance, gap, speed, otherSpeed, Me, o.Lateral, line, its, LaneWillClose(o, gap) ? 1f : 0f, SameLane(o) ? 1f : 0f, give, safe, target, MustBrakeForBend(Range(cornerAccel)) ? 1f : 0f, Range(cornerAccel), carLength, laneMin, laneMax }.Select(v => v.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)).ToArray()));
        }

        /// <summary>Spare time, s, for keeping the safe distance to a car ahead in the next lane too when a bend is near; below 0 = off.
        /// (ID) Waktu cadangan, detik, untuk juga menjaga jarak aman ke mobil depan di jalur sebelah saat tikungan sudah dekat; di bawah 0 = mati.</summary>
        [System.NonSerialized] public float bendGuard = -1f;
        /// <summary>How far to the side that car may be, as a multiple of sideRoom. (ID) Seberapa jauh ke samping mobil itu masih dihitung, kelipatan sideRoom.</summary>
        [System.NonSerialized] public float bendGuardWidth = 1.5f;

        /// <summary>Keeps the safe distance to a car ahead in the next lane too while that car loses speed faster than this, m/s² (by braking or by turning); 0 = off.
        /// (ID) Menjaga jarak aman juga ke mobil depan di jalur sebelah selama lajunya turun lebih cepat dari ini, m/s² (karena rem atau karena belok); 0 = mati.</summary>
        [System.NonSerialized] public float slowGuard;
        /// <summary>How far to the side that car may be, as a multiple of sideRoom. (ID) Seberapa jauh ke samping mobil itu masih dihitung, kelipatan sideRoom.</summary>
        [System.NonSerialized] public float slowGuardWidth = 1.5f;
        /// <summary>Test only: works from this race time on, s. (ID) Khusus uji: baru berlaku mulai waktu balapan ini, detik.</summary>
        [System.NonSerialized] public float slowGuardFrom;
        /// <summary>The width follows the bend instead: see RoomForBend. (ID) Lebarnya mengikuti tikungan: lihat RoomForBend.</summary>
        [System.NonSerialized] public bool slowGuardByBend;

        /// <summary>Side room plus how far the racing line moves sideways in the next 1.5 s of the car ahead, at most twice the side room.
        /// (ID) Ruang samping ditambah seberapa jauh garis balap bergeser ke samping dalam 1,5 detik ke depan mobil itu, paling banyak dua kali ruang samping.</summary>
        float RoomForBend(RaceProgress o)
        {
            float LineAt(float d) => fastLine != null ? fastLine.OffsetAt(d) : RacingLineAt(track, d) * usable * Range(racingLineUse);
            float here = LineAt(o.LapDistance), v = Mathf.Max(5f, o.Car.ForwardSpeed), shift = 0f;
            for (float t = 0.25f; t <= 1.5f; t += 0.25f) shift = Mathf.Max(shift, Mathf.Abs(LineAt(o.LapDistance + v * t) - here));
            return sideRoom + Mathf.Min(sideRoom, shift);
        }
        readonly Dictionary<Car, Vector3> seen = new Dictionary<Car, Vector3>(); // time, speed, loss of speed / (ID) waktu, laju, penurunan laju

        /// <summary>How fast another car loses speed, m/s², averaged over about 0.1 s; only from its speed, so it works for a person too.
        /// (ID) Seberapa cepat laju mobil lain turun, m/s², dirata-rata sekitar 0,1 detik; hanya dari lajunya, jadi berlaku juga untuk orang.</summary>
        float Slowing(RaceProgress o)
        {
            float now = Time.fixedTime, v = o.Car.ForwardSpeed;
            if (!seen.TryGetValue(o.Car, out var s) || now - s.x > 0.1f || now < s.x) { seen[o.Car] = new Vector3(now, v, 0f); return 0f; }
            float step = now - s.x;
            if (step <= 0f) return s.z;
            float loss = Mathf.Lerp(s.z, (s.y - v) / step, 1f - Mathf.Exp(-step / 0.1f));
            seen[o.Car] = new Vector3(now, v, loss);
            return loss;
        }

        /// <summary>Also counts the bend for the car ahead: 0 = off, 1 = with the more careful cornering of the two cars, 2 = when that car itself is about to brake.
        /// Only for a car with an active driver; a car driven by a person has no c.
        /// (ID) Tikungan dihitung juga untuk mobil depan: 0 = mati, 1 = memakai cara menikung yang lebih hati-hati dari kedua mobil, 2 = saat mobil itu sendiri sebentar lagi mengerem.
        /// (ID) Hanya untuk mobil dengan sopir aktif; mobil yang disetir orang tidak punya c.</summary>
        [System.NonSerialized] public int bendAheadCar;

        bool BendGuardOn(RaceProgress o)
        {
            float mine = Range(cornerAccel);
            if (MustBrakeForBend(mine)) return true;
            if (bendAheadCar == 0) return false;
            var d = DriverOf(o.Car);
            if (!d || !d.isActiveAndEnabled) return false;
            float its = d.Range(d.cornerAccel);
            return bendAheadCar == 1 ? its < mine && MustBrakeForBend(its) : d.track && d.MustBrakeForBend(its);
        }

        /// <summary>True when a bend ahead needs braking about now: its distance is less than the braking distance plus the spare time.
        /// (ID) True kalau tikungan di depan sudah perlu direm: jaraknya kurang dari jarak pengereman ditambah waktu cadangan.</summary>
        bool MustBrakeForBend(float grip)
        {
            int start = progress.WaypointIndex; float spare = speed * bendGuard;
            int steps = Mathf.CeilToInt((speed * speed / (2f * ownFollowBrake) + spare) / track.waypointSpacing);
            for (int k = 0; k <= steps; k += 2)
            {
                float bend = fastLine != null ? fastLine.BendAt(start + k) : track.CurvatureAt(start + k) * Mathf.Deg2Rad;
                if (bend < 0.0001f) continue;
                float limit2 = grip / bend; // corner speed squared / (ID) kuadrat kecepatan tikungan
                if (limit2 < speed * speed * 0.9f && k * track.waypointSpacing <= (speed * speed - limit2) / (2f * ownFollowBrake) + spare) return true;
            }
            return false;
        }

        /// <summary>Times how long the nearest car ahead has been the same one, within 30 m. (ID) Menghitung berapa lama mobil terdekat di depan tetap sama, dalam 30 m.</summary>
        void CountPatience()
        {
            RaceProgress near = null;
            float best = 30f;
            foreach (var o in others) { float gap = GapTo(o); if (gap > 0f && gap < best) { best = gap; near = o; } }
            if (!near) { heldTime = Mathf.Max(0f, heldTime - dt); return; } // a short gap does not reset it / (ID) jarak yang melebar sebentar tidak mengulang hitungan
            if (near != heldBehind) { heldBehind = near; heldTime = 0f; }
            heldTime += dt;
            if (heldTime > patience + boldTime) heldTime = 0f;
        }

        /// <summary>Lanes overlap now, or will when both keep their sideways speed (in a bend both move sideways together).
        /// (ID) Lajur bertumpuk sekarang, atau akan bertumpuk kalau keduanya meneruskan gerak sampingnya (di tikungan keduanya bergeser bersama).</summary>
        bool SameLane(RaceProgress o) => Mathf.Abs(o.Lateral - Me) < LaneWidth || Mathf.Abs(LaneSoon(o) - LaneSoon(progress)) < LaneWidth || ownDriftTime > 0f && DriftingInto(o);

        /// <summary>Own side position, m. (ID) Posisi samping mobil ini, m.</summary>
        float Me => progress.Lateral;
        /// <summary>Lanes overlap when centres are closer than this, m (car width plus room for the body angle in corners).
        /// (ID) Lajur dianggap bertumpuk kalau jarak tengah lebih kecil dari ini, m (lebar mobil ditambah ruang untuk badan yang menyerong di tikungan).</summary>
        float LaneWidth => carWidth + 1f;

        /// <summary>Distance along the track to another car, wrapped over the start line (+ = ahead).
        /// (ID) Jarak di lintasan ke mobil lain, memperhitungkan garis start (+ = di depan).</summary>
        float GapTo(RaceProgress o)
        {
            float half = track.Length * 0.5f;
            float gap = o.LapDistance - progress.LapDistance;
            if (gap > half) gap -= track.Length; else if (gap < -half) gap += track.Length;
            return gap;
        }

        /// <summary>A car ahead is, or is moving into, the lane it drives now or the lane it plans.
        /// (ID) Mobil di depan berada di, atau sedang bergeser ke, lajur sekarang atau lajur yang direncanakan.</summary>
        bool InMyWay(RaceProgress o, float plan)
        {
            if (ownDriftTime > 0f && DriftingInto(o)) return true;
            float soon = LaneSoon(o);
            return Mathf.Abs(o.Lateral - plan) < LaneWidth || Mathf.Abs(o.Lateral - Me) < LaneWidth ||
                   Mathf.Abs(soon - plan) < LaneWidth || Mathf.Abs(soon - Me) < LaneWidth;
        }

        /// <summary>
        /// A car beside it (bodies overlap along the track, or will within about a second) closes that side:
        /// the lane must stay at least <see cref="sideRoom"/> away from it. Cars in the same lane are left to following.
        /// (ID) Mobil di sebelah (badan bertumpuk sepanjang lintasan, atau akan dalam sekitar satu detik) menutup sisi itu:
        /// (ID) lajur harus tetap minimal sideRoom darinya. Mobil di lajur yang sama diurus oleh aturan mengikuti.
        /// </summary>
        void KeepCorridor(RaceProgress o, float gap, ref float slowestAheadBeside)
        {
            float otherSpeed = Mathf.Max(0f, o.Car.ForwardSpeed);
            float closing = speed - otherSpeed;                                     // + = catching it, − = it is catching us / (ID) + = kita mengejar, − = dia mengejar kita
            // Window in front grows when catching up; window behind is a car length longer (no cutting back in
            // right in front of a car) and grows when a car behind is catching up.
            // (ID) Jendela depan membesar saat mengejar; jendela belakang satu panjang mobil lebih panjang (tidak
            // (ID) memotong balik tepat di depan mobil) dan membesar kalau mobil di belakang sedang mengejar.
            float ahead = carLength + 1.5f + Mathf.Max(0f, closing) * 1f;
            float behind = carLength * 2f + 1f + Mathf.Max(0f, -closing) * 1f;
            if (gap <= -behind || gap >= ahead) return;
            float dlat = o.Lateral - Me;                                            // + = it is to the right / (ID) + = dia di kanan
            if (Mathf.Abs(dlat) < carWidth) return;                                 // same lane: following, not beside / (ID) lajur sama: mengikuti, bukan berdampingan
            if (Mathf.Abs(gap) < carLength + 0.5f) sideBySide = true;
            // Use where it is now and where it is heading, whichever is closer to us.
            // (ID) Pakai posisinya sekarang dan ke mana ia sedang bergeser, mana yang lebih dekat ke kita.
            float soon = LaneSoon(o);
            if (dlat > 0f) laneMax = Mathf.Min(laneMax, Mathf.Min(o.Lateral, soon) - sideRoom);
            else laneMin = Mathf.Max(laneMin, Mathf.Max(o.Lateral, soon) + sideRoom);
            if (gap > 0f) slowestAheadBeside = Mathf.Min(slowestAheadBeside, otherSpeed);
        }

        /// <summary>
        /// Picks a side to pass when it would reach the car ahead within <see cref="avoidImpactTime"/>,
        /// or when that car is holding it up (heldUp).
        /// A side is used only when the strip there is free from its own position to 8 m past the car ahead,
        /// and it fits inside the corridor. Otherwise it stays behind.
        /// (ID) Memilih sisi untuk menyalip kalau akan menyusul mobil depan dalam avoidImpactTime detik,
        /// (ID) atau kalau mobil itu sedang menahannya (heldUp).
        /// (ID) Sisi dipakai hanya kalau jalurnya kosong dari posisinya sampai 8 m melewati mobil depan,
        /// (ID) dan muat di dalam koridor. Kalau tidak, ia tetap di belakang.
        /// </summary>
        void TryPass(RaceProgress o, float gap, float otherSpeed, bool heldUp, ref float result)
        {
            float closing = speed - otherSpeed;  // how fast the gap shrinks / (ID) laju jarak menyempit
            float impact = closing > 0.1f ? (gap - carLength - 1f) / closing : float.PositiveInfinity; // seconds to contact / (ID) detik sampai bersentuhan
            if (impact >= avoidImpactTime && !heldUp) return;

            // Try the side we are already leaning to first. / (ID) Coba dulu sisi yang sudah condong.
            float dir = Me >= o.Lateral ? 1f : -1f;
            for (int side = 0; side < 2; side++, dir = -dir)
            {
                float pass = o.Lateral + dir * sideRoom * 1.25f;
                if (pass < laneMin || pass > laneMax || Mathf.Abs(pass) > usable) continue;
                // Not on the side the car ahead is moving to. / (ID) Bukan di sisi yang sedang dituju mobil depan.
                if (Mathf.Abs(LaneSoon(o) - pass) < sideRoom) continue;
                if (!StripFree(o, pass, gap + carLength + 8f)) continue;
                result = pass; avoidLane = pass; avoidLaneTime = 1.2f;
                return;
            }
        }

        /// <summary>Before and in a bend the lines of all cars come together. The car behind keeps its speed low enough to match the car ahead
        /// before it touches it; level with it, it drops back a little.
        /// (ID) Menjelang dan di dalam tikungan garis semua mobil bertemu. Mobil belakang menjaga kecepatan supaya sempat menyamai mobil depan
        /// (ID) sebelum menyentuhnya; kalau sejajar, ia mundur sedikit.</summary>
        void GiveWay(RaceProgress o, float gap)
        {
            if (gap <= 0f || gap > 40f) return;
            if (giveWaySafe) FollowSafely(o, gap, Mathf.Max(0f, o.Car.ForwardSpeed));
            float other = Mathf.Max(0f, o.Car.ForwardSpeed);
            other = Mathf.Max(0f, other - o.Car.Brake * o.Car.Profile.brakeDeceleration * (dynamicLine ? passBrakeLight : brakeLightTime));
            var known = PlanOf(o);
            if (known) other = known.planSpeed;
            float room = gap - carLength - (Bold || Firm(o) ? 1.5f : giveWayGap) - Mathf.Max(0f, speed - other) * 0.1f; // free road, less a short reaction / (ID) jalan kosong, dikurangi reaksi singkat
            float cap = room > 0f ? Mathf.Sqrt(other * other + 2f * (Bold || Firm(o) ? 0.8f : giveWayBrake) * car.Profile.brakeDeceleration * room) : Mathf.Max(0f, other + room);
            if (cap >= targetSpeed) return;
            targetSpeed = cap; trafficLimited = true; LimitedBy = SpeedLimit.Follow;
        }

        /// <summary>Follows both cars along the racing line for the next seconds, each keeping its distance to the line but never leaving the road.
        /// A car ahead that is far enough in front not to mind this car is expected to come back to the line.
        /// True when the room between them becomes too small.
        /// (ID) Mengikuti kedua mobil sepanjang garis balap untuk beberapa detik ke depan; masing-masing menjaga jaraknya dari garis tapi tidak keluar jalan.
        /// (ID) Mobil depan yang sudah cukup jauh di depan dianggap akan kembali ke garis. True kalau ruang di antara keduanya jadi terlalu sempit.</summary>
        bool LaneWillClose(RaceProgress o, float gap)
        {
            if (realMeet > 0) return WillMeet(o, gap);
            float LineAt(float d) => fastLine != null ? fastLine.OffsetAt(d) : RacingLineAt(track, d) * usable * Range(racingLineUse);
            float other = Mathf.Max(5f, o.Car.ForwardSpeed);
            float mine = Me - LineAt(progress.LapDistance), its = o.Lateral - LineAt(o.LapDistance);
            if (dynamicLine) other = Mathf.Max(5f, other - o.Car.Brake * o.Car.Profile.brakeDeceleration * passBrakeLight * 0.5f);
            var known = PlanOf(o);
            if (known) other = Mathf.Max(5f, (o.Car.ForwardSpeed + known.planSpeed) * 0.5f);
            float closing = speed - other;
            if (gap < carLength * foresightOverlap) return false; // well beside it: the car ahead has to leave room / (ID) sudah cukup sejajar: mobil depan yang harus memberi ruang
            bool minds = gap < carLength * 2f + 1f + (knowsRoom ? Mathf.Max(0f, speed - Mathf.Max(0f, o.Car.ForwardSpeed)) : 0f); // it still keeps room for this car / (ID) ia masih menyisakan ruang untuk mobil ini
            for (float t = 0.25f; t <= laneForesight; t += 0.25f)
            {
                if (foresightPass && gap - closing * t < -carLength * 0.5f) return false; // past it before the lane closes / (ID) sudah lewat sebelum jalurnya tertutup
                float line = LineAt(o.LapDistance + other * t); // where the other car is then; this car gets there a moment later / (ID) tempat mobil lain saat itu
                float itsLane = Mathf.Clamp(line + (minds ? its : its * Mathf.Max(0f, 1f - t / 1.5f)), -usable, usable);
                float myLane = Mathf.Clamp(line + mine, -usable, usable);
                if (known && Mathf.Abs(Mathf.Clamp(line + Mathf.MoveTowards(its, known.planShift, laneChangeRate * t), -usable, usable) - myLane) < sideRoom * 0.9f) return true;
                if (Mathf.Abs(itsLane - myLane) < sideRoom * 0.9f) return true;
            }
            return false;
        }

        /// <summary>A bend that needs clearly less speed than now, within <see cref="yieldBeforeBend"/> seconds.
        /// (ID) Ada tikungan yang butuh kecepatan jelas lebih rendah dari sekarang, dalam yieldBeforeBend detik.</summary>
        bool BendSoon()
        {
            int start = progress.WaypointIndex, steps = Mathf.CeilToInt(speed * yieldBeforeBend / track.waypointSpacing);
            float limit = Mathf.Max(20f, speed * 0.85f), grip = Range(cornerAccel);
            for (int k = 0; k <= steps; k += 2)
            {
                float bend = fastLine != null ? fastLine.BendAt(start + k) : track.CurvatureAt(start + k) * Mathf.Deg2Rad;
                if (bend * limit * limit > grip) return true;
            }
            return false;
        }

        /// <summary>True when our own sideways speed takes us into the lane of a slower car ahead before we are past it.
        /// (ID) True kalau gerak samping kita sendiri membawa kita ke lajur mobil depan yang lebih pelan sebelum kita melewatinya.</summary>
        bool DriftingInto(RaceProgress o)
        {
            float closing = speed - Mathf.Max(0f, o.Car.ForwardSpeed);
            if (closing < 9f) return false; // only when much faster: passing a car of similar speed stays possible / (ID) hanya saat jauh lebih kencang: menyalip mobil yang lajunya mirip tetap bisa
            float t = Mathf.Min(ownDriftTime, Mathf.Max(0f, GapTo(o)) / closing + 0.2f);
            float mine = Me + (LaneSoon(progress) - Me) / Mathf.Max(0.01f, laneLookAhead) * t;
            float its = o.Lateral + (LaneSoon(o) - o.Lateral) / Mathf.Max(0.01f, laneLookAhead) * t;
            float before = o.Lateral - Me, after = its - mine;
            return Mathf.Abs(after) < LaneWidth || before * after < 0f; // ends in its lane, or crosses it / (ID) berakhir di lajurnya, atau memotongnya
        }

        /// <summary>Where another car will be sideways in <see cref="laneLookAhead"/> seconds, from its sideways speed, m.
        /// (ID) Posisi samping mobil lain dalam laneLookAhead detik, dari kecepatan sampingnya, m.</summary>
        float LaneSoon(RaceProgress o)
        {
            Vector3 right = track.PoseAt(o.LapDistance).rotation * Vector3.right;
            float sideSpeed = Vector3.Dot(o.Car.Body.linearVelocity, right);      // + = moving right / (ID) + = bergerak ke kanan
            return o.Lateral + sideSpeed * laneLookAhead;
        }

        /// <summary>True when no other car (except the one being passed) is in the lane <paramref name="lane"/>
        /// from just behind this car to <paramref name="until"/> metres ahead.
        /// (ID) Benar kalau tidak ada mobil lain (selain yang disalip) di lajur lane, dari tepat di belakang mobil ini sampai until meter ke depan.</summary>
        bool StripFree(RaceProgress passing, float lane, float until)
        {
            foreach (var c in others)
            {
                if (c == passing) continue;
                float g = GapTo(c);
                if (g > -(carLength * 2f + 1f) && g < until &&
                    (Mathf.Abs(c.Lateral - lane) < sideRoom || Mathf.Abs(LaneSoon(c) - lane) < sideRoom)) return false;
            }
            return true;
        }

        /// <summary>
        /// Behind a car in its lane: never closes in faster than it could still stop behind that car, even if that car
        /// brakes as hard as it can, after a short reaction time.
        /// Limit = sqrt(ownFollowBrake × (2 × room + v_ahead² / brake_ahead)), room = gap − car length − followGap − speed × followReaction.
        /// (ID) Di belakang mobil di lajurnya: tidak pernah mendekat lebih cepat dari kecepatan yang masih bisa berhenti di belakangnya,
        /// (ID) walau mobil itu mengerem sekuat-kuatnya, setelah waktu reaksi singkat.
        /// (ID) Batas = akar(ownFollowBrake × (2 × ruang + v_depan² / rem_depan)), ruang = jarak − panjang mobil − followGap − kecepatan × followReaction.
        /// </summary>
        /// <returns>True when this car is holding it up (the limit is below the speed it wants).
        /// (ID) True kalau mobil depan sedang menahannya (batasnya di bawah kecepatan yang diinginkan).</returns>
        bool FollowSafely(RaceProgress o, float gap, float otherSpeed)
        {
            float leadBrake = Mathf.Max(1f, o.Car.Profile.brakeDeceleration);    // hardest braking of the car ahead / (ID) rem terkuat mobil depan
            float room = gap - carLength - followGap - speed * followReaction;     // free road to its bumper / (ID) jalan kosong sampai bempernya
            float cap = Mathf.Sqrt(ownFollowBrake * (2f * Mathf.Max(0f, room) + otherSpeed * otherSpeed / leadBrake));
            // Already too close: go slower than the car ahead until the gap is back (2 m/s slower per metre short).
            // (ID) Sudah terlalu dekat: lebih pelan dari mobil depan sampai jaraknya kembali (2 m/s lebih pelan per meter kekurangan).
            if (room < 0f) cap = Mathf.Max(0f, cap + 2f * room);
            if (cap >= targetSpeed) return false;
            targetSpeed = cap; trafficLimited = true; LimitedBy = SpeedLimit.Follow;
            return true;
        }

        // ---------------------------------------------------------------------
        // Fuzzy overtaking / (ID) Menyalip dengan fuzzy
        // ---------------------------------------------------------------------
        // Rules and membership functions of E. Onieva, L. Cardamone, D. Loiacono, P. L. Lanzi, "Overtaking Opponents with Blocking Strategies Using Fuzzy Logic", IEEE CIG 2010 (figures 2-6, tables I and II).
        // Adapted: (1) more than one opponent: the car with the strongest rules counts; (2) where no rule applies the car follows the racing line of this kit;
        // (3) "Fast" does not press the throttle harder than the corner allows; (4) the target stays on the road (usable).
        // Dy is own position minus the opponent's, as tables I and II need; the two "Parallel" rules follow the text (opponent on the right: go to the left border).
        // (ID) Aturan dan fungsi keanggotaan dari makalah di atas. Yang disesuaikan: (1) lebih dari satu lawan: dipakai mobil yang aturannya paling kuat;
        // (ID) (2) kalau tidak ada aturan yang berlaku, mobil ikut garis balap kit ini; (3) "Fast" tidak menginjak gas melebihi yang diizinkan tikungan; (4) tujuan tetap di aspal.
        // (ID) Dy = posisi sendiri dikurangi posisi lawan, sesuai tabel I dan II; dua aturan "Parallel" mengikuti kalimat di makalah (lawan di kanan: ke tepi kiri).
        static readonly float[] FuzzyLanes = { -0.9f, -0.75f, -0.5f, -0.25f, 0f, 0.25f, 0.5f, 0.75f, 0.9f }; // Left4 .. Centre .. Right4
        // Rows: own position Left4..Left1, Right1..Right4. Columns: Dy Left2, Left1, Centre, Right1, Right2. Values: -4..4 = Left4..Right4.
        static readonly int[,] FuzzySituate = {
            { -4, -3, -3, 0, -4 }, { -3, -2, -2, 0, -4 }, { -2, -2, -1, 0, -3 }, { -1, 0, 1, -2, -2 },
            { 2, 2, 1, 0, 1 }, { 3, 0, 1, 1, 2 }, { 4, 0, 2, 2, 3 }, { 4, 0, 3, 3, 4 } };
        // Columns: Dy Left1, Centre, Right1; then the pedal (-1 = Slow, 1 = Fast).
        static readonly int[,] FuzzyAvoid = { { 0, 0, 1 }, { 0, 0, 1 }, { -4, 4, 1 }, { -4, 4, 1 }, { -1, 4, 4 }, { -1, -2, 4 }, { -1, 0, 0 }, { -1, 0, 0 } };
        static readonly int[,] FuzzyAvoidPedal = { { -1, -1, 1 }, { -1, -1, 1 }, { 1, -1, 1 }, { 1, 0, 1 }, { 1, 0, 1 }, { 1, -1, 1 }, { 1, -1, -1 }, { 1, -1, -1 } };
        static readonly float[] cdIs = new float[8], dyIs = new float[5];
        float fuzzyPedal;

        /// <summary>Trapezoid: 0 at a, 1 from b to c, 0 at d. (ID) Trapesium: 0 di a, 1 dari b sampai c, 0 di d.</summary>
        static float Trapezoid(float x, float a, float b, float c, float d) =>
            x < b ? (x <= a ? 0f : (x - a) / (b - a)) : x > c ? (x >= d ? 0f : (d - x) / (d - c)) : 1f;

        /// <summary>Speed it would drive now without other cars: the same corner rule as PlanSpeed. (ID) Laju kalau tidak ada mobil lain: aturan tikungan yang sama dengan PlanSpeed.</summary>
        float FreeSpeed()
        {
            float brakePlan = car.Profile.brakeDeceleration * Range(brakeConfidence), accel = Range(cornerAccel), best = targetSpeed;
            int start = progress.WaypointIndex, steps = Mathf.CeilToInt((speed * speed / (2f * Mathf.Max(1f, brakePlan)) + 15f) / track.waypointSpacing);
            for (int k = 0; k <= steps; k += 2)
            {
                float bend = fastLine != null ? fastLine.BendAt(start + k) : track.CurvatureAt(start + k) * Mathf.Deg2Rad;
                if (bend >= 1e-4f) best = Mathf.Min(best, Mathf.Sqrt(accel / bend + 2f * brakePlan * k * track.waypointSpacing));
            }
            return best;
        }

        float ChooseFuzzy()
        {
            const float Far = 1e9f;
            var race = RaceTracker.Instance;
            avoidLaneTime -= dt;
            laneMin = -usable; laneMax = usable;
            trafficLimited = false; sideBySide = false; fuzzyPedal = 0f;
            if (!race) return aimLane;
            float half = track.HalfWidth, cd = Mathf.Clamp(Me / half, -1f, 1f);
            for (int i = 0; i < 8; i++)
            {
                int k = i < 4 ? i : i + 1; // without Centre / (ID) tanpa Centre
                float peak = FuzzyLanes[k], before = i == 0 ? -Far : i == 4 ? -0.25f : FuzzyLanes[k - 1], after = i == 7 ? Far : i == 3 ? 0.25f : FuzzyLanes[k + 1];
                cdIs[i] = i == 0 ? Trapezoid(cd, -Far * 2f, -Far, peak, after) : i == 7 ? Trapezoid(cd, before, peak, Far, Far * 2f) : Trapezoid(cd, before, peak, peak, after);
            }
            float best = 0f, lane = aimLane, pedal = 0f, free = fuzzyFit >= 2 ? Mathf.Max(speed, FreeSpeed()) : speed;
            float allW = 0f, allSum = 0f, allPw = 0f, allPsum = 0f;
            float stretch = fuzzyFit >= 3 ? carLength + 0.5f - 2.2f : 0f; // Parallel up to a car length / (ID) Parallel sampai satu panjang mobil
            foreach (var o in race.Standings)
            {
                if (!o || o == progress || !o.Car) continue;
                float dx = GapTo(o), closing = free - Mathf.Max(0f, o.Car.ForwardSpeed), dy = Me - o.Lateral; // dx + = it is ahead / (ID) dx + = dia di depan
                float ttc = Mathf.Abs(closing) > 0.01f ? dx / closing : dx >= 0f ? Far : -Far;
                float near = Trapezoid(dx, 2.2f + stretch, 3f + stretch, 10f + stretch, 15f + stretch), parallel = Trapezoid(dx, -10f, -2.2f - stretch, 2.2f + stretch, 3f + stretch), back = Trapezoid(dx, -Far * 2f, -Far, -10f, -2.2f - stretch);
                float avoid = Trapezoid(ttc, -3f, -2f, 1f, 3f) * (1f - back), situate = dx > 0f ? Trapezoid(ttc, 1f, 3f, 10f, 15f) : 0f;
                dyIs[0] = Trapezoid(dy, -Far * 2f, -Far, -5f, -4f); dyIs[1] = Trapezoid(dy, -5f, -4f, -3f, -1f); dyIs[2] = Trapezoid(dy, -3f, -1f, 1f, 3f);
                dyIs[3] = Trapezoid(dy, 1f, 3f, 4f, 5f); dyIs[4] = Trapezoid(dy, 4f, 5f, Far, Far * 2f);
                if (fuzzyAtOnce && Mathf.Abs(dx) < carLength + 0.5f && Mathf.Abs(dy) >= carWidth) sideBySide = true;
                float w = 0f, sum = 0f, pw = 0f, psum = 0f;
                void Rule(float strength, float to, float press) { w += strength; sum += strength * to; if (press != 0f) { pw += strength; psum += strength * press; } }
                for (int i = 0; i < 8; i++)
                {
                    if (cdIs[i] <= 0f) continue;
                    for (int j = 0; j < 5; j++) Rule(Mathf.Min(situate, Mathf.Min(cdIs[i], dyIs[j])), FuzzyLanes[FuzzySituate[i, j] + 4], 0f);
                    Rule(Mathf.Min(avoid, Mathf.Min(cdIs[i], Mathf.Max(dyIs[0], dyIs[4]))), FuzzyLanes[i < 4 ? i : i + 1], 0f);
                    for (int j = 0; j < 3; j++) Rule(Mathf.Min(Mathf.Min(avoid, near), Mathf.Min(cdIs[i], dyIs[j + 1])), FuzzyLanes[FuzzyAvoid[i, j] + 4], FuzzyAvoidPedal[i, j]);
                }
                Rule(Mathf.Min(parallel, Mathf.Max(dyIs[0], dyIs[1])), FuzzyLanes[0], 0f); // it is on the right / (ID) lawan di kanan
                Rule(Mathf.Min(parallel, Mathf.Max(dyIs[3], dyIs[4])), FuzzyLanes[8], 0f);
                float brake = Mathf.Min(near, dyIs[2]); pw += brake; psum -= brake;        // right behind and very close / (ID) pas di belakang dan sangat dekat
                float strongest = Mathf.Max(w, brake);
                allW += w; allSum += sum; allPw += pw; allPsum += psum;
                if (strongest <= best) continue;
                best = strongest;
                float idle = Mathf.Clamp01(1f - w);                                          // no rule: racing line / (ID) tanpa aturan: garis balap
                lane = (sum * half + idle * aimLane) / Mathf.Max(1e-4f, w + idle);
                pedal = pw > 0f ? psum / Mathf.Max(1f, pw) : 0f;                             // weak rules press lightly / (ID) aturan yang lemah menekan sedikit
            }
            if (fuzzyFit >= 4 && best > 0f)
            {
                float idle = Mathf.Clamp01(1f - allW);
                lane = (allSum * half + idle * aimLane) / Mathf.Max(1e-4f, allW + idle);
                pedal = allPw > 0f ? allPsum / Mathf.Max(1f, allPw) : 0f;
            }
            if (fuzzyFit >= 1)
                foreach (var o in race.Standings)
                {
                    if (!o || o == progress || !o.Car) continue;
                    float gap = GapTo(o);
                    if (gap > 0f && (gap <= forwardSensor ? InMyWay(o, lane) : SameLane(o))) FollowSafely(o, gap, Mathf.Max(0f, o.Car.ForwardSpeed));
                }
            if (best > 0.05f) avoidLaneTime = 0.1f; // only for the "passing" column of the data / (ID) hanya untuk kolom "menyalip" di data
            fuzzyPedal = Mathf.Clamp(pedal, -1f, 1f);
            return Mathf.Clamp(lane, -usable, usable);
        }

        // ---------------------------------------------------------------------
        // 4. Recover / (ID) Pulih dari macet
        // ---------------------------------------------------------------------

        /// <summary>Backs out with the wheel turned the other way when it is stuck. True while reversing.
        /// (ID) Mundur dengan setir dibalik kalau macet. True selama sedang mundur.</summary>
        bool Recover()
        {
            if (reverseTimer > 0f)
            {
                reverseTimer -= dt;
                float back = -Mathf.Sign(progress.Lateral) * 0.8f;  // nose back toward the middle / (ID) moncong kembali ke tengah
                car.SetControls(0f, 1f, back);                     // brake pedal reverses when slow / (ID) pedal rem = mundur saat pelan
                return true;
            }
            bool racing = car.ControlsEnabled && progress.RaceDistance > 20f;
            stuckTimer = racing && Mathf.Abs(car.ForwardSpeed) < 2f ? stuckTimer + dt : 0f;
            if (stuckTimer > stuckTime) { stuckTimer = 0f; reverseTimer = 1.5f; return true; }
            return false;
        }

        // ---------------------------------------------------------------------
        // 5. Steer / (ID) Setir
        // ---------------------------------------------------------------------

        /// <summary>Steers toward the aim point, plus a little random wobble. Returns -1..1.
        /// (ID) Menyetir ke titik bidik, ditambah sedikit goyangan acak. Hasil -1..1.</summary>
        float Steer()
        {
            Vector3 target = track.PoseAt(aimDistance, aimLane).position;
            Vector3 local = transform.InverseTransformPoint(target);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;  // angle to the aim point / (ID) sudut ke titik bidik
            float wobble = (Mathf.PerlinNoise(noiseSeed, Time.time * 0.7f) - 0.5f) * 2f * Range(steerWobble);
            return Mathf.Clamp(angle / fullSteerAngle + wobble, -1f, 1f);
        }

        // ---------------------------------------------------------------------
        // 6. Plan the speed / (ID) Rencana kecepatan
        // ---------------------------------------------------------------------

        /// <summary>
        /// The slowest corner within braking distance sets the target speed.
        /// Corner speed = sqrt(cornerAccel / curvature), from v² / R = sideways acceleration.
        /// (ID) Tikungan paling lambat dalam jarak pengereman menentukan kecepatan tujuan.
        /// (ID) Kecepatan tikungan = akar(cornerAccel / kelengkungan), dari v² / R = percepatan samping.
        /// </summary>
        void PlanSpeed()
        {
            float brakePlan = car.Profile.brakeDeceleration * Range(brakeConfidence);  // braking it counts on / (ID) rem yang diandalkan
            float accel = Range(cornerAccel);
            float brakeDistance = speed * speed / (2f * Mathf.Max(1f, brakePlan)) + 15f; // how far to look / (ID) seberapa jauh dilihat
            int start = progress.WaypointIndex;
            int steps = Mathf.CeilToInt(brakeDistance / track.waypointSpacing);
            for (int k = 0; k <= steps; k += 2)
            {
                float curvature = fastLine != null ? fastLine.BendAt(start + k) : track.CurvatureAt(start + k) * Mathf.Deg2Rad;  // 1/radius / (ID) 1/jari-jari
                if (dynamicLine && passBend > 0f && Mathf.Abs(avoidOffset) > 0.3f)
                {
                    // Off the racing line the corner is the road's own bend at that side position. / (ID) Di luar garis balap, tikungannya adalah lengkungan jalan di posisi samping itu.
                    float road = track.SignedCurvatureAt(start + k) * Mathf.Deg2Rad;
                    float own = Mathf.Abs(road) / Mathf.Max(0.2f, 1f - road * Me);
                    curvature = Mathf.Lerp(curvature, own, passBend * Mathf.Clamp01(Mathf.Abs(avoidOffset) / 4f));
                }
                if (curvature < 1e-4f) continue;                                 // straight / (ID) lurus
                float cornerSpeed = Mathf.Sqrt(accel / curvature);
                // Fastest speed now that can still brake down to cornerSpeed by that point.
                // (ID) Kecepatan tertinggi sekarang yang masih sempat direm sampai cornerSpeed di titik itu.
                float reachable = Mathf.Sqrt(cornerSpeed * cornerSpeed + 2f * brakePlan * k * track.waypointSpacing);
                if (reachable < targetSpeed) { targetSpeed = reachable; LimitedBy = SpeedLimit.Corner; }
            }
        }

        // ---------------------------------------------------------------------
        // 7. Pedals / (ID) Pedal
        // ---------------------------------------------------------------------

        /// <summary>Turns the speed error into throttle and brake, delayed by the reaction time, and sends the controls.
        /// (ID) Mengubah selisih kecepatan menjadi gas dan rem, ditunda waktu reaksi, lalu mengirim kontrol ke mobil.</summary>
        void Pedals(float steer)
        {
            float error = targetSpeed - speed;  // + = too slow / (ID) + = terlalu pelan
            float wantThrottle = Mathf.Min(Mathf.Clamp01(error * throttleResponse), throttleLimit);
            // Braking for a car ahead is firm, like a driver who sees the gap closing.
            // (ID) Rem karena mobil di depan dibuat tegas, seperti sopir yang melihat jarak makin dekat.
            float wantBrake = Mathf.Clamp01(-error * (trafficLimited ? Mathf.Max(1f, brakeResponse) : brakeResponse));
            if (fuzzyPassing && fuzzyPedal < 0f) { wantBrake = Mathf.Max(wantBrake, -fuzzyPedal); wantThrottle = 0f; } // emergency pedal of the fuzzy rules / (ID) pedal darurat dari aturan fuzzy
            float follow = 1f - Mathf.Exp(-dt / Mathf.Max(0.01f, Range(reaction))); // share of the change made this step / (ID) bagian perubahan di langkah ini
            throttleNow = Mathf.Lerp(throttleNow, wantThrottle, follow);
            brakeNow = Mathf.Lerp(brakeNow, wantBrake, follow);
            car.SetControls(throttleNow, brakeNow, steer);
        }

        // =====================================================================
        // RACING LINE  /  (ID) GARIS BALAP
        // =====================================================================

        /// <summary>Racing line at a distance: sideways shift from the waypoint there, -1 = left edge, +1 = right edge (inside of corners).
        /// (ID) Garis balap di suatu jarak: geseran ke samping dari waypoint di situ, -1 = pinggir kiri, +1 = pinggir kanan (sisi dalam tikungan).</summary>
        static float RacingLineAt(Track track, float distance)
        {
            if (!racingLines.TryGetValue(track, out var line) || line == null || line.Length != track.WaypointCount)
                racingLines[track] = line = BuildRacingLine(track);
            return line[track.WaypointIndexAt(distance)];
        }

        /// <summary>Builds the racing line once per track from the smoothed curvature: it moves toward the inside of corners.
        /// A simple rule, not an optimised (fastest) line.
        /// (ID) Membuat garis balap sekali per sirkuit dari kelengkungan yang dihaluskan: bergeser ke sisi dalam tikungan.
        /// (ID) Aturan sederhana, bukan garis optimal (tercepat).</summary>
        static float[] BuildRacingLine(Track track)
        {
            int n = track.WaypointCount;
            var curv = new float[n];  // signed bend at each waypoint / (ID) belokan bertanda tiap waypoint
            for (int i = 0; i < n; i++) curv[i] = track.SignedCurvatureAt(i);

            // Smooth over about ±30 m so the car eases to the inside before the apex and back out after.
            // (ID) Dihaluskan sekitar ±30 m supaya mobil pelan-pelan ke sisi dalam sebelum apex dan keluar lagi sesudahnya.
            int w = Mathf.Max(1, Mathf.RoundToInt(30f / track.waypointSpacing)); // half window in waypoints / (ID) separuh jendela, dalam waypoint
            var line = new float[n];
            const float saturate = 0.8f;  // degrees per metre that counts as "full inside" / (ID) derajat per meter yang dianggap "penuh di dalam"
            for (int i = 0; i < n; i++)
            {
                float sum = 0f, weight = 0f;
                for (int k = -w; k <= w; k++)
                {
                    float f = 1f - Mathf.Abs(k) / (float)(w + 1); // triangle weight / (ID) bobot segitiga
                    sum += curv[track.Wrap(i + k)] * f;
                    weight += f;
                }
                line[i] = Mathf.Clamp(sum / weight / saturate, -1f, 1f);
            }
            return line;
        }
    }
}
