using UnityEngine;
using UnityEngine.Splines;

namespace RacingNpc
{
    /// <summary>
    /// A circuit drawn as a closed spline. The spline is baked into evenly spaced waypoints (one per
    /// <see cref="waypointSpacing"/> metres) so that race progress, respawn points, grid slots and the
    /// AI racing line can all be looked up quickly by distance along the track.
    /// Distance 0 is the start/finish line; the track runs in the direction of the spline.
    /// Waypoint = a point on the CENTRE of the road. The AI racing line is not stored here: it is a sideways
    /// shift from these waypoints (see RacingDriver).
    /// (ID) Sirkuit yang digambar sebagai spline tertutup. Spline dipanggang menjadi waypoint berjarak sama (satu tiap waypointSpacing meter) supaya progres balapan, titik respawn, slot grid, dan garis balap AI bisa dicari cepat menurut jarak. Jarak 0 adalah garis start/finish; arah lintasan mengikuti arah spline.
    /// (ID) Waypoint = titik di TENGAH jalan. Garis balap AI tidak disimpan di sini: garis balap adalah geseran ke samping dari waypoint ini (lihat RacingDriver).</summary>
    [RequireComponent(typeof(SplineContainer))]
    public class Track : MonoBehaviour
    {
        /// <summary>
        /// Width of the asphalt, metres.
        /// (ID) Lebar aspal, meter.
        /// </summary>
        [Header("Shape")]
        [Tooltip("Width of the asphalt, metres.\n(ID) Lebar aspal, meter.")]
        [Min(4)] public float roadWidth = 26f;
        /// <summary>
        /// Width of the kerbs on each side of corners, metres.
        /// (ID) Lebar kerb di tiap sisi tikungan, meter.
        /// </summary>
        [Tooltip("Width of the kerbs on each side of corners, metres.\n(ID) Lebar kerb di tiap sisi tikungan, meter.")]
        [Min(0)] public float kerbWidth = 1.2f;
        /// <summary>
        /// Corner sharpness (degrees per metre) above which kerbs are placed.
        /// (ID) Ketajaman tikungan (derajat per meter) di atas nilai ini diberi kerb.
        /// </summary>
        [Tooltip("Corner sharpness (degrees per metre) above which kerbs are placed.\n(ID) Ketajaman tikungan (derajat per meter) di atas nilai ini diberi kerb.")]
        [Min(0)] public float kerbCurvature = 0.35f;
        /// <summary>
        /// Distance between waypoints (centre-line points), metres.
        /// (ID) Jarak antar waypoint (titik tengah jalan), meter.
        /// </summary>
        [Tooltip("Distance between waypoints (centre-line points), metres.\n(ID) Jarak antar waypoint (titik tengah jalan), meter.")]
        [UnityEngine.Serialization.FormerlySerializedAs("sampleSpacing")]
        [Range(0.5f, 5f)] public float waypointSpacing = 1f;

        /// <summary>
        /// Checkpoints a car must pass in order for a lap to count (cutting is ignored).
        /// (ID) Checkpoint yang harus dilewati berurutan supaya lap dihitung (memotong jalan diabaikan).
        /// </summary>
        [Header("Race")]
        [Tooltip("Checkpoints a car must pass in order for a lap to count (cutting is ignored).\n(ID) Checkpoint yang harus dilewati berurutan supaya lap dihitung (memotong jalan diabaikan).")]
        [Range(3, 64)] public int checkpointCount = 12;
        /// <summary>
        /// Distance from the start line to the first grid row, metres.
        /// (ID) Jarak dari garis start ke baris grid pertama, meter.
        /// </summary>
        [Tooltip("Distance from the start line to the first grid row, metres.\n(ID) Jarak dari garis start ke baris grid pertama, meter.")]
        [Min(0)] public float gridStartOffset = 8f;
        /// <summary>
        /// Distance between grid rows, metres.
        /// (ID) Jarak antar baris grid, meter.
        /// </summary>
        [Tooltip("Distance between grid rows, metres.\n(ID) Jarak antar baris grid, meter.")]
        [Min(2)] public float gridRowSpacing = 8f;

