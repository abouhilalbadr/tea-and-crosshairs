using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Audio;
using SniperGame.Core;
using SniperGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SniperGame.Tests
{
    /// <summary>Checks the step (h) sounds are hooked up: library filled, shot and impact played, volumes applied.</summary>
    public class SoundTests : InputTestFixture
    {
        Gamepad gamepad;

        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings or journal
            gamepad = InputSystem.AddDevice<Gamepad>();
        }

        public override void TearDown()
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            base.TearDown();
        }

        IEnumerator LoadRange()
        {
            SceneManager.LoadScene("ScopeTest");
            yield return null;
            yield return null;
        }

        static bool AnyVoicePlaying(AudioClip[] clips) =>
            Object.FindFirstObjectByType<SoundPlayer>().GetComponentsInChildren<AudioSource>()
                .Any(s => s.isPlaying && clips.Contains(s.clip));

        [UnityTest]
        public IEnumerator EverySoundSlot_IsFilled()
        {
            yield return LoadRange();
            var library = SoundPlayer.Library;
            Assert.IsNotNull(library, "The rig needs a SoundPlayer with a library");
            Assert.IsNotEmpty(library.shots);
            Assert.IsNotEmpty(library.bodyImpacts);
            Assert.IsNotEmpty(library.groundImpacts);
            foreach (var clip in new[] { library.echo, library.bolt, library.reload, library.breathIn, library.breathOut,
                         library.click, library.page, library.tag, library.townAmbience })
                Assert.IsNotNull(clip, "A sound slot is empty");
            Assert.IsNotNull(Object.FindFirstObjectByType<AmbienceLoop>(), "The scene should have town sounds");
        }

        [UnityTest]
        public IEnumerator Firing_PlaysTheShot_ThenTheImpact()
        {
            yield return LoadRange();
            var library = SoundPlayer.Library;
            var aim = Object.FindFirstObjectByType<AimController>();

            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.4f);
            aim.LookAt(GameObject.Find("Dummy 100 m").transform.Find("Body").position);
            yield return null;
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            yield return null;
            Assert.IsTrue(AnyVoicePlaying(library.shots), "The shot should be playing");

            // The bullet lands about 0.12 s later; its thud is queued to arrive 100 m / 343 m/s ≈ 0.3 s after that
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(AnyVoicePlaying(library.bodyImpacts), "The thud of the hit should be heard");
            Release(gamepad.leftTrigger);
        }

        [UnityTest]
        public IEnumerator VolumeSliders_MultiplyMasterAndCategory()
        {
            yield return LoadRange();
            var settings = SettingsStore.Active;
            settings.masterVolume = 0.5f;
            settings.effectsVolume = 0.5f;
            settings.ambienceVolume = 1f;
            Assert.AreEqual(0.25f, SoundPlayer.VolumeFor(SoundCategory.Effects), 0.0001f);
            Assert.AreEqual(0.5f, SoundPlayer.VolumeFor(SoundCategory.Ambience), 0.0001f);
        }
    }
}
