using System.Collections.Generic;
using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>
    /// Shows a small dust puff wherever a bullet lands, so you can see a miss through the
    /// scope and correct the next shot, and a soft burst of cloth flecks on a hit person
    /// (no blood). Reuses a handful of puffs.
    /// </summary>
    public class ImpactEffects : MonoBehaviour
    {
        [SerializeField] ImpactPuff puffPrefab;

        readonly List<ImpactPuff> puffs = new List<ImpactPuff>();

        void OnEnable() => Projectile.Landed += OnLanded;
        void OnDisable() => Projectile.Landed -= OnLanded;

        void OnLanded(ShotReport report)
        {
            if (!report.HitSomething || puffPrefab == null) return;
            GetFreePuff().Play(report.Point, report.Normal, report.Direction, report.HitPerson);
        }

        /// <summary>A dust puff with no bullet behind it (a comic moment's harmless miss).</summary>
        public void Puff(Vector3 point, Vector3 normal, Vector3 direction)
        {
            if (puffPrefab != null) GetFreePuff().Play(point, normal, direction, false);
        }

        ImpactPuff GetFreePuff()
        {
            foreach (var puff in puffs)
                if (!puff.gameObject.activeSelf) return puff;

            var created = Instantiate(puffPrefab);
            created.name = puffPrefab.name;
            puffs.Add(created);
            return created;
        }
    }
}