        /// <summary>
        /// Surface of the asphalt.
        /// (ID) Permukaan aspal.
        /// </summary>
        [Header("Surfaces")]
        public SurfaceProfile roadSurface;
        /// <summary>
        /// Surface of the kerbs.
        /// (ID) Permukaan kerb.
        /// </summary>
        public SurfaceProfile kerbSurface;
        /// <summary>
        /// Surface of the gravel run-off outside the corners. Empty = default gravel.
        /// (ID) Permukaan run-off kerikil di luar tikungan. Kosong = kerikil bawaan.
        /// </summary>
        [Tooltip("Surface of the gravel run-off outside the corners. Empty = default gravel.\n(ID) Permukaan run-off kerikil di luar tikungan. Kosong = kerikil bawaan.")]
        public SurfaceProfile runoffSurface;
        /// <summary>
        /// Width of the run-off from the asphalt edge, metres. 0 = none.
        /// (ID) Lebar run-off dari pinggir aspal, meter. 0 = tidak ada.
        /// </summary>
        [Tooltip("Width of the run-off from the asphalt edge, metres. 0 = none.\n(ID) Lebar run-off dari pinggir aspal, meter. 0 = tidak ada.")]
        [Min(0)] public float runoffWidth = 10f;
        /// <summary>
        /// Place barriers, grandstands, pits, lights and trees when the track is rebuilt (needs the Kenney Racing Kit).
        /// (ID) Pasang pembatas, tribun, pit, lampu, dan pohon saat sirkuit dibuat ulang (perlu Kenney Racing Kit).
        /// </summary>
        [Tooltip("Place barriers, grandstands, pits, lights and trees when the track is rebuilt (needs the Kenney Racing Kit).\n(ID) Pasang pembatas, tribun, pit, lampu, dan pohon saat sirkuit dibuat ulang (perlu Kenney Racing Kit).")]
        public bool decorate = true;
        /// <summary>
        /// Seed for prop and tree placement.
        /// (ID) Seed untuk penempatan properti dan pohon.
        /// </summary>
        [Tooltip("Seed for prop and tree placement.\n(ID) Seed untuk penempatan properti dan pohon.")]
        public int decorationSeed = 3;

        /// <summary>
        /// Waypoints: position of each centre-line point, and the road's forward, right and up directions there.
        /// (ID) Waypoint: posisi tiap titik tengah jalan, serta arah depan, kanan, dan atas jalan di titik itu.
        /// </summary>
        Vector3[] waypoints, waypointForwards, waypointRights, waypointUps;
        /// <summary>
        /// Distance of each waypoint from the start line, m.
        /// (ID) Jarak tiap waypoint dari garis start, m.
        /// </summary>
        float[] waypointDistances;
        /// <summary>
        /// Length of one lap, m.
        /// (ID) Panjang satu lap, m.
        /// </summary>
        public float Length { get; private set; }
        /// <summary>
        /// Number of baked waypoints.
        /// (ID) Jumlah waypoint.
        /// </summary>
        public int WaypointCount => waypoints?.Length ?? 0;
        /// <summary>
        /// Half the road width, m.
        /// (ID) Separuh lebar jalan, m.
        /// </summary>
        public float HalfWidth => roadWidth * 0.5f;

        /// <summary>
        /// The spline of this track.
        /// (ID) Spline sirkuit ini.
        /// </summary>
        public SplineContainer Container => GetComponent<SplineContainer>();

        /// <summary>
        /// Unity: called once when the object is created.
        /// (ID) Unity: dipanggil sekali saat objek dibuat.
        /// </summary>
        void Awake() => Bake();

        /// <summary>
        /// Bakes the waypoints if that has not happened yet.
        /// (ID) Melakukan bake waypoint kalau belum.
        /// </summary>
        public void EnsureBaked()
        {
            if (waypoints == null || waypoints.Length < 2) Bake();
        }

