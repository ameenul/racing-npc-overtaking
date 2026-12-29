using UnityEngine;

namespace RacingNpc
{
    /// <summary>
    /// Third-person camera that trails one car. For split screen, use one per player and set
    /// <see cref="SetViewport"/> (left/right or top/bottom half).
    /// Built to stay steady: the pivot ignores the body's pitch/roll and suspension bounce,
    /// the heading is smoothed in its own variable (no feedback from the camera's rotation),
    /// and the distance stays fixed at any speed.
    /// (ID) Kamera orang ketiga yang mengikuti satu mobil. Untuk split screen, pakai satu per pemain dan atur SetViewport (kiri/kanan atau atas/bawah). Dibuat stabil: pivot mengabaikan pitch/roll bodi dan pantulan suspensi, arah dihaluskan di variabel sendiri (tanpa umpan balik dari rotasi kamera).</summary>
    [RequireComponent(typeof(Camera))]
    public class ChaseCamera : MonoBehaviour
    {
        /// <summary>
        /// Car the camera follows.
        /// (ID) Mobil yang diikuti kamera.
        /// </summary>
        public Car target;
        /// <summary>
        /// Camera settings.
        /// (ID) Setelan kamera.
        /// </summary>
        public ChaseCameraProfile profile;
        /// <summary>
        /// Added to the profile's field of view (split screen uses -15, as RC does in 2P).
        /// (ID) Ditambahkan ke field of view profil (split screen memakai -15, seperti RC di 2P).
        /// </summary>
        [Tooltip("Added to the profile's field of view (split screen uses -15, as RC does in 2P).\n(ID) Ditambahkan ke field of view profil (split screen memakai -15, seperti RC di 2P).")]
        public float fovOffset;

        /// <summary>
        /// The Camera on this object.
        /// (ID) Komponen Camera di objek ini.
        /// </summary>
        Camera cam;
        /// <summary>
        /// Has jumped to the car once (no smoothing on the first frame).
        /// (ID) Sudah langsung pindah ke mobil sekali (tanpa penghalusan di frame pertama).
        /// </summary>
        bool snapped;
        /// <summary>
        /// Smoothed heading of the camera, degrees.
        /// (ID) Arah kamera yang dihaluskan, derajat.
        /// </summary>
        float heading;
        /// <summary>
        /// Smoothed pivot height, m.
        /// (ID) Tinggi pivot yang dihaluskan, m.
        /// </summary>
        float pivotY;
        /// <summary>
        /// Jumped this frame: place without smoothing.
        /// (ID) Baru pindah di frame ini: taruh tanpa penghalusan.
        /// </summary>
        bool justSnapped;
        /// <summary>
        /// Current extra distance from speed, m.
        /// (ID) Jarak tambahan karena kecepatan saat ini, m.
        /// </summary>
        float zoom;

        /// <summary>
        /// The Camera on this object.
        /// (ID) Komponen Camera di objek ini.
        /// </summary>
        public Camera Camera => cam ? cam : cam = GetComponent<Camera>();

        /// <summary>
        /// Follows another car and jumps straight behind it.
        /// (ID) Mengikuti mobil lain dan langsung pindah ke belakangnya.
        /// </summary>
        public void SetTarget(Car car)
        {
            target = car;
            snapped = false;
        }

        /// <summary>Normalised screen rect, e.g. (0,0,0.5,1) for the left half.
        /// (ID) Rect layar ternormalisasi, misalnya (0,0,0.5,1) untuk separuh kiri.</summary>
        public void SetViewport(Rect rect) => Camera.rect = rect;

        /// <summary>Share of the gap to close this frame for a rate defined per 0.02 s step.
        /// (ID) Bagian jarak yang ditutup frame ini untuk laju yang didefinisikan per langkah 0,02 s.</summary>
        static float Step(float rate, float dt)
        {
            float perStep = Mathf.Clamp01(rate * 0.02f);
            return 1f - Mathf.Pow(1f - perStep, dt / 0.02f);
        }

