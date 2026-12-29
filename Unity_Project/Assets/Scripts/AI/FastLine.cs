using UnityEngine;

namespace RacingNpc
{
    /// <summary>
    /// A fast racing line for one track: as straight as the road allows (outside, inside, outside).
    /// It is found by bending the line as little as possible between the road edges.
    /// Also gives the bend of the line itself, so a driver knows how fast each corner can be taken on it.
    /// (ID) Garis balap cepat untuk satu sirkuit: selurus mungkin di dalam jalan (luar, dalam, luar).
    /// (ID) Dicari dengan membuat garis sesedikit mungkin berbelok di antara kedua pinggir jalan.
    /// (ID) Juga memberi lengkungan garis itu sendiri, jadi sopir tahu secepat apa tiap tikungan bisa dilewati.
    /// </summary>
    public class FastLine
    {
        /// <summary>Sideways shift from the road centre at each waypoint, m. (ID) Geseran dari tengah jalan di tiap waypoint, m.</summary>
        readonly float[] offset;
        /// <summary>1 / radius of the line at each waypoint. (ID) 1 / jari-jari garis di tiap waypoint.</summary>
        readonly float[] bend;
        readonly Track track;

        public float OffsetAt(float distance) => offset[track.WaypointIndexAt(distance)];
        public float BendAt(int waypoint) => bend[track.Wrap(waypoint)];

        /// <param name="margin">Room kept to the road edge, m. (ID) Jarak yang disisakan ke pinggir jalan, m.</param>
        /// <param name="shortness">0 = straightest line; higher = shorter line, closer to the inside.
        /// (ID) 0 = garis paling lurus; makin besar makin pendek dan dekat sisi dalam.</param>
        public FastLine(Track track, float margin = 2.6f, float shortness = 0.00005f)
        {
            this.track = track;
            track.EnsureBaked();
            int n = track.WaypointCount;
            float limit = Mathf.Max(0f, track.HalfWidth - margin);

            // Coarse to fine: the long curves settle first, then the details.
            // (ID) Dari kasar ke halus: lengkungan panjang dulu, baru detailnya.
            float[] x = { 0f };
            x = Relax(x, 16f, 3000, limit, shortness, out _);
            x = Relax(x, 8f, 2000, limit, shortness, out _);
            x = Relax(x, 4f, 1000, limit, shortness, out Vector2[] p);

            int m = x.Length;
            var b = new float[m];
            for (int j = 0; j < m; j++) b[j] = Bend(p[(j + m - 2) % m], p[j], p[(j + 2) % m]);
            offset = new float[n];
            bend = new float[n];
            for (int i = 0; i < n; i++) { offset[i] = Sample(x, i / (float)n); bend[i] = Sample(b, i / (float)n); }
        }

        float[] Relax(float[] start, float step, int rounds, float limit, float shortness, out Vector2[] p)
        {
            int n = track.WaypointCount, m = Mathf.Max(8, Mathf.RoundToInt(track.Length / step));
            var x = new float[m];
            var centre = new Vector2[m];
            var right = new Vector2[m];
            p = new Vector2[m];
            for (int j = 0; j < m; j++)
            {
                int i = Mathf.RoundToInt(j * (n / (float)m));
                Vector3 c = track.WaypointPosition(i), r = track.WaypointRight(i);
                centre[j] = new Vector2(c.x, c.z);
                right[j] = new Vector2(r.x, r.z).normalized;
                x[j] = Mathf.Clamp(Sample(start, j / (float)m), -limit, limit);
                p[j] = centre[j] + right[j] * x[j];
            }
            float pull = shortness * step * step;
            for (int round = 0; round < rounds; round++)
                for (int j = 0; j < m; j++)
                {
                    Vector2 a = p[(j + m - 2) % m], b = p[(j + m - 1) % m], c = p[(j + 1) % m], d = p[(j + 2) % m];
                    // How much moving this point sideways would reduce the bending (and the length).
                    // (ID) Seberapa besar menggeser titik ini ke samping mengurangi belokan (dan panjang) garis.
                    Vector2 g = a - 4f * b + 6f * p[j] - 4f * c + d + pull * (2f * p[j] - b - c);
                    x[j] = Mathf.Clamp(x[j] - Vector2.Dot(g, right[j]) / (6f + 2f * pull), -limit, limit);
                    p[j] = centre[j] + right[j] * x[j];
                }
            return x;
        }

        /// <summary>Value at a share (0..1) of the lap. (ID) Nilai di bagian lap (0..1).</summary>
        static float Sample(float[] values, float share)
        {
            float f = share * values.Length;
            int i = (int)f;
            return Mathf.Lerp(values[i % values.Length], values[(i + 1) % values.Length], f - i);
        }

        /// <summary>1 / radius of the circle through three points. (ID) 1 / jari-jari lingkaran lewat tiga titik.</summary>
        static float Bend(Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 ab = b - a, ac = c - a, bc = c - b;
            float sides = ab.magnitude * ac.magnitude * bc.magnitude;
            return sides > 1e-4f ? 2f * Mathf.Abs(ab.x * ac.y - ab.y * ac.x) / sides : 0f;
        }
    }
}
