using System;
using SniperGame.Audio;
using SniperGame.Mission;
using SniperGame.NPC;
using UnityEngine;

namespace SniperGame.Combat
{
    /// <summary>
    /// A window pane. The first bullet through it shatters it: the bullet slows a little and is knocked
    /// slightly off course (so a shot through glass is never quite where you aimed), the crash is heard,
    /// people nearby turn to look, and the alert goes up. After that the frame is empty and later shots
    /// fly clean. Panes sit on the Ignore Raycast layer, so people and the rangefinder see through them;
    /// only bullets stop for them.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class GlassPane : MonoBehaviour
    {
        /// <summary>The layer panes live on (Unity's built-in Ignore Raycast).</summary>
        public const int Layer = 2;

        /// <summary>Layers for "can I see it?" checks: everything except glass.</summary>
        public const int SeeThroughMask = ~(1 << Layer);

        [Tooltip("The bullet keeps this share of its speed.")]
        [SerializeField, Range(0.5f, 1f)] float keepSpeed = 0.85f;
        [Tooltip("The most the bullet is knocked off course, in degrees.")]
        [SerializeField, Range(0f, 5f)] float maxDeflection = 1.2f;
        [SerializeField] float alertRaised = 20f;
        [Tooltip("People this close (m) turn to look at the crash.")]
        [SerializeField] float noticeRadius = 25f;
        [SerializeField] int shardCount = 14;

        /// <summary>Raised when any pane shatters (challenges listen: "No glass broken").</summary>
        public static event Action<GlassPane> AnyBroken;

        public bool IsBroken { get; private set; }

        void Reset() => gameObject.layer = Layer;

        /// <summary>
        /// A bullet hit the pane: shatter it and return the bullet's new velocity (a little slower, a
        /// little off course). A broken pane changes nothing.
        /// </summary>
        public Vector3 Shatter(Vector3 point, Vector3 velocity)
        {
            if (IsBroken) return velocity;
            IsBroken = true;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;

            Shards(point, velocity.normalized);
            Crash(point);
            AlertManager.Current?.Raise(alertRaised, point);
            foreach (var npc in NpcBrain.All)
                if (npc.IsActiveInTown && Vector3.Distance(npc.transform.position, point) <= noticeRadius)
                    npc.OnHeardShot(point);
            AnyBroken?.Invoke(this);

            // A random nudge sideways or up/down, up to maxDeflection
            Vector3 direction = velocity.normalized;
            Vector3 side = Vector3.Cross(direction, UnityEngine.Random.onUnitSphere).normalized;
            Vector3 nudged = Quaternion.AngleAxis(UnityEngine.Random.Range(0f, maxDeflection), side) * direction;
            return nudged * velocity.magnitude * keepSpeed;
        }

        void Crash(Vector3 point)
        {
            var clip = SoundPlayer.Library != null ? SoundPlayer.Library.glassBreak : null;
            var listener = Camera.main != null ? Camera.main.transform.position : point;
            float distance = Vector3.Distance(listener, point);
            float far = Mathf.Clamp01(distance / 400f);
            SoundPlayer.Play(clip, SoundCategory.Effects, volume: Mathf.Lerp(0.9f, 0.4f, far),
                delay: distance / AlertManager.SpeedOfSound, muffle: Mathf.Lerp(0f, 0.6f, far), pitchJitter: 0.06f);
        }

        /// <summary>A little burst of glittering shards that fall away (no colliders, gone in a few seconds).</summary>
        void Shards(Vector3 point, Vector3 direction)
        {
            var material = GetComponentInChildren<Renderer>(true)?.sharedMaterial;
            for (int i = 0; i < shardCount; i++)
            {
                var shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = "Glass Shard";
                Destroy(shard.GetComponent<Collider>());
                shard.transform.position = point + UnityEngine.Random.insideUnitSphere * 0.4f;
                shard.transform.rotation = UnityEngine.Random.rotation;
                shard.transform.localScale = new Vector3(UnityEngine.Random.Range(0.05f, 0.18f), UnityEngine.Random.Range(0.05f, 0.25f), 0.01f);
                if (material != null) shard.GetComponent<Renderer>().sharedMaterial = material;
                var body = shard.AddComponent<Rigidbody>();
                body.linearVelocity = direction * UnityEngine.Random.Range(0.5f, 2.5f) + UnityEngine.Random.insideUnitSphere;
                body.angularVelocity = UnityEngine.Random.insideUnitSphere * 8f;
                Destroy(shard, 3f);
            }
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => AnyBroken = null;
    }
}
