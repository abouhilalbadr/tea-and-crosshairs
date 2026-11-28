using System.Collections;
using SniperGame.Audio;
using SniperGame.Combat;
using UnityEngine;

namespace SniperGame.NPC
{
    /// <summary>
    /// The stylised, no-blood "drop". A person with a character model collapses: the knees buckle and they fall
    /// backwards onto their back (CharacterModel's Fall clip), and a soft thud plays as they land. Their invisible
    /// hitbox blocks tip over the same way at the same pace, so a body lies where it's drawn and the sight checks
    /// still find it lying down. Anything without a model (range dummies, a person riding in a car) tips over
    /// stiffly in the direction the bullet travelled, as before. Range dummies can pop back up after a while.
    /// Put it on the same object as Health (the feet are the pivot).
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class DropOnDeath : MonoBehaviour
    {
        [SerializeField] float fallSeconds = 0.45f;
        [Tooltip("0 = stay down. Range dummies use a few seconds so you can keep practising.")]
        [SerializeField] float standUpAfterSeconds;
        [SerializeField] float standUpSeconds = 0.8f;

        // The collapse clip, from its start point: still for a beat, then down on the back by about 0.9 s
        const float CollapseDelay = 0.1f;
        const float CollapseSeconds = 0.8f;

        Health health;
        CharacterModel character;
        Quaternion upright;
        // While collapsing, the model keeps this pose in the world (the clip does the falling, not the tipping)
        Transform heldModel;
        Vector3 heldPosition;
        Quaternion heldRotation;

        void Awake()
        {
            health = GetComponent<Health>();
            character = GetComponent<CharacterModel>();
        }

        void OnEnable() => health.Died += OnDied;
        void OnDisable() => health.Died -= OnDied;

        void OnDied(Health _, DamageInfo info)
        {
            StopAllCoroutines();
            upright = transform.rotation; // people turn while walking, so remember the pose at the moment of the hit
            if (character != null && character.TryCollapse())
                StartCoroutine(CollapseRoutine());
            else
                StartCoroutine(FallRoutine(info.Direction));
        }

        IEnumerator CollapseRoutine()
        {
            heldModel = character.Model.transform;
            heldPosition = heldModel.position;
            Quaternion modelInRoot = Quaternion.Inverse(transform.rotation) * heldModel.rotation;

            // The clip falls backwards. If a bench or a wall is behind them, they twist (up to 90°) towards open
            // ground as they go down, so the body never sinks into the scenery.
            Vector3 back = OpenGroundBehind(-Flat(transform.forward));
            Quaternion from = Quaternion.LookRotation(Flat(transform.forward));
            upright = Quaternion.LookRotation(-back);
            Vector3 axis = Vector3.Cross(Vector3.up, back);
            for (float t = 0f; t < 1f; t += Time.deltaTime / CollapseDelay)
            {
                heldRotation = Quaternion.Slerp(from, upright, t) * modelInRoot;
                yield return null;
            }
            heldRotation = upright * modelInRoot;

            // The invisible blocks tip backwards the same way, at the same pace
            yield return Rotate(axis, 0f, 88f, CollapseSeconds, accelerate: true);
            Thud();
        }

        /// <summary>
        /// The direction closest to <paramref name="back"/> (within 90°) with room for a body to lie down: nothing
        /// but this person in a body-sized box behind them, just above the ground. <paramref name="back"/> itself if
        /// nowhere is clear.
        /// </summary>
        Vector3 OpenGroundBehind(Vector3 back)
        {
            if (back == Vector3.zero) back = -transform.forward;
            foreach (float angle in new[] { 0f, 30f, -30f, 60f, -60f, 90f, -90f })
            {
                Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * back;
                Vector3 centre = transform.position + dir * 1.05f + Vector3.up * 0.42f;
                bool clear = true;
                foreach (var hit in Physics.OverlapBox(centre, new Vector3(0.28f, 0.25f, 0.85f), Quaternion.LookRotation(dir), ~0, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(transform)) { clear = false; break; }
                if (clear) return dir;
            }
            return back;
        }

        IEnumerator FallRoutine(Vector3 shotDirection)
        {
            // Tip over around a horizontal axis at the feet, away from the shooter
            Vector3 flat = Flat(shotDirection);
            Vector3 axis = flat.sqrMagnitude > 0.0001f ? Vector3.Cross(Vector3.up, flat) : transform.right;

            yield return Rotate(axis, 0f, 88f, fallSeconds, accelerate: true);
            Thud();
            if (standUpAfterSeconds <= 0f) yield break;

            yield return new WaitForSeconds(standUpAfterSeconds);
            yield return Rotate(axis, 88f, 0f, standUpSeconds, accelerate: false);
            health.Revive();
        }

        static Vector3 Flat(Vector3 direction)
        {
            Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
            return flat.sqrMagnitude > 0.0001f ? flat.normalized : Vector3.zero;
        }

        void LateUpdate()
        {
            // Undo the tipping on the model, so only its animation moves it (and its bones, hats and props with it)
            if (heldModel != null) heldModel.SetPositionAndRotation(heldPosition, heldRotation);
        }

        /// <summary>A soft, dull thud as the body lands, heard late and quieter the further away it is.</summary>
        void Thud()
        {
            var library = SoundPlayer.Library;
            if (library == null) return;
            var listener = Camera.main != null ? Camera.main.transform.position : transform.position;
            float distance = Vector3.Distance(listener, transform.position);
            float far = Mathf.Clamp01(distance / 400f);
            SoundPlayer.Play(SoundLibrary.Pick(library.groundImpacts), SoundCategory.Effects,
                volume: Mathf.Lerp(0.45f, 0.15f, far), delay: distance / ImpactSounds.SpeedOfSound,
                muffle: Mathf.Lerp(0.55f, 0.85f, far), pitchJitter: 0.1f);
        }

        IEnumerator Rotate(Vector3 axis, float from, float to, float seconds, bool accelerate)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                // Falling speeds up like gravity; standing up eases out gently
                float eased = accelerate ? t * t : 1f - (1f - t) * (1f - t);
                transform.rotation = Quaternion.AngleAxis(Mathf.Lerp(from, to, eased), axis) * upright;
                yield return null;
            }
            transform.rotation = Quaternion.AngleAxis(to, axis) * upright;
        }
    }
}
