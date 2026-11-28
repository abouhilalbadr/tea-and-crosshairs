using System;
using System.Collections;
using System.Collections.Generic;
using SniperGame.NPC;
using SniperGame.World;
using UnityEngine;
using UnityEngine.AI;

namespace SniperGame.Mission
{
    /// <summary>
    /// The street gags: little scenes in the street near the target, there to be spotted through the scope or the
    /// binoculars. They never touch the shot or the alert.
    ///  - A dog trots out of a doorway with a string of sausages and off through another; the nearest passer-by
    ///    runs after it, gives up half way, gets their breath back and goes on with their day.
    ///  - Where people carry umbrellas, one blows inside out; its owner stops, it pops back, they walk on.
    /// A gag waits until you are looking through glass at the target's part of the street, so you have a fair
    /// chance to see it; <see cref="Spotted"/> is raised only if it really was in your picture for a moment.
    /// The ComicDirector adds this for a contract whose moment is a street gag.
    /// </summary>
    public class StreetGags : MonoBehaviour
    {
        const string DogPath = "Comic/Dog";
        const float DogSpeed = 5f, ChaseSpeed = 3.6f;
        /// <summary>The main camera counts as "looking through glass" below this field of view (the scope and the binoculars zoom in).</summary>
        const float GlassFieldOfView = 30f;
        const float SeenSeconds = 0.6f;

        /// <summary>The gag was in the player's picture: the note's title and detail, and the journal's line.</summary>
        public event Action<string, string, string> Spotted;

        public bool IsPlaying { get; private set; }

        /// <summary>Tests and previews: as if the player had the gag in the scope all the time.</summary>
        public static bool AlwaysWatching;

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => AlwaysWatching = false;

        Camera view;
        float seen;

        /// <summary>Starts waiting for a good moment near this person (the target).</summary>
        public void Begin(NpcBrain near, float firstWait = -1f)
        {
            view = Camera.main;
            StartCoroutine(Run(near, firstWait >= 0f ? firstWait : UnityEngine.Random.Range(8f, 20f)));
        }

        IEnumerator Run(NpcBrain near, float firstWait)
        {
            yield return new WaitForSeconds(firstWait);
            for (float waited = 0f; waited < 300f; waited += 0.5f)
            {
                if (near == null || view == null) yield break;
                if (near.IsActiveInTown && AlertIsCalm && LookingAt(near.BodyCentre, 0.3f))
                {
                    var owner = UnityEngine.Random.value < 0.5f ? UmbrellaOwnerNear(near) : null;
                    if (owner != null) { yield return Play(UmbrellaFlip(owner)); yield break; }
                    if (TryPlanDog(near, out var way)) { yield return Play(DogAndSausages(way)); yield break; }
                }
                yield return new WaitForSeconds(0.5f);
            }
        }

        IEnumerator Play(IEnumerator gag)
        {
            IsPlaying = true;
            yield return gag;
            IsPlaying = false;
        }

        static bool AlertIsCalm => AlertManager.Current == null || AlertManager.Current.State == AlertState.Calm;

        /// <summary>True when the player is looking through the scope or binoculars and this point is in the picture, <paramref name="margin"/> in from its edges.</summary>
        bool LookingAt(Vector3 point, float margin)
        {
            if (AlwaysWatching) return true;
            if (view == null || !view.enabled || view.fieldOfView > GlassFieldOfView) return false;
            Vector3 p = view.WorldToViewportPoint(point);
            return p.z > 0f && p.x > margin && p.x < 1f - margin && p.y > margin && p.y < 1f - margin;
        }

        void Watch(Vector3 actor)
        {
            if (LookingAt(actor, 0.05f)) seen += Time.deltaTime;
        }

        // ---------- The dog ----------

