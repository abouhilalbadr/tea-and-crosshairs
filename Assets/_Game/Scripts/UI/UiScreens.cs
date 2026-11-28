using System;
using System.Collections.Generic;
using UnityEngine;

namespace SniperGame.UI
{
    /// <summary>Keeps track of which menu screens are open (dossier, pause, journal).</summary>
    public static class UiScreens
    {
        static readonly HashSet<object> open = new HashSet<object>();

        /// <summary>True while any menu is open: gameplay input is off and the mouse is free.</summary>
        public static bool AnyOpen => open.Count > 0;

        /// <summary>
        /// The frame a screen last closed. The key that closed it (Esc, B) must not also count as "open
        /// something" in that same frame, or Esc would close Settings and open it again at once.
        /// </summary>
        public static int LastClosedFrame { get; private set; } = -1;

        /// <summary>True in the frame a screen closed (so that key press is used up).</summary>
        public static bool JustClosed => LastClosedFrame == Time.frameCount;

        public static event Action Changed;

        /// <summary>Raised when a screen opens (the page sound listens).</summary>
        public static event Action ScreenOpened;

        public static void Opened(object screen)
        {
            if (!open.Add(screen)) return;
            ScreenOpened?.Invoke();
            Changed?.Invoke();
        }

        public static void Closed(object screen)
        {
            if (!open.Remove(screen)) return;
            LastClosedFrame = Time.frameCount;
            Changed?.Invoke();
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            open.Clear();
            LastClosedFrame = -1;
            Changed = null;
            ScreenOpened = null;
        }
    }
}
