using UnityEngine;
using UnityEngine.UI;

namespace RacingNpc
{
    /// <summary>
    /// Race HUD for one player, drawn over that player's part of the screen (follows the camera's viewport):
    /// position, lap, race and lap times, best lap, speed, countdown, wrong-way warning and finish result.
    /// Builds its own uGUI canvas at runtime, so the same HUD serves 1 or 2 players with no setup.
    /// Sizes are in units of a 1080-pixel-high screen.
    /// (ID) HUD balapan untuk satu pemain, digambar di bagian layar pemain itu (mengikuti viewport kamera): posisi, lap, waktu balapan dan lap, lap terbaik, kecepatan, hitung mundur, peringatan salah arah, dan hasil finis. Membuat kanvas uGUI sendiri saat berjalan, jadi HUD yang sama bisa untuk 1 atau 2 pemain tanpa setup. Ukuran dalam satuan layar setinggi 1080 piksel.</summary>
    public class RaceHud : MonoBehaviour
    {
        /// <summary>
        /// Car shown on this HUD.
        /// (ID) Mobil yang ditampilkan HUD ini.
        /// </summary>
        public Car car;
        /// <summary>
        /// Camera whose viewport the HUD covers. Empty = full screen.
        /// (ID) Kamera yang viewport-nya ditutup HUD. Kosong = layar penuh.
        /// </summary>
        [Tooltip("Camera whose viewport the HUD covers. Empty = full screen.\n(ID) Kamera yang viewport-nya ditutup HUD. Kosong = layar penuh.")]
        public Camera view;
        /// <summary>
        /// Shown at the top (e.g. P1). Set by SplitScreen.
        /// (ID) Ditampilkan di atas (misalnya P1). Diisi SplitScreen.
        /// </summary>
        [Tooltip("Shown at the top (e.g. P1). Set by SplitScreen.\n(ID) Ditampilkan di atas (misalnya P1). Diisi SplitScreen.")]
        public string playerLabel = "";
        /// <summary>
        /// Colour of the main text.
        /// (ID) Warna teks utama.
        /// </summary>
        public Color mainColor = Color.white;
        /// <summary>
        /// Colour of highlights (best lap, player tag).
        /// (ID) Warna sorotan (lap terbaik, label pemain).
        /// </summary>
        public Color accentColor = new Color(1f, 0.82f, 0.2f);
        /// <summary>
        /// Colour of warnings.
        /// (ID) Warna peringatan.
        /// </summary>
        public Color warningColor = new Color(1f, 0.3f, 0.25f);
        /// <summary>
        /// Seconds driving against the track before the wrong-way warning shows.
        /// (ID) Detik melaju melawan arah sebelum peringatan salah arah muncul.
        /// </summary>
        [Tooltip("Seconds driving against the track before the wrong-way warning shows.\n(ID) Detik melaju melawan arah sebelum peringatan salah arah muncul.")]
        public float wrongWayDelay = 1f;
        /// <summary>
        /// Draw order of the HUD canvas.
        /// (ID) Urutan gambar kanvas HUD.
        /// </summary>
        public int sortingOrder = 10;
        /// <summary>
        /// Size of everything on the HUD (SplitScreen lowers it for top/bottom).
        /// (ID) Ukuran semua isi HUD (SplitScreen menurunkannya untuk atas-bawah).
        /// </summary>
        [Tooltip("Size of everything on the HUD (SplitScreen lowers it for top/bottom).\n(ID) Ukuran semua isi HUD (SplitScreen menurunkannya untuk atas-bawah).")]
        [Range(0.3f, 1.5f)] public float scale = 1f;
        [Header("Minimap")]
        public bool showMinimap = true;
        /// <summary>
        /// Side of the minimap, in 1080p units.
        /// (ID) Sisi minimap, dalam satuan 1080p.
        /// </summary>
        [Tooltip("Side of the minimap, in 1080p units.\n(ID) Sisi minimap, dalam satuan 1080p.")]
        public float minimapSize = 300f;

        /// <summary>
        /// Panel over the view and its scaled content.
        /// (ID) Panel di atas tampilan dan isinya yang berskala.
        /// </summary>
        RectTransform panel, content;
        /// <summary>
        /// Text fields on the HUD.
        /// (ID) Kolom teks di HUD.
        /// </summary>
        Text posBig, posSmall, lapText, raceTime, lapTime, bestTime, speedBig, speedUnit, label, center, sub;
        /// <summary>
        /// Race progress of the car.
        /// (ID) Progres balapan mobil.
        /// </summary>
        RaceProgress race;
        /// <summary>
        /// Seconds driving the wrong way.
        /// (ID) Lama melaju salah arah, detik.
        /// </summary>
        float wrongWayTime;
        /// <summary>
        /// Font of the HUD.
        /// (ID) Font HUD.
        /// </summary>
        Font font;
        /// <summary>
        /// Minimap area.
        /// (ID) Area minimap.
        /// </summary>
        RectTransform mapRect;
        /// <summary>
        /// One dot per car on the minimap.
        /// (ID) Satu titik per mobil di minimap.
        /// </summary>
        readonly System.Collections.Generic.List<(Car car, RectTransform dot)> mapDots = new System.Collections.Generic.List<(Car, RectTransform)>();
        /// <summary>
        /// Minimap picture of the track.
        /// (ID) Gambar minimap sirkuit.
        /// </summary>
        TrackMapTexture.Map map;

