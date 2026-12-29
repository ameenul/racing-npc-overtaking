using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RacingNpc.Scenery
{
    /// <summary>
    /// Menggambar ribuan pohon dengan GPU instancing, tanpa GameObject per pohon.
    /// Dunia dibagi menjadi petak. Petak di luar pandangan kamera dilewati. Pohon dekat memakai model
    /// lengkap, pohon sedang memakai model sederhana, dan pohon jauh memakai kartu datar (billboard).
    /// </summary>
    [ExecuteAlways]
    public class Hutan : MonoBehaviour
    {
        [System.Serializable]
        public class Tampilan
        {
            public string nama;
            public Mesh dekat;
            public Mesh sedang;
            [Tooltip("Kosong = tidak digambar di kejauhan (untuk semak).")]
            public Mesh jauh;
            public Material material;
            public Material materialJauh;
        }

        public DataHutan data;
        [Tooltip("Urutannya sama dengan jenis di DataHutan.")]
        public Tampilan[] tampilan;

        [Header("Jarak LOD (meter)")]
        [Min(5)] public float jarakDekat = 45f;
        [Min(10)] public float jarakSedang = 110f;
        [Min(20)] public float jarakMaks = 700f;
        [Tooltip("Pohon dekat membuat bayangan. Matikan untuk HP yang lemah.")]
        public bool bayangan = true;
        [Tooltip("1 = semua pohon. Turunkan untuk HP yang lemah.")]
        [Range(0.1f, 1f)] public float kepadatan = 1f;

        const float UkuranPetak = 40f;
        const int IsiMaks = 500;

        class Petak
        {
            public Bounds batas;
            public Matrix4x4[] matriks;
        }

        Petak[][] petak;                 // [jenis][petak]
        readonly Matrix4x4[][] wadah = new Matrix4x4[3][];
        readonly int[] isi = new int[3];
        readonly Plane[] bidang = new Plane[6];

        void OnEnable()
        {
            Susun();
            RenderPipelineManager.beginCameraRendering += Gambar;
        }

        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Gambar;

        void OnValidate() { if (isActiveAndEnabled) Susun(); }

        /// <summary>Membagi tanaman ke petak. Panggil lagi setelah data atau kepadatan berubah.</summary>
        public void Susun()
        {
            petak = null;
            if (!data || data.jenis == null || tampilan == null) return;
            for (int i = 0; i < 3; i++) wadah[i] ??= new Matrix4x4[IsiMaks];
            int n = Mathf.Min(data.jenis.Length, tampilan.Length);
            var hasil = new Petak[n][];
            for (int j = 0; j < n; j++)
            {
                var kelompok = new Dictionary<Vector2Int, List<Matrix4x4>>();
                var tanaman = data.jenis[j].tanaman;
                for (int k = 0; k < tanaman.Length; k++)
                {
                    if (Mathf.Repeat(k * 0.618034f, 1f) > kepadatan) continue;
                    Vector4 t = tanaman[k];
                    var kunci = new Vector2Int(Mathf.FloorToInt(t.x / UkuranPetak), Mathf.FloorToInt(t.z / UkuranPetak));
                    if (!kelompok.TryGetValue(kunci, out var daftar)) kelompok[kunci] = daftar = new List<Matrix4x4>();
                    float putar = Mathf.Repeat(t.x * 37.1f + t.z * 71.7f, 360f);
                    daftar.Add(Matrix4x4.TRS(t, Quaternion.Euler(0f, putar, 0f), Vector3.one * t.w));
                }
                var m = tampilan[j].dekat;
                float tinggi = m ? m.bounds.max.y : 10f, lebar = m ? Mathf.Max(m.bounds.extents.x, m.bounds.extents.z) : 4f;
                var isiPetak = new List<Petak>(kelompok.Count);
                foreach (var daftar in kelompok.Values)
                {
                    var p = new Petak { matriks = daftar.ToArray() };
                    bool awal = true;
                    foreach (var mat in p.matriks)
                    {
                        Vector3 pos = mat.GetColumn(3);
                        float s = mat.lossyScale.y;
                        var b = new Bounds(pos + Vector3.up * tinggi * s * 0.5f, new Vector3(lebar * 2f, tinggi, lebar * 2f) * s);
                        if (awal) { p.batas = b; awal = false; } else p.batas.Encapsulate(b);
                    }
                    isiPetak.Add(p);
                }
                hasil[j] = isiPetak.ToArray();
            }
            petak = hasil;
        }

        void Gambar(ScriptableRenderContext konteks, Camera kamera)
        {
            if (petak == null || (kamera.cameraType != CameraType.Game && kamera.cameraType != CameraType.SceneView)) return;
            GeometryUtility.CalculateFrustumPlanes(kamera, bidang);
            Vector3 mata = kamera.transform.position;
            float dekat2 = jarakDekat * jarakDekat, sedang2 = jarakSedang * jarakSedang, maks2 = jarakMaks * jarakMaks;

            for (int j = 0; j < petak.Length; j++)
            {
                var t = tampilan[j];
                isi[0] = isi[1] = isi[2] = 0;
                foreach (var p in petak[j])
                {
                    float d2 = p.batas.SqrDistance(mata);
                    if (d2 > maks2 || (d2 > sedang2 && !t.jauh)) continue;
                    if (!GeometryUtility.TestPlanesAABB(bidang, p.batas)) continue;
                    if (d2 > sedang2) { TambahSemua(kamera, t, p.matriks); continue; }
                    foreach (var m in p.matriks)
                    {
                        float dx = m.m03 - mata.x, dz = m.m23 - mata.z, d = dx * dx + dz * dz;
                        int tingkat = d < dekat2 ? 0 : d < sedang2 ? 1 : 2;
                        if (isi[tingkat] == IsiMaks) Kirim(kamera, t, tingkat);
                        wadah[tingkat][isi[tingkat]++] = m;
                    }
                }
                for (int k = 0; k < 3; k++) Kirim(kamera, t, k);
            }
        }

        void TambahSemua(Camera kamera, Tampilan t, Matrix4x4[] matriks)
        {
            int dari = 0;
            while (dari < matriks.Length)
            {
                int muat = Mathf.Min(matriks.Length - dari, IsiMaks - isi[2]);
                System.Array.Copy(matriks, dari, wadah[2], isi[2], muat);
                isi[2] += muat;
                dari += muat;
                if (isi[2] == IsiMaks) Kirim(kamera, t, 2);
            }
        }

        void Kirim(Camera kamera, Tampilan t, int tingkat)
        {
            int jumlah = isi[tingkat];
            isi[tingkat] = 0;
            var mesh = tingkat == 0 ? t.dekat : tingkat == 1 ? t.sedang : t.jauh;
            var mat = tingkat == 2 ? t.materialJauh : t.material;
            if (jumlah == 0 || !mesh || !mat) return;
            var rp = new RenderParams(mat)
            {
                camera = kamera,
                layer = gameObject.layer,
                shadowCastingMode = bayangan && tingkat == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off,
                receiveShadows = true,
                worldBounds = new Bounds(kamera.transform.position, Vector3.one * jarakMaks * 2f)
            };
            Graphics.RenderMeshInstanced(rp, mesh, 0, wadah[tingkat], jumlah);
        }
    }
}
