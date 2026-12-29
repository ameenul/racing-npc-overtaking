using UnityEngine;

namespace RacingNpc
{
    /// <summary>
    /// Arcade model: raycast springs keep the body up; the pedals push the car along its nose;
    /// steering turns the body directly at a speed-dependent rate; grip removes part of the
    /// sideways velocity every step, so the car slides a little and then follows its nose.
    /// Every car uses the same rules — there is no special help for AI.
    /// (ID) Model arcade: pegas raycast menahan bodi; pedal mendorong mobil searah moncong; setir memutar bodi langsung dengan laju yang bergantung kecepatan; grip menghapus sebagian kecepatan menyamping tiap langkah, jadi mobil sedikit meluncur lalu mengikuti moncongnya. Semua mobil memakai aturan sama, tidak ada bantuan khusus untuk AI.</summary>
    public class ArcadeCarPhysics : CarPhysics
    {
        /// <summary>
        /// Reused buffer for ground rays.
        /// (ID) Buffer yang dipakai ulang untuk sinar ke tanah.
        /// </summary>
        readonly RaycastHit[] hitBuffer = new RaycastHit[8];
        /// <summary>
        /// Surface found per collider, so it is looked up once.
        /// (ID) Permukaan per collider, supaya dicari sekali saja.
        /// </summary>
        readonly System.Collections.Generic.Dictionary<Collider, SurfaceProfile> surfaceCache = new System.Collections.Generic.Dictionary<Collider, SurfaceProfile>();
        /// <summary>
        /// Effect of the ground under the wheels on grip, top speed, acceleration and drag.
        /// (ID) Pengaruh tanah di bawah roda pada grip, kecepatan puncak, akselerasi, dan hambatan.
        /// </summary>
        float surfaceGrip = 1f, surfaceTopSpeed = 1f, surfaceAccel = 1f, surfaceDrag = 0f;

        /// <summary>
        /// Unity: called once before the first frame.
        /// (ID) Unity: dipanggil sekali sebelum frame pertama.
        /// </summary>
        void Start()
        {
            foreach (var w in Car.Wheels) w.lastLength = Profile.suspensionLength;
        }

        /// <summary>
        /// One physics step of the arcade model.
        /// (ID) Satu langkah fisika model arcade.
        /// </summary>
        protected override void Simulate(float dt)
        {
            int grounded = UpdateSuspension(dt, out Vector3 groundUp);
            Car.Grounded = grounded > 0;

            float throttle = Car.ControlsEnabled ? Car.Throttle : 0f;
            float brake = Car.ControlsEnabled ? Car.Brake : 1f;
            bool holdOnly = !Car.ControlsEnabled;  // countdown or finish: stop, never reverse / (ID) hitung mundur atau finis: berhenti, tidak pernah mundur

            UpdateSteering(dt);

            if (grounded == 0)
            {
                ApplyTurn(Profile.airSteerFactor, transform.up);
                return;
            }

            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, groundUp).normalized;
            Vector3 right = Vector3.Cross(groundUp, forward);
            Vector3 velocity = Body.linearVelocity;
            float forwardSpeed = Vector3.Dot(velocity, forward);
            float sideSpeed = Vector3.Dot(velocity, right);
            UpdateSlipstream(dt, forward, right);
            float topSpeed = Car.TopSpeedNow * surfaceTopSpeed;
            float speedRatio = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / topSpeed);
            float traction = Mathf.Clamp01(grounded / 2f);

            // Pedals → acceleration along the nose.
            // (ID) Pedal → percepatan searah moncong.
            float accel = 0f;
            if (throttle > 0f)
            {
                if (forwardSpeed < -Profile.reverseThreshold)
                    accel += throttle * Profile.brakeDeceleration;  // throttle while rolling back = stop first / (ID) gas saat mundur = berhenti dulu
                else if (forwardSpeed < topSpeed)
                    accel += throttle * Profile.acceleration * surfaceAccel * Profile.accelerationBySpeed.Evaluate(speedRatio);
            }
            if (brake > 0f)
            {
                if (forwardSpeed > Profile.reverseThreshold || holdOnly)
                    accel -= Mathf.Sign(forwardSpeed) * brake * Mathf.Min(Profile.brakeDeceleration, Mathf.Abs(forwardSpeed) / dt);
                else if (forwardSpeed > -Profile.reverseTopSpeed)
                    accel -= brake * Profile.reverseAcceleration;
            }
            if (brake <= 0f && throttle < 1f)
            {
                // Off the gas: engine braking plus drag that grows with speed (lifting at speed slows hard).
                // (ID) Lepas gas: engine brake ditambah hambatan yang makin besar dengan kecepatan (lepas gas saat kencang melambat keras).
                float coast = (Profile.coastDeceleration + Profile.coastDragPerSpeed * Mathf.Abs(forwardSpeed)) * (1f - throttle);
                accel -= Mathf.Sign(forwardSpeed) * Mathf.Min(coast, Mathf.Abs(forwardSpeed) / dt);
            }

