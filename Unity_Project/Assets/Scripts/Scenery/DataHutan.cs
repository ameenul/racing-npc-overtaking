using UnityEngine;

namespace RacingNpc.Scenery
{
    /// <summary>Posisi semua pohon dan semak. Dibuat otomatis oleh PembuatSceneToon, jangan diubah manual.</summary>
    public class DataHutan : ScriptableObject
    {
        [System.Serializable]
        public class Jenis
        {
            public string nama;
            /// <summary>Satu tanaman per isi: xyz = posisi, w = skala. Putaran dihitung dari posisi.</summary>
            public Vector4[] tanaman;
        }

        public Jenis[] jenis;
    }
}
