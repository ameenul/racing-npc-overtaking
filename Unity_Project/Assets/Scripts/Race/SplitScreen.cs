using System.Collections.Generic;
using UnityEngine;

namespace RacingNpc
{
    /// <summary>
    /// Gives each human player a camera and HUD on part of the screen.
    /// One player: full screen. Two: left/right halves (as in RC) or top/bottom, with the
    /// camera field of view lowered by <see cref="splitFovOffset"/> (RC uses -15 in 2P).
    /// (ID) Memberi tiap pemain manusia kamera dan HUD di sebagian layar. Satu pemain: layar penuh. Dua: kiri/kanan (seperti RC) atau atas/bawah, dengan field of view diturunkan sebesar splitFovOffset (RC memakai -15 di 2P).</summary>
    [DefaultExecutionOrder(-50)]
    public class SplitScreen : MonoBehaviour
    {
        /// <summary>
        /// How two views share the screen.
        /// (ID) Cara dua tampilan berbagi layar.
        /// </summary>
        public enum Layout { SideBySide, TopBottom }

        /// <summary>
        /// One human player: car, camera and HUD.
        /// (ID) Satu pemain manusia: mobil, kamera, dan HUD.
        /// </summary>
        [System.Serializable]
        public class Player
        {
            public Car car;
            public ChaseCamera camera;
            public RaceHud hud;
        }

        /// <summary>
        /// Human players, in screen order.
        /// (ID) Pemain manusia, sesuai urutan layar.
        /// </summary>
        public List<Player> players = new List<Player>();
        /// <summary>
        /// Side by side or top and bottom.
        /// (ID) Kiri-kanan atau atas-bawah.
        /// </summary>
        public Layout layout = Layout.SideBySide;
        /// <summary>
        /// Added to each camera's field of view in side-by-side split (RC uses -15).
        /// (ID) Ditambahkan ke field of view tiap kamera di split kiri-kanan (RC memakai -15).
        /// </summary>
        [Tooltip("Added to each camera's field of view in side-by-side split (RC uses -15).\n(ID) Ditambahkan ke field of view tiap kamera di split kiri-kanan (RC memakai -15).")]
        public float splitFovOffset = -15f;
        /// <summary>
        /// Added to the field of view in top/bottom split: each view is very wide, so a lower FOV keeps the sideways view like full screen.
        /// (ID) Ditambahkan ke field of view di split atas-bawah: tiap tampilan sangat lebar, jadi FOV lebih rendah menjaga pandangan samping seperti layar penuh.
        /// </summary>
        [Tooltip("Added to the field of view in top/bottom split: each view is very wide, so a lower FOV keeps the sideways view like full screen.\n(ID) Ditambahkan ke field of view di split atas-bawah: tiap tampilan sangat lebar, jadi FOV lebih rendah menjaga pandangan samping seperti layar penuh.")]
        public float topBottomFovOffset = -30f;
        /// <summary>
        /// HUD size in top/bottom split (each view is half as tall).
        /// (ID) Ukuran HUD di split atas-bawah (tiap tampilan setinggi separuh layar).
        /// </summary>
        [Tooltip("HUD size in top/bottom split (each view is half as tall).\n(ID) Ukuran HUD di split atas-bawah (tiap tampilan setinggi separuh layar).")]
        [Range(0.4f, 1f)] public float topBottomHudScale = 0.65f;
        /// <summary>
        /// Key that switches between side-by-side and top/bottom while playing. None = off.
        /// (ID) Tombol untuk berganti antara kiri-kanan dan atas-bawah saat bermain. None = mati.
        /// </summary>
        [Tooltip("Key that switches between side-by-side and top/bottom while playing. None = off.\n(ID) Tombol untuk berganti antara kiri-kanan dan atas-bawah saat bermain. None = mati.")]
        public UnityEngine.InputSystem.Key toggleKey = UnityEngine.InputSystem.Key.F1;
        /// <summary>
        /// Gap between the views, as a share of the screen.
        /// (ID) Celah antar tampilan, sebagai bagian dari layar.
        /// </summary>
        [Tooltip("Gap between the views, as a share of the screen.\n(ID) Celah antar tampilan, sebagai bagian dari layar.")]
        [Range(0f, 0.02f)] public float divider = 0.002f;

        /// <summary>
        /// Unity: called once before the first frame.
        /// (ID) Unity: dipanggil sekali sebelum frame pertama.
        /// </summary>
        void Start() => Apply();

        /// <summary>
        /// Unity: called every frame.
        /// (ID) Unity: dipanggil tiap frame.
        /// </summary>
        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (toggleKey == UnityEngine.InputSystem.Key.None || kb == null || !kb[toggleKey].wasPressedThisFrame) return;
            layout = layout == Layout.SideBySide ? Layout.TopBottom : Layout.SideBySide;
            Apply();
        }

        /// <summary>
        /// Unity: called when a value changes in the Inspector.
        /// (ID) Unity: dipanggil saat nilai diubah di Inspector.
        /// </summary>
        void OnValidate()
        {
            if (Application.isPlaying) Apply();
        }

        /// <summary>
        /// Sets the camera rects and HUD sizes.
        /// (ID) Mengatur area layar kamera dan ukuran HUD.
        /// </summary>
        public void Apply()
        {
            int n = 0;
            foreach (var p in players) if (p != null && p.camera) n++;
            int i = 0;
            bool listenerSet = false;
            foreach (var p in players)
            {
                if (p == null || !p.camera) continue;
                if (p.car) p.camera.SetTarget(p.car);
                p.camera.SetViewport(Rect(i, n));
                bool topBottom = n == 2 && layout == Layout.TopBottom;
                p.camera.fovOffset = n <= 1 ? 0f : topBottom ? topBottomFovOffset : splitFovOffset;

                var listener = p.camera.GetComponent<AudioListener>();
                if (listener) { listener.enabled = !listenerSet; listenerSet = true; }

                if (p.hud)
                {
                    p.hud.car = p.car;
                    p.hud.view = p.camera.Camera;
                    p.hud.playerLabel = n > 1 ? "P" + (i + 1) : "";
                    p.hud.scale = topBottom || n > 2 ? topBottomHudScale : 1f;
                }
                i++;
            }
        }

        /// <summary>
        /// Screen area of player index out of count.
        /// (ID) Area layar pemain ke-index dari sejumlah count.
        /// </summary>
        Rect Rect(int index, int count)
        {
            if (count <= 1) return new Rect(0f, 0f, 1f, 1f);
            float g = divider * 0.5f;
            if (count == 2)
            {
                return layout == Layout.SideBySide
                    ? new Rect(index * 0.5f + (index == 0 ? 0f : g), 0f, 0.5f - g, 1f)
                    : new Rect(0f, index == 0 ? 0.5f + g : 0f, 1f, 0.5f - g);
            }
            // Three or four players: 2 x 2 grid, top row first.
            // (ID) Tiga atau empat pemain: grid 2 x 2, baris atas dulu.
            int col = index % 2, row = index / 2;
            return new Rect(col * 0.5f + (col == 0 ? 0f : g), row == 0 ? 0.5f + g : 0f, 0.5f - g, 0.5f - g);
        }
    }
}
