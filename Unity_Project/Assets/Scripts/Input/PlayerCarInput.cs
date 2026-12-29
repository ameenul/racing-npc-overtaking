using UnityEngine;
using UnityEngine.InputSystem;

namespace RacingNpc
{
    /// <summary>
    /// Human driver: reads the pedals from an Input Actions asset and passes them to <see cref="Car"/>.
    /// Each player gets a private copy of the actions limited to one control scheme
    /// (KeyboardWASD, KeyboardArrows or Gamepad), so two players can share one keyboard or use two pads.
    /// (ID) Sopir manusia: membaca pedal dari aset Input Actions dan meneruskannya ke Car. Tiap pemain mendapat salinan actions sendiri yang dibatasi satu skema (KeyboardWASD, KeyboardArrows, atau Gamepad), jadi dua pemain bisa berbagi satu keyboard atau memakai dua gamepad.</summary>
    [RequireComponent(typeof(Car))]
    public class PlayerCarInput : MonoBehaviour
    {
        /// <summary>
        /// Input Actions asset with the driving controls.
        /// (ID) Aset Input Actions berisi kontrol menyetir.
        /// </summary>
        public InputActionAsset actions;
        /// <summary>
        /// KeyboardWASD, KeyboardArrows or Gamepad. Empty = every binding.
        /// (ID) KeyboardWASD, KeyboardArrows, atau Gamepad. Kosong = semua tombol.
        /// </summary>
        [Tooltip("KeyboardWASD, KeyboardArrows or Gamepad. Empty = every binding.\n(ID) KeyboardWASD, KeyboardArrows, atau Gamepad. Kosong = semua tombol.")]
        public string controlScheme = "KeyboardWASD";
        /// <summary>
        /// Which gamepad (0 = first) when the scheme is Gamepad. -1 = any.
        /// (ID) Gamepad yang mana (0 = pertama) kalau skemanya Gamepad. -1 = mana saja.
        /// </summary>
        [Tooltip("Which gamepad (0 = first) when the scheme is Gamepad. -1 = any.\n(ID) Gamepad yang mana (0 = pertama) kalau skemanya Gamepad. -1 = mana saja.")]
        public int gamepadIndex = -1;

        /// <summary>Raised when the reset button is pressed (respawn is handled by race logic).
        /// (ID) Dipicu saat tombol reset ditekan (respawn diurus logika balapan).</summary>
        public event System.Action ResetPressed;

        /// <summary>
        /// The car it drives.
        /// (ID) Mobil yang disetir.
        /// </summary>
        Car car;
        /// <summary>
        /// This player's own copy of the actions.
        /// (ID) Salinan actions milik pemain ini.
        /// </summary>
        InputActionAsset copy;
        /// <summary>
        /// Actions read every frame.
        /// (ID) Actions yang dibaca tiap frame.
        /// </summary>
        InputAction throttle, brake, steer, reset;

        /// <summary>
        /// Unity: called once when the object is created.
        /// (ID) Unity: dipanggil sekali saat objek dibuat.
        /// </summary>
        void Awake() => car = GetComponent<Car>();

        /// <summary>
        /// Unity: called when the component is switched on.
        /// (ID) Unity: dipanggil saat komponen dinyalakan.
        /// </summary>
        void OnEnable()
        {
            if (!actions) { Debug.LogWarning($"{name}: no Input Actions assigned.", this); return; }
            copy = Instantiate(actions);
            if (!string.IsNullOrEmpty(controlScheme)) copy.bindingMask = InputBinding.MaskByGroup(controlScheme);
            if (controlScheme == "Gamepad" && gamepadIndex >= 0 && gamepadIndex < Gamepad.all.Count)
                copy.devices = new InputDevice[] { Gamepad.all[gamepadIndex] };

            var map = copy.FindActionMap("Drive", true);
            throttle = map.FindAction("Throttle", true);
            brake = map.FindAction("Brake", true);
            steer = map.FindAction("Steer", true);
            reset = map.FindAction("Reset", true);
            reset.performed += OnReset;
            map.Enable();
        }

        /// <summary>
        /// Unity: called when the component is switched off.
        /// (ID) Unity: dipanggil saat komponen dimatikan.
        /// </summary>
        void OnDisable()
        {
            if (!copy) return;
            reset.performed -= OnReset;
            copy.Disable();
            Destroy(copy);
            copy = null;
        }

        /// <summary>
        /// Reset button pressed.
        /// (ID) Tombol reset ditekan.
        /// </summary>
        void OnReset(InputAction.CallbackContext _) => ResetPressed?.Invoke();

        /// <summary>
        /// Unity: called every frame.
        /// (ID) Unity: dipanggil tiap frame.
        /// </summary>
        void Update()
        {
            if (copy == null) return;
            car.SetControls(throttle.ReadValue<float>(), brake.ReadValue<float>(), steer.ReadValue<float>());
        }
    }
}
