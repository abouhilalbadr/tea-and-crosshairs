using NUnit.Framework;
using SniperGame.Combat;
using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.Tests
{
    /// <summary>Checks bullet flight: zeroing, drop and flight time growing with distance, drag and wind.</summary>
    public class BallisticsMathTests
    {
        BallisticsProfile profile;

        [SetUp]
        public void CreateProfile() => profile = ScriptableObject.CreateInstance<BallisticsProfile>();

        [TearDown]
        public void DestroyProfile() => Object.DestroyImmediate(profile);

        [Test]
        public void ZeroedRifle_LandsOnTheCrosshairAt100m()
        {
            float zero = BallisticsMath.ZeroElevation(profile);
            Assert.Greater(zero, 0f, "The barrel should point slightly up");
            Assert.AreEqual(0f, BallisticsMath.Flight(profile, zero, 100f).height, 0.005f);
        }

        [Test]
        public void Drop_And_FlightTime_GrowWithDistance()
        {
            float zero = BallisticsMath.ZeroElevation(profile);
            var at200 = BallisticsMath.Flight(profile, zero, 200f);
            var at300 = BallisticsMath.Flight(profile, zero, 300f);
            var at500 = BallisticsMath.Flight(profile, zero, 500f);

            Assert.Less(at300.height, at200.height);
            Assert.Less(at500.height, at300.height);
            Assert.Greater(at300.time, at200.time);
            Assert.Greater(at500.time, at300.time);
        }

        [Test]
        public void Numbers_AreCloseToTheDesignTable()
        {
            // Design doc (no drag): 300 m = 0.35 s and 41 cm low. Drag makes both a little bigger.
            float zero = BallisticsMath.ZeroElevation(profile);
            var at300 = BallisticsMath.Flight(profile, zero, 300f);
            Assert.That(at300.time, Is.InRange(0.35f, 0.42f));
            Assert.That(-at300.height, Is.InRange(0.40f, 0.55f));

            // Aiming straight at a head (25 cm) from 300 m misses it: the Level 1 lesson
            Assert.Greater(-at300.height, 0.125f);
        }

        [Test]
        public void WithoutDrag_FlightTimeIsDistanceOverSpeed()
        {
            profile.dragPerMetre = 0f;
            var at200 = BallisticsMath.Flight(profile, 0f, 200f);
            Assert.AreEqual(200f / 850f, at200.time, 0.001f);
        }

        [Test]
        public void Crosswind_PushesTheBulletDownwind()
        {
            float zero = BallisticsMath.ZeroElevation(profile);
            float drift = BallisticsMath.WindDrift(profile, zero, 300f, 5f);
            Assert.That(drift, Is.InRange(0.05f, 0.4f), "5 m/s from the left should push a 300 m shot a hand's width or so");
            Assert.AreEqual(0f, BallisticsMath.WindDrift(profile, zero, 300f, 0f), 0.0001f);
        }

        /// <summary>A walker-sized box 200 m away, crossing at 3 m/s; returns the shot aimed where he'll be.</summary>
        static (GameObject walker, MovingBody[] movers, BulletState shot, Vector3 lead) LedShot(BallisticsProfile profile)
        {
            var walker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            walker.transform.position = new Vector3(0f, 0f, 200f);
            walker.transform.localScale = new Vector3(0.5f, 1.8f, 0.5f);
            Physics.SyncTransforms();

            var velocity = new Vector3(3f, 0f, 0f);
            float time = BallisticsMath.Flight(profile, 0f, 200f).time;
            var lead = new Vector3(velocity.x * time, 0f, 200f); // about 0.7 m ahead of him
            var movers = new[] { new MovingBody { Parts = new[] { walker.GetComponent<Collider>() }, Velocity = velocity } };
            return (walker, movers, new BulletState { Velocity = lead.normalized * profile.muzzleSpeed }, lead);
        }

        [Test]
        public void TraceMoving_MeetsAWalker_WhereTheShotWasLed()
        {
            var (walker, movers, shot, lead) = LedShot(profile);
            try
            {
                Assert.IsFalse(BallisticsMath.Trace(shot, profile, 0.02f, ~0, out _), "Against where he stands now, the led shot passes in front of him");
                Assert.IsTrue(BallisticsMath.TraceMoving(shot, profile, 0.02f, ~0, movers, out var hit, out _), "He walks into it");
                Assert.AreSame(walker.GetComponent<Collider>(), hit.collider);
                Assert.AreEqual(lead.x, hit.point.x, 0.3f, "Met where he'll be, not where he was");
            }
            finally { Object.DestroyImmediate(walker); }
        }

        [Test]
        public void TraceMoving_AWalkersOldSpot_DoesNotStopTheShot()
        {
            var (walker, movers, _, _) = LedShot(profile);
            try
            {
                // Aimed where he stands now: by the time it arrives he has walked on
                var atHimNow = new BulletState { Velocity = Vector3.forward * profile.muzzleSpeed };
                Assert.IsTrue(BallisticsMath.Trace(atHimNow, profile, 0.02f, ~0, out _));
                Assert.IsFalse(BallisticsMath.TraceMoving(atHimNow, profile, 0.02f, ~0, movers, out _, out _));

                // Standing still (no movers), it's the same as Trace
                Assert.IsTrue(BallisticsMath.TraceMoving(atHimNow, profile, 0.02f, ~0, new MovingBody[0], out var still, out _));
                Assert.AreEqual(199.75f, still.point.z, 0.05f);
            }
            finally { Object.DestroyImmediate(walker); }
        }

        [Test]
        public void Damage_PerRegion_MatchesTheDesign()
        {
            Assert.AreEqual(400f, profile.DamageFor(HitboxRegion.Head));
            Assert.AreEqual(120f, profile.DamageFor(HitboxRegion.Torso));
            Assert.AreEqual(45f, profile.DamageFor(HitboxRegion.Limb));
        }
    }
}