        /// <summary>
        /// Unity: called once before the first frame.
        /// (ID) Unity: dipanggil sekali sebelum frame pertama.
        /// </summary>
        void Start() => Build();

        /// <summary>
        /// Builds the canvas and all texts.
        /// (ID) Membuat kanvas dan semua teks.
        /// </summary>
        void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasGo = new GameObject("HUD " + (car ? car.name : name), typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            panel = new GameObject("Panel", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(canvasGo.transform, false);
            panel.offsetMin = panel.offsetMax = Vector2.zero;
            // Everything sits in a scaled child that always fills the panel.
            // (ID) Semua isi ada di child berskala yang selalu memenuhi panel.
            content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(panel, false);
            content.anchorMin = content.anchorMax = content.pivot = Vector2.zero;

            // Top left: position and lap.
            // (ID) Kiri atas: posisi dan lap.
            posBig = MakeText("Position", new Vector2(0, 1), new Vector2(40, -20), 110, TextAnchor.UpperLeft, accentColor);
            posSmall = MakeText("PositionOf", new Vector2(0, 1), new Vector2(40, -20), 44, TextAnchor.UpperLeft, mainColor);
            lapText = MakeText("Lap", new Vector2(0, 1), new Vector2(44, -150), 40, TextAnchor.UpperLeft, mainColor);

            // Top right: times.
            // (ID) Kanan atas: waktu.
            raceTime = MakeText("RaceTime", new Vector2(1, 1), new Vector2(-40, -26), 44, TextAnchor.UpperRight, mainColor);
            lapTime = MakeText("LapTime", new Vector2(1, 1), new Vector2(-40, -80), 32, TextAnchor.UpperRight, mainColor);
            bestTime = MakeText("BestLap", new Vector2(1, 1), new Vector2(-40, -120), 32, TextAnchor.UpperRight, accentColor);

            // Bottom right: speed.
            // (ID) Kanan bawah: kecepatan.
            speedBig = MakeText("Speed", new Vector2(1, 0), new Vector2(-40, 70), 110, TextAnchor.LowerRight, mainColor);
            speedUnit = MakeText("SpeedUnit", new Vector2(1, 0), new Vector2(-44, 36), 34, TextAnchor.LowerRight, mainColor);
            speedUnit.text = "km/h";

            // Top centre: player tag. Centre: countdown / warnings / result.
            // (ID) Tengah atas: label pemain. Tengah: hitung mundur / peringatan / hasil.
            label = MakeText("Player", new Vector2(0.5f, 1), new Vector2(0, -20), 40, TextAnchor.UpperCenter, accentColor);
            center = MakeText("Center", new Vector2(0.5f, 0.5f), new Vector2(0, 120), 150, TextAnchor.MiddleCenter, accentColor);
            sub = MakeText("Sub", new Vector2(0.5f, 0.5f), new Vector2(0, 20), 48, TextAnchor.MiddleCenter, mainColor);

            if (showMinimap) BuildMinimap();
        }

        /// <summary>
        /// Builds the minimap and its dots.
        /// (ID) Membuat minimap dan titik-titiknya.
        /// </summary>
        void BuildMinimap()
        {
            var track = RaceTracker.Instance ? RaceTracker.Instance.track : FindFirstObjectByType<Track>();
            if (!track) return;
            map = TrackMapTexture.Get(track);
            var go = new GameObject("Minimap", typeof(RectTransform));
            mapRect = go.GetComponent<RectTransform>();
            mapRect.SetParent(content, false);
            mapRect.anchorMin = mapRect.anchorMax = mapRect.pivot = Vector2.zero;
            mapRect.anchoredPosition = new Vector2(30f, 30f);
            mapRect.sizeDelta = Vector2.one * minimapSize;
            var img = go.AddComponent<RawImage>();
            img.texture = map.texture;
            img.raycastTarget = false;

            // One dot per car; this player's car on top, larger, with a yellow ring.
            // (ID) Satu titik per mobil; mobil pemain ini di paling atas, lebih besar, dengan cincin kuning.
            var cars = new System.Collections.Generic.List<Car>(FindObjectsByType<Car>(FindObjectsSortMode.None));
            cars.Remove(car);
            if (car) cars.Add(car);
            foreach (var c in cars)
            {
                bool own = c == car;
                if (own) MakeDot(accentColor, 26f);
                var dot = MakeDot(CarColor(c), own ? 18f : 14f);
                mapDots.Add((c, dot));
                if (own) mapDots.Add((c, (RectTransform)mapRect.GetChild(mapRect.childCount - 2)));
            }
        }

        /// <summary>
        /// Makes one round dot.
        /// (ID) Membuat satu titik bulat.
        /// </summary>
        RectTransform MakeDot(Color color, float size)
        {
            var go = new GameObject("Dot", typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(mapRect, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.sizeDelta = Vector2.one * size;
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        /// <summary>
        /// Minimap colour of a car.
        /// (ID) Warna mobil di minimap.
        /// </summary>
        static Color CarColor(Car c)
        {
            if (c.displayColor != Color.white) return c.displayColor;
            var body = c.transform.Find("Visual/Body");
            var r = body ? body.GetComponent<Renderer>() : c.GetComponentInChildren<Renderer>();
            if (r && r.sharedMaterial && r.sharedMaterial.HasProperty("_BaseColor")) return r.sharedMaterial.GetColor("_BaseColor");
            return Color.white;
        }

        /// <summary>
        /// Moves the minimap dots.
        /// (ID) Menggeser titik di minimap.
        /// </summary>
        void UpdateMinimap()
        {
            if (!mapRect) return;
            foreach (var (c, dot) in mapDots)
            {
                if (!c) { dot.gameObject.SetActive(false); continue; }
                dot.anchoredPosition = map.ToUV(c.transform.position) * minimapSize;
            }
        }

        /// <summary>
        /// Makes one text field.
        /// (ID) Membuat satu kolom teks.
        /// </summary>
        Text MakeText(string n, Vector2 anchor, Vector2 pos, int size, TextAnchor align, Color color)
        {
            var go = new GameObject(n, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(content, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(anchor.x, anchor.y);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(900, size * 1.3f);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var shadow = go.AddComponent<Outline>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        /// <summary>
        /// Unity: called every frame, after all Update calls.
        /// (ID) Unity: dipanggil tiap frame, setelah semua Update.
        /// </summary>
        void LateUpdate()
        {
            if (!panel) return;
            Rect r = view ? view.rect : new Rect(0, 0, 1, 1);
            panel.anchorMin = r.min;
            panel.anchorMax = r.max;
            content.localScale = Vector3.one * scale;
            content.sizeDelta = panel.rect.size / scale;
            label.text = playerLabel;
            UpdateMinimap();
            if (!car) return;
            if (!race) race = car.GetComponent<RaceProgress>();
            var tracker = RaceTracker.Instance;

            speedBig.text = Mathf.RoundToInt(car.SpeedKmh).ToString();

            if (race && tracker)
            {
                int total = tracker.Standings.Count;
                posBig.text = race.Position.ToString();
                // Push "/N" right of the big number.
                // (ID) Geser /N ke kanan angka besar.
                posSmall.rectTransform.anchoredPosition = new Vector2(40 + posBig.preferredWidth + 6, -76);
                posSmall.text = "/" + total;
                int lap = Mathf.Clamp(race.CompletedLaps + 1, 1, tracker.laps);
                lapText.text = "LAP " + lap + "/" + tracker.laps;
                raceTime.text = Format(race.Finished ? race.FinishTime : tracker.RaceTime);
                lapTime.text = "LAP " + (tracker.Started && !race.Finished && race.CompletedLaps >= 0 ? Format(race.CurrentLapTime) : "-");
                bestTime.text = "TERBAIK " + (float.IsInfinity(race.BestLapTime) ? "-" : Format(race.BestLapTime));
            }
            else
            {
                posBig.text = posSmall.text = lapText.text = raceTime.text = lapTime.text = bestTime.text = "";
            }

            // Centre messages, most important first.
            // (ID) Pesan tengah, yang paling penting dulu.
            var start = RaceStartSequence.Instance;
            center.color = accentColor;
            if (race && race.Finished)
            {
                center.text = "FINISH";
                sub.text = "Posisi " + race.Position + "   " + Format(race.FinishTime);
            }
            else if (start && start.Label != "")
            {
                center.text = start.Label;
                sub.text = "";
            }
            else if (WrongWay())
            {
                center.color = warningColor;
                center.text = "SALAH ARAH";
                sub.text = "";
            }
            else center.text = sub.text = "";
        }

        /// <summary>
        /// The car is driving against the track direction.
        /// (ID) Mobil melaju melawan arah lintasan.
        /// </summary>
        bool WrongWay()
        {
            if (!race || !race.Track || !car.Body) { wrongWayTime = 0f; return false; }
            var pose = race.Track.PoseAt(race.LapDistance);
            float along = Vector3.Dot(car.Body.linearVelocity, pose.forward);
            bool against = along < -3f || (Vector3.Dot(car.transform.forward, pose.forward) < -0.3f && car.Speed > 3f && along < 0f);
            wrongWayTime = against ? wrongWayTime + Time.deltaTime : 0f;
            return wrongWayTime > wrongWayDelay;
        }

        /// <summary>
        /// Time as m:ss.fff.
        /// (ID) Waktu dalam format m:ss.fff.
        /// </summary>
        static string Format(float seconds)
        {
            if (seconds < 0f || float.IsInfinity(seconds)) return "-";
            int m = (int)(seconds / 60f);
            float s = seconds - m * 60f;
            return m + ":" + s.ToString("00.00");
        }
    }
}
