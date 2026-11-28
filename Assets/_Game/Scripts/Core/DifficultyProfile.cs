using UnityEngine;

namespace SniperGame.Core
{
    /// <summary>
    /// The numbers that change between difficulties: Calm (the cozy default), Normal and Focus.
    /// One asset per difficulty lives in Assets/_Game/Data/Difficulty; the DifficultyCatalog lists them.
    /// </summary>
    [CreateAssetMenu(menuName = "SniperGame/Difficulty Profile", fileName = "Difficulty")]
    public class DifficultyProfile : ScriptableObject
    {
        public string displayName = "Calm";
        [Tooltip("One line shown when choosing it.")]
        public string description = "Gentle wind, slower sway, 6 s breath, no timer.";

        [Header("Breath")]
        [Tooltip("How long you can hold your breath, in seconds.")]
        [Range(2f, 10f)] public float breathHoldSeconds = 6f;

        [Header("Aim")]
        [Tooltip("Multiplies the scope sway (1 = the standard ±0.6 mil).")]
        [Range(0.3f, 2f)] public float swayMultiplier = 0.8f;
        [Tooltip("Multiplies the level's wind speed.")]
        [Range(0f, 2f)] public float windMultiplier = 0.5f;
        [Tooltip("Show the wind on the HUD card (\"Wind 5 m/s →\"). Otherwise you read it from flags and steam.")]
        public bool windOnHud;

        [Header("Two targets")]
        [Tooltip("When one of two targets drops, the other freezes this many seconds before running (0 = runs at once).")]
        [Range(0f, 8f)] public float partnerHesitationSeconds;

        [Header("Focus")]
        [Tooltip("Use the level's Focus timer: when it runs out, or the target escapes, the contract ends. Off on Calm and Normal.")]
        public bool focusTimer;
    }
}
