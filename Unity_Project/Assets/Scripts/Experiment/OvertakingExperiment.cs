using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RacingNpc
{
    /// <summary>Versions of the avoidance rules, with the names used in the paper.</summary>
    public enum RuleSet { Base, SideClearance_S, LanePrediction_L, BendSpacing_B, S_L, S_L_B, OnievaOriginal, OnievaAdapted, Yielding, Wide, DynamicLine }
    public enum Circuit { Sachsenring, Mugello, Mandalika, Jerez }
    public enum DrivingMode { Arcade, ArcadePro }

    /// <summary>
    /// Runs one race of the study: six identical cars that all use the same rules and differ only in their pace c.
    /// In the editor: open Assets/Experiment.unity, choose the values in the Inspector and press Play. Keys 1 to 6 choose the car to follow.
    /// From the command line (used by Skrip/rerun.py):
    /// -simulasi -keluar FOLDER -versi NAME -mode 0|5 -sirkuit 0..3 -run N -lap 5 [-daftarC c1,...,c6] [-cUbah MAX] [-cJadwal FILE] [-solo -c1 C]
    /// </summary>
    [DefaultExecutionOrder(1000)] // logs after everything has moved
    public class OvertakingExperiment : MonoBehaviour
    {
        const float LongestRace = 1500f, StartShift = 1f, TopSpeedKmh = 252f;
        const int StepsPerFrame = 20;
        /// <summary>Working names of the versions in the data files, in the order of <see cref="RuleSet"/>.</summary>
        static readonly string[] FileNames = { "dasar", "dasar2", "dasar5", "dasar6", "tanpaJaga", "usulan", "fuzzy", "fuzzy5", "mengalah", "lebar", "garis" };

        [Tooltip("The car used by all drivers.")] public GameObject carPrefab;
        [Header("Race")]
        public RuleSet rules = RuleSet.S_L;
        public Circuit circuit = Circuit.Jerez;
        public DrivingMode mode = DrivingMode.Arcade;
        [Tooltip("Level of each car from the front of the grid to the back: 3 = Easy, 2 = Medium, 1 = Hard.")] public string startingOrder = "332211";
        [Tooltip("Repetition: changes the small random shift of the starting places.")] [Min(1)] public int run = 1;
        [Range(1, 20)] public int laps = 5;
        [Header("Viewing")]
        [Tooltip("Off: the race is shown at normal speed. On: 20 physics steps per frame, as in the study (hard to watch, but fast).")] public bool fast;
        [Tooltip("Folder for ticks.csv, events.csv and info.txt, relative to the project folder. Empty = nothing is saved.")] public string saveTo = "Results";

        string folder, version, planFile = "";
        float[] pace;
        float changeMost;
        bool commandLine, solo, done, raceRunning;
        int step, follow, contacts;
        SplitScreen screen;
        Track track;
        FastLine line;
        readonly List<Car> cars = new List<Car>(); // P1, P2, N1 ... N4
        readonly List<string> names = new List<string>();
        readonly List<RacingDriver> drivers = new List<RacingDriver>();
        readonly List<CautionDriver> cautions = new List<CautionDriver>();
        readonly List<RaceProgress> progress = new List<RaceProgress>();
        readonly Dictionary<CarProfile, CarProfile> profiles = new Dictionary<CarProfile, CarProfile>();
        readonly StringBuilder ticks = new StringBuilder(), events = new StringBuilder("t,type,car,other,value\n");

        static bool Has(string name) => Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;
        static string Arg(string name, string fallback)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : fallback;
        }
        static float Parse(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static string F(float v, string format) => v.ToString(format, CultureInfo.InvariantCulture);

        void Start()
        {
            DontDestroyOnLoad(gameObject);
            commandLine = Has("-simulasi");
            if (commandLine) ReadCommandLine();
            else
            {
                version = FileNames[(int)rules];
                pace = Array.ConvertAll(startingOrder.Trim().ToCharArray(), Pace);
                if (pace.Length != 6) throw new ArgumentException("startingOrder needs six digits, for example 332211");
                folder = saveTo == "" ? "" : Path.Combine(Application.dataPath, "..", saveTo, startingOrder.Trim(), version, mode.ToString(), circuit.ToString(), $"run{run:00}");
            }
            if (commandLine && (folder == "" || File.Exists(Path.Combine(folder, "info.txt")))) { Debug.LogError("-keluar is empty or already holds a race."); Application.Quit(2); return; }

            Application.runInBackground = true;
            if (fast)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                Time.captureDeltaTime = 0.02f; // every frame takes the same game time, so a race does not depend on the speed of the computer
            }
            UnityEngine.Random.InitState(run);
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.LoadScene(circuit.ToString());
        }

        void ReadCommandLine()
        {
            fast = true;
            folder = Arg("-keluar", "");
            version = Arg("-versi", "usulan");
            if (Array.IndexOf(FileNames, version) < 0) throw new ArgumentException("-versi " + version);
            mode = Arg("-mode", "0") switch { "0" => DrivingMode.Arcade, "5" => DrivingMode.ArcadePro, var m => throw new ArgumentException("-mode " + m) };
            circuit = (Circuit)int.Parse(Arg("-sirkuit", "0"));
            run = int.Parse(Arg("-run", "1"));
            laps = int.Parse(Arg("-lap", "5"));
            solo = Has("-solo");
            pace = solo ? new[] { Parse(Arg("-c1", "0")) } : Array.ConvertAll(Arg("-daftarC", "").Split(','), Parse);
            if (!solo && pace.Length != 6) throw new ArgumentException("-daftarC needs six values");
            changeMost = Parse(Arg("-cUbah", "0"));
            planFile = Arg("-cJadwal", "");
        }

        /// <summary>c of a level: 3 = Easy, 2 = Medium, 1 = Hard. A higher c means slower cornering.</summary>
        float Pace(char level) => (level, mode) switch
        {
            ('1', _) => 0f,
            ('2', DrivingMode.Arcade) => 0.835f, ('3', DrivingMode.Arcade) => 0.88f,
            ('2', _) => 0.45f, ('3', _) => 0.60f,
            _ => throw new ArgumentException("startingOrder may only hold 1, 2 and 3")
        };

        // ---------------------------------------------------------------- setting up the race

        void OnSceneLoaded(Scene scene, LoadSceneMode _)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            track = FindFirstObjectByType<Track>();
            screen = FindFirstObjectByType<SplitScreen>();
            track.EnsureBaked();
            FindFirstObjectByType<RaceTracker>().laps = laps;
            foreach (var c in FindObjectsByType<Car>(FindObjectsSortMode.None)) c.gameObject.SetActive(false); // cars saved in the scene
            line = mode == DrivingMode.Arcade ? new FastLine(track, 3.6f, 0.000079f) : new FastLine(track, 4f);

            // N1-N4 start on the first four places, P1 and P2 on the last two (swapped from run 10 on). All six cars are the same.
            int total = pace.Length, others = total - (solo ? 1 : 2);
            var place = new int[total];
            for (int i = 0; i < others; i++) place[i] = i;
            for (int i = others; i < total; i++) place[i] = !solo && run > 9 ? total - 1 - (i - others) : i;
            var spawned = new List<GameObject>();
            for (int i = 0; i < total; i++) spawned.Add(Spawn(i, i < others ? "N" + (i + 1) : "P" + (i - others + 1)));

            LoosenGround();
            gameObject.AddComponent<RunoffRespawn>().Init(track);
            if (fast) { Time.maximumDeltaTime = 2f; Time.timeScale = StepsPerFrame; }

            var bySlot = new GameObject[total];
            for (int i = 0; i < total; i++) { AddDriver(spawned[i], place[i], pace[place[i]]); bySlot[place[i]] = spawned[i]; }
            ReadPlan(bySlot);

            var shift = new System.Random(run);
            for (int slot = 0; slot < total; slot++)
            {
                var pose = track.GridPose(slot);
                float along = StartShift * (float)(shift.NextDouble() * 2.0 - 1.0), side = 0.5f * StartShift * (float)(shift.NextDouble() * 2.0 - 1.0);
                var at = pose.position + pose.rotation * new Vector3(side, 0f, along);
                bySlot[slot].transform.SetPositionAndRotation(at, pose.rotation);
                var body = bySlot[slot].GetComponent<Rigidbody>();
                body.position = at; body.rotation = pose.rotation;
            }

            for (int i = others; i < total; i++) Add(spawned[i]);
            for (int i = 0; i < others; i++) Add(spawned[i]);
            ticks.Append('t');
            foreach (var what in new[] { "s", "c", "v", "lat", "lim", "pass", "slip" })
                foreach (var n in names) ticks.Append(',').Append(what).Append('_').Append(n);
            ticks.Append('\n');

            for (int i = screen.players.Count - 1; i > 0; i--) // one view for the whole screen
            {
                screen.players[i].camera.gameObject.SetActive(false);
                if (screen.players[i].hud) screen.players[i].hud.gameObject.SetActive(false);
                screen.players.RemoveAt(i);
            }
            screen.players[0].car = cars[0];
            if (!fast) for (int i = 0; i < cars.Count; i++) CarColour.Paint(cars[i], cautions[i].caution, Pace('3'));
            raceRunning = true;
        }

        /// <summary>Creates a car switched off, so it can be set up before it wakes up.</summary>
        GameObject Spawn(int slot, string label)
        {
            var pose = track.GridPose(slot);
            var holder = new GameObject("Temp");
            holder.SetActive(false);
            var go = Instantiate(carPrefab, pose.position, pose.rotation, holder.transform);
            go.SetActive(false);
            go.transform.SetParent(null, true);
            Destroy(holder);
            go.name = label;
            var car = go.GetComponent<Car>();
            car.SetProfile(RaceProfile(car.Profile));
            if (go.TryGetComponent(out PlayerCarInput input)) input.enabled = false;
            go.SetActive(true);
            return go;
        }

        /// <summary>The car settings used in the study. Works on a copy, so the asset is never changed.</summary>
        CarProfile RaceProfile(CarProfile original)
        {
            if (profiles.TryGetValue(original, out var p)) return p;
            p = Instantiate(original);
            p.name = original.name;
            p.topSpeed = TopSpeedKmh / 3.6f;
            p.looseCornerAccel = 26f;
            p.slipstreamBoost = slipstream; p.slipstreamRange = 40f; p.slipstreamFullAt = 20f; p.slipstreamEdgeShare = slipstreamEdge / slipstream;
            p.slipstreamWidth = 3.5f; p.slipstreamEndsAtBumper = true; p.slipstreamFade = 5f;
            if (mode == DrivingMode.ArcadePro) LimitCornering(p);
            return profiles[original] = p;
        }

        // Not const on purpose: the compiler would round the results differently, and then races are no longer identical to the published ones.
        static float ProCornerAccel = 54f, slipstream = 0.15f, slipstreamEdge = 0.10f;
        /// <summary>Cornering limit of the driver at c = 0, m/s².</summary>
        float CornerLimit => mode == DrivingMode.Arcade ? 170f : ProCornerAccel * 0.85f;
        /// <summary>The c at which the driver corners at 5.5 m/s²; scales how gently it opens the throttle in a bend.</summary>
        float SlowestCaution => 1f - 11f * (1f - 0.5f) / CornerLimit;

        /// <summary>Arcade Pro: the turn rate falls with speed, so the car must brake for a corner or it runs wide.</summary>
        static void LimitCornering(CarProfile p)
        {
            const int points = 40;
            var keys = new Keyframe[points + 1];
            float full = p.turnRate * Mathf.Deg2Rad;
            for (int i = 0; i <= points; i++)
            {
                float ratio = i / (float)points;
                keys[i] = new Keyframe(ratio, Mathf.Min(p.turnRateBySpeed.Evaluate(ratio), ProCornerAccel / Mathf.Max(1f, ratio * p.topSpeed) / full));
            }
            for (int i = 0; i <= points; i++) // straight lines between the points
            {
                if (i > 0) keys[i].inTangent = (keys[i].value - keys[i - 1].value) * points;
                if (i < points) keys[i].outTangent = (keys[i + 1].value - keys[i].value) * points;
            }
            p.turnRateBySpeed = new AnimationCurve(keys);
            p.grip = 3.8f;
            p.coastDragPerSpeed = 0.1f;
        }

        /// <summary>Grass and sand are slippery in turns but do not slow the car down. Works on copies of the surface files.</summary>
        static void LoosenGround()
        {
            var copies = new Dictionary<SurfaceProfile, SurfaceProfile>();
            foreach (var s in FindObjectsByType<TrackSurface>(FindObjectsSortMode.None))
            {
                if (!s.profile || s.profile.isTrack) continue;
                if (!copies.TryGetValue(s.profile, out var copy))
                {
                    copies[s.profile] = copy = Instantiate(s.profile);
                    copy.topSpeedMultiplier = copy.accelerationMultiplier = 1f;
                    copy.drag = 0f;
                }
                s.profile = copy;
            }
        }

        /// <summary>The driver: the same for every car, only c differs. It reaches the car only through <see cref="Car.SetControls"/> (steering, throttle, brake).</summary>
        void AddDriver(GameObject go, int slot, float c)
        {
            bool arcade = mode == DrivingMode.Arcade;
            var d = go.AddComponent<RacingDriver>();
            d.startLaneOffset = slot % 2 == 0 ? -3f : 3f; // left or right column of the grid
            var caution = go.AddComponent<CautionDriver>();
            caution.caution = c;
            caution.maxCornerAccel = CornerLimit;
            d.fastLine = line;
            d.fullSteerAngle = arcade ? 10f : 5f;
            d.ownDriftTime = 1f;
            if (arcade) { d.lookAheadTime = 0.86f; d.throttleResponse = 2.8f; caution.brakeConfidence = 1f; }
            else { d.lookAheadTime = 0.89f; d.throttleResponse = 1f; d.brakeResponse = 0.2f; }
            caution.exitCaution = 0.5f / SlowestCaution;

            // Following distance and the settings of the proposed rules.
            d.ownFollowBrake = 21f; d.followReaction = 0.15f; // about 22 m behind at 252 km/h
            d.sideRoom = 3.8f;                                // S: side clearance, m
            d.laneForesight = 1.5f;                           // L: looks this many seconds ahead
            d.giveWayGap = 4f; d.giveWayBrake = 0.4f;
            d.patience = 0f; d.safeAnywhere = true; d.knowsRoom = true;
            d.bendGuard = 0.5f;                               // B: bend spacing
            Choose(d, version);
        }

        /// <summary>Switches the rules on or off. seesBeside = S, guessesLane = L, bendGuard >= 0 = B.</summary>
        static void Choose(RacingDriver d, string version)
        {
            switch (version)
            {
                case "dasar": d.seesBeside = false; d.guessesLane = false; d.bendGuard = -1f; break;
                case "dasar2": d.guessesLane = false; d.bendGuard = -1f; break;
                case "dasar5": d.seesBeside = false; d.bendGuard = -1f; break;
                case "dasar6": d.seesBeside = false; d.guessesLane = false; break;
                case "tanpaJaga": d.bendGuard = -1f; break;
                case "usulan": break;
                case "fuzzy": d.fuzzyPassing = true; break;
                case "fuzzy5": d.fuzzyPassing = true; d.fuzzyFit = 3; d.fuzzyAtOnce = true; break;
                case "mengalah": d.giveWaySafe = true; break;
                case "lebar": d.slowGuard = 10.5f; d.slowGuardByBend = true; break;
                case "garis": d.dynamicLine = true; break;
            }
        }

        void Add(GameObject go)
        {
            cars.Add(go.GetComponent<Car>());
            drivers.Add(go.GetComponent<RacingDriver>());
            cautions.Add(go.GetComponent<CautionDriver>());
            names.Add(go.name);
            go.AddComponent<ContactCounter>().Touched += (who, other, speed) => { contacts++; Event("touch", who.name, other.name, F(speed, "0.00")); };
        }

        // ---------------------------------------------------------------- pace that changes during the race (Table V)

        List<(float time, int slot, float target)> plan;
        CautionDriver[] planned;
        float[] planTarget;
        int planAt;

        /// <summary>Small variation: changes planned before the race, one "time,place,target" per line.</summary>
        void ReadPlan(GameObject[] bySlot)
        {
            if (planFile == "") return;
            plan = new List<(float, int, float)>(); planned = new CautionDriver[bySlot.Length]; planTarget = new float[bySlot.Length];
            foreach (var text in File.ReadAllLines(planFile)) { var x = text.Split(','); plan.Add((Parse(x[0]), int.Parse(x[1]), Parse(x[2]))); }
            for (int i = 0; i < bySlot.Length; i++) { planned[i] = bySlot[i].GetComponent<CautionDriver>(); planTarget[i] = planned[i].caution; }
        }

        void FollowPlan(float time)
        {
            for (; planAt < plan.Count && time >= plan[planAt].time; planAt++) planTarget[plan[planAt].slot] = plan[planAt].target;
            for (int i = 0; i < planned.Length; i++) planned[i].caution = Mathf.MoveTowards(planned[i].caution, planTarget[i], 0.1f * Time.fixedDeltaTime);
        }

        System.Random[] moods;
        float[] moodTarget, moodNext;

        /// <summary>Large variation: every 20 to 60 s the c of a car moves to a new random value. It depends only on the race time, never on places or gaps.</summary>
        void ChangePace(float time)
        {
            if (moods == null)
            {
                moods = new System.Random[cautions.Count]; moodTarget = new float[cautions.Count]; moodNext = new float[cautions.Count];
                for (int i = 0; i < moods.Length; i++) { moods[i] = new System.Random(run * 1000 + (int)circuit * 10 + i); moodTarget[i] = cautions[i].caution; moodNext[i] = 20f + 40f * (float)moods[i].NextDouble(); }
            }
            for (int i = 0; i < moods.Length; i++)
            {
                if (time >= moodNext[i]) { moodTarget[i] = changeMost * (float)moods[i].NextDouble(); moodNext[i] = time + 20f + 40f * (float)moods[i].NextDouble(); }
                cautions[i].caution = Mathf.MoveTowards(cautions[i].caution, moodTarget[i], 0.1f * Time.fixedDeltaTime);
            }
        }

        // ---------------------------------------------------------------- recording

        void Event(string type, string car, string other, string value) =>
            events.Append(F(RaceTracker.Instance ? RaceTracker.Instance.RaceTime : 0f, "0.00")).Append(',').Append(type).Append(',').Append(car).Append(',').Append(other).Append(',').Append(value).Append('\n');

        void Cell(float v, string format) => ticks.Append(',').Append(F(v, format));

        void FixedUpdate()
        {
            var race = RaceTracker.Instance;
            if (done || !raceRunning || !race || !race.Started) return;
            if (progress.Count == 0)
            {
                foreach (var car in cars) progress.Add(car.GetComponent<RaceProgress>());
                for (int i = 0; i < cars.Count; i++) { int k = i; progress[i].LapCompleted += p => Event("lap", names[k], p.CompletedLaps.ToString(), F(p.LastLapTime, "0.000")); }
                race.CarRespawned += car => Event("respawn", car.name, "", "");
            }
            if (changeMost > 0f) ChangePace(race.RaceTime);
            if (plan != null) FollowPlan(race.RaceTime);
            if (step++ % 5 == 0) // every 0.1 s
            {
                ticks.Append(F(race.RaceTime, "0.00"));
                foreach (var p in progress) Cell(p.RaceDistance, "0.00");
                foreach (var d in cautions) Cell(d.caution, "0.0000");
                foreach (var car in cars) Cell(car.ForwardSpeed, "0.00");
                foreach (var p in progress) Cell(p.Lateral, "0.00");
                foreach (var d in drivers) Cell((int)d.LimitedBy, "0");
                foreach (var d in drivers) Cell(d.Passing ? 1 : 0, "0");
                foreach (var car in cars) Cell(car.SlipstreamBoost, "0.000");
                ticks.Append('\n');
            }
            bool finished = race.RaceTime > LongestRace;
            foreach (var p in progress) finished |= p.CompletedLaps >= laps; // the first car to finish ends the race
            if (finished) Finish(race);
        }

        void Finish(RaceTracker race)
        {
            done = true;
            var positions = new List<string>();
            for (int i = 0; i < names.Count; i++) positions.Add(names[i] + "=" + progress[i].Position);
            string info = string.Join("\n", "mode: " + mode, "circuit: " + circuit, "version: " + version,
                "half width kerb: " + F(track.HalfWidth, "0.00") + " " + F(track.kerbWidth, "0.00"), "length: " + F(track.Length, "0.00"), "run: " + run, "laps: " + laps,
                "timeout: " + (race.RaceTime > LongestRace), "race time: " + F(race.RaceTime, "0.00"), "positions: " + string.Join(" ", positions), "contacts: " + contacts / 2, "");
            if (folder != "")
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "ticks.csv"), ticks.ToString());
                File.WriteAllText(Path.Combine(folder, "events.csv"), events.ToString());
                File.WriteAllText(Path.Combine(folder, "info.txt"), info); // written last: a folder with info.txt is complete
            }
            if (commandLine) { Application.Quit(0); return; }
            Debug.Log("Race finished.\n" + info + (folder != "" ? "Saved in " + Path.GetFullPath(folder) : ""));
            Time.captureDeltaTime = 0f;
            Time.timeScale = fast ? 0f : 1f;
        }

        // ---------------------------------------------------------------- viewing

        void Update()
        {
            var keys = Keyboard.current;
            if (!raceRunning || keys == null) return;
            for (int i = 0; i < cars.Count; i++)
                if (keys[Key.Digit1 + i].wasPressedThisFrame) { follow = i; screen.players[0].car = cars[i]; screen.Apply(); }
        }

        void OnGUI()
        {
            if (!raceRunning || commandLine) return;
            GUI.Box(new Rect(10, Screen.height - 60, 520, 50), $"Rules: {rules}    Contacts: {contacts / 2}{(done ? "    FINISHED" : "")}\nFollowing {names[follow]} (keys 1-{cars.Count})    green = Easy, yellow = Medium, red = Hard");
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
        }
    }
}
