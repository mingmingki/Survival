using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Survival
{
    /// <summary>Keeps a number of zombies around the player: more at night and as days pass.</summary>
    public class ZombieDirector : MonoBehaviour
    {
        readonly List<Zombie> zombies = new List<Zombie>();
        readonly System.Random rnd = new System.Random();
        Transform parent;
        float timer;

        public int Alive => zombies.Count;

        public void Init(Transform worldRoot)
        {
            parent = new GameObject("Zombies").transform;
            parent.SetParent(worldRoot, false);
        }

        int Desired()
        {
            var gm = GameManager.Instance;
            int day = gm.DayNight.day;
            int n = gm.DayNight.IsNight ? GameConfig.ZombiesNightBase + day * 2 : GameConfig.ZombiesDayBase + day;
            return Mathf.Min(n, GameConfig.ZombiesMax);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing || gm.Player == null || !gm.NavMesh.Ready) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = 0.3f;

            Vector3 pp = gm.Player.transform.position;
            for (int i = zombies.Count - 1; i >= 0; i--)
            {
                var z = zombies[i];
                if (z == null) { zombies.RemoveAt(i); continue; }
                if (z.IsDead) { zombies.RemoveAt(i); continue; }
                if ((z.transform.position - pp).sqrMagnitude > GameConfig.ZombieDespawn * GameConfig.ZombieDespawn && !z.IsChasing)
                {
                    Destroy(z.gameObject);
                    zombies.RemoveAt(i);
                }
            }
            if (zombies.Count < Desired()) TrySpawn(gm, pp);
        }

        void TrySpawn(GameManager gm, Vector3 pp)
        {
            var cam = gm.Player.cam;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float d = Mathf.Lerp(GameConfig.ZombieSpawnMin, GameConfig.ZombieSpawnMax, (float)rnd.NextDouble());
                float y = rnd.NextDouble() < 0.55 ? pp.y : (float)rnd.NextDouble() * 32f;
                var probe = new Vector3(pp.x + Mathf.Cos(a) * d, y, pp.z + Mathf.Sin(a) * d);
                if (!NavMesh.SamplePosition(probe, out var hit, 4f, NavMesh.AllAreas)) continue;
                var pos = hit.position;
                if ((pos - pp).magnitude < GameConfig.ZombieSpawnMin * 0.8f) continue;
                if (Visible(cam, pos)) continue;
                var z = Zombie.Create(parent, pos, new System.Random(rnd.Next()), gm.DayNight.IsNight);
                zombies.Add(z);
                return;
            }
        }

        static bool Visible(Camera cam, Vector3 pos)
        {
            var vp = cam.WorldToViewportPoint(pos + Vector3.up);
            bool inView = vp.z > 0 && vp.x > -0.1f && vp.x < 1.1f && vp.y > -0.1f && vp.y < 1.1f;
            if (!inView) return false;
            return !Physics.Linecast(cam.transform.position, pos + Vector3.up * 1.2f, Layers.SightBlockers, QueryTriggerInteraction.Ignore);
        }

        public void Clear()
        {
            foreach (var z in zombies) if (z != null) Destroy(z.gameObject);
            zombies.Clear();
        }
    }
}
