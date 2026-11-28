using UnityEngine;
using UnityEngine.SceneManagement;

namespace SniperGame.Core
{
    /// <summary>
    /// Moving between the safehouse and the levels, with a soft fade (SceneFade). Always unfreezes time and
    /// sound first, so leaving from the pause menu never carries the pause into the next scene.
    /// </summary>
    public static class SceneFlow
    {
        public const string Safehouse = "Safehouse";
        public const string Level1 = "L01_RooftopTraining";
        public const string Range = "ScopeTest";
        public const string Daily = "Daily_Street";

        /// <summary>True if the scene is in Build Settings (File > Build Profiles > Scene List).</summary>
        public static bool CanLoad(string scene) => Application.CanStreamedLevelBeLoaded(scene);

        public static void Load(string scene)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (Application.isPlaying) SceneFade.To(scene);
            else SceneManager.LoadScene(scene);
        }

        /// <summary>Back to the safehouse (or, if it isn't built yet, replay this scene).</summary>
        public static void GoHome() => Load(CanLoad(Safehouse) ? Safehouse : SceneManager.GetActiveScene().name);
    }
}
