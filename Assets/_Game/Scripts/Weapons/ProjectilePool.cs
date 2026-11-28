using System.Collections.Generic;
using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>
    /// Keeps a few bullets ready and reuses them, instead of creating and destroying one per shot.
    /// Bullets live at the top of the scene (not under the player rig), so moving to
    /// another vantage point doesn't drag bullets along.
    /// </summary>
    public class ProjectilePool : MonoBehaviour
    {
        [SerializeField] Projectile prefab;
        [SerializeField] int prewarm = 3;

        readonly Stack<Projectile> free = new Stack<Projectile>();

        void Awake()
        {
            for (int i = 0; i < prewarm; i++)
                free.Push(Create());
        }

        public Projectile Get() => free.Count > 0 ? free.Pop() : Create();

        public void Return(Projectile projectile) => free.Push(projectile);

        Projectile Create()
        {
            var p = Instantiate(prefab);
            p.name = prefab.name;
            p.gameObject.SetActive(false);
            return p;
        }
    }
}
