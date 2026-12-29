using System.Collections.Generic;
using UnityEngine;

namespace RacingNpc
{
    /// <summary>
    /// Scene-level race bookkeeping: registers cars, orders them, counts laps to the finish
    /// and puts stuck, flipped or lost cars back on the road. Start lights, HUD and menus
    /// listen to its events instead of being built into it.
    /// (ID) Pencatatan balapan di tingkat scene: mendaftarkan mobil, mengurutkan, menghitung lap sampai finis, dan mengembalikan mobil yang macet, terbalik, atau tersesat ke jalan. Lampu start, HUD, dan menu mendengarkan event-nya.</summary>
    [DefaultExecutionOrder(200)]
    public class RaceTracker : MonoBehaviour
    {
        /// <summary>
        /// Track of this race.
        /// (ID) Sirkuit balapan ini.
        /// </summary>
        public Track track;
        [Min(1)] public int laps = 3;
        /// <summary>
        /// Start timing as soon as the scene plays (no countdown). Turn off when a start sequence calls StartRace.
        /// (ID) Mulai mencatat waktu begitu scene diputar (tanpa hitung mundur). Matikan kalau urutan start memanggil StartRace.
        /// </summary>
        [Tooltip("Start timing as soon as the scene plays (no countdown). Turn off when a start sequence calls StartRace.\n(ID) Mulai mencatat waktu begitu scene diputar (tanpa hitung mundur). Matikan kalau urutan start memanggil StartRace.")]
        public bool startOnPlay = true;

        /// <summary>
        /// Seconds upside down or stuck before the car is put back automatically. 0 = never.
        /// (ID) Detik terbalik atau macet sebelum mobil dikembalikan otomatis. 0 = tidak pernah.
        /// </summary>
        [Header("Respawn")]
        [Tooltip("Seconds upside down or stuck before the car is put back automatically. 0 = never.\n(ID) Detik terbalik atau macet sebelum mobil dikembalikan otomatis. 0 = tidak pernah.")]
        [Min(0)] public float autoRespawnDelay = 3f;
        /// <summary>
        /// Distance from the road edge, metres, beyond which a car counts as lost.
        /// (ID) Jarak dari pinggir jalan, meter, yang membuat mobil dianggap tersesat.
        /// </summary>
        [Tooltip("Distance from the road edge, metres, beyond which a car counts as lost.\n(ID) Jarak dari pinggir jalan, meter, yang membuat mobil dianggap tersesat.")]
        [Min(5)] public float lostDistance = 40f;
        /// <summary>
        /// Metres behind the last safe point where a car is put back.
        /// (ID) Meter di belakang titik aman terakhir tempat mobil dikembalikan.
        /// </summary>
        [Tooltip("Metres behind the last safe point where a car is put back.\n(ID) Meter di belakang titik aman terakhir tempat mobil dikembalikan.")]
        [Min(0)] public float respawnBack = 5f;

        /// <summary>
        /// The race tracker in the scene.
        /// (ID) Pencatat balapan di scene.
        /// </summary>
        public static RaceTracker Instance { get; private set; }
        /// <summary>
        /// Cars in race order.
        /// (ID) Mobil sesuai urutan balapan.
        /// </summary>
        public IReadOnlyList<RaceProgress> Standings => standings;
        /// <summary>
        /// Seconds since the start.
        /// (ID) Detik sejak start.
        /// </summary>
        public float RaceTime => started ? Time.time - startTime : 0f;
        /// <summary>
        /// The race has started.
        /// (ID) Balapan sudah dimulai.
        /// </summary>
        public bool Started => started;

        /// <summary>
        /// Raised at the start.
        /// (ID) Dipicu saat start.
        /// </summary>
        public event System.Action RaceStarted;
        /// <summary>
        /// Raised when a car finishes.
        /// (ID) Dipicu saat mobil finis.
        /// </summary>
        public event System.Action<RaceProgress> CarFinished;
        /// <summary>
        /// Raised when a car is put back on the road.
        /// (ID) Dipicu saat mobil dikembalikan ke jalan.
        /// </summary>
        public event System.Action<Car> CarRespawned;

        /// <summary>
        /// Cars in race order.
        /// (ID) Mobil sesuai urutan balapan.
        /// </summary>
        readonly List<RaceProgress> standings = new List<RaceProgress>();
        /// <summary>
        /// Seconds each car has been flipped, stuck or lost.
        /// (ID) Lama tiap mobil terbalik, macet, atau tersesat, detik.
        /// </summary>
        readonly Dictionary<RaceProgress, float> troubleTime = new Dictionary<RaceProgress, float>();
        /// <summary>
        /// The race has started.
        /// (ID) Balapan sudah dimulai.
        /// </summary>
        bool started;
        /// <summary>
        /// Time of the start.
        /// (ID) Waktu start.
        /// </summary>
        float startTime;
        /// <summary>
        /// Cars finished so far.
        /// (ID) Jumlah mobil yang sudah finis.
        /// </summary>
        int finishedCount;

