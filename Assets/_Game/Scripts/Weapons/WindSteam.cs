using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>
    /// Steam or smoke that drifts with the wind (a soup stall's pot, a ship's funnel): the puffs rise
    /// and are carried downwind, so their lean shows the wind's direction and strength.
    /// Put it on a ParticleSystem.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class WindSteam : MonoBehaviour
    {
        [Tooltip("How strongly the wind carries the puffs (1 = moves with the wind).")]
        [SerializeField] float carry = 0.6f;

        ParticleSystem steam;

        void Awake()
        {
            steam = GetComponent<ParticleSystem>();
            var force = steam.forceOverLifetime;
            force.enabled = true;
            force.space = ParticleSystemSimulationSpace.World;
        }

        void Update()
        {
            var wind = WindManager.Sample(transform.position) * carry;
            var force = steam.forceOverLifetime;
            force.x = wind.x;
            force.y = 0f;
            force.z = wind.z;
        }
    }
}