        /// <summary>Resample the spline at equal waypointDistances. Call after editing the spline.
        /// (ID) Mengambil ulang waypoint spline pada jarak sama. Panggil setelah spline diubah.</summary>
        public void Bake()
        {
            var container = Container;
            if (container == null || container.Spline == null || container.Spline.Count < 2) return;

            // Dense pass in spline parameter t, then resample to equal arc length.
            // (ID) Langkah rapat dalam parameter spline t, lalu diambil ulang dengan panjang busur sama.
            int dense = Mathf.Max(256, Mathf.CeilToInt(container.CalculateLength() * 4f));
            var densePos = new Vector3[dense + 1];
            var denseDist = new float[dense + 1];
            for (int i = 0; i <= dense; i++)
            {
                densePos[i] = (Vector3)container.EvaluatePosition((float)i / dense);
                if (i > 0) denseDist[i] = denseDist[i - 1] + Vector3.Distance(densePos[i - 1], densePos[i]);
            }
            Length = denseDist[dense];

            int count = Mathf.Max(8, Mathf.RoundToInt(Length / waypointSpacing));
            waypoints = new Vector3[count];
            waypointForwards = new Vector3[count];
            waypointRights = new Vector3[count];
            waypointUps = new Vector3[count];
            waypointDistances = new float[count];

            int j = 0;
            for (int i = 0; i < count; i++)
            {
                float d = Length * i / count;
                while (j < dense - 1 && denseDist[j + 1] < d) j++;
                float seg = denseDist[j + 1] - denseDist[j];
                float f = seg > 1e-5f ? (d - denseDist[j]) / seg : 0f;
                float t = (j + f) / dense;

                waypoints[i] = Vector3.Lerp(densePos[j], densePos[j + 1], f);
                waypointDistances[i] = d;
                Vector3 fwd = ((Vector3)container.EvaluateTangent(t)).normalized;
                Vector3 up = ((Vector3)container.EvaluateUpVector(t)).normalized;
                if (up.sqrMagnitude < 0.5f) up = Vector3.up;
                Vector3 right = Vector3.Cross(up, fwd).normalized;
                waypointForwards[i] = fwd;
                waypointRights[i] = right;
                waypointUps[i] = Vector3.Cross(fwd, right).normalized;
            }
        }

        /// <summary>
        /// Position of waypoint i.
        /// (ID) Posisi waypoint i.
        /// </summary>
        public Vector3 WaypointPosition(int i) => waypoints[Wrap(i)];
        /// <summary>
        /// Forward direction at waypoint i.
        /// (ID) Arah depan di waypoint i.
        /// </summary>
        public Vector3 WaypointForward(int i) => waypointForwards[Wrap(i)];
        /// <summary>
        /// Right direction at waypoint i.
        /// (ID) Arah kanan di waypoint i.
        /// </summary>
        public Vector3 WaypointRight(int i) => waypointRights[Wrap(i)];
        /// <summary>
        /// Up direction at waypoint i.
        /// (ID) Arah atas di waypoint i.
        /// </summary>
        public Vector3 WaypointUp(int i) => waypointUps[Wrap(i)];
        /// <summary>
        /// Distance of waypoint i from the start line, m.
        /// (ID) Jarak waypoint i dari garis start, m.
        /// </summary>
        public float WaypointDistance(int i) => waypointDistances[Wrap(i)];
        /// <summary>
        /// Waypoint index wrapped round the lap.
        /// (ID) Indeks waypoint yang diputar ke awal lap.
        /// </summary>
        public int Wrap(int i) { int n = waypoints.Length; return ((i % n) + n) % n; }
        /// <summary>
        /// Distance wrapped into 0..Length.
        /// (ID) Jarak yang diputar ke 0..Length.
        /// </summary>
        public float WrapDistance(float d) => ((d % Length) + Length) % Length;
        /// <summary>
        /// Waypoint index at a distance.
        /// (ID) Indeks waypoint pada suatu jarak.
        /// </summary>
        public int WaypointIndexAt(float distance) => Wrap(Mathf.FloorToInt(WrapDistance(distance) / Length * waypoints.Length));

        /// <summary>
        /// Distance along the track of the point nearest to <paramref name="world"/>.
        /// Pass the previous index as <paramref name="hint"/> to search only nearby waypoints
        /// (so a shortcut across the infield is not mistaken for progress); -1 searches everything.
        /// (ID) Jarak di lintasan dari titik terdekat ke posisi world. Berikan indeks sebelumnya sebagai hint supaya hanya waypoint terdekat yang dicari (jalan pintas lewat tengah tidak dianggap maju); -1 mencari semuanya.</summary>
        public float Locate(Vector3 world, int hint, int window, out int index, out float lateral)
        {
            EnsureBaked();
            int n = waypoints.Length;
            int best = 0;
            float bestSqr = float.MaxValue;
            int from = hint < 0 ? 0 : hint - window;
            int to = hint < 0 ? n - 1 : hint + window;
            for (int k = from; k <= to; k++)
            {
                int i = Wrap(k);
                float s = (waypoints[i] - world).sqrMagnitude;
                if (s < bestSqr) { bestSqr = s; best = i; }
            }

            // Project on the segment ahead or behind, whichever contains the point.
            // (ID) Proyeksikan ke segmen depan atau belakang, mana yang memuat titik itu.
            Vector3 delta = world - waypoints[best];
            float along = Vector3.Dot(delta, waypointForwards[best]);
            int a = along >= 0f ? best : Wrap(best - 1);
            int b = Wrap(a + 1);
            Vector3 seg = waypoints[b] - waypoints[a];
            float segLen = seg.magnitude;
            float f = segLen > 1e-5f ? Mathf.Clamp01(Vector3.Dot(world - waypoints[a], seg) / (segLen * segLen)) : 0f;

            index = best;
            Vector3 onLine = waypoints[a] + seg * f;
            Vector3 right = Vector3.Slerp(waypointRights[a], waypointRights[b], f);
            lateral = Vector3.Dot(world - onLine, right);
            return WrapDistance(waypointDistances[a] + segLen * f);
        }

