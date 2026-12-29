using UnityEngine;

namespace RacingNpc
{
    /// <summary>Paints a car by its level, for viewing only. Painted parts of the car mesh have uv.x = 1; glass and tyres keep their colour.</summary>
    public static class CarColour
    {
        public static void Paint(Car car, float c, float easy)
        {
            Color colour = c <= 0f ? new Color(0.9f, 0.1f, 0.1f) : c < easy - 0.001f ? new Color(1f, 0.8f, 0.1f) : new Color(0.1f, 0.75f, 0.25f);
            foreach (var part in car.GetComponentsInChildren<MeshFilter>())
            {
                var source = part.sharedMesh;
                if (!source || !source.isReadable) continue;
                var colours = source.colors;
                var uv = source.uv;
                if (colours.Length == 0 || uv.Length != colours.Length) continue;
                float max = 0f;
                for (int i = 0; i < colours.Length; i++) if (uv[i].x > 0.5f) max = Mathf.Max(max, colours[i].maxColorComponent);
                if (max <= 0f) continue;
                for (int i = 0; i < colours.Length; i++)
                    if (uv[i].x > 0.5f) { float a = colours[i].a; colours[i] = colour.linear * (colours[i].maxColorComponent / max); colours[i].a = a; }
                part.mesh.colors = colours; // part.mesh is a copy of its own
            }
            car.displayColor = colour;
        }
    }
}