        /// <summary>A way for the dog from one doorway to another that passes near this person.</summary>
        static bool TryPlanDog(NpcBrain near, out List<Vector3> way)
        {
            way = null;
            var doors = FindObjectsByType<NpcExit>(FindObjectsSortMode.None);
            float best = 16f; // the way must come at least this near to him
            var path = new NavMeshPath();
            foreach (var from in doors)
                foreach (var to in doors)
                {
                    if (from == to || Vector3.Distance(from.transform.position, to.transform.position) < 12f) continue;
                    if (!NavMesh.SamplePosition(from.transform.position, out var a, 2f, NavMesh.AllAreas) || !NavMesh.SamplePosition(to.transform.position, out var b, 2f, NavMesh.AllAreas)) continue;
                    if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                    float length = 0f, nearest = float.MaxValue;
                    var corners = path.corners;
                    for (int i = 1; i < corners.Length; i++)
                    {
                        length += Vector3.Distance(corners[i - 1], corners[i]);
                        nearest = Mathf.Min(nearest, DistanceToSegment(near.transform.position, corners[i - 1], corners[i]));
                    }
                    if (length > 90f || nearest >= best || nearest < 2f) continue; // not through his legs either
                    best = nearest;
                    way = new List<Vector3>(corners);
                }
            return way != null;
        }

        /// <summary>A passer-by with nothing better to do, within a few steps of the dog as it goes by.</summary>
        static NpcBrain SomeoneBy(Vector3 dog)
        {
            NpcBrain best = null;
            float nearest = 4.5f;
            foreach (var npc in NpcBrain.All)
            {
                if (!npc.IsPasserBy || npc.IsSitting || npc.IsChatting || (npc.State != NpcState.Patrol && npc.State != NpcState.Idle)) continue;
                float d = Vector3.Distance(npc.transform.position, dog);
                if (d < nearest) { nearest = d; best = npc; }
            }
            return best;
        }

        static float DistanceToSegment(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(point - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector3.Distance(point, a + ab * t);
        }

        IEnumerator DogAndSausages(List<Vector3> way)
        {
            NpcBrain chaser = null;
            var prefab = Resources.Load<GameObject>(DogPath);
            if (prefab == null) yield break;
            var dog = Instantiate(prefab, way[0], Quaternion.LookRotation(Flat(way[1] - way[0]))).GetComponent<TrottingDog>();
            dog.Speed = DogSpeed;

            float total = 0f;
            for (int i = 1; i < way.Count; i++) total += Vector3.Distance(way[i - 1], way[i]);
            float run = 0f, noticedAt = 0f;
            bool chasing = false, running = false, winded = false;
            CharacterModel chaserBody = null;

            while (run < total)
            {
                run += DogSpeed * Time.deltaTime;
                Vector3 at = PointAlong(way, run, out Vector3 heading);
                dog.transform.position = at;
                if (heading.sqrMagnitude > 0.001f)
                    dog.transform.rotation = Quaternion.Slerp(dog.transform.rotation, Quaternion.LookRotation(heading), 1f - Mathf.Exp(-10f * Time.deltaTime));
                Watch(at + Vector3.up * 0.3f);

                // "Hey!" The first passer-by it trots past turns to look, and half a second later gives chase
                if (!chasing && run > 3f && run < total * 0.6f)
                {
                    chaser = SomeoneBy(at);
                    if (chaser != null && chaser.StopToLookAt(at, 40f))
                    {
                        chasing = true;
                        noticedAt = Time.time;
                        chaserBody = chaser.GetComponent<CharacterModel>();
                    }
                }
                if (chasing && !running && Time.time > noticedAt + 0.5f)
                    running = chaser.HurryTo(PointAlong(way, Mathf.Min(run + 11f, total - 2f), out _), ChaseSpeed);
                if (running && !winded && chaser.ErrandDone) winded = true;
                // Out of breath: hands on knees, watching it go
                if (winded && chaserBody != null) chaserBody.Stoop = Mathf.MoveTowards(chaserBody.Stoop, 0.3f, Time.deltaTime * 1.5f);
                yield return null;
            }
            Destroy(dog.gameObject);

            if (chasing)
            {
                while (!chaser.ErrandDone) yield return null;
                if (chaserBody != null)
                {
                    for (float t = 0f; t < 2f; t += Time.deltaTime) { chaserBody.Stoop = Mathf.MoveTowards(chaserBody.Stoop, 0.3f, Time.deltaTime * 1.5f); yield return null; }
                    while (chaserBody.Stoop > 0f) { chaserBody.Stoop = Mathf.MoveTowards(chaserBody.Stoop, 0f, Time.deltaTime * 1.2f); yield return null; }
                }
                chaser.CarryOn();
            }
            if (seen >= SeenSeconds)
                Spotted?.Invoke("Spotted · a dog with a string of sausages", "Somebody's lunch is getting away. A new line in your journal.",
                    "A dog made off with a string of sausages. Nobody caught it.");
        }

        static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up).sqrMagnitude > 0.0001f ? Vector3.ProjectOnPlane(v, Vector3.up) : Vector3.forward;