        /// <summary>World pose on the track at a distance, shifted sideways (positive = right).
        /// (ID) Pose dunia di lintasan pada suatu jarak, digeser ke samping (positif = kanan).</summary>
        public Pose PoseAt(float distance, float lateral = 0f)
        {
            EnsureBaked();
            float d = WrapDistance(distance);
            float exact = d / Length * waypoints.Length;
            int a = Wrap(Mathf.FloorToInt(exact));
            int b = Wrap(a + 1);
            float f = exact - Mathf.Floor(exact);
            Vector3 fwd = Vector3.Slerp(waypointForwards[a], waypointForwards[b], f);
            Vector3 right = Vector3.Slerp(waypointRights[a], waypointRights[b], f);
            Vector3 up = Vector3.Slerp(waypointUps[a], waypointUps[b], f);
            Vector3 pos = Vector3.Lerp(waypoints[a], waypoints[b], f) + right * lateral;
            return new Pose(pos, Quaternion.LookRotation(fwd, up));
        }

        /// <summary>Corner sharpness at a waypoint in degrees per metre (0 on a straight).
        /// (ID) Ketajaman tikungan di suatu waypoint, derajat per meter (0 di lurusan).</summary>
        public float CurvatureAt(int i, int span = 4)
        {
            float angle = Vector3.Angle(WaypointForward(i - span), WaypointForward(i + span));
            return angle / (2f * span * waypointSpacing);
        }

        /// <summary>Signed curvature: positive when the track bends right.
        /// (ID) Kelengkungan bertanda: positif kalau lintasan berbelok ke kanan.</summary>
        public float SignedCurvatureAt(int i, int span = 4)
        {
            Vector3 a = WaypointForward(i - span), b = WaypointForward(i + span);
            float sign = Mathf.Sign(Vector3.Dot(Vector3.Cross(a, b), WaypointUp(i)));
            return sign * CurvatureAt(i, span);
        }

        /// <summary>Starting slot <paramref name="slot"/> (0 = pole). Two staggered columns behind the line.
        /// (ID) Slot start (0 = pole). Dua kolom berselang di belakang garis.</summary>
        public Pose GridPose(int slot)
        {
            int row = slot / 2;
            bool rightColumn = slot % 2 == 1;
            float distance = -gridStartOffset - row * gridRowSpacing - (rightColumn ? gridRowSpacing * 0.5f : 0f);
            float lateral = (rightColumn ? 1f : -1f) * roadWidth * 0.22f;
            var pose = PoseAt(distance, lateral);
            pose.position += pose.up * 0.4f;
            return pose;
        }

        /// <summary>Distance of checkpoint k (1..count-1). Checkpoint 0 is the start line.
        /// (ID) Jarak checkpoint k (1..count-1). Checkpoint 0 adalah garis start.</summary>
        public float CheckpointDistance(int k) => Length * k / checkpointCount;

        /// <summary>
        /// Unity: draws helper lines in the Scene view when selected.
        /// (ID) Unity: menggambar garis bantu di Scene view saat dipilih.
        /// </summary>
        void OnDrawGizmosSelected()
        {
            if (waypoints == null) Bake();
            if (waypoints == null) return;
            Gizmos.color = Color.white;
            for (int i = 0; i < waypoints.Length; i += 4)
            {
                Gizmos.DrawLine(waypoints[i] - waypointRights[i] * HalfWidth, waypoints[i] + waypointRights[i] * HalfWidth);
            }
            Gizmos.color = Color.cyan;
            for (int k = 0; k < checkpointCount; k++)
            {
                var p = PoseAt(CheckpointDistance(k));
                Gizmos.DrawLine(p.position - p.right * HalfWidth, p.position + p.right * HalfWidth + p.up * 2f);
            }
            Gizmos.color = Color.yellow;
            for (int s = 0; s < 12; s++) Gizmos.DrawWireCube(GridPose(s).position, new Vector3(2f, 1f, 4f));
        }
    }
}
