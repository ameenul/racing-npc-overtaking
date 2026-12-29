using UnityEngine;

namespace RacingNpc
{
    /// <summary>
    /// Shared tyre-mark mesh for the whole scene. Cars add short segments through <see cref="AddSegment"/>;
    /// the oldest marks are reused once <see cref="maxSegments"/> is reached.
    /// Created automatically by the first <see cref="CarSkidMarks"/> if the scene has none.
    /// (ID) Mesh bekas ban bersama untuk seluruh scene. Mobil menambah segmen pendek lewat AddSegment; bekas tertua dipakai ulang setelah maxSegments tercapai. Dibuat otomatis oleh CarSkidMarks pertama kalau scene belum punya.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SkidMarks : MonoBehaviour
    {
        [Min(64)] public int maxSegments = 3000;
        /// <summary>
        /// Mark width, metres.
        /// (ID) Lebar bekas, meter.
        /// </summary>
        [Tooltip("Mark width, metres.\n(ID) Lebar bekas, meter.")]
        public float width = 0.15f;
        /// <summary>
        /// Height above the ground, metres (avoids flicker).
        /// (ID) Tinggi di atas tanah, meter (mencegah kedip).
        /// </summary>
        [Tooltip("Height above the ground, metres (avoids flicker).\n(ID) Tinggi di atas tanah, meter (mencegah kedip).")]
        public float lift = 0.045f;
        /// <summary>
        /// Colour and strongest opacity; a streak pattern across the mark makes it lighter on average.
        /// (ID) Warna dan opasitas terkuat; pola goresan melintang membuat rata-ratanya lebih terang.
        /// </summary>
        [Tooltip("Colour and strongest opacity; a streak pattern across the mark makes it lighter on average.\n(ID) Warna dan opasitas terkuat; pola goresan melintang membuat rata-ratanya lebih terang.")]
        public Color color = new Color(0f, 0f, 0f, 0.25f);
        /// <summary>
        /// Seconds a mark stays visible. 0 = forever.
        /// (ID) Detik bekas tetap terlihat. 0 = selamanya.
        /// </summary>
        [Tooltip("Seconds a mark stays visible. 0 = forever.\n(ID) Detik bekas tetap terlihat. 0 = selamanya.")]
        [Min(0)] public float lifetime = 3f;
        /// <summary>
        /// Seconds of fading at the end of the lifetime.
        /// (ID) Detik memudar di akhir masa tampil.
        /// </summary>
        [Tooltip("Seconds of fading at the end of the lifetime.\n(ID) Detik memudar di akhir masa tampil.")]
        [Min(0)] public float fadeTime = 0.5f;

        /// <summary>
        /// The shared instance.
        /// (ID) Instance yang dipakai bersama.
        /// </summary>
        static SkidMarks instance;
        /// <summary>
        /// The scene's tyre-mark mesh (created when missing).
        /// (ID) Mesh bekas ban di scene (dibuat kalau belum ada).
        /// </summary>
        public static SkidMarks Instance
        {
            get
            {
                if (!instance)
                {
                    instance = FindFirstObjectByType<SkidMarks>();
                    if (!instance) instance = new GameObject("SkidMarks").AddComponent<SkidMarks>();
                }
                return instance;
            }
        }

        /// <summary>
        /// Mesh of all marks.
        /// (ID) Mesh semua bekas.
        /// </summary>
        Mesh mesh;
        /// <summary>
        /// Vertex positions.
        /// (ID) Posisi vertex.
        /// </summary>
        Vector3[] verts;
        /// <summary>
        /// Vertex colours.
        /// (ID) Warna vertex.
        /// </summary>
        Color[] colors;
        /// <summary>
        /// Vertex UVs.
        /// (ID) UV vertex.
        /// </summary>
        Vector2[] uvs;
        /// <summary>
        /// Time each segment was made, and its opacity.
        /// (ID) Waktu tiap segmen dibuat, dan opasitasnya.
        /// </summary>
        float[] born, alpha;
        /// <summary>
        /// Next segment slot to fill.
        /// (ID) Slot segmen berikutnya yang diisi.
        /// </summary>
        int next;
        /// <summary>
        /// Mesh needs uploading.
        /// (ID) Mesh perlu diperbarui.
        /// </summary>
        bool dirty;

        /// <summary>
        /// Unity: called once when the object is created.
        /// (ID) Unity: dipanggil sekali saat objek dibuat.
        /// </summary>
        void Awake()
        {
            instance = this;
            verts = new Vector3[maxSegments * 4];
            colors = new Color[maxSegments * 4];
            uvs = new Vector2[maxSegments * 4];
            born = new float[maxSegments];
            alpha = new float[maxSegments];
            var tris = new int[maxSegments * 6];
            for (int i = 0; i < maxSegments; i++)
            {
                int v = i * 4, t = i * 6;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
                tris[t + 3] = v + 1; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
                uvs[v] = new Vector2(0, 0); uvs[v + 1] = new Vector2(1, 0);
                uvs[v + 2] = new Vector2(0, 1); uvs[v + 3] = new Vector2(1, 1);
            }
            mesh = new Mesh { name = "SkidMarks", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
            GetComponent<MeshFilter>().sharedMesh = mesh;

            var mr = GetComponent<MeshRenderer>();
            if (!mr.sharedMaterial)
            {
                // Vertex-coloured, transparent, unlit.
                // (ID) Berwarna vertex, transparan, tanpa cahaya.
                var shader = Shader.Find("Sprites/Default");
                mr.sharedMaterial = new Material(shader) { name = "SkidMarks (runtime)", mainTexture = StreakTexture() };
            }
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        /// <summary>Adds a segment from a to b (ground points) with the given ground normal and strength 0..1.
        /// (ID) Menambah segmen dari a ke b (titik tanah) dengan normal tanah dan kekuatan 0..1.</summary>
        public void AddSegment(Vector3 a, Vector3 b, Vector3 normal, float strength) => AddSegment(a, b, normal, strength, color, width);

        /// <summary>Same, with its own colour and width (tracks in grass and sand).
        /// (ID) Sama, dengan warna dan lebar sendiri (jejak di rumput dan pasir).</summary>
        public void AddSegment(Vector3 a, Vector3 b, Vector3 normal, float strength, Color color, float width)
        {
            Vector3 along = b - a;
            if (along.sqrMagnitude < 1e-4f) return;
            Vector3 side = Vector3.Cross(normal, along).normalized * (width * 0.5f);
            Vector3 up = normal * lift;
            int v = next * 4;
            verts[v] = a - side + up;
            verts[v + 1] = a + side + up;
            verts[v + 2] = b - side + up;
            verts[v + 3] = b + side + up;
            alpha[next] = color.a * Mathf.Clamp01(strength);
            born[next] = Time.time;
            var c = color;
            c.a = alpha[next];
            colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = c;
            next = (next + 1) % maxSegments;
            dirty = true;
        }

        /// <summary>
        /// Unity: called every frame, after all Update calls.
        /// (ID) Unity: dipanggil tiap frame, setelah semua Update.
        /// </summary>
        void LateUpdate()
        {
            if (lifetime > 0f)
            {
                float now = Time.time;
                for (int i = 0; i < maxSegments; i++)
                {
                    if (alpha[i] <= 0f) continue;
                    float left = lifetime - (now - born[i]);
                    float a = left <= 0f ? 0f : alpha[i] * Mathf.Clamp01(fadeTime > 0f ? left / fadeTime : 1f);
                    if (left <= 0f) alpha[i] = 0f;
                    int v = i * 4;
                    if (colors[v].a == a) continue;
                    colors[v].a = colors[v + 1].a = colors[v + 2].a = colors[v + 3].a = a;
                    dirty = true;
                }
            }
            if (!dirty) return;
            mesh.vertices = verts;
            mesh.colors = colors;
            dirty = false;
        }

        /// <summary>White texture whose alpha forms thin streaks across the mark (tread pattern).
        /// (ID) Tekstur putih yang alpha-nya membentuk goresan tipis melintang (pola tapak ban).</summary>
        public static Texture2D StreakTexture()
        {
            const int size = 32;
            var tex = new Texture2D(size, 4, TextureFormat.RGBA32, false) { name = "SkidStreaks", wrapMode = TextureWrapMode.Clamp };
            var rng = new System.Random(3);
            for (int x = 0; x < size; x++)
            {
                float a = 0.45f + (float)rng.NextDouble() * 0.15f;
                if (x % 7 == 3 || x % 11 == 5) a = 1f;          // darker streaks / (ID) goresan lebih gelap
                float edge = Mathf.Min(x, size - 1 - x) / 4f;     // soft edges / (ID) tepi lembut
                a *= Mathf.Clamp01(edge);
                for (int y = 0; y < 4; y++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return tex;
        }
    }
}
