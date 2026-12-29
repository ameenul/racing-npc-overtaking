using UnityEngine;

namespace RacingNpc
{
    /// <summary>
    /// Countdown before the race: cars are held still (controls off), then "3, 2, 1, GO"
    /// and <see cref="RaceTracker.StartRace"/>. Turn off <see cref="RaceTracker.startOnPlay"/> when using this.
    /// (ID) Hitung mundur sebelum balapan: mobil ditahan (kontrol mati), lalu 3, 2, 1, GO dan RaceTracker.StartRace. Matikan RaceTracker.startOnPlay kalau memakai ini.</summary>
    [DefaultExecutionOrder(210)]
    public class RaceStartSequence : MonoBehaviour
    {
        /// <summary>
        /// Seconds before the first number shows.
        /// (ID) Detik sebelum angka pertama muncul.
        /// </summary>
        [Tooltip("Seconds before the first number shows.\n(ID) Detik sebelum angka pertama muncul.")]
        [Min(0)] public float delay = 1f;
        /// <summary>
        /// Numbers counted down, e.g. 3 gives 3, 2, 1, GO.
        /// (ID) Angka hitung mundur, misalnya 3 menghasilkan 3, 2, 1, GO.
        /// </summary>
        [Tooltip("Numbers counted down, e.g. 3 gives 3, 2, 1, GO.\n(ID) Angka hitung mundur, misalnya 3 menghasilkan 3, 2, 1, GO.")]
        [Min(1)] public int count = 3;
        /// <summary>
        /// Seconds the GO text stays.
        /// (ID) Detik tulisan GO ditampilkan.
        /// </summary>
        [Tooltip("Seconds the GO text stays.\n(ID) Detik tulisan GO ditampilkan.")]
        [Min(0)] public float goTime = 1f;
        public bool startOnPlay = true;

        /// <summary>
        /// The countdown in the scene.
        /// (ID) Hitung mundur di scene.
        /// </summary>
        public static RaceStartSequence Instance { get; private set; }
        /// <summary>Text to show now ("3", "2", "1", "GO") or empty.
        /// (ID) Teks yang ditampilkan sekarang (3, 2, 1, GO) atau kosong.</summary>
        public string Label { get; private set; } = "";
        /// <summary>
        /// Countdown in progress.
        /// (ID) Hitung mundur sedang berjalan.
        /// </summary>
        public bool Running { get; private set; }

        /// <summary>
        /// Seconds since the countdown started, counted in physics steps so every start is identical.
        /// (ID) Detik sejak hitung mundur dimulai, dihitung per langkah fisika supaya setiap start sama persis.
        /// </summary>
        float elapsed;

        /// <summary>
        /// Unity: called once when the object is created.
        /// (ID) Unity: dipanggil sekali saat objek dibuat.
        /// </summary>
        void Awake() => Instance = this;
        /// <summary>
        /// Unity: called when the object is removed.
        /// (ID) Unity: dipanggil saat objek dihapus.
        /// </summary>
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>
        /// Unity: called once before the first frame.
        /// (ID) Unity: dipanggil sekali sebelum frame pertama.
        /// </summary>
        void Start()
        {
            if (startOnPlay) Begin();
        }

        /// <summary>
        /// Starts the countdown.
        /// (ID) Memulai hitung mundur.
        /// </summary>
        public void Begin()
        {
            var tracker = RaceTracker.Instance;
            if (tracker) tracker.startOnPlay = false;
            SetControls(false);
            elapsed = 0f;
            Running = true;
        }

        /// <summary>
        /// Unity: called every physics step. The countdown runs here (not in Update) so the cars always wait
        /// the same number of physics steps before GO, whatever the frame rate or time scale.
        /// (ID) Unity: dipanggil tiap langkah fisika. Hitung mundur dijalankan di sini (bukan di Update) supaya mobil
        /// (ID) selalu menunggu jumlah langkah fisika yang sama sebelum GO, berapa pun frame rate atau time scale.
        /// </summary>
        void FixedUpdate()
        {
            elapsed += Time.fixedDeltaTime;
            if (!Running)
            {
                if (Label != "" && elapsed > delay + count + goTime) Label = "";
                return;
            }
            float t = elapsed - delay;
            if (t < 0f) { Label = ""; return; }
            if (t < count) { Label = (count - Mathf.FloorToInt(t)).ToString(); return; }

            Label = "GO";
            Running = false;
            SetControls(true);
            if (RaceTracker.Instance) RaceTracker.Instance.StartRace();
        }

        /// <summary>
        /// Turns the controls of every car on or off.
        /// (ID) Menyalakan atau mematikan kontrol semua mobil.
        /// </summary>
        static void SetControls(bool on)
        {
            foreach (var car in FindObjectsByType<Car>(FindObjectsSortMode.None)) car.ControlsEnabled = on;
        }
    }
}
