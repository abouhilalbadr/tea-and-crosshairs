using SniperGame.Combat;
using SniperGame.NPC;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>
    /// For contracts with two targets: the moment one drops, the other runs for his own exit (on Calm
    /// he freezes a few seconds first, the difficulty's partner hesitation). Sits next to the MissionManager.
    /// </summary>
    public class PartnerFlight : MonoBehaviour
    {
        void OnEnable() => Health.AnyDied += OnSomeoneDied;
        void OnDisable() => Health.AnyDied -= OnSomeoneDied;

        void OnSomeoneDied(Health health, DamageInfo info)
        {
            var mission = MissionManager.Current;
            if (mission == null || !mission.ContractRunning || mission.Phase != MissionPhase.Playing) return;
            if (!health.TryGetComponent(out NpcBrain fallen) || !fallen.IsTarget) return;

            float hesitate = mission.ActiveDifficulty != null ? mission.ActiveDifficulty.partnerHesitationSeconds : 0f;
            foreach (var npc in NpcBrain.All)
                if (npc != fallen && npc.IsTarget && !npc.GetComponent<Health>().IsDead)
                    npc.RunForIt(fallen.transform.position, hesitate);
        }
    }
}