        /// <summary>
        /// Unity: called every frame, after all Update calls.
        /// (ID) Unity: dipanggil tiap frame, setelah semua Update.
        /// </summary>
        /// <summary>Smoothed camera place relative to the pivot on the car.
        /// (ID) Posisi kamera (sudah dihaluskan) relatif terhadap pivot di mobil.</summary>
        Vector3 followOffset;

        void LateUpdate()
        {
            if (!target || !profile) return;
            var p = profile;
            Transform t = target.transform;
            float dt = Time.deltaTime;

            float noseYaw = t.eulerAngles.y;
            // When moving forward, lean the heading toward the direction of travel, so a drifting car shows its angle.
            // (ID) Saat maju, arah kamera dicondongkan ke arah gerak, supaya mobil yang drift terlihat menyerong.
            Vector3 v = target.Body ? target.Body.linearVelocity : Vector3.zero;
            v.y = 0f;
            if (p.travelHeading > 0f && target.ForwardSpeed > 5f && v.sqrMagnitude > 25f)
            {
                float travelYaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
                float blend = p.travelHeading * Mathf.Clamp01((target.ForwardSpeed - 5f) / 5f);
                noseYaw = Mathf.LerpAngle(noseYaw, travelYaw, blend);
            }
            float rawPivotY = t.position.y + p.pivot.y;
            if (!snapped)
            {
                heading = noseYaw;
                pivotY = rawPivotY;
                Camera.fieldOfView = p.fieldOfView.x + fovOffset;
                snapped = true;
                justSnapped = true;
                zoom = 0f;
            }
            else
            {
                heading = Mathf.LerpAngle(heading, noseYaw, Step(p.rotationFollow, dt));
                pivotY = Mathf.Lerp(pivotY, rawPivotY, Step(p.heightFollow, dt));
            }

            // Pivot on the car, level (no pitch/roll), height smoothed against suspension bounce.
            // (ID) Pivot di mobil, datar (tanpa pitch/roll), tinggi dihaluskan terhadap pantulan suspensi.
            Quaternion flat = Quaternion.Euler(0f, heading, 0f);
            Vector3 pivot = t.position + flat * new Vector3(p.pivot.x, 0f, p.pivot.z);
            pivot.y = pivotY;

            // Zoom with speed, as measured in RC: further back when fast, closer when reversing.
            // (ID) Zoom sesuai kecepatan, seperti diukur di RC: lebih jauh saat kencang, lebih dekat saat mundur.
            zoom = Mathf.Lerp(zoom, target.ForwardSpeed * p.zoomPerSpeed, 1f - Mathf.Exp(-p.zoomFollow * dt));

            Vector3 wanted = pivot - flat * Vector3.forward * (p.distance + zoom) + Vector3.up * p.height;
            // Smooth the camera's place relative to the car, not in the world: the car moving forward then adds no lag,
            // so the distance does not swing with the frame time (that looked like the camera shaking back and forth).
            // (ID) Haluskan posisi kamera relatif terhadap mobil, bukan di dunia: gerak maju mobil tidak menambah ketertinggalan,
            // (ID) jadi jaraknya tidak naik-turun mengikuti lama frame (yang terlihat seperti kamera bergetar maju-mundur).
            Vector3 wantedOffset = wanted - pivot;
            followOffset = justSnapped || p.positionFollow <= 0f ? wantedOffset : Vector3.Lerp(followOffset, wantedOffset, Step(p.positionFollow, dt));
            transform.position = pivot + followOffset;
            justSnapped = false;
            transform.rotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);

            float wantedFov = (target.Speed > p.fovMovingSpeed ? p.fieldOfView.y : p.fieldOfView.x) + fovOffset;
            Camera.fieldOfView = Mathf.MoveTowards(Camera.fieldOfView, wantedFov, p.fovChangeRate * dt);
        }
    }
}
