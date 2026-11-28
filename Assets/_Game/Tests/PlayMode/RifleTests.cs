using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Combat;
using SniperGame.Input;
using SniperGame.Player;
using SniperGame.UI;
using SniperGame.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SniperGame.Tests
{
    /// <summary>
    /// Loads the ScopeTest range with a simulated controller and fires real bullets at the dummies:
    /// hit regions, kill vs wound, ammo, bolt cycle, reload and the bullet-cam.
    /// </summary>
    public class RifleTests : InputTestFixture
    {
        Gamepad gamepad;
        AimController aim;
        RifleController rifle;
        BulletCam bulletCam;
        ShotReport? lastReport;
        ControlSettings settings;
        bool bulletCamWas;

        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings or journal
            gamepad = InputSystem.AddDevice<Gamepad>();
            Projectile.Landed += Remember;
        }

        public override void TearDown()
        {
            Projectile.Landed -= Remember;
            if (settings != null) settings.bulletCam = bulletCamWas; // it's a shared asset: put it back
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            Time.timeScale = 1f;
            base.TearDown();
        }

        void Remember(ShotReport report) => lastReport = report;

        /// <summary>What the bullet hit, for failure messages.</summary>
        static string Describe(ShotReport r) =>
            $"hit {(r.Collider ? r.Collider.name : "nothing")} on {(r.Collider && r.Collider.transform.parent ? r.Collider.transform.parent.name : "-")}, " +
            $"health {(r.Hitbox && r.Hitbox.Health ? $"{r.Hitbox.Health.Current}" : "missing")}, scene '{(r.Collider ? r.Collider.gameObject.scene.name : "-")}', at {r.Distance:0.0} m";

        IEnumerator LoadRange(bool bulletCamOn = false)
        {
            SceneManager.LoadScene("ScopeTest");
            yield return null;
            yield return null;
            aim = Object.FindFirstObjectByType<AimController>();
            rifle = aim.GetComponent<RifleController>();
            bulletCam = aim.GetComponent<BulletCam>();
            settings = Object.FindFirstObjectByType<PcPlayerInput>().Settings;
            bulletCamWas = settings.bulletCam;
            settings.bulletCam = bulletCamOn;
            lastReport = null;
        }

        Vector3 Part(string dummy, string part) => GameObject.Find(dummy).transform.Find(part).position;

        Health HealthOf(string dummy) => GameObject.Find(dummy).GetComponent<Health>();

        /// <summary>Raise the scope, aim at a point, fire once and wait for the bullet to land.</summary>
        IEnumerator ShootAt(Vector3 point)
        {
            Press(gamepad.leftTrigger);
            yield return new WaitForSecondsRealtime(0.4f);
            aim.LookAt(point);
            yield return null;
            yield return null;
            lastReport = null;
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);

            float waited = 0f;
            while (lastReport == null && waited < 3f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsNotNull(lastReport, "The bullet never landed");
        }

        [UnityTest]
        public IEnumerator BodyShot_At150m_DropsTheDummy()
        {
            yield return LoadRange();
            yield return ShootAt(Part("Dummy 150 m", "Body"));

            var report = lastReport.Value;
            Assert.IsTrue(report.HitPerson);
            Assert.AreEqual(HitboxRegion.Torso, report.Hitbox.Region);
            Assert.AreEqual(DamageOutcome.Killed, report.Outcome);
            Assert.IsTrue(HealthOf("Dummy 150 m").IsDead);
            Assert.AreEqual(150f, report.Distance, 2f);
            Assert.That(report.FlightTime, Is.InRange(0.15f, 0.22f), "150 m at 850 m/s takes about 0.18 s");
            Assert.AreEqual("Body · 150 m · down", ShotFeedback.Describe(report));
        }

        [UnityTest]
        public IEnumerator HeadShot_At100m_IsAHeadHit()
        {
            yield return LoadRange();
            yield return ShootAt(Part("Dummy 100 m", "Head"));
            Assert.AreEqual(HitboxRegion.Head, lastReport.Value.Hitbox.Region);
            Assert.AreEqual(DamageOutcome.Killed, lastReport.Value.Outcome);
        }

        [UnityTest]
        public IEnumerator LegShot_OnlyWounds()
        {
            yield return LoadRange();
            yield return ShootAt(Part("Dummy 100 m", "Left Leg"));
            Assert.AreEqual(HitboxRegion.Limb, lastReport.Value.Hitbox.Region);
            Assert.AreEqual(DamageOutcome.Wounded, lastReport.Value.Outcome);
            Assert.AreEqual(55f, HealthOf("Dummy 100 m").Current, 0.01f);
        }

        [UnityTest]
        public IEnumerator SideOn_ArmOverTheChest_StillCountsAsABodyShot()
        {
            yield return LoadRange();
            var dummy = GameObject.Find("Dummy 100 m").transform;
            dummy.rotation = Quaternion.Euler(0f, 90f, 0f); // side-on: the near arm covers the chest
            yield return new WaitForFixedUpdate();

            yield return ShootAt(Part("Dummy 100 m", "Body"));
            Assert.AreEqual(HitboxRegion.Torso, lastReport.Value.Hitbox.Region, Describe(lastReport.Value));
            Assert.AreEqual(DamageOutcome.Killed, lastReport.Value.Outcome);
        }

        [UnityTest]
        public IEnumerator AimingAtTheHeadAt300m_DropsBelowIt()
        {
            // The first lesson of Level 1: at 300 m the bullet falls about 45 cm, so hold over
            yield return LoadRange();
            Vector3 head = Part("Dummy 300 m", "Head");
            yield return ShootAt(head);
            Assert.Less(lastReport.Value.Point.y, head.y - 0.3f, "The bullet should land well below the head");
        }

        [UnityTest]
        public IEnumerator Firing_UsesARound_AndWaitsForTheBolt()
        {
            yield return LoadRange();
            yield return ShootAt(Part("Dummy 220 m", "Body"));
            Assert.AreEqual(4, rifle.InMagazine);

            // Still cycling the bolt (1.2 s): a second press does nothing
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            yield return null;
            Assert.AreEqual(4, rifle.InMagazine);

            yield return new WaitForSeconds(1.3f);
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            yield return null;
            Assert.AreEqual(3, rifle.InMagazine);
        }

        [UnityTest]
        public IEnumerator Reload_RefillsTheMagazineAfter3Seconds()
        {
            yield return LoadRange();
            yield return ShootAt(Part("Dummy 220 m", "Body"));
            Assert.AreEqual(4, rifle.InMagazine);

            Press(gamepad.buttonWest);
            yield return null;
            Release(gamepad.buttonWest);
            yield return null;
            Assert.IsTrue(rifle.IsReloading);

            yield return new WaitForSeconds(3.1f);
            Assert.IsFalse(rifle.IsReloading);
            Assert.AreEqual(5, rifle.InMagazine);
        }

        [UnityTest]
        public IEnumerator Reload_HudRoundsSlideBackInOneByOne()
        {
            yield return LoadRange();
            yield return ShootAt(Part("Dummy 220 m", "Body"));
            yield return new WaitForSeconds(1.3f);
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            yield return null;
            Assert.AreEqual(3, rifle.InMagazine);

            var hud = Object.FindFirstObjectByType<HudCard>();
            var pips = Enumerable.Range(1, 5)
                .Select(i => hud.GetComponentsInChildren<UnityEngine.UI.Graphic>(true).First(g => g.name == $"Round {i}"))
                .ToArray();
            // Brass (loaded) has much less green than the faded paper of an empty slot
            bool Loaded(int index) => pips[index].color.g < 0.62f;

            Press(gamepad.buttonWest);
            yield return null;
            Release(gamepad.buttonWest);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(rifle.IsReloading);
            Assert.IsTrue(Loaded(2), "The rounds still in the magazine stay");
            Assert.IsFalse(Loaded(3) || Loaded(4), "Nothing loaded yet");

            yield return new WaitForSeconds(1.5f); // 2.0 s in
            Assert.IsTrue(Loaded(3), "First round in");
            Assert.IsFalse(Loaded(4));

            yield return new WaitForSeconds(0.85f); // 2.85 s in
            Assert.IsTrue(rifle.IsReloading);
            Assert.IsTrue(Loaded(4), "Second round in just before the reload ends");

            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(5, rifle.InMagazine);
            Assert.IsTrue(Enumerable.Range(0, 5).All(Loaded));
        }

        [UnityTest]
        public IEnumerator Fire_WithoutScope_DoesNothing()
        {
            yield return LoadRange();
            aim.LookAt(Part("Dummy 150 m", "Body"));
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(5, rifle.InMagazine);
            Assert.IsNull(lastReport);
        }

        [UnityTest]
        public IEnumerator BulletCam_PlaysInSlowMotion_OnALongKill()
        {
            yield return LoadRange(bulletCamOn: true);
            Press(gamepad.leftTrigger);
            yield return new WaitForSecondsRealtime(0.4f);
            aim.LookAt(Part("Dummy 220 m", "Body"));
            yield return null;
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            // It decides a frame after the shot (to see who is walking), so allow a few frames
            for (int i = 0; i < 5 && !bulletCam.IsPlaying; i++) yield return null;

            Assert.IsTrue(bulletCam.IsPlaying, "220 m body shot = kill over 150 m: bullet-cam should play");
            Assert.Less(Time.timeScale, 0.5f, "The ride should be in slow motion");

            float waited = 0f;
            while (bulletCam.IsPlaying && waited < 8f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsFalse(bulletCam.IsPlaying);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(HealthOf("Dummy 220 m").IsDead);
            Assert.IsFalse(aim.Locked);
        }

        [UnityTest]
        public IEnumerator BulletCam_PlaysOnASideOnBodyShot_ThroughTheArm()
        {
            // Found recording the trailer: the bullet counted arm-over-chest as a body shot, the bullet cam's
            // prediction didn't, so a side-on kill played no ride
            yield return LoadRange(bulletCamOn: true);
            var dummy = GameObject.Find("Dummy 220 m").transform;
            dummy.rotation = Quaternion.Euler(0f, 90f, 0f); // side-on: the near arm covers the chest
            yield return new WaitForFixedUpdate();

            Press(gamepad.leftTrigger);
            yield return new WaitForSecondsRealtime(0.4f);
            aim.LookAt(Part("Dummy 220 m", "Body"));
            yield return null;
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            bool played = false;
            for (int i = 0; i < 10 && !played; i++)
            {
                played = bulletCam.IsPlaying;
                yield return null;
            }
            Assert.IsTrue(played, "A side-on body shot at 220 m is a kill: the ride should play");

            float waited = 0f;
            while (bulletCam.IsPlaying && waited < 8f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsTrue(HealthOf("Dummy 220 m").IsDead);
        }

        [UnityTest]
        public IEnumerator BulletCam_SwitchedOff_DoesNotPlay()
        {
            yield return LoadRange(bulletCamOn: false);
            yield return ShootAt(Part("Dummy 220 m", "Body"));
            Assert.IsFalse(bulletCam.IsPlaying);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(DamageOutcome.Killed, lastReport.Value.Outcome, Describe(lastReport.Value));
        }

        [UnityTest]
        public IEnumerator BulletCam_SkipsShortShots()
        {
            yield return LoadRange(bulletCamOn: true);
            yield return ShootAt(Part("Dummy 100 m", "Body"));
            Assert.IsFalse(bulletCam.IsPlaying, "100 m is under the 150 m bullet-cam distance");
        }
    }
}
