using SniperGame.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SniperGame.Input
{
    /// <summary>
    /// Gamepad rumble: a sharp kick on each shot, a soft heartbeat while holding your breath,
    /// and a short shudder when the breath runs out. Only rumbles while a controller is the active device.
    /// </summary>
    public class GamepadHaptics : MonoBehaviour, IHaptics
    {
        [SerializeField] ControlSettings settings;

        [Header("Fire kick")]
        [SerializeField, Range(0f, 1f)] float kickLowMotor = 0.6f;
        [SerializeField, Range(0f, 1f)] float kickHighMotor = 0.9f;
        [SerializeField] float kickSeconds = 0.15f;

        [Header("Breath heartbeat")]
        [SerializeField, Range(0f, 1f)] float beatStrength = 0.15f;
        [Tooltip("Time between heartbeats with a full breath.")]
        [SerializeField] float slowBeatInterval = 1.1f;
        [Tooltip("Time between heartbeats when the breath is almost gone.")]
        [SerializeField] float fastBeatInterval = 0.55f;

        [Header("Breath ran out")]
        [SerializeField, Range(0f, 1f)] float shudderStrength = 0.3f;
        [SerializeField] float shudderSeconds = 0.4f;

        // A heartbeat is two short taps: "lub" at the start of the interval, "dub" a moment later
        const float BeatLength = 0.08f;
        const float SecondBeatDelay = 0.18f;

        float kickTimer;
        float shudderTimer;
        float beatClock;
        bool breathHolding;
        float breathRemaining = 1f;

        Gamepad rumblingPad;
        float sentLow = -1f, sentHigh = -1f;

        void Awake() => settings = SettingsStore.Resolve(settings); // the player's saved copy

        void OnEnable() => GameServices.Register(this);

        void OnDisable()
        {
            StopAll();
            GameServices.Unregister(this);
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) StopAll();
        }

        public void PlayFireKick() => kickTimer = kickSeconds;

        public void SetBreathPulse(bool holding, float breathRemaining01)
        {
            // Breath just ran out while holding: one weak shudder
            if (breathHolding && breathRemaining > 0f && breathRemaining01 <= 0f)
                shudderTimer = shudderSeconds;

            breathHolding = holding && breathRemaining01 > 0f;
            breathRemaining = Mathf.Clamp01(breathRemaining01);
        }

        public void StopAll()
        {
            kickTimer = shudderTimer = 0f;
            breathHolding = false;
            Send(null, 0f, 0f);
        }

        void Update()
        {
            // Unscaled time, so rumble still behaves during slow-motion bullet-cam
            float dt = Time.unscaledDeltaTime;
            kickTimer -= dt;
            shudderTimer -= dt;

            float low = 0f, high = 0f;

            if (kickTimer > 0f)
            {
                low = kickLowMotor;
                high = kickHighMotor;
            }

            if (breathHolding)
            {
                float interval = Mathf.Lerp(fastBeatInterval, slowBeatInterval, breathRemaining);
                beatClock += dt;
                if (beatClock >= interval) beatClock -= interval;

                bool inBeat = beatClock < BeatLength ||
                              (beatClock >= SecondBeatDelay && beatClock < SecondBeatDelay + BeatLength);
                if (inBeat) low = Mathf.Max(low, beatStrength);
            }
            else
            {
                beatClock = 0f; // the next hold starts with a beat straight away
            }

            if (shudderTimer > 0f)
                low = Mathf.Max(low, shudderStrength);

            float strength = settings == null ? 1f : settings.rumbleEnabled ? settings.rumbleStrength : 0f;
            Gamepad pad = ActiveDeviceTracker.Current.IsGamepad() ? Gamepad.current : null;
            Send(pad, low * strength, high * strength);
        }

        /// <summary>Sends motor speeds only when they change, and silences a pad we stop using.</summary>
        void Send(Gamepad pad, float low, float high)
        {
            if (pad != rumblingPad)
            {
                rumblingPad?.ResetHaptics();
                rumblingPad = pad;
                sentLow = sentHigh = -1f;
            }
            if (rumblingPad == null) return;
            if (Mathf.Approximately(low, sentLow) && Mathf.Approximately(high, sentHigh)) return;

            rumblingPad.SetMotorSpeeds(low, high);
            sentLow = low;
            sentHigh = high;
        }
    }
}
