using UnityEngine;

namespace RacingNpc
{
    /// <summary>
    /// Where one car is in the race: lap, distance along the track, side offset, position.
    /// A lap only counts after passing every checkpoint in order, so cutting across does not pay.
    /// (ID) Posisi satu mobil dalam balapan: lap, jarak di lintasan, geseran samping, urutan. Lap baru dihitung setelah melewati semua checkpoint berurutan, jadi memotong jalan tidak menguntungkan.</summary>
    [RequireComponent(typeof(Car))]
    [DefaultExecutionOrder(150)]
    public class RaceProgress : MonoBehaviour
    {
        /// <summary>
        /// Waypoints searched around the last known point each step (larger = more tolerant of big jumps).
        /// (ID) Jumlah waypoint yang dicari di sekitar titik terakhir tiap langkah (lebih besar = lebih toleran terhadap lompatan besar).
        /// </summary>
        [Tooltip("Waypoints searched around the last known point each step (larger = more tolerant of big jumps).\n(ID) Jumlah waypoint yang dicari di sekitar titik terakhir tiap langkah (lebih besar = lebih toleran terhadap lompatan besar).")]
        public int searchWindow = 30;

        /// <summary>
        /// The car this belongs to.
        /// (ID) Mobil pemilik komponen ini.
        /// </summary>
        public Car Car { get; private set; }
        /// <summary>
        /// Track being raced.
        /// (ID) Sirkuit yang dipakai.
        /// </summary>
        public Track Track { get; private set; }

        /// <summary>Completed laps. -1 while still behind the start line on the grid.
        /// (ID) Lap yang sudah selesai. -1 selama masih di belakang garis start di grid.</summary>
        public int CompletedLaps { get; private set; }
        /// <summary>Distance from the start line along this lap, metres.
        /// (ID) Jarak dari garis start di lap ini, meter.</summary>
        public float LapDistance { get; private set; }
        /// <summary>Signed distance from the centre line, metres (positive = right).
        /// (ID) Jarak bertanda dari garis tengah, meter (positif = kanan).</summary>
        public float Lateral { get; private set; }
        /// <summary>Distance covered in the race, used for ordering. Negative on the grid.
        /// (ID) Jarak tempuh dalam balapan, dipakai untuk urutan. Negatif di grid.</summary>
        public float RaceDistance => CompletedLaps * (Track ? Track.Length : 0f) + LapDistance;
        /// <summary>
        /// Next checkpoint to pass on this lap.
        /// (ID) Checkpoint berikutnya yang harus dilewati di lap ini.
        /// </summary>
        public int NextCheckpoint { get; private set; }
        /// <summary>
        /// Race position (1 = leader).
        /// (ID) Posisi balapan (1 = terdepan).
        /// </summary>
        public int Position { get; internal set; }
        /// <summary>
        /// Has finished the race.
        /// (ID) Sudah finis.
        /// </summary>
        public bool Finished { get; internal set; }
        /// <summary>
        /// Race time at the finish, s.
        /// (ID) Waktu balapan saat finis, detik.
        /// </summary>
        public float FinishTime { get; internal set; }
        /// <summary>
        /// Time of the last completed lap, s.
        /// (ID) Waktu lap terakhir yang selesai, detik.
        /// </summary>
        public float LastLapTime { get; private set; }
        /// <summary>
        /// Best lap time, s (infinity until the first lap).
        /// (ID) Waktu lap terbaik, detik (tak terhingga sebelum lap pertama).
        /// </summary>
        public float BestLapTime { get; private set; } = float.PositiveInfinity;
        /// <summary>
        /// Time on the current lap, s.
        /// (ID) Waktu di lap sekarang, detik.
        /// </summary>
        public float CurrentLapTime => Time.time - lapStartTime;
        /// <summary>Within the asphalt plus kerbs.
        /// (ID) Di dalam aspal ditambah kerb.</summary>
        public bool OnRoad => Track && Mathf.Abs(Lateral) <= Track.HalfWidth + Track.kerbWidth;
        /// <summary>Last distance where the car was on the road, upright and grounded (for respawn).
        /// (ID) Jarak terakhir saat mobil di jalan, tegak, dan menapak (untuk respawn).</summary>
        public float SafeDistance { get; private set; }
        /// <summary>
        /// Index of the nearest track waypoint.
        /// (ID) Indeks waypoint lintasan terdekat.
        /// </summary>
        public int WaypointIndex => hint;

