using System.Collections.Generic;
using UnityEngine;

namespace RacingNpc
{
    /// <summary>Top-down picture of a track's road for minimaps (north up), built once per track and shared.
    /// (ID) Gambar jalan sirkuit dari atas untuk minimap (utara di atas), dibuat sekali per sirkuit dan dipakai bersama.</summary>
    public static class TrackMapTexture
    {
        /// <summary>
        /// Minimap picture and its placement in the world.
        /// (ID) Gambar minimap dan letaknya di dunia.
        /// </summary>
        public class Map
        {
            public Texture2D texture;
            /// <summary>
            /// world x,z of the texture's lower-left corner
            /// (ID) x,z dunia sudut kiri bawah tekstur
            /// </summary>
            public Vector2 min;
            /// <summary>
            /// world metres covered by the texture side
            /// (ID) meter dunia yang ditutup sisi tekstur
            /// </summary>
            public float size;
            /// <summary>World position to 0..1 texture coordinates.
            /// (ID) Posisi dunia ke koordinat tekstur 0..1.</summary>
            public Vector2 ToUV(Vector3 world) => new Vector2((world.x - min.x) / size, (world.z - min.y) / size);
        }

        /// <summary>
        /// Minimap per track, made once.
        /// (ID) Minimap per sirkuit, dibuat sekali.
        /// </summary>
        static readonly Dictionary<Track, Map> cache = new Dictionary<Track, Map>();

        /// <summary>
        /// Minimap of a track (made on first use).
        /// (ID) Minimap sebuah sirkuit (dibuat saat pertama dipakai).
        /// </summary>
        public static Map Get(Track track, int resolution = 256)
        {
            if (cache.TryGetValue(track, out var m) && m.texture) return m;
            track.Bake();
            Vector2 lo = new Vector2(float.MaxValue, float.MaxValue), hi = -lo;
            for (int i = 0; i < track.WaypointCount; i++)
            {
                var p = track.WaypointPosition(i);
                lo = Vector2.Min(lo, new Vector2(p.x, p.z));
                hi = Vector2.Max(hi, new Vector2(p.x, p.z));
            }
            float size = Mathf.Max(hi.x - lo.x, hi.y - lo.y) * 1.12f + track.roadWidth * 2f;
            Vector2 centre = (lo + hi) * 0.5f;
            m = new Map { min = centre - Vector2.one * size * 0.5f, size = size };

            var px = new Color32[resolution * resolution];
            float perPx = size / resolution;
            float road = Mathf.Max(2.5f, track.HalfWidth / perPx);
            Stamp(px, resolution, track, m, road + 2.5f, new Color32(20, 20, 24, 220));   // dark outline / (ID) garis tepi gelap
            Stamp(px, resolution, track, m, road, new Color32(235, 235, 235, 255));      // road / (ID) jalan
            // Start/finish tick.
            // (ID) Tanda start/finish.
            var s = track.PoseAt(0f);
            for (float l = -track.HalfWidth * 1.8f; l <= track.HalfWidth * 1.8f; l += perPx * 0.5f)
                Dot(px, resolution, m.ToUV(s.position + s.rotation * Vector3.right * l) * resolution, 1.2f, new Color32(255, 70, 50, 255));

            var tex = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "TrackMap " + track.name };
            tex.SetPixels32(px);
            tex.Apply();
            m.texture = tex;
            cache[track] = m;
            return m;
        }

        /// <summary>
        /// Draws the road along the whole track with a given radius and colour.
        /// (ID) Menggambar jalan di sepanjang sirkuit dengan jari-jari dan warna tertentu.
        /// </summary>
        static void Stamp(Color32[] px, int res, Track track, Map m, float radius, Color32 c)
        {
            float step = Mathf.Max(0.5f, m.size / res * 0.7f);
            for (float d = 0f; d < track.Length; d += step)
                Dot(px, res, m.ToUV(track.PoseAt(d).position) * res, radius, c);
        }

        /// <summary>
        /// Draws one filled circle.
        /// (ID) Menggambar satu lingkaran penuh.
        /// </summary>
        static void Dot(Color32[] px, int res, Vector2 c, float r, Color32 col)
        {
            int x0 = Mathf.Max(0, (int)(c.x - r)), x1 = Mathf.Min(res - 1, (int)(c.x + r) + 1);
            int y0 = Mathf.Max(0, (int)(c.y - r)), y1 = Mathf.Min(res - 1, (int)(c.y + r) + 1);
            float r2 = r * r;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - c.x, dy = y + 0.5f - c.y;
                    if (dx * dx + dy * dy <= r2) px[y * res + x] = col;
                }
        }
    }
}
