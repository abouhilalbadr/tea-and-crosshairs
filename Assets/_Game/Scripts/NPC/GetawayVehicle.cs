using SniperGame.Mission;
using UnityEngine;

namespace SniperGame.NPC
{
    /// <summary>
    /// The target's getaway: the speedboat at the jetty (Harbor Docks) or the car at the hotel's front
    /// steps (Grand Hotel). When the target reaches it, it pulls away and disappears into the distance
    /// (a boat skips over the waves as it goes). Once the town has calmed down it's back in its place,
    /// ready for his next round.
    /// </summary>
    public class GetawayVehicle : MonoBehaviour
    {
        [Tooltip("Which way it leaves (flat, world space).")]
        [SerializeField] Vector3 awayDirection = new Vector3(-0.3f, 0f, 1f);
        [SerializeField] float topSpeed = 16f;
        [Tooltip("Seconds to reach top speed.")]
        [SerializeField] float pickUpSeconds = 3f;
        [Tooltip("Hidden once it's this far away (m).")]
        [SerializeField] float goneDistance = 500f;
        [Tooltip("Skip over the waves (boats).")]
        [SerializeField] bool bob = true;

        Vector3 home;
        Quaternion homeRotation;
        bool leaving;
        float speed;
        Renderer[] renderers;

        /// <summary>True from the moment it sets off until it's back in its place.</summary>
        public bool IsLeaving => leaving;

        /// <summary>How far it has gone (m).</summary>
        public float DistanceOut => Vector3.Distance(transform.position, home);

        void Awake()
        {
            home = transform.position;
            homeRotation = transform.rotation;
            renderers = GetComponentsInChildren<Renderer>(true);
        }

        void OnEnable()
        {
            AlertManager.TargetGotAway += SetOff;
            AlertManager.TownCalmed += ComeBack;
        }

        void OnDisable()
        {
            AlertManager.TargetGotAway -= SetOff;
            AlertManager.TownCalmed -= ComeBack;
        }

        /// <summary>He's aboard: off it goes.</summary>
        public void SetOff()
        {
            leaving = true;
            speed = 0f;
            var flat = new Vector3(awayDirection.x, 0f, awayDirection.z).normalized;
            transform.rotation = Quaternion.LookRotation(flat);
        }

        void ComeBack()
        {
            leaving = false;
            transform.SetPositionAndRotation(home, homeRotation);
            foreach (var r in renderers) r.enabled = true;
        }

        void Update()
        {
            if (!leaving || DistanceOut >= goneDistance) return;
            speed = Mathf.MoveTowards(speed, topSpeed, topSpeed / Mathf.Max(0.1f, pickUpSeconds) * Time.deltaTime);
            var position = transform.position + transform.forward * speed * Time.deltaTime;
            if (bob) position.y = home.y + Mathf.Sin(Time.time * 5f) * 0.12f * (speed / topSpeed);
            transform.position = position;

            if (DistanceOut >= goneDistance)
                foreach (var r in renderers) r.enabled = false; // out of sight
        }
    }
}