        /// <summary>
        /// Raised each time a lap is completed.
        /// (ID) Dipicu setiap lap selesai.
        /// </summary>
        public event System.Action<RaceProgress> LapCompleted;

        /// <summary>
        /// Last nearest waypoint, used to search nearby only.
        /// (ID) Sampel terdekat terakhir, agar pencarian hanya di sekitarnya.
        /// </summary>
        int hint = -1;
        /// <summary>
        /// Time the current lap started.
        /// (ID) Waktu lap sekarang dimulai.
        /// </summary>
        float lapStartTime;
        /// <summary>
        /// Lap timing has started.
        /// (ID) Pencatatan waktu lap sudah dimulai.
        /// </summary>
        bool started;

        /// <summary>
        /// Unity: called once when the object is created.
        /// (ID) Unity: dipanggil sekali saat objek dibuat.
        /// </summary>
        void Awake() => Car = GetComponent<Car>();

        /// <summary>
        /// Links this car to a track and finds its starting point.
        /// (ID) Menghubungkan mobil ke sirkuit dan mencari titik awalnya.
        /// </summary>
        public void Init(Track track)
        {
            Track = track;
            hint = -1;
            started = false;
            Finished = false;
            Sample();
        }

        /// <summary>Lap timer starts now (call at the start signal).
        /// (ID) Timer lap mulai sekarang (panggil saat sinyal start).</summary>
        public void StartTiming() => lapStartTime = Time.time;

        /// <summary>
        /// Unity: called every physics step (0.02 s).
        /// (ID) Unity: dipanggil tiap langkah fisika (0,02 s).
        /// </summary>
        void FixedUpdate()
        {
            if (Track) Sample();
        }

        /// <summary>
        /// Updates distance, side offset, checkpoints and laps.
        /// (ID) Memperbarui jarak, geseran samping, checkpoint, dan lap.
        /// </summary>
        void Sample()
        {
            Track.EnsureBaked();
            float d = Track.Locate(transform.position, hint, searchWindow, out int index, out float lateral);
            hint = index;
            Lateral = lateral;

            if (!started)
            {
                started = true;
                // Behind the line (grid) or already past it.
                // (ID) Di belakang garis (grid) atau sudah melewatinya.
                bool behind = d > Track.Length * 0.5f;
                CompletedLaps = behind ? -1 : 0;
                NextCheckpoint = behind ? Track.checkpointCount : 1;
                LapDistance = d;
                SafeDistance = d;
                return;
            }

            float previous = LapDistance;
            float half = Track.Length * 0.5f;

            if (d - previous < -half)
            {
                // Wrapped forward over the start line.
                // (ID) Melewati garis start ke depan.
                if (NextCheckpoint >= Track.checkpointCount)
                {
                    if (CompletedLaps >= 0)
                    {
                        LastLapTime = Time.time - lapStartTime;
                        if (LastLapTime < BestLapTime) BestLapTime = LastLapTime;
                    }
                    CompletedLaps++;
                    NextCheckpoint = 1;
                    lapStartTime = Time.time;
                    if (CompletedLaps > 0) LapCompleted?.Invoke(this);
                }
                else
                {
                    // Reached the line without the checkpoints: treat as still on the old lap.
                    // (ID) Sampai di garis tanpa melewati checkpoint: dianggap masih di lap lama.
                    d = previous;
                }
            }
            else if (d - previous > half)
            {
                // Rolled backwards over the line.
                // (ID) Mundur melewati garis.
                CompletedLaps--;
                NextCheckpoint = Track.checkpointCount;
            }
            else
            {
                // A checkpoint counts when the car is up to 40 m past it, in order.
                // (ID) Checkpoint dihitung kalau mobil sampai 40 m melewatinya, berurutan.
                while (NextCheckpoint < Track.checkpointCount &&
                       d >= Track.CheckpointDistance(NextCheckpoint) &&
                       d - Track.CheckpointDistance(NextCheckpoint) < 40f)
                    NextCheckpoint++;
            }

            LapDistance = d;
            if (OnRoad && Car.Grounded && Vector3.Dot(transform.up, Vector3.up) > 0.7f) SafeDistance = d;
        }
    }
}