        /// <summary>
        /// Unity: called once when the object is created.
        /// (ID) Unity: dipanggil sekali saat objek dibuat.
        /// </summary>
        void Awake()
        {
            Instance = this;
            if (!track) track = FindFirstObjectByType<Track>();
        }

        /// <summary>
        /// Unity: called when the object is removed.
        /// (ID) Unity: dipanggil saat objek dihapus.
        /// </summary>
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Unity: called once before the first frame.
        /// (ID) Unity: dipanggil sekali sebelum frame pertama.
        /// </summary>
        void Start()
        {
            foreach (var car in FindObjectsByType<Car>(FindObjectsSortMode.None)) Register(car);
            if (startOnPlay) StartRace();
        }

        /// <summary>
        /// Adds a car to the race and returns its progress tracker.
        /// (ID) Menambah mobil ke balapan dan mengembalikan pencatat progresnya.
        /// </summary>
        public RaceProgress Register(Car car)
        {
            var p = car.GetComponent<RaceProgress>();
            if (!p) p = car.gameObject.AddComponent<RaceProgress>();
            if (standings.Contains(p)) return p;
            p.Init(track);
            p.LapCompleted += OnLapCompleted;
            standings.Add(p);
            var input = car.GetComponent<PlayerCarInput>();
            if (input) input.ResetPressed += () => Respawn(car);
            return p;
        }

        /// <summary>Begin timing (call when the start lights go out).
        /// (ID) Mulai mencatat waktu (panggil saat lampu start padam).</summary>
        public void StartRace()
        {
            started = true;
            startTime = Time.time;
            foreach (var p in standings) p.StartTiming();
            RaceStarted?.Invoke();
        }

        /// <summary>Put a car back on the centre of the road, a little behind where it left it.
        /// (ID) Mengembalikan mobil ke tengah jalan, sedikit di belakang tempat ia keluar.</summary>
        public void Respawn(Car car)
        {
            var p = car.GetComponent<RaceProgress>();
            if (!p || !track) return;
            var pose = track.PoseAt(p.SafeDistance - respawnBack);
            car.Place(pose.position + pose.up * 0.6f, pose.rotation);
            troubleTime.Remove(p);
            CarRespawned?.Invoke(car);
        }

        /// <summary>
        /// Counts the laps of a car and marks it finished.
        /// (ID) Menghitung lap mobil dan menandai saat finis.
        /// </summary>
        void OnLapCompleted(RaceProgress p)
        {
            if (p.Finished || !started || p.CompletedLaps < laps) return;
            p.Finished = true;
            p.FinishTime = RaceTime;
            finishedCount++;
            CarFinished?.Invoke(p);
        }

        /// <summary>
        /// Unity: called every physics step (0.02 s).
        /// (ID) Unity: dipanggil tiap langkah fisika (0,02 s).
        /// </summary>
        void FixedUpdate()
        {
            // Finished cars keep their finishing order; the rest are ordered by distance.
            // (ID) Mobil yang sudah finis tetap di urutan finisnya; sisanya diurutkan menurut jarak.
            standings.Sort((a, b) =>
            {
                if (a.Finished && b.Finished) return a.FinishTime.CompareTo(b.FinishTime);
                if (a.Finished != b.Finished) return a.Finished ? -1 : 1;
                return b.RaceDistance.CompareTo(a.RaceDistance);
            });
            for (int i = 0; i < standings.Count; i++) standings[i].Position = i + 1;

            if (autoRespawnDelay > 0f) CheckTrouble();
        }

        /// <summary>
        /// Puts flipped, stuck or lost cars back on the road.
        /// (ID) Mengembalikan mobil yang terbalik, macet, atau tersesat ke jalan.
        /// </summary>
        void CheckTrouble()
        {
            foreach (var p in standings)
            {
                var car = p.Car;
                bool flipped = Vector3.Dot(car.transform.up, Vector3.up) < 0.3f;
                bool lost = Mathf.Abs(p.Lateral) > track.HalfWidth + lostDistance;
                bool fallen = car.transform.position.y < track.PoseAt(p.LapDistance).position.y - 20f;
                bool stuck = started && car.Throttle > 0.5f && car.Speed < 1f;

                if (fallen || lost) { Respawn(car); continue; }
                if (flipped || stuck)
                {
                    troubleTime.TryGetValue(p, out float t);
                    t += Time.fixedDeltaTime;
                    if (t >= autoRespawnDelay) { Respawn(car); continue; }
                    troubleTime[p] = t;
                }
                else troubleTime.Remove(p);
            }
        }
    }
}
