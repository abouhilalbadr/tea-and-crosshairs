using System;
using UnityEngine;

namespace SniperGame.Combat
{
    /// <summary>
    /// Hit points for a person (or a training dummy). Put it on the root object; the
    /// Hitbox components on the body parts find it and pass damage on.
    /// Head 400, body 120, limb 45 against 100 HP: head and body drop them, a limb only wounds.
    /// </summary>
    public class Health : MonoBehaviour
    {
        [SerializeField] float maxHealth = 100f;

        public float Max => maxHealth;
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;

        public event Action<Health, DamageInfo> Damaged;
        public event Action<Health, DamageInfo> Died;
        public event Action<Health> Revived;

        /// <summary>Raised when anyone dies (the alert meter, mission and journal listen to this).</summary>
        public static event Action<Health, DamageInfo> AnyDied;

        /// <summary>Raised when anyone is hurt but still standing (a wounded target raises the alert).</summary>
        public static event Action<Health, DamageInfo> AnyWounded;

        void Awake() => Current = maxHealth;

        /// <summary>True if this much damage would bring them down right now.</summary>
        public bool WouldKill(float amount) => !IsDead && amount >= Current;

        public DamageOutcome TakeDamage(DamageInfo info)
        {
            if (IsDead) return DamageOutcome.AlreadyDown;

            Current = Mathf.Max(0f, Current - info.Amount);
            Damaged?.Invoke(this, info);
            if (!IsDead)
            {
                AnyWounded?.Invoke(this, info);
                return DamageOutcome.Wounded;
            }

            Died?.Invoke(this, info);
            AnyDied?.Invoke(this, info);
            return DamageOutcome.Killed;
        }

        /// <summary>Back to full health (range dummies pop back up).</summary>
        public void Revive()
        {
            Current = maxHealth;
            Revived?.Invoke(this);
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            AnyDied = null;
            AnyWounded = null;
        }
    }
}
