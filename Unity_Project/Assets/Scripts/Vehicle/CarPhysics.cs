using UnityEngine;

namespace RacingNpc
{
    /// <summary>
    /// Base for a physics model (Arcade, Real, ...). Swap the component to change how the car drives;
    /// drivers, AI, HUD and race logic only talk to <see cref="Car"/> and never see this.
    /// Runs after drivers (execution order 100) so it always uses this frame's pedals.
    /// (ID) Dasar model fisika (Arcade, Real, ...). Ganti komponennya untuk mengubah cara mobil melaju; sopir, AI, HUD, dan logika balapan hanya berhubungan dengan Car. Berjalan setelah sopir (execution order 100) supaya selalu memakai pedal frame ini.</summary>
    [RequireComponent(typeof(Car))]
    [DefaultExecutionOrder(100)]
    public abstract class CarPhysics : MonoBehaviour
    {
        /// <summary>
        /// The car being simulated.
        /// (ID) Mobil yang disimulasikan.
        /// </summary>
        protected Car Car { get; private set; }
        /// <summary>
        /// Its Rigidbody.
        /// (ID) Rigidbody-nya.
        /// </summary>
        protected Rigidbody Body => Car.Body;
        /// <summary>
        /// Its profile.
        /// (ID) Profilnya.
        /// </summary>
        protected CarProfile Profile => Car.Profile;

        /// <summary>
        /// Unity: called once when the object is created.
        /// (ID) Unity: dipanggil sekali saat objek dibuat.
        /// </summary>
        protected virtual void Awake() => Car = GetComponent<Car>();

        /// <summary>
        /// Unity: called every physics step (0.02 s).
        /// (ID) Unity: dipanggil tiap langkah fisika (0,02 s).
        /// </summary>
        void FixedUpdate()
        {
            if (Profile == null || Body == null || Body.isKinematic) return;
            Simulate(Time.fixedDeltaTime);
        }

        /// <summary>
        /// One physics step of the model.
        /// (ID) Satu langkah fisika model.
        /// </summary>
        protected abstract void Simulate(float dt);

        /// <summary>Hardest cornering on the ground under the car now, m/s². No limit on the road; each wheel on grass or sand lowers it.
        /// (ID) Daya belok terkuat di tanah yang diinjak sekarang, m/s². Di jalan tidak dibatasi; tiap roda di rumput atau pasir menurunkannya.</summary>
        protected float CornerLimit => Profile.looseCornerAccel > 0f && Car.WheelsOffTrack > 0
            ? Profile.looseCornerAccel * Car.Wheels.Length / Car.WheelsOffTrack : float.PositiveInfinity;

        /// <summary>Sideways speed the tyres take away this step, m/s. (ID) Laju samping yang dihapus ban di langkah ini, m/s.</summary>
        protected float SideRemoved(float sideSpeed, float grip, float surfaceGrip, float dt)
        {
            float limit = CornerLimit;
            if (float.IsInfinity(limit)) return sideSpeed * (1f - Mathf.Exp(-grip * surfaceGrip * dt));
            return Mathf.Clamp(sideSpeed * (1f - Mathf.Exp(-grip * dt)), -limit * dt, limit * dt);
        }

        /// <summary>On grass or sand the nose turns only a little faster than the path, so the car slides wide instead of spinning.
        /// (ID) Di rumput atau pasir moncong hanya berputar sedikit lebih cepat dari arah jalannya, jadi mobil melebar, bukan berputar.</summary>
        protected float LimitYaw(float yaw, float forwardSpeed)
        {
            float most = 1.25f * CornerLimit / Mathf.Max(1f, Mathf.Abs(forwardSpeed));
            return Mathf.Clamp(yaw, -most, most);
        }
    }
}