            // Rolling resistance of the surface (grass, sand ...).
            // (ID) Hambatan gelinding permukaan (rumput, pasir ...).
            // It grows with speed, so a car standing in the sand can always drive out again.
            // (ID) Membesar seiring laju, jadi mobil yang berhenti di pasir selalu bisa jalan lagi.
            float rolling = surfaceDrag * Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 12f);
            accel -= Mathf.Sign(forwardSpeed) * Mathf.Min(rolling, Mathf.Abs(forwardSpeed) / dt);

            Body.AddForce(forward * accel * traction, ForceMode.Acceleration);

            // Grip: remove part of the sideways slide.
            // (ID) Grip: menghapus sebagian luncuran ke samping.
            float grip = Profile.grip * Profile.gripBySpeed.Evaluate(speedRatio);
            float removed = SideRemoved(sideSpeed, grip, surfaceGrip, dt);
            Body.AddForce(-right * removed * traction, ForceMode.VelocityChange);

            ApplyTurn(1f, groundUp);
            LimitSpeed(forward, groundUp, topSpeed);

            // Stand still instead of creeping when nothing is pressed.
            // (ID) Diam saja kalau tidak ada yang ditekan, tidak merayap.
            if (throttle <= 0f && brake <= 0f && Body.linearVelocity.sqrMagnitude < 0.04f)
                Body.linearVelocity = Vector3.Project(Body.linearVelocity, groundUp);
        }

        /// <summary>
        /// Springs on each wheel. Returns the number of grounded wheels and the ground normal.
        /// (ID) Pegas tiap roda. Hasil: jumlah roda yang menapak dan normal tanah.
        /// </summary>
        int UpdateSuspension(float dt, out Vector3 groundUp)
        {
            int grounded = 0, offTrack = 0;
            float grip = 0f, top = 0f, acc = 0f, drag = 0f;
            Vector3 normals = Vector3.zero;
            float reach = Profile.suspensionLength + Profile.wheelRadius;

            foreach (var w in Car.Wheels)
            {
                Vector3 origin = w.transform.position;
                Vector3 down = -w.transform.up;
                float length = Profile.suspensionLength;

                if (CastGround(origin, down, reach, out RaycastHit hit))
                {
                    length = Mathf.Max(0f, hit.distance - Profile.wheelRadius);
                    float compression = Profile.suspensionLength - length;
                    float springSpeed = (w.lastLength - length) / dt;
                    float force = Mathf.Max(0f, compression * Profile.springStiffness + springSpeed * Profile.springDamping);
                    Body.AddForceAtPosition(w.transform.up * force, origin);

                    w.Grounded = true;
                    w.Hit = hit;
                    w.Compression = compression / Profile.suspensionLength;
                    w.Surface = SurfaceOf(hit.collider);
                    normals += hit.normal;
                    grounded++;
                    var s = w.Surface;
                    grip += s ? s.gripMultiplier : 1f;
                    top += s ? s.topSpeedMultiplier : 1f;
                    acc += s ? s.accelerationMultiplier : 1f;
                    drag += s ? s.drag : 0f;
                    if (s && !s.isTrack) offTrack++;
                }
                else
                {
                    w.Grounded = false;
                    w.Compression = 0f;
                    w.Surface = null;
                }
                w.lastLength = length;
            }

            groundUp = grounded > 0 ? normals.normalized : transform.up;
            if (grounded > 0)
            {
                surfaceGrip = grip / grounded;
                surfaceTopSpeed = top / grounded;
                surfaceAccel = acc / grounded;
                surfaceDrag = drag / grounded;
            }
            Car.WheelsOffTrack = offTrack;
            return grounded;
        }

        /// <summary>
        /// Surface of a collider (asphalt when it has none).
        /// (ID) Permukaan sebuah collider (aspal kalau tidak ada).
        /// </summary>
        SurfaceProfile SurfaceOf(Collider c)
        {
            if (!surfaceCache.TryGetValue(c, out var s))
            {
                var tag = c.GetComponentInParent<TrackSurface>();
                s = tag ? tag.profile : null;
                surfaceCache[c] = s;
            }
            return s;
        }

        /// <summary>
        /// Nearest ground hit, ignoring the car itself.
        /// (ID) Tanah terdekat yang kena sinar, mengabaikan mobil sendiri.
        /// </summary>
        bool CastGround(Vector3 origin, Vector3 direction, float distance, out RaycastHit nearest)
        {
            nearest = default;
            int count = Physics.RaycastNonAlloc(origin, direction, hitBuffer, distance, Profile.groundLayers, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var h = hitBuffer[i];
                if (h.rigidbody == Body || h.distance >= best) continue;
                best = h.distance;
                nearest = h;
            }
            return best < float.MaxValue;
        }

        /// <summary>
        /// Moves the applied steering toward the requested one.
        /// (ID) Menggerakkan setir yang dipakai menuju setir yang diminta.
        /// </summary>
        void UpdateSteering(float dt)
        {
            float target = Car.ControlsEnabled ? Car.Steer : 0f;
            float current = Car.AppliedSteer;
            bool building = Mathf.Abs(target) > Mathf.Abs(current) && (current == 0f || Mathf.Sign(target) == Mathf.Sign(current));
            float rate = building ? Profile.steerBuildUp : Profile.steerRelease;
            Car.AppliedSteer = Mathf.MoveTowards(current, target, rate * dt);
        }

        /// <summary>
        /// Turns the body about the ground normal at the requested rate (direct control, kart style).
        /// (ID) Memutar bodi di sekitar normal tanah dengan laju yang diminta (kontrol langsung, gaya gokart).
        /// </summary>
        void ApplyTurn(float factor, Vector3 up)
        {
            float forwardSpeed = Vector3.Dot(Body.linearVelocity, transform.forward);
            float ratio = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / Profile.topSpeed);
            float direction = forwardSpeed < -0.3f ? -1f : 1f;  // steering flips when reversing / (ID) setir terbalik saat mundur
            float yawRate = Car.AppliedSteer * Profile.turnRate * Profile.turnRateBySpeed.Evaluate(ratio) * direction * Mathf.Deg2Rad;
            yawRate = LimitYaw(yawRate, forwardSpeed);

            Vector3 angular = Body.angularVelocity;
            float currentYaw = Vector3.Dot(angular, up);
            Body.angularVelocity = angular + up * (yawRate - currentYaw) * factor;
        }

        /// <summary>
        /// Slipstream: right behind another car (within slipstreamRange ahead and slipstreamWidth to the side) the air
        /// pushes back less, so top speed rises by up to slipstreamBoost. Strongest just behind, none at the range.
        /// The bonus builds over slipstreamResponse seconds and fades over slipstreamFade seconds.
        /// (ID) Slipstream: tepat di belakang mobil lain (dalam slipstreamRange di depan dan slipstreamWidth ke samping)
        /// (ID) hambatan udara lebih kecil, jadi kecepatan puncak naik sampai slipstreamBoost. Paling kuat tepat di belakang,
        /// (ID) nol di ujung jangkauan. Bonus terbentuk dalam slipstreamResponse detik dan memudar dalam slipstreamFade detik.
        /// </summary>
        void UpdateSlipstream(float dt, Vector3 forward, Vector3 right)
        {
            float target = 0f;
            if (Profile.slipstreamBoost > 0f)
            {
                Vector3 pos = transform.position;
                foreach (var other in Car.Active)
                {
                    if (other == Car) continue;
                    Vector3 rel = other.transform.position - pos;
                    float ahead = Vector3.Dot(rel, forward), side = Mathf.Abs(Vector3.Dot(rel, right));
                    if (ahead <= Car.SlipstreamStart(other) || ahead >= Profile.slipstreamRange || side >= Profile.slipstreamWidth) continue;
                    target = Mathf.Max(target, Profile.slipstreamBoost * Profile.SlipstreamShare(ahead));
                }
            }
            float time = target > Car.SlipstreamBoost ? Profile.slipstreamResponse : Profile.slipstreamFade;  // build up or fade / (ID) terbentuk atau memudar
            Car.SlipstreamBoost += (target - Car.SlipstreamBoost) * (1f - Mathf.Exp(-dt / time));
        }

        /// <summary>
        /// Keeps the forward speed under the top speed.
        /// (ID) Menjaga kecepatan maju di bawah kecepatan puncak.
        /// </summary>
        void LimitSpeed(Vector3 forward, Vector3 up, float topSpeed)
        {
            Vector3 v = Body.linearVelocity;
            Vector3 planar = Vector3.ProjectOnPlane(v, up);
            float forwardSpeed = Vector3.Dot(planar, forward);
            float limit = forwardSpeed >= 0f ? topSpeed : Profile.reverseTopSpeed;
            float speed = planar.magnitude;
            if (speed > limit) // ease down rather than snap, so leaving the road feels like a slow-down / (ID) turun perlahan, tidak mendadak, supaya keluar jalan terasa seperti melambat
                Body.linearVelocity = v - planar + planar.normalized * Mathf.MoveTowards(speed, limit, 15f * Time.fixedDeltaTime);
        }

        /// <summary>
        /// The "Visual" child that is tilted.
        /// (ID) Child "Visual" yang dimiringkan.
        /// </summary>
        Transform visual;
        /// <summary>
        /// Resting position of the visual.
        /// (ID) Posisi diam visual.
        /// </summary>
        Vector3 visualPos;
        /// <summary>
        /// Resting rotation of the visual.
        /// (ID) Rotasi diam visual.
        /// </summary>
        Quaternion visualRot;
        /// <summary>
        /// Current body lean (degrees) and last speed (for braking pitch).
        /// (ID) Kemiringan bodi sekarang (derajat) dan kecepatan terakhir (untuk anggukan rem).
        /// </summary>
        float roll, pitch, lastForwardSpeed;

        /// <summary>Tilts the "Visual" child: lean out in corners, dip under braking. Physics stays flat.
        /// (ID) Memiringkan child Visual: condong ke luar di tikungan, menunduk saat mengerem. Fisika tetap datar.</summary>
        void LeanBody(float forwardSpeed)
        {
            if (!visual)
            {
                visual = transform.Find("Visual");
                if (!visual) return;
                visualPos = visual.localPosition; visualRot = visual.localRotation; lastForwardSpeed = forwardSpeed;
            }
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            float yawRate = Vector3.Dot(Body.angularVelocity, transform.up);  // rad/s, + = turning right / (ID) rad/s, + = belok kanan
            float sideAccel = forwardSpeed * yawRate;  // m/s² toward the inside / (ID) m/s² ke arah dalam
            float longAccel = (forwardSpeed - lastForwardSpeed) / dt;
            lastForwardSpeed = forwardSpeed;

            float k = 1f - Mathf.Exp(-Profile.bodyLeanFollow * dt);
            float wantRoll = Mathf.Clamp(sideAccel * Profile.bodyRollPerAccel, -Profile.maxBodyRoll, Profile.maxBodyRoll);
            float wantPitch = Mathf.Clamp(-longAccel * Profile.bodyPitchPerAccel, -Profile.maxBodyPitch, Profile.maxBodyPitch);
            roll = Mathf.Lerp(roll, wantRoll, k);
            pitch = Mathf.Lerp(pitch, wantPitch, Mathf.Clamp01(k * 0.5f));

            // Turning right leans the body left (roll +z), braking dips the nose (pitch +x). Pivot near the axles.
            // (ID) Belok kanan membuat bodi miring ke kiri (roll +z), mengerem menundukkan moncong (pitch +x). Titik putar dekat as roda.
            var lean = Quaternion.Euler(pitch, 0f, roll);
            Vector3 pivot = new Vector3(0f, Profile.wheelRadius, 0f);
            visual.localRotation = lean * visualRot;
            visual.localPosition = pivot + lean * (visualPos - pivot);
        }

        /// <summary>
        /// Unity: called every frame, after all Update calls.
        /// (ID) Unity: dipanggil tiap frame, setelah semua Update.
        /// </summary>
        void LateUpdate()
        {
            if (Profile == null) return;
            float forwardSpeed = Car.ForwardSpeed;
            LeanBody(forwardSpeed);
            foreach (var w in Car.Wheels)
            {
                if (!w.model) continue;
                w.spin = (w.spin + forwardSpeed / Profile.wheelRadius * Mathf.Rad2Deg * Time.deltaTime) % 360f;
                float steerAngle = w.front ? Car.AppliedSteer * Profile.visualSteerAngle : 0f;
                w.model.SetPositionAndRotation(
                    w.transform.position - w.transform.up * w.lastLength,
                    w.transform.rotation * Quaternion.Euler(0f, steerAngle, 0f) * Quaternion.Euler(w.spin, 0f, 0f));
            }
        }
    }
}
