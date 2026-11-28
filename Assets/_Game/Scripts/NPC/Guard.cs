using System;
using System.Collections.Generic;
using SniperGame.Mission;
using UnityEngine;

namespace SniperGame.NPC
{
    /// <summary>
    /// Makes a person a guard (from Level 3). Guards watch further and wider than civilians, never run
    /// away (they stand and watch where the trouble was), and anything they notice themselves (a body,
    /// someone being hit, a bullet landing close, the glint of your scope) raises the alert extra.
    /// "Guards never alerted" challenges check <see cref="AnyAlerted"/>.
    /// </summary>
    [RequireComponent(typeof(NpcBrain), typeof(NpcPerception))]
    public class Guard : MonoBehaviour
    {
        [SerializeField] float sightRange = 60f;
        [Tooltip("Half the width of the view cone, in degrees.")]
        [SerializeField] float sightHalfAngle = 55f;
        [Tooltip("Extra alert the first time this guard notices trouble himself.")]
        [SerializeField] float extraAlertOnTrouble = 25f;
        [Tooltip("Alert added when he catches the glint of your scope.")]
        [SerializeField] float glintAlert = 50f;

        static readonly List<Guard> all = new List<Guard>();

        NpcPerception perception;
        NpcBrain brain;

        /// <summary>The guards in the level.</summary>
        public static IReadOnlyList<Guard> All => all;

        /// <summary>True if any guard has noticed trouble (or your scope) this contract.</summary>
        public static bool AnyAlerted
        {
            get
            {
                foreach (var guard in all) if (guard.Alerted) return true;
                return false;
            }
        }

        /// <summary>Raised when a guard catches the glint of your scope.</summary>
        public static event Action<Guard> CaughtGlint;

        /// <summary>What guards wear: a navy uniform and a black cap (easy to pick out, never the target's colours).</summary>
        public static Outfit Uniform => new Outfit
        {
            jacket = new Color(0.16f, 0.20f, 0.32f),
            trousers = new Color(0.14f, 0.15f, 0.20f),
            hat = HatStyle.Cap,
            hatColor = new Color(0.08f, 0.08f, 0.09f)
        };

        public bool Alerted { get; private set; }
        public NpcBrain Brain => brain;

        void Awake()
        {
            brain = GetComponent<NpcBrain>();
            perception = GetComponent<NpcPerception>();
            perception.SetSight(sightRange, sightHalfAngle);
            brain.MakeGuard(this);
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>He saw a body, saw someone hit, or a bullet landed near him.</summary>
        public void NoticeTrouble(Vector3 where)
        {
            if (Alerted) return;
            Alerted = true;
            AlertManager.Current?.Raise(extraAlertOnTrouble, where);
        }

        /// <summary>True if he could see a point this far away (for the scope glint), wall and view cone permitting.</summary>
        public bool CouldSee(Vector3 point, float maxDistance) => brain.IsActiveInTown && perception.CanSee(point, maxDistance);

        /// <summary>He caught the glint of your scope: he looks your way and the alert jumps.</summary>
        public void CatchGlint(Vector3 scopePosition)
        {
            Alerted = true;
            AlertManager.Current?.Raise(glintAlert, scopePosition);
            brain.OnHeardShot(scopePosition); // turns to look that way
            CaughtGlint?.Invoke(this);
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            all.Clear();
            CaughtGlint = null;
        }
    }
}