        /// <summary>The point <paramref name="distance"/> metres along a way of corners, and which way it runs there.</summary>
        static Vector3 PointAlong(List<Vector3> way, float distance, out Vector3 heading)
        {
            for (int i = 1; i < way.Count; i++)
            {
                float leg = Vector3.Distance(way[i - 1], way[i]);
                if (distance <= leg || i == way.Count - 1)
                {
                    heading = Flat(way[i] - way[i - 1]);
                    return Vector3.Lerp(way[i - 1], way[i], leg > 0.001f ? Mathf.Clamp01(distance / leg) : 1f);
                }
                distance -= leg;
            }
            heading = Vector3.forward;
            return way[way.Count - 1];
        }

        // ---------- The umbrella ----------

        static NpcBrain UmbrellaOwnerNear(NpcBrain near)
        {
            NpcBrain best = null;
            float nearest = 25f;
            foreach (var npc in NpcBrain.All)
            {
                if (!npc.IsPasserBy || (npc.State != NpcState.Patrol && npc.State != NpcState.Idle)) continue;
                var body = npc.GetComponent<CharacterModel>();
                if (body == null || body.OpenUmbrella == null) continue;
                float d = Vector3.Distance(npc.transform.position, near.transform.position);
                if (d < nearest) { nearest = d; best = npc; }
            }
            return best;
        }

        IEnumerator UmbrellaFlip(NpcBrain owner)
        {
            var umbrella = owner.GetComponent<CharacterModel>().OpenUmbrella;
            var canopy = umbrella != null ? umbrella.Find("Canopy (model)") : null;
            if (canopy == null || !owner.StopToLookAt(owner.transform.position + owner.transform.forward * 2f + Vector3.up * 2.5f, 20f)) yield break;

            Vector3 open = canopy.localScale;
            Vector3 insideOut = new Vector3(open.x * 0.85f, -open.y * 0.75f, open.z * 0.85f);
            // Whoosh, inside out; a struggle; and with a pop it is an umbrella again
            for (float t = 0f; t < 3.4f; t += Time.deltaTime)
            {
                float flip = t < 2.8f ? Mathf.Clamp01(t / 0.18f) : 1f - Mathf.Clamp01((t - 2.8f) / 0.12f);
                canopy.localScale = Vector3.Lerp(open, insideOut, Mathf.SmoothStep(0f, 1f, flip));
                canopy.localRotation = Quaternion.Euler(Mathf.Sin(t * 17f) * 7f * flip, 0f, Mathf.Sin(t * 13f) * 9f * flip);
                Watch(canopy.position);
                yield return null;
            }
            canopy.localScale = open;
            canopy.localRotation = Quaternion.identity;
            owner.CarryOn();
            if (seen >= SeenSeconds)
                Spotted?.Invoke("Spotted · an umbrella blown inside out", "The wind had a go. The umbrella won. A new line in your journal.",
                    "Someone's umbrella blew inside out, and popped back again.");
        }
    }
}
