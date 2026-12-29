using System.Collections.Generic;
using UnityEngine;

namespace RacingNpc
{
    /// <summary>
    /// Puts a car back on the road when it cannot or does not get back by itself:
    /// 1. Deep in the grass or sand. Touching the edge does not start the clock; once it runs, only coming back to the road stops it.
    /// 2. Leaning over so far that it is about to roll. Back on its wheels in time = no respawn.
    /// Players see the last seconds on screen (<see cref="RespawnCountdown"/>).
    /// (ID) Mengembalikan mobil ke jalan kalau ia tidak bisa atau tidak kembali sendiri:
    /// (ID) 1. Masuk agak dalam ke rumput atau pasir. Menyentuh pinggirnya saja belum dihitung; setelah dihitung, hanya kembali ke jalan yang menghentikannya.
    /// (ID) 2. Miring sampai hampir terbalik. Kalau sempat tegak lagi, tidak jadi dikembalikan.
    /// (ID) Pemain melihat detik-detik terakhirnya di layar (RespawnCountdown).
    /// </summary>
    public class RunoffRespawn : MonoBehaviour
    {
        /// <summary>Seconds until the respawn from grass or sand. (ID) Detik sampai dikembalikan dari rumput atau pasir.</summary>
        public const float Delay = 5f;
        /// <summary>Metres past the kerb where the clock starts. (ID) Meter dari kerb saat waktu mulai dihitung.</summary>
        public const float Depth = 3f;
        /// <summary>Seconds until the respawn of a car on its side. (ID) Detik sampai mobil yang miring dikembalikan.</summary>
        public const float TiltDelay = 3f;
        /// <summary>The clock starts when the car leans more than 60 degrees and stops below 37 (1 = upright, 0 = on its side).
        /// (ID) Waktu mulai saat mobil miring lebih dari 60 derajat dan berhenti di bawah 37 (1 = tegak, 0 = rebah ke samping).</summary>
        const float Tilted = 0.5f, Upright = 0.8f;

        readonly Dictionary<RaceProgress, float> outTime = new Dictionary<RaceProgress, float>();
        readonly Dictionary<RaceProgress, float> tiltTime = new Dictionary<RaceProgress, float>();
        readonly Dictionary<Car, float> remaining = new Dictionary<Car, float>();
        Track track;

        /// <summary>Respawns so far. (ID) Jumlah respawn sejauh ini.</summary>
        public int Count { get; private set; }

        public void Init(Track onTrack) => track = onTrack;

        /// <summary>Seconds until this car is put back; infinity when no clock runs. (ID) Detik sampai mobil ini dikembalikan; tak hingga kalau tidak dihitung.</summary>
        public float Remaining(Car car) => remaining.TryGetValue(car, out float t) ? t : float.PositiveInfinity;

        void FixedUpdate()
        {
            var tracker = RaceTracker.Instance;
            remaining.Clear();
            if (!track || !tracker || !tracker.Started) return;
            foreach (var p in tracker.Standings)
            {
                float outside = Mathf.Abs(p.Lateral) - track.HalfWidth - track.kerbWidth; // m past the kerb / (ID) m dari kerb
                float up = p.Car.transform.up.y;
                float left = Mathf.Min(
                    Delay - Run(outTime, p, outside >= Depth, outside < 0f || p.Finished),
                    TiltDelay - Run(tiltTime, p, up < Tilted, up > Upright));
                if (left <= 0f)
                {
                    outTime.Remove(p);
                    tiltTime.Remove(p);
                    Count++;
                    tracker.Respawn(p.Car);
                }
                else if (outTime.ContainsKey(p) || tiltTime.ContainsKey(p)) remaining[p.Car] = left;
            }
        }

        /// <summary>A clock that starts, keeps running and stops. Returns its seconds. (ID) Jam yang mulai, terus berjalan, dan berhenti. Hasil: detiknya.</summary>
        static float Run(Dictionary<RaceProgress, float> clock, RaceProgress p, bool start, bool stop)
        {
            bool running = clock.TryGetValue(p, out float t);
            if (stop || !(running || start)) { if (running) clock.Remove(p); return 0f; }
            return clock[p] = t + Time.fixedDeltaTime;
        }
    }
}
