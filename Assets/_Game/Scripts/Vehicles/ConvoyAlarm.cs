using System.Collections;
using SniperGame.Mission;
using UnityEngine;

namespace SniperGame.Vehicles
{
    /// <summary>
    /// How a convoy carrying the target reacts to the town's alert. At full alert with him inside, it races
    /// off and, once out of sight, counts as his escape. If he was outside and ran back to the car (his
    /// escape exit), it races off with him. Once the town has calmed down it's back at the start of its
    /// road with everyone in their seats, and the routine begins again.
    /// </summary>
    public class ConvoyAlarm : MonoBehaviour
    {
        [SerializeField] Convoy convoy;
        [Tooltip("The target riding in the convoy.")]
        [SerializeField] CarPassenger target;

        bool fleeingWithHimInside;

        void OnEnable()
        {
            AlertManager.StateChanged += OnStateChanged;
            AlertManager.TargetGotAway += OnTargetGotAway;
            AlertManager.TownCalmed += OnTownCalmed;
        }

        void OnDisable()
        {
            AlertManager.StateChanged -= OnStateChanged;
            AlertManager.TargetGotAway -= OnTargetGotAway;
            AlertManager.TownCalmed -= OnTownCalmed;
        }

        void OnStateChanged(AlertState state)
        {
            if (state != AlertState.Full || target == null || !target.Brain.IsRiding) return;
            fleeingWithHimInside = true;
            convoy.DriveAway();
        }

        void OnTargetGotAway() => convoy.DriveAway(); // he reached the car door: off they go

        void Update()
        {
            // Out of sight with him inside: that's his escape
            if (!fleeingWithHimInside || !convoy.IsGone) return;
            fleeingWithHimInside = false;
            AlertManager.Current?.TargetEscaped();
        }

        void OnTownCalmed() => StartCoroutine(BackToRoutine());

        IEnumerator BackToRoutine()
        {
            yield return null; // after the people have come back from hiding, so seating them sticks
            convoy.ComeBack();
            foreach (var passenger in convoy.Passengers)
                if (passenger is CarPassenger rider) rider.Reseat();
        }
    }
}
