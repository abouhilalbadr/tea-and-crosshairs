using SniperGame.Core;
using UnityEngine;

namespace SniperGame.UI
{
    /// <summary>
    /// While a menu is open: gameplay input off (only Pause still works) and the mouse pointer free.
    /// While playing: gameplay on and the mouse captured. If the mouse gets released (Alt+Tab),
    /// a click in the game captures it again (the rifle only fires when scoped, so that click is safe).
    /// </summary>
    public class GameplayGate : MonoBehaviour
    {
        bool? applied;

        void Update()
        {
            var input = GameServices.PlayerInput;
            if (input == null) return;

            bool playing = !UiScreens.AnyOpen;
            if (applied != playing)
            {
                applied = playing;
                input.SetGameplayEnabled(playing);
                LockCursor(playing);
                if (!playing) GameServices.Haptics.StopAll();
            }
            else if (playing && Cursor.lockState != CursorLockMode.Locked && input.FirePressed)
            {
                LockCursor(true);
            }
        }

        static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void OnDisable() => LockCursor(false);
    }
}
